using System.Collections.Generic;

namespace MissionPlanner
{
    internal static partial class Px4EventDisplay
    {
        // The older catalog gate verifies the event and its exact wire severity.
        private static readonly Dictionary<uint, (string Group, string Name, string Key)> EarlierLiteralReviews =
            new Dictionary<uint, (string, string, string)>
        {
            [0x011618f4] = (DefaultGroup, "differential_posVel_control_conf_invalid_speed_lim",
                "Invalid configuration of necessary parameter RO_SPEED_LIM"),
            [0x011f9aec] = (Arming, "check_battery_preflight_low",
                "Low battery"),
            [0x012b000a] = (DefaultGroup, "mecanum_posVel_control_conf_invalid_speed_control",
                "Invalid configuration for speed control: Neither feed forward (RO_MAX_THR_SPD) nor feedback (RO_SPEED_P) is setup"),
            [0x0132141f] = (DefaultGroup, "differential_posVel_control_conf_invalid_speed_control",
                "Invalid configuration for speed control: Neither feed forward (RO_MAX_THR_SPEED) nor feedback (RO_SPEED_P) is setup"),
            [0x0132ccc5] = (DefaultGroup, "commander_open_drone_id_regained",
                "OpenDroneID system regained"),
            [0x016a17a8] = (Arming, "check_estimator_pos_est_err",
                "Position estimate error"),
            [0x01705fa6] = (DefaultGroup, "mecanum_rate_control_conf_invalid_rate_control",
                "Invalid configuration for rate control: Neither feed forward (RM_MAX_THR_YAW_R) nor feedback (RO_YAW_RATE_P) is setup"),
            [0x017e41b5] = (Health, "check_estimator_nav_failure",
                "Navigation failure"),
            [0x01821a35] = (DefaultGroup, "mecanum_posVel_control_conf_invalid_speed_lim",
                "Invalid configuration of necessary parameter RO_SPEED_LIM"),
            [0x01841e62] = (Arming, "check_estimator_gps_multiple_spoofing_indicated",
                "GPS reports multiple spoofing indicated"),
            [0x0189c3f5] = (Arming, "check_estimator_hgt_est_err",
                "Height estimate error"),
            [0x018d6685] = (Health, "check_missing_cpuload",
                "No CPU load information"),
            [0x019231e9] = (Arming, "check_estimator_yaw_est_err",
                "Yaw estimate error"),
            [0x0198c273] = (Arming, "check_modes_global_pos",
                "No valid global position estimate"),
            [0x01a6c65e] = (DefaultGroup, "differential_rate_control_conf_invalid_yaw_rate_lim",
                "Invalid configuration of necessary parameter RO_YAW_RATE_LIM"),
            [0x01a73d05] = (DefaultGroup, "check_estimator_low_position_accuracy",
                "Local position estimate has low accuracy"),
            [0x01b6b501] = (Arming, "check_estimator_vel_est_err",
                "Velocity estimate error"),
            [0x01bb5124] = (Arming, "check_system_no_global_pos",
                "Global position required"),
            [0x01c0a4d5] = (DefaultGroup, "ackermann_vel_control_conf_invalid_speed_lim",
                "Invalid configuration of necessary parameter RO_SPEED_LIM"),
            [0x01c1a1ec] = (Arming, "check_modes_local_alt",
                "No valid altitude estimate"),
            [0x01c30301] = (Arming, "check_estimator_gps_jamming_critical",
                "GPS reports critical jamming state"),
            [0x01c6a022] = (Arming, "check_system_avoidance_not_ready",
                "Avoidance system not ready"),
            [0x01d31bb9] = (Arming, "check_modes_local_pos",
                "No valid local position estimate"),
            [0x01e4fdaf] = (DefaultGroup, "rc_update_arm_stick_gesture_disabled_with_switch",
                "Arm stick gesture disabled if arm switch in use"),
            [0x01eaf993] = (Arming, "check_estimator_gps_spoofing_indicated",
                "GPS reports spoofing indicated"),
            [0x01f5c14c] = (DefaultGroup, "commander_open_drone_id_lost",
                "OpenDroneID system lost"),
        };

        private static readonly Dictionary<uint, DynamicReview> EarlierDynamicReviews =
            new Dictionary<uint, DynamicReview>
        {
            [0x0155cd45] = new DynamicReview(Health, "check_battery_mode", Critical,
                "Battery {0} mode: {1}",
                @"Battery ((?:0|[1-9][0-9]*)) mode: (.+?)", DynamicArgument.Raw, DynamicArgument.BatteryMode),
            [0x01659c6c] = new DynamicReview(Arming, "check_rc_dz_too_high", Error,
                "RC calibration for channel {0} invalid: DZ greater than {1}",
                @"RC calibration for channel ((?:0|[1-9][0-9]*)) invalid: DZ greater than ((?:0|[1-9][0-9]*))"),
            [0x01b227d4] = new DynamicReview(DefaultGroup, "navigator_mis_first_wp_too_far", Error,
                "First waypoint too far away: {0} m (maximum: {1} m)",
                @"First waypoint too far away: ((?:0|[1-9][0-9]*)) m \(maximum: ((?:0|[1-9][0-9]*)) m\)"),
            [0x01dedbd0] = new DynamicReview(DefaultGroup, "commander_failsafe_enter_generic", Critical,
                "Failsafe activated: Autopilot disengaged, switching to {0}",
                @"Failsafe activated: Autopilot disengaged, switching to (.+?)", DynamicArgument.FailsafeAction),
        };
    }
}
