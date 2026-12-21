using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Tracing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace MissionPlanner.Utilities
{
    /// <summary>Documentation only. Never consulted by the active firmware lookup.</summary>
    public sealed class OfflineParameterReference
    {
        public string Key { get; }
        public string Title { get; }
        public string Details { get; }

        public bool SamePx4Package { get; }

        private OfflineParameterReference(XElement row, Px4ParameterDescriptionCatalog.Release package)
        {
            Key = (string)row.Attribute("key");
            SamePx4Package = package != null && package.IsReferenceSource(row);
            Title = (SamePx4Package ? "【同版板包文档】" : "") + Key + " · " + (string)row.Attribute("family") + " "
                + (string)row.Attribute("version") + " · " + (string)row.Attribute("scope")
                + " · " + ((string)row.Attribute("git")).Substring(0, 8);
            var script = (string)row.Attribute("script");
            var note = (string)row.Element("note");
            var original = (string)row.Element("original");
            Details = string.Join("\r\n\r\n", new[] {
                Title,
                Title.Contains("Lua") ? "Lua 脚本文档（未确认设备加载） " + script : null,
                string.IsNullOrEmpty(note) ? null : "文档备注　" + note,
                string.IsNullOrEmpty(original) ? null : (string)row.Element("translation"),
                original,
                "文档来源　" + (string)row.Attribute("source"),
                "来源 SHA-256　" + (string)row.Attribute("sourceSha256"),
                "构建　" + (string)row.Attribute("git"),
                "记录 SHA-256　" + (string)row.Attribute("record")
            }.Where(s => !string.IsNullOrEmpty(s)));
        }

        public override string ToString() => Title;
        public bool Matches(string query) =>
            string.IsNullOrWhiteSpace(query) || Details.IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;

        // Only retain the exact key index between dialogs. It is not a firmware identity.
        private static readonly Lazy<HashSet<string>> Keys = new Lazy<HashSet<string>>(() =>
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            Read(reader => keys.Add(reader.GetAttribute("key")));
            return keys;
        });

        public static bool HasKey(string key) => !string.IsNullOrEmpty(key) && Keys.Value.Contains(key);

        public static OfflineParameterReference[] Load() => ReadEntries(null);

        public static OfflineParameterReference[] ForKey(string key) =>
            HasKey(key) ? ReadEntries(key) : new OfflineParameterReference[0];

        // Only rank documents in the manual viewer. Never bind these notes to live parameters.
        public static OfflineParameterReference[] ForKey(string key, Px4ParameterDescriptionCatalog.Release package)
        {
            if (package == null) return ForKey(key);
            if (!HasKey(key)) return new OfflineParameterReference[0];
            return ReadEntries(key, package).OrderByDescending(entry => entry.SamePx4Package).ToArray();
        }

        private static OfflineParameterReference[] ReadEntries(string key, Px4ParameterDescriptionCatalog.Release package = null)
        {
            var entries = new List<OfflineParameterReference>();
            Read(reader =>
            {
                if (key != null && !string.Equals(key, reader.GetAttribute("key"), StringComparison.Ordinal)) return;
                using (var subtree = reader.ReadSubtree())
                    entries.Add(new OfflineParameterReference(XElement.Load(subtree), package));
            });
            return entries.ToArray();
        }

        private static void Read(Action<XmlReader> visit)
        {
            using (var resource = typeof(OfflineParameterReference).Assembly.GetManifestResourceStream(
                "MissionPlanner.Utilities.ParameterDescriptions.offline.xml"))
            using (var gzip = new GZipStream(resource, CompressionMode.Decompress))
            using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(gzip, embedded: false))
                while (reader.ReadToFollowing("reference")) visit(reader);
        }
    }

    /// <summary>A stable release identity for display metadata, never a parameter write target.</summary>
    public sealed class ParameterDescriptionContext
    {
        private static readonly Dictionary<string, string> Families = new Dictionary<string, string>
        {
            { "ArduCopter2", "Copter" }, { "ArduPlane", "Plane" }, { "ArduRover", "Rover" },
            { "ArduSub", "Sub" }, { "ArduTracker", "Tracker" }
        };
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "Copter", "ArduCopter" }, { "Plane", "ArduPlane" }, { "Rover", "Rover" },
            { "Sub", "ArduSub" }, { "Tracker", "AntennaTracker" }
        };

        public string Family { get; private set; }
        public string VehicleName { get { return Names[Family]; } }
        public string Version { get; private set; }
        public string ReportedGitSha { get; private set; }
        internal int? SimulatorFirmwareType { get; private set; }
        public string Key { get { return Family + "/" + Version + "/" + ReportedGitSha; } }
        public Uri SourceUri { get { return new Uri("https://autotest.ardupilot.org/Parameters/versioned/" + Family + "/stable-" + Version + "/apm.pdef.xml"); } }
        public IList<Uri> SourceUris
        {
            get
            {
                var sources = new List<Uri> { SourceUri };
                // Every fallback still names the actual release. Never substitute the moving stable alias.
                var directory = Family == "Tracker" ? "AntennaTracker" : Family;
                sources.Add(new Uri("https://firmware.ardupilot.org/" + directory + "/stable-" + Version + "/__METADATA__/apm.pdef.xml"));
                return sources.AsReadOnly();
            }
        }

        public static ParameterDescriptionContext TryCreate(string firmware, string versionText, Version reportedVersion)
        {
            return TryCreateWithBuild(firmware, versionText, reportedVersion, null);
        }

        public static ParameterDescriptionContext TryCreateWithBuild(string firmware, string versionText,
            Version reportedVersion, byte[] flightCustomVersion)
        {
            return TryCreateContext(firmware, versionText, reportedVersion, flightCustomVersion, simulator: false);
        }

        internal static ParameterDescriptionContext TryCreateSimulator(string firmware, string versionText,
            Version reportedVersion, byte[] flightCustomVersion)
        {
            return TryCreateContext(firmware, versionText, reportedVersion, flightCustomVersion, simulator: true);
        }

        private static ParameterDescriptionContext TryCreateContext(string firmware, string versionText,
            Version reportedVersion, byte[] flightCustomVersion, bool simulator)
        {
            string family;
            if (firmware == null || !Families.TryGetValue(firmware, out family)) return null;
            var hasReportedVersion = reportedVersion != null && reportedVersion.Build >= 0
                && (reportedVersion.Major != 0 || reportedVersion.Minor != 0 || reportedVersion.Build != 0);
            // Beta metadata is eligible only for the pinned primary-component lookup.
            // TryCreateWithBuild still rejects prereleases, and FindSimulator requires the exact build.
            var betaSimulator = simulator && hasReportedVersion && reportedVersion.Revision == 128;
            if (simulator && (!hasReportedVersion || flightCustomVersion == null ||
                (reportedVersion.Revision != 0 && reportedVersion.Revision != 255 && !betaSimulator)))
                return null;
            var developmentSimulator = simulator && reportedVersion.Revision == 0;
            if (hasReportedVersion && reportedVersion.Revision >= 0 && reportedVersion.Revision != 255 && !developmentSimulator && !betaSimulator)
                return null;

            Version parsed;
            var gitSha = "";
            if (string.IsNullOrEmpty(versionText))
            {
                // Some vehicles only report the MAVLink version message. Its type must be explicitly official.
                if (!hasReportedVersion || (reportedVersion.Revision != 255 && !developmentSimulator && !betaSimulator)) return null;
                parsed = reportedVersion;
            }
            else
            {
                // A development, prerelease or custom banner may not be promoted to an exact stable release.
                // MAVLink reports type 128 for both beta builds. Require the documented
                // suffix when a banner is present, in addition to the exact wire identity.
                var suffix = developmentSimulator ? "-dev" : betaSimulator
                    ? (reportedVersion.Equals(new Version(4, 6, 0, 128)) ? "-beta2" : "-beta1")
                    : "";
                var match = Regex.Match(versionText, @"^(ArduCopter|ArduPlane|ArduRover|APM:Rover|Rover|ArduSub|AntennaTracker) V([0-9]+\.[0-9]+\.[0-9]+)" + suffix + @"(?: \(([0-9a-fA-F]{7,40})\))?$");
                if (!match.Success) return null;
                var reportedName = match.Groups[1].Value;
                if (reportedName != Names[family]
                    && !(family == "Rover" && (reportedName == "ArduRover" || reportedName == "APM:Rover"))) return null;
                if (!System.Version.TryParse(match.Groups[2].Value, out parsed)) return null;
                if (hasReportedVersion && (reportedVersion.Major != parsed.Major
                    || reportedVersion.Minor != parsed.Minor || reportedVersion.Build != parsed.Build)) return null;
                gitSha = match.Groups[3].Value.ToLowerInvariant();
            }
            if (flightCustomVersion != null)
            {
                // ArduPilot sends the abbreviated source hash as ASCII in AUTOPILOT_VERSION.
                var packetHash = Encoding.ASCII.GetString(flightCustomVersion).TrimEnd('\0').ToLowerInvariant();
                if (simulator && packetHash.Length != 8) return null;
                if (packetHash.Length > 0)
                {
                    if (!Regex.IsMatch(packetHash, @"\A[0-9a-f]{7,8}\z")) return null;
                    if (!gitSha.StartsWith(packetHash, StringComparison.Ordinal)
                        && !packetHash.StartsWith(gitSha, StringComparison.Ordinal)) return null;
                    if (packetHash.Length > gitSha.Length) gitSha = packetHash;
                }
            }
            return new ParameterDescriptionContext
            {
                Family = family, Version = parsed.ToString(3), ReportedGitSha = gitSha,
                SimulatorFirmwareType = simulator ? (int?)reportedVersion.Revision : null
            };
        }
    }

    public sealed class ParameterDescriptionChoice
    {
        public string Code { get; internal set; }
        public string English { get; internal set; }
    }

    public sealed class ParameterDescriptionRecord
    {
        public string Name { get; internal set; }
        public string English { get; internal set; }
        public string Units { get; internal set; }
        public string Range { get; internal set; }
        public bool Ambiguous { get; internal set; }
        internal bool IsLuaScript { get; set; }
        internal string SharedLibraryGroup { get; set; }
        internal string PairedGroup { get; set; }
        internal string PairedOrder { get; set; }
        public string Fingerprint { get; internal set; }
        public IList<ParameterDescriptionChoice> Values { get; internal set; }
        public IList<ParameterDescriptionChoice> Bits { get; internal set; }
    }

    public sealed class ParameterDescriptionSnapshot
    {
        private readonly Dictionary<string, ParameterDescriptionRecord> records;
        public ParameterDescriptionContext Context { get; private set; }
        public string SourceSha256 { get; private set; }
        public string GitSha { get; private set; }
        public string ReleaseTag { get; private set; }
        public Uri SourceUri { get; internal set; }
        public bool HasReleaseProvenance { get { return !string.IsNullOrEmpty(ReleaseTag) && !string.IsNullOrEmpty(GitSha); } }
        public bool Partial { get; private set; }
        public bool MatchesReportedBuild { get; private set; }
        internal bool IsReconstructed { get; set; }
        internal ParameterDescriptionCatalog SourceTranslations { get; set; }
        public bool MatchesFirmware { get { return IsReconstructed || MatchesReportedBuild; } }
        public string Origin { get; internal set; }
        public int Count { get { return records.Count; } }

        private ParameterDescriptionSnapshot(ParameterDescriptionContext context, Dictionary<string, ParameterDescriptionRecord> records)
        {
            Context = context;
            this.records = records;
        }

        internal static Stream OpenDescriptionStream(byte[] bytes, bool embedded)
        {
            var stream = new MemoryStream(bytes, writable: false);
            if (embedded && bytes.Length >= 2 && bytes[0] == 0x1f && bytes[1] == 0x8b)
                return new GZipStream(stream, CompressionMode.Decompress);
            return stream;
        }

        internal static XDocument ReadXml(byte[] bytes, bool embedded = false)
        {
            using (var stream = OpenDescriptionStream(bytes, embedded))
            using (var reader = OpenXmlReader(stream, embedded)) return XDocument.Load(reader);
        }

        // Only the compiled-in official registry uses this budget. Keep in sync with build_parameter_catalog.py.
        internal const int MaxFormalBundleCharacters = 160 * 1024 * 1024;

        internal static XmlReader OpenXmlReader(Stream stream, bool embedded)
            => OpenXmlReader(stream, (embedded ? 64 : 24) * 1024 * 1024);

        internal static XmlReader OpenXmlReader(Stream stream, int maxCharactersInDocument)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = maxCharactersInDocument
            };
            return XmlReader.Create(stream, settings);
        }

        public static ParameterDescriptionSnapshot Parse(byte[] bytes, ParameterDescriptionContext context, bool partial = false, string sourceSha = null, string bundledGitSha = null)
        {
            if (context == null) throw new ArgumentNullException("context");
            var doc = ReadXml(bytes);
            return Parse(doc.Root, doc.Nodes().OfType<XComment>(), context, context.VehicleName, partial,
                sourceSha ?? ParameterDescriptionCatalog.Hash(bytes), bundledGitSha);
        }

        internal static ParameterDescriptionSnapshot Parse(XElement root, IEnumerable<XComment> comments,
            ParameterDescriptionContext context, string vehicleName, bool partial, string sourceSha, string bundledGitSha)
        {
            if (root == null || root.Name != "paramfile") throw new InvalidDataException("Expected ArduPilot paramfile metadata.");
            var group = root.Element("vehicles");
            if (group == null || !group.Elements("parameters").Any(p => (string)p.Attribute("name") == vehicleName))
                throw new InvalidDataException("Parameter metadata belongs to another vehicle.");
            var firmware = root.Element("firmware");
            var gitSha = (string)firmware?.Attribute("git_sha") ?? bundledGitSha ?? "";
            var gitTag = (string)firmware?.Attribute("git_tag") ?? "";
            foreach (var comment in comments)
            {
                var provenance = Regex.Match(comment.Value, @"Generated from git tag (\S+) \(([0-9a-fA-F]{7,40})\)");
                if (provenance.Success) { gitTag = provenance.Groups[1].Value; gitSha = provenance.Groups[2].Value; }
            }
            if (gitTag.Length > 0 && gitTag != context.Family + "-" + context.Version && !(context.Family == "Sub" && gitTag == "ArduSub-" + context.Version))
                throw new InvalidDataException("Parameter metadata belongs to another release.");
            if (gitSha.Length > 0 && !Regex.IsMatch(gitSha, "^[0-9a-fA-F]{7,40}$")) throw new InvalidDataException("Invalid metadata source commit.");
            var records = new Dictionary<string, ParameterDescriptionRecord>(StringComparer.Ordinal);
            var definitions = new Dictionary<string, List<XElement>>(StringComparer.Ordinal);
            var vehicleGroups = group.Elements("parameters").Where(p => (string)p.Attribute("name") == vehicleName);
            var libraryGroups = root.Elements("libraries").Elements("parameters");
            foreach (var p in vehicleGroups.Concat(libraryGroups).Elements("param"))
            {
                var name = (string)p.Attribute("name") ?? "";
                if (name.Contains(":"))
                {
                    if (!name.StartsWith(vehicleName + ":", StringComparison.Ordinal)) continue;
                    name = name.Substring(vehicleName.Length + 1);
                }
                if (name.Length == 0) continue;
                List<XElement> entries;
                if (!definitions.TryGetValue(name, out entries)) definitions[name] = entries = new List<XElement>();
                entries.Add(p);
            }
            foreach (var definition in definitions)
            {
                var nodes = definition.Value;
                var p = nodes[0];
                // Some official files contain several backend/frame definitions with the same name.
                // Preserve their text/ranges and do not bless the first definition with a Chinese explanation.
                // Ambiguity and the record fingerprint use the same complete signatures.
                // Materialize them once; a signature includes every field and ordered choice.
                var signatures = nodes.Select(DefinitionSignature).Distinct(StringComparer.Ordinal).ToArray();
                var ambiguous = signatures.Length > 1;
                Func<string, string> field = key => string.Join(" / ", nodes.Select(n => n.Elements("field").FirstOrDefault(f => (string)f.Attribute("name") == key)?.Value ?? "").Where(s => s.Length > 0).Distinct(StringComparer.Ordinal));
                records[definition.Key] = new ParameterDescriptionRecord
                {
                    Name = definition.Key, Ambiguous = ambiguous,
                    IsLuaScript = !ambiguous && nodes.All(n => n.Parent.Parent.Name == "libraries"
                        && (string)n.Parent.Attribute("name") == "Lua Script"),
                    SharedLibraryGroup = ambiguous && nodes.Count == 2 && nodes.All(n =>
                        n.Parent.Parent.Name == "libraries" && (string)n.Parent.Attribute("name") == (string)p.Parent.Attribute("name"))
                        ? (string)p.Parent.Attribute("name") : null,
                    Fingerprint = ParameterDescriptionCatalog.Hash(Encoding.UTF8.GetBytes(string.Join("\u001d", signatures.OrderBy(s => s, StringComparer.Ordinal)))),
                    English = string.Join("\n\n", nodes.Select(n => (string)n.Attribute("documentation") ?? "").Distinct(StringComparer.Ordinal)),
                    Units = field("Units"), Range = field("Range"),
                    Values = Choices(nodes.SelectMany(n => n.Elements("values").Elements("value"))),
                    Bits = Choices(nodes.SelectMany(n => n.Elements("bitmask").Elements("bit")))
                };
                // The ordinary fingerprint intentionally ignores order and duplicate copies.
                // Paired notes also bind the complete sequence, including repeated definitions.
                if (ambiguous && (nodes.Count == 2 || nodes.Count == 3) && nodes.All(n =>
                        n.Parent.Parent.Name == "libraries" && (string)n.Parent.Attribute("name") == (string)p.Parent.Attribute("name")))
                {
                    records[definition.Key].PairedGroup = (string)p.Parent.Attribute("name");
                    records[definition.Key].PairedOrder = ParameterDescriptionCatalog.Hash(Encoding.UTF8.GetBytes(
                        string.Join("\u001d", nodes.Select(DefinitionSignature))));
                }
                if (records[definition.Key].Bits.Count == 0)
                {
                    var rawBits = field("Bitmask");
                    records[definition.Key].Bits = rawBits.Split(',').Select(s => s.Split(new[] { ':' }, 2)).Where(a => a.Length == 2)
                        .Select(a => new ParameterDescriptionChoice { Code = a[0].Trim(), English = a[1].Trim() }).ToList().AsReadOnly();
                }
            }
            return new ParameterDescriptionSnapshot(context, records)
            {
                Partial = partial, GitSha = gitSha, ReleaseTag = gitTag, SourceUri = context.SourceUri,
                SourceSha256 = sourceSha,
                MatchesReportedBuild = context.ReportedGitSha.Length == 0 || (gitSha.Length >= context.ReportedGitSha.Length && gitSha.StartsWith(context.ReportedGitSha, StringComparison.OrdinalIgnoreCase))
            };
        }

        private static IList<ParameterDescriptionChoice> Choices(IEnumerable<XElement> nodes)
        {
            return nodes.Select(n => new ParameterDescriptionChoice { Code = (string)n.Attribute("code") ?? "", English = n.Value })
                .GroupBy(c => c.Code + "\0" + c.English, StringComparer.Ordinal).Select(g => g.First()).ToList().AsReadOnly();
        }

        internal static string DefinitionSignature(XElement p)
        {
            return string.Join("\0", p.Attributes().OrderBy(a => a.Name.LocalName, StringComparer.Ordinal).Select(a => "attr:" + a.Name.LocalName + "\u001f" + a.Value)
                .Concat(p.Elements("field").OrderBy(f => (string)f.Attribute("name"), StringComparer.Ordinal).Select(f => "field:" + (string)f.Attribute("name") + "\u001f" + f.Value))
                .Concat(p.Elements("values").Elements("value").Select(v => "value:" + (string)v.Attribute("code") + "\u001f" + v.Value))
                .Concat(p.Elements("bitmask").Elements("bit").Select(v => "bit:" + (string)v.Attribute("code") + "\u001f" + v.Value)));
        }

        public ParameterDescriptionRecord Find(string name)
        {
            ParameterDescriptionRecord record;
            return records.TryGetValue(name, out record) ? record : null;
        }
    }

    public sealed class ParameterDescriptionText
    {
        public ParameterDescriptionText(string description, string units, string options, string source)
        {
            Description = description; Units = units; Options = options; Source = source;
        }
        internal ParameterDescriptionText() { }
        public string Description { get; internal set; }
        public string Units { get; internal set; }
        public string Options { get; internal set; }
        public string Source { get; internal set; }
        public string SearchText { get { return Description + "\n" + Options; } }
    }

    /// <summary>Independent, source-fingerprinted Chinese display notes; no mutation of raw metadata.</summary>
    public sealed class ParameterDescriptionCatalog
    {
        internal sealed class Translation
        {
            internal readonly string EnglishHash, RecordHash, Chinese;
            internal readonly string[] Versions;

            internal Translation(XElement entry, Dictionary<string, string> fingerprints,
                Dictionary<string, string[]> versions)
            {
                EnglishHash = Share((string)entry.Attribute("englishSha256"), fingerprints);
                RecordHash = Share((string)entry.Attribute("recordSha256"), fingerprints);
                Chinese = (string)entry.Element("chinese");
                var list = (string)entry.Attribute("versions") ?? "";
                if (!versions.TryGetValue(list, out Versions))
                    versions.Add(list, Versions = list.Split(','));
            }

            private static string Share(string value, Dictionary<string, string> pool)
            {
                if (value == null) return null;
                if (pool.TryGetValue(value, out var shared)) return shared;
                pool.Add(value, value);
                return value;
            }
        }

        private readonly Dictionary<string, Translation[]> translations;

        public ParameterDescriptionCatalog(byte[] xml)
            : this(ReadRuntimeCatalog(xml))
        {
        }

        private static IEnumerable<XElement> ReadRuntimeCatalog(byte[] xml)
        {
            using (var stream = ParameterDescriptionSnapshot.OpenDescriptionStream(xml, embedded: true))
            using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(stream, embedded: true))
            {
                reader.MoveToContent();
                if (!reader.IsStartElement("parameterTranslations", ""))
                    throw new InvalidDataException("Invalid parameter translation catalog.");
                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element || reader.Depth != 1 ||
                        !reader.IsStartElement("translation", "")) continue;
                    // Consume only this row. The display English still comes from the PDEF.
                    using (var subtree = reader.ReadSubtree())
                        yield return XElement.Load(subtree);
                }
            }
        }

        internal ParameterDescriptionCatalog(XElement catalog)
            : this(catalog?.Name == "parameterTranslations" ? catalog.Elements("translation")
                : throw new InvalidDataException("Invalid parameter translation catalog."))
        {
        }

        private ParameterDescriptionCatalog(IEnumerable<XElement> entries)
        {
            var fingerprints = new Dictionary<string, string>(StringComparer.Ordinal);
            var versions = new Dictionary<string, string[]>(StringComparer.Ordinal);
            translations = entries.GroupBy(t => ScopeKey((string)t.Attribute("family"), (string)t.Attribute("parameter"),
                (string)t.Attribute("field"), (string)t.Attribute("code")),
                t => new Translation(t, fingerprints, versions), StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        }

        private static string ScopeKey(string family, string name, string field, string code)
        {
            return family + "\0" + name + "\0" + field + "\0" + (code ?? "");
        }

        public static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        public string Chinese(ParameterDescriptionContext context, string name, string field, string code, string english, out bool needsReview, string recordFingerprint = null)
        {
            needsReview = false;
            if (context == null) return null;
            if (!translations.TryGetValue(ScopeKey(context.Family, name, field, code), out var scoped)) return null;
            string fingerprint = null;
            foreach (var entry in scoped)
            {
                if (Array.IndexOf(entry.Versions, context.Version) < 0) continue;
                if (fingerprint == null) fingerprint = Hash(Encoding.UTF8.GetBytes(english ?? ""));
                if (entry.EnglishHash == fingerprint &&
                    (recordFingerprint == null || entry.RecordHash == recordFingerprint))
                    return entry.Chinese;
            }
            needsReview = fingerprint != null;
            return null;
        }

        public string ChoiceLabel(ParameterDescriptionContext context, string name, string field, string code, string english, bool chinese, string recordFingerprint = null)
        {
            if (!chinese) return english;
            bool review;
            var zh = Chinese(context, name, field, code, english, out review, recordFingerprint);
            return english + (zh != null ? " / " + zh : review ? " / [中文待复核]" : "");
        }

        private static string DisplayOrigin(string origin, bool chinese)
        {
            if (!chinese) return origin;
            string label;
            switch (origin)
            {
                case "bundled": label = "随附元数据"; break;
                case "network": label = "在线获取"; break;
                case "cache": label = "本地缓存"; break;
                case "cache; refresh unavailable": label = "本地缓存（暂不可刷新）"; break;
                case "reconstructed": label = "由固定版本源码重建"; break;
                case "field-from-source": label = "由实际报告的固件构建源码生成"; break;
                case "simulator-from-source": label = "由固定仿真构建源码生成"; break;
                default: return origin;
            }
            // Preserve the source identifier for diagnostic comparison.
            return origin + " / " + label;
        }

        // Reviewed common prose only. Never resolve a backend, range or choice from a duplicate key.
        private static readonly Lazy<XElement[]> CommonDescriptions = new Lazy<XElement[]>(() =>
        {
            using (var stream = typeof(ParameterDescriptionCatalog).Assembly.GetManifestResourceStream(
                "MissionPlanner.Utilities.ParameterDescriptions.common.xml"))
            {
                if (stream == null) return new XElement[0];
                using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(stream, embedded: false))
                    return XElement.Load(reader).Elements("release").ToArray();
            }
        });

        private static string CommonDescription(ParameterDescriptionSnapshot snapshot, ParameterDescriptionRecord record)
        {
            var context = snapshot.Context;
            if (record.SharedLibraryGroup == null || snapshot.IsReconstructed || !snapshot.MatchesReportedBuild
                || context.ReportedGitSha.Length < 8 || snapshot.GitSha.Length != 40) return null;

            var type = context.SimulatorFirmwareType;
            var release = CommonDescriptions.Value.SingleOrDefault(r =>
                (string)r.Attribute("scope") == (type.HasValue ? "simulator" : "formal")
                && (string)r.Attribute("ft") == (type.HasValue ? type.Value.ToString(CultureInfo.InvariantCulture) : "")
                && (string)r.Attribute("family") == context.Family && (string)r.Attribute("version") == context.Version
                && (string)r.Attribute("git") == snapshot.GitSha && (string)r.Attribute("source") == snapshot.SourceSha256);
            if (release == null) return null;
            var note = release.Elements("note").SingleOrDefault(n =>
                (string)n.Attribute("name") == record.Name && (string)n.Attribute("group") == record.SharedLibraryGroup
                && (string)n.Attribute("fingerprint") == record.Fingerprint
                && (string)n.Attribute("englishSha256") == Hash(Encoding.UTF8.GetBytes(record.English)));
            return note?.Value;
        }

        // A matching document identifies the official script reference, not a script installed on the device.
        private static readonly Lazy<ILookup<string, XElement>> LuaReferences =
            new Lazy<ILookup<string, XElement>>(() =>
            {
                using (var stream = typeof(ParameterDescriptionCatalog).Assembly.GetManifestResourceStream(
                    "MissionPlanner.Utilities.ParameterDescriptions.lua.xml"))
                {
                    if (stream == null) return Enumerable.Empty<XElement>().ToLookup(e => e.Value);
                    using (var gzip = new GZipStream(stream, CompressionMode.Decompress))
                    using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(gzip, embedded: false))
                        return XElement.Load(reader).Elements("release")
                            .ToLookup(e => (string)e.Attribute("source"), StringComparer.Ordinal);
                }
            });

        private static string LuaReference(ParameterDescriptionSnapshot snapshot, ParameterDescriptionRecord record)
        {
            var context = snapshot.Context;
            if (!snapshot.MatchesReportedBuild || context.ReportedGitSha.Length < 8 || snapshot.GitSha.Length != 40)
                return null;

            var type = context.SimulatorFirmwareType;
            var release = LuaReferences.Value[snapshot.SourceSha256].SingleOrDefault(r =>
                (string)r.Attribute("scope") == (type.HasValue ? "simulator" : "formal")
                && (string)r.Attribute("ft") == (type.HasValue ? type.Value.ToString(CultureInfo.InvariantCulture) : "")
                && (string)r.Attribute("family") == context.Family && (string)r.Attribute("version") == context.Version
                && (string)r.Attribute("git") == snapshot.GitSha);
            var note = release?.Elements("note").SingleOrDefault(n =>
                (string)n.Attribute("name") == record.Name && (string)n.Attribute("fingerprint") == record.Fingerprint
                && (string)n.Attribute("englishSha256") == Hash(Encoding.UTF8.GetBytes(record.English)));
            if (note == null || string.IsNullOrWhiteSpace((string)note.Attribute("script"))) return null;
            return "\n\n官方 Lua 脚本参考（" + (string)note.Attribute("script") + "，未确认设备加载）\n" + note.Value;
        }

        private static readonly Lazy<XElement[]> PairedDescriptions = new Lazy<XElement[]>(() =>
        {
            using (var stream = typeof(ParameterDescriptionCatalog).Assembly.GetManifestResourceStream(
                "MissionPlanner.Utilities.ParameterDescriptions.paired.xml"))
            {
                if (stream == null) return new XElement[0];
                using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(stream, embedded: false))
                    return XElement.Load(reader).Elements("release").ToArray();
            }
        });

        private static string PairedDescription(ParameterDescriptionSnapshot snapshot, ParameterDescriptionRecord record)
        {
            var context = snapshot.Context;
            if (string.IsNullOrEmpty(record.PairedGroup) || snapshot.IsReconstructed || !snapshot.MatchesReportedBuild
                || context.ReportedGitSha.Length < 8 || snapshot.GitSha.Length != 40) return null;

            var type = context.SimulatorFirmwareType;
            var release = PairedDescriptions.Value.SingleOrDefault(r =>
                (string)r.Attribute("scope") == (type.HasValue ? "simulator" : "formal")
                && (string)r.Attribute("ft") == (type.HasValue ? type.Value.ToString(CultureInfo.InvariantCulture) : "")
                && (string)r.Attribute("family") == context.Family && (string)r.Attribute("version") == context.Version
                && (string)r.Attribute("git") == snapshot.GitSha && (string)r.Attribute("source") == snapshot.SourceSha256);
            if (release == null) return null;
            var note = release.Elements("note").SingleOrDefault(n =>
                (string)n.Attribute("name") == record.Name && (string)n.Attribute("group") == record.PairedGroup
                && (string)n.Attribute("fingerprint") == record.Fingerprint
                && (string)n.Attribute("orderedSha256") == record.PairedOrder
                && (string)n.Attribute("englishSha256") == Hash(Encoding.UTF8.GetBytes(record.English)));
            return note?.Value;
        }

        public ParameterDescriptionText Present(ParameterDescriptionSnapshot snapshot, string name, bool chinese)
        {
            var record = snapshot?.Find(name);
            if (record == null || !snapshot.MatchesFirmware) return null;
            var desc = record.English;
            var catalog = snapshot.SourceTranslations ?? this;
            if (chinese && record.Ambiguous)
            {
                desc += "\n\n[官方含多个定义，需核对适用机型或后端]";
                var common = CommonDescription(snapshot, record);
                if (common != null) desc += "\n\n各定义共用的中文说明：\n" + common;
                else
                {
                    var paired = PairedDescription(snapshot, record);
                    if (paired != null) desc += "\n\n按原文顺序列出的中文说明：\n" + paired;
                }
            }
            else if (chinese)
            {
                bool review;
                var zh = catalog.Chinese(snapshot.Context, name, "Description", null, record.English, out review, record.Fingerprint);
                if (zh != null) desc += "\n\n中文说明：\n" + zh;
                else if (review) desc += "\n\n[中文说明待复核：英文或关联字段已变化]";
                else if (record.IsLuaScript) desc += LuaReference(snapshot, record);
                else desc += "\n\n[暂无已审阅的中文说明，保留英文]";
            }
            var values = record.Values.Select(c => c.Code + ": " + catalog.ChoiceLabel(snapshot.Context, name, "Value", c.Code, c.English, chinese && !record.Ambiguous, record.Fingerprint));
            var bits = record.Bits.Select(c => "bit " + c.Code + ": " + catalog.ChoiceLabel(snapshot.Context, name, "Bitmask", c.Code, c.English, chinese && !record.Ambiguous, record.Fingerprint));
            return new ParameterDescriptionText
            {
                Description = desc, Units = record.Units,
                Options = string.Join("\n", new[] { record.Range }.Concat(values).Concat(bits).Where(s => s.Length > 0)),
                Source = snapshot.Context.Family + " " + snapshot.Context.Version
                    + (snapshot.Partial ? (chinese ? "（离线摘录）" : " (offline subset)") : "")
                    + " [" + DisplayOrigin(snapshot.Origin, chinese) + "]\n"
                    + snapshot.SourceUri + "\nSHA-256: " + snapshot.SourceSha256
            };
        }
    }

    public sealed class Px4ParameterDescriptionCatalog
    {
        // This budget applies only to the build-time PX4 catalog in this assembly.
        private const int MaxBundledXmlCharacters = 35 * 1024 * 1024;

        public sealed class Release
        {
            private readonly XElement source;
            private readonly Lazy<Dictionary<string, XElement>> index;

            internal Release(XElement source, XElement[] records)
            {
                this.source = source;
                index = new Lazy<Dictionary<string, XElement>>(() =>
                {
                    var result = new Dictionary<string, XElement>(records.Length, StringComparer.Ordinal);
                    foreach (var record in records)
                    {
                        var name = (string)record.Attribute("name");
                        // Old inline catalogs use the first matching entry.
                        if (name != null && !result.ContainsKey(name)) result.Add(name, record);
                    }
                    return result;
                });
            }

            public string Key => (string)source.Attribute("tag") + "/" + (string)source.Attribute("target") + "/"
                + (string)source.Attribute("git");

            internal bool IsReferenceSource(XElement row)
            {
                var scope = (string)row.Attribute("scope");
                var digest = (string)source.Attribute("metadataSha256");
                return (scope == "PX4 默认包" || scope == "PX4 变体") &&
                    !string.IsNullOrEmpty(digest) && digest == (string)row.Attribute("sourceSha256") &&
                    (string)source.Attribute("target") == (string)row.Attribute("family") &&
                    (string)source.Attribute("tag") == (string)row.Attribute("version") &&
                    (string)source.Attribute("git") == (string)row.Attribute("git") &&
                    (string)source.Attribute("sourceUrl") == (string)row.Attribute("source");
            }

            public ParameterDescriptionText Present(string name, bool chinese)
            {
                if (name == null || !index.Value.TryGetValue(name, out var record)) return null;
                var description = (string)record.Element("english");
                if (chinese) description += "\n\n中文说明：\n" + (string)record.Element("chinese");
                return new ParameterDescriptionText(description, (string)record.Attribute("units"),
                    (string)record.Element("options"), Key + "\n" + (string)source.Attribute("sourceUrl")
                    + "\n参数元数据 SHA-256: " + (string)source.Attribute("metadataSha256"));
            }
        }

        private readonly XElement[] releases;
        private readonly Dictionary<string, Lazy<XElement[]>> parameterSets =
            new Dictionary<string, Lazy<XElement[]>>(StringComparer.Ordinal);
        private readonly IReadOnlyDictionary<string, XElement> parameterRecords;

        private readonly bool compactSlots;

        public Px4ParameterDescriptionCatalog(byte[] metadata)
            : this(new MemoryStream(metadata, writable: false), false)
        {
        }

        private Px4ParameterDescriptionCatalog(Stream input, bool bundled)
        {
            using (input)
            using (var reader = bundled
                ? ParameterDescriptionSnapshot.OpenXmlReader(input, MaxBundledXmlCharacters)
                : ParameterDescriptionSnapshot.OpenXmlReader(input, embedded: false))
            {
                reader.MoveToContent();
                var version = reader.GetAttribute("schemaVersion");
                compactSlots = version == "5";
                if (!bundled && !compactSlots)
                {
                    // Legacy standalone documents allow mixed layouts and arbitrary section order.
                    var root = XElement.Load(reader);
                    releases = root.Elements("release").ToArray();
                    if (version == "3" || version == "4")
                        parameterRecords = ReadRecordPool(root.Elements("parameterRecords").Elements("record"),
                            version == "4");
                    foreach (var set in root.Elements("parameterSets").Elements("parameterSet"))
                        AddParameterSet(set);
                    return;
                }

                // Stream both embedded catalogs and standalone schema 5, one ordered set at a time.
                if (!reader.IsStartElement("px4ParameterDescriptions", "") || (version != "4" && !compactSlots))
                    throw new InvalidDataException("Expected PX4 schema 4 or 5.");
                reader.ReadStartElement();
                var identities = new List<XElement>();
                while (reader.IsStartElement("release", ""))
                    identities.Add((XElement)XNode.ReadFrom(reader));
                releases = identities.ToArray();
                if (!reader.IsStartElement("parameterRecords", "")) throw new InvalidDataException("Missing record pool.");
                var pool = (XElement)XNode.ReadFrom(reader);
                parameterRecords = ReadRecordPool(pool.Elements("record"), true);
                reader.ReadStartElement("parameterSets", "");
                while (reader.IsStartElement("parameterSet", ""))
                    AddParameterSet((XElement)XNode.ReadFrom(reader));
                reader.ReadEndElement();
                reader.ReadEndElement();
                reader.MoveToContent();
                // Schema 5 releases only use sets, which now hold the resolved records.
                if (compactSlots) parameterRecords = null;
            }
        }

        private static string CanonicalRecord(XElement record) =>
            record.ToString(SaveOptions.DisableFormatting).Replace("\r\n", "\n");

        private IReadOnlyDictionary<string, XElement> ReadRecordPool(IEnumerable<XElement> definitions, bool shortReferences)
        {
            var records = new Dictionary<string, XElement>(StringComparer.Ordinal);
            foreach (var group in definitions.GroupBy(definition => (string)definition.Attribute("id"), StringComparer.Ordinal))
            {
                if (string.IsNullOrEmpty(group.Key) || group.Count() != 1) continue;
                if (shortReferences && (!int.TryParse(group.Key, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ||
                    group.Key != index.ToString(CultureInfo.InvariantCulture))) continue;
                var definition = group.First();
                var digest = shortReferences ? (string)definition.Attribute("sha256") : group.Key;
                var children = definition.Elements().ToArray();
                if (children.Length != 1) continue;

                var record = children[0];
                if (record.Name == "param" && !string.IsNullOrEmpty((string)record.Attribute("name")) &&
                    record.Attribute("recordRef") == null &&
                    digest == ParameterDescriptionCatalog.Hash(Encoding.UTF8.GetBytes(CanonicalRecord(record))))
                {
                    // Schema 5 stores the decimal ID and original name as a single ordinal key.
                    // Build it once per definition, never split or normalize incoming references.
                    var key = compactSlots ? group.Key + ":" + (string)record.Attribute("name") : group.Key;
                    records.Add(key, record);
                }
            }
            return records;
        }

        private XElement ResolveRecord(XElement slot)
        {
            if (compactSlots)
            {
                if (slot.Name == "param") return slot.Attribute("recordRef") == null ? slot : null;
                if (slot.Name != "r" || slot.HasAttributes || !(slot.FirstNode is XText text) ||
                    text.NodeType != XmlNodeType.Text || text != slot.LastNode) return null;
                return parameterRecords.TryGetValue(text.Value, out var entry) ? entry : null;
            }

            var reference = (string)slot.Attribute("recordRef");
            if (reference == null) return slot;
            return parameterRecords != null && !slot.Nodes().Any() && slot.Attributes().Count() == 2 &&
                parameterRecords.TryGetValue(reference, out var record) &&
                (string)record.Attribute("name") == (string)slot.Attribute("name") ? record : null;
        }

        private void AddParameterSet(XElement set)
        {
            var id = (string)set.Attribute("id");
            if (string.IsNullOrEmpty(id)) return;
            if (parameterSets.ContainsKey(id) || !set.HasElements ||
                (!compactSlots && set.Elements().Any(slot => slot.Name != "param")))
            {
                parameterSets[id] = null;
                return;
            }

            var records = GetParameterRecords(set);
            if (records == null)
            {
                parameterSets[id] = null;
                return;
            }
            // Unlink single-use records so their parent cannot retain all the reference slots.
            set.RemoveNodes();
            // Validate the original ordered full-record digest once, before the first use
            // of this set. An invalid set must never become a selectable release.
            parameterSets[id] = new Lazy<XElement[]>(() =>
                id == ParameterDescriptionCatalog.Hash(Encoding.UTF8.GetBytes(
                    string.Concat(records.Select(CanonicalRecord)))) ? records : null);
        }

        private XElement[] GetParameterRecords(XElement parameters)
        {
            var slots = compactSlots ? parameters.Elements() : parameters.Elements("param");
            var records = slots.Select(ResolveRecord).ToArray();
            if (records.Any(record => record == null)) return null;
            if (parameterRecords != null &&
                records.Select(record => (string)record.Attribute("name")).Distinct(StringComparer.Ordinal).Count() != records.Length)
                return null;
            return records;
        }

        private Release ResolveParameters(XElement identity)
        {
            if (identity == null) return null;
            var reference = (string)identity.Attribute("parametersRef");
            XElement[] records;
            if (reference != null)
            {
                if (identity.HasElements || !parameterSets.TryGetValue(reference, out var set)) return null;
                records = set?.Value;
            }
            else
                records = compactSlots ? null : GetParameterRecords(identity);
            return records == null ? null : new Release(identity, records);
        }

        public static Px4ParameterDescriptionCatalog LoadBundled()
        {
            const string name = "MissionPlanner.Utilities.ParameterDescriptions.px4.xml";
            using (var resource = typeof(Px4ParameterDescriptionCatalog).Assembly.GetManifestResourceStream(name))
            {
                if (resource == null) throw new InvalidDataException("Missing parameter description resource: " + name);
                return new Px4ParameterDescriptionCatalog(new GZipStream(resource, CompressionMode.Decompress), true);
            }
        }

        public Release Identify(uint flightVersion, byte[] build, ushort vendor, ushort product,
            uint boardVersion, string metadataUri, uint metadataCrc)
        {
            if (build == null || build.Length != 8 || build[0] != 0 || build[1] != 0 || build[2] != 0 ||
                metadataCrc == 0 || metadataUri != "mftp://etc/extras/component_general.json.xz")
                return null;
            // Official NuttX builds report the first five Git bytes in reverse order after the vendor version.
            var prefix = BitConverter.ToString(build.Skip(3).Reverse().ToArray()).Replace("-", "");
            var match = releases.SingleOrDefault(r => r.Attribute("autopilotVersionBytes") == null &&
                (uint)r.Attribute("versionCode") == flightVersion && (uint)r.Attribute("vendorId") == vendor &&
                (uint)r.Attribute("productId") == product && (uint)r.Attribute("boardVersion") == boardVersion &&
                ((uint)r.Attribute("generalCrc") == metadataCrc || (uint?)r.Attribute("wireCrc") == metadataCrc) &&
                ((string)r.Attribute("git")).StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            return ResolveParameters(match);
        }

        public Release IdentifyLegacy(uint flightVersion, byte[] build, ushort vendor, ushort product, uint boardVersion)
        {
            if (build == null || build.Length != 8 || vendor == 0 || product == 0 || boardVersion == 0)
                return null;

            // These stock boards predate component metadata. Admit only their exact published
            // identity, including all eight bytes in the wire layout used by that release.
            var wire = BitConverter.ToString(build).Replace("-", "");
            var match = releases.SingleOrDefault(r => r.Attribute("autopilotVersionBytes") != null &&
                (uint)r.Attribute("versionCode") == flightVersion && (uint)r.Attribute("vendorId") == vendor &&
                (uint)r.Attribute("productId") == product && (uint)r.Attribute("boardVersion") == boardVersion &&
                string.Equals((string)r.Attribute("autopilotVersionBytes"), wire, StringComparison.OrdinalIgnoreCase));
            return ResolveParameters(match);
        }
    }

    /// <summary>Version-scoped, validated disk cache. Network failure keeps the previous good file.</summary>
    public sealed class ParameterDescriptionStore
    {
        private readonly string directory;
        private readonly byte[] bundle;
        private readonly byte[] simulatorBundle;
        private readonly ConcurrentDictionary<Tuple<string, string, int, string>, Lazy<ParameterDescriptionSnapshot>> simulatorReleases =
            new ConcurrentDictionary<Tuple<string, string, int, string>, Lazy<ParameterDescriptionSnapshot>>();
        private readonly ConcurrentDictionary<Tuple<string, string>, Lazy<XElement>> bundledReleases =
            new ConcurrentDictionary<Tuple<string, string>, Lazy<XElement>>();
        private readonly Func<Uri, CancellationToken, Task<byte[]>> fetch;
        private readonly Func<DateTime> utcNow;
        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private static readonly HttpClient Client = new HttpClient();

        public ParameterDescriptionStore(string directory, byte[] bundle,
            Func<Uri, CancellationToken, Task<byte[]>> fetch = null, Func<DateTime> utcNow = null)
            : this(directory, bundle, fetch, utcNow, null)
        {
        }

        public ParameterDescriptionStore(string directory, byte[] bundle,
            Func<Uri, CancellationToken, Task<byte[]>> fetch, Func<DateTime> utcNow, byte[] simulatorBundle)
        {
            this.directory = directory;
            this.bundle = bundle;
            this.simulatorBundle = simulatorBundle;
            this.fetch = fetch ?? Download;
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        private static async Task<byte[]> Download(Uri uri, CancellationToken token)
        {
            using (var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var output = new MemoryStream())
                {
                    var buffer = new byte[81920];
                    int count;
                    while ((count = await input.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false)) > 0)
                    {
                        if (output.Length + count > 24 * 1024 * 1024) throw new InvalidDataException("Parameter metadata is too large.");
                        output.Write(buffer, 0, count);
                    }
                    return output.ToArray();
                }
            }
        }

        private XElement FindRelease(ParameterDescriptionContext context)
        {
            if (context == null || bundle == null) return null;

            return bundledReleases.GetOrAdd(Tuple.Create(context.Family, context.Version),
                scope => new Lazy<XElement>(() => ReadRelease(bundle, scope.Item1, scope.Item2))).Value;
        }

        private ParameterDescriptionSnapshot FindSimulator(ParameterDescriptionContext context)
        {
            if (simulatorBundle == null || context == null || !context.SimulatorFirmwareType.HasValue) return null;
            return simulatorReleases.GetOrAdd(Tuple.Create(context.Family, context.Version, context.SimulatorFirmwareType.Value,
                context.ReportedGitSha), scope => new Lazy<ParameterDescriptionSnapshot>(() => ReadSimulator(context,
                    ReadRelease(simulatorBundle, scope.Item1, scope.Item2, scope.Item3, scope.Item4)))).Value;
        }

        private static XElement ReadRelease(byte[] data, string family, string version, int? firmwareType = null, string build = null)
        {
            // Current simulator bundles index the complete source identity. Older bundles are XML or gzip.
            if (firmwareType.HasValue && data.Length >= 4 && data[0] == 'P' && data[1] == 'K')
            {
                var prefix = string.Join("/", family, version, firmwareType.Value.ToString(CultureInfo.InvariantCulture), build);
                using (var archive = new ZipArchive(new MemoryStream(data, writable: false), ZipArchiveMode.Read))
                {
                    var matches = archive.Entries.Where(e => e.FullName.StartsWith(prefix, StringComparison.Ordinal)).Take(2).ToArray();
                    if (matches.Length == 0) return null;
                    if (matches.Length != 1) throw new InvalidDataException("Ambiguous simulator firmware identity.");
                    using (var input = matches[0].Open())
                    using (var reader = ParameterDescriptionSnapshot.OpenXmlReader(input, embedded: true))
                    {
                        var selected = XDocument.Load(reader).Root;
                        if (selected?.Name != "release" || matches[0].FullName != string.Join("/",
                            (string)selected.Attribute("family"), (string)selected.Attribute("version"),
                            (string)selected.Attribute("firmwareType"), (string)selected.Attribute("gitSha")))
                            throw new InvalidDataException("Simulator index and release identity differ.");
                        return selected;
                    }
                }
            }

            XElement release = null;
            using (var stream = ParameterDescriptionSnapshot.OpenDescriptionStream(data, embedded: true))
            using (var reader = firmwareType.HasValue
                ? ParameterDescriptionSnapshot.OpenXmlReader(stream, embedded: true)
                : ParameterDescriptionSnapshot.OpenXmlReader(stream, ParameterDescriptionSnapshot.MaxFormalBundleCharacters))
            {
                reader.MoveToContent();
                while (!reader.EOF)
                {
                    if (reader.NodeType != XmlNodeType.Element || reader.Depth != 1)
                    {
                        reader.Read();
                        continue;
                    }

                    if ((release == null || firmwareType.HasValue) && reader.LocalName == "release" && reader.NamespaceURI.Length == 0
                        && reader.GetAttribute("family") == family && reader.GetAttribute("version") == version
                        && (!firmwareType.HasValue || (reader.GetAttribute("firmwareType") == firmwareType.Value.ToString(CultureInfo.InvariantCulture)
                            && (reader.GetAttribute("gitSha") ?? "").StartsWith(build, StringComparison.Ordinal))))
                    {
                        if (release != null) throw new InvalidDataException("Ambiguous simulator firmware identity.");
                        using (var subtree = reader.ReadSubtree())
                            release = XElement.Load(subtree);
                    }

                    // Validate the whole XML document, but materialize only the requested release.
                    reader.Skip();
                }
            }

            return release;
        }

        public ParameterDescriptionContext IdentifyFirmware(string firmware, string banner, Version version, byte[] reportedBuild)
        {
            return IdentifyFirmware(firmware, banner, version, reportedBuild, false);
        }

        public ParameterDescriptionContext IdentifyFirmware(string firmware, string banner, Version version, byte[] reportedBuild,
            bool primaryVersionMessage)
        {
            if (primaryVersionMessage && simulatorBundle != null)
            {
                var simulator = ParameterDescriptionContext.TryCreateSimulator(firmware, banner, version, reportedBuild);
                if (FindSimulator(simulator) != null) return simulator;
            }
            var exact = ParameterDescriptionContext.TryCreateWithBuild(firmware, banner, version, reportedBuild);
            if (exact != null || reportedBuild == null) return exact;

            // Historical reconstructions use the consensus on the official version even if build information is unavailable.
            var versionOnly = ParameterDescriptionContext.TryCreate(firmware, banner, version);
            return (string)FindRelease(versionOnly)?.Attribute("sourceKind") == "reconstructed" ? versionOnly : null;
        }

        public ParameterDescriptionSnapshot Bundled(ParameterDescriptionContext context)
        {
            return context?.SimulatorFirmwareType.HasValue == true
                ? FindSimulator(context) : ReadBundled(context, FindRelease(context));
        }

        private static ParameterDescriptionSnapshot ReadSimulator(ParameterDescriptionContext context, XElement release)
        {
            if (release == null) return null;
            var gitSha = (string)release.Attribute("gitSha");
            var digest = (string)release.Attribute("sourceSha256");
            var source = (string)release.Attribute("sourceUrl");
            var origin = (string)release.Attribute("sourceKind");
            if ((origin != "simulator-from-source" && origin != "field-from-source") ||
                !Regex.IsMatch(gitSha ?? "", "^[0-9a-f]{40}$") ||
                source != "https://github.com/ArduPilot/ardupilot/tree/" + gitSha ||
                !Regex.IsMatch(digest ?? "", "^[0-9a-f]{64}$") ||
                !Regex.IsMatch((string)release.Attribute("inputClosureSha256") ?? "", "^[0-9a-f]{64}$"))
                throw new InvalidDataException("Invalid simulator metadata identity.");

            var snapshot = ParameterDescriptionSnapshot.Parse(release.Element("paramfile"), Enumerable.Empty<XComment>(),
                context, context.VehicleName, (string)release.Attribute("partial") == "true", digest, gitSha);
            if (snapshot.GitSha != gitSha || !snapshot.MatchesReportedBuild)
                throw new InvalidDataException("Simulator metadata does not match the reported build.");
            snapshot.SourceUri = new Uri(source);
            snapshot.Origin = origin;
            snapshot.SourceTranslations = new ParameterDescriptionCatalog(release.Element("parameterTranslations"));
            return snapshot;
        }

        private static ParameterDescriptionSnapshot ReadBundled(ParameterDescriptionContext context, XElement release)
        {
            var paramfile = release?.Element("paramfile");
            if (paramfile == null) return null;
            var sourceUri = new Uri((string)release.Attribute("sourceUrl"));
            var digest = (string)release.Attribute("sourceSha256");
            var gitSha = (string)release.Attribute("gitSha");
            var sourceKind = (string)release.Attribute("sourceKind");
            var vehicleName = context.VehicleName;

            if (sourceKind == "reconstructed")
            {
                const string archive = "https://codeload.github.com/ArduPilot/ardupilot/tar.gz/";
                if (!Regex.IsMatch(gitSha ?? "", "^[0-9a-f]{40}$") || sourceUri.AbsoluteUri != archive + gitSha
                    || !Regex.IsMatch(digest ?? "", "^[0-9a-f]{64}$") || paramfile.Element("firmware") != null)
                    throw new InvalidDataException("Invalid reconstructed metadata identity.");

                // The reconstruction commit identifies its source. The firmware itself is selected by its stable version.
                if (context.Family == "Rover" && paramfile.Element("vehicles")?.Elements("parameters")
                    .Any(p => (string)p.Attribute("name") == "APMrover2") == true)
                    vehicleName = "APMrover2";
            }
            else if (sourceKind != null || !context.SourceUris.Contains(sourceUri))
            {
                throw new InvalidDataException("Unrecognized bundled metadata source.");
            }

            var snapshot = ParameterDescriptionSnapshot.Parse(paramfile, Enumerable.Empty<XComment>(),
                context, vehicleName, sourceKind == null, digest, gitSha);
            snapshot.SourceUri = sourceUri;
            snapshot.IsReconstructed = sourceKind == "reconstructed";
            snapshot.Origin = sourceKind ?? "bundled";
            return snapshot;
        }

        // Opt-in local tracing. Never include exception text, paths, URIs, or metadata.
        [EventSource(Name = "MissionPlanner-ParameterDescriptions")]
        private sealed class LoadEvents : EventSource
        {
            internal static readonly LoadEvents Instance = new LoadEvents();

            [Event(1, Level = EventLevel.Warning)]
            public void LoadFailure(string stage, string reason) => WriteEvent(1, stage, reason);
        }

        private static void ReportLoadFailure(string stage, Exception error)
        {
            if (!LoadEvents.Instance.IsEnabled()) return;
            var reason = error is HttpRequestException ? "http"
                : error is OperationCanceledException ? "canceled"
                : error is UnauthorizedAccessException ? "access"
                : error is XmlException ? "xml"
                : error is InvalidDataException ? "invalid-data" : "io";
            LoadEvents.Instance.LoadFailure(stage, reason);
        }

        public async Task<ParameterDescriptionSnapshot> LoadAsync(ParameterDescriptionContext context)
        {
            if (context == null) return null;
            if (context.SimulatorFirmwareType.HasValue) return FindSimulator(context);
            var release = FindRelease(context);
            if ((string)release?.Attribute("sourceKind") == "reconstructed") return ReadBundled(context, release);
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                var releaseDirectory = Path.Combine(directory, context.Family, context.Version);
                var pointer = Path.Combine(releaseDirectory, "current.txt");
                ParameterDescriptionSnapshot cached = null;
                ParameterDescriptionSnapshot mismatched = null;
                try
                {
                    if (File.Exists(pointer))
                    {
                        var identity = File.ReadAllLines(pointer);
                        Uri sourceUri;
                        if (identity.Length != 2 || !Regex.IsMatch(identity[0], "^[0-9a-f]{64}$") || !Uri.TryCreate(identity[1], UriKind.Absolute, out sourceUri) || !context.SourceUris.Contains(sourceUri))
                            throw new InvalidDataException("Cache source identity is invalid.");
                        var bytes = File.ReadAllBytes(Path.Combine(releaseDirectory, identity[0] + ".apm.pdef.xml"));
                        if (ParameterDescriptionCatalog.Hash(bytes) != identity[0]) throw new InvalidDataException("Cache fingerprint does not match.");
                        cached = ParseValidated(bytes, context, sourceUri);
                        cached.Origin = "cache";
                    }
                    if (cached != null && cached.MatchesReportedBuild && File.GetLastWriteTimeUtc(pointer).AddDays(7) > utcNow()) return cached;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is XmlException || ex is InvalidDataException)
                {
                    ReportLoadFailure("cache-read", ex);
                }
                foreach (var sourceUri in context.SourceUris)
                {
                    try
                    {
                        byte[] bytes;
                        using (var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(8))) bytes = await fetch(sourceUri, cancel.Token).ConfigureAwait(false);
                        // Validate the complete document before replacing anything on disk.
                        var snapshot = ParseValidated(bytes, context, sourceUri);
                        snapshot.Origin = "network";
                        if (!snapshot.MatchesReportedBuild) { mismatched = snapshot; continue; }
                        try
                        {
                            Directory.CreateDirectory(releaseDirectory);
                            // Retain each valid source revision under its own digest. Advance the pointer last.
                            WriteAtomic(Path.Combine(releaseDirectory, snapshot.SourceSha256 + ".apm.pdef.xml"), bytes);
                            WriteAtomic(pointer, Encoding.UTF8.GetBytes(snapshot.SourceSha256 + "\n" + sourceUri.AbsoluteUri));
                            File.SetLastWriteTimeUtc(pointer, utcNow());
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                        {
                            ReportLoadFailure("cache-write", ex);
                        }
                        return snapshot;
                    }
                    catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is IOException || ex is UnauthorizedAccessException || ex is XmlException || ex is InvalidDataException)
                    {
                        ReportLoadFailure("refresh", ex);
                    }
                }
                if (cached != null) cached.Origin = "cache; refresh unavailable";
                var bundled = ReadBundled(context, release);
                if (cached != null && cached.MatchesReportedBuild) return cached;
                if (bundled != null && bundled.MatchesReportedBuild) return bundled;
                return mismatched ?? cached ?? bundled;
            }
            finally { gate.Release(); }
        }

        private static void WriteAtomic(string path, byte[] bytes)
        {
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".new";
            try
            {
                File.WriteAllBytes(temporary, bytes);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { try { File.Delete(temporary); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
        }

        private ParameterDescriptionSnapshot ParseValidated(byte[] bytes, ParameterDescriptionContext context, Uri sourceUri)
        {
            // Older official files omit the commit SHA. Only supplement it when their complete bytes
            // match a bundled, pinned source digest whose release tag was independently resolved.
            var pinned = FindRelease(context);
            var digest = ParameterDescriptionCatalog.Hash(bytes);
            var snapshot = ParameterDescriptionSnapshot.Parse(bytes, context, false, digest,
                (string)pinned?.Attribute("sourceSha256") == digest ? (string)pinned.Attribute("gitSha") : null);
            // The firmware-server fallback must identify its release/build in the document itself.
            // A version-looking URL alone is insufficient, including when a server redirects it.
            if (sourceUri != context.SourceUri && !snapshot.HasReleaseProvenance)
                throw new InvalidDataException("Fallback metadata lacks release provenance.");
            snapshot.SourceUri = sourceUri;
            return snapshot;
        }
    }
}
