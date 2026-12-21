using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using static MAVLink;

namespace MissionPlanner
{
    internal static partial class Px4EventDisplay
    {
        private enum DynamicArgument
        {
            Raw, ArmReason, BatteryAction, BatteryFault, BatteryMode, EscFault, FailsafeAction, FailsafeCause,
            NavigationMode, SensorFlags, SensorType
        }

        private sealed class DynamicReview
        {
            internal readonly string Group;
            internal readonly string Name;
            internal readonly MAV_SEVERITY Level;
            internal readonly string Key;
            internal readonly Regex Pattern;
            internal readonly DynamicArgument[] Arguments;

            internal DynamicReview(string group, string name, MAV_SEVERITY level, string key, string pattern,
                params DynamicArgument[] arguments)
            {
                Group = group;
                Name = name;
                Level = level;
                Key = key;
                Pattern = Exact(pattern);
                Arguments = arguments;
            }
        }

        private static readonly Dictionary<uint, DynamicReview> DynamicReviews = new Dictionary<uint, DynamicReview>
        {
            // Formatted decimal precision and units produced by the catalog.
            [0x010ae2bd] = new DynamicReview(DefaultGroup, "commander_rc_regained", Info,
                "Manual control regained after {0} s",
                @"Manual control regained after (-?(?:0|[1-9][0-9]*)\.[0-9]{1}) s"),
            [0x01253b9d] = new DynamicReview(DefaultGroup, "commander_unsupported_arm_disarm_param", Error,
                "Unsupported ARM_DISARM param: {0}",
                @"Unsupported ARM_DISARM param: (-?(?:0|[1-9][0-9]*)\.[0-9]{3})"),
            [0x013b2fc7] = new DynamicReview(DefaultGroup, "navigator_takeoff_default_alt", Info,
                "Using default takeoff altitude: {0} m",
                @"Using default takeoff altitude: (-?(?:0|[1-9][0-9]*)\.[0-9]{2}) m"),
            [0x01511709] = new DynamicReview(DefaultGroup, "navigator_mis_first_wp_far", Warning,
                "First waypoint far away from Home: {0} m Correct mission loaded?",
                @"First waypoint far away from Home: ((?:0|[1-9][0-9]*)) m Correct mission loaded\?"),
            [0x01522694] = new DynamicReview(DefaultGroup, "vrtl_return_at", Info,
                "RTL: start return at {0} m ({1} m above destination)",
                @"RTL: start return at (-?(?:0|[1-9][0-9]*)) m \((-?(?:0|[1-9][0-9]*)) m above destination\)"),
            [0x015761f0] = new DynamicReview(DefaultGroup, "check_high_wind_warning", Warning,
                "High wind speed detected ({0} m/s), landing advised",
                @"High wind speed detected \((-?(?:0|[1-9][0-9]*)\.[0-9]{1}) m/s\), landing advised"),
            [0x016dd019] = new DynamicReview(Health, "check_esc_over_temperature", Warning,
                "ESC {0} temperature warning, {1} C",
                @"ESC ((?:0|[1-9][0-9]*)) temperature warning, ((?:0|[1-9][0-9]*)) C"),
            [0x017d425c] = new DynamicReview(DefaultGroup, "mission_climb_before_start", Info,
                "Climb to {0} m above home",
                @"Climb to (-?(?:0|[1-9][0-9]*)\.[0-9]{1}) m above home"),
            [0x019c1606] = new DynamicReview(DefaultGroup, "rtl_mission_land_climb", Info,
                "RTL Mission Land: climb to {0} m",
                @"RTL Mission Land: climb to (-?(?:0|[1-9][0-9]*)) m"),
            [0x019c6724] = new DynamicReview(DefaultGroup, "control_surfaces_reset_trim", Warning,
                "CA_SV_CS{0}_TRIM ({1}) is reset to 0 as PWM CENTER is used",
                @"CA_SV_CS((?:0|[1-9][0-9]*))_TRIM \((-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:E[+-][0-9]+)?)\) is reset to 0 as PWM CENTER is used"),
            [0x01ae2860] = new DynamicReview(Arming, "check_wind_too_high", Warning,
                "Wind speed is above limit ({0} m/s)",
                @"Wind speed is above limit \((-?(?:0|[1-9][0-9]*)\.[0-9]{1}) m/s\)"),
            [0x01b6e143] = new DynamicReview(DefaultGroup, "mission_holding_above_landing", Info,
                "Holding at {0} m above landing waypoint",
                @"Holding at (-?(?:0|[1-9][0-9]*)) m above landing waypoint"),
            [0x01ba4a6d] = new DynamicReview(DefaultGroup, "navigator_mis_takeoff_too_low", Error,
                "Mission rejected: takeoff altitude too low! Minimum: {0} m",
                @"Mission rejected: takeoff altitude too low! Minimum: (-?(?:0|[1-9][0-9]*)\.[0-9]{1}) m"),
            [0x01cc23d0] = new DynamicReview(DefaultGroup, "navigator_mis_wp_gate_too_close", Error,
                "Distance between waypoint and gate too close: {0} m (minimum: {1} m)",
                @"Distance between waypoint and gate too close: (-?(?:0|[1-9][0-9]*)\.[0-9]{3}) m \(minimum: (-?(?:0|[1-9][0-9]*)\.[0-9]{3}) m\)"),
            [0x01d76a6d] = new DynamicReview(DefaultGroup, "nf_delay_max_too_small", Warning,
                "EKF2_DELAY_MAX increased to {0}ms, please reboot",
                @"EKF2_DELAY_MAX increased to (-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:E[+-][0-9]+)?)ms, please reboot"),
            [0x01ea962b] = new DynamicReview(DefaultGroup, "launch_detection_wait_for_throttle", Info,
                "Launch detected: enablecontrol, waiting {0}s until full throttle",
                @"Launch detected: enablecontrol, waiting (-?(?:0|[1-9][0-9]*)\.[0-9]{1})s until full throttle"),
            [0x01ee6942] = new DynamicReview(DefaultGroup, "check_above_wind_limits_warning", Warning,
                "Wind speed above limit ({0} m/s), landing advised",
                @"Wind speed above limit \((-?(?:0|[1-9][0-9]*)\.[0-9]{1}) m/s\), landing advised"),

            // Integer text from the fixed wire types.
            [0x010ffc7c] = new DynamicReview(DefaultGroup, "mavlink_iridium_enable_cmd", Info,
                "Enabling transmitting with IRIDIUM mavlink on instance {0} by command",
                @"Enabling transmitting with IRIDIUM mavlink on instance (-?(?:0|[1-9][0-9]*)) by command"),
            [0x01125bef] = new DynamicReview(DefaultGroup, "logger_open_file_time", Info,
                "logging: opening log file {0}-{1}-{2}/{3}_{4}_{5}.ulg",
                @"logging: opening log file ((?:0|[1-9][0-9]*))\-((?:0|[1-9][0-9]*))\-((?:0|[1-9][0-9]*))/((?:0|[1-9][0-9]*))_((?:0|[1-9][0-9]*))_((?:0|[1-9][0-9]*))\.ulg"),
            [0x011b7c70] = new DynamicReview(DefaultGroup, "navigator_traffic_hold", Notice,
                "Traffic alert - ICAO Address {0}! Separation Distance {1}, Heading {2}, holding position",
                @"Traffic alert \- ICAO Address ((?:0|[1-9][0-9]*))! Separation Distance (-?(?:0|[1-9][0-9]*)), Heading (-?(?:0|[1-9][0-9]*)), holding position"),
            [0x01272b3b] = new DynamicReview(DefaultGroup, "mavlink_iridium_disable_cmd", Info,
                "Disabling transmitting with IRIDIUM mavlink on instance {0} by command",
                @"Disabling transmitting with IRIDIUM mavlink on instance (-?(?:0|[1-9][0-9]*)) by command"),
            [0x012895f6] = new DynamicReview(DefaultGroup, "mavlink_mission_wp_index_exceeds_list", Error,
                "Waypoint index eceeds list capacity (maximum: {0})",
                @"Waypoint index eceeds list capacity \(maximum: ((?:0|[1-9][0-9]*))\)"),
            [0x012b352d] = new DynamicReview(DefaultGroup, "navigator_mis_geofence_violation", Error,
                "Geofence violation for waypoint {0}",
                @"Geofence violation for waypoint (-?(?:0|[1-9][0-9]*))"),
            [0x012f070d] = new DynamicReview(Health, "check_motor_overcurrent", Critical,
                "Motor {0} overcurrent detected",
                @"Motor ((?:0|[1-9][0-9]*)) overcurrent detected"),
            [0x01338c52] = new DynamicReview(DefaultGroup, "navigator_mis_no_home_rel_alt", Error,
                "Mission rejected: No home position, waypoint {0} uses relative altitude",
                @"Mission rejected: No home position, waypoint (-?(?:0|[1-9][0-9]*)) uses relative altitude"),
            [0x01339fae] = new DynamicReview(DefaultGroup, "navigator_mis_dm_read_fail", Error,
                "Mission rejected: dataman read failed at item {0} (dm_id={1})",
                @"Mission rejected: dataman read failed at item ((?:0|[1-9][0-9]*)) \(dm_id=((?:0|[1-9][0-9]*))\)"),
            [0x0138aabc] = new DynamicReview(Health, "check_companion_computer_temperature_high", Warning,
                "Companion computer temperature warning, {0} C",
                @"Companion computer temperature warning, (-?(?:0|[1-9][0-9]*)) C"),
            [0x0145335c] = new DynamicReview(DefaultGroup, "logger_open_file_sess", Info,
                "logging: opening log file sess{0}/log{1}.ulg",
                @"logging: opening log file sess((?:0|[1-9][0-9]*))/log((?:0|[1-9][0-9]*))\.ulg"),
            [0x0148d925] = new DynamicReview(DefaultGroup, "navigator_mis_glide_slope_too_steep", Error,
                "Mission rejected: the landing glide slope is steeper than the vehicle setting of {0}.{1} degrees",
                @"Mission rejected: the landing glide slope is steeper than the vehicle setting of ((?:0|[1-9][0-9]*))\.((?:0|[1-9][0-9]*)) degrees"),
            [0x0149180d] = new DynamicReview(DefaultGroup, "navigator_traffic_resolved", Notice,
                "Traffic Conflict Resolved {0}!",
                @"Traffic Conflict Resolved ((?:0|[1-9][0-9]*))!"),
            [0x014b4d0c] = new DynamicReview(DefaultGroup, "vehicle_imu_gyro_clipping", Critical,
                "Gyro {0} clipping, not safe to fly!",
                @"Gyro ((?:0|[1-9][0-9]*)) clipping, not safe to fly!"),
            [0x01578025] = new DynamicReview(DefaultGroup, "commander_cal_cmd_denied", Error,
                "Command denied during calibration: {0}",
                @"Command denied during calibration: ((?:0|[1-9][0-9]*))"),
            [0x01625319] = new DynamicReview(Health, "check_motor_undercurrent", Critical,
                "Motor {0} undercurrent detected",
                @"Motor ((?:0|[1-9][0-9]*)) undercurrent detected"),
            [0x016839dc] = new DynamicReview(DefaultGroup, "mavlink_rcv_target_rel_unsup_type", Error,
                "Target relative: unsupported type {0}",
                @"Target relative: unsupported type ((?:0|[1-9][0-9]*))"),
            [0x0168fd74] = new DynamicReview(DefaultGroup, "commander_max_flight_time_warning_minutes", Warning,
                "Approaching max flight time (system will RTL in {0} minutes)",
                @"Approaching max flight time \(system will RTL in (-?(?:0|[1-9][0-9]*)) minutes\)"),
            [0x016d04c4] = new DynamicReview(DefaultGroup, "navigator_traffic_land", Notice,
                "Traffic alert - ICAO Address {0}! Separation Distance {1}, Heading {2}, landing",
                @"Traffic alert \- ICAO Address ((?:0|[1-9][0-9]*))! Separation Distance (-?(?:0|[1-9][0-9]*)), Heading (-?(?:0|[1-9][0-9]*)), landing"),
            [0x0175b5bc] = new DynamicReview(DefaultGroup, "commander_max_flight_time_warning_seconds", Warning,
                "Approaching max flight time (system will RTL in {0} seconds)",
                @"Approaching max flight time \(system will RTL in (-?(?:0|[1-9][0-9]*)) seconds\)"),
            [0x017784ca] = new DynamicReview(DefaultGroup, "navigator_traffic_expired", Notice,
                "Traffic Conflict {0} Expired and removed from buffer",
                @"Traffic Conflict ((?:0|[1-9][0-9]*)) Expired and removed from buffer"),
            [0x0185e823] = new DynamicReview(DefaultGroup, "navigator_mis_unsup_cmd", Error,
                "Mission rejected: item {0}: unsupported command: {1}",
                @"Mission rejected: item ((?:0|[1-9][0-9]*)): unsupported command: ((?:0|[1-9][0-9]*))"),
            [0x018eb130] = new DynamicReview(DefaultGroup, "rtl_unsupported_mav_frame", Error,
                "RTL: unsupported MAV_FRAME ({0})",
                @"RTL: unsupported MAV_FRAME \(((?:0|[1-9][0-9]*))\)"),
            [0x01918637] = new DynamicReview(DefaultGroup, "col_prev_unsup_frame", Error,
                "Obstacle message received in unsupported frame {0}",
                @"Obstacle message received in unsupported frame ((?:0|[1-9][0-9]*))"),
            [0x019c3420] = new DynamicReview(DefaultGroup, "navigator_traffic", Notice,
                "Traffic alert - ICAO Address {0}! Separation Distance {1}, Heading {2}",
                @"Traffic alert \- ICAO Address ((?:0|[1-9][0-9]*))! Separation Distance (-?(?:0|[1-9][0-9]*)), Heading (-?(?:0|[1-9][0-9]*))"),
            [0x01a2b875] = new DynamicReview(DefaultGroup, "navigator_traffic_rtl", Notice,
                "Traffic alert - ICAO Address {0}! Separation Distance {1}, Heading {2}, returning home",
                @"Traffic alert \- ICAO Address ((?:0|[1-9][0-9]*))! Separation Distance (-?(?:0|[1-9][0-9]*)), Heading (-?(?:0|[1-9][0-9]*)), returning home"),
            [0x01a5511b] = new DynamicReview(DefaultGroup, "mavlink_iridium_enable", Info,
                "Enabling transmitting with IRIDIUM mavlink on instance {0}",
                @"Enabling transmitting with IRIDIUM mavlink on instance (-?(?:0|[1-9][0-9]*))"),
            [0x01a74733] = new DynamicReview(DefaultGroup, "mavlink_rcv_sp_target_gl_invalid_coord", Error,
                "SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame {0}",
                @"SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame ((?:0|[1-9][0-9]*))"),
            [0x01b04541] = new DynamicReview(DefaultGroup, "mavlink_rcv_sp_target_unsup_coord", Error,
                "SET_POSITION_TARGET_LOCAL_NED: coordinate frame {0} unsupported",
                @"SET_POSITION_TARGET_LOCAL_NED: coordinate frame ((?:0|[1-9][0-9]*)) unsupported"),
            [0x01b09425] = new DynamicReview(DefaultGroup, "navigator_mis_correct_glide_slope", Error,
                "Reduce the glide slope, lower the entrance altitude {0} meters, or increase the landing approach distance {1} meters",
                @"Reduce the glide slope, lower the entrance altitude ((?:0|[1-9][0-9]*)) meters, or increase the landing approach distance ((?:0|[1-9][0-9]*)) meters"),
            [0x01b2e7d4] = new DynamicReview(DefaultGroup, "mission_failed_to_read_wp", Error,
                "Waypoint {0} could not be read from storage",
                @"Waypoint ((?:0|[1-9][0-9]*)) could not be read from storage"),
            [0x01ba7aa6] = new DynamicReview(DefaultGroup, "mavlink_rcv_lnd_target_unsup_coord", Error,
                "Landing target: unsupported coordinate frame {0}",
                @"Landing target: unsupported coordinate frame ((?:0|[1-9][0-9]*))"),
            [0x01ddb8af] = new DynamicReview(DefaultGroup, "mavlink_rcv_target_rel_unsup_coord_frame", Error,
                "Target relative: unsupported coordinate frame {0}",
                @"Target relative: unsupported coordinate frame ((?:0|[1-9][0-9]*))"),
            [0x01de429e] = new DynamicReview(Health, "check_escs_offline", Critical,
                "ESC {0} offline",
                @"ESC ((?:0|[1-9][0-9]*)) offline"),
            [0x01e66188] = new DynamicReview(DefaultGroup, "mavlink_iridium_disable", Info,
                "Disabling transmitting with IRIDIUM mavlink on instance {0}",
                @"Disabling transmitting with IRIDIUM mavlink on instance (-?(?:0|[1-9][0-9]*))"),
            [0x01ebd965] = new DynamicReview(DefaultGroup, "vehicle_imu_accel_clipping", Critical,
                "Accel {0} clipping, not safe to fly!",
                @"Accel ((?:0|[1-9][0-9]*)) clipping, not safe to fly!"),
            [0x01f32c13] = new DynamicReview(DefaultGroup, "mavlink_rcv_target_rel_q_sensor_not_filled", Error,
                "Target relative: unsupported coordinate frame {0} when the q_sensor is not filled",
                @"Target relative: unsupported coordinate frame ((?:0|[1-9][0-9]*)) when the q_sensor is not filled"),
            [0x01f4e2a1] = new DynamicReview(DefaultGroup, "logger_storage_full", Error,
                "Not logging, storage is almost full: {0} MiB",
                @"Not logging, storage is almost full: ((?:0|[1-9][0-9]*)) MiB"),
            [0x01fadc2d] = new DynamicReview(DefaultGroup, "mavlink_rcv_odom_unsup_estimator_type", Error,
                "ODOMETRY: unsupported estimator_type {0}",
                @"ODOMETRY: unsupported estimator_type ((?:0|[1-9][0-9]*))"),

            // Literal comparisons after the catalog unescapes them.
            [0x0132b050] = new DynamicReview(DefaultGroup, "mavlink_mission_wp_index_out_of_bounds", Error,
                "Waypoint index out of bounds (current {0} >= total {1})",
                @"Waypoint index out of bounds \(current ((?:0|[1-9][0-9]*)) >= total ((?:0|[1-9][0-9]*))\)"),
            [0x018458c1] = new DynamicReview(DefaultGroup, "mavlink_log_not_enough_bw", Error,
                "Not enough bandwidth to enable log streaming ({0} < 5000)",
                @"Not enough bandwidth to enable log streaming \(((?:0|[1-9][0-9]*)) < 5000\)"),
            [0x01e9b9b7] = new DynamicReview(DefaultGroup, "fixedwing_position_control_conf_invalid_airspeed_bounds", Error,
                "Invalid configuration: Airspeed max < 5 m/s or min > 100 m/s",
                @"Invalid configuration: Airspeed max < 5 m/s or min > 100 m/s"),

            // Known enum descriptions and individual status flags.
            [0x0144b3e0] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_generic_hold", Critical,
                "Failsafe activated: switching to {0} in {1} seconds",
                @"Failsafe activated: switching to (.+?) in ((?:0|[1-9][0-9]*)) seconds", DynamicArgument.FailsafeAction, DynamicArgument.Raw),
            [0x0151f706] = new DynamicReview(DefaultGroup, "sensor_failover_mag", Emergency,
                "Magnetometer sensor #{0} failure: {1}",
                @"Magnetometer sensor \#((?:0|[1-9][0-9]*)) failure: (.+?)", DynamicArgument.Raw, DynamicArgument.SensorFlags),
            [0x016a0689] = new DynamicReview(Health, "check_escs_fault", Critical,
                "ESC {0}: {1}",
                @"ESC ((?:0|[1-9][0-9]*)): (.+?)", DynamicArgument.Raw, DynamicArgument.EscFault),
            [0x018293ef] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_warn", Warning,
                "Failsafe warning: {0}",
                @"Failsafe warning: (.+?)", DynamicArgument.FailsafeCause),
            [0x018fc3cd] = new DynamicReview(DefaultGroup, "sensor_failover_baro", Emergency,
                "Baro sensor #{0} failure: {1}",
                @"Baro sensor \#((?:0|[1-9][0-9]*)) failure: (.+?)", DynamicArgument.Raw, DynamicArgument.SensorFlags),
            [0x0190caf3] = new DynamicReview(DefaultGroup, "commander_armed_by", Info,
                "Armed by {0}",
                @"Armed by (.+?)", DynamicArgument.ArmReason),
            [0x0194ca8a] = new DynamicReview(DefaultGroup, "commander_failsafe_enter", Critical,
                "{0}: switching to {1}",
                @"(.+?): switching to (.+?)", DynamicArgument.FailsafeCause, DynamicArgument.FailsafeAction),
            [0x01a04397] = new DynamicReview(DefaultGroup, "commander_modeswitch_not_avail", Critical,
                "Switching to mode '{0}' is currently not possible",
                @"Switching to mode '(.+?)' is currently not possible", DynamicArgument.NavigationMode),
            [0x01c2dc72] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_autopilot_disengaged", Critical,
                "Failsafe activated: Autopilot disengaged, switching to {0}",
                @"Failsafe activated: Autopilot disengaged, switching to (.+?)", DynamicArgument.FailsafeAction),
            [0x01c4bf6a] = new DynamicReview(DefaultGroup, "sensor_failover", Emergency,
                "{0} sensor #{1} failure: {2}",
                @"(.+?) sensor \#((?:0|[1-9][0-9]*)) failure: (.+?)", DynamicArgument.SensorType, DynamicArgument.Raw, DynamicArgument.SensorFlags),
            [0x01d11df6] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_hold", Critical,
                "{0}: switching to {1} in {2} seconds",
                @"(.+?): switching to (.+?) in ((?:0|[1-9][0-9]*)) seconds", DynamicArgument.FailsafeCause, DynamicArgument.FailsafeAction, DynamicArgument.Raw),
            [0x01dedbd0] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_generic", Critical,
                "Failsafe activated: switching to {0}",
                @"Failsafe activated: switching to (.+?)", DynamicArgument.FailsafeAction),
            [0x01ee1342] = new DynamicReview(Health, "check_battery_fault", Emergency,
                "Battery {0}: {1}. {2}",
                @"Battery ((?:0|[1-9][0-9]*)): (.+?)\.(?: (Land now!|Reduce throttle!))?", DynamicArgument.Raw, DynamicArgument.BatteryFault, DynamicArgument.BatteryAction),
            [0x01f46777] = new DynamicReview(DefaultGroup, "commander_disarmed_by", Info,
                "Disarmed by {0}",
                @"Disarmed by (.+?)", DynamicArgument.ArmReason),
        };

        private static readonly Dictionary<uint, DynamicReview> DynamicRevisions118 = new Dictionary<uint, DynamicReview>
        {
            [0x01f0fc16] = new DynamicReview(Health, "check_failure_detector_arm_esc", Critical,
                "ESC {0}: {1}",
                @"ESC ((?:0|[1-9][0-9]*)): (.+?)", DynamicArgument.Raw, DynamicArgument.EscFault),
            [0x01f4e2a1] = new DynamicReview(DefaultGroup, "logger_storage_full", Error,
                "Storage full: {0} MiB free",
                @"Storage full: ((?:0|[1-9][0-9]*)) MiB free"),
        };

        // These are descriptions emitted by the reviewed catalogs. Unknown
        // numeric enum values, actions and flag bits keep the English row.
        private static readonly Dictionary<DynamicArgument, HashSet<string>> ReviewedArguments =
            new Dictionary<DynamicArgument, HashSet<string>>
        {
            [DynamicArgument.ArmReason] = new HashSet<string>(StringComparer.Ordinal)
            {
                "RC",
                "RC (button)",
                "RC (switch)",
                "RC button",
                "RC switch",
                "Stick gesture",
                "Transition to standby",
                "auto preflight disarming",
                "external command",
                "failsafe",
                "failure detector",
                "internal command",
                "kill switch",
                "landing",
                "lockdown",
                "mission start",
                "preflight inaction",
                "shutdown request",
                "stick gesture",
            },
            [DynamicArgument.BatteryAction] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Land now!",
                "Reduce throttle!",
            },
            [DynamicArgument.BatteryFault] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Battery detected voltage spikes",
                "Battery failed to arm",
                "Battery firmware is not compatible with current autopilot firmware",
                "Battery has deep discharged",
                "Battery has reached a critical temperature which can result in a critical failure",
                "Battery is over-heating",
                "Battery model is not supported by the system",
                "Battery reported an hardware problem",
                "Battery reported over-current",
                "Battery temperature is below operating range",
                "One or more battery cells have failed",
                "Vehicle voltage is not compatible with battery one",
                "Voltage mismatch, use equally charged batteries",
            },
            [DynamicArgument.BatteryMode] = new HashSet<string>(StringComparer.Ordinal)
            {
                "auto discharging towards storage level",
                "hot-swap",
            },
            [DynamicArgument.EscFault] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Motor RPM is exceeding the limits",
                "Motor has reached a critical temperature",
                "Motor is over-heating",
                "Motor stalled",
                "detected a generic hardware failure",
                "detected over current",
                "detected over voltage",
                "is over-heating",
                "reached a critical temperature",
                "received an invalid control command",
            },
            [DynamicArgument.FailsafeAction] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Altitude mode",
                "Descend",
                "Hold",
                "Land",
                "Position mode",
                "RTL",
                "Stabilized mode",
                "disarm",
                "warning",
            },
            [DynamicArgument.FailsafeCause] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Critical battery level",
                "Emergency battery level",
                "GCS connection loss",
                "Low battery level",
                "Manual control loss",
                "Remaining flight time low",
            },
            [DynamicArgument.NavigationMode] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Acro",
                "Altitude Cruise",
                "Altitude control",
                "Course",
                "External 1",
                "External 2",
                "External 3",
                "External 4",
                "External 5",
                "External 6",
                "External 7",
                "External 8",
                "Follow Target",
                "Hold",
                "Land",
                "Manual",
                "Mission",
                "Offboard",
                "Orbit",
                "Position Slow",
                "Position control",
                "Precision Landing",
                "RTL",
                "Stabilized",
                "Takeoff",
                "Vtol Takeoff",
            },
            [DynamicArgument.SensorFlags] = new HashSet<string>(StringComparer.Ordinal)
            {
                "High Error Count",
                "High Error Density",
                "No data",
                "Stale data",
                "Timeout",
            },
            [DynamicArgument.SensorType] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Accelerometer",
                "Gyroscope",
                "Magnetometer",
            },
        };

        private static Func<string> CreateDynamicSuffix(DynamicReview review, byte severity,
            (string group, string name, string message) entry)
        {
            if (entry.name != review.Name || entry.group != review.Group || severity != (byte)review.Level)
                return null;

            var match = review.Pattern.Match(entry.message);
            return match.Success ? (Func<string>)(() => TranslateDynamic(review, match)) : null;
        }

        private static string TranslateDynamic(DynamicReview review, Match match)
        {
            var translation = Localize(review.Key);
            if (translation == null)
                return null;

            var arguments = new object[match.Groups.Count - 1];
            for (int i = 0; i < arguments.Length; i++)
            {
                var value = match.Groups[i + 1].Value;
                var kind = review.Arguments.Length == 0 ? DynamicArgument.Raw : review.Arguments[i];
                if (kind != DynamicArgument.Raw)
                {
                    value = TranslateArgument(kind, value);
                    if (value == null)
                        return null;
                }
                arguments[i] = value;
            }
            return string.Format(CultureInfo.InvariantCulture, translation, arguments);
        }

        private static string TranslateArgument(DynamicArgument kind, string value)
        {
            if (kind == DynamicArgument.BatteryAction && value.Length == 0)
                return value;
            var options = ReviewedArguments[kind];
            var labels = kind == DynamicArgument.SensorFlags ? value.Split('|') : new[] { value };
            for (int i = 0; i < labels.Length; i++)
            {
                if (!options.Contains(labels[i]))
                    return null;
                labels[i] = Localize("PX4 event value: " + labels[i]);
                if (labels[i] == null)
                    return null;
            }
            return string.Join("、", labels);
        }
    }
}
