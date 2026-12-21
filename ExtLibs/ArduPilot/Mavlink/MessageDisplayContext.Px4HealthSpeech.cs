using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static readonly Regex Px4BatterySpeechMode = new Regex(
            @"\ABattery ([1-4]) is in (auto discharging|hot-swap|unknown) mode!\t\z", RegexOptions.CultureInvariant);

        private static readonly Regex Px4CalibrationCommandDenied = ExactHistoricalFormat(
            @"command denied during calibration: (" + UnsignedInt + @")\t");

        private static readonly Regex Px4ModernPowerRedundancy = new Regex(
            @"\APreflight Fail: Power redundancy not met: (0|[1-9][0-9]{0,8}) of (0|[1-9][0-9]{0,8})\z",
            RegexOptions.CultureInvariant);

        // The receiver has already required a complete, same-severity STATUSTEXT.
        internal string TranslatePx4HealthSpeech(List<(DateTime time, string message, byte severity)> list,
            MAVLink.mavlink_statustext_t text, string raw, bool replayLiteral)
        {
            lock (list)
            {
                if (!TryGetVerifiedState(list, out var state) || state.Heartbeat != Family.Px4 ||
                    state.UnconfirmedVoiceVendor || state.Px4VehicleConflict)
                    return null;

                // PX4 v1.10.1 Commander.cpp and PreflightCheck.cpp. Keep this
                // replay-only exception separate from modern health categories.
                if (replayLiteral && state.Version == Px4Release1101 &&
                    state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR &&
                    HasPx4SpeechChunkProof(text, raw))
                {
                    if (raw == "Autonomy off! Returned control to pilot")
                        return HistoricalPx4HealthReplayTranslation(state, raw, text.severity)?.Invoke();
                    if (text.severity == (byte)MAVLink.MAV_SEVERITY.WARNING &&
                        raw == "Preflight: GPS Horizontal Pos Drift too high")
                        return ReviewedLiteral(raw);
                }

                var tag = HistoricalPx4SourceTag(state.Version);
                if (!((tag >= 0x010e00 && tag <= 0x010e04) || (tag >= 0x010f00 && tag <= 0x010f04) ||
                      (tag >= 0x011000 && tag <= 0x011002) || tag == 0x011100 || tag == 0x011200))
                    return null;

                if (!HasPx4SpeechChunkProof(text, raw))
                    return null;

                var vehicle = (MAVLink.MAV_TYPE)state.HeartbeatType;
                if (!IsPx4SharedHealthSpeechVehicle(vehicle))
                    return null;

                return Px4AirspeedSpeechText(vehicle, tag, raw, text.severity) ??
                       Px4BatterySpeechText(tag, raw, text.severity) ??
                       Px4PowerResourceSpeechText(tag, raw, text.severity) ??
                       Px4StorageSpeechText(tag, raw, text.severity) ??
                       Px4DiagnosticSpeechText(state, tag, raw, text.severity) ??
                       Px4SensorLinkSpeechText(state, tag, raw, text.severity) ??
                       Px4PairedStatusSpeechText(state, tag, raw, text.severity) ??
                       Px4PairedEquipmentSpeechText(tag, raw, text.severity) ??
                       Px4TerrainGeofenceSpeechText(vehicle, tag, raw, text.severity) ??
                       Px4PreflightCalibrationSpeechText(vehicle, tag, raw, text.severity) ??
                       Px4MissionDiagnosticSpeechText(vehicle, tag, raw, text.severity) ??
                       Px4MissionTransferSpeechText(tag, raw, text.severity) ??
                       Px4PeripheralSpeechText(tag, raw, text.severity) ??
                       Px4FlightStatusSpeechText(tag, raw, text.severity) ??
                       Px4AirframeAdvisorySpeechText(vehicle, tag, raw, text.severity) ??
                       Px4NavigatorAndEquipmentSpeechText(vehicle, tag, raw, text.severity);
            }
        }

        private static string Px4DiagnosticSpeechText(State state, uint tag, string raw, byte severity)
        {
            // Commander link notices retain their literal tab and original INFO threshold.
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                switch (raw)
                {
                    case "GCS connection regained\t":
                    case "Onboard controller regained\t":
                    case "Parachute system regained\t":
                    case "OpenDroneID system regained\t" when tag < 0x011000:
                    case "Remote ID system regained\t" when tag >= 0x011000:
                    case "Traffic avoidance system regained\t" when tag == 0x011200:
                        return ReviewedLiteral(raw);
                }
            }
            if (tag == 0x011200 && severity == Px4SpeechCritical && raw == "Traffic avoidance system lost\t")
                return ReviewedLiteral(raw);

            // Keep module diagnostics on their verified sources. The historical tables
            // check the full body, tag and severity, including numeric field widths.
            if (!IsEarlierPx4DiagnosticSource(state))
                return null;
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO &&
                (raw == "Enable transmitting with IRIDIUM mavlink on device /dev/iridium\t" ||
                 raw == "Disable transmitting with IRIDIUM mavlink on device /dev/iridium\t"))
                return ReviewedLiteral(raw);

            // Use the exact Commander STATUSTEXT scope, including the trailing tab
            // on the three v1.18 notices. Their paired Events remain list-only.
            if (severity == Px4SpeechCritical &&
                (raw == "[cal] calibration cancelled" ||
                 raw == "Calibration denied: not supported in SIH mode\t" ||
                 raw == "Unsupported base mode\t" || raw == "Unsupported main mode\t"))
                return HistoricalPx4HealthReplayTranslation(state, raw, severity)?.Invoke();

            if (raw.StartsWith("[lpe] ", StringComparison.Ordinal))
                return HistoricalPx4LpeReplayTranslation(state, raw, severity)?.Invoke() ??
                       HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();

            if (tag >= 0x010f00)
            {
                switch (raw)
                {
                    case Px4SeptentrioDevicePaths when severity == Px4SpeechCritical:
                    case Px4SeptentrioLoggingStream when severity == Px4SpeechWarning:
                    case Px4SeptentrioInternalLogging when severity == Px4SpeechWarning:
                        return ReviewedLiteral(raw);
                }
                if (severity == Px4SpeechCritical && raw.StartsWith("Septentrio: Baud rate ", StringComparison.Ordinal))
                    return HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();
            }

            if (tag == 0x011200)
            {
                switch (raw)
                {
                    case "MAVLink signing disabled" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "MAVLink signing key accepted" when severity == (byte)MAVLink.MAV_SEVERITY.INFO:
                    case "MAVLink signing: blank key rejected" when severity == Px4SpeechCritical:
                    case "MAVLink signing: rejected while armed" when severity == Px4SpeechCritical:
                        return ReviewedLiteral(raw);
                }
                if (severity == Px4SpeechWarning &&
                    (raw.StartsWith("MAVLink signing: SETUP_SIGNING for ", StringComparison.Ordinal) ||
                     raw.StartsWith("CAN node ", StringComparison.Ordinal)))
                    return HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();
            }
            return null;
        }

        // These Commander, EKF2 and MAVLink alerts also emit an Event. Keep their
        // voice on STATUSTEXT, which carries the original level and shutdown delay.
        private static string Px4PairedStatusSpeechText(State state, uint tag, string raw, byte severity)
        {
            if (severity == Px4SpeechWarning)
                return raw == "parameter_rc_channel_index out of bounds\t" ? ReviewedLiteral(raw) : null;

            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Error loading settings\t":
                case "Error saving settings\t":
                case "Dangerously low battery! Shutting system down in 60 seconds\t":
                case "Unsupported auto mode\t":
                case "Remote ID system lost" when tag >= 0x011000 && tag < 0x011200:
                case "Remote ID system lost\t" when tag == 0x011200:
                case Px4MagTypeInvalid when tag >= 0x010f00 && !IsPinnedDiagnostic(state, raw, severity):
                    return ReviewedLiteral(raw);
                default:
                    return null;
            }
        }

        private static string Px4PairedEquipmentSpeechText(uint tag, string raw, byte severity)
        {
            if (severity == Px4SpeechWarning && raw == Px4CameraCaptureDisabled)
                return ReviewedLiteral(raw);

            if (severity == Px4SpeechCritical)
            {
                switch (raw)
                {
                    case "Connection to mission computer lost\t":
                    case "High latency data link lost\t":
                    case "Control high latency failed! Telemetry unavailable\t":
                    case Px4LogStreamBandwidthInsufficient:
                        return ReviewedLiteral(raw);
                }
            }

            // These wire formats preserve the version-specific ESC list and
            // fault advice. The corresponding Events remain on the display path.
            if ((severity == Px4SpeechCritical || severity == (byte)MAVLink.MAV_SEVERITY.EMERGENCY) &&
                raw.Length > 3 && raw.StartsWith("ESC", StringComparison.Ordinal) && raw[3] >= '1' && raw[3] <= '9')
                return HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();

            return null;
        }

        private static string Px4TerrainGeofenceSpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
            {
                if (raw == "Geofence imported\t" || (tag >= 0x011000 && raw == "Target altitude higher than max HAGL\t"))
                    return ReviewedLiteral(raw);
                return null;
            }

            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Altitude change is outside geofence\t":
                case "Geofence: import error\t":
                case "Geofence requires valid home position\t":
                case "Preflight Fail: Geofence RTL requires valid home":
                case "Reposition is outside geofence\t":
                case "Geofence invalid, doesn't contain current vehicle position\t" when tag >= 0x010f00:
                case "Geofence invalid, doesn't contain Home position\t" when tag >= 0x010f00:
                case "Terrain collision risk, descent is stopped\t" when tag >= 0x011000:
                    return ReviewedLiteral(raw);
                // Fixed-wing Commander uses loiter instead of FlightTaskOrbit.
                case "Orbit radius limit exceeded\t" when vehicle != MAVLink.MAV_TYPE.FIXED_WING:
                    return ReviewedLiteral(raw);
                case "Mission rejected: the landing point must be outside the orbit radius.\t"
                    when vehicle == MAVLink.MAV_TYPE.FIXED_WING:
                    return ReviewedLiteral("Mission rejected: the landing point must be outside the orbit radius");
                case "Preflight Fail: Geofence violation" when tag < 0x010f00:
                case "Geofence violation: exceeding maximum distance to Home" when tag >= 0x010f00 && tag < 0x011000:
                case "Geofence violation: exceeding maximum altitude above Home" when tag >= 0x010f00 && tag < 0x011000:
                case "Geofence violation: approaching or outside geofence" when tag >= 0x010f00 && tag < 0x011000:
                case "Geofence: exceeding maximum distance to Home" when tag >= 0x011000:
                case "Geofence: exceeding maximum altitude above Home" when tag >= 0x011000:
                case "Geofence: approaching or outside geofence" when tag >= 0x011000:
                    return ReviewedLiteral(raw);
            }

            if (!raw.StartsWith("Geofence violation for waypoint ", StringComparison.Ordinal))
                return null;

            // The waypoint is a one-based index into the uint16 mission count.
            var waypoint = Array.Find(NumericText, rule => rule.Key == "Geofence violation for waypoint {0}\t");
            var match = waypoint.Pattern.Match(raw);
            return match.Success && ushort.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _)
                ? ReviewedNumericFormat(waypoint.Key, match)?.Invoke() : null;
        }

        private static string Px4PreflightCalibrationSpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
                return raw == "trim cal done\t" ? ReviewedLiteral(raw) : null;
            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Arming denied: calibrating\t" when tag >= 0x010f00:
                case "Arming denied: Resolve system health failures first\t" when tag >= 0x010f00:
                case "Arming denied: throttle above center\t" when tag < 0x011200:
                case "Arming denied: high throttle\t" when tag < 0x011200:
                case "Arming denied: switch to manual mode first\t" when tag < 0x011200:
                case "Arming denied: throttle not in safe position\t" when tag == 0x011200:
                case "Disarming denied! Not landed\t" when tag < 0x010f00:
                case "Disarming denied: not landed\t" when tag >= 0x010f00:
                // ManualControl reports this for rotary and VTOL aircraft.
                case "Yaw Airmode requires disabling the stick arm gesture\t" when vehicle != MAVLink.MAV_TYPE.FIXED_WING:
                case "Arm stick gesture disabled if arm switch in use\t":
                case "ESC calibration denied! Press safety button first\t":
                case "Preflight Fail: ESC telemetry missing":
                case "Preflight Fail: Flight termination active":
                case "Preflight Fail: Flying with USB is not safe":
                case "Preflight Fail: Home position required":
                case "Preflight Fail: Press safety button first":
                case "Preflight Fail: Global position required" when tag < 0x011000:
                case "Preflight Fail: Global position estimate required" when tag >= 0x011000:
                case "Preflight Fail: Avoidance system not ready" when tag < 0x011000:
                case "Preflight Fail: UAVCAN firmware update in progress" when tag == 0x011200:
                // Only VTOL can report a transition or the wrong VTOL configuration.
                case "Preflight Fail: Vehicle is in transition state"
                    when vehicle != MAVLink.MAV_TYPE.FIXED_WING && !IsPx4RotarySpeechVehicle(vehicle):
                case "Preflight Fail: Vehicle is not in multicopter mode"
                    when vehicle != MAVLink.MAV_TYPE.FIXED_WING && !IsPx4RotarySpeechVehicle(vehicle):
                case "Preflight Fail: Vehicle is in safety configuration" when tag >= 0x010f00:
                case "TRIM: PARAM SET FAIL\t":
                case "no inputs, aborting\t":
                case "ERROR: cannot open calibration storage":
                case "calibration save failed":
                case "[cal] calibration failed: calibration save failed":
                    return ReviewedLiteral(raw);
            }

            if (raw.StartsWith("Unsupported ARM_DISARM param: ", StringComparison.Ordinal))
                return HistoricalPx4FormattedText(tag, raw, severity)?.Invoke();

            var command = Px4CalibrationCommandDenied.Match(raw);
            return command.Success ? ReviewedNumericFormat("command denied during calibration: {0}\t", command)?.Invoke() : null;
        }

        private static bool HasPx4SpeechChunkProof(MAVLink.mavlink_statustext_t text, string raw)
        {
            // Chunk offsets count UTF-8 bytes, including the compass angle's degree sign.
            int remaining = StrictUtf8.GetByteCount(raw) - text.chunk_seq * SpeechStatusTextAssembler.ChunkSize;
            if (remaining < 0 || text.text == null || (text.id == 0 && text.chunk_seq != 0))
                return false;

            int end = Array.IndexOf(text.text, (byte)0);
            if (remaining >= SpeechStatusTextAssembler.ChunkSize)
                return text.id != 0 && end == -1;

            return end == remaining && Array.FindIndex(text.text, end + 1, value => value != 0) == -1;
        }

        // Commander PowerChecks uses "instead of" before 1.17. CpuResourceChecks
        // adds RAM to the severity-CRITICAL telemetry at 1.16.
        private static string Px4PowerResourceSpeechText(uint tag, string raw, byte severity)
        {
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            var loadFormat = tag < 0x011000 ? Px4LoadFormat.CpuOnly : Px4LoadFormat.CpuAndRam;
            var load = HistoricalPx4LoadText(loadFormat, raw);
            if (load != null)
                return load();

            if (tag < 0x011100)
                return HistoricalPx4ElectricalText(Px4ElectricalFormat.ModernPowerChecks, raw)?.Invoke();

            if (raw == "Preflight Fail: Power module not connected" || raw == "Preflight Fail: system power unavailable")
                return ReviewedLiteral(raw);

            var voltage = Px4AvionicsPowerLow.Pattern.Match(raw);
            if (voltage.Success)
                return ReviewedNumericFormat(Px4AvionicsPowerLow.Key, voltage)?.Invoke();
            voltage = Px4AvionicsPowerHigh.Pattern.Match(raw);
            if (voltage.Success)
                return ReviewedNumericFormat(Px4AvionicsPowerHigh.Key, voltage)?.Invoke();

            var redundancy = Px4ModernPowerRedundancy.Match(raw);
            if (!redundancy.Success ||
                int.Parse(redundancy.Groups[1].Value, CultureInfo.InvariantCulture) >=
                int.Parse(redundancy.Groups[2].Value, CultureInfo.InvariantCulture))
                return null;
            return ReviewedNumericFormat(Px4PowerRedundancyKey, redundancy)?.Invoke();
        }

        private static string Px4StorageSpeechText(uint tag, string raw, byte severity)
        {
            if (severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL)
                return null;

            var crashNotice = tag < 0x010f00 ? Px4LongCrashDumpsOnSdCard : Px4CrashDumpsOnSdCard;
            if (raw == Px4MissingFmuSdCard || raw == crashNotice)
                return ReviewedLiteral(raw);

            if (tag == 0x011200)
            {
                // The 1.18 logger reports only below 1 MiB, using integer division.
                return raw == Px4WatchdogDumpsOnSdCard || raw == "[logger] Storage full: 0 MiB free\t"
                    ? ReviewedLiteral(raw) : null;
            }

            var storage = Px4LoggerStorage.Match(raw);
            return storage.Success ? ReviewedFormat(Px4LoggerStorageKey, storage.Groups[1].Value)() : null;
        }

        // Commander BatteryChecks in the pinned 1.14.0–1.18.0 tags. 1.16.1-rc2
        // shares the checked 1.16.1 source. BatteryStatus reduces the instance count at 1.17.
        private static string Px4BatterySpeechText(uint tag, string raw, byte severity)
        {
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
