using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;

namespace MissionPlanner
{
    // Owned by one receiver generation; all per-list operations use its existing lock.
    internal sealed partial class MessageDisplayContext
    {
        private readonly ConditionalWeakTable<List<(DateTime time, string message, byte severity)>, State> states =
            new ConditionalWeakTable<List<(DateTime time, string message, byte severity)>, State>();
        private enum Family { Unknown, Plane, Px4, Rover, Tracker, Copter, RotorcraftStartup }

        private sealed class State
        {
            internal Family Heartbeat;
            internal byte HeartbeatType;
            internal bool ReviewedArduPilotOnly;
            internal int Version;
            internal bool Conflict;
            internal bool UnconfirmedVoiceVendor;
            internal bool SawOtherPx4Vehicle;
            internal bool Px4VehicleConflict;
            internal readonly ConditionalWeakTable<string, Row> Rows = new ConditionalWeakTable<string, Row>();
            internal readonly DisplayRows ListRows = new DisplayRows();
        }

        // Scoped to one source list in one generation. The same string object may be
        // reused at different times or severities. Equal text is not evidence of origin.
        internal readonly struct DisplayKey : IEquatable<DisplayKey>
        {
            private readonly DateTime time;
            private readonly string message;
            private readonly byte severity;

            internal DisplayKey((DateTime time, string message, byte severity) row)
            {
                time = row.time;
                message = row.message;
                severity = row.severity;
            }

            public bool Equals(DisplayKey other) => time == other.time && severity == other.severity &&
                ReferenceEquals(message, other.message);
            public override bool Equals(object obj) => obj is DisplayKey other && Equals(other);
            public override int GetHashCode() => unchecked((time.GetHashCode() * 397 ^
                RuntimeHelpers.GetHashCode(message)) * 397 ^ severity);
        }

        private sealed class DisplayRow
        {
            internal bool Marked;
            internal Func<string> Translation;
            internal Func<string> Reviewed;
        }

        // A row can have both a protocol-checked annotation and a reviewed fallback.
        // A second registration of the same kind cannot distinguish the two rows.
        private sealed class DisplayRows
        {
            private const int Capacity = 1000; // same retention window as the message list
            private readonly Dictionary<DisplayKey, DisplayRow> rows = new Dictionary<DisplayKey, DisplayRow>();
            private readonly Queue<DisplayKey> order = new Queue<DisplayKey>();

            internal void Remember((DateTime time, string message, byte severity) row,
                Func<string> translation, bool reviewed)
            {
                var key = new DisplayKey(row);
                if (!rows.TryGetValue(key, out var entry))
                {
                    if (order.Count == Capacity)
                        rows.Remove(order.Dequeue());
                    order.Enqueue(key);
                    entry = new DisplayRow();
                    rows.Add(key, entry);
                }
                if (entry == null) return;
                if (reviewed ? entry.Reviewed != null : entry.Marked)
                {
                    rows[key] = null; // ambiguous, including any fallback
                    return;
                }
                if (reviewed)
                    entry.Reviewed = translation;
                else
                {
                    entry.Marked = true;
                    entry.Translation = translation;
                }
            }

            internal DisplayRow Find((DateTime time, string message, byte severity) row)
                => rows.TryGetValue(new DisplayKey(row), out var entry) ? entry : null;
        }
        private sealed class Row
        {
            internal DateTime Time;
            internal byte Severity;
            internal Func<string> Translation;
        }
        private const string Plane444CrashDumpSaved = "Saved crash_dump.bin";
        private const string PlaneGps2UbloxDetection = "GPS 2: detected u-blox";
        private const int ArduPilot472 = 10;
        private const int Tracker471 = 11;
        private const int Px4Release1160 = 12;
        private const int Px4Release1150 = 13;
        private const int Px4Release1133 = 14;
        private const int Px4Release1132 = 15;
        private const int Px4Release1131 = 16;
        private const int Px4Release1130 = 17;
        private const int Px4Release123 = 18;
        private const int Px4Release122 = 19;
        private const int Px4Release121 = 20;
        private const int Px4Release190 = 21;
        private const int Px4Release191 = 22;
        private const int Px4Release192 = 23;
        private const int Px4Release1100 = 24;
        private const int Px4Release1101 = 25;
        private const int Px4Release1110 = 26;
        private const int Px4Release1111 = 27;
        private const int Px4Release1112 = 28;
        private const int Px4Release1113 = 29;
        private const int Px4Release170 = 30;
        private const int Px4Release180 = 31;
        private const int Px4Release181 = 32;
        private const int Px4Release182 = 33;
        private const string AccelCalibrationPreArm = "PreArm: 3D Accel calibration needed";
        private const string AhrsDcmActive = "AHRS: DCM active";
        private const string AhrsEkf3Active = "AHRS: EKF3 active";
        private const string Airspeed1CalibrationStarted = "Airspeed 1 calibration started";
        private const string Airspeed1Calibrated = "Airspeed 1 calibrated";
        private static readonly Regex UbloxProbe = new Regex(
            @"\AGPS ([12]): probing for u-blox at (38400|57600|115200|230400|460800) baud\z",
            RegexOptions.CultureInvariant);
        private static readonly Regex FieldElevation = new Regex(
            @"\AField Elevation Set: (-?(?:0|[1-9][0-9]*))m\z", RegexOptions.CultureInvariant);
        private static readonly Regex RoverHome = new Regex(
            @"\ASet HOME to (-?(?:0|[1-9][0-9]?)\.[0-9]{1,6}) (-?(?:0|[1-9][0-9]{0,2})\.[0-9]{1,6}) at (-?(?:0|[1-9][0-9]*)\.[0-9]{1,2})m\z",
            RegexOptions.CultureInvariant);
        private static readonly HashSet<string> PlaneShortFailsafeModes = new HashSet<string>(StringComparer.Ordinal)
        {
            "Circle", "FBWA", "FBWB", "QLand", "QRTL", "RTL",
        };
        private static readonly HashSet<string> PlaneLongFailsafeModes = new HashSet<string>(StringComparer.Ordinal)
        {
            "Acro", "Auto", "Autoland", "Autotune", "Avoid ADSB", "Circle", "Cruise", "FBWA", "FBWB",
            "Guided", "Initialising", "Loiter", "Loiter to QLand", "Manual", "QAcro", "QAutotune",
            "QHover", "QLand", "QLoiter", "QRTL", "QStabilize", "RTL", "Stabilize", "Takeoff",
            "Thermal", "Training",
        };
        private const string PlaneLogFull = "Chip full, logging stopped";
        private const string Px4MagTypeInvalid = "EKF2_MAG_TYPE invalid, resetting to default";
        private const string Px4GnssFusionStarted = "GNSS data fusion started\t";
        private const string Px4GnssFusionStopped = "GNSS data fusion stopped\t";
        private const string Px4LowPositionAccuracy = "Position estimate has low accuracy\t";
        private const string Px4PositionFailsafeThreshold = "Estimated position error is approaching the failsafe threshold\t";
        private static readonly HashSet<string> Px4EstimatorCriticalNotices = new HashSet<string>(StringComparer.Ordinal)
        {
            "GNSS signal spoofed\t",
            "Preflight Fail: ekf2 missing data",
            "Preflight Fail: heading estimate not stable",
            "Preflight Fail: horizontal velocity unstable",
            "Preflight Fail: vertical velocity unstable",
            "Preflight Fail: horizontal position unstable",
            "Preflight Fail: height estimate not stable",
            "Preflight Fail: Strong magnetic interference",
            "Preflight Fail: High Accelerometer Bias",
            "Preflight Fail: High Gyro Bias",
            "Compass needs calibration - Land now!\t",
            "GNSS heading not reliable - Land now!\t",
            "GPS jamming detected\t",
            Px4PositionFailsafeThreshold,
        };
        private static readonly HashSet<string> Px4GnssPreflightReasons = new HashSet<string>(StringComparer.Ordinal)
        {
            "GPS fix too low",
            "not enough GPS Satellites",
            "GPS PDOP too high",
            "GPS Horizontal Pos Error too high",
            "GPS Vertical Pos Error too high",
            "GPS Speed Accuracy too low",
            "GPS Horizontal Pos Drift too high",
            "GPS Vertical Pos Drift too high",
            "GPS Hor Speed Drift too high",
            "GPS Vert Speed Drift too high",
            "GPS signal spoofed",
            "Estimator not using GPS",
            "Poor GPS Quality",
        };
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);

        private static bool IsPx4(int version) => version == 2 || version == 5 || version == 6 || version == 9;
        private static bool IsEarlierPx4HealthCheckRelease(int version) => version == Px4Release1160 || version == Px4Release1150;
        private static bool IsPx413SensorRelease(int version)
            => version == Px4Release1130 || version == Px4Release1131 ||
               version == Px4Release1132 || version == Px4Release1133;
        private static bool IsPx4LegacySensorRelease(int version)
            => IsPx413SensorRelease(version) || version == Px4Release121 ||
               version == Px4Release122 || version == Px4Release123;
        private static bool IsPx4EarlySensorRelease(int version)
            => version >= Px4Release190 && version <= Px4Release1113;
        private static bool IsPx4FullFingerprintRelease(int version)
            => version >= Px4Release170 && version <= Px4Release182;

        private const int FirstPx4SourcePinnedRelease = Px4Release182 + 1;
        private enum Px4SourceSensorProfile
        {
            Modern,
            FirstSelfTest,
            FirstSelfTestWithPrimary,
            AccelTestWithResult,
            ImuBias,
            ImuConsistency,
            CompassConsistency,
            HashNumbered,
            SplitSensorChecks,
        }

        // Clean builds of fixed PX4 tags. The integer fingerprint is the eight wire bytes read little-endian.
        private static readonly (uint Version, ulong Fingerprint, Px4SourceSensorProfile Profile, Px4StorageFormat Storage, uint SourceTag)[] Px4SourcePinnedBuilds =
        {
            (0x00000000u, 0x401d35677f63276bUL, Px4SourceSensorProfile.FirstSelfTest, Px4StorageFormat.Sdlog2, 0x010000), // 1.0.0
            (0x00000000u, 0x8580ac0155215ae0UL, Px4SourceSensorProfile.FirstSelfTest, Px4StorageFormat.Sdlog2, 0x010001), // 1.0.1
            (0x00000000u, 0x3da175b3fbd9f912UL, Px4SourceSensorProfile.FirstSelfTestWithPrimary, Px4StorageFormat.Log, 0x010100), // 1.1.0
            (0x00000000u, 0x01ad87dd2b07b3a5UL, Px4SourceSensorProfile.FirstSelfTestWithPrimary, Px4StorageFormat.Log, 0x010101), // 1.1.1
            (0x00000000u, 0x01af28b38dd2de5aUL, Px4SourceSensorProfile.FirstSelfTestWithPrimary, Px4StorageFormat.Log, 0x010102), // 1.1.2
            (0x00000000u, 0x35e3335be8092d14UL, Px4SourceSensorProfile.FirstSelfTestWithPrimary, Px4StorageFormat.Log, 0x010103), // 1.1.3
            (0x00000000u, 0x5efe0afb013e9e28UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox, 0x010200), // 1.2.0
            (0x19df7b8fu, 0x9024011151aa6a43UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox, 0x010301), // 1.3.1
            (0x00000000u, 0x031f6eec8db20077UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox, 0x010303), // 1.3.3
            (0x00000000u, 0xb1528008f66a9239UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox, 0x010304), // 1.3.4
            (0xffffffffu, 0x76c8fda044e91fb9UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox | Px4StorageFormat.Logger, 0x010401), // 1.4.1
            (0xffffffffu, 0x45152f676497d8e4UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox | Px4StorageFormat.Logger, 0x010402), // 1.4.2
            (0xffffffffu, 0xdd2aa06805e0c9dfUL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox | Px4StorageFormat.Logger, 0x010403), // 1.4.3
            (0xffffffffu, 0x0c2aa165feee1cb4UL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox | Px4StorageFormat.Logger, 0x010404), // 1.4.4
            (0xffffffffu, 0x5182108f9261b12eUL, Px4SourceSensorProfile.AccelTestWithResult, Px4StorageFormat.Blackbox | Px4StorageFormat.Logger, 0x010500), // 1.5.0
            (0x010501ffu, 0xc2b6381759546f70UL, Px4SourceSensorProfile.ImuBias, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010501), // 1.5.1
            (0x010502ffu, 0xb0ee5256d5ea0f40UL, Px4SourceSensorProfile.ImuBias, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010502), // 1.5.2
            (0x010504ffu, 0x40402fe31f54940fUL, Px4SourceSensorProfile.ImuBias, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010504), // 1.5.4
            (0x010505ffu, 0x00334ad76d03b5abUL, Px4SourceSensorProfile.ImuBias, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010505), // 1.5.5
            (0x010602ffu, 0x5cbaaa633b19bc19UL, Px4SourceSensorProfile.ImuConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010602), // 1.6.2
            (0x010603ffu, 0x339b829695ec5f69UL, Px4SourceSensorProfile.ImuConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010603), // 1.6.3
            (0x010604ffu, 0x48be61160d43978eUL, Px4SourceSensorProfile.ImuConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010604), // 1.6.4
            (0x010605ffu, 0xf160743df40b9dccUL, Px4SourceSensorProfile.ImuConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010605), // 1.6.5
            (0x010701ffu, 0xe8624f8afe6199faUL, Px4SourceSensorProfile.CompassConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010701), // 1.7.1
            (0x010702ffu, 0x7dab5d438027c0b4UL, Px4SourceSensorProfile.CompassConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010702), // 1.7.2
            (0x010703ffu, 0x50bd148f53f1aecaUL, Px4SourceSensorProfile.CompassConsistency, Px4StorageFormat.Blackbox | Px4StorageFormat.BlackboxMissingCard | Px4StorageFormat.Logger, 0x010703), // 1.7.3
            (0x010a02ffu, 0xb135c69db2000000UL, Px4SourceSensorProfile.HashNumbered, Px4StorageFormat.Logger, 0x010a02), // 1.10.2
            (0x010c00ffu, 0x9524e8ec03000000UL, Px4SourceSensorProfile.SplitSensorChecks, Px4StorageFormat.Logger, 0x010c00), // 1.12.0
            (0x010e00ffu, 0xb8c541dd72000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010e00), // 1.14.0
            (0x010e01ffu, 0xbeb834af2b000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010e01), // 1.14.1
            (0x010e02ffu, 0x9687324778000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010e02), // 1.14.2
            (0x010e03ffu, 0x1dacb4cdef000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010e03), // 1.14.3
            (0x010e04ffu, 0x1555f2bd22000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010e04), // 1.14.4
            (0x010f01ffu, 0x93eef0c787000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010f01), // 1.15.1
            (0x010f02ffu, 0x4817c0618a000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010f02), // 1.15.2
            (0x010f03ffu, 0x8017135965000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x010f03), // 1.15.3
            (0x011001ffu, 0x94cb201279000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x011001), // 1.16.1 (clean tagged build)
            (0x011001c0u, 0x94cb201279000000UL, Px4SourceSensorProfile.Modern, Px4StorageFormat.LoggerWithTab, 0x011001), // 1.16.1-rc2 (published FMUv6C/FMUv6X artifacts)
        };

        private static int FindPx4SourcePinnedRelease(uint version, byte[] hash)
        {
            ulong fingerprint = 0;
            for (int i = 0; i < hash.Length; i++)
                fingerprint |= (ulong)hash[i] << (8 * i);

            for (int i = 0; i < Px4SourcePinnedBuilds.Length; i++)
            {
                var build = Px4SourcePinnedBuilds[i];
                if (build.Version == version && build.Fingerprint == fingerprint)
                    return FirstPx4SourcePinnedRelease + i;
            }

            return 0;
        }

        private static bool IsPx4SourcePinnedRelease(int version)
            => version >= FirstPx4SourcePinnedRelease &&
               version < FirstPx4SourcePinnedRelease + Px4SourcePinnedBuilds.Length;

        private static bool IsPx4DisplayRelease(int version) => IsPx4(version) || IsEarlierPx4HealthCheckRelease(version) ||
                                                               IsPx4LegacySensorRelease(version) ||
                                                               IsPx4EarlySensorRelease(version) || IsPx4FullFingerprintRelease(version) ||
                                                               IsPx4SourcePinnedRelease(version);
        private static bool MatchesFirmwareFamily(Family family, int version)
        {
            // Recorded DEV/RC identities are accepted only by Mark's replay branch.
            if (IsRecordedPx4(version)) return false;
            switch (version)
            {
                case 0: return false;
                case ArduPilot472: return family == Family.Plane || family == Family.Rover;
                case Tracker471: return family == Family.Tracker;
                default: return family == (IsPx4DisplayRelease(version) ? Family.Px4 : Family.Plane);
            }
        }

        private static Family HeartbeatFamily(MAVLink.mavlink_heartbeat_t heartbeat)
        {
            if (heartbeat.autopilot == (byte)MAVLink.MAV_AUTOPILOT.PX4) return Family.Px4;
            if (heartbeat.autopilot != (byte)MAVLink.MAV_AUTOPILOT.ARDUPILOTMEGA) return Family.Unknown;
            switch ((MAVLink.MAV_TYPE)heartbeat.type)
            {
                case MAVLink.MAV_TYPE.FIXED_WING: return Family.Plane;
                // Queue early replay rows for the aircraft-specific catalog without
                // inheriting the general multicopter list rules.
                case MAVLink.MAV_TYPE.COAXIAL:
                case MAVLink.MAV_TYPE.HELICOPTER:
                    return Family.RotorcraftStartup;
                case MAVLink.MAV_TYPE.QUADROTOR:
                case MAVLink.MAV_TYPE.TRICOPTER:
                case MAVLink.MAV_TYPE.HEXAROTOR:
                case MAVLink.MAV_TYPE.OCTOROTOR:
                    return Family.Copter;
                case MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR:
                case MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR:
                case MAVLink.MAV_TYPE.VTOL_TILTROTOR:
                    return Family.Plane;
                case MAVLink.MAV_TYPE.GROUND_ROVER: return Family.Rover;
                case MAVLink.MAV_TYPE.ANTENNA_TRACKER: return Family.Tracker;
                default: return Family.Unknown;
            }
        }

        internal void Observe(List<(DateTime time, string message, byte severity)> list, MAVLink.MAVLinkMessage packet)
        {
            lock (list)
            {
                var s = states.GetValue(list, ignored => new State());
                if (packet.msgid == (uint)MAVLink.MAVLINK_MSG_ID.HEARTBEAT)
                {
                    var hb = packet.ToStructure<MAVLink.mavlink_heartbeat_t>();
                    if (hb.autopilot == (byte)MAVLink.MAV_AUTOPILOT.PX4 && hb.type != (byte)MAVLink.MAV_TYPE.QUADROTOR)
                        s.SawOtherPx4Vehicle = true;
                    var family = HeartbeatFamily(hb);
                    if (s.Heartbeat == Family.Px4 && family == Family.Px4 && s.HeartbeatType != hb.type)
                        s.Px4VehicleConflict = true;
                    bool reviewedOnly = family == Family.RotorcraftStartup ||
                                        (family == Family.Copter && hb.type != (byte)MAVLink.MAV_TYPE.QUADROTOR) ||
                                        (family == Family.Plane && hb.type != (byte)MAVLink.MAV_TYPE.FIXED_WING);
                    if (family == Family.Unknown || (s.Heartbeat != Family.Unknown &&
                        (s.Heartbeat != family || ((s.ReviewedArduPilotOnly || reviewedOnly) && s.HeartbeatType != hb.type))))
                    {
                        s.Conflict = true;
                    }
                    else
                    {
                        s.Heartbeat = family;
                        s.HeartbeatType = hb.type;
                        s.ReviewedArduPilotOnly = reviewedOnly;
                    }
                }
                else
                {
                    var ver = packet.ToStructure<MAVLink.mavlink_autopilot_version_t>();
                    var hash = ver.flight_custom_version;
                    int version = 0;
                    if (hash != null && hash.Length == 8)
                    {
                        var ascii = Encoding.ASCII.GetString(hash);
                        if (ver.flight_sw_version == 0x040703ff && ascii == "d9c5097c") version = 1;
                        else if (ver.flight_sw_version == 0x040203ff && ascii == "55685c43") version = 3;
                        else if (ver.flight_sw_version == 0x040603ff && ascii == "3fc7011a") version = 4;
                        else if (ver.flight_sw_version == 0x040404ff && ascii == "16b78382") version = 7;
                        else if (ver.flight_sw_version == 0x040507ff && ascii == "0358a9c2") version = 8;
                        else if (ver.flight_sw_version == 0x040702ff && ascii == "fb773567") version = ArduPilot472;
                        else if (ver.flight_sw_version == 0x040701ff && ascii == "dbe79216") version = Tracker471;
                        else if (ver.flight_sw_version == 0x010f04ff &&
                                 BinaryPrefix(hash, 0xff, 0x07, 0x04, 0xc4, 0x99)) version = 9;
                        else if (ver.flight_sw_version == 0x011200ff &&
                                 BinaryPrefix(hash, 0xd6, 0xf1, 0xdd, 0x5a, 0x93)) version = 2;
                        else if (ver.flight_sw_version == 0x011002ff &&
                                 BinaryPrefix(hash, 0xfc, 0x5f, 0x45, 0xf0, 0x54)) version = 5;
                        else if (ver.flight_sw_version == 0x011100ff &&
                                 BinaryPrefix(hash, 0xc4, 0xd1, 0x2a, 0xf1, 0xd6)) version = 6;
                        else if (ver.flight_sw_version == 0x011000ff &&
                                 BinaryPrefix(hash, 0x57, 0x91, 0x53, 0xa3, 0x6e)) version = Px4Release1160;
                        else if (ver.flight_sw_version == 0x010f00ff &&
                                 BinaryPrefix(hash, 0x78, 0xb6, 0x63, 0xe7, 0x30)) version = Px4Release1150;
                        else if (ver.flight_sw_version == 0x010d03ff &&
                                 BinaryPrefix(hash, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c)) version = Px4Release1133;
                        else if (ver.flight_sw_version == 0x010d02ff &&
                                 BinaryPrefix(hash, 0xbf, 0x09, 0x2a, 0xa1, 0x46)) version = Px4Release1132;
                        else if (ver.flight_sw_version == 0x010d01ff &&
                                 BinaryPrefix(hash, 0xec, 0xe2, 0x29, 0x7f, 0xdc)) version = Px4Release1131;
                        else if (ver.flight_sw_version == 0x010d00ff &&
                                 BinaryPrefix(hash, 0x14, 0xc4, 0xcb, 0x23, 0x68)) version = Px4Release1130;
                        else if (ver.flight_sw_version == 0x010c03ff &&
                                 BinaryPrefix(hash, 0x66, 0xda, 0x18, 0x89, 0x2e)) version = Px4Release123;
                        else if (ver.flight_sw_version == 0x010c02ff &&
                                 BinaryPrefix(hash, 0x0d, 0x2f, 0x51, 0x0b, 0xba)) version = Px4Release122;
                        else if (ver.flight_sw_version == 0x010c01ff &&
                                 BinaryPrefix(hash, 0x71, 0x56, 0xfd, 0x82, 0x16)) version = Px4Release121;
                        else if (ver.flight_sw_version == 0x010900ff &&
                                 BinaryPrefix(hash, 0x70, 0x49, 0xcd, 0x48, 0xea)) version = Px4Release190;
                        else if (ver.flight_sw_version == 0x010901ff &&
                                 BinaryPrefix(hash, 0xd0, 0x50, 0x86, 0xdb, 0xf8)) version = Px4Release191;
                        else if (ver.flight_sw_version == 0x010902ff &&
                                 BinaryPrefix(hash, 0x1d, 0x87, 0x05, 0x69, 0x10)) version = Px4Release192;
                        else if (ver.flight_sw_version == 0x010a00ff &&
                                 BinaryPrefix(hash, 0xc8, 0xc2, 0xaa, 0x6f, 0x4f)) version = Px4Release1100;
                        else if (ver.flight_sw_version == 0x010a01ff &&
                                 BinaryPrefix(hash, 0xb3, 0xc2, 0x16, 0xf0, 0xe0)) version = Px4Release1101;
                        else if (ver.flight_sw_version == 0x010b00ff &&
                                 BinaryPrefix(hash, 0xa9, 0x03, 0x09, 0xdb, 0x71)) version = Px4Release1110;
                        else if (ver.flight_sw_version == 0x010b01ff &&
                                 BinaryPrefix(hash, 0x82, 0x8d, 0xf1, 0xcb, 0x9f)) version = Px4Release1111;
                        else if (ver.flight_sw_version == 0x010b02ff &&
                                 BinaryPrefix(hash, 0xed, 0x77, 0x82, 0xab, 0x97)) version = Px4Release1112;
                        else if (ver.flight_sw_version == 0x010b03ff &&
                                 BinaryPrefix(hash, 0xed, 0xc5, 0x4b, 0x27, 0xa6)) version = Px4Release1113;
                        else if (ver.flight_sw_version == 0x010700ff &&
                                 FullBinaryFingerprint(hash, 0xea, 0xc1, 0x09, 0x61, 0xbb, 0x08, 0xdb, 0xcb)) version = Px4Release170;
                        else if (ver.flight_sw_version == 0x010800ff &&
                                 FullBinaryFingerprint(hash, 0xae, 0xad, 0xe3, 0xf3, 0x3c, 0x3b, 0x44, 0x96)) version = Px4Release180;
                        else if (ver.flight_sw_version == 0x010801ff &&
                                 FullBinaryFingerprint(hash, 0x21, 0x93, 0xa2, 0xfc, 0xad, 0x24, 0xaa, 0x82)) version = Px4Release181;
                        else if (ver.flight_sw_version == 0x010802ff &&
                                 FullBinaryFingerprint(hash, 0x3d, 0x12, 0x77, 0x52, 0xcd, 0xba, 0x3b, 0xf1)) version = Px4Release182;
                        else version = FindPx4SourcePinnedRelease(ver.flight_sw_version, hash);
                        if (version == 0 && packet.sysid != 0 && packet.compid == 1)
                            version = RecordedPx4Build(ver);
                    }
                    // These pins already check all eight bytes in the layout of the fixed sender.
                    if (IsPx4DisplayRelease(version) && !IsPx4FullFingerprintRelease(version) &&
                        !IsPx4SourcePinnedRelease(version) &&
                        (hash[0] != 0 || hash[1] != 0 || hash[2] != 0))
                        s.UnconfirmedVoiceVendor = true;
                    if (version == 0 || (s.Version != 0 && s.Version != version)) s.Conflict = true;
                    else s.Version = version;
                }
            }
        }

        private static bool BinaryPrefix(byte[] hash, byte b3, byte b4, byte b5, byte b6, byte b7)
            => hash[3] == b3 && hash[4] == b4 && hash[5] == b5 && hash[6] == b6 && hash[7] == b7;

        private static bool FullBinaryFingerprint(byte[] hash, byte b0, byte b1, byte b2, byte b3, byte b4, byte b5, byte b6, byte b7)
            => hash[0] == b0 && hash[1] == b1 && hash[2] == b2 && BinaryPrefix(hash, b3, b4, b5, b6, b7);

        // ArduPlane 4.6.3 (3fc7011a), AP_NavEKF3_Control.cpp sends INFO with the active IMU index.
        private const string Plane463Imu1OriginText = "EKF3 IMU1 origin set";

        private static string Px4BatteryText(int version) => version == 9 ? "Battery 1 disconnected\t" : "Battery 1 missing\t";

        // Fixed official release banners only. The preexisting version proof must
        // match the exact banner from the same receiver generation before use.
        private static bool IsPlaneReleaseBanner(int version, string raw, byte severity)
        {
            if (severity != 6) return false;
            switch (version)
            {
                case 7: return raw == "ArduPlane V4.4.4 (16b78382)";
                case 8: return raw == "ArduPlane V4.5.7 (0358a9c2)";
                case 4: return raw == "ArduPlane V4.6.3 (3fc7011a)";
                case 1: return raw == "ArduPlane V4.7.3 (d9c5097c)";
                default: return false;
            }
        }

        private static bool IsPinnedDiagnostic(State s, string raw, byte severity)
        {
            return (s.Version == 1 && severity == 4 && raw == PlaneLogFull) ||
                   (IsPinnedPx4Quadrotor(s) && severity == 2 && raw == Px4MagTypeInvalid);
        }

        private static bool IsPinnedPx4Quadrotor(State s) =>
            s.Version == 6 && !s.SawOtherPx4Vehicle && !s.UnconfirmedVoiceVendor;

        // PX4 v1.17.0 estimatorCheck.cpp publishes these exact legacy STATUSTEXT messages.
        private static bool IsPx4EstimatorNotice(State s, string raw, byte severity) =>
            IsPinnedPx4Quadrotor(s) &&
            ((raw == Px4GnssFusionStarted && severity == (byte)MAVLink.MAV_SEVERITY.INFO) ||
             (severity == (byte)MAVLink.MAV_SEVERITY.WARNING &&
              (raw == Px4GnssFusionStopped || raw == Px4LowPositionAccuracy || IsPx4GnssPreflight(raw, "Preflight: "))) ||
             (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL &&
              (Px4EstimatorCriticalNotices.Contains(raw) || IsPx4GnssPreflight(raw, "Preflight Fail: "))));

        private static bool IsPx4GnssPreflight(string raw, string prefix) =>
            raw != null && raw.StartsWith(prefix, StringComparison.Ordinal) &&
            Px4GnssPreflightReasons.Contains(raw.Substring(prefix.Length));

        private static bool IsPlaneGps2Detection(int version, string raw, byte severity) =>
            version == 1 && severity == 6 && raw == PlaneGps2UbloxDetection;

        private static bool IsPinnedPlaneInfo(int version, string raw, byte severity) =>
            version == 1 && severity == (byte)MAVLink.MAV_SEVERITY.INFO &&
            (raw == "Barometer 1 calibration complete" || raw == "u-blox supports L5 Band");

        // These releases share the INFO serial probe template in AP_GPS/GPS_Backend.cpp.
        private static Func<string> UbloxProbeTranslation(State state, string raw, byte severity)
        {
            bool pinnedProbe = state.Version == 1 || state.Version == Tracker471 ||
                               (state.Version == ArduPilot472 && state.Heartbeat == Family.Rover);
            if (!pinnedProbe || severity != (byte)MAVLink.MAV_SEVERITY.INFO || raw == null)
                return null;

            var match = UbloxProbe.Match(raw);
            if (!match.Success) return null;

            string receiver = match.Groups[1].Value;
            string baud = match.Groups[2].Value;
            return () =>
            {
                var translated = UiText.Format($"GPS {receiver}: probing for u-blox at {baud} baud");
                return translated == raw ? null : translated;
            };
        }

        private static Func<string> ArduPilotListTranslation(State state, string raw, byte severity)
        {
            if (state.Version != 1 && state.Version != ArduPilot472 && state.Version != Tracker471)
                return null;

            // AP_Airspeed reports the observed sensor 1 start/completion on the verified Plane builds.
            bool planeAirspeed = state.Heartbeat == Family.Plane &&
                                 (raw == Airspeed1CalibrationStarted || raw == Airspeed1Calibrated);
            // AP_AHRS reports the active backend at INFO. Review only the two observed choices.
            bool known = (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL && raw == AccelCalibrationPreArm) ||
                         (severity == (byte)MAVLink.MAV_SEVERITY.INFO &&
                          (raw == AhrsDcmActive || raw == AhrsEkf3Active || planeAirspeed));
            if (!known)
                return null;

            return () =>
            {
                var translated = UiText.Translate(raw);
                return translated == raw ? null : translated;
            };
        }

        // AP_Baro reports field elevation on the verified Plane/Rover builds; Rover reports its own HOME.
        private static Func<string> FieldHomeTranslation(State state, string raw, byte severity)
        {
            if ((state.Version != 1 && state.Version != ArduPilot472) ||
                severity != (byte)MAVLink.MAV_SEVERITY.INFO || raw == null)
                return null;

            var match = FieldElevation.Match(raw);
            if (match.Success)
            {
                string elevation = match.Groups[1].Value;
                return () =>
                {
                    var translated = UiText.Format($"Field Elevation Set: {elevation}m");
                    return translated == raw ? null : translated;
                };
            }

            if (state.Heartbeat != Family.Rover) return null;
            match = RoverHome.Match(raw);
            if (!match.Success) return null;

            // The firmware formatter can emit fewer fractional digits than requested.
            string latitude = match.Groups[1].Value;
            string longitude = match.Groups[2].Value;
            string altitude = match.Groups[3].Value;
            if (Math.Abs(decimal.Parse(latitude, CultureInfo.InvariantCulture)) > 90m ||
                Math.Abs(decimal.Parse(longitude, CultureInfo.InvariantCulture)) > 180m)
                return null;

            return () =>
            {
                var translated = UiText.Format($"Set HOME to {latitude} {longitude} at {altitude}m");
                return translated == raw ? null : translated;
            };
        }

        // The pinned ArduPlane radio.cpp and events.cpp send these RC transitions at WARNING.
        private static Func<string> PlaneRcFailsafeTranslation(State state, string raw, byte severity)
        {
            if (state.Heartbeat != Family.Plane || (state.Version != 1 && state.Version != ArduPilot472) ||
                severity != (byte)MAVLink.MAV_SEVERITY.WARNING || raw == null)
                return null;

            if (raw == "Throttle failsafe on" || raw == "Throttle failsafe off")
            {
                return () =>
                {
                    var translated = UiText.Translate(raw);
                    return translated == raw ? null : translated;
                };
            }

            const string shortPrefix = "RC Short Failsafe: switched to ";
            const string longPrefix = "RC Long Failsafe On: switched to ";
            bool shortNotice = raw.StartsWith(shortPrefix, StringComparison.Ordinal);
            if (!shortNotice && !raw.StartsWith(longPrefix, StringComparison.Ordinal))
                return null;

            // A short event reports a changed mode; a long event can also report the current mode.
            var mode = raw.Substring(shortNotice ? shortPrefix.Length : longPrefix.Length);
            if (!(shortNotice ? PlaneShortFailsafeModes : PlaneLongFailsafeModes).Contains(mode))
                return null;

            return () =>
            {
                var translated = shortNotice
                    ? UiText.Format($"RC Short Failsafe: switched to {mode}")
                    : UiText.Format($"RC Long Failsafe On: switched to {mode}");
                return translated == raw ? null : translated;
            };
        }

        private static string Ekf3TiltAlignmentSuffix(int version, string message, byte severity)
        {
            // ArduPilot d9c5097c, AP_NavEKF3_Control.cpp, checkAttitudeAlignmentStatus():
            // INFO, unsigned IMU index. Review only the exact spellings for indices 0-2.
            if (version != 1 || severity != (byte)MAVLink.MAV_SEVERITY.INFO || message == null)
                return null;
            const string prefix = "EKF3 IMU";
            const string suffix = " tilt alignment complete";
            if (message.Length != prefix.Length + 1 + suffix.Length ||
                !message.StartsWith(prefix, StringComparison.Ordinal) ||
                !message.EndsWith(suffix, StringComparison.Ordinal))
                return null;

            char index = message[prefix.Length];
            return index >= '0' && index <= '2' ? "EKF3 IMU" + index + " 倾斜对准完成" : null;
        }

        // Called only once the receiver has an entire, same-severity sequence.
        internal void MarkAssembled(List<(DateTime time, string message, byte severity)> list, MAVLink.MAVLinkMessage packet,
            MAVLink.mavlink_statustext_t text, (DateTime time, string message, byte severity) row, bool fromLogPlayback)
        {
            if (packet.header != 253 || text.id == 0 || !TryGetVerifiedState(list, out var state))
                return;

            var translation = state.Heartbeat == Family.Px4 ? ReviewedStatusTextTranslation(state, row.message, row.severity) : null;
            if (translation == null && fromLogPlayback)
                translation = Px413DistanceReplayTranslation(state, row.message, row.severity) ??
                    Px4SensorVoterReplayTranslation(state, row.message, row.severity) ??
                    Px4SeptentrioReplayTranslation(state, row.message, row.severity) ??
                    Px4HardwareStorageReplayTranslation(state, row.message, row.severity) ??
                    HistoricalPx4SdCardReplayTranslation(state, row.message, row.severity, assembled: true) ??
                    HistoricalPx4ElectricalReplayTranslation(state, row.message, row.severity) ??
                    HistoricalPx4LinkReplayTranslation(state, row.message, row.severity) ??
                    HistoricalPx4EstimatorReplayTranslation(state, row.message, row.severity) ??
                    HistoricalPx4HealthReplayTranslation(state, row.message, row.severity);
            if (translation != null ||
                (row.message == Px4PositionFailsafeThreshold && IsPx4EstimatorNotice(state, row.message, row.severity)))
                RememberRow(state, row, translation);
        }

        internal void Mark(List<(DateTime time, string message, byte severity)> list, MAVLink.MAVLinkMessage packet,
            MAVLink.mavlink_statustext_t text, (DateTime time, string message, byte severity) row, bool fromLogPlayback)
        {
            if (text.chunk_seq != 0 || packet.payloadlength < 2 ||
                (packet.header == 254 && packet.payloadlength != 51) ||
                !states.TryGetValue(list, out var s) || s.Conflict)
                return;
            bool recorded = IsRecordedPx4(s.Version);
            if (recorded && (!fromLogPlayback || packet.sysid == 0 || packet.compid != 1)) return;
            bool heartbeatOnly = fromLogPlayback && IsPx4HeartbeatOnly(s);
            var reviewedList = recorded
                ? RecordedPx4Translation(s, row.message, row.severity)
                : heartbeatOnly
                ? Px4HeartbeatOnlyReplayTranslation(s, row.message, row.severity)
                : ReviewedStatusTextTranslation(s, row.message, row.severity) ??
                  (fromLogPlayback ? Px4StockReplayListTranslation(s, row.message, row.severity) : null);
            if (reviewedList == null && (s.ReviewedArduPilotOnly || !MatchesFirmwareFamily(s.Heartbeat, s.Version))) return;

            bool diagnostic = IsPinnedDiagnostic(s, row.message, row.severity);
            bool gps2Detection = IsPlaneGps2Detection(s.Version, row.message, row.severity);
            bool pinnedPlaneInfo = IsPinnedPlaneInfo(s.Version, row.message, row.severity);
            var listTranslation = reviewedList ??
                                  ArduPilotListTranslation(s, row.message, row.severity) ??
                                  FieldHomeTranslation(s, row.message, row.severity) ??
                                  PlaneRcFailsafeTranslation(s, row.message, row.severity) ??
                                  UbloxProbeTranslation(s, row.message, row.severity);
            bool px4EstimatorNotice = IsPx4EstimatorNotice(s, row.message, row.severity);
            // PX4 assigns an ID even to a single, NUL-terminated first chunk.
            bool px4FirstChunk = (IsPx4DisplayRelease(s.Version) || heartbeatOnly || recorded) && packet.header == 253 &&
                                 (diagnostic || px4EstimatorNotice || reviewedList != null);
            if (text.id != 0 && !px4FirstChunk) return;
            var length = Math.Min(50, packet.payloadlength - 1);
            var start = packet.headerlength + 1;
            var end = Array.IndexOf(packet.buffer, (byte)0, start, length);
            if (end < 0 && !(packet.header == 253 && length < 50)) return;
            if ((diagnostic || gps2Detection || pinnedPlaneInfo || px4EstimatorNotice || listTranslation != null) && end >= 0)
            {
                for (int i = end + 1; i < start + length; i++)
                    if (packet.buffer[i] != 0) return;
            }
            try
            {
                if (StrictUtf8.GetString(packet.buffer, start, end < 0 ? length : end - start) != row.message) return;
            }
            catch (DecoderFallbackException) { return; }

            // Keep only known supported raw literals, never translated text at receive time.
            bool known = IsPx4(s.Version)
                ? row.message == Px4BatteryText(s.Version) && row.severity == 2
                : s.Heartbeat == Family.Plane && s.Version != ArduPilot472 &&
                  ((row.message == "EKF3 IMU0 origin set" && (s.Version == 1 || row.severity == 6)) ||
                   (s.Version == 1 && row.message == "GPS 1: detected u-blox") ||
                   Ekf3TiltAlignmentSuffix(s.Version, row.message, row.severity) != null ||
                   (s.Version == 4 && row.severity == (byte)MAVLink.MAV_SEVERITY.INFO &&
                    row.message == Plane463Imu1OriginText) ||
                   (s.Version == 7 && row.severity == 5 && row.message == Plane444CrashDumpSaved) ||
                   IsPlaneReleaseBanner(s.Version, row.message, row.severity));
            if (!known && !diagnostic && !gps2Detection && !pinnedPlaneInfo && !px4EstimatorNotice && listTranslation == null)
                return;
            if (heartbeatOnly)
                RememberRow(s, row, () => IsPx4HeartbeatOnly(s) ? listTranslation() : null);
            else
                RememberRow(s, row, listTranslation);
        }

        private bool TryGetVerifiedState(List<(DateTime time, string message, byte severity)> list, out State state)
            => states.TryGetValue(list, out state) && MatchesFirmwareFamily(state.Heartbeat, state.Version) && !state.Conflict;

        private static void RememberRow(State s, (DateTime time, string message, byte severity) row,
            Func<string> listTranslation = null)
        {
            // Only the message list uses the composite key. Keep the original single-use
            // token check for non-list consumers.
            s.ListRows.Remember(row, listTranslation, reviewed: false);
            if (s.Rows.TryGetValue(row.message, out var existing))
            {
                existing.Time = DateTime.MinValue; // unexpectedly reused token
                return;
            }
            s.Rows.Add(row.message, new Row { Time = row.time, Severity = row.severity, Translation = listTranslation });
        }

        internal bool AwaitingArduPilotVersion(List<(DateTime time, string message, byte severity)> list)
        {
            lock (list)
                return states.TryGetValue(list, out var state) && !state.Conflict && state.Version == 0 &&
                    (state.Heartbeat == Family.Copter || state.Heartbeat == Family.RotorcraftStartup ||
                     state.Heartbeat == Family.Plane || state.Heartbeat == Family.Rover);
        }

        internal void RememberReviewed(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row, Func<string> translation)
        {
            lock (list)
            {
                states.GetValue(list, _ => new State()).ListRows.Remember(row, translation, reviewed: true);
            }
        }

        internal string ReviewedSuffix(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row)
        {
            lock (list)
            {
                if (row.message == null || !states.TryGetValue(list, out var state)) return null;
                return state.ListRows.Find(row)?.Reviewed?.Invoke();
            }
        }

        internal string VoiceSuffix(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row)
        {
            lock (list)
            {
                if (!states.TryGetValue(list, out var state)) return null;
                if (IsRecordedPx4(state.Version) || IsPx4HeartbeatOnly(state) ||
                    PlaneRcFailsafeTranslation(state, row.message, row.severity) != null)
                    return GetSuffix(list, row, includePx4EstimatorNotices: false, includeListTranslation: true);

                bool battery = IsPx4(state.Version) && !state.UnconfirmedVoiceVendor &&
                               row.message == Px4BatteryText(state.Version);
                if (!battery && !IsPinnedDiagnostic(state, row.message, row.severity) &&
                    !IsPx4EstimatorNotice(state, row.message, row.severity)) return null;
                return GetSuffix(list, row, includePx4EstimatorNotices: true);
            }
        }

        internal string Suffix(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row)
            => GetSuffix(list, row, includePx4EstimatorNotices: false);

        internal string ListSuffix(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row)
            => GetSuffix(list, row, includePx4EstimatorNotices: true, forList: true);

        private string GetSuffix(List<(DateTime time, string message, byte severity)> list,
            (DateTime time, string message, byte severity) row, bool includePx4EstimatorNotices,
            bool includeListTranslation = false, bool forList = false)
        {
            lock (list)
            {
                if (row.message == null || !states.TryGetValue(list, out var s) || s.Conflict) return null;
                if (forList)
                {
                    var entry = s.ListRows.Find(row);
                    if (entry == null || !entry.Marked) return null;
                    if (entry.Translation != null) return entry.Translation();
                }
                else
                {
                    if (!s.Rows.TryGetValue(row.message, out var proof) || proof.Time != row.time ||
                        proof.Severity != row.severity) return null;
                    if (includeListTranslation && proof.Translation != null)
                        return proof.Translation();
                }

                if (s.ReviewedArduPilotOnly) return null;

                if (IsPinnedDiagnostic(s, row.message, row.severity) ||
                    (includePx4EstimatorNotices && IsPx4EstimatorNotice(s, row.message, row.severity)))
                {
                    var translated = UiText.Translate(row.message);
                    return translated == row.message ? null : translated;
                }
                if (IsPx4(s.Version))
                    return row.message == Px4BatteryText(s.Version) ? (s.Version == 9 ? "1 号电池已断开" : "未检测到 1 号电池") : null;
                if (s.Version == 7 && row.severity == 5 && row.message == Plane444CrashDumpSaved)
                {
                    var translated = UiText.Translate(Plane444CrashDumpSaved);
                    return string.Equals(translated, row.message, StringComparison.Ordinal) ? null : translated;
                }
                if (IsPlaneReleaseBanner(s.Version, row.message, row.severity))
                {
                    var translated = UiText.Translate(row.message);
                    return string.Equals(translated, row.message, StringComparison.Ordinal) ? null : translated;
                }
                if (IsPlaneGps2Detection(s.Version, row.message, row.severity) ||
                    IsPinnedPlaneInfo(s.Version, row.message, row.severity))
                {
                    var translated = UiText.Translate(row.message);
                    return string.Equals(translated, row.message, StringComparison.Ordinal) ? null : translated;
                }
                if (row.message == "GPS 1: detected u-blox") return "检测到 GPS 1：u-blox";
                if (row.message == "EKF3 IMU0 origin set") return "EKF3 IMU0 原点已设置";
                if (s.Version == 4 && row.message == Plane463Imu1OriginText) return "EKF3 IMU1 原点已设置";
                return Ekf3TiltAlignmentSuffix(s.Version, row.message, row.severity);
            }
        }
    }
}
