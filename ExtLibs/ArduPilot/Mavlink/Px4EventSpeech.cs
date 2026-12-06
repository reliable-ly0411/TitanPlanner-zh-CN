using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;
using static MAVLink;

namespace MissionPlanner
{
    // These alerts have no matching STATUSTEXT from the same sender branch.
    // Only the independently verified live catalogs are eligible for speech.
    internal static partial class Px4EventSpeech
    {
        private const uint Release115 = 0x010f00ff;
        private const uint Release116 = 0x011000ff;
        private const uint Release117 = 0x011100ff;
        private const uint Release118 = 0x011200ff;
        private const int Error = 1 << (int)MAV_SEVERITY.ERROR;
        private const int Warning = 1 << (int)MAV_SEVERITY.WARNING;
        private const string WindSpeed = @"((?:0|[1-9][0-9]*)\.[0-9])";

        private static readonly Dictionary<uint, (uint Release, string Group, string Name, string Key, Regex Pattern, int Levels)>
            Reviews = new Dictionary<uint, (uint, string, string, string, Regex, int)>
        {
            [0x01a9c4ac] = (Release116, "health", "check_optical_flow_sensor_invalid",
                "No valid data from optical flow sensor", null, Error),
            [0x01862ac0] = (Release116, "health", "check_optical_sensor_missing",
                "Optical flow sensor missing", null, Error),
            [0x016a3dd7] = (Release116, "health", "check_power_oc_hipower",
                "Overcurrent detected for the hipower 5V supply", null, Error),
            [0x0156f62b] = (Release116, "health", "check_power_oc_periph",
                "Overcurrent detected for the peripheral 5V supply", null, Error),
            [0x0122016a] = (Release115, "arming_check", "check_battery_rem_flight_time_low",
                "Remaining flight time low", null, Error),
            [0x01aeef7e] = (Release118, "arming_check", "check_modes_offboard_signal_lost",
                "No offboard signal", null, Error),
            [0x01c1f936] = (Release118, "arming_check", "check_modes_offboard_no_local_velocity",
                "Offboard requires local velocity", null, Error),
            [0x01d0b9a6] = (Release118, "arming_check", "check_modes_offboard_no_local_position",
                "Offboard requires local position", null, Error),
            [0x01f832bb] = (Release118, "arming_check", "check_modes_offboard_no_attitude",
                "Offboard requires attitude estimate", null, Error),
            [0x01113359] = (Release118, "health", "check_gnss_receiver_no_fix",
                "GPS {0} lost fix", new Regex(@"\AGPS ([01]) lost fix\z", RegexOptions.CultureInvariant), Error | Warning),
            [0x01163c09] = (Release118, "health", "check_gps_position_divergence",
                "GPS receivers disagree by {0}m",
                new Regex(@"\AGPS receivers disagree by ((?:0|[1-9][0-9]*)\.[0-9])m\z", RegexOptions.CultureInvariant), Error | Warning),
            [0x013e82f1] = (Release118, "health", "check_gnss_receiver_offline",
                "GPS {0} offline", new Regex(@"\AGPS ([01]) offline\z", RegexOptions.CultureInvariant), Error | Warning),
            [0x015761f0] = (Release115, "default", "check_high_wind_warning",
                "High wind speed detected ({0} m/s), landing advised",
                new Regex(@"\AHigh wind speed detected \(" + WindSpeed + @" m/s\), landing advised\z",
                    RegexOptions.CultureInvariant), Warning),
            [0x01ae2860] = (Release115, "arming_check", "check_wind_too_high",
                "Wind speed is above limit ({0} m/s)",
                new Regex(@"\AWind speed is above limit \(" + WindSpeed + @" m/s\)\z",
                    RegexOptions.CultureInvariant), Warning),
            [0x01ee6942] = (Release115, "default", "check_above_wind_limits_warning",
                "Wind speed above limit ({0} m/s), landing advised",
                new Regex(@"\AWind speed above limit \(" + WindSpeed + @" m/s\), landing advised\z",
                    RegexOptions.CultureInvariant), Warning),
        };

        internal static string Translate((uint release, string hash)? firmware, Px4EventCatalog catalog,
            mavlink_event_t item)
        {
            if (!firmware.HasValue || catalog == null || !Reviews.TryGetValue(item.id, out var review))
                return null;

            var (release, hash) = firmware.Value;
            if (release < review.Release)
                return null;

            bool catalogReviewed = release < Release117
                ? IsReviewedEarlierCatalog(release, hash, catalog)
                : IsReviewedCatalog(release, hash, catalog);
            if (!catalogReviewed)
                return null;

            var level = item.log_levels & 0x0f;
            if ((review.Levels & (1 << level)) == 0)
                return null;

            var entry = catalog.Format(item.id, item.arguments);
            if (entry.group != review.Group || entry.name != review.Name)
                return null;

            if (review.Pattern == null)
                return entry.message == review.Key ? ReviewedTranslation(review.Key) : null;

            var match = review.Pattern.Match(entry.message);
            var translation = match.Success ? ReviewedTranslation(review.Key) : null;
            return translation == null ? null : string.Format(CultureInfo.InvariantCulture, translation, match.Groups[1].Value);
        }

        private static bool IsReviewedCatalog(uint release, string hash, Px4EventCatalog catalog)
        {
            var catalogIdentity = (catalog.GeneralCrc, catalog.Type4Crc);
            switch (release)
            {
                case Release117:
                    return hash == "00-00-00-C4-D1-2A-F1-D6" && ReviewedCatalogs117.Contains(catalogIdentity);
                case Release118:
                    return hash == "00-00-00-D6-F1-DD-5A-93" && ReviewedCatalogs118.Contains(catalogIdentity);
                default:
                    return false;
            }
        }

        private static string ReviewedTranslation(string key)
        {
            var translation = UiText.Translate(key);
            return translation == key ? null : translation;
        }
    }
}
