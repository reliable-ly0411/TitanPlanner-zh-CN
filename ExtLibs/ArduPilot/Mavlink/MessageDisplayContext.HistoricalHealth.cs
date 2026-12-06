using System;
using System.Collections.Generic;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        private static readonly Dictionary<(byte Severity, string Raw), uint[]> HistoricalPx4HealthScopes =
            CreateHistoricalPx4HealthScopes();

        private static Dictionary<(byte Severity, string Raw), uint[]> CreateHistoricalPx4HealthScopes()
        {
            var result = new Dictionary<(byte, string), uint[]>();
            // Fixed ordinary health notices selected by their upstream sending sites and exact stable source tags.
            Add(new uint[]
            {
                0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
                0x010a02,
            },
                (2, "Primary barometer not operational"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            },
                (2, "Error loading settings\t"),
                (2, "Error saving settings\t"),
                (2, "TRIM: PARAM SET FAIL\t"),
                (2, "no inputs, aborting\t"),
                (4, "parameter_rc_channel_index out of bounds\t"),
                (6, "Parachute system regained\t"),
                (6, "trim cal done\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100,
            },
                (2, "Parachute system lost"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Preflight Fail: Battery unhealthy"),
                (2, "Preflight Fail: ESC telemetry missing"),
                (2, "Preflight Fail: Flying with USB is not safe"),
                (2, "Preflight Fail: Home position required"),
                (4, "GNSS data fusion stopped\t"),
                (6, "GNSS data fusion started\t"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Arming denied: Resolve system health failures first\t"),
                (2, "Arming denied: calibrating\t"),
                (2, "Estimated position error is approaching the failsafe threshold\t"),
                (2, "Septentrio: Device paths must be different"),
                (4, "Septentrio: Failed to configure receiver internal logging"),
                (4, "Septentrio: Logging stream should be different from main stream"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "GNSS signal spoofed\t"),
                (2, "Preflight Fail: Global position estimate required"),
                (4, "Position estimate has low accuracy\t"),
                (6, "Remote ID system regained\t"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100,
            },
                (2, "Remote ID system lost"));

            Add(new uint[]
            {
                0x011100,
            },
                (2, "GPS jamming detected\t"));

            Add(new uint[]
            {
                0x011200,
            },
                (2, "Parachute system lost\t"),
                (4, "GPS jamming detected\t"));

            // Fixed status messages reviewed against the original sender and stable tag.
            Add(new uint[]
            {
                0x010800, 0x010801, 0x010802,
            },
                (2, "ACTIVATING AVAILABLE HIGH LATENCY LINK"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            },
                (2, "AIRSPEED WARNING: WIND OR CALIBRATION ISSUE"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (2, "ASPD DATA GOOD"),
                (2, "ASPD DATA GOOD - restarting use"),
                (2, "Arming denied! Manual throttle not zero"),
                (2, "Avoidance system lost"),
                (2, "Avoidance system not available"),
                (2, "Preflight Fail: Airspeed Sensor missing"),
                (2, "Preflight Fail: Airspeed Sensor stuck"),
                (2, "Preflight Fail: Height estimate error"),
                (2, "Preflight Fail: Position estimate error"),
                (2, "Preflight Fail: Velocity estimate error"),
                (2, "Preflight Fail: Yaw estimate error"),
                (2, "Preflight Fail: check Airspeed Cal or Pitot"),
                (6, "ASPD DATA GOOD"),
                (6, "Avoidance system connected"),
                (6, "Avoidance system regained"),
                (6, "Avoidance system starting"),
                (6, "Avoidance system timed out"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            },
                (2, "AUTO DISARMING AFTER LANDING"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            },
                (2, "Arm stick gesture disabled if arm switch in use\t"),
                (2, "Compass needs calibration - Land now!\t"),
                (2, "GNSS heading not reliable - Land now!\t"),
                (2, "System does not support shutdown\t"),
                (2, "Unsupported auto mode\t"),
                (2, "Yaw Airmode requires disabling the stick arm gesture\t"),
                (6, "Calibration: Disabling RC input\t"),
                (6, "Calibration: Restoring RC input\t"),
                (6, "Landing at current position\t"),
                (6, "Returning to launch\t"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (0, "CRITICAL BATTERY, LANDING AT CURRENT POSITION"),
                (0, "CRITICAL BATTERY, LANDING FAILED"),
                (0, "CRITICAL BATTERY, RETURNING TO LAND"),
                (0, "CRITICAL BATTERY, RTL FAILED"),
                (2, "Arming DENIED. Manual throttle non-zero."),
                (2, "CRITICAL BATTERY, SHUT SYSTEM DOWN"),
                (2, "Rejecting reposition command"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "Arming DENIED. Preflight checks have failed."),
                (2, "LOW BATTERY, RETURN TO LAND ADVISED"),
                (2, "LOW BATTERY, TAKEOFF DISCOURAGED"),
                (2, "PREFLIGHT FAIL: AIRSPEED SENSOR MISSING"),
                (2, "onboard parameters reset"),
                (2, "settings load ERROR"),
                (2, "settings save error"),
                (6, "CAL: Disabling RC IN"),
                (6, "CAL: Re-enabling RC IN"),
                (6, "settings loaded"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03,
            },
                (2, "Arming command rejected"),
                (2, "Arming denied! Preflight checks have failed"),
                (2, "Onboard parameters reset"),
                (6, "Settings loaded"));

            Add(new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (0, "Navigation failure! Land and recalibrate sensors"),
                (2, "Arming denied! Geofence RTL requires valid home"),
                (2, "ESCs telemetry not connected "),
                (2, "ESCs telemetry timeout"),
                (2, "Landed, unable to retract landing gear"),
                (4, "parameter_rc_channel_index out of bounds"),
                (6, "Pilot took over altitude control using sticks"),
                (6, "Pilot took over position control using sticks"));

            Add(new uint[]
            {
                0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00,
                0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Arming denied! Not landed"),
                (2, "Disarming denied! Not landed"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03,
            },
                (0, "Critical navigation failure! Check sensor calibration"),
                (2, "Arming denied! Throttle not centered"),
                (2, "Arming denied! Throttle not zero"),
                (6, "Pilot took over control using sticks"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (0, "Navigation failure! Land and recalibrate sensors\t"),
                (0, "Remaining flight time low, land now!\t"),
                (0, "Remaining flight time low, returning to land\t"),
                (2, "Arming denied: Geofence RTL requires valid home\t"),
                (2, "Dangerously low battery! Shutting system down\t"),
                (2, "ESCs did not respond to arm request\t"),
                (2, "ESCs telemetry not connected\t"),
                (2, "ESCs telemetry timeout\t"),
                (2, "Landing denied! Please land manually\t"),
                (2, "Manual control lost\t"),
                (2, "Reposition command rejected\t"),
                (2, "Return to launch denied\t"),
                (6, "Failsafe mode activated\t"),
                (6, "Failsafe mode deactivated\t"),
                (6, "Pilot took over altitude control using sticks\t"),
                (6, "Pilot took over position control using sticks\t"));

            Add(new uint[]
            {
                0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703,
            },
                (2, "Arming not possible in this state"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902,
            },
                (2, "Attitude failure detected! Enforcing failsafe"),
                (2, "Autopilot off! Returning control to pilot"),
                (2, "Preflight Fail: Position unknown"));

            Add(new uint[]
            {
                0x010a00, 0x010a01, 0x010a02,
            },
                (2, "Autonomy off! Returned control to pilot"),
                (2, "Preflight Fail: Altitude failure detected"),
                (2, "Preflight Fail: Pitch failure detected"),
                (2, "Preflight Fail: Roll failure detected"),
                (2, "Preflight Fail: heading estimate not stable"),
                (2, "Preflight Fail: height estimate not stable"));

            Add(new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703,
                0x010800, 0x010801, 0x010802,
            },
                (0, "CRITICAL BATTERY, RETURN TO LAUNCH ADVISED!"),
                (0, "DANGEROUS BATTERY LEVEL, LANDING ADVISED!"),
                (0, "DANGEROUS BATTERY LEVEL, LANDING FAILED"),
                (0, "DANGEROUS BATTERY LEVEL, LANDING IMMEDIATELY"),
                (2, "Autopilot off, returned control to pilot"),
                (2, "DANGEROUSLY LOW BATTERY, SHUT SYSTEM DOWN"),
                (2, "PREFLIGHT FAIL: EKF NOT USING GPS"),
                (2, "SYSTEM DOES NOT SUPPORT SHUTDOWN"),
                (6, "Failsafe mode disabled"),
                (6, "Failsafe mode enabled"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04,
            },
                (0, "Preflight Fail: low battery\t"),
                (2, "Baro enabled by EKF2_HGT_REF\n"),
                (2, "EV vertical position enabled by EKF2_HGT_REF\n"),
                (2, "GPS enabled by EKF2_HGT_REF\n"),
                (2, "GPS lon/lat is required for altitude fusion\n"),
                (2, "Range enabled by EKF2_HGT_REF\n"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "CASA Outback Challenge rules (NAV_DLL_ACT = 4) retired"),
                (2, "CASA Outback Challenge rules (NAV_RCL_ACT = 4) retired"),
                (2, "ESCs did not respond to arm request"),
                (2, "RC_MAP_TRANS_SW PARAMETER MISSING."),
                (2, "Transition switch RC_MAP_TRANS_SW not set."),
                (2, "USB disconnected, rebooting for flight safety"),
                (4, "Arming denied! Already armed"));

            Add(new uint[]
            {
                0x011200,
            },
                (2, "Calibration denied: not supported in SIH mode\t"),
                (2, "ESC failure: Not all ESCs are armed. Land now!"),
                (2, "GNSS signal jammed\t"),
                (2, "MAVLink signing: blank key rejected"),
                (2, "MAVLink signing: rejected while armed"),
                (2, "Remote ID system lost\t"),
                (2, "Traffic avoidance system lost\t"),
                (2, "Unsupported base mode\t"),
                (2, "Unsupported main mode\t"),
                (4, "Blank storage, parameters reset to default\t"),
                (4, "High ESC temperature. Reduce throttle!"),
                (6, "MAVLink signing disabled"),
                (6, "MAVLink signing key accepted"),
                (6, "Manual control lost: switching to Hold\t"),
                (6, "Traffic avoidance system regained\t"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Dangerously low battery! Shutting system down"),
                (2, "Error loading settings"),
                (2, "Error saving settings"),
                (2, "Landing denied! Please land manually"),
                (2, "Manual control lost"),
                (2, "Reposition command rejected"),
                (2, "System does not support shutdown"),
                (2, "Yaw Airmode requires the use of an Arm Switch"),
                (6, "Calibration: Disabling RC input"),
                (6, "Calibration: Restoring RC input"),
                (6, "Failsafe mode activated"),
                (6, "Failsafe mode deactivated"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Dangerously low battery! Shutting system down in 60 seconds\t"),
                (2, "Preflight Fail: Landing gear switch set in UP position"),
                (2, "Preflight Fail: RTL switch engaged"),
                (2, "Preflight Fail: Vehicle is in transition state"),
                (6, "Pilot took over using sticks\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04,
            },
                (2, "Disarming denied! Not landed\t"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Disarming denied: not landed\t"),
                (2, "EKF2_MAG_TYPE invalid, resetting to default"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            },
                (0, "CRITICAL BATTERY, LAND IMMEDIATELY"),
                (2, "ERROR: BATTERY INIT FAIL"),
                (2, "ERROR: BUZZER INIT FAIL"),
                (2, "ERROR: LED INIT FAIL"),
                (2, "Failed: This calibration requires rotation."),
                (2, "LOW BATTERY, LOCKING ARMING DOWN"),
                (2, "[cal] ERROR: Motion during calibration"),
                (2, "[cal] ERROR: calibration calculation error"),
                (2, "[cal] ERROR: failed to set offset params"),
                (2, "[cal] ERROR: invalid orientation"),
                (2, "[cal] ERROR: out of memory"),
                (2, "[cal] airspeed offset update failed"),
                (2, "[cal] airspeed offset zero failed"),
                (2, "[cal] motion, retrying.."),
                (2, "excess pitch angle"),
                (2, "excess roll angle"),
                (2, "gps fix lost"),
                (2, "gps fix regained"),
                (6, "[cal] Battery connected"),
                (6, "[cal] detected motion, hold still..."),
                (6, "[cal] detected rest position, hold still..."),
                (6, "not enough measurements taken"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703,
            },
                (2, "Engine Failure"),
                (2, "GPS signal noisy"),
                (2, "PREFLIGHT FAIL: GPS RECEIVER MISSING"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "Failure: Landing gear switch set in UP position"),
                (2, "Failure: RTL switch engaged"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703,
            },
                (2, "GPS fix lost"),
                (2, "GPS fix regained"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
            },
                (2, "GPS reports critical jamming state\t"),
                (2, "GPS reports multiple spoofing indicated\t"),
                (2, "GPS reports spoofing indicated\t"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703,
            },
                (2, "INAV is deprecated. Using LPE after reboot"));

            Add(new uint[]
            {
                0x010000, 0x010001,
            },
                (2, "LANDING DETECTED"),
                (2, "TAKEOFF DETECTED"),
                (6, "Detected radio control"),
                (6, "[sdlog2] logging stopped"),
                (6, "settings autosaved"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "Landing denied, land manually"),
                (2, "PREFLIGHT FAIL: EKF HGT ERROR"),
                (2, "PREFLIGHT FAIL: EKF HORIZ POS ERROR"),
                (2, "PREFLIGHT FAIL: EKF VEL ERROR"),
                (2, "PREFLIGHT FAIL: EKF YAW ERROR"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            },
                (2, "Landing denied, land manually."));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04,
            },
                (2, "Navigation failure! Land and recalibrate sensors\t"),
                (2, "OpenDroneID system lost"),
                (2, "Preflight Fail: Avoidance system not ready"),
                (2, "Preflight Fail: Global position required"),
                (4, "Local position estimate has low accuracy\t"),
                (6, "OpenDroneID system regained\t"));

            Add(new uint[]
            {
                0x010200, 0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404,
                0x010500, 0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603,
            },
                (2, "PREFLIGHT FAIL: AIRSPEED SENSOR COMM ERROR"));

            Add(new uint[]
            {
                0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801,
                0x010802,
            },
                (2, "PREFLIGHT FAIL: AIRSPEED SENSOR STUCK"),
                (2, "PREFLIGHT FAIL: CHECK AIRSPEED CAL OR PITOT"));

            Add(new uint[]
            {
                0x010700, 0x010800, 0x010801, 0x010802,
            },
                (2, "PREFLIGHT FAIL: EKF HIGH IMU ACCEL BIAS"),
                (2, "PREFLIGHT FAIL: EKF HIGH IMU GYRO BIAS"));

            Add(new uint[]
            {
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "PREFLIGHT FAIL: EKF INTERNAL CHECKS"),
                (2, "PREFLIGHT FAIL: GPS QUALITY POOR"));

            Add(new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605,
            },
                (2, "PREFLIGHT FAIL: GPS QUALITY CHECKS"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603,
            },
                (2, "PREFLIGHT FAIL: HIGH AIRSPEED, CHECK CALIBRATION"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
            },
                (2, "Preflight Fail: High Accelerometer Bias"),
                (2, "Preflight Fail: High Gyro Bias"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "RC calibration check failed"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603,
            },
                (2, "REJECTING component arm cmd"),
                (2, "main state transition denied"),
                (6, "ARMED by RC"),
                (6, "DISARMED by RC"),
                (6, "DISARMED by safety switch"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "Rejecting arming cmd"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
            },
                (2, "Rejecting mode switch cmd"),
                (6, "LANDING DETECTED"),
                (6, "TAKEOFF DETECTED"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Return to launch denied"),
                (6, "Returning to launch"));

            Add(new uint[]
            {
                0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801,
                0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00,
                0x010b01, 0x010b02, 0x010b03,
            },
                (2, "Switching to this mode is currently not possible"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901,
                0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03,
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "TRIM: PARAM SET FAIL"),
                (2, "no inputs, aborting"),
                (6, "trim cal done"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02,
            },
                (2, "USB disconnected, rebooting."));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03,
            },
                (2, "Unsupported auto mode"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901,
                0x010902,
            },
                (2, "WARNING: SYSTEM BOOT INCOMPLETE. CHECK CONFIG."));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702,
            },
                (2, "baro failed"),
                (2, "baro healthy"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505,
            },
                (2, "failsafe mode off"),
                (2, "failsafe mode on"),
                (2, "param reset error"));

            Add(new uint[]
            {
                0x010700, 0x010701, 0x010702, 0x010703,
            },
                (2, "reading mission state failed"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505,
            },
                (2, "settings auto save error"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505,
            },
                (0, "CRITICAL BATTERY, LANDING ADVISED!"),
                (6, "Taking off"));

            Add(new uint[]
            {
                0x011001,
            },
                (0, "Critical battery\t"),
                (0, "Emergency battery level\t"),
                (0, "Low battery\t"));

            Add(new uint[]
            {
                0x010f01, 0x010f02, 0x010f03,
            },
                (0, "Low battery level\t"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304,
            },
                (6, "FREEFALL DETECTED"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (6, "Landing at current position"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002,
            },
                (6, "Landing detected\t"),
                (6, "Takeoff detected\t"));

            Add(new uint[]
            {
                0x010200,
            },
                (6, "[blackbox] recording stopped"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103,
            },
                (6, "[log] logging stopped"));

            // Ordinary calibration, parameter migration and safety notices from fixed upstream senders.
            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            },
                (2, "[cal] Create airflow now"),
                (2, "[cal] Ensure sensor is not measuring wind"),
                (2, "rotate to a pending side"),
                (6, "[cal] Connect battery now"),
                (6, "[cal] Swap static and dynamic ports!"),
                (6, "[cal] hold vehicle still on a pending side"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
            },
                (2, "HIL platform: Connect to simulator before arming"),
                (2, "Save params and reboot to change COMPID"),
                (2, "Save params and reboot to change SYSID"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (0, "MANUAL KILL SWITCH ENGAGED"),
                (0, "MANUAL KILL SWITCH OFF"),
                (6, "Please disconnect battery and try again!"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (0, "Manual kill-switch disengaged"),
                (0, "Manual kill-switch engaged"));

            Add(new uint[]
            {
                0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00,
                0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "Please check orientations and recalibrate"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (6, "Kill-switch disengaged"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "Failure: Kill switch engaged"));

            Add(new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Arming denied: high throttle"),
                (2, "Arming denied: throttle above center"),
                (2, "Not arming! Switch to a manual mode first"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04,
            },
                (6, "Kill-switch disengaged\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100,
            },
                (2, "Arming denied: high throttle\t"),
                (2, "Arming denied: switch to manual mode first\t"),
                (2, "Arming denied: throttle above center\t"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04,
            },
                (2, "EKF2 IMU accel bias inhibit use EKF2_IMU_CTRL instead of EKF2_AID_MASK\n"),
                (2, "EKF2 drag fusion use EKF2_DRAG_CTRL instead of EKF2_AID_MASK\n"),
                (2, "EKF2 optical flow use EKF2_OF_CTRL instead of EKF2_AID_MASK\n"),
                (2, "Use EKF2_GPS_CTRL instead\n"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Preflight Fail: Kill switch engaged"),
                (2, "Preflight Fail: Press safety button first"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (6, "Kill disengaged\t"));

            Add(new uint[]
            {
                0x011200,
            },
                (2, "Arming denied: throttle not in safe position\t"));

            Add(new uint[]
            {
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02,
            },
                (6, "Freefall detected"));

            Add(new uint[]
            {
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03,
            },
                (6, "Landing detected"),
                (6, "Takeoff detected"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (2, "ASPD DATA FAULTY "),
                (2, "ASPD DATA FAULTY   - stopping use"),
                (2, "ASPD DATA FAULTY  - stopping use"),
                (2, "ASPD DATA FAULTY  - stopping use and returning"),
                (2, "ASPD DATA FAULTY  - stopping use, return failed"),
                (2, "ASPD DATA MISSING"),
                (2, "ASPD DATA MISSING  - stopping use"),
                (2, "ASPD DATA MISSING - stopping use"),
                (2, "ASPD DATA MISSING - stopping use and returning"),
                (2, "ASPD DATA MISSING - stopping use, return failed"),
                (2, "ASPD DATA STILL FAULTY  - return failed"),
                (2, "ASPD DATA STILL FAULTY  - returning"),
                (2, "ASPD DATA STILL MISSING - return failed"),
                (2, "ASPD DATA STILL MISSING - returning"),
                (6, "ASPD DATA FAULTY "),
                (6, "ASPD DATA MISSING"));

            Add(new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (6, "Armed by RC"),
                (6, "Armed by RC (switch)"),
                (6, "Armed by auto preflight disarming"),
                (6, "Armed by external command"),
                (6, "Armed by failure detector"),
                (6, "Armed by internal command"),
                (6, "Armed by kill-switch"),
                (6, "Armed by landing"),
                (6, "Armed by lockdown"),
                (6, "Armed by safety button"),
                (6, "Armed by shutdown request"),
                (6, "Disarmed by RC"),
                (6, "Disarmed by RC (switch)"),
                (6, "Disarmed by auto preflight disarming"),
                (6, "Disarmed by external command"),
                (6, "Disarmed by failure detector"),
                (6, "Disarmed by internal command"),
                (6, "Disarmed by kill-switch"),
                (6, "Disarmed by landing"),
                (6, "Disarmed by lockdown"),
                (6, "Disarmed by safety button"),
                (6, "Disarmed by shutdown request"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (6, "Armed by safety button\t"),
                (6, "Disarmed by safety button\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
            },
                (6, "Armed by RC\t"),
                (6, "Armed by RC (switch)\t"),
                (6, "Disarmed by RC\t"),
                (6, "Disarmed by RC (switch)\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100,
            },
                (6, "Armed by RC (button)\t"),
                (6, "Armed by failure detector\t"),
                (6, "Armed by lockdown\t"),
                (6, "Armed by shutdown request\t"),
                (6, "Disarmed by RC (button)\t"),
                (6, "Disarmed by failure detector\t"),
                (6, "Disarmed by lockdown\t"),
                (6, "Disarmed by shutdown request\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            },
                (6, "Armed by auto preflight disarming\t"),
                (6, "Armed by external command\t"),
                (6, "Armed by internal command\t"),
                (6, "Armed by kill-switch\t"),
                (6, "Armed by landing\t"),
                (6, "Disarmed by auto preflight disarming\t"),
                (6, "Disarmed by external command\t"),
                (6, "Disarmed by internal command\t"),
                (6, "Disarmed by kill-switch\t"),
                (6, "Disarmed by landing\t"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (6, "Armed by failsafe\t"),
                (6, "Disarmed by failsafe\t"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100,
            },
                (6, "Armed by Stick gesture\t"),
                (6, "Disarmed by Stick gesture\t"));

            Add(new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (6, "Armed by RC switch\t"),
                (6, "Disarmed by RC switch\t"));

            Add(new uint[]
            {
                0x011200,
            },
                (6, "Armed by RC button\t"),
                (6, "Armed by stick gesture\t"),
                (6, "Disarmed by RC button\t"),
                (6, "Disarmed by stick gesture\t"));

            Add(new uint[]
            {
                0x010000, 0x010001,
            },
                (6, "Flight mode: ACRO"),
                (6, "Flight mode: ALTCTL"),
                (6, "Flight mode: AUTO_LANDENGFAIL"),
                (6, "Flight mode: AUTO_LANDGPSFAIL"),
                (6, "Flight mode: AUTO_LOITER"),
                (6, "Flight mode: AUTO_RCRECOVER"),
                (6, "Flight mode: AUTO_RTGS"),
                (6, "Flight mode: AUTO_RTL"),
                (6, "Flight mode: DESCEND"),
                (6, "Flight mode: LAND"),
                (6, "Flight mode: MANUAL"),
                (6, "Flight mode: OFFBOARD"),
                (6, "Flight mode: POSCTL"),
                (6, "Flight mode: STAB"),
                (6, "[cmd] arming state: ARMED"),
                (6, "[cmd] arming state: ARMED_ERROR"),
                (6, "[cmd] arming state: INIT"),
                (6, "[cmd] arming state: IN_AIR_RESTORE"),
                (6, "[cmd] arming state: REBOOT"),
                (6, "[cmd] arming state: STANDBY"),
                (6, "[cmd] arming state: STANDBY_ERROR"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            },
                (6, "[cmd] ARMED by arm/disarm component command"),
                (6, "[cmd] ARMED by command line"),
                (6, "[cmd] ARMED by set mode command"),
                (6, "[cmd] DISARMED by arm/disarm component command"),
                (6, "[cmd] DISARMED by command line"),
                (6, "[cmd] DISARMED by set mode command"));

            Add(new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            },
                (6, "[cmd] ARMED by auto disarm on land"),
                (6, "[cmd] DISARMED by auto disarm on land"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505,
            },
                (6, "ARMED by set mode command"),
                (6, "DISARMED by set mode command"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (6, "ARMED by arm/disarm component command"),
                (6, "ARMED by auto disarm on land"),
                (6, "DISARMED by arm/disarm component command"),
                (6, "DISARMED by auto disarm on land"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (6, "ARMED by command line"),
                (6, "DISARMED by command line"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902,
            },
                (6, "ARMED by Auto disarm on land"),
                (6, "DISARMED by Auto disarm on land"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (6, "ARMED by Arm/Disarm component command"),
                (6, "ARMED by Kill-switch still engaged, disarming"),
                (6, "DISARMED by Arm/Disarm component command"),
                (6, "DISARMED by Kill-switch still engaged, disarming"));

            Add(new uint[]
            {
                0x010a00, 0x010a01, 0x010a02,
            },
                (6, "ARMED by Auto disarm initiated"),
                (6, "DISARMED by Auto disarm initiated"));

            Add(new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Switching to Acro is currently not available."),
                (2, "Switching to Altitude is currently not available."),
                (2, "Switching to Hold is currently not available."),
                (2, "Switching to Land is currently not available."),
                (2, "Switching to Manual is currently not available."),
                (2, "Switching to Offboard is currently not available."),
                (2, "Switching to Position is currently not available."),
                (2, "Switching to RTL is currently not available."),
                (2, "Switching to Stabilized is currently not available."),
                (2, "Switching to Takeoff is currently not available."));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "Switching to RTL is currently not available\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010f00, 0x010f01, 0x010f02, 0x010f03,
                0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Switching to Acro is currently not available\t"),
                (2, "Switching to Altitude is currently not available\t"),
                (2, "Switching to Hold is currently not available\t"),
                (2, "Switching to Land is currently not available\t"),
                (2, "Switching to Manual is currently not available\t"),
                (2, "Switching to Offboard is currently not available\t"),
                (2, "Switching to Position is currently not available\t"),
                (2, "Switching to Stabilized is currently not available\t"),
                (2, "Switching to Takeoff is currently not available\t"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04,
            },
                (2, "Switching to ACRO is currently not available\t"),
                (2, "Switching to ALTCTL is currently not available\t"),
                (2, "Switching to AUTO_LAND is currently not available\t"),
                (2, "Switching to AUTO_LANDENGFAIL is currently not available\t"),
                (2, "Switching to AUTO_LOITER is currently not available\t"),
                (2, "Switching to AUTO_RTL is currently not available\t"),
                (2, "Switching to AUTO_TAKEOFF is currently not available\t"),
                (2, "Switching to DESCEND is currently not available\t"),
                (2, "Switching to MANUAL is currently not available\t"),
                (2, "Switching to OFFBOARD is currently not available\t"),
                (2, "Switching to POSCTL is currently not available\t"),
                (2, "Switching to STAB is currently not available\t"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Switching to Descend is currently not available\t"),
                (2, "Switching to Position Slow is currently not available\t"),
                (2, "Switching to Return is currently not available\t"));

            Add(new uint[]
            {
                0x011100, 0x011200,
            },
                (2, "Switching to Altitude Cruise is currently not available\t"));

            Add(new uint[]
            {
                0x011200,
            },
                (2, "Switching to Guided Course is currently not available\t"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            },
                (2, "REJECT ALTCTL"),
                (2, "REJECT AUTO_LOITER"),
                (2, "REJECT AUTO_RTL"),
                (2, "REJECT POSCTL"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901,
                0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03,
            },
                (2, "REJECT OFFBOARD"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505,
            },
                (2, "REJECT AUTO PAUSE"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03,
            },
                (2, "REJECT ALTITUDE CONTROL"),
                (2, "REJECT AUTO HOLD"),
                (2, "REJECT AUTO LAND"),
                (2, "REJECT AUTO RTL"),
                (2, "REJECT AUTO TAKEOFF"),
                (2, "REJECT POSITION CONTROL"),
                (2, "REJECT STABILIZED"));

            // Display-only ordinary navigation and failsafe status from fixed PX4 release senders.
            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603,
            },
                (2, "Continue mission cmd"),
                (2, "Pause mission cmd"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "DL and GPS lost: flight termination"),
                (2, "Geofence violation: flight termination"),
                (2, "RC and GPS lost: flight termination"));

            Add(new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901,
                0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03,
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Flight termination active"));

            Add(new uint[]
            {
                0x010200, 0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404,
                0x010500, 0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604,
                0x010605, 0x010700, 0x010701, 0x010702, 0x010703,
            },
                (2, "mission cannot be completed"));

            Add(new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "Takeoff denied, disarm and re-try"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            },
                (2, "Mission start denied, no valid mission"));

            Add(new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Mission start denied"));

            Add(new uint[]
            {
                0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801,
                0x010802,
            },
                (2, "Planned mission fails check. Please upload again."));

            Add(new uint[]
            {
                0x010800, 0x010801, 0x010802,
            },
                (2, "Precision landing denied, land manually"));

            Add(new uint[]
            {
                0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
                0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02,
                0x010c03,
            },
                (2, "Mission cannot be completed"),
                (6, "Precision landing"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            },
                (2, "Avoidance system rejected"));

            Add(new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (2, "Geofence violation! Flight terminated"),
                (2, "Mission start denied! No valid mission"),
                (2, "Precision landing denied! Please land manually"),
                (2, "Takeoff denied! Please disarm and retry"));

            Add(new uint[]
            {
                0x010a00, 0x010a01, 0x010a02,
            },
                (2, "Critical failure detected: terminate flight"));

            Add(new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            },
                (0, "Critical failure detected: lockdown"),
                (0, "Critical failure detected: terminate flight"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            },
                (2, "Flight termination active\t"),
                (2, "GPS failure: Flight terminated\t"),
                (2, "Geofence violation! Flight terminated\t"),
                (2, "Mission cannot be completed\t"),
                (2, "Mission start denied\t"),
                (2, "Precision landing denied! Please land manually\t"),
                (2, "Takeoff denied! Please disarm and retry\t"),
                (2, "VTOL Takeoff denied! Please disarm and retry"),
                (0, "Critical failure detected: lockdown\t"),
                (0, "Critical failure detected: terminate flight\t"));

            Add(new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            },
                (2, "Mission start denied! No valid mission\t"),
                (2, "Orbit command rejected"),
                (6, "Precision landing\t"));

            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Preflight Fail: Flight termination active"));

            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Figure 8 command not supported."),
                (2, "Figure 8 command only available for fixed wing and vtol vehicles."),
                (2, "Figure 8 command rejected, Only available in fixed wing mode."));

            // The stock Iridium driver starts the MAVLink route on /dev/iridium.
            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (6, "Disable transmitting with IRIDIUM mavlink on device /dev/iridium\t"),
                (6, "Enable transmitting with IRIDIUM mavlink on device /dev/iridium\t"));

            // The commander resolves these variables and macros to a finite set of texts.
            Add(new uint[] { 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04 },
                (2, "Kill-switch engaged\t"),
                (6, "Kill-switch engaged\t"));
            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04,
            },
                (2, "Preflight: Estimator not using GPS"),
                (2, "Preflight: GPS Hor Speed Drift too high"),
                (2, "Preflight: GPS Horizontal Pos Drift too high"),
                (2, "Preflight: GPS Horizontal Pos Error too high"),
                (2, "Preflight: GPS PDOP too high"),
                (2, "Preflight: GPS Speed Accuracy too low"),
                (2, "Preflight: GPS Vert Speed Drift too high"),
                (2, "Preflight: GPS Vertical Pos Drift too high"),
                (2, "Preflight: GPS Vertical Pos Error too high"),
                (2, "Preflight: GPS fix too low"),
                (2, "Preflight: Poor GPS Quality"),
                (2, "Preflight: not enough GPS Satellites"));
            Add(new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            },
                (2, "Preflight Fail: Estimator not using GPS"),
                (2, "Preflight Fail: GPS Hor Speed Drift too high"),
                (2, "Preflight Fail: GPS Horizontal Pos Drift too high"),
                (2, "Preflight Fail: GPS Horizontal Pos Error too high"),
                (2, "Preflight Fail: GPS PDOP too high"),
                (2, "Preflight Fail: GPS Speed Accuracy too low"),
                (2, "Preflight Fail: GPS Vert Speed Drift too high"),
                (2, "Preflight Fail: GPS Vertical Pos Drift too high"),
                (2, "Preflight Fail: GPS Vertical Pos Error too high"),
                (2, "Preflight Fail: GPS fix too low"),
                (2, "Preflight Fail: Poor GPS Quality"),
                (2, "Preflight Fail: not enough GPS Satellites"),
                (2, "[cal] calibration cancelled"));
            Add(new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            },
                (2, "Kill engaged\t"),
                (6, "Kill engaged\t"));
            Add(new uint[] { 0x011000, 0x011001, 0x011002, 0x011100, 0x011200 },
                (2, "Preflight Fail: GPS signal spoofed"),
                (4, "Preflight: Estimator not using GPS"),
                (4, "Preflight: GPS Hor Speed Drift too high"),
                (4, "Preflight: GPS Horizontal Pos Drift too high"),
                (4, "Preflight: GPS Horizontal Pos Error too high"),
                (4, "Preflight: GPS PDOP too high"),
                (4, "Preflight: GPS Speed Accuracy too low"),
                (4, "Preflight: GPS Vert Speed Drift too high"),
                (4, "Preflight: GPS Vertical Pos Drift too high"),
                (4, "Preflight: GPS Vertical Pos Error too high"),
                (4, "Preflight: GPS fix too low"),
                (4, "Preflight: GPS signal spoofed"),
                (4, "Preflight: Poor GPS Quality"),
                (4, "Preflight: not enough GPS Satellites"));
            Add(new uint[] { 0x011200 },
                (2, "Preflight Fail: GPS signal jammed"),
                (2, "Preflight Fail: Strong magnetic interference"),
                (4, "Preflight: GPS signal jammed"),
                (4, "Preflight: Strong magnetic interference"));

            return result;

            void Add(uint[] tags, params (byte Severity, string Raw)[] notices)
            {
                foreach (var notice in notices)
                    result.Add(notice, tags);
            }
        }

        private const string Px4RotaryNavigationFailure = "Navigation failure! Land and recalibrate sensors\t";

        private static bool IsSharedPx4HealthLiteral(string raw)
        {
            switch (raw)
            {
                case "Preflight Fail: Battery unhealthy":
                case "Preflight Fail: low battery\t":
                case "Low battery level\t":
                case "Low battery\t":
                case "Critical battery\t":
                case "Emergency battery level\t":
                case Px4GnssFusionStarted:
                case Px4GnssFusionStopped:
                case Px4LowPositionAccuracy:
                case "Local position estimate has low accuracy\t":
                case "GNSS signal jammed\t":
                case "GPS reports critical jamming state\t":
                case "GPS reports multiple spoofing indicated\t":
                case "GPS reports spoofing indicated\t":
                case "Preflight Fail: GPS signal jammed":
                case "Preflight: GPS signal jammed":
                case "Preflight: Strong magnetic interference":
                    return true;
                default:
                    return Px4EstimatorCriticalNotices.Contains(raw) ||
                           IsPx4GnssPreflight(raw, "Preflight Fail: ") || IsPx4GnssPreflight(raw, "Preflight: ");
            }
        }

        private static bool IsHistoricalPx4HealthLiteralSource(State state, uint tag, string raw)
        {
            if (tag >= 0x010e00 && raw == Px4RotaryNavigationFailure)
                return IsPx4SharedHealthDisplaySource(state) &&
                       IsPx4RotaryHealthDisplayVehicle((MAVLink.MAV_TYPE)state.HeartbeatType);

            return IsEarlierPx4DiagnosticSource(state) ||
                   (IsSharedPx4HealthLiteral(raw) && IsPx4SharedHealthDisplaySource(state));
        }

        private static Func<string> HistoricalPx4HealthReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || state.Heartbeat != Family.Px4 || !IsPx4HealthReplaySource(state))
                return null;

            var sourceTag = HistoricalPx4SourceTag(state.Version);
            // These senders stop at one STATUSTEXT payload and cannot terminate a full field.
            if (sourceTag < 0x010b00 && StrictUtf8.GetByteCount(raw) >= 50)
                return null;

            if (HistoricalPx4HealthScopes.TryGetValue((severity, raw), out var tags) &&
                Array.IndexOf(tags, sourceTag) >= 0 && IsHistoricalPx4HealthLiteralSource(state, sourceTag, raw))
                return () => IsHistoricalPx4HealthLiteralSource(state, sourceTag, raw) ? ReviewedLiteral(raw) : null;

            return HistoricalPx4FormattedReplayTranslation(state, raw, severity);
        }
    }
}
