using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using MissionPlanner.Utilities;

namespace MissionPlanner
{
    // A context belongs to one continuous replay interval of one TLog.
    internal sealed class Px4EventPlayback
    {
        private const int SequenceWindow = 64;
        private readonly string logPath;
        private readonly Dictionary<uint, Source> sources = new Dictionary<uint, Source>();
        private readonly MessageDisplayContext translations = new MessageDisplayContext();
        private bool catalogChecked;
        private Px4EventCatalog catalog;
        private readonly Dictionary<uint, Px4EventCatalog> cachedCatalogs = new Dictionary<uint, Px4EventCatalog>();

        internal Px4EventPlayback(Stream stream)
        {
            logPath = (stream as FileStream)?.Name;
        }

        internal string Translation(List<(DateTime time, string message, byte severity)> source,
            (DateTime time, string message, byte severity) row) => translations.ReviewedSuffix(source, row);

        internal void RememberTranslation(List<(DateTime time, string message, byte severity)> source,
            (DateTime time, string message, byte severity) row, Func<string> translation)
        {
            if (translation != null)
                translations.RememberReviewed(source, row, translation);
        }

        private sealed class Source
        {
            internal bool HeartbeatSeen;
            internal bool IsPx4;
            internal uint? CatalogCrc;
            internal bool HasSequence;
            internal ushort LatestSequence;
            internal ulong RecentSequences;

            internal bool ObserveSequence(ushort sequence)
            {
                if (!HasSequence)
                {
                    HasSequence = true;
                    LatestSequence = sequence;
                    RecentSequences = 1;
                    return true;
                }

                int forward = unchecked((ushort)(sequence - LatestSequence));
                if (forward > 0 && forward < 0x8000)
                {
                    RecentSequences = forward < SequenceWindow ? (RecentSequences << forward) | 1UL : 1UL;
                    LatestSequence = sequence;
                    return true;
                }

                int age = unchecked((ushort)(LatestSequence - sequence));
                if (age >= SequenceWindow || (RecentSequences & (1UL << age)) != 0)
                    return false;
                RecentSequences |= 1UL << age;
                return true;
            }
        }

        internal (string message, byte severity, Func<string> translation) Observe(MAVLink.MAVLinkMessage packet, uint gcsSystem)
        {
            if (packet.compid != (byte)MAVLink.MAV_COMPONENT.MAV_COMP_ID_AUTOPILOT1 || packet.sysid == 0)
                return default;

            var id = (MAVLink.MAVLINK_MSG_ID)packet.msgid;
            if (id != MAVLink.MAVLINK_MSG_ID.HEARTBEAT && id != MAVLink.MAVLINK_MSG_ID.COMPONENT_METADATA &&
                id != MAVLink.MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE && id != MAVLink.MAVLINK_MSG_ID.EVENT)
                return default;

            if (!sources.TryGetValue(packet.sysid, out var source))
                sources[packet.sysid] = source = new Source();

            switch (id)
            {
                case MAVLink.MAVLINK_MSG_ID.HEARTBEAT:
                    bool px4 = IsPx4Heartbeat(packet);
                    if (source.HeartbeatSeen && source.IsPx4 != px4)
                        sources[packet.sysid] = source = new Source();
                    source.HeartbeatSeen = true;
                    source.IsPx4 = px4;
                    return default;

                case MAVLink.MAVLINK_MSG_ID.COMPONENT_METADATA:
                    source.CatalogCrc = ReadCatalogCrc(packet);
                    return default;

                case MAVLink.MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE:
                    var sequence = packet.ToStructure<MAVLink.mavlink_current_event_sequence_t>();
                    if ((sequence.flags & (byte)MAVLink.MAV_EVENT_CURRENT_SEQUENCE_FLAGS.RESET) != 0)
                        sources[packet.sysid] = new Source();
                    // Replay only has the captured packets. A sequence announcement is not an event,
                    // and the first event after PX4's initial RESET may use the same sequence number.
                    return default;

                case MAVLink.MAVLINK_MSG_ID.EVENT:
                    return FormatEvent(packet, source, gcsSystem);

                default:
                    return default;
            }
        }

        private (string message, byte severity, Func<string> translation) FormatEvent(
            MAVLink.MAVLinkMessage packet, Source source, uint gcsSystem)
        {
            var item = packet.ToStructure<MAVLink.mavlink_event_t>();
            if (!source.ObserveSequence(item.sequence) || (source.HeartbeatSeen && !source.IsPx4))
                return default;

            Px4EventCatalog match = null;
            if (source.IsPx4 && source.CatalogCrc.HasValue && IsVisible(item, gcsSystem))
            {
                if (!catalogChecked)
                {
                    catalogChecked = true;
                    catalog = Px4EventCatalog.Open(logPath);
                }
                uint crc = source.CatalogCrc.Value;
                if (catalog?.GeneralCrc == crc)
                    match = catalog;
                else if (!cachedCatalogs.TryGetValue(crc, out match))
                    cachedCatalogs[crc] = match = Px4EventCatalog.OpenCached(crc) ??
                                                  Px4EventCatalog.OpenBundledReplay(crc);
            }
            var display = Describe(packet, item, gcsSystem, source.IsPx4, match);
            return (display.message, display.severity, display.listSuffix);
        }

        internal static bool IsPx4Heartbeat(MAVLink.MAVLinkMessage packet)
        {
            var heartbeat = packet.ToStructure<MAVLink.mavlink_heartbeat_t>();
            return heartbeat.autopilot == (byte)MAVLink.MAV_AUTOPILOT.PX4 && heartbeat.type != (byte)MAVLink.MAV_TYPE.GCS;
        }

        internal static uint? ReadCatalogCrc(MAVLink.MAVLinkMessage packet)
        {
            var metadata = packet.ToStructure<MAVLink.mavlink_component_metadata_t>();
            string uri = Encoding.ASCII.GetString(metadata.uri).TrimEnd('\0');
            return uri == Px4EventCatalog.ComponentUri && metadata.file_crc != 0 ? (uint?)metadata.file_crc : null;
        }

        private static bool IsVisible(MAVLink.mavlink_event_t item, uint gcsSystem) =>
            (item.log_levels & 0x0f) <= (byte)MAVLink.MAV_SEVERITY.DEBUG &&
            (item.destination_system == 0 || item.destination_system == gcsSystem) &&
            (item.destination_component == 0 ||
             item.destination_component == (byte)MAVLink.MAV_COMPONENT.MAV_COMP_ID_MISSIONPLANNER);

        internal static (string message, byte severity, string translation, Func<string> listSuffix) Describe(
            MAVLink.MAVLinkMessage packet, MAVLink.mavlink_event_t item, uint gcsSystem, bool isPx4,
            Px4EventCatalog catalog)
        {
            if (!IsVisible(item, gcsSystem))
                return default;

            byte severity = (byte)(item.log_levels & 0x0f);
            var from = string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}",
                isPx4 ? "PX4" : "MAVLink", packet.sysid, packet.compid);
            if (catalog != null)
            {
                var entry = catalog.Format(item.id, item.arguments);
                if (!string.IsNullOrEmpty(entry.message))
                {
                    string group = entry.group == "arming_check" ? " arming check" :
                        entry.group == "health" ? " health check" : "";
                    var speechKey = LegacySpeechKey(entry.name, entry.message);
                    Func<string> listSuffix = speechKey != null
                        ? (Func<string>)(() => UiText.Translate(speechKey))
                        : Px4EventDisplay.CreateSuffix(catalog, item.id, severity, entry);
                    return ($"[{from}{group}] {entry.message}", severity, speechKey, listSuffix);
                }
            }
            return ($"[{from}] EVENT 0x{item.id:X8}", severity, null, null);
        }

        private static string LegacySpeechKey(string name, string message)
        {
            // Reviewed phrases actually observed in the 1.17.0 PX4 trace. The original
            // English remains the message text, including in copy and raw display.
            switch (name)
            {
                case "check_modes_local_pos" when message == "Navigation error: No valid position estimate":
                case "check_modes_global_pos" when message == "Navigation error: No valid global position estimate":
                case "check_modes_mission" when message == "No valid mission available":
                case "check_modes_offboard_signal" when message == "No offboard signal":
                case "check_modes_manual_control" when message == "No manual control input":
                case "check_rc_dl_no_dllink" when message == "No connection to the ground control station":
                    return message;
                default:
                    return null;
            }
        }
    }
}
