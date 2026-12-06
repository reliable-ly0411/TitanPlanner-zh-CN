using System;
using System.Collections.Generic;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private const string Px4HoldDelayKey = "Failsafe activated: entering Hold for {0} seconds\t";
        private const string Px4RejectedModeKey = "Switching to {0} is currently not available\t";
        private const string Px4RejectedModePrefix = "Switching to ";
        private const string Px4RejectedModeSuffix = " is currently not available\t";
        private const string Px4FlightTimeSecondsKey = "Approaching max flight time (system will RTL in {0} seconds)\t";
        private const string Px4FlightTimeMinutesKey = "Approaching max flight time (system will RTL in {0} minutes)\t";

        // Commander mode_util used navigation-state identifiers through 1.14.
        private static readonly Dictionary<string, string> Px4LegacyRejectedModes =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["MANUAL"] = "Manual",
                ["ALTCTL"] = "Altitude",
                ["POSCTL"] = "Position",
                ["AUTO_MISSION"] = "Mission",
                ["AUTO_LOITER"] = "Hold",
                ["AUTO_RTL"] = "Return",
                ["ACRO"] = "Acro",
                ["DESCEND"] = "Descend",
                ["TERMINATION"] = "Termination",
                ["OFFBOARD"] = "Offboard",
                ["STAB"] = "Stabilized",
                ["AUTO_TAKEOFF"] = "Takeoff",
                ["AUTO_LAND"] = "Land",
                ["AUTO_FOLLOW_TARGET"] = "Follow Target",
                ["AUTO_PRECLAND"] = "Precision Landing",
                ["ORBIT"] = "Orbit",
            };

        private static readonly HashSet<string> Px4RejectedModes = new HashSet<string>(StringComparer.Ordinal)
        {
            "Manual", "Altitude", "Position", "Mission", "Hold", "Return", "Position Slow",
            "Guided Course", "Altitude Cruise", "Acro", "Descend", "Termination", "Offboard",
            "Stabilized", "Takeoff", "Land", "Follow Target", "Precision Landing", "Orbit", "VTOL Takeoff",
            "External 1", "External 2", "External 3", "External 4", "External 5", "External 6", "External 7", "External 8",
        };

        private static string Px4FlightStatusSpeechText(uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                switch (raw)
                {
                    case "Connection to ground station lost\t":
                    case "Precision landing\t":
                    case "Kill-switch engaged\t" when tag < 0x010f00:
                    case "Kill-switch disengaged\t" when tag < 0x010f00:
                    case "Kill engaged\t" when tag >= 0x010f00:
                    case "Kill disengaged\t" when tag >= 0x010f00:
                        return ReviewedLiteral(raw);
                    default:
                        return null;
                }
            }

            if (severity == Px4SpeechWarning)
                return Px4FlightTimeWarningSpeech(raw);
            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Failsafe activated\t":
                // The same switch status is INFO on the ground and CRITICAL in flight.
                case "Kill-switch engaged\t" when tag < 0x010f00:
                case "Kill engaged\t" when tag >= 0x010f00:
                case "Maximum flight time reached\t":
                case "System does not support shutdown\t":
                case "Parachute system lost" when tag < 0x011200:
                case "Parachute system lost\t" when tag == 0x011200:
                case "OpenDroneID system lost" when tag < 0x011000:
                case "Preflight Fail: Altitude failure":
                case "Preflight Fail: Attitude failure (pitch)":
                case "Preflight Fail: Attitude failure (roll)":
                case "Preflight Fail: Imbalanced propeller detected":
                case "Preflight Fail: Motor failure detected" when tag < 0x011200:
                case "Preflight Fail: ESC failure detected" when tag < 0x011200:
                case "Preflight Fail: triggered by external system" when tag >= 0x011100:
                    return ReviewedLiteral(raw);
                case "Preflight Fail: Failure triggered by external system" when tag < 0x011100:
                    return ReviewedLiteral("Preflight Fail: triggered by external system");
            }

            if (raw.StartsWith(Px4RejectedModePrefix, StringComparison.Ordinal))
                return Px4RejectedModeSpeech(tag, raw);

            const string oldHold = "Failsafe activated, entering Hold for ";
            const string currentHold = "Failsafe activated: entering Hold for ";
            if (!raw.StartsWith(tag < 0x010f00 ? oldHold : currentHold, StringComparison.Ordinal))
                return null;

            if (tag < 0x010f00)
                raw = currentHold + raw.Substring(oldHold.Length);
            var hold = Array.Find(AlarmNumbered, rule => rule.Key == Px4HoldDelayKey);
            var delay = hold.Pattern.Match(raw);
            return delay.Success ? ReviewedNumericFormat(hold.Key, delay)?.Invoke() : null;
        }

        private static string Px4FlightTimeWarningSpeech(string raw)
        {
            if (!raw.StartsWith("Approaching max flight time (system will RTL in ", StringComparison.Ordinal))
                return null;

            foreach (var rule in NumericText)
            {
                if (rule.Key != Px4FlightTimeSecondsKey && rule.Key != Px4FlightTimeMinutesKey)
                    continue;
                var match = rule.Pattern.Match(raw);
                if (match.Success)
                    return ReviewedNumericFormat(rule.Key, match)?.Invoke();
            }
            return null;
        }

        private static string Px4RejectedModeSpeech(uint tag, string raw)
        {
            if (raw.Length <= Px4RejectedModePrefix.Length + Px4RejectedModeSuffix.Length ||
                !raw.EndsWith(Px4RejectedModeSuffix, StringComparison.Ordinal))
                return null;

            string mode = raw.Substring(Px4RejectedModePrefix.Length,
                raw.Length - Px4RejectedModePrefix.Length - Px4RejectedModeSuffix.Length);
            if (tag < 0x010f00)
            {
                if (!Px4LegacyRejectedModes.TryGetValue(mode, out mode))
                    return null;
            }
            else if (!Px4RejectedModes.Contains(mode) || (mode == "Guided Course" && tag < 0x011200) ||
                     (mode == "Altitude Cruise" && tag < 0x011100))
                return null;

            if (mode == "Altitude")
                mode = "Altitude control";
            else if (mode == "Position")
                mode = "Position control";

            string label = ReviewedLiteral("PX4 event value: " + mode) ??
                           ReviewedLiteral("PX4 speech mode: " + mode);
            return label == null ? null : ReviewedFormat(Px4RejectedModeKey, label)();
        }
    }
}
