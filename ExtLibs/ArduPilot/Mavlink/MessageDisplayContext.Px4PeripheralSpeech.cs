using System;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        // PX4 emits both routes for these diagnostics, with the original
        // MAVLink severity retained on the STATUSTEXT voice path.
        private static string Px4PeripheralSpeechText(uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY)
            {
                switch (raw)
                {
                    case Px4IoCommunicationFailed:
                    case Px4IoProtocolMismatch:
                    case Px4IoConfigReadFailed:
                        return ReviewedLiteral(raw);
                    default:
                        return null;
                }
            }

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                return raw == "Transponder Failure\t" || raw == "Transponder System Failure\t"
                    ? ReviewedLiteral(raw) : null;
            }

            if (severity == Px4SpeechWarning)
                return raw == "Hardware fault: GPS PPS disabled\t" ? ReviewedLiteral(raw) : null;
            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "IO RC config upload fail\t":
                case "SET_POSITION_TARGET_LOCAL_NED invalid\t":
                case "SET_POSITION_TARGET_LOCAL_NED force not supported\t":
                case "SET_POSITION_TARGET_GLOBAL_INT force not supported\t":
                    return ReviewedLiteral(raw);
            }

            return Px4ReceiverNumberedSpeech(tag, raw);
        }

        private static string Px4ReceiverNumberedSpeech(uint tag, string raw)
        {
            const string landingKey = "Landing target: coordinate frame {0} unsupported\t";
            string key;
            if (raw.StartsWith("Obstacle message received in unsupported frame ", StringComparison.Ordinal))
                key = "Obstacle message received in unsupported frame {0}\t";
            else if (raw.StartsWith("SET_POSITION_TARGET_LOCAL_NED coordinate frame ", StringComparison.Ordinal))
                key = "SET_POSITION_TARGET_LOCAL_NED coordinate frame {0} unsupported\t";
            else if (raw.StartsWith("SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame ", StringComparison.Ordinal))
                key = "SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame {0}\t";
            else if (raw.StartsWith("ODOMETRY: estimator_type ", StringComparison.Ordinal))
                key = "ODOMETRY: estimator_type {0} unsupported\t";
            else if (tag >= 0x010f00 && raw.StartsWith("Landing target: coordinate frame ", StringComparison.Ordinal))
                key = landingKey;
            else if (tag < 0x010f00 && raw.StartsWith("landing target: coordinate frame ", StringComparison.Ordinal))
            {
                // The 1.14 sender used lowercase here, with the same uint8 value.
                raw = "L" + raw.Substring(1);
                key = landingKey;
            }
            else
                return null;

            var format = Array.Find(NumericText, rule => rule.Key == key);
            var match = format.Pattern.Match(raw);
            return match.Success ? ReviewedNumericFormat(format.Key, match)?.Invoke() : null;
        }
    }
}
