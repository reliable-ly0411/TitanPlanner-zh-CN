using System;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        // Non-release wire identities from flight recordings. Never alias a release
        // number: no other live, assembled or historical rule inherits these pins.
        private const int Px4Dev165Plane = -1;
        private const int Px4Dev165Vtol = -2;
        private const int Px4Rc190Plane = -3;
        private const int Px4Dev123Quad = -4;

        private static int RecordedPx4Build(MAVLink.mavlink_autopilot_version_t ver)
        {
            var hash = ver.flight_custom_version;
            if (ver.board_version != ver.product_id) return 0;
            if (ver.vendor_id == 9900 && ver.flight_sw_version == 0x01060500)
            {
                if (ver.product_id == 18 && FullBinaryFingerprint(hash, 0x7d, 0x4d, 0xb3, 0x77, 0xa0, 0x16, 0x80, 0xd6))
                    return Px4Dev165Plane;
                if (ver.product_id == 17 && FullBinaryFingerprint(hash, 0x59, 0x1c, 0x5c, 0x9c, 0x30, 0xbd, 0x58, 0x0a))
                    return Px4Dev165Vtol;
            }
            if (ver.vendor_id == 9900 && ver.product_id == 17 && ver.flight_sw_version == 0x010900c0 &&
                FullBinaryFingerprint(hash, 0, 0, 0, 0x8e, 0xce, 0x9e, 0x31, 0xfa))
                return Px4Rc190Plane;
            if (ver.vendor_id == 12643 && ver.product_id == 76 && ver.flight_sw_version == 0x010c0300 &&
                FullBinaryFingerprint(hash, 0, 0, 0, 0x66, 0xda, 0x18, 0x89, 0x2e))
                return Px4Dev123Quad;
            return 0;
        }

        private static bool IsRecordedPx4(int version) =>
            version == Px4Dev165Plane || version == Px4Dev165Vtol ||
            version == Px4Rc190Plane || version == Px4Dev123Quad;

        private static bool RecordedPx4Source(State state)
        {
            if (state.Heartbeat != Family.Px4 || state.Px4VehicleConflict || state.Conflict) return false;
            switch (state.Version)
            {
                case Px4Dev165Plane:
                case Px4Rc190Plane: return state.HeartbeatType == (byte)MAVLink.MAV_TYPE.FIXED_WING;
                case Px4Dev165Vtol: return state.HeartbeatType == (byte)MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR;
                case Px4Dev123Quad: return state.HeartbeatType == (byte)MAVLink.MAV_TYPE.QUADROTOR;
                default: return false;
            }
        }

        private static readonly Regex RecordedManualRecovery =
            ExactHistoricalFormat(@"Manual control regained after (" + UnsignedLong + @")ms");

        private static Func<string> RecordedPx4Translation(State state, string raw, byte severity)
        {
            if (!RecordedPx4Source(state) || raw == null) return null;
            var render = RecordedPx4Text(state.Version, raw, severity);
            if (render == null) return null;
            return () => RecordedPx4Source(state) ? render() : null;
        }

        private static Func<string> RecordedPx4Text(int build, string raw, byte severity)
        {
            const byte info = (byte)MAVLink.MAV_SEVERITY.INFO;
            const byte critical = (byte)MAVLink.MAV_SEVERITY.CRITICAL;
            const byte emergency = (byte)MAVLink.MAV_SEVERITY.EMERGENCY;
            if (severity == info && raw == "Takeoff detected") return () => ReviewedLiteral(raw);
            if (severity == info && raw == "Landing detected" &&
                (build == Px4Dev165Vtol || build == Px4Dev123Quad)) return () => ReviewedLiteral(raw);

            // Keys containing a tab are resource aliases only. Never trim or alter the wire text.
            switch (build)
            {
                case Px4Dev165Plane:
                    if (severity == info && raw == "ARMED by arm/disarm component command")
                        return () => ReviewedLiteral(raw);
                    if (severity == info && raw == "Executing mission.")
                        return () => ReviewedLiteral("Executing Mission");
                    if (severity != critical) return null;
                    var offset = Px4LandingOffset.Match(raw);
                    if (offset.Success)
                        return ReviewedNumericFormat("Move down {0}m or move further away by {1}m.", offset);
                    switch (raw)
                    {
                        case "Planned mission fails check. Please upload again.":
                        case "Mission rejected: adjust landing approach.":
                        case "Launch detection running":
                        case "Warning: Primary compass not found":
                        case "PREFLIGHT FAIL: AIRSPEED SENSOR MISSING":
                        case "PREFLIGHT FAIL: GPS RECEIVER MISSING":
                            return () => ReviewedLiteral(raw);
                        case "PREFLIGHT FAIL: NO MAG SENSOR #0":
                            return ReviewedFormat("Preflight Fail: Compass Sensor {0} missing", "0");
                    }
                    break;
                case Px4Dev165Vtol:
                    if ((severity == emergency && (raw == "MANUAL KILL SWITCH ENGAGED" || raw == "MANUAL KILL SWITCH OFF")) ||
                        (severity == info && (raw == "Failsafe mode enabled" || raw == "Failsafe mode disabled")) ||
                        (severity == critical && (raw == "NOT ARMING: Press safety switch first!" ||
                            raw == "NOT ARMING: Preflight checks failed" || raw == "Failsafe enabled: no local position")))
                        return () => ReviewedLiteral(raw);
                    break;
                case Px4Rc190Plane:
                    if (severity == critical)
                    {
                        switch (raw)
                        {
                            case "Data link lost":
                            case "Manual control lost": return () => ReviewedLiteral(raw);
                            case "Not enough bandwidth to enable log streaming":
                                return () => ReviewedLiteral(Px4LogStreamBandwidthInsufficient);
                            case "ARMING DENIED: Press safety switch first":
                                return () => ReviewedLiteral("NOT ARMING: Press safety switch first!");
                            case "Not arming: Preflight checks failed":
                                return () => ReviewedLiteral("NOT ARMING: Preflight checks failed");
                        }
                    }
                    if (severity != info) return null;
                    if (raw == "Data link regained") return () => ReviewedLiteral(raw);
                    var recovery = RecordedManualRecovery.Match(raw);
                    if (recovery.Success)
                        return ReviewedFormat("Manual control regained after {0}ms", recovery.Groups[1].Value);
                    break;
                case Px4Dev123Quad:
                    if (severity == critical && raw == "Kill-switch engaged")
                        return () => ReviewedLiteral("Kill-switch engaged\t");
                    if (severity != info) return null;
                    if (raw == "Kill-switch disengaged" || raw == "Armed by external command" || raw == "Disarmed by landing")
                        return () => ReviewedLiteral(raw);
                    var log = Px4LogFilePath.Match(raw + "\t");
                    if (log.Success && !log.Groups["session"].Success)
                        return ReviewedFormat("[logger] {0}", log.Groups["path"].Value);
                    break;
            }
            return null;
        }
    }
}
