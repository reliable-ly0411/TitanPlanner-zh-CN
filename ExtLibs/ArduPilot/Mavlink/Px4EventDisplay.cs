using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;
using static MAVLink;

namespace MissionPlanner
{
    // A display review does not grant speech eligibility. The event catalog owns
    // the original English text and argument decoding.
    internal static class Px4EventDisplay
    {
        private const string DefaultGroup = "default";
        private const string Arming = "arming_check";
        private const string Health = "health";
        private const MAV_SEVERITY Emergency = MAV_SEVERITY.EMERGENCY;
        private const MAV_SEVERITY Alert = MAV_SEVERITY.ALERT;
        private const MAV_SEVERITY Critical = MAV_SEVERITY.CRITICAL;
        private const MAV_SEVERITY Error = MAV_SEVERITY.ERROR;
        private const MAV_SEVERITY Warning = MAV_SEVERITY.WARNING;
        private const MAV_SEVERITY Info = MAV_SEVERITY.INFO;
        private const uint Catalog118 = 0x21903a56;

        private static readonly Dictionary<uint, (string Group, string Name, MAV_SEVERITY Level,
            MAV_SEVERITY? AlternateLevel, string Key, Regex Pattern)> Reviews =
            new Dictionary<uint, (string, string, MAV_SEVERITY, MAV_SEVERITY?, string, Regex)>
        {
            [0x01a9c4ac] = (Health, "check_optical_flow_sensor_invalid", Error, null,
                "No valid data from optical flow sensor", null),
            [0x01862ac0] = (Health, "check_optical_sensor_missing", Error, null,
                "Optical flow sensor missing", null),
            [0x01aeef7e] = (Arming, "check_modes_offboard_signal_lost", Error, null,
                "No offboard signal", null),
            [0x01c1f936] = (Arming, "check_modes_offboard_no_local_velocity", Error, null,
                "Offboard requires local velocity", null),
            [0x01d0b9a6] = (Arming, "check_modes_offboard_no_local_position", Error, null,
                "Offboard requires local position", null),
            [0x01f832bb] = (Arming, "check_modes_offboard_no_attitude", Error, null,
                "Offboard requires attitude estimate", null),
            [0x01113359] = (Health, "check_gnss_receiver_no_fix", Error, Warning,
                "GPS {0} lost fix", Exact(@"GPS ([01]) lost fix")),
            [0x01163c09] = (Health, "check_gps_position_divergence", Error, Warning,
                "GPS receivers disagree by {0}m", Exact(@"GPS receivers disagree by ((?:0|[1-9][0-9]*)\.[0-9])m")),
            [0x013e82f1] = (Health, "check_gnss_receiver_offline", Error, Warning,
                "GPS {0} offline", Exact(@"GPS ([01]) offline")),
            [0x0199441c] = (DefaultGroup, "commander_load_param_failed", Critical, null,
                "Error loading settings", null),
            [0x014d4507] = (DefaultGroup, "commander_save_param_failed", Critical, null,
                "Error saving settings", null),
            [0x01b93f8a] = (DefaultGroup, "ekf2_mag_type_invalid", Warning, null,
                "EKF2_MAG_TYPE invalid, resetting to default", null),
            [0x01c09747] = (DefaultGroup, "commander_remote_id_lost", Critical, null,
                "Remote ID system lost", null),
            [0x01ee1647] = (DefaultGroup, "commander_low_bat_shutdown", Emergency, null,
                "Dangerously low battery! Shutting system down", null),
            [0x0117f109] = (DefaultGroup, "mavlink_param_rc_chan_out_of_bounds", Warning, null,
                "parameter_rc_channel_index out of bounds", null),
            [0x012f2f05] = (DefaultGroup, "commander_unsupported_auto_mode", Error, null,
                "Unsupported auto mode", null),
            [0x01cb9e5a] = (Health, "check_battery_unhealthy", Error, null,
                "Battery unhealthy", null),
            [0x019d71c2] = (Health, "check_battery_missing", Error, null,
                "Battery {0} missing", Exact(@"Battery ([1-3]) missing")),
            [0x01864541] = (Health, "check_battery_disconnected", Emergency, null,
                "Battery {0} disconnected", Exact(@"Battery ([1-3]) disconnected")),
            [0x014d0da4] = (Arming, "check_battery_low", Critical, null,
                "Low battery", null),
            [0x0128180b] = (Arming, "check_battery_critical", Critical, null,
                "Critical battery", null),
            [0x01ad1b07] = (Arming, "check_battery_emergency", Emergency, null,
                "Emergency battery level", null),
            [0x0122016a] = (Arming, "check_battery_rem_flight_time_low", Error, null,
                "Remaining flight time low", null),
            [0x0178abed] = (Health, "check_avionics_power_missing", Error, null,
                "Power module not connected", null),
            [0x016e167a] = (Health, "check_missing_system_power", Error, null,
                "System power unavailable", null),
            [0x01220668] = (Arming, "check_avionics_power_redundancy", Error, null,
                "Power redundancy not met", null),
            [0x01197cdf] = (Health, "check_avionics_power_low", Error, null,
                "Avionics Power low: {0} Volt", Exact(@"Avionics Power low: (-?(?:0|[1-9][0-9]*)\.[0-9]{2}) Volt")),
            [0x01e94df3] = (Health, "check_avionics_power_high", Error, null,
                "Avionics Power high: {0} Volt", Exact(@"Avionics Power high: (-?(?:0|[1-9][0-9]*)\.[0-9]{2}) Volt")),
            [0x016a3dd7] = (Health, "check_power_oc_hipower", Error, null,
                "Overcurrent detected for the hipower 5V supply", null),
            [0x0156f62b] = (Health, "check_power_oc_periph", Error, null,
                "Overcurrent detected for the peripheral 5V supply", null),
            [0x018d6685] = (Health, "check_missing_cpuload", Error, null,
                "No CPU and RAM load information", null),
            [0x0110288c] = (Health, "check_cpuload_too_high", Error, null,
                "CPU load too high: {0}%", Exact(@"CPU load too high: ((?:[0-9]|[1-9][0-9])\.[0-9]|100\.0)%")),
            [0x01dc0dea] = (Health, "check_ram_usage_too_high", Error, null,
                "RAM usage too high: {0}%", Exact(@"RAM usage too high: ((?:[0-9]|[1-9][0-9])\.[0-9]|100\.0)%")),
            [0x01a7ca6d] = (Arming, "check_missing_fmu_sdcard", Error, null,
                "Missing FMU SD Card", null),
            [0x0143df5b] = (Health, "check_hardfault_present", Error, null,
                "Crash dumps present on SD card", null),
            [0x018f954d] = (Health, "check_task_watchdog_present", Error, null,
                "Task watchdog dumps present on SD card", null),

            // Commander sensor, estimator and navigation-state checks in the reviewed catalogs.
            [0x017d8bff] = (Health, "check_accel_missing", Error, null,
                "Accelerometer sensor {0} missing", Exact(@"Accelerometer sensor ([0-3]) missing")),
            [0x01f7a68f] = (Health, "check_accel_no_data", Error, null,
                "No valid data from Accelerometer {0}", Exact(@"No valid data from Accelerometer ([0-3])")),
            [0x015314f8] = (Arming, "check_accel_not_calibrated", Error, null,
                "Accelerometer {0} uncalibrated", Exact(@"Accelerometer ([0-3]) uncalibrated")),
            [0x014dc0a9] = (Health, "check_baro_missing", Error, null,
                "Barometer {0} missing", Exact(@"Barometer ([0-3]) missing")),
            [0x0130a9ed] = (Health, "check_baro_no_data", Error, null,
                "No valid data from barometer {0}", Exact(@"No valid data from barometer ([0-3])")),
            [0x01826186] = (Health, "check_distance_sensor_invalid", Error, null,
                "No valid data from distance sensor {0}", Exact(@"No valid data from distance sensor ([0-9])")),
            [0x01d9009d] = (Health, "check_distance_sensor_missing", Error, null,
                "Distance sensor {0} missing", Exact(@"Distance sensor ([0-9]) missing")),
            [0x019810fb] = (Arming, "check_estimator_gnss_fault", Critical, null,
                "GNSS heading not reliable", null),
            [0x01e95843] = (DefaultGroup, "check_estimator_gnss_fusion_started", Info, null,
                "GNSS data fusion started", null),
            [0x01e04aa7] = (DefaultGroup, "check_estimator_gnss_fusion_stopped", Error, Info,
                "GNSS data fusion stopped", null),
            [0x0195f7e5] = (DefaultGroup, "check_estimator_gnss_warning_jamming", Alert, null,
                "GNSS signal jammed", null),
            [0x018c1577] = (DefaultGroup, "check_estimator_gnss_warning_spoofing", Alert, null,
                "GNSS signal spoofed", null),
            [0x01bcbe91] = (Arming, "check_estimator_gps_fix_too_low", Error, Warning,
                "GPS fix too low", null),
            [0x011fdcb7] = (Arming, "check_estimator_gps_generic", Error, Warning,
                "Poor GPS Quality", null),
            [0x01573ccc] = (Arming, "check_estimator_gps_hor_pos_drift_too_high", Error, Warning,
                "GPS Horizontal Position Drift too high", null),
            [0x011002bc] = (Arming, "check_estimator_gps_hor_pos_err_too_high", Error, Warning,
                "GPS Horizontal Position Error too high", null),
            [0x014bea7b] = (Arming, "check_estimator_gps_hor_speed_drift_too_high", Error, Warning,
                "GPS Horizontal Speed Drift too high", null),
            [0x01e4cff8] = (Arming, "check_estimator_gps_jammed", Error, Warning,
                "GPS signal jammed", null),
            [0x01c30301] = (Arming, "check_estimator_gps_jamming_critical", Critical, null,
                "GPS jamming detected", null),
            [0x01929c22] = (Arming, "check_estimator_gps_not_fusing", Error, Warning,
                "Estimator not using GPS", null),
            [0x01c7ce3a] = (Arming, "check_estimator_gps_num_sats_too_low", Error, Warning,
                "Not enough GPS Satellites", null),
            [0x019b9fc1] = (Arming, "check_estimator_gps_pdop_too_high", Error, Warning,
                "GPS PDOP too high", null),
            [0x01a2f18f] = (Arming, "check_estimator_gps_speed_acc_too_low", Error, Warning,
                "GPS Speed Accuracy too low", null),
            [0x0184f6d6] = (Arming, "check_estimator_gps_spoofed", Error, Warning,
                "GPS signal spoofed", null),
            [0x01af6fd6] = (Arming, "check_estimator_gps_vert_pos_drift_too_high", Error, Warning,
                "GPS Vertical Position Drift too high", null),
            [0x0107dfde] = (Arming, "check_estimator_gps_vert_pos_err_too_high", Error, Warning,
                "GPS Vertical Position Error too high", null),
            [0x01641231] = (Arming, "check_estimator_gps_vert_speed_drift_too_high", Error, Warning,
                "GPS Vertical Speed Drift too high", null),
            [0x01ccdef5] = (Arming, "check_estimator_heading_no_source", Error, null,
                "No heading reference", null),
            [0x01fdf2ed] = (Arming, "check_estimator_heading_not_stable", Error, null,
                "Heading estimate not stable", null),
            [0x019303ee] = (Arming, "check_estimator_hgt_not_stable", Error, null,
                "Height estimate not stable", null),
            [0x013723bc] = (Arming, "check_estimator_high_accel_bias", Error, null,
                "High Accelerometer Bias", null),
            [0x018e0455] = (Arming, "check_estimator_high_gyro_bias", Error, null,
                "High Gyro Bias", null),
            [0x0193fa1b] = (Arming, "check_estimator_hor_pos_not_stable", Error, null,
                "Horizontal position unstable", null),
            [0x0187d640] = (Arming, "check_estimator_hor_vel_not_stable", Error, null,
                "Horizontal velocity unstable", null),
            [0x01a73d05] = (Arming, "check_estimator_low_position_accuracy", Error, null,
                "Position estimate has low accuracy", null),
            [0x0136fb09] = (Arming, "check_estimator_mag_fault", Critical, null,
                "Stopping compass use", null),
            [0x01efc45f] = (Arming, "check_estimator_mag_interference", Warning, null,
                "Strong magnetic interference", null),
            [0x015c61c2] = (Arming, "check_estimator_missing_data", Info, null,
                "Waiting for estimator to initialize", null),
            [0x010e2ef5] = (DefaultGroup, "check_estimator_position_failure_imminent", Error, null,
                "Estimated position error is approaching the failsafe threshold", null),
            [0x018bf108] = (Arming, "check_estimator_vert_vel_not_stable", Error, null,
                "Vertical velocity unstable", null),
            [0x01367450] = (Health, "check_gyro_missing", Error, null,
                "Gyro sensor {0} missing", Exact(@"Gyro sensor ([0-3]) missing")),
            [0x01af2538] = (Health, "check_gyro_no_data", Error, null,
                "No valid data from Gyro {0}", Exact(@"No valid data from Gyro ([0-3])")),
            [0x01143d71] = (Arming, "check_gyro_not_calibrated", Error, null,
                "Gyro {0} uncalibrated", Exact(@"Gyro ([0-3]) uncalibrated")),
            [0x012eb534] = (Arming, "check_imu_accel_inconsistent", Warning, null,
                "Accel {0} inconsistent", Exact(@"Accel ([0-3]) inconsistent")),
            [0x0125deb1] = (Arming, "check_imu_gyro_inconsistent", Warning, null,
                "Gyro {0} inconsistent", Exact(@"Gyro ([0-3]) inconsistent")),
            [0x0150788c] = (Arming, "check_mag_consistency", Error, null,
                "Compass inconsistent by {0} degrees", Exact(@"Compass inconsistent by ([0-9]|[1-9][0-9]|1[0-7][0-9]|180) degrees")),
            [0x015f7d7c] = (Arming, "check_mag_fault", Error, null,
                "Estimator fault due to Compass {0}", Exact(@"Estimator fault due to Compass ([0-3])")),
            [0x01ead058] = (Health, "check_mag_missing", Error, null,
                "Compass sensor {0} missing", Exact(@"Compass sensor ([0-3]) missing")),
            [0x0161d170] = (Health, "check_mag_no_data", Error, null,
                "No valid data from Compass {0}", Exact(@"No valid data from Compass ([0-3])")),
            [0x01ff12f9] = (Arming, "check_mag_not_calibrated", Error, null,
                "Compass {0} uncalibrated", Exact(@"Compass ([0-3]) uncalibrated")),
            [0x015aafc1] = (Arming, "check_mag_sys_has_mag_missing", Error, null,
                "Found {0} compass (required: {1})", Exact(@"Found (?![1-3] compass \(required: 1\)|[23] compass \(required: 2\)|3 compass \(required: 3\))([0-3]) compass \(required: ([1-4])\)")),
            [0x01932569] = (Arming, "check_modes_angular_velocity", Critical, null,
                "Angular velocity not valid", null),
            [0x019f748f] = (Arming, "check_modes_attitude", Critical, null,
                "No valid attitude estimate", null),
            [0x01013630] = (Arming, "check_modes_home_position", Info, null,
                "Home position not set", null),
            [0x01c1a1ec] = (Arming, "check_modes_local_alt", Critical, null,
                "Navigation error: No valid altitude estimate", null),
        };

        // These senders kept their event IDs while changing their 1.18 wording or external level.
        private static readonly Dictionary<uint, (MAV_SEVERITY Level, string Key)> RevisedIn118 =
            new Dictionary<uint, (MAV_SEVERITY, string)>
        {
            [0x01c30301] = (Warning, "GPS jamming detected"),
            [0x01fdf2ed] = (Error, "Heading estimate invalid"),
        };

        internal static Func<string> CreateSuffix(uint catalogCrc, uint id, byte severity,
            (string group, string name, string message) entry)
        {
            // The general manifest is tied to its verified Type 4 archive by the catalog loader.
            // These are the reviewed component 1 catalogs from 1.17 FMUv6X/SIH and 1.18 FMUv6X.
            if (catalogCrc != 0x6b2c37c2 && catalogCrc != 0x4aef6b91 && catalogCrc != Catalog118)
                return null;

            if (!Reviews.TryGetValue(id, out var review) || entry.group != review.Group || entry.name != review.Name)
                return null;

            if (catalogCrc == Catalog118 && RevisedIn118.TryGetValue(id, out var changed))
            {
                review.Level = changed.Level;
                review.Key = changed.Key;
            }

            var level = (MAV_SEVERITY)severity;
            if (level != review.Level && level != review.AlternateLevel)
                return null;

            if (review.Pattern == null)
                return entry.message == review.Key ? (Func<string>)(() => Localize(review.Key)) : null;

            var match = review.Pattern.Match(entry.message);
            if (!match.Success)
                return null;
            var arguments = match.Groups.Cast<Group>().Skip(1).Select(group => (object)group.Value).ToArray();
            return () =>
            {
                var translation = Localize(review.Key);
                return translation == null ? null : string.Format(CultureInfo.InvariantCulture, translation, arguments);
            };
        }

        private static string Localize(string key)
        {
            string localized = UiText.Translate(key);
            return localized == key ? null : localized;
        }

        private static Regex Exact(string pattern)
            => new Regex(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant);
    }
}
