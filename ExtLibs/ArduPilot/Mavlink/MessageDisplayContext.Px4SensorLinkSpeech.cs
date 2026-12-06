using System;
using System.Collections.Generic;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private const byte Px4SpeechCritical = (byte)MAVLink.MAV_SEVERITY.CRITICAL;
        private const byte Px4SpeechWarning = (byte)MAVLink.MAV_SEVERITY.WARNING;

        // Commander estimatorCheck.cpp, keyed by the exact MAVLink level rather
        // than the level of the corresponding structured event.
        private static readonly Dictionary<(byte Severity, string Raw), (uint First, uint Last)> Px4EstimatorSpeechScopes =
            new Dictionary<(byte Severity, string Raw), (uint First, uint Last)>
        {
            [(Px4SpeechCritical, "Compass needs calibration - Land now!\t")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Estimated position error is approaching the failsafe threshold\t")] = (0x010f00, 0x011200),
            [(Px4SpeechCritical, "GNSS heading not reliable - Land now!\t")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "GNSS signal jammed\t")] = (0x011200, 0x011200),
            [(Px4SpeechCritical, "GNSS signal spoofed\t")] = (0x011000, 0x011200),
            [(Px4SpeechCritical, "GPS jamming detected\t")] = (0x011100, 0x011100),
            [(Px4SpeechCritical, "GPS reports critical jamming state\t")] = (0x010e00, 0x011002),
            [(Px4SpeechCritical, "GPS reports multiple spoofing indicated\t")] = (0x010e00, 0x011002),
            [(Px4SpeechCritical, "GPS reports spoofing indicated\t")] = (0x010e00, 0x011002),
            [(Px4SpeechCritical, "Navigation failure! Land and recalibrate sensors\t")] = (0x010e00, 0x010f04),
            [(Px4SpeechCritical, "Preflight Fail: High Accelerometer Bias")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: High Gyro Bias")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: Strong magnetic interference")] = (0x010e00, 0x011100),
            [(Px4SpeechCritical, "Preflight Fail: Yaw estimate error")] = (0x010e00, 0x010f04),
            [(Px4SpeechCritical, "Preflight Fail: ekf2 missing data")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: heading estimate invalid")] = (0x011200, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: heading estimate not stable")] = (0x010e00, 0x011100),
            [(Px4SpeechCritical, "Preflight Fail: height estimate error")] = (0x010e00, 0x010f04),
            [(Px4SpeechCritical, "Preflight Fail: height estimate not stable")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: horizontal position unstable")] = (0x011000, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: horizontal velocity unstable")] = (0x010e00, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: no heading reference")] = (0x011200, 0x011200),
            [(Px4SpeechCritical, "Preflight Fail: position estimate error")] = (0x010e00, 0x010f04),
            [(Px4SpeechCritical, "Preflight Fail: velocity estimate error")] = (0x010e00, 0x010f04),
            [(Px4SpeechCritical, "Preflight Fail: vertical velocity unstable")] = (0x010e00, 0x011200),
            [(Px4SpeechWarning, "GNSS data fusion stopped\t")] = (0x010e00, 0x011200),
            [(Px4SpeechWarning, "GPS jamming detected\t")] = (0x011200, 0x011200),
            [(Px4SpeechWarning, "Local position estimate has low accuracy\t")] = (0x010e00, 0x010f04),
            [(Px4SpeechWarning, "Position estimate has low accuracy\t")] = (0x011000, 0x011200),
        };

        private static string Px4AirspeedSpeechText(byte heartbeatType, uint tag, string raw, byte severity)
        {
            if (severity != Px4SpeechCritical ||
                (raw != "Preflight Fail: Airspeed invalid" &&
                 raw != "Preflight Fail: Airspeed selector module down" &&
                 raw != (tag < 0x011100 ? Px4LegacyAirspeedTooHigh : Px4AirspeedTooHigh)))
                return null;

            switch ((MAVLink.MAV_TYPE)heartbeatType)
            {
                case MAVLink.MAV_TYPE.FIXED_WING:
                case MAVLink.MAV_TYPE.VTOL_DUOROTOR:
                case MAVLink.MAV_TYPE.VTOL_TILTROTOR:
                case MAVLink.MAV_TYPE.VTOL_RESERVED2:
                    return ReviewedLiteral(raw);
                default:
                    return null;
            }
        }

        private static string Px4SensorLinkSpeechText(State state, uint tag, string raw, byte severity)
        {
            if (state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR &&
                Px4EstimatorSpeechScopes.TryGetValue((severity, raw), out var scope) &&
                tag >= scope.First && tag <= scope.Last)
            {
                // Leave alerts already handled by the pinned 1.17.0 voice route there.
                return IsPx4EstimatorNotice(state, raw, severity) ? null : ReviewedLiteral(raw);
            }

            if (severity == Px4SpeechWarning)
            {
                string gcs = tag < 0x011100 ? "Preflight Fail: No connection to the ground control station\t" :
                    "Preflight Fail: No connection to the GCS";
                return raw == gcs ? ReviewedLiteral(raw) : null;
            }

            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Preflight Fail: Kill switch engaged":
                case "Preflight Fail: Landing gear switch set in UP position":
                case "Preflight Fail: RTL switch engaged":
                    return ReviewedLiteral(raw);
            }

            var sensor = Px4SourcePinnedModernSensorText(raw);
            if (sensor != null)
                return sensor();

            var distance = Px4MissingDistanceSensor.Pattern.Match(raw);
            if (distance.Success)
                return ReviewedNumericFormat(Px4MissingDistanceSensor.Key, distance)?.Invoke();

            if (tag >= 0x011100)
            {
                distance = Px4InvalidDistanceSensorData.Pattern.Match(raw);
                if (distance.Success)
                    return ReviewedNumericFormat(Px4InvalidDistanceSensorData.Key, distance)?.Invoke();
            }

            // Reuse the reviewed exact grammar for the five RC calibration
            // formats and the older, differently capitalized distance notice.
            if (raw.StartsWith("Preflight Fail: RC ERROR: RC", StringComparison.Ordinal) ||
                (tag < 0x011100 && raw.StartsWith("Preflight Fail: no valid data from distance sensor ", StringComparison.Ordinal)))
                return HistoricalPx4FormattedReplayTranslation(state, raw, severity)?.Invoke();

            return null;
        }
    }
}
