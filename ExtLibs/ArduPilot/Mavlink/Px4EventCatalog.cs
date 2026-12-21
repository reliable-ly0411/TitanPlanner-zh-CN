using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MissionPlanner.ArduPilot.Mavlink;
using MissionPlanner.Utilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SharpCompress.Common;
using SharpCompress.Compressors.Xz;

namespace MissionPlanner
{
    // Replay can use a verified companion archive alongside its recorded General manifest.
    // Never interpret a recorded URI as a local path or fetch it during replay.
    internal sealed partial class Px4EventCatalog
    {
        internal const string GeneralFile = "etc/extras/component_general.json.xz";
        internal const string EventsFile = "etc/extras/all_events.json.xz";
        internal const string ComponentUri = "mftp://" + GeneralFile;
        private const string EventsUri = "mftp://" + EventsFile;
        internal const int MaxArchiveSize = 2 * 1024 * 1024;
        private static readonly object CacheLock = new object();
        private const int MaxJsonSize = 4 * 1024 * 1024;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly Regex Placeholder = new Regex(
            @"\\(.)|\{([1-9][0-9]*)(?::(?:\.([0-9]))?)?(m_v|m/s|m\^2|m|C)?\}|[{}<>\\]",
            RegexOptions.CultureInvariant);

        private readonly Dictionary<uint, (string group, string name, string message, JArray arguments, string nameSpace)> events =
            new Dictionary<uint, (string, string, string, JArray, string)>();
        private readonly Dictionary<string, JObject> enums = new Dictionary<string, JObject>(StringComparer.Ordinal);

        private Px4EventCatalog(uint crc, uint type4Crc)
        {
            GeneralCrc = crc;
            Type4Crc = type4Crc;
        }

        internal uint GeneralCrc { get; }
        internal uint Type4Crc { get; }

        internal static Px4EventCatalog Open(string logPath)
        {
            if (logPath == null)
                return null;

            return Load(() => ReadArchive(logPath + ".px4-component.json.xz"),
                _ => ReadArchive(logPath + ".px4-events.json.xz"), allowExternalSidecar: true);
        }

        internal static Px4EventCatalog OpenBundledReplay(uint crc) =>
            Load(() => ReadBundledArchive("General", crc), type4Crc => ReadBundledArchive("Type4", type4Crc),
                crc, allowExternalSidecar: true);

        internal static Px4EventCatalog OpenCached(uint crc)
        {
            try
            {
                lock (CacheLock)
                    return Open(CachePath(crc), crc);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        // The cache is used after the source's recorded metadata response in both modes.
        internal static Px4EventCatalog Fetch(uint crc, Func<string, byte[]> download, Func<bool> active)
        {
            var cached = OpenCached(crc);
            if (cached != null || !active())
                return cached;

            byte[] general = null, events = null;
            var catalog = Load(() => general = download(GeneralFile),
                _ => events = download(EventsFile), crc);
            if (catalog == null || !active())
                return null;

            try
            {
                lock (CacheLock)
                {
                    var path = CachePath(crc);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path + ".px4-events.json.xz", events);
                    File.WriteAllBytes(path + ".px4-component.json.xz", general);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // The verified catalog is still usable on this connection.
            }
            return catalog;
        }

        private static string CachePath(uint crc) => Path.Combine(Settings.GetUserDataDirectory(), "PX4Events",
            crc.ToString("x8", Invariant));

        private static Px4EventCatalog Open(string path, uint crc) =>
            Load(() => ReadArchive(path + ".px4-component.json.xz"),
                _ => ReadArchive(path + ".px4-events.json.xz"), crc);

        private static Px4EventCatalog Load(Func<byte[]> readGeneral, Func<uint, byte[]> readEvents,
            uint? expectedCrc = null, bool allowExternalSidecar = false)
        {
            try
            {
                // PX4 1.17 hashes the unpacked general JSON but the packed type-4 catalog.
                var generalArchive = readGeneral();
                if (generalArchive == null)
                    return null;
                var general = Unpack(generalArchive);
                var crc = MAVFtp.crc_crc32(0, general);
                if (expectedCrc.HasValue && crc != expectedCrc.Value)
                    return null;
                var manifest = Parse(general);
                if ((int?)manifest["version"] != 1 || !(manifest["metadataTypes"] is JArray types))
                    return null;
                var entry = types.OfType<JObject>().SingleOrDefault(item => (int?)item["type"] == 4);
                if (entry == null ||
                    !uint.TryParse((string)entry["fileCrc"], NumberStyles.None, Invariant, out var catalogCrc))
                    return null;

                string uri = (string)entry["uri"];
                if (uri != EventsUri &&
                    (!allowExternalSidecar || !ExternalEventSidecars.TryGetValue((crc, catalogCrc), out var externalUri) ||
                     uri != externalUri))
                    return null;

                var bytes = readEvents(catalogCrc);
                if (bytes == null || MAVFtp.crc_crc32(0, bytes) != catalogCrc)
                    return null;

                var catalog = new Px4EventCatalog(crc, catalogCrc);
                var metadata = Parse(Unpack(bytes));
                if ((int?)metadata["version"] != 2 || !(metadata["components"] is JObject components))
                    return null;

                foreach (var component in components.Properties())
                {
                    if (!byte.TryParse(component.Name, NumberStyles.None, Invariant, out var id) ||
                        !(component.Value is JObject details) || !(details["enums"] is JObject definitions) ||
                        !(details["event_groups"] is JObject groups) || !(details["namespace"] is JValue nameSpace) ||
                        nameSpace.Type != JTokenType.String)
                        return null;
                    var prefix = (string)nameSpace;
                    foreach (var definition in definitions.Properties())
                    {
                        if (!(definition.Value is JObject values))
                            return null;
                        catalog.enums.Add(prefix + "::" + definition.Name, values);
                    }

                    foreach (var group in groups.Properties())
                    {
                        if (!(group.Value is JObject groupInfo) || !(groupInfo["events"] is JObject entries))
                            return null;
                        foreach (var item in entries.Properties())
                        {
                            if (!uint.TryParse(item.Name, NumberStyles.None, Invariant, out var number) ||
                                number > 0xffffff || !(item.Value is JObject descriptor) ||
                                !(descriptor["message"] is JValue message) || message.Type != JTokenType.String)
                                return null;
                            catalog.events.Add(((uint)id << 24) | number, (group.Name, (string)descriptor["name"],
                                (string)message, descriptor["arguments"] as JArray, prefix));
                        }
                    }
                }

                return catalog;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is JsonException || ex is SharpCompressException ||
                                       ex is NotSupportedException || ex is ArgumentException ||
                                       ex is InvalidOperationException || ex is FormatException ||
                                       ex is OverflowException)
            {
                return null;
            }
        }

        private static byte[] ReadArchive(string path)
        {
            using (var file = File.OpenRead(path))
                return ReadBounded(file, MaxArchiveSize);
        }

        private static byte[] ReadBundledArchive(string kind, uint crc)
        {
            var name = "MissionPlanner.ArduPilot.Px4Replay." + kind + "." + crc.ToString("x8", Invariant) + ".xz";
            using (var resource = typeof(Px4EventCatalog).Assembly.GetManifestResourceStream(name))
                return resource == null ? null : ReadBounded(resource, MaxArchiveSize);
        }

        private static byte[] Unpack(byte[] bytes)
        {
            using (var packed = new MemoryStream(bytes, false))
            using (var unpacked = new XZStream(packed))
                return ReadBounded(unpacked, MaxJsonSize);
        }

        private static byte[] ReadBounded(Stream input, int limit)
        {
            using (var output = new MemoryStream())
            {
                var buffer = new byte[8192];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (output.Length + read > limit)
                        throw new InvalidDataException("PX4 event metadata is too large.");
                    output.Write(buffer, 0, read);
                }
                return output.ToArray();
            }
        }

        private static JObject Parse(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes, false))
            using (var text = new StreamReader(stream, new UTF8Encoding(false, true)))
            using (var json = new JsonTextReader(text) { MaxDepth = 32, DateParseHandling = DateParseHandling.None })
            {
                var result = JObject.Load(json, new JsonLoadSettings
                {
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                });
                if (json.Read())
                    throw new JsonReaderException("Unexpected data after PX4 event metadata.");
                return result;
            }
        }

        internal (string group, string name, string message) Format(uint id, byte[] arguments)
        {
            if (!events.TryGetValue(id, out var entry) || string.IsNullOrWhiteSpace(entry.message) ||
                entry.message.Length > 2048)
                return default;

            try
            {
                var args = new List<object>();
                using (var stream = new MemoryStream(arguments, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (entry.arguments != null)
                    {
                        foreach (var argument in entry.arguments)
                        {
                            var type = (string)argument["type"];
                            if (type == null)
                                return default;
                            var key = type.Contains("::") ? type : entry.nameSpace + "::" + type;
                            enums.TryGetValue(key, out var enumDefinition);
                            object value = ReadValue(reader, enumDefinition == null ? type : (string)enumDefinition["type"]);
                            args.Add(enumDefinition == null ? value : FormatEnum(enumDefinition, value));
                        }
                    }
                }

                string rendered = Placeholder.Replace(entry.message, match =>
                {
                    if (match.Groups[1].Success)
                        return match.Groups[1].Value;
                    if (!int.TryParse(match.Groups[2].Value, NumberStyles.None, Invariant, out var index) ||
                        index > args.Count)
                        throw new FormatException("Unsupported PX4 event placeholder.");

                    var value = args[index - 1];
                    var format = match.Groups[3].Success ? "F" + match.Groups[3].Value : null;
                    if (format != null && !(value is IFormattable))
                        throw new FormatException("Numeric precision applied to a PX4 event enum.");
                    var unit = match.Groups[4].Value;
                    var text = value is IFormattable number ? number.ToString(format, Invariant) : (string)value;
                    return unit.Length == 0 ? text : text + " " + (unit == "m_v" ? "m" : unit);
                });
                return (entry.group, entry.name, rendered.Trim());
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is InvalidOperationException ||
                                       ex is FormatException || ex is OverflowException)
            {
                return default;
            }
        }

        private static object ReadValue(BinaryReader reader, string type)
        {
            switch (type)
            {
                case "int8_t": return reader.ReadSByte();
                case "uint8_t": return reader.ReadByte();
                case "int16_t": return reader.ReadInt16();
                case "uint16_t": return reader.ReadUInt16();
                case "int32_t": return reader.ReadInt32();
                case "uint32_t": return reader.ReadUInt32();
                case "int64_t": return reader.ReadInt64();
                case "uint64_t": return reader.ReadUInt64();
                case "float": return reader.ReadSingle();
                default: throw new FormatException("Unsupported PX4 event argument type.");
            }
        }

        private static string FormatEnum(JObject definition, object value)
        {
            if (!(definition["entries"] is JObject entries))
                throw new FormatException("Missing PX4 event enum values.");

            var numeric = Convert.ToString(value, Invariant);
            string Description(string key) => (string)entries[key]?["description"] ?? key;
            if ((bool?)definition["is_bitfield"] != true || numeric == "0")
                return Description(numeric);

            ulong mask = Convert.ToUInt64(value, Invariant);
            var flags = new List<string>();
            while (mask != 0)
            {
                ulong bit = mask & unchecked(0UL - mask);
                flags.Add(Description(bit.ToString(Invariant)));
                mask &= ~bit;
            }
            return string.Join((string)definition["separator"] ?? "|", flags);
        }
    }
}
