using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static readonly Regex Px4BatterySpeechMode = new Regex(
            @"\ABattery ([1-4]) is in (auto discharging|hot-swap|unknown) mode!\t\z", RegexOptions.CultureInvariant);

        internal string TranslatePx4BatterySpeech(List<(DateTime time, string message, byte severity)> list,
            MAVLink.mavlink_statustext_t text, string raw)
        {
            // These BatteryChecks texts fit in one terminated chunk. Do not accept
            // expired fragments or text with hidden bytes after its terminator.
            if (text.chunk_seq != 0 || text.text == null || Array.IndexOf(text.text, (byte)0) != raw.Length ||
                Array.FindIndex(text.text, raw.Length + 1, value => value != 0) != -1)
                return null;

            lock (list)
            {
                if (!TryGetVerifiedState(list, out var state) || state.Heartbeat != Family.Px4 ||
                    !IsEarlierPx4DiagnosticSource(state))
                    return null;

                var tag = HistoricalPx4SourceTag(state.Version);
                return Px4BatterySpeechText(tag, raw, text.severity);
            }
        }

        // Commander BatteryChecks in the pinned 1.14.0–1.18.0 tags. 1.16.1-rc2
        // shares the checked 1.16.1 source. BatteryStatus reduces the instance count at 1.17.
        private static string Px4BatterySpeechText(uint tag, string raw, byte severity)
        {
            if (!((tag >= 0x010e00 && tag <= 0x010e04) || (tag >= 0x010f00 && tag <= 0x010f04) ||
                  (tag >= 0x011000 && tag <= 0x011002) || tag == 0x011100 || tag == 0x011200))
                return null;

            const byte critical = (byte)MAVLink.MAV_SEVERITY.CRITICAL;
            const byte emergency = (byte)MAVLink.MAV_SEVERITY.EMERGENCY;
            bool legacyBattery = tag < 0x011000;
            bool fourBatteries = tag < 0x011100;

            if (severity == critical)
            {
                if (raw == "Preflight Fail: Battery unhealthy")
                    return ReviewedLiteral(raw);

                var connection = Px4BatteryConnection.Match(raw);
                if (connection.Success && (fourBatteries || connection.Groups[1].Value != "4"))
                {
                    var status = connection.Groups[2].Value;
                    if (status == "disconnected" || !legacyBattery)
                        return ReviewedFormat("Battery {0} " + status + "\t", connection.Groups[1].Value)();
                }

                if (legacyBattery)
                {
                    var mode = Px4BatterySpeechMode.Match(raw);
                    if (mode.Success)
                        return ReviewedFormat("Battery {0} is in " + mode.Groups[2].Value + " mode!\t",
                            mode.Groups[1].Value)();
                }
            }

            if (legacyBattery)
            {
                string low = tag < 0x010f00 ? "Preflight Fail: low battery\t" : "Low battery level\t";
                if (severity == emergency && raw == low)
                    return ReviewedLiteral(raw);
            }
            else
            {
                byte dischargeSeverity = fourBatteries ? emergency : critical;
                if ((severity == dischargeSeverity && (raw == "Low battery\t" || raw == "Critical battery\t")) ||
                    (severity == emergency && raw == "Emergency battery level\t"))
                    return ReviewedLiteral(raw);
            }

            if (severity != emergency)
                return null;

            var fault = Px4PowertrainFault.Match(raw);
            var number = fault.Groups["battery"];
            if (!number.Success || (!fourBatteries && number.Value == "4"))
                return null;
            string reason = fault.Groups["reason"].Value;
            string action = fault.Groups["action"].Value;
            if (!(legacyBattery ? IsPx4BatteryFaultReason(Px4Release1150, reason) : Px4BatteryFaultReasons.Contains(reason)) ||
                (action.Length != 0 && action != "Land now!"))
                return null;

            return AppendPx4FaultAction(ReviewedFormat("Battery {0}: " + reason + ".", number.Value), action)();
        }
    }
}
