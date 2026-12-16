using System;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        // Exact official source-tag groups for fixed LocalPositionEstimator statements.
        private static readonly (uint[] SourceTags, (byte Severity, string Raw)[] Notices)[] HistoricalPx4LpeScopes =
        {
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            }, new (byte, string)[]
            {
                (6, "[lpe] bad flow data "),
                (6, "[lpe] lidar out of range"),
                (6, "[lpe] mocap OK"),
                (6, "[lpe] no support to short-range infrared sensors "),
                (6, "[lpe] sonar OK"),
                (6, "[lpe] sonar out of range"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
            }, new (byte, string)[]
            {
                (6, "[lpe] vision position timeout "),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01,
                0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (6, "[lpe] mocap timeout "),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505,
            }, new (byte, string)[]
            {
                (6, "[lpe] reinit x"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            }, new (byte, string)[]
            {
                (6, "[lpe] reinit P"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010602, 0x010603, 0x010604,
                0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01,
                0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00,
                0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
                0x011200,
            }, new (byte, string)[]
            {
                (6, "[lpe] GPS OK"),
                (6, "[lpe] baro OK"),
                (6, "[lpe] flow OK"),
                (6, "[lpe] lidar OK"),
                (6, "[lpe] vision position OK"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505,
            }, new (byte, string)[]
            {
                (6, "[lpe] tz resume "),
                (6, "[lpe] tz timeout "),
                (6, "[lpe] xy resume "),
                (6, "[lpe] xy timeout "),
                (6, "[lpe] z resume "),
                (6, "[lpe] z timeout "),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02,
                0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01,
                0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (6, "[lpe] baro timeout "),
                (6, "[lpe] lidar timeout "),
                (6, "[lpe] sonar timeout "),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            }, new (byte, string)[]
            {
                (6, "[lpe] flow too far from GPS, disabled"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304,
            }, new (byte, string)[]
            {
                (6, "[lpe] GPS timeout "),
                (6, "[lpe] flow timeout "),
            }),
            (new uint[]
            {
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01,
                0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (2, "[lpe] GPS timeout "),
                (2, "[lpe] flow timeout "),
                (2, "[lpe] vision position timeout "),
                (6, "[lpe] sonar init std > min"),
                (6, "[lpe] sonar init timeout "),
            }),
            (new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02,
                0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01,
                0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (6, "[lpe] land init"),
                (6, "[lpe] land timeout "),
            }),
            (new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703,
                0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
                0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02,
                0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02,
                0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000,
                0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (6, "[lpe] land OK"),
            }),
        };

        // Fixed preflight reports from the native EKF and estimator check sources.
        private static readonly (uint[] SourceTags, (byte Severity, string Raw)[] Notices)[] HistoricalPx4EstimatorScopes =
        {
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: heading estimate not stable"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: Height estimate error"),
                (2, "Preflight Fail: Position estimate error"),
                (2, "Preflight Fail: Velocity estimate error"),
                (2, "Preflight Fail: horizontal velocity estimate not stable"),
                (2, "Preflight Fail: vertical velocity estimate not stable"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: High Accelerometer Bias"),
                (2, "Preflight Fail: High Gyro Bias"),
                (2, "Preflight Fail: height estimate not stable"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: strong magnetic interference detected"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: Yaw estimate error"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: ekf2 missing data"),
                (2, "Preflight Fail: horizontal velocity unstable"),
                (2, "Preflight Fail: vertical velocity unstable"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: Strong magnetic interference"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: height estimate error"),
                (2, "Preflight Fail: position estimate error"),
                (2, "Preflight Fail: velocity estimate error"),
            }),
            (new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: horizontal position unstable"),
            }),
            (new uint[]
            {
                0x011200,
            }, new (byte, string)[]
            {
                (2, "Preflight Fail: heading estimate invalid"),
                (2, "Preflight Fail: no heading reference"),
            }),
        };

        // The receiver has already checked the wire version and firmware fingerprint.
        // Historic releases can report a version field unrelated to the stable source tag.
        private static uint HistoricalPx4SourceTag(int release)
        {
            if (IsPx4SourcePinnedRelease(release))
                return Px4SourcePinnedBuilds[release - FirstPx4SourcePinnedRelease].SourceTag;

            switch (release)
            {
                case 2: return 0x011200;
                case 5: return 0x011002;
                case 6: return 0x011100;
                case 9: return 0x010f04;
                case Px4Release1160: return 0x011000;
                case Px4Release1150: return 0x010f00;
                case Px4Release1133: return 0x010d03;
                case Px4Release1132: return 0x010d02;
                case Px4Release1131: return 0x010d01;
                case Px4Release1130: return 0x010d00;
                case Px4Release123: return 0x010c03;
                case Px4Release122: return 0x010c02;
                case Px4Release121: return 0x010c01;
                case Px4Release190: return 0x010900;
                case Px4Release191: return 0x010901;
                case Px4Release192: return 0x010902;
                case Px4Release1100: return 0x010a00;
                case Px4Release1101: return 0x010a01;
                case Px4Release1110: return 0x010b00;
                case Px4Release1111: return 0x010b01;
                case Px4Release1112: return 0x010b02;
                case Px4Release1113: return 0x010b03;
                case Px4Release170: return 0x010700;
                case Px4Release180: return 0x010800;
                case Px4Release181: return 0x010801;
                case Px4Release182: return 0x010802;
                default: return 0;
            }
        }

        private static Func<string> HistoricalPx4LpeReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || !raw.StartsWith("[lpe] ", StringComparison.Ordinal) || state.Heartbeat != Family.Px4 ||
                !IsEarlierPx4DiagnosticSource(state))
                return null;

            return HistoricalPx4FixedNotice(state, raw, severity, HistoricalPx4LpeScopes);
        }

        private static Func<string> HistoricalPx4EstimatorReplayTranslation(State state, string raw, byte severity)
        {
            if (raw == null || !raw.StartsWith("Preflight Fail: ", StringComparison.Ordinal) || state.Heartbeat != Family.Px4 ||
                severity != (byte)MAVLink.MAV_SEVERITY.CRITICAL || !IsPx4HealthReplaySource(state))
                return null;

            return HistoricalPx4FixedNotice(state, raw, severity, HistoricalPx4EstimatorScopes, sharedHealth: true);
        }

        private static Func<string> HistoricalPx4FixedNotice(State state, string raw, byte severity,
            (uint[] SourceTags, (byte Severity, string Raw)[] Notices)[] scopes, bool sharedHealth = false)
        {
            var tag = HistoricalPx4SourceTag(state.Version);
            foreach (var scope in scopes)
            {
                if (Array.IndexOf(scope.SourceTags, tag) < 0)
                    continue;

                foreach (var notice in scope.Notices)
                    if (notice.Severity == severity && notice.Raw == raw)
                        return () => (sharedHealth ? IsPx4HealthReplaySource(state) : IsEarlierPx4DiagnosticSource(state))
                            ? ReviewedLiteral(raw) : null;
            }
            return null;
        }
    }
}
