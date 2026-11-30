using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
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
        private readonly ConditionalWeakTable<string, string> translations = new ConditionalWeakTable<string, string>();
        private bool catalogChecked;
        private Px4EventCatalog catalog;

        internal Px4EventPlayback(Stream stream)
        {
            logPath = (stream as FileStream)?.Name;
        }

        internal string Translation(string message) =>
            message != null && translations.TryGetValue(message, out var key) ? UiText.Translate(key) : null;

        internal void RememberTranslation(string message, string translation)
        {
            if (translation != null)
                translations.Add(message, translation);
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

        internal (string message, byte severity, string translation) Observe(MAVLink.MAVLinkMessage packet, uint gcsSystem)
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
                    var heartbeat = packet.ToStructure<MAVLink.mavlink_heartbeat_t>();
                    bool px4 = heartbeat.autopilot == (byte)MAVLink.MAV_AUTOPILOT.PX4 &&
                               heartbeat.type != (byte)MAVLink.MAV_TYPE.GCS;
                    if (source.HeartbeatSeen && source.IsPx4 != px4)
                        sources[packet.sysid] = source = new Source();
                    source.HeartbeatSeen = true;
                    source.IsPx4 = px4;
                    return default;

                case MAVLink.MAVLINK_MSG_ID.COMPONENT_METADATA:
                    var metadata = packet.ToStructure<MAVLink.mavlink_component_metadata_t>();
                    string uri = Encoding.ASCII.GetString(metadata.uri).TrimEnd('\0');
                    source.CatalogCrc = uri == Px4EventCatalog.ComponentUri && metadata.file_crc != 0
                        ? (uint?)metadata.file_crc : null;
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

        private (string message, byte severity, string translation) FormatEvent(
            MAVLink.MAVLinkMessage packet, Source source, uint gcsSystem)
        {
            var item = packet.ToStructure<MAVLink.mavlink_event_t>();
            byte severity = (byte)(item.log_levels & 0x0f);
            if (!source.ObserveSequence(item.sequence) || severity > (byte)MAVLink.MAV_SEVERITY.DEBUG ||
                (source.HeartbeatSeen && !source.IsPx4) ||
                (item.destination_system != 0 && item.destination_system != gcsSystem) ||
                (item.destination_component != 0 &&
                 item.destination_component != (byte)MAVLink.MAV_COMPONENT.MAV_COMP_ID_MISSIONPLANNER))
                return default;

            var from = string.Format(CultureInfo.InvariantCulture, "{0} {1}/{2}",
                source.IsPx4 ? "PX4" : "MAVLink", packet.sysid, packet.compid);
            if (source.IsPx4 && source.CatalogCrc.HasValue)
            {
                if (!catalogChecked)
                {
                    catalogChecked = true;
                    catalog = Px4EventCatalog.Open(logPath);
                }

                if (catalog?.GeneralCrc == source.CatalogCrc)
                {
                    var entry = catalog.Format(item.id, item.arguments);
                    if (!string.IsNullOrEmpty(entry.message))
                    {
                        string group = entry.group == "arming_check" ? " arming check" :
                            entry.group == "health" ? " health check" : "";
                        return ($"[{from}{group}] {entry.message}", severity, TranslationKey(entry.name, entry.message));
                    }
                }
            }
            return ($"[{from}] EVENT 0x{item.id:X8}", severity, null);
        }

        private static string TranslationKey(string name, string message)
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
