using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static readonly HashSet<string> ArduPilotArmingFailures = new HashSet<string>(StringComparer.Ordinal)
        {
            "temperature cal running",
            "Batch sampling requires reboot",
            "Compass calibration running",
            "Compass calibrated requires reboot",
            "AHRS: waiting for home",
            "No SD card",
            "Downloading logs",
            "RC calibrating",
            "IOMCU is unhealthy",
            "Param storage failed",
            "parameter storage full",
            "Terrain out of memory",
            "ADSB out of memory",
            "CrashDump data detected",
            "No mission library present",
            "No rally library present",
            "Can't check rally without position",
            "No sufficiently close rally point located",
            "Mode requires mission",
            "terrain disabled",
            "terrain required but disabled",
            "Failed to open fence storage",
            "Disarm Switch on",
            "Motors Emergency Stopped",
        };
        private static readonly Regex ArduPilotArmingCompass = new Regex(
            @"\ACompass ([1-3]) not healthy\z", RegexOptions.CultureInvariant);
        private static readonly Regex ArduPilotArmingGps = new Regex(
            @"\AGPS ([12]): (primary but TYPE 0|Bad fix|not healthy)\z", RegexOptions.CultureInvariant);

        private static Func<string> ReviewedStatusTextTranslation(State state, string raw, byte severity)
            => ArduPilotArmingTranslation(state, raw, severity) ?? Px4PreflightTranslation(state, raw, severity) ??
               Px4ModuleStatusTranslation(state, raw, severity) ??
               Px4SystemHealthTranslation(state, raw, severity) ??
               Px4EstimatorPreflightListTranslation(state, raw, severity) ??
               Px4AirspeedTranslation(state, raw, severity) ?? Px4BatteryListTranslation(state, raw, severity) ??
               Px4PowertrainTranslation(state, raw, severity) ??
               Px4DriverDiagnosticsTranslation(state, raw, severity) ??
               AlarmTranslation(state, raw, severity) ??
               ProgressTranslation(state, raw, severity) ??
               MissionTranslation(state, raw, severity) ??
               HardwareTranslation(state, raw, severity) ?? NumericTranslation(state, raw, severity) ??
               FlightfeedbackTranslation(state, raw, severity) ??
               ApmodesTranslation(state, raw, severity) ?? OtherPx4ReleaseTranslation(state, raw, severity);

        // PX4 1.14 AdsbConflict supplies either a callsign or the last five GUID bytes.
        private const string Px4TrafficId = @"([A-Z0-9][A-Z0-9 -]{0,7}|[0-9a-f]{10})";
        private const string Px4TrafficRange = @"! dst (" + NonnegativeInt + @"), hdg ";
        private const string Px4TrafficBearing = @"(0|[1-9][0-9]?|[12][0-9]{2}|3[0-5][0-9]|360)\t";
        private const string Px4ArmState = "(Init|Standby|Armed|Standby error|Shutdown|In-air restore)";
        private const string Px4Limit = @"\(((?:0|[1-9][0-9]{0,8})\.[0-9]{5})\)\t";
        private static readonly (Regex Pattern, string Key)[] Px414ReportedDiagnostics =
        {
            (ExactHistoricalFormat(@"TRAFFIC UPDATE: " + Px4TrafficId + " is no longer in conflict!"),
                "TRAFFIC UPDATE: {0} is no longer in conflict!"),
            (ExactHistoricalFormat("Warning TRAFFIC " + Px4TrafficId + Px4TrafficRange + Px4TrafficBearing),
                "Warning TRAFFIC {0}! dst {1}, hdg {2}\t"),
            (ExactHistoricalFormat("TRAFFIC: " + Px4TrafficId + " Returning home" + Px4TrafficRange + Px4TrafficBearing),
                "TRAFFIC: {0} Returning home! dst {1}, hdg {2}\t"),
            // The upstream % d field includes a leading space for non-negative bearings.
            (ExactHistoricalFormat("TRAFFIC: " + Px4TrafficId + " Landing" + Px4TrafficRange + " " + Px4TrafficBearing),
                "TRAFFIC: {0} Landing! dst {1}, hdg  {2}\t"),
            (ExactHistoricalFormat("TRAFFIC: " + Px4TrafficId + " Holding position" + Px4TrafficRange + Px4TrafficBearing),
                "TRAFFIC: {0} Holding position! dst {1}, hdg {2}\t"),
            (ExactHistoricalFormat("Transition denied: " + Px4ArmState + " to " + Px4ArmState + "\t"),
                "Transition denied: {0} to {1}\t"),
            (ExactHistoricalFormat(@"Warning: Waypoint ([1-9][0-9]{0,3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5]) below home\t"),
                "Warning: Waypoint {0} below home\t"),
            (ExactHistoricalFormat("Maximum distance from home reached " + Px4Limit),
                "Maximum distance from home reached ({0})\t"),
            (ExactHistoricalFormat("Maximum altitude above home reached " + Px4Limit),
                "Maximum altitude above home reached ({0})\t"),
            (ExactHistoricalFormat(@"Mission item index out of bound, index: (" + SignedInt +
                @"), max: (0|[1-9][0-9]{0,3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5])\.\t"),
                "Mission item index out of bound, index: {0}, max: {1}.\t"),
        };

        private static Func<string> Px414DiagnosticTranslation(string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO && raw == "DO JUMP repetitions completed.\t")
                return () => ReviewedLiteral(raw);
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL) return null;
            switch (raw)
            {
                case "MissionReverse: Got a non-position mission item, ignoring it\t":
                case "DO JUMP is cycling, giving up.\t":
                case "Could not read mission.\t":
                    return () => ReviewedLiteral(raw);
            }
            foreach (var rule in Px414ReportedDiagnostics)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success) return ReviewedNumericFormat(rule.Key, match);
            }
            return null;
        }

        // v1.18 mavlink_receiver.cpp, MAVLink f9cb1f9e. Frame 0..3 and
        // VISION_FIDUCIAL (2) do not emit the corresponding unsupported notice.
        private const string Px4ObservationByte = @"(?:[0-9]|[1-9][0-9]|1[0-9]{2}|2[0-4][0-9]|25[0-5])";
        private static readonly Regex Px4UnsupportedObservationFrame = ExactHistoricalFormat(
            @"target relative: coordinate frame ((?![0-3] )" + Px4ObservationByte + @") unsupported\.\t");
        private static readonly Regex Px4UnsupportedObservationType = ExactHistoricalFormat(
            @"target relative: type ((?!2 )" + Px4ObservationByte + @") unsupported\.\t");
        private static readonly Regex Px414HomeHeight = ExactHistoricalFormat(
            @"Takeoff to (-?(?:0|[1-9][0-9]{0,8})\.[0-9]) meters above home\t");

        // Commander, Navigator, AdsbConflict and fw_autotune_attitude_control,
        // pinned to the official 1.14–1.18 source tags. Display only.
        private static Func<string> Px4ModuleStatusTranslation(State state, string raw, byte severity)
        {
            if (raw == null || !IsPx4SharedHealthDisplaySource(state)) return null;
            var tag = HistoricalPx4SourceTag(state.Version);
            if (tag >= 0x010e00 && tag <= 0x010e04)
            {
                if (severity == (byte)MAVLink.MAV_SEVERITY.INFO &&
                    state.HeartbeatType != (byte)MAVLink.MAV_TYPE.FIXED_WING)
                {
                    var height = Px414HomeHeight.Match(raw);
                    if (height.Success) return ReviewedNumericFormat("Takeoff to {0} meters above home\t", height);
                }
                var diagnostic = Px414DiagnosticTranslation(raw, severity);
                if (diagnostic != null) return diagnostic;
            }
            if (tag == 0x011200)
            {
                if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
                    raw.StartsWith("target relative: ", StringComparison.Ordinal))
                {
                    if (raw == "target relative: coordinate frame 3 unsupported when the q_sensor is not filled.\t")
                        return () => ReviewedLiteral(raw);
                    var frame = Px4UnsupportedObservationFrame.Match(raw);
                    if (frame.Success) return ReviewedNumericFormat("target relative: coordinate frame {0} unsupported.\t", frame);
                    var type = Px4UnsupportedObservationType.Match(raw);
                    if (type.Success) return ReviewedNumericFormat("target relative: type {0} unsupported.\t", type);
                }
                if (severity == (byte)MAVLink.MAV_SEVERITY.WARNING && raw == "No rally point configured\t")
                    return () => ReviewedLiteral(raw);
                if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
                    (raw == "Preflight Fail: Traffic avoidance system missing" ||
                     raw == "Geofence load failed, fence is not active\t"))
                    return () => ReviewedLiteral(raw);
            }

            // Only the fixed-wing module (including its VTOL instance) emits these texts.
            if (IsPx4RotaryHealthDisplayVehicle((MAVLink.MAV_TYPE)state.HeartbeatType)) return null;
            switch (raw)
            {
                case "Autotune started":
                case "Autotune finished successfully":
                case "Autotune returned to idle":
                    if (severity != (byte)MAVLink.MAV_SEVERITY.INFO) return null;
                    return () => ReviewedLiteral(raw);
                case "Autotune aborted before finishing":
                case "Autotune axis timeout, skipping to next axis" when tag == 0x011200:
                    if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL) return null;
                    return () => ReviewedLiteral(raw);
                default:
                    return null;
            }
        }

        // ArduPilot 4.7.2 and 4.7.3 AP_Arming.cpp; use the CRITICAL path for enabled checks.
        private static Func<string> ArduPilotArmingTranslation(State state, string raw, byte severity)
        {
            if ((state.Heartbeat != Family.Plane && state.Heartbeat != Family.Copter) ||
                (state.Version != 1 && state.Version != ArduPilot472) ||
                severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL || raw == null)
                return null;

            const string preArm = "PreArm: ";
            const string arm = "Arm: ";
            string prefix = raw.StartsWith(preArm, StringComparison.Ordinal) ? preArm :
                raw.StartsWith(arm, StringComparison.Ordinal) ? arm : null;
            if (prefix == null) return null;

            string body = raw.Substring(prefix.Length);
            if (ArduPilotArmingFailures.Contains(body))
                return () => ReviewedLiteral(raw);

            var compass = ArduPilotArmingCompass.Match(body);
            if (compass.Success)
                return ReviewedFormat(prefix + "Compass {0} not healthy", compass.Groups[1].Value);

            var gps = ArduPilotArmingGps.Match(body);
            return gps.Success
                ? ReviewedFormat(prefix + "GPS {0}: " + gps.Groups[2].Value, gps.Groups[1].Value)
                : null;
        }

        private static readonly HashSet<string> Px4PreflightCritical = new HashSet<string>(StringComparer.Ordinal)
        {
            "Arming denied: calibrating\t",
            "Arming denied: throttle above center\t",
            "Arming denied: high throttle\t",
            "Arming denied: switch to manual mode first\t",
            "Arming denied: Resolve system health failures first\t",
            "Disarming denied: not landed\t",
            "Preflight Fail: Flight termination active",
            "Preflight Fail: Flying with USB is not safe",
            "Preflight Fail: Global position estimate required",
            "Preflight Fail: Home position required",
            "Preflight Fail: Press safety button first",
            "Preflight Fail: Battery unhealthy",
            "Preflight Fail: RTL switch engaged",
            "Preflight Fail: Kill switch engaged",
            "Preflight Fail: Landing gear switch set in UP position",
            "Preflight Fail: Parachute system missing",
            "Preflight Fail: Parachute system not ready",
            "Preflight Fail: Attitude failure (roll)",
            "Preflight Fail: Attitude failure (pitch)",
            "Preflight Fail: Altitude failure",
            "Preflight Fail: triggered by external system",
            "Preflight Fail: ESC failure detected",
            "Preflight Fail: Imbalanced propeller detected",
            "Preflight Fail: Motor failure detected",
            "Preflight Fail: No CPU and RAM load information",
            "Preflight Fail: Missing FMU SD Card",
            "Preflight Fail: Crash dumps present on SD",
            "Preflight Fail: Open Drone ID system missing",
            "Preflight Fail: Open Drone ID system not ready",
            "Preflight Fail: Power module not connected",
            "Preflight Fail: system power unavailable",
            "Preflight Fail: ESC telemetry missing",
            "Preflight Fail: Geofence RTL requires valid home",
            "Mission cannot be completed\t",
        };
        private static readonly (Regex Pattern, string Key)[] Px4PreflightNumbered =
        {
            (new Regex("\\APreflight\\ Fail:\\ Compass\\ Sensor\\ ([0-3])\\ missing\\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass Sensor {0} missing"),
            (new Regex("\\APreflight\\ Fail:\\ No\\ valid\\ data\\ from\\ Compass\\ ([0-3])\\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Compass {0}"),
            (new Regex("\\APreflight\\ Fail:\\ Compass\\ ([0-3])\\ uncalibrated\\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass {0} uncalibrated"),
            (new Regex("\\APreflight\\ Fail:\\ Compass\\ ([0-3])\\ fault\\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass {0} fault"),
            (new Regex("\\APreflight\\ Fail:\\ Accel\\ ([0-3])\\ inconsistent\\ \\-\\ check\\ cal\\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} inconsistent - check cal"),
            (new Regex("\\APreflight\\ Fail:\\ Gyro\\ ([0-3])\\ inconsistent\\ \\-\\ check\\ cal\\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} inconsistent - check cal"),
            (new Regex("\\APreflight\\ Fail:\\ Accel\\ Sensor\\ ([0-3])\\ missing\\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel Sensor {0} missing"),
            (new Regex("\\APreflight\\ Fail:\\ No\\ valid\\ data\\ from\\ Accel\\ ([0-3])\\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Accel {0}"),
            (new Regex("\\APreflight\\ Fail:\\ Accel\\ ([0-3])\\ uncalibrated\\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} uncalibrated"),
            (new Regex("\\APreflight\\ Fail:\\ barometer\\ ([0-3])\\ missing\\z", RegexOptions.CultureInvariant), "Preflight Fail: barometer {0} missing"),
            (new Regex("\\APreflight\\ Fail:\\ No\\ valid\\ data\\ from\\ Baro\\ ([0-3])\\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Baro {0}"),
            (new Regex("\\APreflight\\ Fail:\\ Gyro\\ Sensor\\ ([0-3])\\ missing\\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro Sensor {0} missing"),
            (new Regex("\\APreflight\\ Fail:\\ No\\ valid\\ data\\ from\\ Gyro\\ ([0-3])\\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Gyro {0}"),
            (new Regex("\\APreflight\\ Fail:\\ Gyro\\ ([0-3])\\ uncalibrated\\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} uncalibrated"),
        };

        // PX4 v1.17.0 Commander and HealthAndArmingChecks; sensor indexes are zero-based.
        private static Func<string> Px4PreflightTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || !IsPinnedPx4Quadrotor(state))
                return null;
            if (severity == (byte)MAVLink.MAV_SEVERITY.WARNING && raw == "Preflight Fail: No connection to the GCS")
                return () => ReviewedLiteral(raw);
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL) return null;
            return Px4PreflightCritical.Contains(raw) ? () => ReviewedLiteral(raw) : Px4NumberedSensorTranslation(raw);
        }

        private static Func<string> Px4NumberedSensorTranslation(string raw)
        {
            foreach (var rule in Px4PreflightNumbered)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success)
                    return ReviewedFormat(rule.Key, match.Groups[1].Value);
            }

            return null;
        }

        private const string Px4LoggerStorageKey = "[logger] Not logging; SD almost full: {0} MiB\t";
        private static readonly Regex Px4LoggerStorage = new Regex(
            @"\A\[logger\] Not logging; SD almost full: ([0-9]|[1-4][0-9]) MiB\t\z", RegexOptions.CultureInvariant);

        private static bool IsEarlierPx4DiagnosticSource(State state)
            => !state.UnconfirmedVoiceVendor && !state.Px4VehicleConflict &&
               (state.HeartbeatType == (byte)MAVLink.MAV_TYPE.FIXED_WING ||
                state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR);

        // The pinned 1.14–1.18 Commander health checks share these stock airborne sources.
        // Keep this separate from older diagnostics and modules with airframe-specific ownership.
        private static bool IsPx4SharedHealthDisplaySource(State state)
        {
            var tag = HistoricalPx4SourceTag(state.Version);
            if (state.Heartbeat != Family.Px4 || state.UnconfirmedVoiceVendor || state.Px4VehicleConflict ||
                tag < 0x010e00 || tag > 0x011200)
                return false;

            var vehicle = (MAVLink.MAV_TYPE)state.HeartbeatType;
            return IsPx4RotaryHealthDisplayVehicle(vehicle) ||
                   vehicle == MAVLink.MAV_TYPE.FIXED_WING || vehicle == MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR ||
                   vehicle == MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR || vehicle == MAVLink.MAV_TYPE.VTOL_TILTROTOR ||
                   vehicle == MAVLink.MAV_TYPE.VTOL_FIXEDROTOR;
        }

        private static bool IsPx4RotaryHealthDisplayVehicle(MAVLink.MAV_TYPE vehicle)
            => vehicle == MAVLink.MAV_TYPE.QUADROTOR || vehicle == MAVLink.MAV_TYPE.HEXAROTOR ||
               vehicle == MAVLink.MAV_TYPE.OCTOROTOR || vehicle == MAVLink.MAV_TYPE.TRICOPTER ||
               vehicle == MAVLink.MAV_TYPE.HELICOPTER;

        private static bool IsPx4HealthReplaySource(State state)
            => IsEarlierPx4DiagnosticSource(state) || IsPx4SharedHealthDisplaySource(state);

        private const string Px4RamUsageKey = "Preflight Fail: RAM usage too high: {0}%";
        private const string Px4PowerRedundancyKey = "Preflight Fail: Power redundancy not met: {0} of {1}";
        private static readonly Regex Px4LegacyPowerRedundancy = new Regex(
            @"\APreflight Fail: Power redundancy not met: (0|[1-9][0-9]{0,8}) instead of (0|[1-9][0-9]{0,8})\z",
            RegexOptions.CultureInvariant);
        private static readonly (Regex Pattern, string Key) Px4CompassInconsistency =
            (new Regex(@"\APreflight Fail: Compasses ([0-9]|[1-9][0-9]|1[0-7][0-9]|180)° inconsistent\z",
                RegexOptions.CultureInvariant), "Preflight Fail: Compasses {0}° inconsistent");

        private static readonly (Regex Pattern, string Key) Px4CompassCount =
            (new Regex("\\APreflight\\ Fail:\\ Found\\ ([0-4])\\ compass\\ \\(required:\\ ([1-4])\\)\\z", RegexOptions.CultureInvariant), "Preflight Fail: Found {0} compass (required: {1})");

        private static readonly (Regex Pattern, string Key) Px4CpuLoad =
            (new Regex("\\APreflight\\ Fail:\\ CPU\\ load\\ too\\ high:\\ ((?:[0-9]|[1-9][0-9])\\.[0-9]|100\\.0)%\\z", RegexOptions.CultureInvariant), "Preflight Fail: CPU load too high: {0}%");
        private static readonly (Regex Pattern, string Key) Px4RamUsage =
            (new Regex("\\APreflight\\ Fail:\\ RAM\\ usage\\ too\\ high:\\ ((?:[0-9]|[1-9][0-9])\\.[0-9]|100\\.0)%\\z", RegexOptions.CultureInvariant), Px4RamUsageKey);

        private static readonly (Regex Pattern, string Key) Px4AvionicsPowerLow =
            (new Regex("\\APreflight\\ Fail:\\ Avionics\\ Power\\ low:\\ ((?: {2}[0-9]\\.[0-9]{2}| (?:[1-9][0-9]|-[0-9])\\.[0-9]{2}|(?:-?[1-9][0-9]{2,4}|-[1-9][0-9])\\.[0-9]{2}))\\ Volt\\z", RegexOptions.CultureInvariant), "Preflight Fail: Avionics Power low: {0} Volt");
        private static readonly (Regex Pattern, string Key) Px4AvionicsPowerHigh =
            (new Regex("\\APreflight\\ Fail:\\ Avionics\\ Power\\ high:\\ ((?: {2}[0-9]\\.[0-9]{2}| (?:[1-9][0-9]|-[0-9])\\.[0-9]{2}|(?:-?[1-9][0-9]{2,4}|-[1-9][0-9])\\.[0-9]{2}))\\ Volt\\z", RegexOptions.CultureInvariant), "Preflight Fail: Avionics Power high: {0} Volt");

        private static readonly (Regex Pattern, string Key)[] Px4SystemHealthNumeric =
        {
            Px4AvionicsPowerLow,
            Px4AvionicsPowerHigh,
            Px4CpuLoad,
            Px4RamUsage,
            (new Regex("\\APreflight\\ Fail:\\ Power\\ redundancy\\ not\\ met:\\ ((?:0|[1-9][0-9]{0,8}))\\ of\\ ((?:0|[1-9][0-9]{0,8}))\\z", RegexOptions.CultureInvariant), Px4PowerRedundancyKey),
            Px4CompassCount,
            Px4CompassInconsistency,
        };

        private static bool IsPx4SystemHealthSource(State state)
        {
            if (state.UnconfirmedVoiceVendor || state.Px4VehicleConflict)
                return false;

            if (state.Version == Px4Release1133)
                return IsEarlierPx4DiagnosticSource(state);
            if (!IsEarlierPx4HealthCheckRelease(state.Version) && state.Version != 6 && state.Version != 2)
                return false;

            // These stock airframes share the verified v6X checks and emit these MAV_TYPE values.
            switch ((MAVLink.MAV_TYPE)state.HeartbeatType)
            {
                case MAVLink.MAV_TYPE.FIXED_WING:
                case MAVLink.MAV_TYPE.QUADROTOR:
                case MAVLink.MAV_TYPE.HEXAROTOR:
                case MAVLink.MAV_TYPE.OCTOROTOR:
                case MAVLink.MAV_TYPE.TRICOPTER:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsPx4SystemHealthDisplaySource(State state)
            => IsPx4SystemHealthSource(state) ||
               ((IsEarlierPx4HealthCheckRelease(state.Version) || state.Version == 6 || state.Version == 2) &&
                IsPx4SharedHealthDisplaySource(state));

        private static Func<string> Px4SystemHealthTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || raw == null || severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL ||
                !IsPx4SystemHealthDisplaySource(state))
                return null;

            var translation = Px4SystemHealthText(state.Version, raw);
            if (translation == null)
                return null;
            return () => IsPx4SystemHealthDisplaySource(state) ? translation() : null;
        }

        private static Func<string> Px4SystemHealthText(int version, string raw)
        {
            if (version == 2) // 1.18.0 reports full storage at less than 1 MiB.
            {
                if (raw == "[logger] Storage full: 0 MiB free\t")
                    return () => ReviewedLiteral(raw);
            }
            else
            {
                var storage = Px4LoggerStorage.Match(raw);
                if (storage.Success)
                    return ReviewedFormat(Px4LoggerStorageKey, storage.Groups[1].Value);
            }
            if (version == Px4Release1133)
                return null;

            bool cpuOnly = version == Px4Release1150;
            switch (raw)
            {
                case "Preflight Fail: Missing FMU SD Card":
                case "Preflight Fail: Crash dumps present on SD":
                case "Preflight Fail: Power module not connected":
                case "Preflight Fail: system power unavailable":
                    return () => ReviewedLiteral(raw);
                case "Preflight Fail: No CPU load information" when cpuOnly:
                case "Preflight Fail: No CPU and RAM load information" when !cpuOnly:
                    return () => ReviewedLiteral(raw);
            }

            foreach (var rule in Px4SystemHealthNumeric)
            {
                if (cpuOnly && rule.Key == Px4RamUsageKey)
                    continue;
                var pattern = rule.Key == Px4PowerRedundancyKey && IsEarlierPx4HealthCheckRelease(version)
                    ? Px4LegacyPowerRedundancy
                    : rule.Pattern;
                var match = pattern.Match(raw);
                if (match.Success)
                    return ReviewedNumericFormat(rule.Key, match);
            }

            return Px4NumberedSensorTranslation(raw);
        }

        // The shared estimator checks in these v6X releases also run on the reviewed stock airframes.
        private static Func<string> Px4EstimatorPreflightListTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || (state.Version != 6 && state.Version != 2) ||
                state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR ||
                severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL || !IsPx4SystemHealthDisplaySource(state))
                return null;

            switch (raw)
            {
                case "Preflight Fail: ekf2 missing data":
                case "Preflight Fail: horizontal velocity unstable":
                case "Preflight Fail: vertical velocity unstable":
                case "Preflight Fail: horizontal position unstable":
                case "Preflight Fail: height estimate not stable":
                case "Preflight Fail: High Accelerometer Bias":
                case "Preflight Fail: High Gyro Bias":
                case "Preflight Fail: heading estimate not stable" when state.Version == 6: // 1.17.0
                case "Preflight Fail: Strong magnetic interference" when state.Version == 6:
                case "Preflight Fail: heading estimate invalid" when state.Version == 2: // 1.18.0
                case "Preflight Fail: no heading reference" when state.Version == 2:
                    return () => IsPx4SystemHealthDisplaySource(state) ? ReviewedLiteral(raw) : null;
                default:
                    return null;
            }
        }

        private static class Px4DistanceDiagnostics
        {
            internal static readonly (Regex Pattern, string Key) Missing =
                (new Regex("\\APreflight\\ Fail:\\ Distance\\ Sensor\\ ([0-9])\\ missing\\z", RegexOptions.CultureInvariant), "Preflight Fail: Distance Sensor {0} missing");

            internal static readonly (Regex Pattern, string Key) InvalidData =
                (new Regex("\\APreflight\\ Fail:\\ No\\ valid\\ distance\\ sensor\\ ([0-9])\\ data\\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid distance sensor {0} data");
        }

        private static (Regex Pattern, string Key) Px4MissingDistanceSensor => Px4DistanceDiagnostics.Missing;

        private static (Regex Pattern, string Key) Px4InvalidDistanceSensorData => Px4DistanceDiagnostics.InvalidData;

        private static readonly (Regex Pattern, string Key) Px4AccelerometerClipping =
            (new Regex("\\AAccel\\ ([0-3])\\ clipping,\\ not\\ safe\\ to\\ fly!\\\t\\z", RegexOptions.CultureInvariant), "Accel {0} clipping, not safe to fly!\t");

        private static readonly (Regex Pattern, string Key) Px4GyroscopeClipping =
            (new Regex("\\AGyro\\ ([0-3])\\ clipping,\\ not\\ safe\\ to\\ fly!\\\t\\z", RegexOptions.CultureInvariant), "Gyro {0} clipping, not safe to fly!\t");

        private static readonly (Regex Pattern, string Key)[] Px4ReplaySensorDiagnostics =
        {
            Px4MissingDistanceSensor,
            Px4InvalidDistanceSensorData,
            Px4AccelerometerClipping,
            Px4GyroscopeClipping,
        };

        private const string Px4LogFilePathKey = "[logger] {0}\t";
        private static readonly Regex Px4LogFilePath = new Regex(
            @"\A\[logger\] (?<path>/fs/microsd/log/(?:" +
            @"[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])/(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60)" +
            @"|sess(?<session>[0-9]{3}|[1-9][0-9]{3,4})/log[1-9][0-9]{2})\.ulg)\t\z",
            RegexOptions.CultureInvariant);

        private static Func<string> Px4LogFileReplayTranslation(State state, string raw)
        {
            var match = Px4LogFilePath.Match(raw);
            if (!match.Success)
                return null;

            var session = match.Groups["session"];
            if (session.Success && !ushort.TryParse(session.Value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                return null;

            var translation = ReviewedFormat(Px4LogFilePathKey, match.Groups["path"].Value);
            return () => IsPx4SystemHealthSource(state) ? translation() : null;
        }

        // Official v6X builds v1.12.1-v1.12.3 and v1.13.0-v1.13.3 share these Commander wire spellings.
        private const string Px4LegacyAccelRange = "Preflight Fail: Accel Range, hold still on arming";
        private const string Px4LegacyGyroAdviceKey = "Preflight Advice: Gyro {0} inconsistent - Check Cal";
        private static readonly Regex Px4LegacyGyroAdvice = new Regex(
            @"\APreflight Advice: Gyro ([0-3]) inconsistent - Check Cal\z", RegexOptions.CultureInvariant);
        private static readonly (Regex Pattern, string Key)[] Px4LegacySensorFailures =
        {
            (new Regex(@"\APreflight Fail: Accel Sensor ([0-3]) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Accel ([0-3])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Accel {0}"),
            (new Regex(@"\APreflight Fail: Accel ([0-3]) uncalibrated\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} uncalibrated"),
            (new Regex(@"\APreflight Fail: Accel ([0-3]) inconsistent - Check Cal\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} inconsistent - check cal"),
            (new Regex(@"\APreflight Fail: Gyro Sensor ([0-3]) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Gyro ([0-3])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Gyro {0}"),
            (new Regex(@"\APreflight Fail: Gyro ([0-3]) uncalibrated\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} uncalibrated"),
            (new Regex(@"\APreflight Fail: Gyro ([0-3]) inconsistent - Check Cal\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} inconsistent - check cal"),
            (new Regex(@"\APreflight Fail: Compass Sensor ([0-3]) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Compass ([0-3])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Compass {0}"),
            (new Regex(@"\APreflight Fail: Compass ([0-3]) uncalibrated\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass {0} uncalibrated"),
            (new Regex(@"\APreflight Fail: Compass #([0-3]) fault\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass {0} fault"),
            (new Regex(@"\APreflight Fail: Baro Sensor ([0-3]) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: barometer {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Baro ([0-3])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Baro {0}"),
            Px4CompassInconsistency,
        };

        private static Func<string> Px4LegacySensorReplayTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || raw == null || !IsEarlierPx4DiagnosticSource(state))
                return null;

            // The Accel advisory occupies all 50 bytes and this old sender emits no terminal chunk.
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                var advice = Px4LegacyGyroAdvice.Match(raw);
                if (!advice.Success)
                    return null;
                var translation = ReviewedNumericFormat(Px4LegacyGyroAdviceKey, advice);
                return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
            }
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            if (raw == Px4LegacyAccelRange)
                return () => IsEarlierPx4DiagnosticSource(state) ? ReviewedLiteral(raw) : null;

            foreach (var rule in Px4LegacySensorFailures)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success)
                {
                    var translation = ReviewedNumericFormat(rule.Key, match);
                    return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
                }
            }
            return null;
        }

        private static readonly (Regex Pattern, string Key)[] Px413DistanceNotices =
        {
            (new Regex(@"\APreflight Fail: distance sensor ([0-3]) missing\z", RegexOptions.CultureInvariant),
                Px4MissingDistanceSensor.Key),
            (new Regex(@"\APreflight Fail: no valid data from distance sensor ([0-3])\z", RegexOptions.CultureInvariant),
                Px4InvalidDistanceSensorData.Key),
        };

        // SYS_HAS_NUM_DIST in the reviewed v6X builds permits up to four zero-based instances.
        private static Func<string> Px413DistanceReplayTranslation(State state, string raw, byte severity)
        {
            if (!IsPx413SensorRelease(state.Version) || state.Heartbeat != Family.Px4 ||
                raw == null || severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL ||
                !IsEarlierPx4DiagnosticSource(state))
                return null;

            foreach (var rule in Px413DistanceNotices)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success)
                {
                    var translation = ReviewedNumericFormat(rule.Key, match);
                    return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
                }
            }
            return null;
        }

        private const string Px4CompassDeviceUncalibratedKey = "Preflight Fail: Compass #{0} {1} uncalibrated";
        private const string Px4CompassUncalibratedKey = "Preflight Fail: Compass {0} uncalibrated";
        private static readonly Regex Px4CompassDeviceUncalibrated = new Regex(
            @"\APreflight Fail: Compass #([0-3]) (0|[1-9][0-9]{0,8}) uncalibrated\z", RegexOptions.CultureInvariant);
        private static readonly Regex Px4CompassHashUncalibrated = new Regex(
            @"\APreflight Fail: Compass #([0-3]) uncalibrated\z", RegexOptions.CultureInvariant);
        private static readonly (Regex Pattern, string Key)[] Px4EarlySensorFailures =
        {
            (new Regex(@"\APreflight Fail: Accel Sensor #(0) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Accel #([0-2])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Accel {0}"),
            (new Regex(@"\APreflight Fail: Accel #([0-2]) uncalibrated\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} uncalibrated"),
            (new Regex(@"\APreflight Fail: Gyro Sensor #(0) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Gyro #([0-2])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Gyro {0}"),
            (new Regex(@"\APreflight Fail: Gyro #([0-2]) uncalibrated\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} uncalibrated"),
            (new Regex(@"\APreflight Fail: Compass Sensor #(0) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass Sensor {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Compass #([0-3])\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Compass {0}"),
            (new Regex(@"\APreflight Fail: Baro Sensor #(0) missing\z", RegexOptions.CultureInvariant), "Preflight Fail: barometer {0} missing"),
            (new Regex(@"\APreflight Fail: no valid data from Baro #(0)\z", RegexOptions.CultureInvariant), "Preflight Fail: No valid data from Baro {0}"),
        };

        private static Func<string> Px4EarlySensorReplayTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || raw == null || !IsEarlierPx4DiagnosticSource(state))
                return null;

            var translation = Px4EarlySensorText(state.Version, raw, severity);
            if (translation == null)
                return null;
            return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
        }

        // These Commander versions number sensor instances with '#'. Only instance zero is mandatory.
        private static Func<string> Px4EarlySensorText(int version, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                if (raw == "Preflight Advice: Accels inconsistent - Check Cal" ||
                    raw == "Preflight Advice: Gyros inconsistent - Check Cal")
                    return () => ReviewedLiteral(raw);
                return null;
            }
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            switch (raw)
            {
                case Px4LegacyAccelRange:
                case "Preflight Fail: Accels inconsistent - Check Cal":
                case "Preflight Fail: Gyros inconsistent - Check Cal":
                case "Primary compass not found":
                case "Primary accelerometer not found":
                case "Primary gyro not found":
                case "Preflight Fail: Compass Sensors inconsistent" when version <= Px4Release192:
                    return () => ReviewedLiteral(raw);
            }

            // These two builds append a decimal device ID. Ten digits fill all 50 bytes,
            // and the old sender does not transmit a terminal chunk for that length.
            bool compassReportsDevice = version == Px4Release1110 || version == Px4Release1111;
            var compass = (compassReportsDevice ? Px4CompassDeviceUncalibrated : Px4CompassHashUncalibrated).Match(raw);
            if (compass.Success)
                return ReviewedNumericFormat(compassReportsDevice ? Px4CompassDeviceUncalibratedKey : Px4CompassUncalibratedKey, compass);

            if (version >= Px4Release1100)
            {
                var angle = Px4CompassInconsistency.Pattern.Match(raw);
                if (angle.Success)
                    return ReviewedNumericFormat(Px4CompassInconsistency.Key, angle);
            }

            foreach (var rule in Px4EarlySensorFailures)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success)
                    return ReviewedNumericFormat(rule.Key, match);
            }
            return null;
        }

        private const string Px4UppercaseAccelSelfTestKey = "PREFLIGHT FAIL: ACCEL #{0} TEST FAILED: {1}";
        private static readonly Regex Px4UppercaseAccelSelfTest = new Regex(
            @"\APREFLIGHT FAIL: ACCEL #([0-2]) TEST FAILED: (-?[1-9][0-9]{0,9})\z", RegexOptions.CultureInvariant);
        private static readonly (Regex Pattern, string Key)[] Px4UppercaseSensorFailures =
        {
            (new Regex(@"\APREFLIGHT FAIL: NO MAG SENSOR #(0)\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass Sensor {0} missing"),
            (new Regex(@"\APREFLIGHT FAIL: MAG #([0-3]) UNCALIBRATED\z", RegexOptions.CultureInvariant), "Preflight Fail: Compass {0} uncalibrated"),
            (new Regex(@"\APREFLIGHT FAIL: MAG #([0-3]) SELFTEST FAILED\z", RegexOptions.CultureInvariant), "PREFLIGHT FAIL: MAG #{0} SELFTEST FAILED"),
            (new Regex(@"\APREFLIGHT FAIL: NO ACCEL SENSOR #(0)\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel Sensor {0} missing"),
            (new Regex(@"\APREFLIGHT FAIL: ACCEL #([0-2]) UNCALIBRATED\z", RegexOptions.CultureInvariant), "Preflight Fail: Accel {0} uncalibrated"),
            (new Regex(@"\APREFLIGHT FAIL: NO GYRO SENSOR #(0)\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro Sensor {0} missing"),
            (new Regex(@"\APREFLIGHT FAIL: GYRO #([0-2]) UNCALIBRATED\z", RegexOptions.CultureInvariant), "Preflight Fail: Gyro {0} uncalibrated"),
            (new Regex(@"\APREFLIGHT FAIL: GYRO #([0-2]) SELFTEST FAILED\z", RegexOptions.CultureInvariant), "PREFLIGHT FAIL: GYRO #{0} SELFTEST FAILED"),
            (new Regex(@"\APREFLIGHT FAIL: NO BARO SENSOR #(0)\z", RegexOptions.CultureInvariant), "Preflight Fail: barometer {0} missing"),
        };

        private static Func<string> Px4UppercaseSensorReplayTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || raw == null || !IsEarlierPx4DiagnosticSource(state))
                return null;
            var translation = Px4UppercaseSensorText(state.Version, raw, severity);
            if (translation == null)
                return null;
            return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
        }

        private static Func<string> Px4UppercaseSensorText(int version, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                switch (raw)
                {
                    case "PREFLIGHT ADVICE: ACCELS INCONSISTENT - CHECK CAL":
                        return () => ReviewedLiteral("Preflight Advice: Accels inconsistent - Check Cal");
                    case "PREFLIGHT ADVICE: GYROS INCONSISTENT - CHECK CAL":
                        return () => ReviewedLiteral("Preflight Advice: Gyros inconsistent - Check Cal");
                }
            }
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            switch (raw)
            {
                case "PREFLIGHT FAIL: ACCELS INCONSISTENT - CHECK CAL":
                    return () => ReviewedLiteral("Preflight Fail: Accels inconsistent - Check Cal");
                case "PREFLIGHT FAIL: GYROS INCONSISTENT - CHECK CAL":
                    return () => ReviewedLiteral("Preflight Fail: Gyros inconsistent - Check Cal");
                case "PREFLIGHT FAIL: MAG SENSORS INCONSISTENT":
                    return () => ReviewedLiteral("Preflight Fail: Compass Sensors inconsistent");
                case "PREFLIGHT FAIL: ACCEL RANGE, hold still on arming":
                    return () => ReviewedLiteral(Px4LegacyAccelRange);
                case "PREFLIGHT FAIL: ACCEL READ":
                case "Warning: Primary compass not found" when version == Px4Release170:
                case "Warning: Primary accelerometer not found" when version == Px4Release170:
                case "Warning: Primary gyro not found" when version == Px4Release170:
                case "warning: primary barometer not operational" when version == Px4Release170:
                case "Primary compass not found" when version != Px4Release170:
                case "Primary accelerometer not found" when version != Px4Release170:
                case "Primary gyro not found" when version != Px4Release170:
                case "Primary barometer not operational" when version != Px4Release170:
                    return () => ReviewedLiteral(raw);
            }

            return Px4UppercaseAccelWithResult(raw) ?? Px4SharedUppercaseSensorText(raw, '3');
        }

        private static Func<string> Px4UppercaseAccelWithResult(string raw)
        {
            var failure = Px4UppercaseAccelSelfTest.Match(raw);
            return failure.Success && int.TryParse(failure.Groups[2].Value, NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out _)
                ? ReviewedNumericFormat(Px4UppercaseAccelSelfTestKey, failure) : null;
        }

        private static Func<string> Px4SharedUppercaseSensorText(string raw, char highestIndex)
        {
            foreach (var rule in Px4UppercaseSensorFailures)
            {
                var match = rule.Pattern.Match(raw);
                if (match.Success && match.Groups[1].Value[0] <= highestIndex)
                    return ReviewedNumericFormat(rule.Key, match);
            }
            return null;
        }

        private const string Px4FirstAccelSelfTestKey = "PREFLIGHT FAIL: ACCEL #{0} SELFTEST FAILED";
        private static readonly Regex Px4FirstAccelSelfTest = new Regex(
            @"\APREFLIGHT FAIL: ACCEL #([0-2]) SELFTEST FAILED\z", RegexOptions.CultureInvariant);

        private static Func<string> Px4SourcePinnedUppercaseText(Px4SourceSensorProfile profile, string raw, byte severity)
        {
            bool hasImuConsistency = profile == Px4SourceSensorProfile.ImuConsistency ||
                                     profile == Px4SourceSensorProfile.CompassConsistency;
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO && hasImuConsistency)
            {
                if (raw == "PREFLIGHT ADVICE: ACCELS INCONSISTENT - CHECK CAL")
                    return () => ReviewedLiteral("Preflight Advice: Accels inconsistent - Check Cal");
                if (raw == "PREFLIGHT ADVICE: GYROS INCONSISTENT - CHECK CAL")
                    return () => ReviewedLiteral("Preflight Advice: Gyros inconsistent - Check Cal");
            }

            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            switch (raw)
            {
                case "PREFLIGHT FAIL: ACCEL RANGE, hold still on arming":
                    return () => ReviewedLiteral(Px4LegacyAccelRange);
                case "PREFLIGHT FAIL: ACCEL READ":
                    return () => ReviewedLiteral(raw);
                case "Warning: Primary compass not found" when profile != Px4SourceSensorProfile.FirstSelfTest:
                case "Warning: Primary accelerometer not found" when profile != Px4SourceSensorProfile.FirstSelfTest:
                case "Warning: Primary gyro not found" when profile != Px4SourceSensorProfile.FirstSelfTest:
                case "warning: primary barometer not operational" when profile != Px4SourceSensorProfile.FirstSelfTest:
                    return () => ReviewedLiteral(raw);
                case "PREFLIGHT FAIL: ACCELS INCONSISTENT - CHECK CAL" when hasImuConsistency:
                    return () => ReviewedLiteral("Preflight Fail: Accels inconsistent - Check Cal");
                case "PREFLIGHT FAIL: GYROS INCONSISTENT - CHECK CAL" when hasImuConsistency:
                    return () => ReviewedLiteral("Preflight Fail: Gyros inconsistent - Check Cal");
                case "PREFLIGHT FAIL: MAG SENSORS INCONSISTENT" when profile == Px4SourceSensorProfile.CompassConsistency:
                    return () => ReviewedLiteral("Preflight Fail: Compass Sensors inconsistent");
                case "PREFLIGHT FAIL: EKF HIGH IMU ACCEL BIAS" when hasImuConsistency || profile == Px4SourceSensorProfile.ImuBias:
                    return () => ReviewedLiteral("Preflight Fail: High Accelerometer Bias");
                case "PREFLIGHT FAIL: EKF HIGH IMU GYRO BIAS" when hasImuConsistency || profile == Px4SourceSensorProfile.ImuBias:
                    return () => ReviewedLiteral("Preflight Fail: High Gyro Bias");
            }

            var common = Px4SharedUppercaseSensorText(raw, hasImuConsistency ? '3' : '2');
            if (common != null)
                return common;

            if (profile != Px4SourceSensorProfile.FirstSelfTest && profile != Px4SourceSensorProfile.FirstSelfTestWithPrimary)
                return Px4UppercaseAccelWithResult(raw);

            var failure = Px4FirstAccelSelfTest.Match(raw);
            return failure.Success ? ReviewedNumericFormat(Px4FirstAccelSelfTestKey, failure) : null;
        }

        private static Func<string> Px4SourcePinnedReplayTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || raw == null)
                return null;

            var profile = Px4SourcePinnedBuilds[state.Version - FirstPx4SourcePinnedRelease].Profile;
            bool sharedChecks = profile == Px4SourceSensorProfile.Modern;
            if (!(sharedChecks ? IsPx4HealthReplaySource(state) : IsEarlierPx4DiagnosticSource(state)))
                return null;

            Func<string> translation;
            switch (profile)
            {
                case Px4SourceSensorProfile.Modern:
                    translation = severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL ? Px4SourcePinnedModernSensorText(raw) : null;
                    break;
                case Px4SourceSensorProfile.HashNumbered:
                    // 1.10.2 shares the same PreflightCheck source object as 1.10.1.
                    translation = Px4EarlySensorText(Px4Release1101, raw, severity);
                    if (translation == null && severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
                        (raw == "Primary barometer not operational" || raw == "Preflight Fail: High Accelerometer Bias" ||
                         raw == "Preflight Fail: High Gyro Bias"))
                        translation = () => ReviewedLiteral(raw);
                    break;
                case Px4SourceSensorProfile.SplitSensorChecks:
                    return Px4LegacySensorReplayTranslation(state, raw, severity);
                default:
                    translation = Px4SourcePinnedUppercaseText(profile, raw, severity);
                    break;
            }

            if (translation == null) return null;
            return () => (sharedChecks ? IsPx4HealthReplaySource(state) : IsEarlierPx4DiagnosticSource(state))
                ? translation() : null;
        }

        private static Func<string> Px4SourcePinnedModernSensorText(string raw)
        {
            var translation = Px4NumberedSensorTranslation(raw);
            if (translation != null)
                return translation;

            var count = Px4CompassCount.Pattern.Match(raw);
            if (count.Success && count.Groups[1].Value[0] < count.Groups[2].Value[0])
                return ReviewedNumericFormat(Px4CompassCount.Key, count);

            var angle = Px4CompassInconsistency.Pattern.Match(raw);
            return angle.Success ? ReviewedNumericFormat(Px4CompassInconsistency.Key, angle) : null;
        }

        [Flags]
        private enum Px4StorageFormat
        {
            None = 0,
            Sdlog2 = 1,
            Log = 2,
            Blackbox = 4,
            BlackboxMissingCard = 8,
            Logger = 16,
            LoggerWithTab = 32,
        }

        private static Px4StorageFormat HistoricalPx4StorageFormats(int version)
        {
            if (IsPx4SourcePinnedRelease(version))
                return Px4SourcePinnedBuilds[version - FirstPx4SourcePinnedRelease].Storage;

            switch (version)
            {
                case Px4Release170:
                case Px4Release180:
                case Px4Release181:
                case Px4Release182:
                    return Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger;
                case Px4Release190:
                case Px4Release191:
                case Px4Release192:
                case Px4Release1100:
                case Px4Release1101:
                case Px4Release1110:
                case Px4Release1111:
                case Px4Release1112:
                case Px4Release1113:
                case Px4Release121:
                case Px4Release122:
                case Px4Release123:
                    return Px4StorageFormat.Logger;
                case Px4Release1130:
                case Px4Release1131:
                case Px4Release1132:
                case 9:
                case 5:
                    return Px4StorageFormat.LoggerWithTab;
                default:
                    return Px4StorageFormat.None;
            }
        }

        private static readonly Regex Px4LegacyMicroSdSpace = new Regex(
            @"\A(?<notice>no space on MicroSD: |space on MicroSD low: )(?<mib>[0-9]|[1-9][0-9]) MiB\z",
            RegexOptions.CultureInvariant);

        private static Func<string> HistoricalPx4StorageText(Px4StorageFormat formats, string raw)
        {
            if (raw.StartsWith("[logger] ", StringComparison.Ordinal))
            {
                bool withTab = (formats & Px4StorageFormat.LoggerWithTab) != 0;
                if (!withTab && (formats & Px4StorageFormat.Logger) == 0)
                    return null;

                var logger = Px4LoggerStorage.Match(withTab ? raw : raw + "	");
                return logger.Success ? ReviewedFormat(Px4LoggerStorageKey, logger.Groups[1].Value) : null;
            }

            if (raw == "[blackbox] no microSD card, disabling logging" &&
                (formats & Px4StorageFormat.BlackboxMissingCard) != 0)
                return () => ReviewedLiteral(raw);

            string prefix;
            if ((formats & Px4StorageFormat.Sdlog2) != 0)
                prefix = "[sdlog2] ";
            else if ((formats & Px4StorageFormat.Log) != 0)
                prefix = "[log] ";
            else if ((formats & Px4StorageFormat.Blackbox) != 0)
                prefix = "[blackbox] ";
            else
                return null;

            if (!raw.StartsWith(prefix, StringComparison.Ordinal))
                return null;

            var body = raw.Substring(prefix.Length);
            switch (body)
            {
                case "error creating log dir":
                case "ERR: max files 999":
                    return () => ReviewedLiteral(raw);
            }

            var space = Px4LegacyMicroSdSpace.Match(body);
            if (!space.Success)
                return null;

            string mib = space.Groups["mib"].Value;
            var notice = space.Groups["notice"].Value;
            // The failure path is below 50 MiB. The low-space notice is below 100 MiB.
            if (notice == "no space on MicroSD: " && mib.Length == 2 && mib[0] >= '5')
                return null;

            return ReviewedFormat(prefix + notice + "{0} MiB", mib);
        }

        private enum Px4LoadFormat
        {
            None,
            LegacyCpu,
            CpuOnly,
            CpuAndRam,
        }

        private static Px4LoadFormat HistoricalPx4LoadFormat(int version)
        {
            switch (version)
            {
                case Px4Release1110:
                case Px4Release1111:
                case Px4Release1112:
                case Px4Release1113:
                case Px4Release121:
                case Px4Release122:
                case Px4Release123:
                case Px4Release1130:
                case Px4Release1131:
                case Px4Release1132:
                case Px4Release1133:
                    return Px4LoadFormat.LegacyCpu;
                case 9: // 1.15.4
                    return Px4LoadFormat.CpuOnly;
                case 5: // 1.16.2
                    return Px4LoadFormat.CpuAndRam;
            }

            if (!IsPx4SourcePinnedRelease(version))
                return Px4LoadFormat.None;

            switch (Px4SourcePinnedBuilds[version - FirstPx4SourcePinnedRelease].Version)
            {
                case 0x010c00ff: // 1.12.0
                    return Px4LoadFormat.LegacyCpu;
                case 0x010e00ff: // 1.14.0–1.14.4
                case 0x010e01ff:
                case 0x010e02ff:
                case 0x010e03ff:
                case 0x010e04ff:
                case 0x010f01ff: // 1.15.1–1.15.3
                case 0x010f02ff:
                case 0x010f03ff:
                    return Px4LoadFormat.CpuOnly;
                case 0x011001ff:
                case 0x011001c0:
                    return Px4LoadFormat.CpuAndRam;
                default:
                    return Px4LoadFormat.None;
            }
        }

        private static Func<string> HistoricalPx4LoadText(Px4LoadFormat format, string raw)
        {
            if (format == Px4LoadFormat.None)
                return null;

            if (format == Px4LoadFormat.LegacyCpu)
            {
                if (!raw.StartsWith("Fail: ", StringComparison.Ordinal))
                    return null;

                // Arming/PreFlightCheck sends this shorter spelling with the same CPU value.
                raw = "Preflight " + raw;
            }

            bool hasRam = format == Px4LoadFormat.CpuAndRam;
            if (raw == (hasRam ? "Preflight Fail: No CPU and RAM load information" :
                                 "Preflight Fail: No CPU load information"))
                return () => ReviewedLiteral(raw);

            var cpu = Px4CpuLoad.Pattern.Match(raw);
            if (cpu.Success)
                return ReviewedNumericFormat(Px4CpuLoad.Key, cpu);

            if (!hasRam)
                return null;

            var ram = Px4RamUsage.Pattern.Match(raw);
            return ram.Success ? ReviewedNumericFormat(Px4RamUsage.Key, ram) : null;
        }

        private const string Px4LegacyMissingFmuSdCard = "Warning! Missing FMU SD Card.";
        private const string Px4MissingFmuSdCard = "Preflight Fail: Missing FMU SD Card";
        private const string Px4CrashDumpsOnSdCard = "Preflight Fail: Crash dumps present on SD";
        private const string Px4LongCrashDumpsOnSdCard = "Preflight Fail: Crash dumps present on SD, vehicle needs service";
        private const string Px4WatchdogDumpsOnSdCard = "Preflight Fail: Task watchdog dumps present on SD";

        private static Func<string> HistoricalPx4SdCardReplayTranslation(State state, string raw, byte severity,
            bool assembled = false)
        {
            if (state.Heartbeat != Family.Px4 || severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL ||
                !IsPx4HealthReplaySource(state))
                return null;

            uint version = IsPx4SourcePinnedRelease(state.Version)
                ? Px4SourcePinnedBuilds[state.Version - FirstPx4SourcePinnedRelease].Version
                : 0;
            bool usesLongCrashNotice = version == 0x010e00ff || version == 0x010e01ff ||
                version == 0x010e02ff || version == 0x010e03ff || version == 0x010e04ff;
            bool usesShortCrashNotice = state.Version == 9 || state.Version == 5 ||
                version == 0x010f01ff || version == 0x010f02ff || version == 0x010f03ff ||
                version == 0x011001ff || version == 0x011001c0;

            switch (raw)
            {
                case Px4LegacyMissingFmuSdCard when version == 0x010c00ff || IsPx4LegacySensorRelease(state.Version):
                case Px4MissingFmuSdCard when usesLongCrashNotice || usesShortCrashNotice:
                case Px4CrashDumpsOnSdCard when usesShortCrashNotice:
                case Px4LongCrashDumpsOnSdCard when usesLongCrashNotice && assembled:
                case Px4WatchdogDumpsOnSdCard when state.Version == 2:
                    return () => IsPx4HealthReplaySource(state) ? ReviewedLiteral(raw) : null;
                default:
                    return null;
            }
        }

        private enum Px4ElectricalFormat
        {
            None,
            CapitalizedVoltage,
            Voltage,
            LegacyPowerChecks,
            ModernPowerChecks,
        }

        private static Px4ElectricalFormat HistoricalPx4ElectricalFormat(int release)
        {
            switch (release)
            {
                case Px4Release180:
                case Px4Release181:
                case Px4Release182:
                    return Px4ElectricalFormat.CapitalizedVoltage;
                case Px4Release190:
                case Px4Release191:
                case Px4Release192:
                case Px4Release1100:
                case Px4Release1101:
                    return Px4ElectricalFormat.Voltage;
                case Px4Release1110:
                case Px4Release1111:
                case Px4Release1112:
                case Px4Release1113:
                case Px4Release121:
                case Px4Release122:
                case Px4Release123:
                case Px4Release1130:
                case Px4Release1131:
                case Px4Release1132:
                case Px4Release1133:
                    return Px4ElectricalFormat.LegacyPowerChecks;
                case 9: // 1.15.4
                case 5: // 1.16.2
                    return Px4ElectricalFormat.ModernPowerChecks;
            }

            if (!IsPx4SourcePinnedRelease(release))
                return Px4ElectricalFormat.None;

            switch (Px4SourcePinnedBuilds[release - FirstPx4SourcePinnedRelease].Version)
            {
                case 0x010a02ff: // 1.10.2
                    return Px4ElectricalFormat.Voltage;
                case 0x010c00ff: // 1.12.0
                    return Px4ElectricalFormat.LegacyPowerChecks;
                case 0x010e00ff:
                case 0x010e01ff:
                case 0x010e02ff:
                case 0x010e03ff:
                case 0x010e04ff:
                case 0x010f01ff:
                case 0x010f02ff:
                case 0x010f03ff:
                case 0x011001ff:
                case 0x011001c0:
                    return Px4ElectricalFormat.ModernPowerChecks;
                default:
                    return Px4ElectricalFormat.None;
            }
        }

        private static Func<string> HistoricalPx4ElectricalReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL ||
                !IsPx4HealthReplaySource(state))
                return null;

            var format = HistoricalPx4ElectricalFormat(state.Version);
            if (format == Px4ElectricalFormat.None)
                return null;

            var translation = HistoricalPx4ElectricalText(format, raw);
            if (translation == null)
                return null;
            return () => IsPx4HealthReplaySource(state) ? translation() : null;
        }

        private static Func<string> HistoricalPx4ElectricalText(Px4ElectricalFormat format, string raw)
        {
            const string preflightPrefix = "Preflight Fail: ";
            const string cautionPrefix = "CAUTION: ";
            bool legacyChecks = format == Px4ElectricalFormat.LegacyPowerChecks;
            bool modernChecks = format == Px4ElectricalFormat.ModernPowerChecks;

            if (legacyChecks && raw == "system power unavailable")
                return () => ReviewedLiteral("Preflight Fail: system power unavailable");

            if (modernChecks && (raw == "Preflight Fail: system power unavailable" ||
                                 raw == "Preflight Fail: Power module not connected"))
                return () => ReviewedLiteral(raw);

            if (legacyChecks || modernChecks)
            {
                var redundancy = Px4LegacyPowerRedundancy.Match(legacyChecks ? preflightPrefix + raw : raw);
                if (redundancy.Success &&
                    int.Parse(redundancy.Groups[1].Value, CultureInfo.InvariantCulture) <
                    int.Parse(redundancy.Groups[2].Value, CultureInfo.InvariantCulture))
                    return ReviewedNumericFormat(Px4PowerRedundancyKey, redundancy);
            }

            bool caution = !modernChecks && raw.StartsWith(cautionPrefix, StringComparison.Ordinal);
            if (format == Px4ElectricalFormat.CapitalizedVoltage)
            {
                string sourcePrefix = caution ? "CAUTION: Avionics power " : "PREFLIGHT FAIL: Avionics power low: ";
                if (!raw.StartsWith(sourcePrefix, StringComparison.Ordinal))
                    return null;

                string canonicalPrefix = caution ? "Preflight Fail: Avionics Power " : "Preflight Fail: Avionics Power low: ";
                raw = canonicalPrefix + raw.Substring(sourcePrefix.Length);
            }
            else if (caution)
            {
                raw = preflightPrefix + raw.Substring(cautionPrefix.Length);
            }

            var low = Px4AvionicsPowerLow.Pattern.Match(raw);
            if (low.Success)
                return ReviewedNumericFormat(caution ? "CAUTION: Avionics Power low: {0} Volt" : Px4AvionicsPowerLow.Key, low);

            if (!modernChecks && !caution)
                return null;

            var high = Px4AvionicsPowerHigh.Pattern.Match(raw);
            return high.Success ? ReviewedNumericFormat(caution ? "CAUTION: Avionics Power high: {0} Volt" :
                Px4AvionicsPowerHigh.Key, high) : null;
        }

        [Flags]
        private enum Px4LinkFormat
        {
            None = 0,
            Numbered = 1,
            Legacy = 2,
            LegacyCriticalGround = 4,
            LegacyInfoGround = 8,
            TabbedData = 16,
            TabbedGcs = 32,
            Current = 64,
        }

        private const Px4LinkFormat NamedLink = Px4LinkFormat.Legacy | Px4LinkFormat.LegacyCriticalGround | Px4LinkFormat.LegacyInfoGround;
        private const Px4LinkFormat TabbedLink = Px4LinkFormat.TabbedData | Px4LinkFormat.TabbedGcs;
        private const string Px4NumberedLinkLost = "data link #{0} lost";
        private const string Px4NumberedLinkRegained = "data link #{0} regained";
        private static readonly Regex Px4NumberedLink = new Regex(@"\Adata link #([0-3]) (lost|regained)\z",
            RegexOptions.CultureInvariant);

        private static readonly Dictionary<(byte Severity, string Raw), (Px4LinkFormat Formats, string Key)> HistoricalPx4LinkLiterals =
            new Dictionary<(byte, string), (Px4LinkFormat, string)>
            {
                [(2, "ALL DATA LINKS LOST")] = (Px4LinkFormat.Numbered, null),
                [(6, "Data link regained")] = (NamedLink, null),
                [(6, "Onboard controller regained")] = (NamedLink, "Onboard controller regained\t"),
                [(2, "High latency data link lost")] = (NamedLink, "High latency data link lost\t"),
                [(2, "Data link lost")] = (Px4LinkFormat.Legacy, null),
                [(2, "Onboard controller lost")] = (Px4LinkFormat.Legacy, null),
                [(2, "Connection to ground station lost")] = (Px4LinkFormat.LegacyCriticalGround, "Connection to ground station lost\t"),
                [(6, "Connection to ground station lost")] = (Px4LinkFormat.LegacyInfoGround, "Connection to ground station lost\t"),
                [(2, "Connection to mission computer lost")] = (Px4LinkFormat.LegacyCriticalGround | Px4LinkFormat.LegacyInfoGround,
                    "Connection to mission computer lost\t"),
                [(6, "Data link regained\t")] = (Px4LinkFormat.TabbedData, "Data link regained"),
                [(6, "Onboard controller regained\t")] = (TabbedLink, null),
                [(6, "Connection to ground station lost\t")] = (TabbedLink, null),
                [(2, "Connection to mission computer lost\t")] = (TabbedLink, null),
                [(2, "High latency data link lost\t")] = (TabbedLink, null),
                [(2, "Control high latency failed! Telemetry unavailable\t")] = (TabbedLink | Px4LinkFormat.Current, null),
                [(6, "GCS connection regained\t")] = (Px4LinkFormat.TabbedGcs, null),
                [(4, "Preflight Fail: No connection to the ground control station\t")] = (Px4LinkFormat.TabbedGcs, null),
            };

        private static Px4LinkFormat HistoricalPx4LinkFormat(int release)
        {
            if (IsPx4FullFingerprintRelease(release))
                return Px4LinkFormat.Numbered;
            if (IsPx413SensorRelease(release))
                return Px4LinkFormat.TabbedData;
            if (IsEarlierPx4HealthCheckRelease(release) || release == 9 || release == 5)
                return Px4LinkFormat.TabbedGcs;
            if (release == 6 || release == 2)
                return Px4LinkFormat.Current;

            switch (release)
            {
                case Px4Release190:
                case Px4Release191:
                case Px4Release192:
                case Px4Release1100:
                case Px4Release1101:
                    return Px4LinkFormat.Legacy;
                case Px4Release1110:
                case Px4Release1111:
                case Px4Release1112:
                case Px4Release1113:
                    return Px4LinkFormat.LegacyCriticalGround;
                case Px4Release121:
                case Px4Release122:
                case Px4Release123:
                    return Px4LinkFormat.LegacyInfoGround;
            }

            if (!IsPx4SourcePinnedRelease(release))
                return Px4LinkFormat.None;

            var pin = Px4SourcePinnedBuilds[release - FirstPx4SourcePinnedRelease];
            switch (pin.Version)
            {
                case 0x010a02ff:
                    return Px4LinkFormat.Legacy;
                case 0x010c00ff:
                    return Px4LinkFormat.LegacyInfoGround;
                case 0x010e00ff:
                case 0x010e01ff:
                case 0x010e02ff:
                case 0x010e03ff:
                case 0x010e04ff:
                case 0x010f01ff:
                case 0x010f02ff:
                case 0x010f03ff:
                case 0x011001ff:
                case 0x011001c0:
                    return Px4LinkFormat.TabbedGcs;
            }

            switch (pin.Profile)
            {
                case Px4SourceSensorProfile.FirstSelfTest:
                case Px4SourceSensorProfile.FirstSelfTestWithPrimary:
                case Px4SourceSensorProfile.AccelTestWithResult:
                case Px4SourceSensorProfile.ImuBias:
                case Px4SourceSensorProfile.ImuConsistency:
                case Px4SourceSensorProfile.CompassConsistency:
                    return Px4LinkFormat.Numbered;
                default:
                    return Px4LinkFormat.None;
            }
        }

        private static Func<string> HistoricalPx4LinkReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || !IsEarlierPx4DiagnosticSource(state))
                return null;

            return Px4LinkTranslation(state, raw, severity, HistoricalPx4LinkFormat(state.Version));
        }

        private static Func<string> Px4LinkTranslation(State state, string raw, byte severity, Px4LinkFormat format)
        {
            if (HistoricalPx4LinkLiterals.TryGetValue((severity, raw), out var rule) && (rule.Formats & format) != 0)
                return () => IsEarlierPx4DiagnosticSource(state) ? ReviewedLiteral(rule.Key ?? raw) : null;

            if (format != Px4LinkFormat.Numbered || severity != (byte)MAVLink.MAV_SEVERITY.INFO)
                return null;

            var link = Px4NumberedLink.Match(raw);
            if (!link.Success)
                return null;

            var translation = ReviewedFormat(link.Groups[2].Value == "lost" ? Px4NumberedLinkLost : Px4NumberedLinkRegained,
                link.Groups[1].Value);
            return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
        }

        // A received but unrecognised AUTOPILOT_VERSION sets Conflict. Only a missing
        // version may use the common, complete STATUSTEXT spellings in older logs.
        private static bool IsPx4HeartbeatOnly(State state) =>
            state.Version == 0 && state.Heartbeat == Family.Px4 && !state.Conflict &&
            IsEarlierPx4DiagnosticSource(state);

        // Legacy fixed-wing STATUSTEXT carries a signed downward offset and an
        // unsigned distance. Both fields use one decimal place, including zeroes.
        private static readonly Regex Px4LandingOffset = ExactHistoricalFormat(
            @"Move down (-(?:0|[1-9][0-9]*)\.[0-9])m or move further away by ((?:0|[1-9][0-9]*)\.[0-9])m\.");

        // Only these complete, unambiguous health messages can use the historical
        // severity table without a release. Do not infer a version from the wording.
        private static bool IsPx4CommonReplayHealth(string raw, byte severity, bool fixedWing)
        {
            switch (raw)
            {
                case "PREFLIGHT FAIL: CHECK AIRSPEED CAL OR PITOT" when fixedWing:
                case "Preflight Fail: check Airspeed Cal or Pitot" when fixedWing:
                case "Preflight Fail: High Gyro Bias":
                case "Preflight Fail: Battery unhealthy":
                case "Preflight Fail: ESC telemetry missing":
                case "Preflight Fail: GPS PDOP too high":
                case "Error loading settings\t":
                case "Error saving settings\t":
                case "GPS fix lost":
                case "GPS fix regained":
                case Px4GnssFusionStopped:
                case Px4GnssFusionStarted:
                case "LOW BATTERY, RETURN TO LAND ADVISED":
                case "CRITICAL BATTERY, RETURN TO LAUNCH ADVISED!":
                case "DANGEROUS BATTERY LEVEL, LANDING ADVISED!":
                case "Failsafe mode enabled":
                case "Failsafe mode disabled":
                case "ARMED by arm/disarm component command":
                case "DISARMED by arm/disarm component command":
                case "Planned mission fails check. Please upload again.":
                    return HistoricalPx4HealthScopes.ContainsKey((severity, raw));
                default:
                    return false;
            }
        }

        private static Func<string> Px4HeartbeatOnlyReplayTranslation(State state, string raw, byte severity)
        {
            bool fixedWing = state.HeartbeatType == (byte)MAVLink.MAV_TYPE.FIXED_WING;
            if (IsPx4CommonReplayHealth(raw, severity, fixedWing))
                return () => ReviewedLiteral(raw);

            // The numbered family has distinct wire forms and a bounded link index.
            var link = Px4LinkTranslation(state, raw, severity, Px4LinkFormat.Numbered);
            if (link != null)
                return link;

            if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
            {
                switch (raw)
                {
                    case "Mission rejected: land start required." when fixedWing:
                    case "Mission rejected: adjust landing approach." when fixedWing:
                    case "Mission rejected: need landing approach." when fixedWing:
                    case "Failsafe enabled: no global position" when fixedWing:
                    case "Global position failure: fixed bank loiter" when fixedWing:
                    case "Preflight Fail: High Accelerometer Bias":
                    // Reuse the wording only. Legacy fixed-wing STATUSTEXT is CRITICAL.
                    case "Launch detection running" when fixedWing:
                        return () => ReviewedLiteral(raw);
                    case "Not enough bandwidth to enable log streaming":
                        return () => ReviewedLiteral(Px4LogStreamBandwidthInsufficient);
                    case "NOT ARMING: Switch to a manual mode first.":
                        return () => ReviewedLiteral("Not arming! Switch to a manual mode first");
                    case "WPM: REJ. CMD: partner id mismatch":
                        return () => ReviewedLiteral(raw + "\t");
                }
                if (fixedWing && raw.StartsWith("Move down ", StringComparison.Ordinal))
                {
                    var offset = Px4LandingOffset.Match(raw);
                    if (offset.Success)
                        return ReviewedNumericFormat("Move down {0}m or move further away by {1}m.", offset);
                }
            }
            if (severity != (byte)MAVLink.MAV_SEVERITY.INFO)
                return null;

            switch (raw)
            {
                case "Takeoff detected":
                case "Landing detected":
                case "Landing, on slope" when fixedWing:
                case "Landing, heading hold" when fixedWing:
                case "Landing, limiting throttle" when fixedWing:
                case "Landing, flaring" when fixedWing:
                case "Pilot took over control using sticks":
                case "DISARMED by Auto disarm initiated":
                    return () => ReviewedLiteral(raw);
                case "Executing mission.":
                    return () => ReviewedLiteral("Executing Mission");
                case "RTL HOME activated":
                case "RTL: landing at home position.":
                    return () => ReviewedLiteral(raw + "\t");
            }

            // These old wire forms have no trailing tab. Reuse the reviewed grammar
            // and resource keys without trimming or modifying the source message.
            if (raw.StartsWith("RTL: return at ", StringComparison.Ordinal) ||
                raw.StartsWith("RTL: descend to ", StringComparison.Ordinal))
            {
                var keyed = raw + "\t";
                foreach (var rule in Px4LegacyReturnNumeric)
                {
                    var match = rule.Pattern.Match(keyed);
                    if (match.Success)
                        return ReviewedNumericFormat(rule.Key, match);
                }
            }
            if (raw.StartsWith("[logger] /fs/microsd/log/", StringComparison.Ordinal))
            {
                var match = Px4LogFilePath.Match(raw + "\t");
                if (match.Success && !match.Groups["session"].Success)
                    return ReviewedFormat("[logger] {0}", match.Groups["path"].Value);
            }
            return null;
        }

        private static Func<string> Px4StockReplayListTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat == Family.Px4 && raw != null && severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
                IsPx4HealthReplaySource(state))
            {
                var diagnostic = HistoricalPx4StorageText(HistoricalPx4StorageFormats(state.Version), raw) ??
                    HistoricalPx4LoadText(HistoricalPx4LoadFormat(state.Version), raw);
                if (diagnostic != null)
                    return () => IsPx4HealthReplaySource(state) ? diagnostic() : null;
            }

            var diagnosticNotice = HistoricalPx4SdCardReplayTranslation(state, raw, severity) ??
                HistoricalPx4ElectricalReplayTranslation(state, raw, severity) ??
                HistoricalPx4LinkReplayTranslation(state, raw, severity) ??
                HistoricalPx4LpeReplayTranslation(state, raw, severity) ??
                HistoricalPx4EstimatorReplayTranslation(state, raw, severity) ??
                Px4SensorVoterReplayTranslation(state, raw, severity) ??
                HistoricalPx4HealthReplayTranslation(state, raw, severity);
            if (diagnosticNotice != null)
                return diagnosticNotice;

            if (IsPx4SourcePinnedRelease(state.Version))
                return Px4SourcePinnedReplayTranslation(state, raw, severity);

            if (IsPx4FullFingerprintRelease(state.Version))
                return Px4UppercaseSensorReplayTranslation(state, raw, severity);

            if (IsPx4EarlySensorRelease(state.Version))
                return Px4EarlySensorReplayTranslation(state, raw, severity);

            if (IsPx4LegacySensorRelease(state.Version))
                return Px4LegacySensorReplayTranslation(state, raw, severity) ??
                    Px413DistanceReplayTranslation(state, raw, severity);

            if (severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY)
                return Px4HardwareStorageReplayTranslation(state, raw, severity);

            if (state.Heartbeat != Family.Px4 || (state.Version != 6 && state.Version != 2) ||
                raw == null || !IsPx4SystemHealthSource(state))
                return null;

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO && raw.StartsWith("[logger] ", StringComparison.Ordinal))
                return Px4LogFileReplayTranslation(state, raw);

            var septentrio = Px4SeptentrioReplayTranslation(state, raw, severity);
            if (septentrio != null)
                return septentrio;

            var hardwareStorage = Px4HardwareStorageReplayTranslation(state, raw, severity);
            if (hardwareStorage != null)
                return hardwareStorage;

            if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
                (raw == "ERROR: cannot open calibration storage" ||
                 raw == "calibration save failed" ||
                 raw == "[cal] calibration failed: calibration save failed"))
                return () => IsPx4SystemHealthSource(state) ? ReviewedLiteral(raw) : null;

            bool quadrotor = state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR;
            bool fusionNotice = (raw == Px4GnssFusionStarted && severity == (byte)MAVLink.MAV_SEVERITY.INFO) ||
                                (raw == Px4GnssFusionStopped && severity == (byte)MAVLink.MAV_SEVERITY.WARNING);
            if (fusionNotice && (!quadrotor || state.Version == 2))
                return () => IsPx4SystemHealthSource(state) ? ReviewedLiteral(raw) : null;
            if (quadrotor && state.Version != 2)
                return null;

            if (!quadrotor)
            {
                switch (raw)
                {
                    case "Preflight Fail: No connection to the GCS" when severity == (byte)MAVLink.MAV_SEVERITY.WARNING:
                    case "Connection to ground station lost\t" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "GCS connection regained\t" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "Connection to mission computer lost\t" when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                    case "Onboard controller regained\t" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "High latency data link lost\t" when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                    case "Takeoff detected\t" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "Landing detected\t" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                        return () => IsPx4SystemHealthSource(state) ? ReviewedLiteral(raw) : null;
                }
            }

            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;
            foreach (var rule in Px4ReplaySensorDiagnostics)
            {
                var match = rule.Pattern.Match(raw);
                if (!match.Success)
                    continue;
                var translation = ReviewedNumericFormat(rule.Key, match);
                return () => IsPx4SystemHealthSource(state) ? translation() : null;
            }

            return null;
        }

        private const string Px4CameraCaptureDisabled = "Hardware fault: Camera capture disabled\t";
        private const string Px4IoCommunicationFailed = "Failed to communicate with IO, abort.\t";
        private const string Px4IoProtocolMismatch = "IO protocol/firmware mismatch, abort.\t";
        private const string Px4IoConfigReadFailed = "[IO] config read fail, abort.\t";
        private const string Px4MissionStorageWriteFailed = "Mission storage: Unable to write to microSD\t";
        private const string Px4MicroSdWriteFailed = "Unable to write on micro SD\t";
        private const string Px4LogStreamBandwidthInsufficient = "Not enough bandwidth to enable log streaming\t";
        private static readonly (Regex Pattern, string Key) Px4MissionStorageReadFailed =
            (new Regex(@"\AMission storage: Unable to read from storage, type: ([0-2])\t\z", RegexOptions.CultureInvariant),
                "Mission storage: Unable to read from storage, type: {0}\t");

        private static Func<string> Px4HardwareStorageReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || (state.Version != 6 && state.Version != 2) ||
                !IsPx4SystemHealthSource(state))
                return null;

            switch (raw)
            {
                case Px4CameraCaptureDisabled when severity == (byte)MAVLink.MAV_SEVERITY.WARNING:
                case Px4IoCommunicationFailed when severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY:
                case Px4IoProtocolMismatch when severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY:
                case Px4IoConfigReadFailed when severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY:
                case Px4MissionStorageWriteFailed when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                case Px4MicroSdWriteFailed when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                case Px4LogStreamBandwidthInsufficient when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                    return () => IsPx4SystemHealthSource(state) ? ReviewedLiteral(raw) : null;
            }

            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            var read = Px4MissionStorageReadFailed.Pattern.Match(raw);
            if (!read.Success)
                return null;

            var translation = ReviewedNumericFormat(Px4MissionStorageReadFailed.Key, read);
            return () => IsPx4SystemHealthSource(state) ? translation() : null;
        }

        private static readonly Regex Px4BatteryConnection = new Regex(
            @"\ABattery ([1-4]) (missing|disconnected)\t\z", RegexOptions.CultureInvariant);

        private static bool UsesCombinedPx4BatteryWarning(int version) => version == 9 || version == Px4Release1150;

        // Commander BatteryChecks emits the numbered connection notices at CRITICAL.
        // PX4 1.15 combines discharge notices, while 1.16 sends low and critical at EMERGENCY.
        private static Func<string> Px4BatteryListTranslation(State state, string raw, byte severity)
        {
            bool earlierBatteryRelease = IsEarlierPx4HealthCheckRelease(state.Version);
            bool supportedType = state.HeartbeatType == (byte)MAVLink.MAV_TYPE.FIXED_WING ||
                                 (earlierBatteryRelease && state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR) ||
                                 IsPx4SharedHealthDisplaySource(state);
            if (state.Heartbeat != Family.Px4 || (!IsPx4(state.Version) && !earlierBatteryRelease) ||
                raw == null || !supportedType || state.UnconfirmedVoiceVendor || state.Px4VehicleConflict)
                return null;

            const byte critical = (byte)MAVLink.MAV_SEVERITY.CRITICAL;
            const byte emergency = (byte)MAVLink.MAV_SEVERITY.EMERGENCY;
            Func<string> translation = severity == critical ? Px4BatteryConnectionTranslation(state.Version, raw) : null;
            if (translation == null)
            {
                byte dischargeSeverity = state.Version == 5 || state.Version == Px4Release1160 ? emergency : critical;
                bool warning = UsesCombinedPx4BatteryWarning(state.Version)
                    ? severity == emergency && raw == "Low battery level\t"
                    : (severity == dischargeSeverity && (raw == "Low battery\t" || raw == "Critical battery\t")) ||
                      (severity == emergency && raw == "Emergency battery level\t");
                if (!warning && !(severity == critical && raw == "Preflight Fail: Battery unhealthy"))
                    return null;
                translation = () => ReviewedLiteral(raw);
            }

            return () => (state.Px4VehicleConflict || state.UnconfirmedVoiceVendor) ? null : translation();
        }

        private static Func<string> Px4BatteryConnectionTranslation(int version, string raw)
        {
            var connection = Px4BatteryConnection.Match(raw);
            if (!connection.Success)
                return null;

            string index = connection.Groups[1].Value;
            bool missing = connection.Groups[2].Value == "missing";
            bool combinedWarning = UsesCombinedPx4BatteryWarning(version);
            bool hasFourth = combinedWarning || version == 5 || version == Px4Release1160;
            // Battery 1 has a separate HUD and speech path in the previously supported releases.
            if ((index == "4" && !hasFourth) || (missing && combinedWarning) ||
                (index == "1" && IsPx4(version) && (missing || combinedWarning)))
                return null;
            return ReviewedFormat(missing ? "Battery {0} missing\t" : "Battery {0} disconnected\t", index);
        }

        // Commander BatteryChecks emits these faults in 1.15.0, 1.16.0 and 1.17.0.
        // The ESC fault and offline notices in this catalog are from 1.17.0.
        private static readonly Regex Px4PowertrainFault = new Regex(
            @"\A(?:Battery (?<battery>[1-4])|ESC(?<esc>[1-9]|1[0-2])): (?<reason>[A-Za-z ]+)\. (?<action>Land now!|Reduce throttle)? \t\z",
            RegexOptions.CultureInvariant);
        private static readonly Regex Px4EscOffline = new Regex(
            @"\A(ESC(?:[1-9]|1[0-2])(?: ESC(?:[1-9]|1[0-2])){0,7}) offline\. (Land now!)?\t\z",
            RegexOptions.CultureInvariant);

        private static readonly HashSet<string> Px4BatteryFaultReasons = new HashSet<string>(StringComparer.Ordinal)
        {
            "under voltage",
            "over voltage",
            "cell fault",
            "over current",
            "over temperature",
            "under temperature",
            "voltage mismatch",
            "incompatible firmware",
            "incompatible model",
            "hardware fault",
            "failed to arm",
        };

        private static readonly HashSet<string> Px4EscFaultReasons = new HashSet<string>(StringComparer.Ordinal)
        {
            "over current",
            "over voltage",
            "motor critical temperature",
            "over RPM",
            "control failure",
            "motor stall",
            "hardware failure",
            "motor over temperature",
            "over temperature",
            "critical temperature",
        };

        private static bool IsPx4BatteryFaultReason(int version, string reason)
        {
            if (version == Px4Release1150)
            {
                if (reason == "critical temperature" || reason == "near temperature limit")
                    return true;
                if (reason == "over temperature" || reason == "failed to arm")
                    return false;
            }

            return Px4BatteryFaultReasons.Contains(reason);
        }

        private static Func<string> Px4PowertrainTranslation(State state, string raw, byte severity)
        {
            bool earlierRelease = IsEarlierPx4HealthCheckRelease(state.Version);
            if (raw == null || state.Heartbeat != Family.Px4 ||
                (earlierRelease ? !IsEarlierPx4DiagnosticSource(state) : !IsPinnedPx4Quadrotor(state)))
                return null;

            if (!earlierRelease && severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
            {
                var offline = Px4EscOffline.Match(raw);
                if (!offline.Success)
                    return null;
                return AppendPx4FaultAction(ReviewedFormat("{0} offline.", offline.Groups[1].Value),
                    offline.Groups[2].Value);
            }

            if (severity != (byte)MAVLink.MAV_SEVERITY.EMERGENCY)
                return null;

            var fault = Px4PowertrainFault.Match(raw);
            if (!fault.Success)
                return null;

            bool battery = fault.Groups["battery"].Success;
            string index = fault.Groups[battery ? "battery" : "esc"].Value;
            if (earlierRelease ? !battery : battery && index == "4")
                return null;

            string reason = fault.Groups["reason"].Value;
            if (!(battery ? IsPx4BatteryFaultReason(state.Version, reason) : Px4EscFaultReasons.Contains(reason)))
                return null;

            string action = fault.Groups["action"].Value;
            if (action.Length != 0)
            {
                bool reduceThrottle = !battery && (reason == "motor over temperature" || reason == "over temperature");
                if (action != (reduceThrottle ? "Reduce throttle" : "Land now!"))
                    return null;
            }

            string key = (battery ? "Battery {0}: " : "ESC{0}: ") + reason + ".";
            var translation = AppendPx4FaultAction(ReviewedFormat(key, index), action);
            if (earlierRelease)
                return () => IsEarlierPx4DiagnosticSource(state) ? translation() : null;
            return translation;
        }

        private static Func<string> AppendPx4FaultAction(Func<string> translate, string action)
        {
            if (action.Length == 0)
                return translate;

            return () =>
            {
                var text = translate();
                return text == null ? null : text + ReviewedLiteral(action);
            };
        }

        // PX4 v1.17.0: fixed driver literals and the ordered sensor-voter flags.
        private static readonly (Regex Pattern, string Key)[] Px4TapEscDiagnostics =
        {
            (new Regex(@"\Aesc_id ([0-7]) found bootloader revision: ([0-9]{1,8}\.[0-9]{4})\z", RegexOptions.CultureInvariant),
                "esc_id {0} found bootloader revision: {1}"),
            (new Regex(@"\Aesc_id ([0-7]) found firmware revision: ([0-9]{1,8}\.[0-9]{4})\z", RegexOptions.CultureInvariant),
                "esc_id {0} found firmware revision: {1}"),
            (new Regex(@"\Aesc_id ([0-7]) found board revision: ([0-9a-f]{2,8})\z", RegexOptions.CultureInvariant),
                "esc_id {0} found board revision: {1}"),
            (new Regex(@"\Aesc_id ([0-7]) found bootloader revision failed\z", RegexOptions.CultureInvariant),
                "esc_id {0} found bootloader revision failed"),
            (new Regex(@"\Aesc_id ([0-7]) found firmware revision failed\z", RegexOptions.CultureInvariant),
                "esc_id {0} found firmware revision failed"),
            (new Regex(@"\Aesc_id ([0-7]) found board revision failed\z", RegexOptions.CultureInvariant),
                "esc_id {0} found board revision failed"),
            (new Regex(@"\Aesc_id ([0-7]) check CRC is different,will upload tap esc firmware \z", RegexOptions.CultureInvariant),
                "esc_id {0} check CRC is different,will upload tap esc firmware "),
        };
        private const string Px4SeptentrioLoggingStream = "Septentrio: Logging stream should be different from main stream";
        private const string Px4SeptentrioInternalLogging = "Septentrio: Failed to configure receiver internal logging";
        private const string Px4SeptentrioDevicePaths = "Septentrio: Device paths must be different";
        private const string Px4SeptentrioBaudKey = "Septentrio: Baud rate {0} is unsupported, falling back to default {1}";
        private static readonly Regex Px4SeptentrioBaud = new Regex(
            @"\ASeptentrio: Baud rate (-?(?:0|[1-9][0-9]{0,9})) is unsupported, falling back to default (230400)\z",
            RegexOptions.CultureInvariant);
        private static readonly Regex Px4SensorVoterFault = new Regex(
            @"\A(?:(Accel|Gyro) #([0-3]) fail|(BARO|MAG) #([0-3]) failed): ((?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!\t\z",
            RegexOptions.CultureInvariant);
        private static readonly (string WireFlag, string ResourceKey)[] Px4SensorVoterFlags =
        {
            (" OFF", "PX4 sensor fault: no data"),
            (" STALE", "PX4 sensor fault: stale data"),
            (" TIMEOUT", "PX4 sensor fault: timeout"),
            (" ERR CNT", "PX4 sensor fault: high error count"),
            (" ERR DNST", "PX4 sensor fault: high error density"),
        };

        private static Func<string> Px4DriverDiagnosticsTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || !IsPinnedPx4Quadrotor(state))
                return null;

            if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return Px4SeptentrioBaudTranslation(raw);

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                foreach (var rule in Px4TapEscDiagnostics)
                {
                    var esc = rule.Pattern.Match(raw);
                    if (esc.Success)
                        return esc.Groups.Count == 3 ? ReviewedFormat(rule.Key, esc.Groups[1].Value, esc.Groups[2].Value)
                            : ReviewedFormat(rule.Key, esc.Groups[1].Value);
                }
                return null;
            }

            return severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY ? Px4SensorVoterTranslation(raw) : null;
        }

        private static Func<string> Px4SeptentrioBaudTranslation(string raw)
        {
            var baud = Px4SeptentrioBaud.Match(raw);
            return baud.Success && int.TryParse(baud.Groups[1].Value, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out _)
                ? ReviewedFormat(Px4SeptentrioBaudKey, baud.Groups[1].Value, baud.Groups[2].Value)
                : null;
        }

        private static Func<string> Px4SeptentrioReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || !raw.StartsWith("Septentrio: ", StringComparison.Ordinal) ||
                state.Heartbeat != Family.Px4 || (state.Version != 6 && state.Version != 2) ||
                !IsPx4SystemHealthSource(state))
                return null;

            switch (raw)
            {
                case Px4SeptentrioLoggingStream when severity == (byte)MAVLink.MAV_SEVERITY.WARNING:
                case Px4SeptentrioInternalLogging when severity == (byte)MAVLink.MAV_SEVERITY.WARNING:
                case Px4SeptentrioDevicePaths when severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL:
                    return () => IsPx4SystemHealthSource(state) ? ReviewedLiteral(raw) : null;
            }

            var translation = severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL ? Px4SeptentrioBaudTranslation(raw) : null;
            if (translation == null)
                return null;
            return () => IsPx4SystemHealthSource(state) ? translation() : null;
        }

        private static Func<string> Px4SensorVoterReplayTranslation(State state, string raw, byte severity)
        {
            if (severity != (byte)MAVLink.MAV_SEVERITY.EMERGENCY || raw == null ||
                state.Heartbeat != Family.Px4 || (state.Version != 6 && state.Version != 2) ||
                !IsPx4SystemHealthSource(state))
                return null;

            var translation = Px4SensorVoterTranslation(raw);
            if (translation == null)
                return null;
            return () => IsPx4SystemHealthSource(state) ? translation() : null;
        }

        private static Func<string> Px4SensorVoterTranslation(string raw)
        {
            var fault = Px4SensorVoterFault.Match(raw);
            if (!fault.Success || fault.Groups[5].Length == 0)
                return null;

            bool imu = fault.Groups[1].Success;
            string key = imu ? fault.Groups[1].Value + " #{0} fail: {1}!" : fault.Groups[3].Value + " #{0} failed: {1}!";
            string index = fault.Groups[imu ? 2 : 4].Value;
            string flags = fault.Groups[5].Value;
            return () =>
            {
                var format = ReviewedLiteral(key);
                if (format == null)
                    return null;

                var reasons = new List<string>();
                foreach (var flag in Px4SensorVoterFlags)
                    if (flags.IndexOf(flag.WireFlag, StringComparison.Ordinal) >= 0)
                        reasons.Add(UiText.Translate(flag.ResourceKey));

                return string.Format(CultureInfo.InvariantCulture, format, index, string.Join("、", reasons));
            };
        }

        // PX4 1.15.4, 1.16.2, 1.17.0 and 1.18.0 airspeedCheck.cpp and airspeed_selector_main.cpp.
        // The fixed-wing and reviewed VTOL startup scripts start the selector.
        private static readonly (byte Severity, string Raw)[] Px4AirspeedText =
        {
            (2, "Preflight Fail: Airspeed invalid"),
            (2, "Preflight Fail: Airspeed selector module down"),
            (6, "No airspeed sensor detected. Switch to non-airspeed mode.\t"),
            (6, "Primary airspeed index bigger than number connected sensors. Take last sensor.\t"),
            (2, "Airspeed sensor failure detected. Check connection and reboot.\t"),
            (2, "Airspeed sensor failure detected. Return to launch (RTL) is advised.\t"),
            (6, "Airspeed estimation invalid\t"),
            (6, "Airspeed estimation valid\t"),
        };

        private const string Px4AirspeedTooHigh = "Preflight Fail: Airspeed too high";
        private const string Px4LegacyAirspeedTooHigh = "Preflight Fail: Airspeed too high - check airspeed calibration";
        private const string Px4AirspeedRecoveredKey = "Airspeed sensor healthy, start using again ({0}, {1})\t";

        private static readonly Regex Px4AirspeedScale = new Regex(
            @"\AAirspeed sensor Nr\. ([1-3]) ASPD_SCALE updated: (-?[0-9]{1,5}\.[0-9]{4}) --> (-?[0-9]{1,5}\.[0-9]{4})\z",
            RegexOptions.CultureInvariant);
        private static readonly Regex Px4LegacyAirspeedRecovered = new Regex(
            @"\AAirspeed sensor healthy, start using again \((-2|-1|[0-3]), (-1|[0-3])\)\t\z", RegexOptions.CultureInvariant);
        private static readonly Regex Px4AirspeedRecovered = new Regex(
            @"\AAirspeed sensor healthy, start using again \((-1|[0-4]), (-1|[0-4])\)\t\z", RegexOptions.CultureInvariant);

        private static Func<string> Px4AirspeedTranslation(State state, string raw, byte severity)
        {
            bool legacyAirspeed = state.Version == 5 || state.Version == 9;
            if (raw == null || state.Heartbeat != Family.Px4 || (!legacyAirspeed && state.Version != 6 && state.Version != 2) ||
                state.UnconfirmedVoiceVendor || state.Px4VehicleConflict)
                return null;

            switch ((MAVLink.MAV_TYPE)state.HeartbeatType)
            {
                case MAVLink.MAV_TYPE.FIXED_WING:
                case MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR:
                case MAVLink.MAV_TYPE.VTOL_TILTROTOR:
                case MAVLink.MAV_TYPE.VTOL_FIXEDROTOR: // PX4 standard VTOL
                    break;
                default:
                    return null;
            }

            if (severity == 2 && raw == (legacyAirspeed ? Px4LegacyAirspeedTooHigh : Px4AirspeedTooHigh))
                return () => state.Px4VehicleConflict ? null : ReviewedLiteral(raw);

            foreach (var rule in Px4AirspeedText)
                if (rule.Severity == severity && rule.Raw == raw)
                    return () => state.Px4VehicleConflict ? null : ReviewedLiteral(raw);

            if (severity == 6)
            {
                var scale = Px4AirspeedScale.Match(raw);
                if (scale.Success)
                {
                    var value = ReviewedFormat("Airspeed sensor Nr. {0} ASPD_SCALE updated: {1} --> {2}",
                        scale.Groups[1].Value, scale.Groups[2].Value, scale.Groups[3].Value);
                    return () => state.Px4VehicleConflict ? null : value();
                }
            }

            if (severity != (legacyAirspeed ? 6 : 2))
                return null;

            var recovered = (legacyAirspeed ? Px4LegacyAirspeedRecovered : Px4AirspeedRecovered).Match(raw);
            if (!recovered.Success)
                return null;
            var translation = ReviewedFormat(Px4AirspeedRecoveredKey, recovered.Groups[1].Value, recovered.Groups[2].Value);
            return () => state.Px4VehicleConflict ? null : translation();
        }

        private static readonly (Regex Pattern, string Key)[] AlarmNumbered =
        {
            (new Regex("\\ABattery\\ ([23])\\ missing\\\t\\z", RegexOptions.CultureInvariant), "Battery {0} missing\t"),
            (new Regex("\\ABattery\\ ([1-3])\\ disconnected\\\t\\z", RegexOptions.CultureInvariant), "Battery {0} disconnected\t"),
            (new Regex("\\AFailsafe\\ activated:\\ entering\\ Hold\\ for\\ ((?:[0-9]|1[0-9]|2[0-5]))\\ seconds\\\t\\z", RegexOptions.CultureInvariant), "Failsafe activated: entering Hold for {0} seconds\t"),
        };

        private static readonly (byte Severity, Family Vehicle, string Raw)[] AlarmText =
        {
            (1, Family.Copter, "Failed to Set Field Elevation: Armed"),
            (1, Family.Plane, "Failed to Set Field Elevation: Armed"),
            (3, Family.Copter, "Compass cal requires reboot after priority change"),
            (3, Family.Plane, "Compass cal requires reboot after priority change"),
            (3, Family.Copter, "Compass cal object not initialised"),
            (3, Family.Plane, "Compass cal object not initialised"),
            (3, Family.Copter, "Compass cal requires GPS lock"),
            (3, Family.Plane, "Compass cal requires GPS lock"),
            (2, Family.Copter, "CompassCalibrator: Cannot start compass thread."),
            (2, Family.Plane, "CompassCalibrator: Cannot start compass thread."),
            (3, Family.Copter, "Mag: no position available"),
            (3, Family.Plane, "Mag: no position available"),
            (3, Family.Copter, "Mag: WMM table error"),
            (3, Family.Plane, "Mag: WMM table error"),
            (4, Family.Copter, "MagCal: No location, fix_radius skipped"),
            (4, Family.Plane, "MagCal: No location, fix_radius skipped"),
            (2, Family.Copter, "AP_Logger: IO thread died"),
            (2, Family.Plane, "AP_Logger: IO thread died"),
            (4, Family.Copter, "Log recovery complete"),
            (4, Family.Plane, "Log recovery complete"),
            (3, Family.Copter, "SmartRTL: lost one point"),
            (2, Family.Px4, "High latency data link lost\t"),
            (6, Family.Px4, "Connection to ground station lost\t"),
            (2, Family.Px4, "Connection to mission computer lost\t"),
            (2, Family.Px4, "Parachute system lost"),
            (2, Family.Px4, "Remote ID system lost"),
            (2, Family.Px4, "Dangerously low battery! Shutting system down in 60 seconds\t"),
            (2, Family.Px4, "Low battery\t"),
            (2, Family.Px4, "Critical battery\t"),
            (0, Family.Px4, "Emergency battery level\t"),
            (2, Family.Px4, "Failsafe activated\t"),
            (2, Family.Px4, "Error loading settings\t"),
            (2, Family.Px4, "Error saving settings\t"),
            (2, Family.Px4, "System does not support shutdown\t"),
            (2, Family.Px4, "Geofence: import error\t"),
        };

        private static Func<string> AlarmTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var item in AlarmText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);

            if (state.Heartbeat == Family.Px4 && severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
            {
                foreach (var rule in AlarmNumbered)
                {
                    var match = rule.Pattern.Match(raw);
                    if (match.Success)
                        return ReviewedFormat(rule.Key, match.Groups[1].Value);
                }
            }

            return null;
        }

        private static readonly (byte Severity, Family Vehicle, string Raw)[] ProgressText =
        {
            (6, Family.Copter, "ArduPilot Ready"),
            (6, Family.Plane, "ArduPilot Ready"),
            (6, Family.Rover, "ArduPilot Ready"),
            (6, Family.Tracker, "ArduPilot Ready"),
            (6, Family.Plane, "Ground start"),
            (5, Family.Plane, "Ground start with delay"),
            (6, Family.Plane, "Auto disarmed"),
            (6, Family.Plane, "Landing aborted via throttle"),
            (6, Family.Plane, "Loiter time complete"),
            (6, Family.Plane, "Loiter orbits complete"),
            (6, Family.Plane, "Loiter to alt complete"),
            (6, Family.Plane, "Reached altitude"),
            (6, Family.Plane, "Mission complete, changing mode to RTL"),
            (6, Family.Plane, "Started autotune"),
            (6, Family.Plane, "Stopped autotune"),
            (5, Family.Plane, "trim complete"),
            (6, Family.Plane, "Above TKOFF alt - loitering"),
            (6, Family.Plane, "Climbing to TKOFF alt then loitering"),
            (6, Family.Copter, "SIMPLE mode off"),
            (6, Family.Copter, "SIMPLE mode on"),
            (6, Family.Copter, "SUPERSIMPLE mode on"),
            (6, Family.Copter, "Stand By Enabled"),
            (6, Family.Copter, "Stand By Disabled"),
            (6, Family.Copter, "Simple heading reset"),
            (6, Family.Copter, "Trim saved"),
            (6, Family.Copter, "AutoTrim running"),
            (6, Family.Copter, "AutoTrim cancelled"),
            (6, Family.Copter, "Parachute: Landed"),
            (5, Family.Copter, "Fence breach cleared"),
            (5, Family.Plane, "Fence breach cleared"),
            (6, Family.Copter, "Baro: skipping calibration after WDG reset"),
            (6, Family.Plane, "Baro: skipping calibration after WDG reset"),
            (6, Family.Copter, "Baro: no sensors found, skipping calibration"),
            (6, Family.Plane, "Baro: no sensors found, skipping calibration"),
            (6, Family.Copter, "CompassLearn: Initialised"),
            (6, Family.Plane, "CompassLearn: Initialised"),
            (6, Family.Copter, "CompassLearn: Finished"),
            (6, Family.Plane, "CompassLearn: Finished"),
            (4, Family.Copter, "TCAL finished all IMUs"),
            (4, Family.Plane, "TCAL finished all IMUs"),
            (6, Family.Copter, "Forcing logging for watchdog reset"),
            (6, Family.Plane, "Forcing logging for watchdog reset"),
            (6, Family.Copter, "Chip erase started"),
            (6, Family.Plane, "Chip erase started"),
            (6, Family.Copter, "Chip erase complete"),
            (6, Family.Plane, "Chip erase complete"),
            (6, Family.Px4, "Arm auth: Requesting authorization..."),
            (6, Family.Px4, "Returning to launch\t"),
            (6, Family.Px4, "Landing at current position\t"),
            (6, Family.Px4, "Precision landing\t"),
            (6, Family.Px4, "Calibration: Disabling RC input\t"),
            (6, Family.Px4, "Calibration: Restoring RC input\t"),
            (6, Family.Px4, "Kill disengaged\t"),
            (6, Family.Px4, "Landing detected\t"),
            (6, Family.Px4, "Takeoff detected\t"),
            (6, Family.Px4, "GCS connection regained\t"),
            (6, Family.Px4, "Onboard controller regained\t"),
            (6, Family.Px4, "Parachute system regained\t"),
            (6, Family.Px4, "Remote ID system regained\t"),
            (6, Family.Px4, "Pilot took over using sticks\t"),
            (6, Family.Px4, "trim cal done\t"),
            (6, Family.Px4, "Geofence imported\t"),
            (6, Family.Px4, "Executing Mission\t"),
            (6, Family.Px4, "Mission finished, landed\t"),
            (6, Family.Px4, "Mission finished, loitering\t"),
            (6, Family.Px4, "RTL: completed, loitering\t"),
            (6, Family.Px4, "RTL: land at destination\t"),
        };

        private static Func<string> ProgressTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            supported |= (state.Heartbeat == Family.Rover && state.Version == ArduPilot472) ||
                         (state.Heartbeat == Family.Tracker && state.Version == Tracker471);
            if (!supported || raw == null) return null;

            foreach (var item in ProgressText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);


            return null;
        }

        private static readonly (byte Severity, Family Vehicle, string Raw)[] MissionText =
        {
            (4, Family.Copter, "Need mavlink2 for item transfer"),
            (4, Family.Plane, "Need mavlink2 for item transfer"),
            (4, Family.Copter, "got MISSION_REQUEST; use MISSION_REQUEST_INT!"),
            (4, Family.Plane, "got MISSION_REQUEST; use MISSION_REQUEST_INT!"),
            (4, Family.Copter, "Flight plan update rejected"),
            (4, Family.Plane, "Flight plan update rejected"),
            (4, Family.Copter, "Out of memory for upload"),
            (4, Family.Plane, "Out of memory for upload"),
            (2, Family.Px4, "Arm auth: No response"),
            (2, Family.Px4, "Arm auth: Temporarily rejected"),
            (2, Family.Px4, "Arm auth: Denied by timeout in authorizer"),
            (2, Family.Px4, "Arm auth: Denied because airspace is in use"),
            (2, Family.Px4, "Arm auth: Denied because of bad weather"),
            (2, Family.Px4, "Arm auth: Denied"),
            (2, Family.Px4, Px4MissionStorageWriteFailed),
            (2, Family.Px4, "Received unknown mission type, abort.\t"),
            (2, Family.Px4, "ERROR: Waypoint index exceeds list capacity\t"),
            (2, Family.Px4, "ERROR: wp index out of bounds\t"),
            (2, Family.Px4, "Operation timeout\t"),
            (2, Family.Px4, "REJ. WP CMD: partner id mismatch\t"),
            (2, Family.Px4, "WPM: WP CURR CMD: Not in list\t"),
            (2, Family.Px4, "WPM: IGN WP CURR CMD: Busy\t"),
            (6, Family.Px4, "Mission download request ignored, already active\t"),
            (2, Family.Px4, "WPM: REJ. CMD: Req. WP was unexpected\t"),
            (2, Family.Px4, "WPM: REJ. CMD: Busy\t"),
            (2, Family.Px4, "WPM: REJ. CMD: partner id mismatch\t"),
            (2, Family.Px4, "WPM: IGN MISSION_COUNT: Busy\t"),
            (2, Family.Px4, "IGN MISSION_ITEM: No transfer\t"),
            (2, Family.Px4, "IGN MISSION_ITEM: Busy\t"),
            (2, Family.Px4, "IGN MISSION_ITEM: Invalid item\t"),
            (2, Family.Px4, Px4MicroSdWriteFailed),
            (2, Family.Px4, "REJ. MIS ITEM: partner id mismatch\t"),
            (2, Family.Px4, "WPM: IGN CLEAR CMD: Busy\t"),
            (4, Family.Px4, "parameter_rc_channel_index out of bounds\t"),
            (2, Family.Px4, "Mission rejected: Takeoff altitude below home altitude!\t"),
            (2, Family.Px4, "Mission rejected: Takeoff waypoint required.\t"),
            (2, Family.Px4, "Mission rejected: Landing waypoint/pattern required.\t"),
            (2, Family.Px4, "Mission rejected: Takeoff or Landing item missing.\t"),
            (2, Family.Px4, "Mission rejected: Landing waypoint/pattern required."),
            (2, Family.Px4, "Mission rejected: Add Landing item or remove Takeoff.\t"),
            (2, Family.Px4, "Mission rejected: Add Takeoff item or remove Landing.\t"),
            (2, Family.Px4, "Mission rejected: Mission contains VTOL items but vehicle is not a VTOL\t"),
            (2, Family.Px4, "Geofence invalid, doesn't contain Home position\t"),
            (2, Family.Px4, "Geofence invalid, doesn't contain current vehicle position\t"),
            (2, Family.Px4, "Invalid mission state.\t"),
            (2, Family.Px4, "No valid mission available, refusing takeoff\t"),
            (2, Family.Px4, "No valid mission available, loitering\t"),
            (2, Family.Px4, "Mission item could not be set.\t"),
            (2, Family.Px4, "Waypoint could not be read.\t"),
            (2, Family.Px4, "DO JUMP waypoint could not be written.\t"),
            (2, Family.Px4, "Could not set mission closest to position.\t"),
            (2, Family.Px4, "Mission could not reset jump count.\t"),
            (6, Family.Px4, "Target altitude higher than max HAGL\t"),
            (6, Family.Px4, "Not yet ready for mission, no position lock.\t"),
            (2, Family.Px4, "Geofence requires valid home position\t"),
            (2, Family.Px4, "Reposition is outside geofence\t"),
            (2, Family.Px4, "Altitude change is outside geofence\t"),
            (2, Family.Px4, "Orbit is outside geofence"),
            (2, Family.Px4, "unable to reach heading within timeout\t"),
            (2, Family.Px4, "Terrain collision risk, descent is stopped\t"),
            (2, Family.Px4, "Mission land item could not be read.\t"),
            (2, Family.Px4, "RTL: unsupported MAV_FRAME\t"),
            (2, Family.Px4, "Already higher than takeoff altitude\t"),
        };

        private static Func<string> MissionTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var item in MissionText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);


            return null;
        }

        private static readonly (byte Severity, Family Vehicle, string Raw)[] HardwareText =
        {
            (5, Family.Copter, "Disarm to allow compass calibration"),
            (5, Family.Plane, "Disarm to allow compass calibration"),
            (4, Family.Copter, "Failed to allocate window for INS"),
            (4, Family.Plane, "Failed to allocate window for INS"),
            (6, Family.Copter, "Cannot calibrate with Q_TRIM_PITCH set"),
            (6, Family.Plane, "Cannot calibrate with Q_TRIM_PITCH set"),
            (6, Family.Copter, "unsupported trim rotation"),
            (6, Family.Plane, "unsupported trim rotation"),
            (6, Family.Copter, "trim over maximum of 10 degrees"),
            (6, Family.Plane, "trim over maximum of 10 degrees"),
            (5, Family.Copter, "Saved crash_dump.bin"),
            (5, Family.Plane, "Saved crash_dump.bin"),
            (4, Family.Plane, "watchdog: Bypassing arming checks"),
            (4, Family.Plane, "Autotuning not allowed in this mode!"),
            (6, Family.Plane, "No axis selected for tuning!"),
            (6, Family.Plane, "NavScriptTime timed out"),
            (6, Family.Plane, "NavScript time out"),
            (6, Family.Plane, "Aircraft in auto without a running mission"),
            (6, Family.Copter, "Failed to pause"),
            (6, Family.Copter, "Failed to resume"),
            (4, Family.Copter, "Flight Mode Pause failed"),
            (6, Family.Copter, "AutoTrim not allowed in this mode"),
            (4, Family.Copter, "Must be flying to use AUTOTRIM"),
            (6, Family.Copter, "SystemID Parameter Error"),
            (6, Family.Copter, "SystemID Stopped: Landed"),
            (6, Family.Copter, "SystemID Finished"),
            (6, Family.Copter, "SystemID Stopped: axis = 0"),
            (4, Family.Px4, Px4CameraCaptureDisabled),
            (4, Family.Px4, Px4SeptentrioLoggingStream),
            (4, Family.Px4, Px4SeptentrioInternalLogging),
            (2, Family.Px4, Px4SeptentrioDevicePaths),
            (4, Family.Px4, "Hardware fault: GPS PPS disabled\t"),
            (0, Family.Px4, Px4IoCommunicationFailed),
            (0, Family.Px4, Px4IoProtocolMismatch),
            (0, Family.Px4, Px4IoConfigReadFailed),
            (2, Family.Px4, "IO RC config upload fail\t"),
            (6, Family.Px4, "Transponder Failure\t"),
            (6, Family.Px4, "Transponder System Failure\t"),
            (2, Family.Px4, "Unsupported auto mode\t"),
            (2, Family.Px4, "Mission start denied! No valid mission\t"),
            (2, Family.Px4, "Control high latency failed! Telemetry unavailable\t"),
            (2, Family.Px4, "Orbit command rejected"),
            (2, Family.Px4, "Figure 8 command only available for fixed wing and vtol vehicles."),
            (2, Family.Px4, "Figure 8 command not supported."),
            (2, Family.Px4, "Maximum flight time reached\t"),
            (2, Family.Px4, "Geofence: exceeding maximum distance to Home"),
            (2, Family.Px4, "Geofence: exceeding maximum altitude above Home"),
            (2, Family.Px4, "Geofence: approaching or outside geofence"),
            (2, Family.Px4, "no inputs, aborting\t"),
            (2, Family.Px4, "TRIM: PARAM SET FAIL\t"),
            (2, Family.Px4, "Orbit radius limit exceeded\t"),
            (2, Family.Px4, "Arm stick gesture disabled if arm switch in use\t"),
            (2, Family.Px4, "Yaw Airmode requires disabling the stick arm gesture\t"),
            (2, Family.Px4, Px4LogStreamBandwidthInsufficient),
            (2, Family.Px4, "SET_POSITION_TARGET_LOCAL_NED invalid\t"),
            (2, Family.Px4, "SET_POSITION_TARGET_GLOBAL_INT force not supported\t"),
            (2, Family.Px4, "Tilt constrained to safe value\t"),
            (2, Family.Px4, "Land tilt has been constrained by max tilt\t"),
            (2, Family.Px4, "Cruise speed has been constrained by max speed\t"),
            (2, Family.Px4, "Manual speed has been constrained by max speed\t"),
            (2, Family.Px4, "Manual backward speed has been constrained by forward speed\t"),
            (2, Family.Px4, "Manual sideways speed has been constrained by forward speed\t"),
            (2, Family.Px4, "Ascent speed has been constrained by max speed\t"),
            (2, Family.Px4, "Descent speed has been constrained by max speed\t"),
            (2, Family.Px4, "Hover thrust has been constrained by min/max\t"),
        };

        private static Func<string> HardwareTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var item in HardwareText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);


            return null;
        }

        private const string LpeFixed5Two = "(?: [0-9]|(?:[1-9][0-9]{1,8})|-(?:[0-9]|[1-9][0-9]{1,8}))\\.[0-9]{2}";
        private const string LpeFixed6Two = "(?:  [0-9]| [1-9][0-9]{1}|(?:[1-9][0-9]{2,8})| -[0-9]|-(?:[1-9][0-9]{1,8}))\\.[0-9]{2}";
        private const string LpeFixed5One = "(?:  [0-9]| [1-9][0-9]{1}|(?:[1-9][0-9]{2,8})| -[0-9]|-(?:[1-9][0-9]{1,8}))\\.[0-9]{1}";
        private const string LpeFixed8Four = "(?:  [0-9]| [1-9][0-9]{1}|(?:[1-9][0-9]{2,8})| -[0-9]|-(?:[1-9][0-9]{1,8}))\\.[0-9]{4}";
        private const string LpeUnpaddedSix = "(?:(?:[0-9]|[1-9][0-9]{1,8})|-(?:[0-9]|[1-9][0-9]{1,8}))\\.[0-9]{6}";
        private const string LpeGeneral3 = "(?: {2}[0-9]| -[0-9]| [1-9][0-9]|-?(?:[1-9][0-9]{2,5}|[0-9]\\.[0-9]{1,5}|[1-9][0-9]{1,4}\\.[0-9]{1,4}|[0-9](?:\\.[0-9]{1,5})?e[+-][0-9]{2,3})|-[1-9][0-9])";

        private static readonly (bool Px4, byte Severity, Regex Pattern, string Key)[] NumericText =
        {
            (false, 2, new Regex("\\APreArm:\\ GPS\\ positions\\ differ\\ by\\ ( ?(?:0|[1-9][0-9]{0,6})\\.[0-9])m\\z", RegexOptions.CultureInvariant), "PreArm: GPS positions differ by {0}m"),
            (false, 2, new Regex("\\APreArm:\\ GPS\\ and\\ AHRS\\ differ\\ by\\ ( ?(?:0|[1-9][0-9]{0,6})\\.[0-9])m\\z", RegexOptions.CultureInvariant), "PreArm: GPS and AHRS differ by {0}m"),
            (false, 2, new Regex("\\APreArm:\\ Check\\ mag\\ field:\\ ( {0,3}(?:0|[1-9][0-9]{0,8})),\\ max\\ (-?(?:0|[1-9][0-9]{0,8})),\\ min\\ (-?(?:0|[1-9][0-9]{0,8}))\\z", RegexOptions.CultureInvariant), "PreArm: Check mag field: {0}, max {1}, min {2}"),
            (false, 2, new Regex("\\APreArm:\\ Check\\ mag\\ field\\ \\(xy\\ diff:((?:0|[1-9][0-9]{0,8}))>(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "PreArm: Check mag field (xy diff:{0}>{1})"),
            (false, 2, new Regex("\\APreArm:\\ Check\\ mag\\ field\\ \\(z\\ diff:((?:0|[1-9][0-9]{0,8}))>(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "PreArm: Check mag field (z diff:{0}>{1})"),
            (false, 2, new Regex("\\APreArm:\\ Main\\ loop\\ slow\\ \\(((?:0|[1-9][0-9]{0,8}))Hz\\ <\\ ((?:0|[1-9][0-9]{0,8}))Hz\\)\\z", RegexOptions.CultureInvariant), "PreArm: Main loop slow ({0}Hz < {1}Hz)"),
            (false, 2, new Regex("\\APreArm:\\ Board\\ \\((-?(?:0|[1-9][0-9]{0,4})\\.[0-9])v\\)\\ out\\ of\\ range\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9])\\-(-?(?:0|[1-9][0-9]{0,4})\\.[0-9])v\\z", RegexOptions.CultureInvariant), "PreArm: Board ({0}v) out of range {1}-{2}v"),
            (false, 2, new Regex("\\APreArm:\\ Servo\\ voltage\\ to\\ low\\ \\((-?(?:0|[1-9][0-9]{0,4})\\.[0-9]{2})v\\ <\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9]{2})v\\)\\z", RegexOptions.CultureInvariant), "PreArm: Servo voltage to low ({0}v < {1}v)"),
            (false, 2, new Regex("\\AArm:\\ GPS\\ positions\\ differ\\ by\\ ( ?(?:0|[1-9][0-9]{0,6})\\.[0-9])m\\z", RegexOptions.CultureInvariant), "Arm: GPS positions differ by {0}m"),
            (false, 2, new Regex("\\AArm:\\ GPS\\ and\\ AHRS\\ differ\\ by\\ ( ?(?:0|[1-9][0-9]{0,6})\\.[0-9])m\\z", RegexOptions.CultureInvariant), "Arm: GPS and AHRS differ by {0}m"),
            (false, 2, new Regex("\\AArm:\\ Check\\ mag\\ field:\\ ( {0,3}(?:0|[1-9][0-9]{0,8})),\\ max\\ (-?(?:0|[1-9][0-9]{0,8})),\\ min\\ (-?(?:0|[1-9][0-9]{0,8}))\\z", RegexOptions.CultureInvariant), "Arm: Check mag field: {0}, max {1}, min {2}"),
            (false, 2, new Regex("\\AArm:\\ Check\\ mag\\ field\\ \\(xy\\ diff:((?:0|[1-9][0-9]{0,8}))>(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "Arm: Check mag field (xy diff:{0}>{1})"),
            (false, 2, new Regex("\\AArm:\\ Check\\ mag\\ field\\ \\(z\\ diff:((?:0|[1-9][0-9]{0,8}))>(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "Arm: Check mag field (z diff:{0}>{1})"),
            (false, 2, new Regex("\\AArm:\\ Main\\ loop\\ slow\\ \\(((?:0|[1-9][0-9]{0,8}))Hz\\ <\\ ((?:0|[1-9][0-9]{0,8}))Hz\\)\\z", RegexOptions.CultureInvariant), "Arm: Main loop slow ({0}Hz < {1}Hz)"),
            (false, 2, new Regex("\\AArm:\\ Board\\ \\((-?(?:0|[1-9][0-9]{0,4})\\.[0-9])v\\)\\ out\\ of\\ range\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9])\\-(-?(?:0|[1-9][0-9]{0,4})\\.[0-9])v\\z", RegexOptions.CultureInvariant), "Arm: Board ({0}v) out of range {1}-{2}v"),
            (false, 2, new Regex("\\AArm:\\ Servo\\ voltage\\ to\\ low\\ \\((-?(?:0|[1-9][0-9]{0,4})\\.[0-9]{2})v\\ <\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9]{2})v\\)\\z", RegexOptions.CultureInvariant), "Arm: Servo voltage to low ({0}v < {1}v)"),
            (true, 2, Px4MissingDistanceSensor.Pattern, Px4MissingDistanceSensor.Key),
            (true, 2, Px4InvalidDistanceSensorData.Pattern, Px4InvalidDistanceSensorData.Key),
            (true, 2, new Regex("\\APreflight\\ Fail:\\ RC\\ ERROR:\\ RC((?:[1-9]|1[0-8]))_MIN\\ <\\ (0)\\z", RegexOptions.CultureInvariant), "Preflight Fail: RC ERROR: RC{0}_MIN < {1}"),
            (true, 2, new Regex("\\APreflight\\ Fail:\\ RC\\ ERROR:\\ RC((?:[1-9]|1[0-8]))_MAX\\ >\\ (2500)\\z", RegexOptions.CultureInvariant), "Preflight Fail: RC ERROR: RC{0}_MAX > {1}"),
            (true, 2, new Regex("\\APreflight\\ Fail:\\ RC\\ ERROR:\\ RC((?:[1-9]|1[0-8]))_TRIM\\ <\\ MIN\\ \\((-?(?:0|[1-9][0-9]{0,8}))/(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "Preflight Fail: RC ERROR: RC{0}_TRIM < MIN ({1}/{2})"),
            (true, 2, new Regex("\\APreflight\\ Fail:\\ RC\\ ERROR:\\ RC((?:[1-9]|1[0-8]))_TRIM\\ >\\ MAX\\ \\((-?(?:0|[1-9][0-9]{0,8}))/(-?(?:0|[1-9][0-9]{0,8}))\\)\\z", RegexOptions.CultureInvariant), "Preflight Fail: RC ERROR: RC{0}_TRIM > MAX ({1}/{2})"),
            (true, 4, new Regex("\\AApproaching\\ max\\ flight\\ time\\ \\(system\\ will\\ RTL\\ in\\ ((?:0|[1-9][0-9]{0,8}))\\ seconds\\)\\\t\\z", RegexOptions.CultureInvariant), "Approaching max flight time (system will RTL in {0} seconds)\t"),
            (true, 4, new Regex("\\AApproaching\\ max\\ flight\\ time\\ \\(system\\ will\\ RTL\\ in\\ ((?:0|[1-9][0-9]{0,8}))\\ minutes\\)\\\t\\z", RegexOptions.CultureInvariant), "Approaching max flight time (system will RTL in {0} minutes)\t"),
            (true, 6, new Regex("\\AUsing\\ default\\ takeoff\\ altitude:\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9])\\ m\\\t\\z", RegexOptions.CultureInvariant), "Using default takeoff altitude: {0} m\t"),
            (true, 2, new Regex("\\AUnsupported\\ ARM_DISARM\\ param:\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9]{3})\\\t\\z", RegexOptions.CultureInvariant), "Unsupported ARM_DISARM param: {0}\t"),
            (true, 2, new Regex("\\AArm\\ auth:\\ Denied,\\ waypoint\\ (-?(?:0|[1-9][0-9]{0,8}))\\ have\\ a\\ invalid\\ value\\z", RegexOptions.CultureInvariant), "Arm auth: Denied, waypoint {0} have a invalid value"),
            (true, 6, new Regex("\\AArm\\ auth:\\ Authorized\\ for\\ the\\ next\\ ((?:0|[1-9][0-9]{0,8}))\\ seconds\\z", RegexOptions.CultureInvariant), "Arm auth: Authorized for the next {0} seconds"),
            (true, 2, new Regex("\\Acommand\\ denied\\ during\\ calibration:\\ ((?:0|[1-9][0-9]{0,8}))\\\t\\z", RegexOptions.CultureInvariant), "command denied during calibration: {0}\t"),
            (true, 2, Px4AccelerometerClipping.Pattern, Px4AccelerometerClipping.Key),
            (true, 2, Px4GyroscopeClipping.Pattern, Px4GyroscopeClipping.Key),
            (true, 2, Px4MissionStorageReadFailed.Pattern, Px4MissionStorageReadFailed.Key),
            (true, 2, new Regex("\\AMission\\ rejected:\\ item\\ ((?:0|[1-9][0-9]{0,8})):\\ unsupported\\ cmd:\\ ((?:0|[1-9][0-9]{0,8}))\\\t\\z", RegexOptions.CultureInvariant), "Mission rejected: item {0}: unsupported cmd: {1}\t"),
            (true, 2, new Regex("\\AGeofence\\ violation\\ for\\ waypoint\\ ([1-9][0-9]{0,5})\\\t\\z", RegexOptions.CultureInvariant), "Geofence violation for waypoint {0}\t"),
            (true, 2, new Regex("\\AFirst\\ waypoint\\ far\\ away\\ from\\ home:\\ ((?:0|[1-9][0-9]{0,8}))m\\.\\ Correct\\ mission\\ loaded\\?\\\t\\z", RegexOptions.CultureInvariant), "First waypoint far away from home: {0}m. Correct mission loaded?\t"),
            (true, 2, new Regex("\\ADistance\\ between\\ waypoint\\ and\\ gate\\ too\\ close:\\ (0)\\ meters\\\t\\z", RegexOptions.CultureInvariant), "Distance between waypoint and gate too close: {0} meters\t"),
            (true, 6, new Regex("\\AClimb\\ to\\ (-?(?:0|[1-9][0-9]{0,4})\\.[0-9])\\ meters\\ above\\ home\\\t\\z", RegexOptions.CultureInvariant), "Climb to {0} meters above home\t"),
            (true, 6, new Regex("\\AHolding\\ at\\ (-?(?:0|[1-9][0-9]{0,8}))\\ m\\ above\\ landing\\ waypoint\\.\\\t\\z", RegexOptions.CultureInvariant), "Holding at {0} m above landing waypoint.\t"),
            (true, 6, new Regex("\\ARTL:\\ start\\ return\\ at\\ (-?(?:0|[1-9][0-9]{0,8}))\\ m\\ \\((-?(?:0|[1-9][0-9]{0,8}))\\ m\\ above\\ destination\\)\\\t\\z", RegexOptions.CultureInvariant), "RTL: start return at {0} m ({1} m above destination)\t"),
            (true, 6, new Regex("\\ARTL\\ Mission\\ land:\\ climb\\ to\\ (-?(?:0|[1-9][0-9]{0,8}))\\ m\\\t\\z", RegexOptions.CultureInvariant), "RTL Mission land: climb to {0} m\t"),
            (true, 2, new Regex("\\AObstacle\\ message\\ received\\ in\\ unsupported\\ frame\\ ((?:0|[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5]))\\\t\\z", RegexOptions.CultureInvariant), "Obstacle message received in unsupported frame {0}\t"),
            (true, 2, new Regex("\\ASET_POSITION_TARGET_LOCAL_NED\\ coordinate\\ frame\\ ((?:0|[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5]))\\ unsupported\\\t\\z", RegexOptions.CultureInvariant), "SET_POSITION_TARGET_LOCAL_NED coordinate frame {0} unsupported\t"),
            (true, 2, new Regex("\\ASET_POSITION_TARGET_GLOBAL_INT\\ invalid\\ coordinate\\ frame\\ ((?:0|[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5]))\\\t\\z", RegexOptions.CultureInvariant), "SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame {0}\t"),
            (true, 2, new Regex("\\AODOMETRY:\\ estimator_type\\ ((?:0|[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5]))\\ unsupported\\\t\\z", RegexOptions.CultureInvariant), "ODOMETRY: estimator_type {0} unsupported\t"),
            (true, 2, new Regex("\\ALanding\\ target:\\ coordinate\\ frame\\ ((?:0|[1-9][0-9]?|1[0-9]{2}|2[0-4][0-9]|25[0-5]))\\ unsupported\\\t\\z", RegexOptions.CultureInvariant), "Landing target: coordinate frame {0} unsupported\t"),
            (true, 2, new Regex("\\AMission\\ rejected:\\ No\\ home\\ pos,\\ WP\\ ([1-9][0-9]{0,4})\\ uses\\ rel\\ alt\\\t\\z", RegexOptions.CultureInvariant), "Mission rejected: No home pos, WP {0} uses rel alt\t"),
            (true, 2, new Regex("\\AMission\\ rejected:\\ starts\\ with\\ landing\\\t\\z", RegexOptions.CultureInvariant), "Mission rejected: starts with landing\t"),
            (true, 2, new Regex("\\ASwitching\\ to\\ ((?:Manual|Altitude|Position|Mission|Hold|Return|Position Slow|Altitude Cruise|Acro|Descend|Termination|Offboard|Stabilized|Takeoff|Land|Follow Target|Precision Landing|Orbit|External [1-8]))\\ is\\ currently\\ not\\ available\\\t\\z", RegexOptions.CultureInvariant), "Switching to {0} is currently not available\t"),
            (true, 6, new Regex("\\AKill\\ engaged\\\t\\z", RegexOptions.CultureInvariant), "Kill engaged\t"),
            (true, 2, new Regex("\\AKill\\ engaged\\\t\\z", RegexOptions.CultureInvariant), "Kill engaged\t"),
            (true, 2, new Regex("\\A\\[cal\\]\\ calibration\\ cancelled\\z", RegexOptions.CultureInvariant), "[cal] calibration cancelled"),
            (true, 6, new Regex("\\AArmed\\ by\\ Stick\\ gesture\\\t\\z", RegexOptions.CultureInvariant), "Armed by Stick gesture\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ Stick\\ gesture\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by Stick gesture\t"),
            (true, 6, new Regex("\\AArmed\\ by\\ RC\\ switch\\\t\\z", RegexOptions.CultureInvariant), "Armed by RC switch\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ RC\\ switch\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by RC switch\t"),
            (true, 6, new Regex("\\AArmed\\ by\\ internal\\ command\\\t\\z", RegexOptions.CultureInvariant), "Armed by internal command\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ internal\\ command\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by internal command\t"),
            (true, 6, new Regex("\\AArmed\\ by\\ external\\ command\\\t\\z", RegexOptions.CultureInvariant), "Armed by external command\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ external\\ command\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by external command\t"),
            (true, 6, new Regex("\\AArmed\\ by\\ RC\\ \\(button\\)\\\t\\z", RegexOptions.CultureInvariant), "Armed by RC (button)\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ RC\\ \\(button\\)\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by RC (button)\t"),
            (true, 6, new Regex("\\AArmed\\ by\\ mission\\ start\\\t\\z", RegexOptions.CultureInvariant), "Armed by mission start\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ landing\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by landing\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ auto\\ preflight\\ disarming\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by auto preflight disarming\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ kill\\-switch\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by kill-switch\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ lockdown\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by lockdown\t"),
            (true, 6, new Regex("\\ADisarmed\\ by\\ failsafe\\\t\\z", RegexOptions.CultureInvariant), "Disarmed by failsafe\t"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ Downward\\-facing\\ Lidar\\ detected\\ with\\ ID\\ ([0-3])\\z", RegexOptions.CultureInvariant), "[lpe] Downward-facing Lidar detected with ID {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ Downward\\-facing\\ Sonar\\ detected\\ with\\ ID\\ ([0-3])\\z", RegexOptions.CultureInvariant), "[lpe] Downward-facing Sonar detected with ID {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ reinit\\ x,\\ x\\(([0-9])\\)\\ not\\ finite\\z", RegexOptions.CultureInvariant), "[lpe] reinit x, x({0}) not finite"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ reinit\\ x\\z", RegexOptions.CultureInvariant), "[lpe] reinit x"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ reinit\\ P\\ \\(([0-9]),\\ ([0-9])\\)\\ not\\ finite\\z", RegexOptions.CultureInvariant), "[lpe] reinit P ({0}, {1}) not finite"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ reinit\\ P\\ \\(([0-9]),\\ ([0-9])\\)\\ negative\\z", RegexOptions.CultureInvariant), "[lpe] reinit P ({0}, {1}) negative"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ delayed\\ data\\ old:\\ (" + LpeFixed8Four + ")\\z", RegexOptions.CultureInvariant), "[lpe] delayed data old: {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ global\\ origin\\ init\\ \\(parameter\\)\\ :\\ lat\\ (" + LpeFixed6Two + ")\\ lon\\ (" + LpeFixed6Two + ")\\ alt\\ (" + LpeFixed5One + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] global origin init (parameter) : lat {0} lon {1} alt {2} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ global\\ origin\\ init\\ \\(gps\\)\\ :\\ lat\\ (" + LpeFixed6Two + ")\\ lon\\ (" + LpeFixed6Two + ")\\ alt\\ (" + LpeFixed5One + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] global origin init (gps) : lat {0} lon {1} alt {2} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ global\\ origin\\ init\\ \\(mocap\\)\\ :\\ lat\\ (" + LpeFixed6Two + ")\\ lon\\ (" + LpeFixed6Two + ")\\ alt\\ (" + LpeFixed5One + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] global origin init (mocap) : lat {0} lon {1} alt {2} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ global\\ origin\\ init\\ \\(vision\\)\\ :\\ lat\\ (" + LpeFixed6Two + ")\\ lon\\ (" + LpeFixed6Two + ")\\ alt\\ (" + LpeFixed5One + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] global origin init (vision) : lat {0} lon {1} alt {2} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ baro\\ init\\ (-?(?:0|[1-9][0-9]{0,8}))\\ m\\ std\\ ((?:0|[1-9][0-9]{0,8}))\\ cm\\z", RegexOptions.CultureInvariant), "[lpe] baro init {0} m std {1} cm"),
            (true, 2, new Regex("\\A\\[lpe\\]\\ baro\\ fault,\\ r\\ (" + LpeFixed5Two + ")\\ m,\\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] baro fault, r {0} m, beta {1}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ flow\\ init:\\ quality\\ ((?:0|[1-9][0-9]{0,8}))\\ std\\ ((?:0|[1-9][0-9]{0,8}))\\z", RegexOptions.CultureInvariant), "[lpe] flow init: quality {0} std {1}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ lidar\\ init:\\ mean\\ (-?(?:0|[1-9][0-9]{0,8}))\\ cm\\ stddev\\ ((?:0|[1-9][0-9]{0,8}))\\ cm\\z", RegexOptions.CultureInvariant), "[lpe] lidar init: mean {0} cm stddev {1} cm"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ flow\\ fault,\\ \\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] flow fault,  beta {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ land\\ fault,\\ \\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] land fault,  beta {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ lidar\\ fault,\\ \\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] lidar fault,  beta {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ sonar\\ fault,\\ \\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] sonar fault,  beta {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ vision\\ position\\ fault,\\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "[lpe] vision position fault, beta {0}"),
            (true, 6, new Regex("\\ALanding\\ target\\ fault,\\ beta\\ (" + LpeFixed5Two + ")\\z", RegexOptions.CultureInvariant), "Landing target fault, beta {0}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ baro\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] baro OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ flow\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] flow OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ GPS\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] GPS OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ land\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] land OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ lidar\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] lidar OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ vision\\ position\\ OK\\z", RegexOptions.CultureInvariant), "[lpe] vision position OK"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ baro\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] baro timeout "),
            (true, 2, new Regex("\\A\\[lpe\\]\\ flow\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] flow timeout "),
            (true, 2, new Regex("\\A\\[lpe\\]\\ GPS\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] GPS timeout "),
            (true, 6, new Regex("\\A\\[lpe\\]\\ land\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] land timeout "),
            (true, 6, new Regex("\\A\\[lpe\\]\\ lidar\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] lidar timeout "),
            (true, 6, new Regex("\\A\\[lpe\\]\\ mocap\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] mocap timeout "),
            (true, 6, new Regex("\\A\\[lpe\\]\\ sonar\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] sonar timeout "),
            (true, 2, new Regex("\\A\\[lpe\\]\\ vision\\ position\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] vision position timeout "),
            (true, 6, new Regex("\\A\\[lpe\\]\\ land\\ init\\z", RegexOptions.CultureInvariant), "[lpe] land init"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ sonar\\ init\\ std\\ >\\ min\\z", RegexOptions.CultureInvariant), "[lpe] sonar init std > min"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ sonar\\ init\\ timeout\\ \\z", RegexOptions.CultureInvariant), "[lpe] sonar init timeout "),
            (true, 6, new Regex("\\ALanding\\ target\\ init\\z", RegexOptions.CultureInvariant), "Landing target init"),
            (true, 6, new Regex("\\ALanding\\ target\\ OK\\z", RegexOptions.CultureInvariant), "Landing target OK"),
            (true, 6, new Regex("\\ALanding\\ target\\ timeout\\z", RegexOptions.CultureInvariant), "Landing target timeout"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ mocap\\ position\\ init:\\ (" + LpeFixed5Two + "),\\ (" + LpeFixed5Two + "),\\ (" + LpeFixed5Two + ")\\ m\\ std\\ (" + LpeFixed5Two + "),\\ (" + LpeFixed5Two + "),\\ (" + LpeFixed5Two + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] mocap position init: {0}, {1}, {2} m std {3}, {4}, {5} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ mocap\\ data\\ invalid\\.\\ eph:\\ (" + LpeUnpaddedSix + ")\\ epv:\\ (" + LpeUnpaddedSix + ")\\z", RegexOptions.CultureInvariant), "[lpe] mocap data invalid. eph: {0} epv: {1}"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ vision\\ position\\ init:\\ (" + LpeFixed5Two + ")\\ (" + LpeFixed5Two + ")\\ (" + LpeFixed5Two + ")\\ m\\ std\\ (" + LpeFixed5Two + ")\\ (" + LpeFixed5Two + ")\\ (" + LpeFixed5Two + ")\\ m\\z", RegexOptions.CultureInvariant), "[lpe] vision position init: {0} {1} {2} m std {3} {4} {5} m"),
            (true, 6, new Regex("\\A\\[lpe\\]\\ vision\\ data\\ invalid\\.\\ eph:\\ (" + LpeUnpaddedSix + ")\\ epv:\\ (" + LpeUnpaddedSix + ")\\z", RegexOptions.CultureInvariant), "[lpe] vision data invalid. eph: {0} epv: {1}"),
            (true, 2, new Regex("\\A\\[lpe\\]\\ gps\\ fault\\ (" + LpeGeneral3 + ")\\ (" + LpeGeneral3 + ")\\ (" + LpeGeneral3 + ")\\ (" + LpeGeneral3 + ")\\ (" + LpeGeneral3 + ")\\ (" + LpeGeneral3 + ")\\z", RegexOptions.CultureInvariant), "[lpe] gps fault {0} {1} {2} {3} {4} {5}"),
        };

        private static Func<string> NumericTranslation(State state, string raw, byte severity)
        {
            bool px4 = state.Heartbeat == Family.Px4;
            bool supported = px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var rule in NumericText)
            {
                if (rule.Px4 != px4 || rule.Severity != severity) continue;
                var result = rule.Pattern.Match(raw);
                if (!result.Success) continue;
                return ReviewedNumericFormat(rule.Key, result);
            }

            return null;
        }

        private static Func<string> ReviewedNumericFormat(string key, Match match)
        {
            var values = new string[match.Groups.Count - 1];
            for (int i = 0; i < values.Length; i++)
                values[i] = match.Groups[i + 1].Value;
            return ReviewedFormat(key, values);
        }

        private static readonly (byte Severity, Family Vehicle, string Raw)[] FlightfeedbackText =
        {
            (2, Family.Copter, "PreArm: RC not found"),
            (2, Family.Copter, "Arm: RC not found"),
            (2, Family.Copter, "PreArm: Altitude disparity"),
            (2, Family.Copter, "Arm: Altitude disparity"),
            (2, Family.Copter, "PreArm: EKF attitude is bad"),
            (2, Family.Copter, "Arm: EKF attitude is bad"),
            (2, Family.Copter, "PreArm: Check FS_THR_VALUE"),
            (2, Family.Copter, "Arm: Check FS_THR_VALUE"),
            (2, Family.Copter, "PreArm: Check ACRO_BAL_ROLL/PITCH"),
            (2, Family.Copter, "Arm: Check ACRO_BAL_ROLL/PITCH"),
            (2, Family.Copter, "PreArm: Check PILOT_SPD_UP"),
            (2, Family.Copter, "Arm: Check PILOT_SPD_UP"),
            (2, Family.Copter, "PreArm: Motor Interlock not configured"),
            (2, Family.Copter, "Arm: Motor Interlock not configured"),
            (2, Family.Copter, "PreArm: Invalid MultiCopter FRAME_CLASS"),
            (2, Family.Copter, "Arm: Invalid MultiCopter FRAME_CLASS"),
            (2, Family.Copter, "PreArm: High GPS HDOP"),
            (2, Family.Copter, "Arm: High GPS HDOP"),
            (2, Family.Copter, "PreArm: Leaning"),
            (2, Family.Copter, "Arm: Leaning"),
            (2, Family.Plane, "PreArm: Invalid THR_FS_VALUE for rev throttle"),
            (2, Family.Plane, "Arm: Invalid THR_FS_VALUE for rev throttle"),
            (2, Family.Plane, "PreArm: In landing sequence"),
            (2, Family.Plane, "Arm: In landing sequence"),
            (2, Family.Copter, "PreArm: Duplicate Aux Switch Options"),
            (2, Family.Plane, "PreArm: Duplicate Aux Switch Options"),
            (2, Family.Copter, "Arm: Duplicate Aux Switch Options"),
            (2, Family.Plane, "Arm: Duplicate Aux Switch Options"),
            (2, Family.Copter, "PreArm: Auxiliary authorisation refused"),
            (2, Family.Plane, "PreArm: Auxiliary authorisation refused"),
            (2, Family.Copter, "Arm: Auxiliary authorisation refused"),
            (2, Family.Plane, "Arm: Auxiliary authorisation refused"),
            (2, Family.Copter, "PreArm: Waiting for auxiliary authorisation"),
            (2, Family.Plane, "PreArm: Waiting for auxiliary authorisation"),
            (2, Family.Copter, "Arm: Waiting for auxiliary authorisation"),
            (2, Family.Plane, "Arm: Waiting for auxiliary authorisation"),
            (2, Family.Copter, "PreArm: GPS_AUTO_SWITCH==2 but no blending"),
            (2, Family.Plane, "PreArm: GPS_AUTO_SWITCH==2 but no blending"),
            (2, Family.Copter, "Arm: GPS_AUTO_SWITCH==2 but no blending"),
            (2, Family.Plane, "Arm: GPS_AUTO_SWITCH==2 but no blending"),
        };

        private static Func<string> FlightfeedbackTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var item in FlightfeedbackText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);


            return null;
        }

        private static readonly (byte Severity, Family Vehicle, string Raw)[] ApmodesText =
        {
            (6, Family.Copter, "bad do_loiter_to_alt"),
            (4, Family.Copter, "Set FOLL_ENABLE = 1"),
            (4, Family.Copter, "No axis selected, SID_AXIS = 0"),
            (4, Family.Copter, "Aircraft must be flying"),
            (4, Family.Copter, "Axis requires manual throttle"),
            (4, Family.Copter, "Axis requires switch from Loiter"),
            (6, Family.Copter, "waiting for throw"),
            (6, Family.Copter, "throw detected - spooling motors"),
            (6, Family.Copter, "throttle is unlimited - uprighting"),
            (6, Family.Copter, "uprighted - controlling height"),
            (6, Family.Copter, "height achieved - controlling position"),
            (6, Family.Copter, "Motor Test: cancelled"),
            (6, Family.Plane, "Motor Test: cancelled"),
            (6, Family.Copter, "starting motor test"),
            (6, Family.Copter, "finished motor test"),
            (5, Family.Copter, "Locate Copter alarm"),
            (6, Family.Plane, "Crow Flaps Disabled"),
            (6, Family.Plane, "Progressive Crow Flaps"),
            (6, Family.Plane, "Normal Crow Flaps"),
            (6, Family.Plane, "In landing sequence: mission reset"),
            (6, Family.Plane, "Soaring: Outside SOAR_MAX_RADIUS, RTL"),
            (6, Family.Plane, "Must be disarmed for motor test"),
            (4, Family.Plane, "SystemID: No axis selected"),
            (4, Family.Plane, "SystemID: Axis not supported in Plane"),
            (4, Family.Plane, "SystemID: must be armed"),
            (6, Family.Plane, "SystemID stopped"),
            (6, Family.Plane, "QAssist: Force enabled"),
            (6, Family.Plane, "QAssist: Enabled"),
            (6, Family.Plane, "QAssist: Disabled"),
            (6, Family.Plane, "Starting VTOL land approach path"),
            (6, Family.Plane, "Transition FW done"),
            (6, Family.Plane, "Transition airspeed wait"),
            (6, Family.Plane, "Transition done"),
            (5, Family.Plane, "VTOL not available"),
            (5, Family.Plane, "VTOL transition only in AUTO"),
            (5, Family.Plane, "Entered VTOL mode"),
            (5, Family.Plane, "Exited VTOL mode"),
            (5, Family.Plane, "Invalid VTOL mode"),
            (6, Family.Plane, "Land descend started"),
            (6, Family.Plane, "Land final started"),
            (6, Family.Plane, "Transition VTOL done, zero throttle"),
            (6, Family.Plane, "Transition VTOL done"),
            (6, Family.Plane, "User Takeoff only in GUIDED mode"),
            (6, Family.Plane, "Must be armed for takeoff"),
            (6, Family.Plane, "Already flying - no takeoff"),
        };

        private static Func<string> ApmodesTranslation(State state, string raw, byte severity)
        {
            bool supported = state.Heartbeat == Family.Px4 ? IsPinnedPx4Quadrotor(state) :
                (state.Heartbeat == Family.Copter || state.Heartbeat == Family.Plane) &&
                (state.Version == 1 || state.Version == ArduPilot472);
            if (!supported || raw == null) return null;

            foreach (var item in ApmodesText)
                if (item.Vehicle == state.Heartbeat && item.Severity == severity && item.Raw == raw)
                    return () => ReviewedLiteral(raw);


            return null;
        }

        // Fixed official PX4 releases; each body and level has its own source mask.
        private static readonly Dictionary<(byte Severity, string Raw), int> OtherPx4ReleaseText =
            new Dictionary<(byte Severity, string Raw), int>
        {
            [(0, "Critical battery\t")] = 2,
            [(0, "Emergency battery level\t")] = 6,
            [(0, "Low battery\t")] = 2,
            [(0, "Low battery level\t")] = 1,
            [(2, "Arming denied: Resolve system health failures first\t")] = 7,
            [(2, "Arming denied: calibrating\t")] = 7,
            [(2, "Arming denied: high throttle\t")] = 3,
            [(2, "Arming denied: switch to manual mode first\t")] = 3,
            [(2, "Arming denied: throttle above center\t")] = 3,
            [(2, "Arming denied: throttle not in safe position\t")] = 4,
            [(2, "Connection to mission computer lost\t")] = 7,
            [(2, "Control high latency failed! Telemetry unavailable\t")] = 7,
            [(2, "Critical battery\t")] = 4,
            [(2, "Dangerously low battery! Shutting system down in 60 seconds\t")] = 7,
            [(2, "Disarming denied: not landed\t")] = 7,
            [(2, "ESC failure: Not all ESCs are armed. Land now!")] = 4,
            [(2, "Failsafe activated\t")] = 7,
            [(2, "Figure 8 command not supported.")] = 7,
            [(2, "Figure 8 command only available for fixed wing and vtol vehicles.")] = 7,
            [(2, "High latency data link lost\t")] = 7,
            [(2, "Low battery\t")] = 4,
            [(2, "Maximum flight time reached\t")] = 7,
            [(2, "Mission start denied! No valid mission\t")] = 7,
            [(2, "Orbit command rejected")] = 7,
            [(2, "Parachute system lost")] = 3,
            [(2, "Parachute system lost\t")] = 4,
            [(2, "Preflight Fail: Battery unhealthy")] = 7,
            [(2, "Preflight Fail: ESC telemetry missing")] = 7,
            [(2, "Preflight Fail: High Accelerometer Bias")] = 7,
            [(2, "Preflight Fail: High Gyro Bias")] = 7,
            [(2, "Preflight Fail: Strong magnetic interference")] = 3,
            [(2, "Preflight Fail: Yaw estimate error")] = 1,
            [(2, "Preflight Fail: ekf2 missing data")] = 7,
            [(2, "Preflight Fail: heading estimate invalid")] = 4,
            [(2, "Preflight Fail: heading estimate not stable")] = 3,
            [(2, "Preflight Fail: height estimate error")] = 1,
            [(2, "Preflight Fail: height estimate not stable")] = 7,
            [(2, "Preflight Fail: horizontal position unstable")] = 6,
            [(2, "Preflight Fail: horizontal velocity unstable")] = 7,
            [(2, "Preflight Fail: no heading reference")] = 4,
            [(2, "Preflight Fail: position estimate error")] = 1,
            [(2, "Preflight Fail: velocity estimate error")] = 1,
            [(2, "Preflight Fail: vertical velocity unstable")] = 7,
            [(2, "Remote ID system lost")] = 2,
            [(2, "System does not support shutdown\t")] = 7,
            [(2, "Unsupported auto mode\t")] = 7,
            [(4, "High ESC temperature. Reduce throttle!")] = 4,
            [(4, "Preflight Fail: No connection to the GCS")] = 4,
            [(4, "Preflight Fail: No connection to the ground control station\t")] = 3,
            [(6, "Calibration: Disabling RC input\t")] = 7,
            [(6, "Calibration: Restoring RC input\t")] = 7,
            [(6, "Connection to ground station lost\t")] = 7,
            [(6, "GCS connection regained\t")] = 7,
            [(6, "Kill disengaged\t")] = 7,
            [(6, "Landing at current position\t")] = 7,
            [(6, "Landing detected\t")] = 7,
            [(6, "Onboard controller regained\t")] = 7,
            [(6, "Parachute system regained\t")] = 7,
            [(6, "Pilot took over using sticks\t")] = 7,
            [(6, "Precision landing\t")] = 7,
            [(6, "Remote ID system regained\t")] = 6,
            [(6, "Returning to launch\t")] = 7,
            [(6, "Takeoff detected\t")] = 7,
            [(2, "Preflight Fail: Altitude failure")] = 7,
            [(2, "Preflight Fail: Attitude failure (pitch)")] = 7,
            [(2, "Preflight Fail: Attitude failure (roll)")] = 7,
            [(2, "Preflight Fail: Crash dumps present on SD")] = 7,
            [(2, "Preflight Fail: ESC failure detected")] = 3,
            [(2, "Preflight Fail: Imbalanced propeller detected")] = 7,
            [(2, "Preflight Fail: Kill switch engaged")] = 7,
            [(2, "Preflight Fail: Landing gear switch set in UP position")] = 7,
            [(2, "Preflight Fail: Missing FMU SD Card")] = 7,
            [(2, "Preflight Fail: Motor failure detected")] = 3,
            [(2, "Preflight Fail: No CPU and RAM load information")] = 6,
            [(2, "Preflight Fail: Power module not connected")] = 6,
            [(2, "Preflight Fail: RTL switch engaged")] = 7,
            [(2, "Preflight Fail: system power unavailable")] = 6,
            [(2, "Preflight Fail: triggered by external system")] = 4,
        };

        private static readonly Dictionary<string, int> OtherPx4NumberedKeys = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["Preflight Fail: Accel Sensor {0} missing"] = 7,
            ["Preflight Fail: Accel {0} inconsistent - check cal"] = 7,
            ["Preflight Fail: Accel {0} uncalibrated"] = 7,
            ["Preflight Fail: Compass Sensor {0} missing"] = 7,
            ["Preflight Fail: Compass {0} fault"] = 7,
            ["Preflight Fail: Compass {0} uncalibrated"] = 7,
            ["Preflight Fail: Gyro Sensor {0} missing"] = 7,
            ["Preflight Fail: Gyro {0} inconsistent - check cal"] = 7,
            ["Preflight Fail: Gyro {0} uncalibrated"] = 7,
            ["Preflight Fail: No valid data from Accel {0}"] = 7,
            ["Preflight Fail: No valid data from Baro {0}"] = 5,
            ["Preflight Fail: No valid data from Compass {0}"] = 7,
            ["Preflight Fail: No valid data from Gyro {0}"] = 7,
            ["Preflight Fail: barometer {0} missing"] = 5,
        };

        private static Func<string> OtherPx4ReleaseTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Px4 || state.SawOtherPx4Vehicle || state.UnconfirmedVoiceVendor || raw == null)
                return null;

            int release;
            switch (state.Version)
            {
                case 9: release = 1; break; // 1.15.4
                case 5: release = 2; break; // 1.16.2
                case 2: release = 4; break; // 1.18.0
                default: return null;
            }

            if (OtherPx4ReleaseText.TryGetValue((severity, raw), out var supported) && (supported & release) != 0)
                return () => ReviewedLiteral(raw);

            if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
            {
                foreach (var rule in Px4PreflightNumbered)
                {
                    if (!OtherPx4NumberedKeys.TryGetValue(rule.Key, out supported) || (supported & release) == 0)
                        continue;
                    var match = rule.Pattern.Match(raw);
                    if (match.Success)
                        return ReviewedFormat(rule.Key, match.Groups[1].Value);
                }
            }

            return null;
        }

        private static string ReviewedLiteral(string raw)
        {
            var translated = UiText.Translate(raw);
            return translated == raw ? null : translated;
        }

        private static Func<string> ReviewedFormat(string key, params string[] values)
        {
            return () =>
            {
                var translated = ReviewedLiteral(key);
                return translated == null ? null : string.Format(CultureInfo.InvariantCulture, translated, values);
            };
        }
    }
}
