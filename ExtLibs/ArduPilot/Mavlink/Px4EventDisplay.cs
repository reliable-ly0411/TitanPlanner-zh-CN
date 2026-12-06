using System;
using System.Collections.Generic;
using System.Globalization;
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
        private const MAV_SEVERITY Critical = MAV_SEVERITY.CRITICAL;
        private const MAV_SEVERITY Error = MAV_SEVERITY.ERROR;
        private const MAV_SEVERITY Warning = MAV_SEVERITY.WARNING;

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
        };

        internal static Func<string> CreateSuffix(uint catalogCrc, uint id, byte severity,
            (string group, string name, string message) entry)
        {
            // The general manifest is tied to its verified Type 4 archive by the catalog loader.
            // These are the reviewed component 1 catalogs from 1.17 FMUv6X/SIH and 1.18 FMUv6X.
            if (catalogCrc != 0x6b2c37c2 && catalogCrc != 0x4aef6b91 && catalogCrc != 0x21903a56)
                return null;

            var level = (MAV_SEVERITY)severity;
            if (!Reviews.TryGetValue(id, out var review) || entry.group != review.Group || entry.name != review.Name ||
                (level != review.Level && level != review.AlternateLevel))
                return null;

            if (review.Pattern == null)
                return entry.message == review.Key ? (Func<string>)(() => Localize(review.Key)) : null;

            var match = review.Pattern.Match(entry.message);
            if (!match.Success)
                return null;
            string argument = match.Groups[1].Value;
            return () =>
            {
                var translation = Localize(review.Key);
                return translation == null ? null : string.Format(CultureInfo.InvariantCulture, translation, argument);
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
