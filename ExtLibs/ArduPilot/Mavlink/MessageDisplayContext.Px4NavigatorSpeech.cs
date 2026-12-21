using System;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private const string Px4MinTakeoffAltitudeKey = "Using minimum takeoff altitude: {0} m\t";
        private const string Px4DefaultTakeoffAltitudeKey = "Using default takeoff altitude: {0} m\t";
        private const string Px4StartReturnAltitudeKey = "RTL: start return at {0} m ({1} m above destination)\t";
        private const string Px4SignedReportedAltitude = @"(-?(?:0|[1-9][0-9]{0,8}))";

        private static readonly Regex Px4MinTakeoffAltitude = ExactHistoricalFormat(
            @"Using minimum takeoff altitude: (-?(?:0|[1-9][0-9]{0,4})\.[0-9]{2}) m\t");

        private static readonly Regex Px4ReturnMissionClimb = ExactHistoricalFormat(
            @"RTL Mission land: climb to " + Px4SignedReportedAltitude + @" m\t");

        private static readonly (Regex Pattern, string Key)[] Px4LegacyReturnNumeric =
        {
            (ExactHistoricalFormat(@"RTL: climb to " + Px4SignedReportedAltitude + @" m \(" +
                Px4SignedReportedAltitude + @" m above destination\)\t"), "RTL: climb to {0} m ({1} m above destination)\t"),
            (ExactHistoricalFormat(@"RTL: descend to " + Px4SignedReportedAltitude + @" m \(" +
                Px4SignedReportedAltitude + @" m above destination\)\t"), "RTL: descend to {0} m ({1} m above destination)\t"),
            (ExactHistoricalFormat(@"RTL: return at " + Px4SignedReportedAltitude + @" m \(" +
                Px4SignedReportedAltitude + @" m above destination\)\t"), "RTL: return at {0} m ({1} m above destination)\t"),
            (ExactHistoricalFormat(@"RTL: loiter ((?:0|[1-9][0-9]{0,5})\.[0-9])s\t"), "RTL: loiter {0}s\t"),
        };

        private static string Px4NavigatorAndEquipmentSpeechText(MAVLink.MAV_TYPE vehicle, uint tag, string raw, byte severity)
        {
            bool earlier = tag < 0x010f00;
            bool rotary = IsPx4RotarySpeechVehicle(vehicle);
            bool vtol = !rotary && vehicle != MAVLink.MAV_TYPE.FIXED_WING;

            if (severity == (byte)MAVLink.MAV_SEVERITY.INFO)
                return Px4NavigatorInfoSpeechText(earlier, vtol, raw);
            if (severity == Px4SpeechWarning)
            {
                return tag == 0x011200 && raw == "Blank storage, parameters reset to default\t"
                    ? ReviewedLiteral(raw) : null;
            }
            if (severity != Px4SpeechCritical)
                return null;

            switch (raw)
            {
                case "Mission cannot be completed\t":
                case "unable to reach heading within timeout\t":
                case "Already higher than takeoff altitude\t":
                case "Mission land item could not be read.\t" when !earlier:
                case "RTL: unsupported MAV_FRAME\t" when tag < 0x011200:
                case "Orbit is outside geofence" when !rotary:
                case "Figure 8 is outside geofence" when !earlier && !rotary:
                case "Preflight Fail: Parachute system missing":
                case "Preflight Fail: Parachute system not ready":
                case "Preflight Fail: Open Drone ID system missing" when !earlier:
                case "Preflight Fail: Open Drone ID system not ready" when !earlier:
                    return ReviewedLiteral(raw);
            }

            return earlier ? Px4MinTakeoffAltitudeSpeech(raw) : null;
        }

        private static string Px4NavigatorInfoSpeechText(bool earlier, bool vtol, string raw)
        {
            switch (raw)
            {
                case "RTL: completed, loitering\t":
                case "RTL: land at destination\t":
                case "RTL HOME activated\t" when earlier:
                case "RTL Mission activated, continue mission\t" when earlier:
                case "RTL Mission activated, fly mission in reverse\t" when earlier:
                case "RTL Mission activated, fly to home\t" when earlier:
                case "RTL to Mission landing, continue landing\t" when earlier:
                case "RTL: landing at home position.\t" when earlier:
                case "RTL: landing at mission landing.\t" when earlier:
                case "RTL: landing at safe landing point.\t" when earlier:
                case "Preflight Fail: VTOL fixed-wing system failure detected\t" when vtol:
                    return ReviewedLiteral(raw);
                case "Transition to hover mode and descend.\t" when vtol:
                    return ReviewedLiteral("Transition to hover mode and descend");
            }

            if (earlier)
            {
                if (raw.StartsWith("Using minimum takeoff altitude: ", StringComparison.Ordinal))
                    return Px4MinTakeoffAltitudeSpeech(raw);

                foreach (var item in Px4LegacyReturnNumeric)
                {
                    var match = item.Pattern.Match(raw);
                    if (match.Success)
                        return ReviewedNumericFormat(item.Key, match)?.Invoke();
                }
                return null;
            }

            if (raw.StartsWith("RTL Mission land: climb to ", StringComparison.Ordinal))
            {
                var climb = Px4ReturnMissionClimb.Match(raw);
                return climb.Success ? ReviewedNumericFormat("RTL Mission land: climb to {0} m\t", climb)?.Invoke() : null;
            }

            foreach (var item in NumericText)
            {
                if (item.Key != Px4DefaultTakeoffAltitudeKey && item.Key != Px4StartReturnAltitudeKey)
                    continue;

                var match = item.Pattern.Match(raw);
                if (match.Success)
                    return ReviewedNumericFormat(item.Key, match)?.Invoke();
            }
            return null;
        }

        private static string Px4MinTakeoffAltitudeSpeech(string raw)
        {
            var altitude = Px4MinTakeoffAltitude.Match(raw);
            return altitude.Success ? ReviewedNumericFormat(Px4MinTakeoffAltitudeKey, altitude)?.Invoke() : null;
        }
    }
}
