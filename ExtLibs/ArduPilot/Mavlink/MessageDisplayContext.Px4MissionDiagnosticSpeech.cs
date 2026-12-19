using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private const string Px4MissionNoHomeKey = "Mission rejected: No home pos, WP {0} uses rel alt\t";
        private const string Px4MissionUnsupportedCommandKey = "Mission rejected: item {0}: unsupported cmd: {1}\t";
        private const string Px4MissionFirstWaypointFarKey =
            "First waypoint far away from home: {0}m. Correct mission loaded?\t";

        private static readonly Regex Px4MissionFirstWaypointTooFar = ExactHistoricalFormat(
            @"First waypoint too far away: (" + UnsignedInt + @")m, (" + UnsignedInt + @") max\t");
        private static readonly Regex Px4MissionGlideSlope = ExactHistoricalFormat(
            @"Mission rejected: the landing glide slope is steeper than the vehicle setting of ((?:0|[1-9][0-9]{0,2}))\.([0-9]) degrees\.\t");
        private static readonly Regex Px4MissionGlideSlopeCorrection = ExactHistoricalFormat(
            @"Reduce the glide slope, lower the entrance altitude (" + UnsignedInt +
            @") meters, or increase the landing approach distance (" + UnsignedInt + @") meters\.\t");

        private const string Px4MissionStorageReadWithBytesKey =
            "Mission storage: Unable to read from storage, type: {0} bytes read: {1}\t";
        private static readonly Regex Px4MissionStorageReadWithBytes = ExactHistoricalFormat(
            @"Mission storage: Unable to read from storage, type: ([0-2]) bytes read: ((?:0|-?[1-9][0-9]{0,4}))\t");

        private static string Px4MissionTransferSpeechText(uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
                return raw == "Mission download request ignored, already active\t" ? ReviewedLiteral(raw) : null;
            if (severity != Px4SpeechCritical)
                return null;

            // The mission manager sends these at CRITICAL even when its matching Event is ERROR.
            switch (raw)
            {
                case Px4MissionStorageWriteFailed:
                case Px4MicroSdWriteFailed:
                case "Received unknown mission type, abort.\t":
                case "ERROR: Waypoint index exceeds list capacity\t":
                case "ERROR: wp index out of bounds\t":
                case "REJ. WP CMD: partner id mismatch\t":
                case "WPM: WP CURR CMD: Not in list\t":
                case "WPM: IGN WP CURR CMD: Busy\t":
                case "WPM: REJ. CMD: Req. WP was unexpected\t":
                case "WPM: REJ. CMD: Busy\t":
                case "WPM: REJ. CMD: partner id mismatch\t":
                case "WPM: IGN MISSION_COUNT: Busy\t":
                case "IGN MISSION_ITEM: No transfer\t":
                case "IGN MISSION_ITEM: Busy\t":
                case "IGN MISSION_ITEM: Invalid item\t":
                case "WPM: IGN CLEAR CMD: Busy\t":
                case "WPM: WP CURR CMD: Error setting ID\t" when tag < 0x010f00:
                case "Operation timeout\t" when tag < 0x011200:
                case "REJ. MIS ITEM: partner id mismatch\t" when tag >= 0x011000:
                case "Mission sync timeout\t" when tag == 0x011200:
                    return ReviewedLiteral(raw);
            }

            if (tag >= 0x010f00)
            {
                var read = Px4MissionStorageReadFailed.Pattern.Match(raw);
                return read.Success ? ReviewedNumericFormat(Px4MissionStorageReadFailed.Key, read)?.Invoke() : null;
            }

            var readWithBytes = Px4MissionStorageReadWithBytes.Match(raw);
            return readWithBytes.Success && short.TryParse(readWithBytes.Groups[2].Value,
                       NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _)
                ? ReviewedNumericFormat(Px4MissionStorageReadWithBytesKey, readWithBytes)?.Invoke() : null;
        }

        private static string Px4MissionDiagnosticSpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
                return raw == "Not yet ready for mission, no position lock.\t" ? ReviewedLiteral(raw) : null;
            if (severity != Px4SpeechCritical)
                return null;

            // The common health gate has already checked the supported airframe.
            bool fixedWing = vehicle == MAVLink.MAV_TYPE.FIXED_WING;
            bool vtol = !fixedWing && !IsPx4RotarySpeechVehicle(vehicle);

            switch (raw)
            {
                case "Mission rejected: Add Landing item or remove Takeoff.\t":
                case "Mission rejected: Add Takeoff item or remove Landing.\t":
                case "Mission rejected: Landing waypoint/pattern required.\t":
                case "Mission rejected: Takeoff waypoint required.\t":
                case "Mission rejected: Takeoff or Landing item missing.\t":
                case "Mission rejected: Takeoff altitude below home altitude!\t":
                case "Mission rejected: starts with landing\t":
                case "Invalid mission state.\t":
                case "No valid mission available, refusing takeoff\t":
                case "No valid mission available, loitering\t":
                case "DO JUMP waypoint could not be written.\t":
                case "Waypoint could not be read.\t":
                case "Mission start denied! No valid mission\t":
                case "Mission item could not be set.\t" when tag >= 0x010f00:
                case "Could not set mission closest to position.\t" when tag >= 0x010f00:
                case "Mission could not reset jump count.\t" when tag >= 0x010f00:
                case "Mission rejected: Landing waypoint/pattern required." when tag >= 0x010f00:
                case "Mission rejected: Mission contains VTOL items but vehicle is not a VTOL\t"
                    when tag >= 0x010f00 && !vtol:
                    return ReviewedLiteral(raw);
                case "Mission rejected: takeoff not first waypoint item\t":
                    return ReviewedLiteral("Mission rejected: takeoff is not the first waypoint item");
                case "Mission rejected: starts with land waypoint.\t" when fixedWing || vtol:
                    return ReviewedLiteral("Mission rejected: starts with landing\t");
                case "Mission rejected: land start item before RTL item not possible.\t" when fixedWing || vtol:
                    return ReviewedLiteral("Mission rejected: land start item before RTL item is not possible");
                case "Mission rejected: more than one land start.\t" when fixedWing || vtol:
                    return ReviewedLiteral("Mission rejected: more than one land start commands");
                case "Mission rejected: invalid land start.\t" when fixedWing || vtol:
                    return ReviewedLiteral("Mission rejected: invalid land start");
                case "Mission rejected: unsupported landing approach entrance waypoint type. Only ORBIT_TO_ALT or WAYPOINT allowed.\t"
                    when fixedWing:
                    return ReviewedLiteral("Mission rejected: unsupported landing approach entrance waypoint type. Only ORBIT_TO_ALT or WAYPOINT allowed");
                case "Mission rejected: the approach waypoint must be above the landing point.\t" when fixedWing:
                    return ReviewedLiteral("Mission rejected: the approach waypoint must be above the landing point");
                case "Distance between waypoint and gate too close: 0 meters\t":
                    return ReviewedFormat("Distance between waypoint and gate too close: {0} meters\t", "0")();
            }

            return Px4MissionDiagnosticNumberedSpeech(raw, tag, fixedWing);
        }

        private static string Px4MissionDiagnosticNumberedSpeech(string raw, uint tag, bool fixedWing)
        {
            if (raw.StartsWith("Mission rejected: No home pos, WP ", StringComparison.Ordinal))
            {
                var entry = Array.Find(NumericText, rule => rule.Key == Px4MissionNoHomeKey);
                var match = entry.Pattern.Match(raw);
                return match.Success &&
                       ushort.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _)
                    ? ReviewedNumericFormat(entry.Key, match)?.Invoke() : null;
            }

            if (raw.StartsWith("Mission rejected: item ", StringComparison.Ordinal))
            {
                var entry = Array.Find(NumericText, rule => rule.Key == Px4MissionUnsupportedCommandKey);
                var match = entry.Pattern.Match(raw);
                return match.Success && match.Groups[1].Value != "0" &&
                       ushort.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _) &&
                       ushort.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _)
                    ? ReviewedNumericFormat(entry.Key, match)?.Invoke() : null;
            }

            if (tag < 0x011000)
            {
                var distance = Px4MissionFirstWaypointTooFar.Match(raw);
                if (distance.Success &&
                    int.TryParse(distance.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _) &&
                    int.TryParse(distance.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    return ReviewedNumericFormat("First waypoint too far away: {0} m (maximum: {1} m)", distance)?.Invoke();
            }
            else if (raw.StartsWith("First waypoint far away from home: ", StringComparison.Ordinal))
            {
                var entry = Array.Find(NumericText, rule => rule.Key == Px4MissionFirstWaypointFarKey);
                var distance = entry.Pattern.Match(raw);
                return distance.Success ? ReviewedNumericFormat(entry.Key, distance)?.Invoke() : null;
            }

            if (!fixedWing)
                return null;

            var slope = Px4MissionGlideSlope.Match(raw);
            if (slope.Success && byte.TryParse(slope.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                return ReviewedNumericFormat(
                    "Mission rejected: the landing glide slope is steeper than the vehicle setting of {0}.{1} degrees", slope)?.Invoke();

            var correction = Px4MissionGlideSlopeCorrection.Match(raw);
            return correction.Success &&
                   int.TryParse(correction.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _) &&
                   int.TryParse(correction.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out _)
                ? ReviewedNumericFormat(
                    "Reduce the glide slope, lower the entrance altitude {0} meters, or increase the landing approach distance {1} meters",
                    correction)?.Invoke() : null;
        }
    }
}
