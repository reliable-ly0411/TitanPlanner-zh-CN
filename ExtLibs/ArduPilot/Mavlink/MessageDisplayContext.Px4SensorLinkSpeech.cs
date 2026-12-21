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

        // The stock aircraft share the Commander health-check table. Airspeed
        // and the historical rotary-wing navigation check have narrower ownership.
        private static bool IsPx4SharedHealthSpeechVehicle(MAVLink.MAV_TYPE vehicle) =>
            IsPx4RotarySpeechVehicle(vehicle) || IsPx4AirspeedSpeechVehicle(vehicle) ||
            vehicle == MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR;

        private static bool IsPx4RotarySpeechVehicle(MAVLink.MAV_TYPE vehicle)
        {
            switch (vehicle)
            {
                case MAVLink.MAV_TYPE.QUADROTOR:
                case MAVLink.MAV_TYPE.HEXAROTOR:
                case MAVLink.MAV_TYPE.OCTOROTOR:
                case MAVLink.MAV_TYPE.TRICOPTER:
                case MAVLink.MAV_TYPE.HELICOPTER:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPx4AirspeedSpeechVehicle(MAVLink.MAV_TYPE vehicle)
        {
            switch (vehicle)
            {
                case MAVLink.MAV_TYPE.FIXED_WING:
                case MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR:
                case MAVLink.MAV_TYPE.VTOL_TILTROTOR:
                case MAVLink.MAV_TYPE.VTOL_FIXEDROTOR:
                    return true;
                default:
                    return false;
            }
        }

        private static string Px4AirspeedSpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            if (!IsPx4AirspeedSpeechVehicle(vehicle))
                return null;

            bool legacy = tag < 0x011100;
            if (severity == Px4SpeechCritical && raw == (legacy ? Px4LegacyAirspeedTooHigh : Px4AirspeedTooHigh))
                return ReviewedLiteral(raw);

            // Commander airspeed_calibration.cpp, PX4 v1.16.0 (6ea3539157).
            if (tag == 0x011000 && vehicle == MAVLink.MAV_TYPE.FIXED_WING && severity == Px4SpeechCritical &&
                (raw == "[cal] Ensure sensor is not measuring wind" ||
                 raw == "[cal] Blow into front of pitot without touching"))
                return ReviewedLiteral(raw);

            foreach (var rule in Px4AirspeedText)
                if (rule.Severity == severity && rule.Raw == raw)
                    return ReviewedLiteral(raw);

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                var scale = Px4AirspeedScale.Match(raw);
                if (scale.Success)
                    return ReviewedNumericFormat("Airspeed sensor Nr. {0} ASPD_SCALE updated: {1} --> {2}", scale)?.Invoke();
            }

            if (severity != (legacy ? (byte)MAVLink.MAV_SEVERITY.INFO : Px4SpeechCritical))
                return null;

            var recovery = (legacy ? Px4LegacyAirspeedRecovered : Px4AirspeedRecovered).Match(raw);
            return recovery.Success ? ReviewedNumericFormat(Px4AirspeedRecoveredKey, recovery)?.Invoke() : null;
        }

        // EstimatorChecks::checkEstimatorStatus chooses a finite reason and then
        // uses the mode to choose both the prefix and the MAVLink severity.
        private static string Px4GnssModeSpeechText(uint tag, string raw, byte severity)
        {
            const string failure = "Preflight Fail: ";
            const string notice = "Preflight: ";
            byte noticeSeverity = tag < 0x011000 ? Px4SpeechCritical : Px4SpeechWarning;
            string prefix;
            if (severity == Px4SpeechCritical && raw.StartsWith(failure, StringComparison.Ordinal))
                prefix = failure;
            else if (severity == noticeSeverity && raw.StartsWith(notice, StringComparison.Ordinal))
                prefix = notice;
            else
                return null;

            string reason = raw.Substring(prefix.Length);
            switch (reason)
            {
                case "GPS signal jammed":
                case "Strong magnetic interference":
                    return tag == 0x011200 ? ReviewedLiteral(raw) : null;
                case "GPS signal spoofed":
                    return tag >= 0x011000 ? ReviewedLiteral(raw) : null;
                default:
                    return Px4GnssPreflightReasons.Contains(reason) ? ReviewedLiteral(raw) : null;
            }
        }

        private static string Px4SensorLinkSpeechText(State state, uint tag, string raw, byte severity)
        {
            // Redundant-sensor failures also emit an Event. Use the original
            // emergency STATUSTEXT and the existing reviewed fault grammar.
            if (severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY)
                return Px4SensorVoterTranslation(raw)?.Invoke();

            // Leave alerts already handled by the pinned 1.17.0 voice route there.
            if (IsPx4EstimatorNotice(state, raw, severity))
                return null;

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO && raw == Px4GnssFusionStarted)
                return ReviewedLiteral(raw);

            if (Px4EstimatorSpeechScopes.TryGetValue((severity, raw), out var scope) &&
                tag >= scope.First && tag <= scope.Last &&
                (raw != "Navigation failure! Land and recalibrate sensors\t" ||
                 IsPx4RotarySpeechVehicle((MAVLink.MAV_TYPE)state.HeartbeatType)))
                return ReviewedLiteral(raw);

            var gnss = Px4GnssModeSpeechText(tag, raw, severity);
            if (gnss != null)
                return gnss;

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
                // EKF2 emitted the migration notices as CRITICAL through 1.14.
                case "Use EKF2_GPS_CTRL instead\n" when tag < 0x010f00:
                case "GPS lon/lat is required for altitude fusion\n" when tag < 0x010f00:
                case "Baro enabled by EKF2_HGT_REF\n" when tag < 0x010f00:
                case "Range enabled by EKF2_HGT_REF\n" when tag < 0x010f00:
                case "GPS enabled by EKF2_HGT_REF\n" when tag < 0x010f00:
                case "EV vertical position enabled by EKF2_HGT_REF\n" when tag < 0x010f00:
                case "EKF2 EV use EKF2_EV_CTRL instead of EKF2_AID_MASK\n" when tag < 0x010f00:
                case "EKF2 IMU accel bias inhibit use EKF2_IMU_CTRL instead of EKF2_AID_MASK\n" when tag < 0x010f00:
                case "EKF2 drag fusion use EKF2_DRAG_CTRL instead of EKF2_AID_MASK\n" when tag < 0x010f00:
                case "EKF2 optical flow use EKF2_OF_CTRL instead of EKF2_AID_MASK\n" when tag < 0x010f00:
                    return ReviewedLiteral(raw);
            }

            var clipping = Px4AccelerometerClipping.Pattern.Match(raw);
            if (clipping.Success)
                return ReviewedNumericFormat(Px4AccelerometerClipping.Key, clipping)?.Invoke();

            clipping = Px4GyroscopeClipping.Pattern.Match(raw);
            if (clipping.Success)
                return ReviewedNumericFormat(Px4GyroscopeClipping.Key, clipping)?.Invoke();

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
                return HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();

            return null;
        }
    }
}
