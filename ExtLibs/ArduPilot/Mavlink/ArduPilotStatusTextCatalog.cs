using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;
using Autopilot = MAVLink.MAV_AUTOPILOT;
using Vehicle = MAVLink.MAV_TYPE;

namespace MissionPlanner
{
    internal static partial class ArduPilotStatusTextCatalog
    {
        private enum Family
        {
            Unknown, Copter, Plane, Rover, Sub, Tracker, Blimp
        }

        private sealed class StatusRule
        {
            internal readonly Regex Pattern;
            internal readonly string ResourceKey;
            internal readonly int[] Builds;
            internal readonly Vehicle? VehicleType;

            internal StatusRule(string pattern, string resourceKey, int[] builds, Vehicle? vehicleType = null)
            {
                Pattern = new Regex(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(25));
                ResourceKey = resourceKey;
                Builds = builds;
                VehicleType = vehicleType;
            }
        }

        private static readonly Dictionary<(Family, uint, string), int> BuildIndex = CreateBuildIndex();
        private static readonly StatusRule[][] BySeverity = CreateRules();

        private static class DisplayRules
        {
            internal static readonly StatusRule[][] BySeverity = CreateDisplayRules();
        }

        // Only these source-verified display rules have also been reviewed for voice.
        private static readonly HashSet<string> ReviewedDisplaySpeechKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "GCS Failsafe",
            "GCS Failsafe On: ACRO",
            "GCS Failsafe On: AUTO",
            "GCS Failsafe On: QRTL",
            "GCS Failsafe On: RTL",
            "GCS Failsafe Off",
            "Radio Failsafe",
            "Throttle failsafe on",
            "Throttle failsafe off",
            "MYGCS: {0}, heartbeat lost",
            "NavEKF2: not enough memory available",
            "NavEKF2: memory allocation failed",
            "NavEKF2: lane switch {0}",
            "NavEKF2: core {0} setup failed",
            "EKF2 refusing set origin",
            "EKF3 refusing set origin",
            "EKF2 IMU{0} has stopped aiding",
            "EKF2 IMU{0} forced reset",
            "EKF2 IMU{0} MAG{1} ground mag anomaly, yaw re-aligned",
            "EKF2 IMU{0} emergency yaw reset",
            "EKF2 IMU{0} GSF: not enough memory",
            "EKF2 IMU{0}GSF: allocation failed",
            "Failed to allocate {0} bytes for IMU batch sampling",
            "Failed to register gyro id {0}",
            "Failed to register accel id {0}",
            "Failed to allocate window for INS",
            "TCAL finished all IMUs",
            "TCAL[{0}]: started calibration t={1}C tmax={2}C",
            "TCAL[{0}]: failed fit",
            "TCAL[{0}]: completed calibration tmin={1} tmax={2}",

            "Failed to Set Field Elevation: Armed",

            "Compass cal object not initialised",
            "Compass cal requires GPS lock",
            "Compass cal requires reboot after priority change",
            "CompassCalibrator: Cannot start compass thread.",
            "Mag({0}) bad orientation: {1}/{2} {3}",
            "Mag({0}) bad radius {1} expected {2}",
            "Mag({0}) internal bad orientation: {1} {2}",
            "Mag: Compass #{0} with DEVID {1} removed",
            "Mag: Compass #{0} with DEVID {1} replaced",
            "Mag: WMM table error",
            "Mag: no position available",
            "MagCal: No location, fix_radius skipped",
            "Mag[{0}]: bad uncorrected field",
            "Mag[{0}]: unhealthy",
            "Mag[{0}]: unhealthy\n",

            "DroneCAN{0}-{1}: failed RTCMv3 parser allocation",
            "GPS {0}: CFG-VALDEL acknowledged, resetting module",
            "GPS {0}: CFG-VALGET NACK for BBR, trying FLASH",
            "GPS {0}: CFG-VALGET NACK for FLASH, skipping reset check",
            "GPS {0}: Deleting all config and resetting",
            "GPS {0}: Found unexpected valget key 0x{1} reset required",
            "GPS {0}: VALSET NACK, falling back to single key setting",
            "GPS {0}: u-blox protocol too old for CFG-VALGET/VALSET",
            "GPS {0}: unable to configure band 0x{1}",
            "GSOF instance {0} has invalid COM port setting of {1}",
            "GSOF instance {0} has no port",
            "Incorrect Role set for DroneCAN GPS, {0} should be Base",
            "Incorrect Role set for UAVCAN GPS, {0} should be Base",
            "Same Node Id {0} set for multiple GPS",
            "UAVCAN{0}-{1}: failed RTCMv3 parser allocation",
            "u-blox {0}: failed RTCMv3 parser allocation",

            "FlowCal: failed to start",

            "Configure PRX{0}_MIN and PRX{1}_MAX",

            "RangeFinder: Altitude Reading Overflow alert",
            "RangeFinder: Altitude reading overflow alert",
            "RangeFinder: IF Signal Saturation alert",
            "RangeFinder: IF Temperature alert",
            "RangeFinder: IF signal saturation alert",
            "RangeFinder: MCU Temperature alert",
            "RangeFinder: MCU Voltage alert",
            "RangeFinder: Software alert",
            "RangeFinder: Temperature alert",
            "RangeFinder: Voltage alert",
            "TFMini: FW ver {0}.{1}.{2} (need>=2.0.3)",
            "TFS20L: No response from sensor",

            "VisOdom: reset",

            "FuelFlow: Failed to attach to pin {0}",
            "LTC2946: Failed to configure device",
            "LTC2946: Failed to find device 0x{0}",
            "LTC2946: found monitor on bus {0}",

            "AP_Logger: IO thread died",
            "AP_Logger: stuck thread ({0})",
            "Log recovery complete",
            "No last page of log {0} at top={1} or bot={2}",

            "CAN_MCAST[{0}]: failed to allocate buffers",
            "CAN_MCAST[{0}]: failed to connect",
            "CAN_MCAST[{0}]: failed to create socket",
            "CAN_MCAST[{0}]: failed to register",
            "NET: Failed to allocate buffers",
            "NET: macInit failed",
            "TCP[{0}]: Failed to bind to {1}:{2}",
            "UDP[{0}]: Failed to bind to {1}:{2}",
            "UDP[{0}]: Failed to connect to {1}",

            "Terrain: Allocation failed",
            "Terrain: clamping offset {0} to {1}",

            "failed to initialize MAVFTP",

            "AC_Fence: invalid polygon vertex count {0}",
            "AC_Fence: latlon read failed",
            "AC_Fence: non-positive circle radius",
            "AC_Fence: polygon read failed",
            "Bad lat or lon",
            "FENCE_AUTOENABLE is {0}, will be removed in 4.7, use 3",
            "Failed to get return point",
            "Fence corrupt",
            "Fence exceeds storage size",
            "Fence read failed",
            "Fence validation failed",
            "Invalid FENCE_TOTAL",
            "Invalid fence point, bad count ({0} vs {1})",
            "Invalid fence point, bad lat or lng",
            "Invalid fence point, index past total ({0} >= {1})",
            "Invalid fence point, index past total({0} >= {1})",
            "Invalid vertex count ({0})",
            "Multiple return points",
            "Non-positive circle radius",
            "PolyFence: Multiple return points found",
            "PolyFence: latlon read failed",
            "PolyFence: storage write failed",
            "Received incorrect type (want={0} got={1})",
            "Received incorrect vertex type (want={0} got={1})",
            "Unexpected vertex count want={0} got={1}",
            "Vehicle contains advanced fences",
            "Arm: 3D Accel calibration needed",
            "Arm: Accels calibrated requires reboot",
            "Arm: Accels inconsistent",
            "Arm: Accels not healthy",
            "Arm: Gyros inconsistent",
            "Arm: Gyros not calibrated",
            "Arm: Gyros not healthy",
        };

        internal static string Translate(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw) => MatchRules(autopilot, vehicle, version, hash, severity, raw, BySeverity);

        internal static string TranslateDisplay(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw) => MatchRules(autopilot, vehicle, version, hash, severity, raw, DisplayRules.BySeverity);

        private static readonly HashSet<string> ReviewedBarometerSpeechKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "Baro: no sensors found, skipping calibration",
            "Baro: skipping calibration after WDG reset",
        };

        internal static string TranslateReviewedDisplaySpeech(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw)
        {
            if (version < 0x04040000u)
                return null;

            // These two INFO messages come from AP_Baro.cpp in the verified
            // ArduPilot 4.7.3 official builds. Keep the narrower display
            // scope for each message as well as the caller's INFO threshold.
            if (ReviewedBarometerSpeechKeys.Contains(raw))
            {
                if (version != 0x040703ffu || vehicle == Vehicle.SUBMARINE ||
                    severity != (byte)MAVLink.MAV_SEVERITY.INFO || hash?.Length != 8)
                    return null;

                var fingerprint = Encoding.ASCII.GetString(hash);
                if (fingerprint != "d9c5097c" && fingerprint != "7881f752")
                    return null;

                return MatchRules(autopilot, vehicle, version, hash, severity, raw,
                    DisplayRules.BySeverity, ReviewedBarometerSpeechKeys);
            }

            return MatchRules(autopilot, vehicle, version, hash, severity, raw,
                DisplayRules.BySeverity, ReviewedDisplaySpeechKeys);
        }

        private static string MatchRules(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw, StatusRule[][] rules, HashSet<string> allowedKeys = null)
        {
            if (autopilot != Autopilot.ARDUPILOTMEGA || hash?.Length != 8 || severity >= rules.Length ||
                string.IsNullOrEmpty(raw) || raw.Length > 200 ||
                !BuildIndex.TryGetValue((VehicleFamily(vehicle), version, Encoding.ASCII.GetString(hash)), out var build))
                return null;

            foreach (var rule in rules[severity])
            {
                if ((allowedKeys != null && !allowedKeys.Contains(rule.ResourceKey)) ||
                    (rule.VehicleType.HasValue && rule.VehicleType.Value != vehicle) ||
                    Array.BinarySearch(rule.Builds, build) < 0)
                    continue;

                Match match;
                try { match = rule.Pattern.Match(raw); }
                catch (RegexMatchTimeoutException) { return null; }
                if (!match.Success) continue;

                var translated = UiText.Translate(rule.ResourceKey);
                if (translated == rule.ResourceKey) return null;
                var values = new object[match.Groups.Count - 1];
                for (int i = 0; i < values.Length; i++)
                    values[i] = match.Groups[i + 1].Value;
                return string.Format(CultureInfo.InvariantCulture, translated, values);
            }
            return null;
        }

        private static Family VehicleFamily(Vehicle vehicle)
        {
            switch (vehicle)
            {
                case Vehicle.QUADROTOR:
                case Vehicle.COAXIAL:
                case Vehicle.HELICOPTER:
                case Vehicle.HEXAROTOR:
                case Vehicle.OCTOROTOR:
                case Vehicle.TRICOPTER:
                case Vehicle.DODECAROTOR:
                case Vehicle.DECAROTOR:
                case Vehicle.GENERIC_MULTIROTOR:
                    return Family.Copter;
                case Vehicle.FIXED_WING:
                case Vehicle.VTOL_DUOROTOR:
                case Vehicle.VTOL_QUADROTOR:
                case Vehicle.VTOL_TILTROTOR:
                case Vehicle.VTOL_RESERVED2:
                case Vehicle.VTOL_RESERVED3:
                case Vehicle.VTOL_RESERVED4:
                case Vehicle.VTOL_RESERVED5:
                    return Family.Plane;
                case Vehicle.GROUND_ROVER:
                case Vehicle.SURFACE_BOAT:
                    return Family.Rover;
                case Vehicle.SUBMARINE:
                    return Family.Sub;
                case Vehicle.ANTENNA_TRACKER:
                    return Family.Tracker;
                case Vehicle.AIRSHIP:
                    return Family.Blimp;
                default:
                    return Family.Unknown;
            }
        }
    }
}
