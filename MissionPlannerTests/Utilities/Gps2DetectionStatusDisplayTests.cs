using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class Gps2DetectionStatusDisplayTests
    {
        // The proof recorder is internal to the receiver; exercise it without opening a port.
        private sealed class Fixture
        {
            private readonly Type type;
            private readonly object context;
            private readonly MAVLink.MavlinkParse codec = new MAVLink.MavlinkParse();
            internal readonly List<(DateTime time, string message, byte severity)> Rows =
                new List<(DateTime time, string message, byte severity)>();

            internal Fixture(byte? autopilot = 3, byte vehicle = 1, string hash = "d9c5097c",
                uint version = 0x040703ff, byte[] binaryHash = null)
            {
                const string typeName = "MissionPlanner.MessageDisplayContext";
                type = typeof(Fixture).Assembly.GetType(typeName) ??
                    typeof(MissionPlanner.MAVLinkInterface).Assembly.GetType(typeName, true);
                context = Activator.CreateInstance(type, true);
                if (autopilot.HasValue)
                    ObserveHeartbeat(autopilot.Value, vehicle);
                if (hash != null || binaryHash != null)
                    Call("Observe", Rows, Packet(MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION,
                        new MAVLink.mavlink_autopilot_version_t {
                            flight_sw_version = version, flight_custom_version = binaryHash ?? Encoding.ASCII.GetBytes(hash),
                            middleware_custom_version = new byte[8], os_custom_version = new byte[8], uid2 = new byte[18]
                        }));
            }

            private MAVLink.MAVLinkMessage Packet(MAVLink.MAVLINK_MSG_ID id, object payload)
                => new MAVLink.MAVLinkMessage(codec.GenerateMAVLinkPacket20(id, payload, sysid: 1, compid: 1));

            internal void ObserveHeartbeat(byte autopilot, byte vehicle)
                => Call("Observe", Rows, Packet(MAVLink.MAVLINK_MSG_ID.HEARTBEAT,
                    new MAVLink.mavlink_heartbeat_t { autopilot = autopilot, type = vehicle }));

            private object Call(string name, params object[] values)
                => type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(context, values);

            // Distinct wire rows must not share a timestamp just because the test runs within one clock tick.
            private DateTime NextRowTime() => new DateTime(2026, 11, 27, 2, 0, 0, DateTimeKind.Utc).AddTicks(Rows.Count);

            internal string Translate(string raw, byte severity = 6, ushort id = 0, byte sequence = 0,
                string packetText = null, bool listOnly = false, string expectedVoice = null)
            {
                var bytes = new byte[50];
                Encoding.UTF8.GetBytes(packetText ?? raw).CopyTo(bytes, 0);
                var text = new MAVLink.mavlink_statustext_t { text = bytes, severity = severity, id = id, chunk_seq = sequence };
                var packet = Packet(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, text);
                var row = (NextRowTime(), raw, severity);
                Rows.Add(row);
                Call("Mark", Rows, packet, packet.ToStructure<MAVLink.mavlink_statustext_t>(), row, false);
                Assert.AreEqual(row, Rows[Rows.Count - 1]);
                Assert.AreEqual(expectedVoice, Call("VoiceSuffix", Rows, row));
                var hud = (string)Call("Suffix", Rows, row);
                if (!listOnly) return hud;
                Assert.IsNull(hud);
                return (string)Call("ListSuffix", Rows, row);
            }
            internal string TranslateAssembled(string raw, byte severity, ushort id = 7)
            {
                var msg = new MAVLink.mavlink_statustext_t { severity = severity, id = id, chunk_seq = 1, text = new byte[50] };
                var row = (NextRowTime(), raw, severity);
                Rows.Add(row);
                Call("MarkAssembled", Rows, Packet(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, msg), msg, row, false);
                Assert.IsNull(Call("VoiceSuffix", Rows, row));
                Assert.IsNull(Call("Suffix", Rows, row));
                return (string)Call("ListSuffix", Rows, row);
            }

        }

        [TestMethod]
        public void UbloxProbePreservesReceiverAndAuditedBaudInMessagesOnly() => InCulture("zh-CN", () =>
        {
            var fixture = new Fixture();
            foreach (var receiver in new[] { "1", "2" })
            {
                foreach (var baud in new[] { "38400", "57600", "115200", "230400", "460800" })
                {
                    var raw = $"GPS {receiver}: probing for u-blox at {baud} baud";
                    Assert.AreEqual($"GPS {receiver}：以 {baud} baud 探测 u-blox", fixture.Translate(raw, listOnly: true));
                }
            }
            Assert.AreEqual(10, fixture.Rows.Count);
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () =>
                    Assert.IsNull(new Fixture().Translate("GPS 1: probing for u-blox at 230400 baud", listOnly: true)));
        });

        [TestMethod]
        public void UbloxProbeRequiresPinnedFirmwareAndCompleteMatchingInfo() => InCulture("zh-CN", () =>
        {
            const string raw = "GPS 1: probing for u-blox at 230400 baud";
            foreach (var fixture in new[]
            {
                new Fixture(autopilot: null), new Fixture(autopilot: 12), new Fixture(vehicle: 2),
                new Fixture(hash: null), new Fixture(hash: "fb773567", version: 0x040702ff),
                new Fixture(hash: "d9c50971"),
            })
                Assert.IsNull(fixture.Translate(raw, listOnly: true));

            var fixedWing = new Fixture();
            Assert.IsNull(fixedWing.Translate(raw, severity: 4, listOnly: true));
            Assert.IsNull(fixedWing.Translate(raw, id: 99, listOnly: true));
            Assert.IsNull(fixedWing.Translate(raw, sequence: 1, listOnly: true));
            Assert.IsNull(fixedWing.Translate(raw, packetText: raw + "\0x", listOnly: true));
            Assert.IsNull(fixedWing.Translate(raw, packetText: raw.Substring(0, raw.Length - 1), listOnly: true));
            foreach (var variant in new[]
            {
                raw.Replace("GPS 1", "GPS 3"), raw.Replace("230400", "0230400"), raw.Replace("230400", "9600"),
                raw.Replace("u-blox", "NMEA"), raw.Replace("baud", "Bps"), raw + " ",
                raw.Substring(0, raw.Length - 1), "GPS 1: specified as u-blox",
            })
                Assert.IsNull(fixedWing.Translate(variant, listOnly: true));
        });

        [TestMethod]
        public void UbloxProbeSupportsTheObservedRoverAndTrackerIdentities() => InCulture("zh-CN", () =>
        {
            const string raw = "GPS 1: probing for u-blox at 230400 baud";
            const string expected = "GPS 1：以 230400 baud 探测 u-blox";
            var rover = new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff);
            var tracker = new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff);
            Assert.AreEqual(expected, rover.Translate(raw, listOnly: true));
            Assert.AreEqual(expected, tracker.Translate(raw, listOnly: true));
            Assert.AreEqual("GPS 2：以 460800 baud 探测 u-blox",
                tracker.Translate("GPS 2: probing for u-blox at 460800 baud", listOnly: true));
            Assert.IsNull(rover.Translate(raw, severity: 4, listOnly: true));
            Assert.IsNull(tracker.Translate(raw, id: 99, listOnly: true));

            // Keep the preexisting Plane-only matcher separate from the shared catalog.
            Assert.IsNull(rover.Translate("EKF3 IMU0 origin set"));
            Assert.IsNull(tracker.Translate("EKF3 IMU0 origin set"));
            rover.ObserveHeartbeat(autopilot: 3, vehicle: 5);
            Assert.IsNull(rover.Translate(raw, listOnly: true));

            foreach (var other in new[]
            {
                new Fixture(vehicle: 5, hash: "fb773567", version: 0x040702ff),
                new Fixture(vehicle: 10, hash: "dbe79216", version: 0x040701ff),
                new Fixture(vehicle: 10, hash: "fb773567", version: 0x040701ff),
                new Fixture(vehicle: 5, hash: "dbe79217", version: 0x040701ff),
                new Fixture(vehicle: 10, hash: "d9c5097c", version: 0x040703ff),
                new Fixture(vehicle: 11, hash: "fb773567", version: 0x040702ff),
            })
                Assert.IsNull(other.Translate(raw, listOnly: true));
        });

        [TestMethod]
        public void AccelCalibrationPreArmIsListOnlyForTheObservedCriticalMessages() => InCulture("zh-CN", () =>
        {
            const string raw = "PreArm: 3D Accel calibration needed";
            const string translation = "解锁前：需要进行加速度计三维校准";
            const byte critical = (byte)MAVLink.MAV_SEVERITY.CRITICAL;
            var rover = new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff);
            var tracker = new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff);
            var plane472 = new Fixture(autopilot: null, hash: "fb773567", version: 0x040702ff);
            plane472.ObserveHeartbeat(autopilot: 3, vehicle: 1);
            Assert.AreEqual(translation, rover.Translate(raw, critical, listOnly: true));
            Assert.AreEqual(translation, tracker.Translate(raw, critical, listOnly: true));
            Assert.AreEqual(translation, plane472.Translate(raw, critical, listOnly: true));
            Assert.AreEqual(translation, new Fixture().Translate(raw, critical, listOnly: true));
            Assert.IsNull(plane472.Translate("EKF3 IMU0 origin set"));
            Assert.IsNull(rover.Translate(raw, severity: 7, listOnly: true));
            Assert.IsNull(tracker.Translate(raw, critical, id: 9, listOnly: true));
            Assert.IsNull(tracker.Translate(raw, critical, packetText: raw + "\0x", listOnly: true));
            Assert.IsNull(rover.Translate("Arm: 3D Accel calibration needed", critical, listOnly: true));
            Assert.IsNull(tracker.Translate("PreArm: Compass calibration running", critical, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 5, hash: "fb773567", version: 0x040702ff)
                .Translate(raw, critical, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 10, hash: "d9c5097c", version: 0x040703ff)
                .Translate(raw, critical, listOnly: true));
            Assert.IsNull(new Fixture(hash: "4197cedf").Translate(raw, critical, listOnly: true));
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff)
                    .Translate(raw, critical, listOnly: true)));
        });

        [TestMethod]
        public void AhrsActiveBackendOnlyAddsAReviewedListSuffix() => InCulture("zh-CN", () =>
        {
            const string dcm = "AHRS: DCM active";
            const string ekf3 = "AHRS: EKF3 active";
            var sources = new[] {
                new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff),
                new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff),
                new Fixture(hash: "fb773567", version: 0x040702ff), new Fixture(),
            };
            foreach (var source in sources)
            {
                Assert.AreEqual("AHRS：当前使用 DCM", source.Translate(dcm, listOnly: true));
                Assert.AreEqual("AHRS：当前使用 EKF3", source.Translate(ekf3, listOnly: true));
            }
            Assert.IsNull(new Fixture(vehicle: 5, hash: "fb773567", version: 0x040702ff)
                .Translate(dcm, listOnly: true));
            Assert.IsNull(new Fixture(hash: "4197cedf").Translate(dcm, listOnly: true));
            Assert.IsNull(new Fixture(autopilot: null).Translate(ekf3, listOnly: true));
            Assert.IsNull(new Fixture().Translate(dcm, severity: 4, listOnly: true));
            Assert.IsNull(new Fixture().Translate(ekf3, id: 9, listOnly: true));
            Assert.IsNull(new Fixture().Translate(dcm, packetText: dcm + "\0x", listOnly: true));
            Assert.IsNull(new Fixture().Translate("AHRS: EKF2 active", listOnly: true));
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture().Translate(ekf3, listOnly: true)));
        });

        [TestMethod]
        public void AirspeedCalibrationOnlyDisplaysTheObservedPlaneSensor() => InCulture("zh-CN", () =>
        {
            const string start = "Airspeed 1 calibration started";
            const string complete = "Airspeed 1 calibrated";
            foreach (var plane in new[] { new Fixture(hash: "fb773567", version: 0x040702ff), new Fixture() })
            {
                Assert.AreEqual("空速计 1 开始校准", plane.Translate(start, listOnly: true));
                Assert.AreEqual("空速计 1 校准完成", plane.Translate(complete, listOnly: true));
            }
            Assert.IsNull(new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff)
                .Translate(start, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff)
                .Translate(complete, listOnly: true));
            Assert.IsNull(new Fixture(hash: "4197cedf").Translate(complete, listOnly: true));
            Assert.IsNull(new Fixture().Translate(start, severity: 4, listOnly: true));
            Assert.IsNull(new Fixture().Translate(complete, id: 9, listOnly: true));
            Assert.IsNull(new Fixture().Translate(complete, packetText: complete + "\0x", listOnly: true));
            Assert.IsNull(new Fixture().Translate("Airspeed 2 calibrated", listOnly: true));
            Assert.IsNull(new Fixture().Translate("Airspeed 1 calibrated, offset = 35", listOnly: true));
            Assert.IsNull(new Fixture().Translate("Airspeed 1 unhealthy", severity: 4, listOnly: true));
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture().Translate(complete, listOnly: true)));
        });

        [TestMethod]
        public void FieldHomeInfoPreservesWireNumbersInMessagesOnly() => InCulture("zh-CN", () =>
        {
            const string field = "Field Elevation Set: -0m";
            const string home = "Set HOME to -12.34568 123.4568 at -19.30m";
            var rover = new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff);
            var plane472 = new Fixture(hash: "fb773567", version: 0x040702ff);
            foreach (var fixture in new[] { rover, plane472, new Fixture() })
            {
                Assert.AreEqual("地面高程已设置：-0m", fixture.Translate(field, listOnly: true));
                Assert.AreEqual("地面高程已设置：584m", fixture.Translate("Field Elevation Set: 584m", listOnly: true));
            }
            Assert.AreEqual("返航点已设置：-12.34568 123.4568，高度 -19.30m", rover.Translate(home, listOnly: true));
            Assert.AreEqual("返航点已设置：1.234567 -2.345678，高度 0.00m",
                rover.Translate("Set HOME to 1.234567 -2.345678 at 0.00m", listOnly: true));
            Assert.AreEqual("返航点已设置：90.00000 180.0000，高度 900000.0m",
                rover.Translate("Set HOME to 90.00000 180.0000 at 900000.0m", listOnly: true));
            Assert.IsNull(plane472.Translate(home, listOnly: true));
            Assert.IsNull(new Fixture().Translate(home, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff).Translate(field, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 10, hash: "d9c5097c", version: 0x040703ff).Translate(home, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 10, hash: "4197cedf", version: 0x040702ff).Translate(field, listOnly: true));
            Assert.IsNull(rover.Translate(home, severity: 4, listOnly: true));
            Assert.IsNull(rover.Translate(home, id: 9, listOnly: true));
            Assert.IsNull(rover.Translate(field, sequence: 1, listOnly: true));
            Assert.IsNull(rover.Translate(home, packetText: home + "\0x", listOnly: true));
            foreach (var invalid in new[]
            {
                "Field Elevation Set: +8m", "Field Elevation Set: 8.0m", "Field Elevation Set: 8ft",
                "Failed to Set Field Elevation: Armed", home + " ",
                home.Replace("-12.34568", "-91.00000"), home.Replace("123.4568", "180.0001"),
                home.Replace("123.4568", "123.4567890"), home.Replace("-19.30m", "-19,30m"),
            })
                Assert.IsNull(rover.Translate(invalid, listOnly: true));
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () =>
                {
                    var other = new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff);
                    Assert.IsNull(other.Translate(field, listOnly: true));
                    Assert.IsNull(other.Translate(home, listOnly: true));
                });
        });

        [TestMethod]
        public void CommonArduPilotArmingFailuresAreReviewedForBothPrefixesAndBuilds() => InCulture("zh-CN", () =>
        {
            var bodies = new[]
            {
                "temperature cal running",
                "Batch sampling requires reboot",
                "Compass calibration running",
                "Compass calibrated requires reboot",
                "AHRS: waiting for home",
                "No SD card",
                "Downloading logs",
                "RC calibrating",
                "IOMCU is unhealthy",
                "Param storage failed",
                "parameter storage full",
                "Terrain out of memory",
                "ADSB out of memory",
                "CrashDump data detected",
                "No mission library present",
                "No rally library present",
                "Can't check rally without position",
                "No sufficiently close rally point located",
                "Mode requires mission",
                "terrain disabled",
                "terrain required but disabled",
                "Failed to open fence storage",
                "Disarm Switch on",
                "Motors Emergency Stopped",
                "Compass 1 not healthy", "GPS 1: primary but TYPE 0", "GPS 2: Bad fix", "GPS 2: not healthy",
            };
            foreach (byte vehicle in new byte[] { 1, 2 })
            foreach (var build in new[] { ("fb773567", 0x040702ffu), ("d9c5097c", 0x040703ffu) })
            {
                var fixture = new Fixture(vehicle: vehicle, hash: build.Item1, version: build.Item2);
                foreach (var prefix in new[] { "PreArm: ", "Arm: " })
                foreach (var body in bodies)
                {
                    var raw = prefix + body;
                    var translated = fixture.Translate(raw, severity: 2, listOnly: true);
                    Assert.IsNotNull(translated, raw);
                    StringAssert.StartsWith(translated, prefix == "PreArm: " ? "解锁前：" : "解锁：");
                }
            }

            const string common = "PreArm: Compass calibration running";
            Assert.AreEqual("解锁：罗盘 3 状态异常", new Fixture().Translate("Arm: Compass 3 not healthy", severity: 2, listOnly: true));
            Assert.AreEqual("解锁前：GPS 2 定位状态不佳", new Fixture(vehicle: 2).Translate("PreArm: GPS 2: Bad fix", severity: 2, listOnly: true));
            var copter = new Fixture(vehicle: 2);
            Assert.IsNull(copter.Translate(common, severity: 7, listOnly: true));
            Assert.IsNull(copter.Translate(common, severity: 2, id: 6, listOnly: true));
            Assert.IsNull(copter.Translate(common, severity: 2, packetText: common + "\0x", listOnly: true));
            foreach (var raw in new[] { "Arm: Compass 4 not healthy", "PreArm: GPS 0: Bad fix",
                "PreArm: GPS 02: not healthy", "PreArm: GPS 3: Bad fix", common + " " })
                Assert.IsNull(copter.Translate(raw, severity: 2, listOnly: true));
            foreach (var unknown in new[] { new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff),
                new Fixture(vehicle: 2, hash: "4197cedf"), new Fixture(autopilot: 12, vehicle: 2), new Fixture(hash: null) })
                Assert.IsNull(unknown.Translate(common, severity: 2, listOnly: true));
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture().Translate(common, severity: 2, listOnly: true)));
        });

        private static Fixture Px4(byte marker = 0, byte vehicle = 2, uint version = 0x011100ff)
            => new Fixture(autopilot: 12, vehicle: vehicle, version: version,
                binaryHash: new byte[] { marker, 0, 0, 0xc4, 0xd1, 0x2a, 0xf1, 0xd6 });

        [TestMethod]
        public void Px4CommonPreflightRequiresPinnedSourceAndCompleteBodies() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("Arming denied: calibrating\t", 2),
                ("Arming denied: throttle above center\t", 2),
                ("Arming denied: high throttle\t", 2),
                ("Arming denied: switch to manual mode first\t", 2),
                ("Arming denied: Resolve system health failures first\t", 2),
                ("Disarming denied: not landed\t", 2),
                ("Preflight Fail: Flight termination active", 2),
                ("Preflight Fail: Flying with USB is not safe", 2),
                ("Preflight Fail: Global position estimate required", 2),
                ("Preflight Fail: Home position required", 2),
                ("Preflight Fail: Press safety button first", 2),
                ("Preflight Fail: Battery unhealthy", 2),
                ("Preflight Fail: RTL switch engaged", 2),
                ("Preflight Fail: Kill switch engaged", 2),
                ("Preflight Fail: Landing gear switch set in UP position", 2),
                ("Preflight Fail: Parachute system missing", 2),
                ("Preflight Fail: Parachute system not ready", 2),
                ("Preflight Fail: Attitude failure (roll)", 2),
                ("Preflight Fail: Attitude failure (pitch)", 2),
                ("Preflight Fail: Altitude failure", 2),
                ("Preflight Fail: triggered by external system", 2),
                ("Preflight Fail: ESC failure detected", 2),
                ("Preflight Fail: Imbalanced propeller detected", 2),
                ("Preflight Fail: Motor failure detected", 2),
                ("Preflight Fail: No CPU and RAM load information", 2),
                ("Preflight Fail: Missing FMU SD Card", 2),
                ("Preflight Fail: Crash dumps present on SD", 2),
                ("Preflight Fail: Open Drone ID system missing", 2),
                ("Preflight Fail: Open Drone ID system not ready", 2),
                ("Preflight Fail: Power module not connected", 2),
                ("Preflight Fail: system power unavailable", 2),
                ("Preflight Fail: ESC telemetry missing", 2),
                ("Preflight Fail: Geofence RTL requires valid home", 2),
                ("Mission cannot be completed\t", 2),
                ("Preflight Fail: No connection to the GCS", 4),
                ("Preflight Fail: Compass Sensor 3 missing", 2),
                ("Preflight Fail: No valid data from Compass 3", 2),
                ("Preflight Fail: Compass 3 uncalibrated", 2),
                ("Preflight Fail: Compass 3 fault", 2),
                ("Preflight Fail: Accel 3 inconsistent - check cal", 2),
                ("Preflight Fail: Gyro 3 inconsistent - check cal", 2),
                ("Preflight Fail: Accel Sensor 3 missing", 2),
                ("Preflight Fail: No valid data from Accel 3", 2),
                ("Preflight Fail: Accel 3 uncalibrated", 2),
                ("Preflight Fail: barometer 3 missing", 2),
                ("Preflight Fail: No valid data from Baro 3", 2),
                ("Preflight Fail: Gyro Sensor 3 missing", 2),
                ("Preflight Fail: No valid data from Gyro 3", 2),
                ("Preflight Fail: Gyro 3 uncalibrated", 2),
            };
            var px = Px4();
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                var suffix = raw.Length > 50 ? px.TranslateAssembled(raw, severity) :
                    px.Translate(raw, severity: severity, id: 8, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            const string rawShort = "Preflight Fail: Gyro Sensor 0 missing";
            const string expectedShort = "预检失败：缺少陀螺仪传感器 0";
            Assert.AreEqual(expectedShort, px.Translate(rawShort, severity: 2, listOnly: true));
            Assert.IsNull(px.Translate(rawShort, severity: 4, listOnly: true));
            Assert.IsNull(px.Translate(rawShort, severity: 2, sequence: 2, listOnly: true));
            Assert.IsNull(px.Translate(rawShort, severity: 2, packetText: rawShort + "\0x", listOnly: true));
            Assert.IsNull(px.Translate("Preflight Fail: Gyro Sensor 4 missing", severity: 2, listOnly: true));
            Assert.IsNull(px.Translate("Arming denied: calibrating", severity: 2, listOnly: true));
            var fixedWing = Px4(vehicle: (byte)MAVLink.MAV_TYPE.FIXED_WING);
            Assert.AreEqual(expectedShort, fixedWing.Translate(rawShort, severity: 2, listOnly: true));
            var duoRotor = Px4(vehicle: (byte)MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR);
            Assert.AreEqual(expectedShort, duoRotor.Translate(rawShort, severity: 2, listOnly: true),
                "Stock duorotor VTOL shares this Commander health check");

            Assert.IsNull(new Fixture().Translate(rawShort, severity: 2, listOnly: true), "Non-PX4 source");
            Assert.IsNull(Px4(marker: 1).Translate(rawShort, severity: 2, listOnly: true), "Unrecognized build fingerprint");
            Assert.IsNull(Px4(version: 0x011002ff).Translate(rawShort, severity: 2, listOnly: true),
                "Firmware version does not match the pinned build fingerprint");
            var rover = Px4(vehicle: (byte)MAVLink.MAV_TYPE.GROUND_ROVER);
            Assert.IsNull(rover.Translate(rawShort, severity: 2, listOnly: true), "Ground rover is outside this health check scope");
            const string rawLong = "Arming denied: Resolve system health failures first\t";
            Assert.IsNull(px.TranslateAssembled(rawLong.Substring(5), 2));
            Assert.IsNull(px.TranslateAssembled(rawLong, 4));
            Assert.IsNull(px.TranslateAssembled(rawLong, 2, id: 0), "An assembled status requires a non-zero message ID");
        });

        [TestMethod]
        public void ReviewedAlarmMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("Failed to Set Field Elevation: Armed", 1, "Copter"),
                ("Failed to Set Field Elevation: Armed", 1, "Plane"),
                ("Compass cal requires reboot after priority change", 3, "Copter"),
                ("Compass cal requires reboot after priority change", 3, "Plane"),
                ("Compass cal object not initialised", 3, "Copter"),
                ("Compass cal object not initialised", 3, "Plane"),
                ("Compass cal requires GPS lock", 3, "Copter"),
                ("Compass cal requires GPS lock", 3, "Plane"),
                ("CompassCalibrator: Cannot start compass thread.", 2, "Copter"),
                ("CompassCalibrator: Cannot start compass thread.", 2, "Plane"),
                ("Mag: no position available", 3, "Copter"),
                ("Mag: no position available", 3, "Plane"),
                ("Mag: WMM table error", 3, "Copter"),
                ("Mag: WMM table error", 3, "Plane"),
                ("MagCal: No location, fix_radius skipped", 4, "Copter"),
                ("MagCal: No location, fix_radius skipped", 4, "Plane"),
                ("AP_Logger: IO thread died", 2, "Copter"),
                ("AP_Logger: IO thread died", 2, "Plane"),
                ("Log recovery complete", 4, "Copter"),
                ("Log recovery complete", 4, "Plane"),
                ("SmartRTL: lost one point", 3, "Copter"),
                ("High latency data link lost\t", 2, "Quadrotor"),
                ("Connection to ground station lost\t", 6, "Quadrotor"),
                ("Connection to mission computer lost\t", 2, "Quadrotor"),
                ("Parachute system lost", 2, "Quadrotor"),
                ("Remote ID system lost", 2, "Quadrotor"),
                ("Dangerously low battery! Shutting system down in 60 seconds\t", 2, "Quadrotor"),
                ("Low battery\t", 2, "Quadrotor"),
                ("Critical battery\t", 2, "Quadrotor"),
                ("Emergency battery level\t", 0, "Quadrotor"),
                ("Failsafe activated\t", 2, "Quadrotor"),
                ("Error loading settings\t", 2, "Quadrotor"),
                ("Error saving settings\t", 2, "Quadrotor"),
                ("System does not support shutdown\t", 2, "Quadrotor"),
                ("Geofence: import error\t", 2, "Quadrotor"),
                ("Battery 3 missing\t", 2, "Quadrotor"),
                ("Battery 3 disconnected\t", 2, "Quadrotor"),
                ("Failsafe activated: entering Hold for 15 seconds\t", 2, "Quadrotor"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() : new Fixture(vehicle: item.Item3 == "Copter" ? (byte)2 : (byte)1);
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.AreEqual("失效保护已触发：进入保持模式 15 秒",
                Px4().TranslateAssembled("Failsafe activated: entering Hold for 15 seconds\t", 2));
            Assert.IsNull(Px4().TranslateAssembled("Failsafe activated: entering Hold for -1 seconds\t", 2));
            Assert.IsNull(Px4().Translate("Battery 4 disconnected\t", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("Battery 03 missing\t", severity: 2, listOnly: true));
            Assert.IsNull(new Fixture().Translate("Failsafe activated\t", severity: 2, listOnly: true));
        });

        [TestMethod]
        public void ReviewedProgressMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("ArduPilot Ready", 6, "Copter"),
                ("ArduPilot Ready", 6, "Plane"),
                ("ArduPilot Ready", 6, "Rover"),
                ("ArduPilot Ready", 6, "Tracker"),
                ("Ground start", 6, "Plane"),
                ("Ground start with delay", 5, "Plane"),
                ("Auto disarmed", 6, "Plane"),
                ("Landing aborted via throttle", 6, "Plane"),
                ("Loiter time complete", 6, "Plane"),
                ("Loiter orbits complete", 6, "Plane"),
                ("Loiter to alt complete", 6, "Plane"),
                ("Reached altitude", 6, "Plane"),
                ("Mission complete, changing mode to RTL", 6, "Plane"),
                ("Started autotune", 6, "Plane"),
                ("Stopped autotune", 6, "Plane"),
                ("trim complete", 5, "Plane"),
                ("Above TKOFF alt - loitering", 6, "Plane"),
                ("Climbing to TKOFF alt then loitering", 6, "Plane"),
                ("SIMPLE mode off", 6, "Copter"),
                ("SIMPLE mode on", 6, "Copter"),
                ("SUPERSIMPLE mode on", 6, "Copter"),
                ("Stand By Enabled", 6, "Copter"),
                ("Stand By Disabled", 6, "Copter"),
                ("Simple heading reset", 6, "Copter"),
                ("Trim saved", 6, "Copter"),
                ("AutoTrim running", 6, "Copter"),
                ("AutoTrim cancelled", 6, "Copter"),
                ("Parachute: Landed", 6, "Copter"),
                ("Fence breach cleared", 5, "Copter"),
                ("Fence breach cleared", 5, "Plane"),
                ("Baro: skipping calibration after WDG reset", 6, "Copter"),
                ("Baro: skipping calibration after WDG reset", 6, "Plane"),
                ("Baro: no sensors found, skipping calibration", 6, "Copter"),
                ("Baro: no sensors found, skipping calibration", 6, "Plane"),
                ("CompassLearn: Initialised", 6, "Copter"),
                ("CompassLearn: Initialised", 6, "Plane"),
                ("CompassLearn: Finished", 6, "Copter"),
                ("CompassLearn: Finished", 6, "Plane"),
                ("TCAL finished all IMUs", 4, "Copter"),
                ("TCAL finished all IMUs", 4, "Plane"),
                ("Forcing logging for watchdog reset", 6, "Copter"),
                ("Forcing logging for watchdog reset", 6, "Plane"),
                ("Chip erase started", 6, "Copter"),
                ("Chip erase started", 6, "Plane"),
                ("Chip erase complete", 6, "Copter"),
                ("Chip erase complete", 6, "Plane"),
                ("Arm auth: Requesting authorization...", 6, "Quadrotor"),
                ("Returning to launch\t", 6, "Quadrotor"),
                ("Landing at current position\t", 6, "Quadrotor"),
                ("Precision landing\t", 6, "Quadrotor"),
                ("Calibration: Disabling RC input\t", 6, "Quadrotor"),
                ("Calibration: Restoring RC input\t", 6, "Quadrotor"),
                ("Kill disengaged\t", 6, "Quadrotor"),
                ("Landing detected\t", 6, "Quadrotor"),
                ("Takeoff detected\t", 6, "Quadrotor"),
                ("GCS connection regained\t", 6, "Quadrotor"),
                ("Onboard controller regained\t", 6, "Quadrotor"),
                ("Parachute system regained\t", 6, "Quadrotor"),
                ("Remote ID system regained\t", 6, "Quadrotor"),
                ("Pilot took over using sticks\t", 6, "Quadrotor"),
                ("trim cal done\t", 6, "Quadrotor"),
                ("Geofence imported\t", 6, "Quadrotor"),
                ("Executing Mission\t", 6, "Quadrotor"),
                ("Mission finished, landed\t", 6, "Quadrotor"),
                ("Mission finished, loitering\t", 6, "Quadrotor"),
                ("RTL: completed, loitering\t", 6, "Quadrotor"),
                ("RTL: land at destination\t", 6, "Quadrotor"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() :
                    item.Item3 == "Copter" ? new Fixture(vehicle: 2) :
                    item.Item3 == "Rover" ? new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff) :
                    item.Item3 == "Tracker" ? new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff) :
                    new Fixture();
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.IsNull(new Fixture().Translate("Arm auth: Requesting authorization...", severity: 6, listOnly: true));
        });

        [TestMethod]
        public void ReviewedMissionMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("Need mavlink2 for item transfer", 4, "Copter"),
                ("Need mavlink2 for item transfer", 4, "Plane"),
                ("got MISSION_REQUEST; use MISSION_REQUEST_INT!", 4, "Copter"),
                ("got MISSION_REQUEST; use MISSION_REQUEST_INT!", 4, "Plane"),
                ("Flight plan update rejected", 4, "Copter"),
                ("Flight plan update rejected", 4, "Plane"),
                ("Out of memory for upload", 4, "Copter"),
                ("Out of memory for upload", 4, "Plane"),
                ("Arm auth: No response", 2, "Quadrotor"),
                ("Arm auth: Temporarily rejected", 2, "Quadrotor"),
                ("Arm auth: Denied by timeout in authorizer", 2, "Quadrotor"),
                ("Arm auth: Denied because airspace is in use", 2, "Quadrotor"),
                ("Arm auth: Denied because of bad weather", 2, "Quadrotor"),
                ("Arm auth: Denied", 2, "Quadrotor"),
                ("Mission storage: Unable to write to microSD\t", 2, "Quadrotor"),
                ("Received unknown mission type, abort.\t", 2, "Quadrotor"),
                ("ERROR: Waypoint index exceeds list capacity\t", 2, "Quadrotor"),
                ("ERROR: wp index out of bounds\t", 2, "Quadrotor"),
                ("Operation timeout\t", 2, "Quadrotor"),
                ("REJ. WP CMD: partner id mismatch\t", 2, "Quadrotor"),
                ("WPM: WP CURR CMD: Not in list\t", 2, "Quadrotor"),
                ("WPM: IGN WP CURR CMD: Busy\t", 2, "Quadrotor"),
                ("Mission download request ignored, already active\t", 6, "Quadrotor"),
                ("WPM: REJ. CMD: Req. WP was unexpected\t", 2, "Quadrotor"),
                ("WPM: REJ. CMD: Busy\t", 2, "Quadrotor"),
                ("WPM: REJ. CMD: partner id mismatch\t", 2, "Quadrotor"),
                ("WPM: IGN MISSION_COUNT: Busy\t", 2, "Quadrotor"),
                ("IGN MISSION_ITEM: No transfer\t", 2, "Quadrotor"),
                ("IGN MISSION_ITEM: Busy\t", 2, "Quadrotor"),
                ("IGN MISSION_ITEM: Invalid item\t", 2, "Quadrotor"),
                ("Unable to write on micro SD\t", 2, "Quadrotor"),
                ("REJ. MIS ITEM: partner id mismatch\t", 2, "Quadrotor"),
                ("WPM: IGN CLEAR CMD: Busy\t", 2, "Quadrotor"),
                ("parameter_rc_channel_index out of bounds\t", 4, "Quadrotor"),
                ("Mission rejected: Takeoff altitude below home altitude!\t", 2, "Quadrotor"),
                ("Mission rejected: Takeoff waypoint required.\t", 2, "Quadrotor"),
                ("Mission rejected: Landing waypoint/pattern required.\t", 2, "Quadrotor"),
                ("Mission rejected: Takeoff or Landing item missing.\t", 2, "Quadrotor"),
                ("Mission rejected: Landing waypoint/pattern required.", 2, "Quadrotor"),
                ("Mission rejected: Add Landing item or remove Takeoff.\t", 2, "Quadrotor"),
                ("Mission rejected: Add Takeoff item or remove Landing.\t", 2, "Quadrotor"),
                ("Mission rejected: Mission contains VTOL items but vehicle is not a VTOL\t", 2, "Quadrotor"),
                ("Geofence invalid, doesn't contain Home position\t", 2, "Quadrotor"),
                ("Geofence invalid, doesn't contain current vehicle position\t", 2, "Quadrotor"),
                ("Invalid mission state.\t", 2, "Quadrotor"),
                ("No valid mission available, refusing takeoff\t", 2, "Quadrotor"),
                ("No valid mission available, loitering\t", 2, "Quadrotor"),
                ("Mission item could not be set.\t", 2, "Quadrotor"),
                ("Waypoint could not be read.\t", 2, "Quadrotor"),
                ("DO JUMP waypoint could not be written.\t", 2, "Quadrotor"),
                ("Could not set mission closest to position.\t", 2, "Quadrotor"),
                ("Mission could not reset jump count.\t", 2, "Quadrotor"),
                ("Target altitude higher than max HAGL\t", 6, "Quadrotor"),
                ("Not yet ready for mission, no position lock.\t", 6, "Quadrotor"),
                ("Geofence requires valid home position\t", 2, "Quadrotor"),
                ("Reposition is outside geofence\t", 2, "Quadrotor"),
                ("Altitude change is outside geofence\t", 2, "Quadrotor"),
                ("Orbit is outside geofence", 2, "Quadrotor"),
                ("unable to reach heading within timeout\t", 2, "Quadrotor"),
                ("Terrain collision risk, descent is stopped\t", 2, "Quadrotor"),
                ("Mission land item could not be read.\t", 2, "Quadrotor"),
                ("RTL: unsupported MAV_FRAME\t", 2, "Quadrotor"),
                ("Already higher than takeoff altitude\t", 2, "Quadrotor"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() :
                    item.Item3 == "Copter" ? new Fixture(vehicle: 2) :
                    item.Item3 == "Rover" ? new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff) :
                    item.Item3 == "Tracker" ? new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff) :
                    new Fixture();
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.IsNull(new Fixture().Translate("Arm auth: No response", severity: 2, listOnly: true));
        });

        [TestMethod]
        public void ReviewedHardwareMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("Disarm to allow compass calibration", 5, "Copter"),
                ("Disarm to allow compass calibration", 5, "Plane"),
                ("Failed to allocate window for INS", 4, "Copter"),
                ("Failed to allocate window for INS", 4, "Plane"),
                ("Cannot calibrate with Q_TRIM_PITCH set", 6, "Copter"),
                ("Cannot calibrate with Q_TRIM_PITCH set", 6, "Plane"),
                ("unsupported trim rotation", 6, "Copter"),
                ("unsupported trim rotation", 6, "Plane"),
                ("trim over maximum of 10 degrees", 6, "Copter"),
                ("trim over maximum of 10 degrees", 6, "Plane"),
                ("Saved crash_dump.bin", 5, "Copter"),
                ("Saved crash_dump.bin", 5, "Plane"),
                ("watchdog: Bypassing arming checks", 4, "Plane"),
                ("Autotuning not allowed in this mode!", 4, "Plane"),
                ("No axis selected for tuning!", 6, "Plane"),
                ("NavScriptTime timed out", 6, "Plane"),
                ("NavScript time out", 6, "Plane"),
                ("Aircraft in auto without a running mission", 6, "Plane"),
                ("Failed to pause", 6, "Copter"),
                ("Failed to resume", 6, "Copter"),
                ("Flight Mode Pause failed", 4, "Copter"),
                ("AutoTrim not allowed in this mode", 6, "Copter"),
                ("Must be flying to use AUTOTRIM", 4, "Copter"),
                ("SystemID Parameter Error", 6, "Copter"),
                ("SystemID Stopped: Landed", 6, "Copter"),
                ("SystemID Finished", 6, "Copter"),
                ("SystemID Stopped: axis = 0", 6, "Copter"),
                ("Hardware fault: Camera capture disabled\t", 4, "Quadrotor"),
                ("Septentrio: Logging stream should be different from main stream", 4, "Quadrotor"),
                ("Septentrio: Failed to configure receiver internal logging", 4, "Quadrotor"),
                ("Septentrio: Device paths must be different", 2, "Quadrotor"),
                ("Hardware fault: GPS PPS disabled\t", 4, "Quadrotor"),
                ("Failed to communicate with IO, abort.\t", 0, "Quadrotor"),
                ("IO protocol/firmware mismatch, abort.\t", 0, "Quadrotor"),
                ("[IO] config read fail, abort.\t", 0, "Quadrotor"),
                ("IO RC config upload fail\t", 2, "Quadrotor"),
                ("Transponder Failure\t", 6, "Quadrotor"),
                ("Transponder System Failure\t", 6, "Quadrotor"),
                ("Unsupported auto mode\t", 2, "Quadrotor"),
                ("Mission start denied! No valid mission\t", 2, "Quadrotor"),
                ("Control high latency failed! Telemetry unavailable\t", 2, "Quadrotor"),
                ("Orbit command rejected", 2, "Quadrotor"),
                ("Figure 8 command only available for fixed wing and vtol vehicles.", 2, "Quadrotor"),
                ("Figure 8 command not supported.", 2, "Quadrotor"),
                ("Maximum flight time reached\t", 2, "Quadrotor"),
                ("Geofence: exceeding maximum distance to Home", 2, "Quadrotor"),
                ("Geofence: exceeding maximum altitude above Home", 2, "Quadrotor"),
                ("Geofence: approaching or outside geofence", 2, "Quadrotor"),
                ("no inputs, aborting\t", 2, "Quadrotor"),
                ("TRIM: PARAM SET FAIL\t", 2, "Quadrotor"),
                ("Orbit radius limit exceeded\t", 2, "Quadrotor"),
                ("Arm stick gesture disabled if arm switch in use\t", 2, "Quadrotor"),
                ("Yaw Airmode requires disabling the stick arm gesture\t", 2, "Quadrotor"),
                ("Not enough bandwidth to enable log streaming\t", 2, "Quadrotor"),
                ("SET_POSITION_TARGET_LOCAL_NED invalid\t", 2, "Quadrotor"),
                ("SET_POSITION_TARGET_GLOBAL_INT force not supported\t", 2, "Quadrotor"),
                ("Tilt constrained to safe value\t", 2, "Quadrotor"),
                ("Land tilt has been constrained by max tilt\t", 2, "Quadrotor"),
                ("Cruise speed has been constrained by max speed\t", 2, "Quadrotor"),
                ("Manual speed has been constrained by max speed\t", 2, "Quadrotor"),
                ("Manual backward speed has been constrained by forward speed\t", 2, "Quadrotor"),
                ("Manual sideways speed has been constrained by forward speed\t", 2, "Quadrotor"),
                ("Ascent speed has been constrained by max speed\t", 2, "Quadrotor"),
                ("Descent speed has been constrained by max speed\t", 2, "Quadrotor"),
                ("Hover thrust has been constrained by min/max\t", 2, "Quadrotor"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() :
                    item.Item3 == "Copter" ? new Fixture(vehicle: 2) :
                    item.Item3 == "Rover" ? new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff) :
                    item.Item3 == "Tracker" ? new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff) :
                    new Fixture();
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.IsNull(new Fixture().Translate("Hardware fault: Camera capture disabled\t", severity: 4, listOnly: true));
        });

        [TestMethod]
        public void NumericStatusTextKeepsWireValuesAndUnits() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                (false, 2, "PreArm: GPS positions differ by 23.4m", "解锁前：GPS 位置相差 23.4m"),
                (false, 2, "PreArm: GPS and AHRS differ by 23.4m", "解锁前：GPS 与 AHRS 位置相差 23.4m"),
                (false, 2, "PreArm: Check mag field:  120, max 950, min 100", "解锁前：检查磁场读数  120，最大值 950，最小值 100"),
                (false, 2, "PreArm: Check mag field (xy diff:42>30)", "解锁前：检查磁场：XY 差值 42 > 30"),
                (false, 2, "PreArm: Check mag field (z diff:42>30)", "解锁前：检查磁场：Z 差值 42 > 30"),
                (false, 2, "PreArm: Main loop slow (25Hz < 100Hz)", "解锁前：主循环频率过低（25Hz < 100Hz）"),
                (false, 2, "PreArm: Board (4.3v) out of range 4.5-5.5v", "解锁前：飞控板电压 4.3v 超出 4.5-5.5v 范围"),
                (false, 2, "PreArm: Servo voltage to low (4.25v < 4.50v)", "解锁前：舵机供电电压过低（4.25v < 4.50v）"),
                (false, 2, "Arm: GPS positions differ by 23.4m", "解锁：GPS 位置相差 23.4m"),
                (false, 2, "Arm: GPS and AHRS differ by 23.4m", "解锁：GPS 与 AHRS 位置相差 23.4m"),
                (false, 2, "Arm: Check mag field:  120, max 950, min 100", "解锁：检查磁场读数  120，最大值 950，最小值 100"),
                (false, 2, "Arm: Check mag field (xy diff:42>30)", "解锁：检查磁场：XY 差值 42 > 30"),
                (false, 2, "Arm: Check mag field (z diff:42>30)", "解锁：检查磁场：Z 差值 42 > 30"),
                (false, 2, "Arm: Main loop slow (25Hz < 100Hz)", "解锁：主循环频率过低（25Hz < 100Hz）"),
                (false, 2, "Arm: Board (4.3v) out of range 4.5-5.5v", "解锁：飞控板电压 4.3v 超出 4.5-5.5v 范围"),
                (false, 2, "Arm: Servo voltage to low (4.25v < 4.50v)", "解锁：舵机供电电压过低（4.25v < 4.50v）"),
                (true, 2, "Preflight Fail: Avionics Power low:   4.10 Volt", "预检失败：航空电子设备供电电压过低（  4.10 Volt）"),
                (true, 2, "Preflight Fail: Avionics Power high:   4.10 Volt", "预检失败：航空电子设备供电电压过高（  4.10 Volt）"),
                (true, 2, "Preflight Fail: CPU load too high: 92.0%", "预检失败：CPU 负载过高（92.0%）"),
                (true, 2, "Preflight Fail: RAM usage too high: 92.0%", "预检失败：RAM 使用率过高（92.0%）"),
                (true, 2, "Preflight Fail: Power redundancy not met: 1 of 2", "预检失败：供电冗余不足，已有 1 路，需要 2 路"),
                (true, 2, "Preflight Fail: Found 0 compass (required: 2)", "预检失败：找到 0 个罗盘，需要 2 个"),
                (true, 2, "Preflight Fail: Compasses 12° inconsistent", "预检失败：罗盘读数相差 12°"),
                (true, 2, "Preflight Fail: Distance Sensor 3 missing", "预检失败：缺少测距传感器 3"),
                (true, 2, "Preflight Fail: No valid distance sensor 3 data", "预检失败：测距传感器 3 无有效数据"),
                (true, 2, "Preflight Fail: RC ERROR: RC18_MIN < 0", "预检失败：遥控器错误，RC18_MIN < 0"),
                (true, 2, "Preflight Fail: RC ERROR: RC18_MAX > 2500", "预检失败：遥控器错误，RC18_MAX > 2500"),
                (true, 2, "Preflight Fail: RC ERROR: RC2_TRIM < MIN (1200/1500)", "预检失败：遥控器错误，RC2_TRIM 低于 MIN（1200/1500）"),
                (true, 2, "Preflight Fail: RC ERROR: RC2_TRIM > MAX (1200/1500)", "预检失败：遥控器错误，RC2_TRIM 高于 MAX（1200/1500）"),
                (true, 4, "Approaching max flight time (system will RTL in 19 seconds)\t", "即将达到最长飞行时间，系统将在 19 秒后返航"),
                (true, 4, "Approaching max flight time (system will RTL in 19 minutes)\t", "即将达到最长飞行时间，系统将在 19 分钟后返航"),
                (true, 6, "Using default takeoff altitude: 2.5 m\t", "使用默认起飞高度：2.5 m"),
                (true, 2, "Unsupported ARM_DISARM param: -1.250\t", "不支持的 ARM_DISARM 参数：-1.250"),
                (true, 2, "Arm auth: Denied, waypoint 9 have a invalid value", "解锁授权被拒绝：航点 9 的值无效"),
            };
            foreach (var item in cases)
            {
                var fixture = item.Item1 ? Px4() : new Fixture();
                var suffix = item.Item3.Length > 50 ? fixture.TranslateAssembled(item.Item3, (byte)item.Item2) :
                    fixture.Translate(item.Item3, severity: (byte)item.Item2,
                        id: item.Item1 ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.AreEqual(item.Item4, suffix, item.Item3);
            }

            Assert.IsNull(Px4().Translate("Preflight Fail: RC ERROR: RC19_MAX > 2500", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("Preflight Fail: CPU load too high: 100.1%", severity: 2, listOnly: true));
            Assert.IsNull(new Fixture().Translate("PreArm: GPS positions differ by 23,4m", severity: 2, listOnly: true));
        });

        [TestMethod]
        public void ReviewedFlightfeedbackMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("PreArm: RC not found", 2, "Copter"),
                ("Arm: RC not found", 2, "Copter"),
                ("PreArm: Altitude disparity", 2, "Copter"),
                ("Arm: Altitude disparity", 2, "Copter"),
                ("PreArm: EKF attitude is bad", 2, "Copter"),
                ("Arm: EKF attitude is bad", 2, "Copter"),
                ("PreArm: Check FS_THR_VALUE", 2, "Copter"),
                ("Arm: Check FS_THR_VALUE", 2, "Copter"),
                ("PreArm: Check ACRO_BAL_ROLL/PITCH", 2, "Copter"),
                ("Arm: Check ACRO_BAL_ROLL/PITCH", 2, "Copter"),
                ("PreArm: Check PILOT_SPD_UP", 2, "Copter"),
                ("Arm: Check PILOT_SPD_UP", 2, "Copter"),
                ("PreArm: Motor Interlock not configured", 2, "Copter"),
                ("Arm: Motor Interlock not configured", 2, "Copter"),
                ("PreArm: Invalid MultiCopter FRAME_CLASS", 2, "Copter"),
                ("Arm: Invalid MultiCopter FRAME_CLASS", 2, "Copter"),
                ("PreArm: High GPS HDOP", 2, "Copter"),
                ("Arm: High GPS HDOP", 2, "Copter"),
                ("PreArm: Leaning", 2, "Copter"),
                ("Arm: Leaning", 2, "Copter"),
                ("PreArm: Invalid THR_FS_VALUE for rev throttle", 2, "Plane"),
                ("Arm: Invalid THR_FS_VALUE for rev throttle", 2, "Plane"),
                ("PreArm: In landing sequence", 2, "Plane"),
                ("Arm: In landing sequence", 2, "Plane"),
                ("PreArm: Duplicate Aux Switch Options", 2, "Copter"),
                ("PreArm: Duplicate Aux Switch Options", 2, "Plane"),
                ("Arm: Duplicate Aux Switch Options", 2, "Copter"),
                ("Arm: Duplicate Aux Switch Options", 2, "Plane"),
                ("PreArm: Auxiliary authorisation refused", 2, "Copter"),
                ("PreArm: Auxiliary authorisation refused", 2, "Plane"),
                ("Arm: Auxiliary authorisation refused", 2, "Copter"),
                ("Arm: Auxiliary authorisation refused", 2, "Plane"),
                ("PreArm: Waiting for auxiliary authorisation", 2, "Copter"),
                ("PreArm: Waiting for auxiliary authorisation", 2, "Plane"),
                ("Arm: Waiting for auxiliary authorisation", 2, "Copter"),
                ("Arm: Waiting for auxiliary authorisation", 2, "Plane"),
                ("PreArm: GPS_AUTO_SWITCH==2 but no blending", 2, "Copter"),
                ("PreArm: GPS_AUTO_SWITCH==2 but no blending", 2, "Plane"),
                ("Arm: GPS_AUTO_SWITCH==2 but no blending", 2, "Copter"),
                ("Arm: GPS_AUTO_SWITCH==2 but no blending", 2, "Plane"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() :
                    item.Item3 == "Copter" ? new Fixture(vehicle: 2) :
                    item.Item3 == "Rover" ? new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff) :
                    item.Item3 == "Tracker" ? new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff) :
                    new Fixture();
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.IsNull(Px4().Translate("PreArm: RC not found", severity: 2, listOnly: true));
            Assert.IsNull(new Fixture().Translate("PreArm: RC not found", severity: 2, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: 2).Translate("PreArm: RC not found", severity: 7, listOnly: true));
        });

        [TestMethod]
        public void Px4FlightStatusTextKeepsWireValuesAndUnits() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                (true, 6, "Arm auth: Authorized for the next 30 seconds", "解锁授权在接下来的 30 秒内有效"),
                (true, 2, "command denied during calibration: 245\t", "正在校准，命令 245 被拒绝"),
                (true, 2, "Accel 2 clipping, not safe to fly!\t", "加速度计 2 读数超量程，无法安全飞行！"),
                (true, 2, "Gyro 2 clipping, not safe to fly!\t", "陀螺仪 2 读数超量程，无法安全飞行！"),
                (true, 2, "[logger] Not logging; SD almost full: 12 MiB\t", "[logger] 未记录日志，SD 卡空间即将用尽（12 MiB）"),
                (true, 2, "Mission storage: Unable to read from storage, type: 2\t", "任务存储：无法读取，类型 2"),
                (true, 2, "Mission rejected: item 4: unsupported cmd: 543\t", "任务被拒绝：第 4 项的命令 543 不受支持"),
                (true, 2, "Geofence violation for waypoint 12\t", "航点 12 超出地理围栏"),
                (true, 2, "First waypoint far away from home: 1250m. Correct mission loaded?\t", "首个航点距 HOME 点 1250m，距离过远。是否已加载正确的任务？"),
                (true, 2, "Distance between waypoint and gate too close: 0 meters\t", "航点与航门距离过近：0 米"),
                (true, 6, "Climb to 43.2 meters above home\t", "爬升至 HOME 点上方 43.2 米"),
                (true, 6, "Holding at 30 m above landing waypoint.\t", "在着陆航点上方 30 m 保持"),
                (true, 6, "RTL: start return at 123 m (42 m above destination)\t", "返航：从 123 m 高度开始返航（高于目的地 42 m）"),
                (true, 6, "RTL Mission land: climb to 125 m\t", "返航任务着陆：爬升至 125 m"),
            };
            foreach (var item in cases)
            {
                var fixture = item.Item1 ? Px4() : new Fixture();
                var suffix = item.Item3.Length > 50 ? fixture.TranslateAssembled(item.Item3, (byte)item.Item2) :
                    fixture.Translate(item.Item3, severity: (byte)item.Item2,
                        id: item.Item1 ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.AreEqual(item.Item4, suffix, item.Item3);
            }

            Assert.IsNull(Px4().Translate("Accel 4 clipping, not safe to fly!\t", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("[logger] Not logging; SD almost full: 50 MiB\t", severity: 2, listOnly: true));
            Assert.IsNull(new Fixture().Translate("Geofence violation for waypoint 12\t", severity: 2, listOnly: true));
        });

        [TestMethod]
        public void ReviewedApmodesMessagesPreserveSourceAndWireSeverity() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                ("bad do_loiter_to_alt", 6, "Copter"),
                ("Set FOLL_ENABLE = 1", 4, "Copter"),
                ("No axis selected, SID_AXIS = 0", 4, "Copter"),
                ("Aircraft must be flying", 4, "Copter"),
                ("Axis requires manual throttle", 4, "Copter"),
                ("Axis requires switch from Loiter", 4, "Copter"),
                ("waiting for throw", 6, "Copter"),
                ("throw detected - spooling motors", 6, "Copter"),
                ("throttle is unlimited - uprighting", 6, "Copter"),
                ("uprighted - controlling height", 6, "Copter"),
                ("height achieved - controlling position", 6, "Copter"),
                ("Motor Test: cancelled", 6, "Copter"),
                ("Motor Test: cancelled", 6, "Plane"),
                ("starting motor test", 6, "Copter"),
                ("finished motor test", 6, "Copter"),
                ("Locate Copter alarm", 5, "Copter"),
                ("Crow Flaps Disabled", 6, "Plane"),
                ("Progressive Crow Flaps", 6, "Plane"),
                ("Normal Crow Flaps", 6, "Plane"),
                ("In landing sequence: mission reset", 6, "Plane"),
                ("Soaring: Outside SOAR_MAX_RADIUS, RTL", 6, "Plane"),
                ("Must be disarmed for motor test", 6, "Plane"),
                ("SystemID: No axis selected", 4, "Plane"),
                ("SystemID: Axis not supported in Plane", 4, "Plane"),
                ("SystemID: must be armed", 4, "Plane"),
                ("SystemID stopped", 6, "Plane"),
                ("QAssist: Force enabled", 6, "Plane"),
                ("QAssist: Enabled", 6, "Plane"),
                ("QAssist: Disabled", 6, "Plane"),
                ("Starting VTOL land approach path", 6, "Plane"),
                ("Transition FW done", 6, "Plane"),
                ("Transition airspeed wait", 6, "Plane"),
                ("Transition done", 6, "Plane"),
                ("VTOL not available", 5, "Plane"),
                ("VTOL transition only in AUTO", 5, "Plane"),
                ("Entered VTOL mode", 5, "Plane"),
                ("Exited VTOL mode", 5, "Plane"),
                ("Invalid VTOL mode", 5, "Plane"),
                ("Land descend started", 6, "Plane"),
                ("Land final started", 6, "Plane"),
                ("Transition VTOL done, zero throttle", 6, "Plane"),
                ("Transition VTOL done", 6, "Plane"),
                ("User Takeoff only in GUIDED mode", 6, "Plane"),
                ("Must be armed for takeoff", 6, "Plane"),
                ("Already flying - no takeoff", 6, "Plane"),
            };
            foreach (var item in cases)
            {
                var raw = item.Item1;
                var severity = (byte)item.Item2;
                bool px = item.Item3 == "Quadrotor";
                var fixture = px ? Px4() :
                    item.Item3 == "Copter" ? new Fixture(vehicle: 2) :
                    item.Item3 == "Rover" ? new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff) :
                    item.Item3 == "Tracker" ? new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff) :
                    new Fixture();
                var suffix = raw.Length > 50 ? fixture.TranslateAssembled(raw, severity) :
                    fixture.Translate(raw, severity: severity, id: px ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.IsNotNull(suffix, raw);
            }

            Assert.IsNull(Px4().Translate("bad do_loiter_to_alt", severity: 6, listOnly: true));
        });

        [TestMethod]
        public void Px4FeedbackKeepsKnownStatesAndProtocolValues() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                (true, 2, "Obstacle message received in unsupported frame 9\t", "收到使用不受支持坐标系 9 的障碍物消息"),
                (true, 2, "SET_POSITION_TARGET_LOCAL_NED coordinate frame 15 unsupported\t", "SET_POSITION_TARGET_LOCAL_NED 使用了不受支持的坐标系 15"),
                (true, 2, "SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame 12\t", "SET_POSITION_TARGET_GLOBAL_INT 的坐标系 12 无效"),
                (true, 2, "ODOMETRY: estimator_type 9 unsupported\t", "ODOMETRY 不支持估计器类型 estimator_type 9"),
                (true, 2, "Landing target: coordinate frame 12 unsupported\t", "着陆目标使用了不受支持的坐标系 12"),
                (true, 2, "Mission rejected: No home pos, WP 9 uses rel alt\t", "任务被拒绝：HOME 点未设置，航点 9 使用相对高度"),
                (true, 2, "Mission rejected: starts with landing\t", "任务被拒绝：第一项为着陆"),
                (true, 2, "Switching to Hold is currently not available\t", "当前无法切换到 Hold 模式"),
                (true, 6, "Kill engaged\t", "电机急停已启用"),
                (true, 2, "Kill engaged\t", "电机急停已启用"),
                (true, 2, "[cal] calibration cancelled", "[cal] 校准已取消"),
                (true, 6, "Armed by Stick gesture\t", "因摇杆手势而解锁"),
                (true, 6, "Disarmed by Stick gesture\t", "因摇杆手势而上锁"),
                (true, 6, "Armed by RC switch\t", "因遥控器开关而解锁"),
                (true, 6, "Disarmed by RC switch\t", "因遥控器开关而上锁"),
                (true, 6, "Armed by internal command\t", "因内部命令而解锁"),
                (true, 6, "Disarmed by internal command\t", "因内部命令而上锁"),
                (true, 6, "Armed by external command\t", "因外部命令而解锁"),
                (true, 6, "Disarmed by external command\t", "因外部命令而上锁"),
                (true, 6, "Armed by RC (button)\t", "因遥控器按钮而解锁"),
                (true, 6, "Disarmed by RC (button)\t", "因遥控器按钮而上锁"),
                (true, 6, "Armed by mission start\t", "因任务启动而解锁"),
                (true, 6, "Disarmed by landing\t", "因着陆而上锁"),
                (true, 6, "Disarmed by auto preflight disarming\t", "因预检自动上锁而上锁"),
                (true, 6, "Disarmed by kill-switch\t", "因电机急停开关而上锁"),
                (true, 6, "Disarmed by lockdown\t", "因锁定状态而上锁"),
                (true, 6, "Disarmed by failsafe\t", "因失效保护而上锁"),
            };
            foreach (var item in cases)
            {
                var fixture = item.Item1 ? Px4() : new Fixture();
                var suffix = item.Item3.Length > 50 ? fixture.TranslateAssembled(item.Item3, (byte)item.Item2) :
                    fixture.Translate(item.Item3, severity: (byte)item.Item2,
                        id: item.Item1 ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.AreEqual(item.Item4, suffix, item.Item3);
            }

            Assert.IsNull(Px4().Translate("ODOMETRY: estimator_type 256 unsupported\t", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("Switching to Unlisted is currently not available\t", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("Armed by landing\t", severity: 6, listOnly: true));
            Assert.IsNull(Px4().Translate("Kill engaged\t", severity: 7, listOnly: true));
            Assert.IsNull(new Fixture().Translate("Kill engaged\t", severity: 2, listOnly: true));
        });

        [TestMethod]
        public void Px4LocalEstimatorPreservesSeverityPaddingAndValues() => InCulture("zh-CN", () =>
        {
            var cases = new[]
            {
                (true, 6, "[lpe] Downward-facing Lidar detected with ID 2", "[lpe] 检测到向下的激光测距仪，编号 2"),
                (true, 6, "[lpe] Downward-facing Sonar detected with ID 2", "[lpe] 检测到向下的超声波测距仪，编号 2"),
                (true, 6, "[lpe] reinit x, x(3) not finite", "[lpe] 重新初始化状态向量 x，x(3) 不是有限值"),
                (true, 6, "[lpe] reinit x", "[lpe] 重新初始化状态向量 x"),
                (true, 6, "[lpe] reinit P (3, 2) not finite", "[lpe] 重新初始化协方差矩阵 P，P(3, 2) 不是有限值"),
                (true, 6, "[lpe] reinit P (3, 2) negative", "[lpe] 重新初始化协方差矩阵 P，P(3, 2) 为负数"),
                (true, 6, "[lpe] delayed data old:   0.5625", "[lpe] 延迟数据过旧：  0.5625 s"),
                (true, 6, "[lpe] global origin init (parameter) : lat  12.34 lon  34.56 alt  55.2 m", "[lpe] 使用参数初始化全局原点：纬度  12.34，经度  34.56，高度  55.2 m"),
                (true, 6, "[lpe] global origin init (gps) : lat  12.34 lon  34.56 alt  55.2 m", "[lpe] 使用GPS初始化全局原点：纬度  12.34，经度  34.56，高度  55.2 m"),
                (true, 6, "[lpe] global origin init (mocap) : lat  12.34 lon  34.56 alt  55.2 m", "[lpe] 使用动作捕捉初始化全局原点：纬度  12.34，经度  34.56，高度  55.2 m"),
                (true, 6, "[lpe] global origin init (vision) : lat  12.34 lon  34.56 alt  55.2 m", "[lpe] 使用视觉初始化全局原点：纬度  12.34，经度  34.56，高度  55.2 m"),
                (true, 6, "[lpe] baro init 250 m std 40 cm", "[lpe] 气压计初始化：250 m，标准差 40 cm"),
                (true, 2, "[lpe] baro fault, r  2.20 m, beta 32.45", "[lpe] 气压计故障：残差 r  2.20 m，beta 32.45"),
                (true, 6, "[lpe] flow init: quality 112 std 12", "[lpe] 光流初始化：质量 112，标准差 12"),
                (true, 6, "[lpe] lidar init: mean 112 cm stddev 12 cm", "[lpe] 激光测距初始化：平均值 112 cm，标准差 12 cm"),
                (true, 6, "[lpe] flow fault,  beta  2.20", "[lpe] 光流故障，beta  2.20"),
                (true, 6, "[lpe] land fault,  beta  2.20", "[lpe] 着陆检测故障，beta  2.20"),
                (true, 6, "[lpe] lidar fault,  beta  2.20", "[lpe] 激光测距故障，beta  2.20"),
                (true, 6, "[lpe] sonar fault,  beta  2.20", "[lpe] 超声波测距故障，beta  2.20"),
                (true, 6, "[lpe] vision position fault, beta  2.20", "[lpe] 视觉定位故障，beta  2.20"),
                (true, 6, "Landing target fault, beta  2.20", "着陆目标数据异常，beta  2.20"),
                (true, 6, "[lpe] baro OK", "[lpe] 气压计恢复正常"),
                (true, 6, "[lpe] flow OK", "[lpe] 光流恢复正常"),
                (true, 6, "[lpe] GPS OK", "[lpe] GPS恢复正常"),
                (true, 6, "[lpe] land OK", "[lpe] 着陆检测恢复正常"),
                (true, 6, "[lpe] lidar OK", "[lpe] 激光测距恢复正常"),
                (true, 6, "[lpe] vision position OK", "[lpe] 视觉定位恢复正常"),
                (true, 6, "[lpe] baro timeout ", "[lpe] 气压计数据超时"),
                (true, 2, "[lpe] flow timeout ", "[lpe] 光流数据超时"),
                (true, 2, "[lpe] GPS timeout ", "[lpe] GPS数据超时"),
                (true, 6, "[lpe] land timeout ", "[lpe] 着陆检测数据超时"),
                (true, 6, "[lpe] lidar timeout ", "[lpe] 激光测距数据超时"),
                (true, 6, "[lpe] mocap timeout ", "[lpe] 动作捕捉数据超时"),
                (true, 6, "[lpe] sonar timeout ", "[lpe] 超声波测距数据超时"),
                (true, 2, "[lpe] vision position timeout ", "[lpe] 视觉定位数据超时"),
                (true, 6, "[lpe] land init", "[lpe] 初始化着陆检测"),
                (true, 6, "[lpe] sonar init std > min", "[lpe] 超声波测距初始化：标准差大于最小值"),
                (true, 6, "[lpe] sonar init timeout ", "[lpe] 超声波测距初始化超时"),
                (true, 6, "Landing target init", "初始化着陆目标"),
                (true, 6, "Landing target OK", "着陆目标数据恢复正常"),
                (true, 6, "Landing target timeout", "着陆目标数据超时"),
                (true, 6, "[lpe] mocap position init:  2.20,  2.20,  2.20 m std  2.20,  2.20,  2.20 m", "[lpe] 初始化动作捕捉位置： 2.20,  2.20,  2.20 m，标准差  2.20,  2.20,  2.20 m"),
                (true, 6, "[lpe] mocap data invalid. eph: 1.234567 epv: 2.345678", "[lpe] 动作捕捉数据无效：eph 1.234567，epv 2.345678"),
                (true, 6, "[lpe] vision position init:  2.20  2.20  2.20 m std  2.20  2.20  2.20 m", "[lpe] 初始化视觉位置： 2.20  2.20  2.20 m，标准差  2.20  2.20  2.20 m"),
                (true, 6, "[lpe] vision data invalid. eph: 1.234567 epv: 2.345678", "[lpe] 视觉数据无效：eph 1.234567，epv 2.345678"),
                (true, 2, "[lpe] gps fault   3   3   3   3   3   3", "[lpe] GPS 故障：  3   3   3   3   3   3"),
            };
            foreach (var item in cases)
            {
                var fixture = item.Item1 ? Px4() : new Fixture();
                var suffix = item.Item3.Length > 50 ? fixture.TranslateAssembled(item.Item3, (byte)item.Item2) :
                    fixture.Translate(item.Item3, severity: (byte)item.Item2,
                        id: item.Item1 ? (ushort)7 : (ushort)0, listOnly: true);
                Assert.AreEqual(item.Item4, suffix, item.Item3);
            }

            Assert.IsNull(Px4().Translate("[lpe] baro OK", severity: 2, listOnly: true));
            Assert.IsNull(Px4().Translate("[lpe] baro timeout", severity: 6, listOnly: true));
            Assert.IsNull(Px4().Translate("[lpe] Downward-facing Lidar detected with ID 4", severity: 6, listOnly: true));
            Assert.IsNull(new Fixture().Translate("[lpe] baro OK", severity: 6, listOnly: true));
        });

        [TestMethod]
        public void ReviewedArduPilotFramesKeepDedicatedListScope() => InCulture("zh-CN", () =>
        {
            const string copter = "PreArm: RC not found";
            const string plane = "Transition FW done";
            const string oldPlane = "GPS 1: probing for u-blox at 230400 baud";
            foreach (var type in new[] { MAVLink.MAV_TYPE.TRICOPTER, MAVLink.MAV_TYPE.HEXAROTOR, MAVLink.MAV_TYPE.OCTOROTOR })
            {
                var fixture = new Fixture(vehicle: (byte)type);
                Assert.AreEqual("解锁前：未检测到遥控输入", fixture.Translate(copter, severity: 2, listOnly: true));
                Assert.IsNull(fixture.Translate(plane, listOnly: true));
            }

            foreach (var type in new[] { MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR,
                MAVLink.MAV_TYPE.VTOL_TILTROTOR })
            {
                var fixture = new Fixture(vehicle: (byte)type, hash: "fb773567", version: 0x040702ff);
                Assert.AreEqual("已完成向固定翼的转换", fixture.Translate(plane, listOnly: true));
                Assert.IsNull(fixture.Translate(copter, severity: 2, listOnly: true));
                Assert.IsNull(new Fixture(vehicle: (byte)type).Translate(oldPlane, listOnly: true));
            }

            var conflicting = new Fixture(vehicle: (byte)MAVLink.MAV_TYPE.HEXAROTOR);
            conflicting.ObserveHeartbeat(autopilot: 3, vehicle: (byte)MAVLink.MAV_TYPE.OCTOROTOR);
            Assert.IsNull(conflicting.Translate(copter, severity: 2, listOnly: true));
            Assert.IsNull(new Fixture(vehicle: (byte)MAVLink.MAV_TYPE.HEXAROTOR, hash: "dbe79216", version: 0x040701ff)
                .Translate(copter, severity: 2, listOnly: true));
            foreach (var type in new[] { MAVLink.MAV_TYPE.HELICOPTER, MAVLink.MAV_TYPE.COAXIAL })
                Assert.IsNull(new Fixture(vehicle: (byte)type).Translate(copter, severity: 2, listOnly: true), type.ToString());
            Assert.IsNull(new Fixture(autopilot: 12, vehicle: (byte)MAVLink.MAV_TYPE.HEXAROTOR)
                .Translate(copter, severity: 2, listOnly: true));
        });

        [TestMethod]
        public void DisplayCatalogUsesExactIdentityAndKeepsSpeechScope() => InCulture("zh-CN", () =>
        {
            const string plane = "PreArm: Quadplane enabled but not running";
            const string copter = "Arm: Safety Switch";
            const string proximity = "PreArm: Proximity 17 deg, 0.42m (want > 0.6m)";
            const string airspeed = "Arm: AIRSPEED_MIN too low (1 < 5)";
            const string oldShared = "Calibrating barometer";
            var identity = MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR;
            var planeCases = new[]
            {
                (plane, (byte)2, (byte)1, "解锁前：已启用 QuadPlane，但其功能未运行"),
                (airspeed, (byte)2, (byte)1, "解锁：AIRSPEED_MIN 过低（1 < 5）"),
                (plane, (byte)7, (byte)1, null),
                (plane, (byte)2, (byte)2, null),
                (copter, (byte)2, (byte)1, null),
                (oldShared, (byte)6, (byte)1, "正在校准气压计"),
            };
            CheckDisplayPlayback(identity, 0x040703ff, "d9c5097c", planeCases,
                expectedSpeechNotices: new[] { (airspeed, (byte)2) });
            CheckDisplayPlayback(identity, 0x040703ff, "d9c5097d",
                new[] { (plane, (byte)2, (byte)1, (string)null) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HEXAROTOR, 0x040702ff, "fb773567", new[]
            {
                (copter, (byte)2, (byte)1, "解锁：安全开关尚未解除"),
                (proximity, (byte)2, (byte)1, "解锁前：方向 17° 有障碍物，距离 0.42m（要求大于 0.6m）"),
                (proximity.Replace("0.42", "0,42"), (byte)2, (byte)1, null),
                ("PreArm: Safety Switch", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { (copter, (byte)2) });
            InCulture("zh-Hans", () => CheckDisplayPlayback(identity, 0x040703ff, "d9c5097c",
                new[] { (plane, (byte)2, (byte)1, (string)null) }));
            InCulture("en-US", () => CheckDisplayPlayback(identity, 0x040703ff, "d9c5097c",
                new[] { (plane, (byte)2, (byte)1, (string)null) }));
        });

        [TestMethod]
        public void MissionPlannerSimulatorStatusDisplayUsesTheEmbeddedBuildIdentity() => InCulture("zh-CN", () =>
        {
            var builds = new[] { (Version: 0x040703ffu, Hash: "7881f752"), (Version: 0x04080000u, Hash: "fe7540b4") };
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                ("Calibrating barometer", 6, 1, "正在校准气压计"),
                ("Barometer 1 calibration complete", 6, 1, "气压计 1 校准完成"),
                ("Barometer 3 calibration complete", 6, 1, "气压计 3 校准完成"),
                ("PreArm: 3D Accel calibration needed", 2, 1, "解锁前：需要进行加速度计三维校准"),
                ("Barometer 4 calibration complete", 6, 1, null),
                ("PreArm: 3D Accel calibration needed", 7, 1, null),
                ("Calibrating barometer", 6, 42, null),
            };
            var vehicles = new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.HELICOPTER,
                MAVLink.MAV_TYPE.FIXED_WING, MAVLink.MAV_TYPE.GROUND_ROVER,
            };
            foreach (var build in builds)
                foreach (var vehicle in vehicles)
                    CheckDisplayPlayback(vehicle, build.Version, build.Hash, cases, verifySharedBarometer: false);

            (string Raw, byte Severity, byte Component, string Display)[] raw =
                { ("PreArm: 3D Accel calibration needed", 2, 1, null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HEXAROTOR, 0x040703ff, "7881f752", raw);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "7881f752", raw);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070380, "7881f752", raw);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x04080000, "fe7540b5", raw);
        });

        [TestMethod]
        public void MissionPlannerLinuxSimulatorShowsReviewedSensorsAndLogOperations() => InCulture("zh-CN", () =>
        {
            const uint dev = 0x04080000;
            const string hash = "373b86e8";
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                ("Calibrating barometer", 6, 1, "正在校准气压计"),
                ("Barometer 1 calibration complete", 6, 1, "气压计 1 校准完成"),
                ("Barometer 2 calibration complete", 6, 1, "气压计 2 校准完成"),
                ("Barometer 3 calibration complete", 6, 1, "气压计 3 校准完成"),
                ("Baro: skipping calibration after WDG reset", 6, 1, "气压计：看门狗复位后跳过校准"),
                ("PreArm: 3D Accel calibration needed", 2, 1, "解锁前：需要进行加速度计三维校准"),
                ("AHRS: DCM active", 6, 1, "AHRS：当前使用 DCM"),
                ("AHRS: EKF3 active", 6, 1, "AHRS：当前使用 EKF3"),
                ("AP_Logger: stuck thread (disk_space_avail)", 2, 1, "AP_Logger：I/O 线程卡住（disk_space_avail）"),
                ("AP_Logger: stuck thread (write)", 2, 1, "AP_Logger：I/O 线程卡住（write）"),
                ("AP_Logger: stuck thread (close)", 2, 1, "AP_Logger：I/O 线程卡住（close）"),
                ("AP_Logger: stuck thread (fsync)", 2, 1, "AP_Logger：I/O 线程卡住（fsync）"),
                ("AP_Logger: stuck thread ()", 2, 1, null),
                ("AP_Logger: stuck thread (unlink)", 2, 1, null),
                ("AP_Logger: stuck thread (write)", 4, 1, null),
                ("AP_Logger: stuck thread (write)", 2, 42, null),
                ("Baro: no sensors found, skipping calibration", 6, 1, null),
                ("Barometer 4 calibration complete", 6, 1, null),
                ("AHRS: External active", 6, 1, null),
            };
            foreach (var vehicle in new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.HELICOPTER,
                MAVLink.MAV_TYPE.FIXED_WING, MAVLink.MAV_TYPE.GROUND_ROVER,
            })
                CheckDisplayPlayback(vehicle, dev, hash, cases, verifySharedBarometer: false);

            (string Raw, byte Severity, byte Component, string Display)[] unmatched =
                { ("AP_Logger: stuck thread (write)", 2, 1, null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04080080, hash, unmatched);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, dev, "373b86e9", unmatched);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SURFACE_BOAT, dev, hash, unmatched);
        });

        [TestMethod]
        public void SimulatorDisplayReusesSourceMatchedStatusOnRegisteredIdentities() => InCulture("zh-CN", () =>
        {
            const string raw = "LTC2946: Failed to configure device";
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                (raw, 4, 1, "LTC2946：设备配置失败"),
                (raw, 2, 1, null),
                (raw, 4, 42, null),
            };
            var builds = new[] { (0x040703ffu, "7881f752"), (0x04080000u, "fe7540b4"), (0x04080000u, "373b86e8") };
            foreach (var (version, hash) in builds)
            foreach (var vehicle in new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.HELICOPTER,
                MAVLink.MAV_TYPE.FIXED_WING, MAVLink.MAV_TYPE.GROUND_ROVER,
            })
                CheckDisplayPlayback(vehicle, version, hash, cases);

            var untranslated = new[] { (raw, (byte)4, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04080000, "373b86e9", untranslated);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x04080080, "fe7540b4", untranslated);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "7881f752", untranslated);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04080000, "fe7540b4", new[]
            {
                ("Arm: Gyros not healthy", (byte)2, (byte)1, "解锁：陀螺仪状态异常"),
            });
            InCulture("zh-Hans", () =>
                CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "7881f752", untranslated));
        });

        [TestMethod]
        public void HelicopterDisplayUsesNativeRotorAndAutotuneStatusOnly() => InCulture("zh-CN", () =>
        {
            const string overspeed = "Governor Fault: Rotor Overspeed";
            const string dwell = "AutoTune: Dwell";
            const string oldFeedForward = "AutoTune: ff=0.250000";
            const MAVLink.MAV_TYPE heli = MAVLink.MAV_TYPE.HELICOPTER;
            (string Raw, byte Severity, byte Component, string Display)[] early =
            {
                ("Autorotation Stopped", 2, 1, "自转已结束"),
                (oldFeedForward, 6, 1, "自动调参：前馈增益=0.250000"),
                (overspeed, 4, 1, "调速器故障：旋翼转速过高"),
                (overspeed, 2, 1, null),
                (overspeed, 4, 42, null),
            };
            CheckDisplayPlayback(heli, 0x040400ff, "502702df", early, expectedSpeechNotices: new[] { ("Autorotation Stopped", (byte)2), (overspeed, (byte)4) });

            (string Raw, byte Severity, byte Component, string Display)[] current =
            {
                (dwell, 6, 1, "自动调参：保持测试频率"),
                ("AutoTune: Roll Rate D Up", 6, 1, "自动调参：横滚，提高角速度 D"),
                (overspeed, 4, 1, "调速器故障：旋翼转速过高"),
                ("Runup Complete", 5, 1, "旋翼升速完成"),
                (oldFeedForward, 6, 1, null),
            };
            var rotorSpeech = new[] { (overspeed, (byte)4) };
            CheckDisplayPlayback(heli, 0x040702ff, "fb773567", current, expectedSpeechNotices: rotorSpeech);
            CheckDisplayPlayback(heli, 0x040703ff, "7881f752", current, expectedSpeechNotices: rotorSpeech);
            CheckDisplayPlayback(heli, 0x04080000, "fe7540b4", current, expectedSpeechNotices: rotorSpeech);
            CheckDisplayPlayback(heli, 0x04080000, "373b86e8", current, expectedSpeechNotices: rotorSpeech);
            CheckDisplayPlayback(heli, 0x04080000, "fe7540b4", new[]
            {
                ("AROT: Entry Phase", (byte)6, (byte)1, "自转降落：进入阶段"),
                ("PreArm: AROT: RPM1 not enabled", (byte)2, (byte)1, "解锁前：自转降落：RPM 1 未启用"),
                ("Arm: Motors: H_RSC_AROT_RUNUP must be > H_RSC_AROT_RAMP",
                    (byte)2, (byte)1, "解锁：电机：H_RSC_AROT_RUNUP 必须大于 H_RSC_AROT_RAMP"),
                ("Motor Test: Disabled on heli", (byte)2, (byte)1, "电机测试：直升机不支持此功能"),
            }, expectedSpeechNotices: new[] {
                ("Arm: Motors: H_RSC_AROT_RUNUP must be > H_RSC_AROT_RAMP", (byte)2),
                ("Motor Test: Disabled on heli", (byte)2),
            });

            var untranslated = new[] { (overspeed, (byte)4, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "7881f752", untranslated);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "7881f752", untranslated);
            CheckDisplayPlayback(heli, 0x040703ff, "7881f753", untranslated);
        });

        [TestMethod]
        public void Copter457NativeMessagesUseObservedSourcesAndFiniteFields() => InCulture("zh-CN", () =>
        {
            const MAVLink.MAV_TYPE copter = MAVLink.MAV_TYPE.QUADROTOR;
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                ("IMU0: fast sampling enabled 3.2kHz", 6, 1, "IMU0：已启用快速采样，频率 3.2kHz"),
                ("RC8: AvoidProximity MIDDLE", 6, 1, "遥控通道 8：近距避障开关在中位"),
                ("RC8: AvoidProximity HIGH", 6, 1, "遥控通道 8：近距避障开关在高位"),
                ("PreArm: AHRS: waiting for home", 2, 1, "解锁前：AHRS 正在等待返航点"),
                ("PreArm: waiting for terrain data", 2, 1, "解锁前：正在等待地形数据"),
                ("RC8: AvoidProximity LOW", 6, 1, "遥控通道 8：近距避障开关在低位"),
                ("Initialising ArduPilot", 6, 1, "正在初始化 ArduPilot"),
                ("Calibrating barometer", 6, 1, "正在校准气压计"),
                ("Barometer 1 calibration complete", 6, 1, "气压计 1 校准完成"),
                ("Barometer 2 calibration complete", 6, 1, "气压计 2 校准完成"),
                ("ArduPilot Ready", 6, 1, "ArduPilot 已就绪"),
                ("AHRS: DCM active", 6, 1, "AHRS：当前使用 DCM"),
                ("GPS 1: specified as DroneCAN1-125", 6, 1, "GPS 1：已指定为 DroneCAN1-125"),
                ("RC9: Camera Record Video LOW", 6, 1, "遥控通道 9：相机录像开关在低位"),
                ("RC10: CameraTrigger LOW", 6, 1, "遥控通道 10：相机触发开关在低位"),
                ("RC13: Camera Zoom MIDDLE", 6, 1, "遥控通道 13：相机变焦开关在中位"),
                ("AHRS: EKF3 active", 6, 1, "AHRS：当前使用 EKF3"),
                ("RC9: Camera Record Video HIGH", 6, 1, "遥控通道 9：相机录像开关在高位"),
                ("PreArm: Gyros inconsistent", 2, 1, "解锁前：陀螺仪读数不一致"),
                ("Field Elevation Set: 22m", 6, 1, "地面高程已设置：22m"),
                ("RC16: Camera Zoom MIDDLE", 6, 1, "遥控通道 16：相机变焦开关在中位"),
                ("RC17: Camera Zoom MIDDLE", 6, 1, null),
                ("RC8: AvoidProximity UNKNOWN", 6, 1, null),
                ("RC8: Camera Manual Focus MIDDLE", 6, 1, null),
                ("PreArm: Gyros inconsistent", 4, 1, null),
                ("Barometer 4 calibration complete", 6, 1, null),
                ("AHRS: External active", 6, 1, null),
                ("GPS 1: specified as any device", 6, 1, null),
                ("IMU1: fast, high-resolution sampling enabled 3.2k", 6, 1, null),
                ("IMU2: fast, high-resolution sampling enabled 3.2k", 6, 1, null),
                ("ArduPilot Ready", 6, 42, null),
            };
            CheckDisplayPlayback(copter, 0x040507ff, "2a3dc4b7", cases, verifySharedBarometer: false);

            var unmatched = new[]
            {
                ("RC8: AvoidProximity MIDDLE", (byte)6, (byte)1, (string)null),
                ("Initialising ArduPilot", (byte)6, (byte)1, (string)null),
            };
            CheckDisplayPlayback(copter, 0x040507ff, "2a3dc4b8", unmatched);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040507ff, "2a3dc4b7", unmatched);
        });

        [TestMethod]
        public void PlaneFieldLogsKeepBuildSpecificBannersAndSensorReadings() => InCulture("zh-CN", () =>
        {
            const MAVLink.MAV_TYPE plane = MAVLink.MAV_TYPE.FIXED_WING;
            CheckDisplayPlayback(plane, 0x040307ff, "2d1a8a28", new[]
            {
                ("ArduPlane V4.3.7 (2d1a8a28)", (byte)6, (byte)1, "ArduPlane 固件 4.3.7 正式版（2d1a8a28）"),
                ("IMU0: fast sampling enabled 2.0kHz", (byte)6, (byte)1, "IMU0：已启用快速采样，频率 2.0kHz"),
            });
            CheckDisplayPlayback(plane, 0x040400ff, "710b94a8", new[]
            {
                ("IMU1: fast sampling enabled 9.0kHz/2.3kHz", (byte)6, (byte)1, "IMU1：已启用快速采样，频率 9.0kHz/2.3kHz"),
                ("IMU1: fast sampling enabled 9.0kHz/2.3k", (byte)6, (byte)1, (string)null),
                ("LandingGear: DEPLOY", (byte)6, (byte)1, "起落架：放下"),
            });
            CheckDisplayPlayback(plane, 0x040403ff, "8305ba60", new[]
            {
                ("RCOut: PWM:1-14", (byte)6, (byte)1, "遥控输出：通道 1-14 使用 PWM"),
                ("Airspeed 1 calibrated", (byte)6, (byte)1, "空速计 1 校准完成"),
                ("Airspeed 0 calibrated", (byte)6, (byte)1, (string)null),
            });
            const string missing = "MS4525[0]: no sensor found";
            CheckDisplayPlayback(plane, 0x040506ff, "bbf0b066", new[]
            {
                (missing, (byte)3, (byte)1, "MS4525[0]：未检测到传感器"),
                ("Airspeed 1 not initalized, cannot cal", (byte)3, (byte)1, "空速计 1 未初始化，无法校准"),
                (missing, (byte)3, (byte)42, (string)null),
                (missing, (byte)4, (byte)1, (string)null),
            });
            var unknown = new[] { (missing, (byte)3, (byte)1, (string)null) };
            CheckDisplayPlayback(plane, 0x040506ff, "bbf0b067", unknown);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040506ff, "bbf0b066", unknown);
        });

        [TestMethod]
        public void Copter457RecordedBannersRequireCompleteTextAndExactSource() => InCulture("zh-CN", () =>
        {
            var cases = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("ArduCopter V4.5.7 (2a3dc4b7)", 6, 1, "ArduCopter 固件 4.5.7 正式版（2a3dc4b7）"),
                ("ChibiOS: 6a85082c", 6, 1, "ChibiOS 版本：6a85082c"),
                ("IOMCU: 420 1001 411FC231", 6, 1, "IOMCU：设备 ID 420，修订号 1001，CPU ID 411FC231"),
                ("RCOut: PWM:1-4 PWM:9-14", 6, 1, "遥控输出：通道 1-4、9-14 使用 PWM"),
                ("Frame: QUAD/X", 6, 1, "机架：四旋翼（X 形）"),
                ("Frame: QUAD/X", 4, 1, null),
                ("Frame: QUAD/X", 6, 42, null),
                ("RCOut: PWM:1-4 PWM:9-", 6, 1, null),
                ("IMU1: fast, high-resolution sampling enabled 3.2k", 6, 1, null),
            };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040507ff, "2a3dc4b7", cases);
            var unknown = new[] { ("Frame: QUAD/X", (byte)6, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040507ff, "2a3dc4b8", unknown);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040507ff, "2a3dc4b7", unknown);
        });

        [TestMethod]
        public void OfficialCopterAndPlaneImuArmingFailuresAreListOnly() => InCulture("zh-CN", () =>
        {
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                ("PreArm: Gyros not healthy", 2, 1, "解锁前：陀螺仪状态异常"),
                ("Arm: Gyros not healthy", 2, 1, "解锁：陀螺仪状态异常"),
                ("PreArm: Gyros not calibrated", 2, 1, "解锁前：陀螺仪未校准"),
                ("Arm: Gyros not calibrated", 2, 1, "解锁：陀螺仪未校准"),
                ("PreArm: Accels not healthy", 2, 1, "解锁前：加速度计状态异常"),
                ("Arm: Accels not healthy", 2, 1, "解锁：加速度计状态异常"),
                ("PreArm: Accels calibrated requires reboot", 2, 1, "解锁前：加速度计已校准，需重启飞控"),
                ("Arm: Accels calibrated requires reboot", 2, 1, "解锁：加速度计已校准，需重启飞控"),
                ("PreArm: Gyros not healthy", 7, 1, null),
                ("Arm: Accels not healthy", 2, 42, null),
                ("Arm: Gyros not calibrated.", 2, 1, null),
            };
            foreach (var vehicle in new[] { MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.FIXED_WING })
            {
                CheckDisplayPlayback(vehicle, 0x040702ff, "fb773567", cases);
                CheckDisplayPlayback(vehicle, 0x040703ff, "d9c5097c", cases);
            }
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097d",
                new[] { ("Arm: Gyros not healthy", (byte)2, (byte)1, (string)null) });
        });

        [TestMethod]
        public void LinuxSimulatorShowsNativeImuAndLoggingCheckDiagnostics() => InCulture("zh-CN", () =>
        {
            const uint dev = 0x04080000;
            const string hash = "373b86e8";
            (string Raw, byte Severity, byte Component, string Display)[] cases =
            {
                ("PreArm: Gyros not healthy", 2, 1, "解锁前：陀螺仪状态异常"),
                ("Arm: Gyros not healthy", 2, 1, "解锁：陀螺仪状态异常"),
                ("PreArm: Gyros not calibrated", 2, 1, "解锁前：陀螺仪未校准"),
                ("Arm: Gyros not calibrated", 2, 1, "解锁：陀螺仪未校准"),
                ("PreArm: Accels not healthy", 2, 1, "解锁前：加速度计状态异常"),
                ("Arm: Accels not healthy", 2, 1, "解锁：加速度计状态异常"),
                ("PreArm: Accels calibrated requires reboot", 2, 1, "解锁前：加速度计已校准，需重启飞控"),
                ("Arm: Accels calibrated requires reboot", 2, 1, "解锁：加速度计已校准，需重启飞控"),
                ("PreArm: Accels inconsistent", 2, 1, "解锁前：加速度计读数不一致"),
                ("Arm: Accels inconsistent", 2, 1, "解锁：加速度计读数不一致"),
                ("PreArm: Gyros inconsistent", 2, 1, "解锁前：陀螺仪读数不一致"),
                ("Arm: Gyros inconsistent", 2, 1, "解锁：陀螺仪读数不一致"),
                ("PreArm: temperature cal running", 2, 1, "解锁前：正在进行温度校准"),
                ("Arm: temperature cal running", 2, 1, "解锁：正在进行温度校准"),
                ("PreArm: Batch sampling requires reboot", 2, 1, "解锁前：批量采样需要重启飞控"),
                ("Arm: Batch sampling requires reboot", 2, 1, "解锁：批量采样需要重启飞控"),
                ("PreArm: Logging failed", 2, 1, "解锁前：日志记录失败"),
                ("Arm: Logging failed", 2, 1, "解锁：日志记录失败"),
                ("PreArm: No SD card", 2, 1, "解锁前：未检测到 SD 卡"),
                ("Arm: No SD card", 2, 1, "解锁：未检测到 SD 卡"),
                ("PreArm: Downloading logs", 2, 1, "解锁前：正在下载日志"),
                ("Arm: Downloading logs", 2, 1, "解锁：正在下载日志"),
                ("Arm: 3D Accel calibration needed", 2, 1, "解锁：需要进行三轴加速度计校准"),
                ("PreArm: Gyros not healthy", 7, 1, null),
                ("Arm: Logging failed", 4, 1, null),
                ("PreArm: Accels not healthy", 2, 42, null),
                ("PreArm: Gyros not healthy now", 2, 1, null),
                ("PreArm: Barometer not healthy", 2, 1, null),
            };
            foreach (var vehicle in new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.FIXED_WING, MAVLink.MAV_TYPE.GROUND_ROVER,
            })
                CheckDisplayPlayback(vehicle, dev, hash, cases, verifySharedBarometer: false,
                    expectedSpeechNotices: new[]
                    {
                        ("Arm: Logging failed", (byte)2),
                        ("Arm: No SD card", (byte)2),
                        ("Arm: Downloading logs", (byte)2),
                        ("Arm: temperature cal running", (byte)2),
                        ("Arm: Batch sampling requires reboot", (byte)2),
                    });

            (string Raw, byte Severity, byte Component, string Display)[] unmatched =
                { ("PreArm: Gyros not healthy", 2, 1, null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, dev, hash, unmatched);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04080080, hash, unmatched);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, dev, "373b86e9", unmatched);
        });

        [TestMethod]
        public void AhrsDifferencesRequireCompleteVersionSpecificDiagnostics() => InCulture("zh-CN", () =>
        {
            const string legacy = "Arm: AHRS: EKF2 Roll/Pitch inconsistent by 27 deg";
            const string yaw = "PreArm: AHRS: DCM Yaw inconsistent 180 deg. Wait or reboot";
            const string tilt = "Arm: AHRS: EKF3 Roll/Pitch inconsistent 27 deg. Wait or reboot";
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040400ff, "502702df",
                new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    (legacy, 2, 1, "解锁：AHRS：EKF2 横滚/俯仰角不一致，相差 27°"),
                    (legacy.Replace("27", "180"), 2, 1, null), // full 50-byte field without a terminator
                    (yaw, 2, 1, null)
                });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040702ff, "fb773567",
                new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    (tilt, 2, 1, "解锁：AHRS：EKF3 横滚/俯仰角不一致，相差 27°。请等待或重启"),
                    (tilt, 3, 1, null),
                    (tilt, 2, 42, null),
                    (tilt.Replace("27", "027"), 2, 1, null),
                    (tilt.Replace("EKF3", "EKF4"), 2, 1, null),
                    (legacy, 2, 1, null)
                });
            // The Sub wrapper has a 50-byte failure buffer, including the terminator.
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773567",
                new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    (yaw, 2, 1, "解锁前：AHRS：DCM 偏航角不一致，相差 180°。请等待或重启"),
                    (yaw.Replace("180", "181"), 2, 1, null),
                    (tilt, 2, 1, null),
                    (tilt.Substring(0, "Arm: AHRS: ".Length + 49), 2, 1, null)
                });
            var unknown = new (string Raw, byte Severity, byte Component, string Display)[] { (yaw, 2, 1, null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773568", unknown);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "fb773567", unknown);
        });

        [TestMethod]
        public void PeripheralDiagnosticsKeepFieldsAndRejectUnboundedDeviceText() => InCulture("zh-CN", () =>
        {
            const string gps = "GPS 2: u-blox protocol: 27.31";
            const string capture = "Capturing to ppp2.cap";
            const string camera = "Camera: EXAMPLE C1 fw:1.2.3.255";
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c",
                new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    (gps, 6, 1, "GPS 2：u-blox 协议：27.31"),
                    (gps, 4, 1, null),
                    (gps, 6, 42, null),
                    (gps.Replace("GPS 2", "GPS 3"), 6, 1, null),
                    (gps + " extra", 6, 1, null),
                    ("u-blox ZED-F9P 1 HW: 00190000 SW: EXT CORE 1.00", 6, 1,
                        "u-blox ZED-F9P 1 硬件：00190000，软件：EXT CORE 1.00"),
                    ("LightWare GRF250 detected (I2C)", 6, 1, "检测到 LightWare GRF250（I2C）"),
                    ("LightWare unknown detected (I2C)", 6, 1, null),
                    (capture, 6, 1, "正在将抓包数据保存到 ppp2.cap"),
                    ("Capturing to ../eth0.cap", 6, 1, null),
                    (camera, 6, 1, "相机：EXAMPLE C1，固件版本：1.2.3.255"),
                    (camera.Replace("255", "256"), 6, 1, null),
                    ("Mount: arbitrary response", 6, 1, null),
                    ("TRMS i:0 S:12 Err:0", 6, 1, null)
                });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c",
                new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    ("TRMS i:0 S:12 Err:0", 6, 1, "TRMS 实例：0，状态标志：12，错误标志：0"),
                    ("TRMS i:0 S:256 Err:0", 6, 1, null),
                    ("TRMS i:0 S:12 Err:65536", 6, 1, null)
                });
            var fallback = new (string Raw, byte Severity, byte Component, string Display)[] { (capture, 6, 1, null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097d", fallback);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040702ff, "fb773567", fallback);
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", fallback));
        });

        private static void CheckDisplayPlayback(MAVLink.MAV_TYPE vehicle, uint version, string hash,
            (string Raw, byte Severity, byte Component, string Display)[] cases,
            bool verifySharedBarometer = true, params (string Raw, byte Severity)[] expectedSpeechNotices)
        {
            using (var tlog = new MemoryStream())
            {
                var codec = new MAVLink.MavlinkParse();
                long micros = 1700000000000000;
                void Write(MAVLink.MAVLINK_MSG_ID id, object payload, byte component = 1)
                {
                    var stamp = BitConverter.GetBytes(micros++);
                    if (BitConverter.IsLittleEndian)
                        Array.Reverse(stamp);
                    tlog.Write(stamp, 0, stamp.Length);
                    var bytes = codec.GenerateMAVLinkPacket20(id, payload, sysid: 1, compid: component);
                    tlog.Write(bytes, 0, bytes.Length);
                }

                Write(MAVLink.MAVLINK_MSG_ID.HEARTBEAT, new MAVLink.mavlink_heartbeat_t { autopilot = 3, type = (byte)vehicle });
                Write(MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION, new MAVLink.mavlink_autopilot_version_t
                {
                    flight_sw_version = version, flight_custom_version = Encoding.ASCII.GetBytes(hash),
                    middleware_custom_version = new byte[8], os_custom_version = new byte[8], uid2 = new byte[18]
                });
                var frameCounts = new Queue<int>();
                ushort nextId = 1;
                foreach (var item in cases)
                {
                    var encoded = Encoding.UTF8.GetBytes(item.Raw);
                    ushort id = encoded.Length > 50 ? nextId++ : (ushort)0;
                    int count = id == 0 ? 1 : encoded.Length / 50 + 1;
                    frameCounts.Enqueue(count);
                    for (byte seq = 0; seq < count; seq++)
                    {
                        var content = new byte[50];
                        Array.Copy(encoded, seq * 50, content, 0, Math.Min(content.Length, encoded.Length - seq * 50));
                        Write(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, new MAVLink.mavlink_statustext_t
                        {
                            text = content, severity = item.Severity, id = id, chunk_seq = seq
                        }, item.Component);
                    }
                }

                tlog.Position = 0;
                using (var receiver = new MissionPlanner.MAVLinkInterface(tlog))
                {
                    const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                    var liveProof = receiver.GetType().GetField("firmwareSpeechProof", privateInstance).GetValue(receiver);
                    var playback = receiver.GetType().GetField("playbackStatusTextDisplay", privateInstance).GetValue(receiver);
                    var proof = playback.GetType().GetField("Sources", privateInstance).GetValue(playback);
                    Assert.AreNotSame(liveProof, proof);
                    var speech = proof.GetType().GetMethod("TranslateStatusText", privateInstance);
                    receiver.readPacket();
                    receiver.readPacket();
                    foreach (var item in cases)
                    {
                        int frames = frameCounts.Dequeue();
                        for (int i = 0; i < frames; i++)
                            receiver.readPacket();
                        var rows = receiver.MAVlist[1, item.Component].cs.messages;
                        var row = rows[rows.Count - 1];
                        Assert.AreEqual(item.Raw, row.message);
                        Assert.AreEqual(item.Severity, row.severity);
                        Assert.AreEqual(item.Display, receiver.MessagesDisplaySuffix(rows, row), item.Raw);
                        string expectedSpeech = null;
                        if (expectedSpeechNotices.Contains((item.Raw, item.Severity)))
                        {
                            // This resolver takes a system ID. The display assertion above checks each component.
                            var primaryNotice = Array.Find(cases, notice => notice.Component == 1 &&
                                notice.Raw == item.Raw && notice.Severity == item.Severity);
                            expectedSpeech = primaryNotice.Display;
                        }
                        else if (verifySharedBarometer && item.Raw == "Calibrating barometer")
                            expectedSpeech = item.Display;
                        var args = new object[] { 1u, item.Severity, item.Raw };
                        Assert.AreEqual(expectedSpeech, speech.Invoke(proof, args), item.Raw);
                        Assert.IsNull(speech.Invoke(liveProof, args), item.Raw);
                    }
                }
            }
        }

        [TestMethod]
        public void DisplayCatalogKeepsPlaneAndCopterFlightProgressValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Reached waypoint #17 dist 3m", (byte)6, (byte)1, "已到达航点 #17，距离 3m"),
                ("Holding course 1700 at 7.4m/s (-3.2)", (byte)6, (byte)1,
                    "保持航向 1700（百分之一度），地速 7.4m/s，航向误差 -3.2°"),
                ("Landing aborted, climbing to 25m", (byte)5, (byte)1, "着陆已中止，正在爬升至 25m"),
                ("Land complete", (byte)6, (byte)1, "着陆完成"),
                ("Reached waypoint #17 dist -3m", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TILTROTOR, 0x040702ff, "fb773567", new[]
            {
                ("VTOL approach d=45.2", (byte)6, (byte)1, "VTOL 进近，距离 d=45.2"),
                ("Mission: starting circle 1/3", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.TRICOPTER, 0x040702ff, "fb773567", new[]
            {
                ("Mission: starting circle 1/3", (byte)6, (byte)1, "任务：开始第 1/3 圈"),
                ("SystemID Starting: axis=3", (byte)6, (byte)1, "系统辨识开始：轴编号 3"),
                ("Land complete", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void OfflineDiagnosticsKeepVersionSpecificLevelsAndCompleteNames() => InCulture("zh-CN", () =>
        {
            const string heap = "Lua: Unable to allocate a heap";
            const string heapDisplay = "Lua：无法分配堆内存";
            const string folder = "Failed to create log directory logs : Permission denied";
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040400ff, "502702df", new[]
            {
                (heap, (byte)6, (byte)1, heapDisplay),
                (heap, (byte)2, (byte)1, null),
                (folder, (byte)4, (byte)1, null),
                ("Scripting: Unable to delete old REPL Permission denied", (byte)6, (byte)1,
                    "脚本：无法删除旧的 REPL 目录（权限不足）"),
                ("Scripting: Unable to delete old REPL File exists", (byte)6, (byte)1, null),
                ("Scripting: Unable to delete old REPL custom", (byte)6, (byte)1, null),
                // Exactly 50 bytes without a terminating chunk cannot prove a complete filename.
                ("Lua: Insufficent memory loading ./scripts/test.lua", (byte)2, (byte)1, null),
                ("Scripting: Unable to make new REPL", (byte)6, (byte)1, "脚本：无法创建新的交互式解释器"),
                ("Logging @SYS/crash_dump.bin", (byte)6, (byte)1, "正在将 @SYS/crash_dump.bin 写入日志"),
                ("AP_Logger: stuck thread (close)", (byte)2, (byte)1, "AP_Logger：I/O 线程卡住（close）"),
                ("AP_Logger: stuck thread (unlink)", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773567", new[]
            {
                (heap, (byte)2, (byte)1, heapDisplay),
                (heap, (byte)6, (byte)1, null),
                ("Lua: Running /APM/scripts/test.lua", (byte)7, (byte)1, "Lua：正在运行 /APM/scripts/test.lua"),
                ("Lua: Running /APM/scripts/../test.lua", (byte)7, (byte)1, null),
                ("Lua: Running @ROMFS/scripts/test.lua", (byte)7, (byte)1, "Lua：正在运行 @ROMFS/scripts/test.lua"),
                ("Lua: Running @ROMFS/scripts/test.lu", (byte)7, (byte)1, null),
            });
        });

        [TestMethod]
        public void OfflineSimulatorDiagnosticsRequireCompleteIdentityAndValues()
        {
            var cases = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("Lua: No scripts to run", 7, 1, "Lua：没有可运行的脚本"),
                ("Lua: Time: 4294967295 Mem: 2147483647 + -2147483648", 7, 1, "Lua：耗时 4294967295，内存 2147483647 + -2147483648"),
                ("Lua: Time: 4294967296 Mem: 1 + 0", 7, 1, null),
                ("Lua: Time: 1 Mem: 2147483648 + 0", 7, 1, null),
                ("Lua: ./scripts/test.lua exceeded time limit", 7, 1, "Lua：脚本 ./scripts/test.lua 执行超时"),
                ("Lua: ./scripts/test.lua exceeded time limit", 4, 1, null),
                ("Lua: ./scripts/test.lua exceeded time limit", 7, 42, null),
                ("Lua: Running /APM/scripts/test.lua", 7, 1, null),
                ("Lua: Unable to load the file: cannot open ./scripts/test.lua: Permission denied", 2, 1,
                    "Lua：无法加载文件，打开 ./scripts/test.lua 失败（权限不足）"),
            };
            var raw = cases.Select(item => (item.Raw, item.Severity, item.Component, (string)null)).ToArray();
            InCulture("zh-CN", () =>
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04080000, "fe7540b4", cases);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x04080000, "373b86e8", cases);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04080000, "fe7540b5", raw);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040800ff, "fe7540b4", raw);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04080000, "fe7540b4", raw);
            });
            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04080000, "fe7540b4", raw));
        }

        [TestMethod]
        public void OfficialOmittedScriptLifecycleNoticesDisplayWithoutAddingSpeech()
        {
            var cases = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("Scripting: failed to start", 3, 1, "脚本：启动失败"),
                ("Scripting: Unable to allocate memory", 2, 1, "脚本：无法分配内存"),
                ("Scripting: stopped", 2, 1, "脚本：已停止"),
                ("Scripting: restarted", 2, 1, "脚本：已重启"),
                ("Scripting: saved checksums", 3, 1, "脚本：已保存校验和"),
                ("Scripting: failed to star", 3, 1, null),
                ("Scripting: stopped", 7, 1, "脚本：已停止"),
                ("Scripting: stopped", 4, 1, null),
                ("Scripting: restarted", 4, 1, null),
                ("Scripting: restarted", 2, 42, null),
                ("Scripting: saved checksums!", 3, 1, null),
            };
            var english = cases.Select(item => (item.Raw, item.Severity, item.Component, (string)null)).ToArray();
            var builds = new (MAVLink.MAV_TYPE Vehicle, uint Version, string Hash)[]
            {
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040702ffu, "fb773567"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040702ffu, "fb773567"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ffu, "fb773567"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040702ffu, "fb773567"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040702ffu, "fb773567"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ffu, "d9c5097c"),
            };
            foreach (var build in builds)
            {
                InCulture("zh-CN", () => CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, cases));
                InCulture("zh-Hans", () => CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, english));
                InCulture("en-US", () => CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, english));
            }
            InCulture("zh-CN", () =>
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "fb773567", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040702ff, "fb773567", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070280, "fb773567", english);
            });
        }

        [TestMethod]
        public void OfficialLoggerDirectoryNoticeMatchesOnlyReviewedPosixErrors()
        {
            const string permission = "Failed to create log directory logs : Permission denied";
            const string readOnly = "Failed to create log directory logs : Read-only file system";
            var cases = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                (permission, 4, 1, "无法创建日志目录 logs：权限不足"),
                (readOnly, 4, 1, "无法创建日志目录 logs：文件系统为只读"),
                ("Failed to create log directory logs : No space left on device", 4, 1, "无法创建日志目录 logs：设备空间不足"),
                ("Failed to create log directory logs : Not a directory", 4, 1, "无法创建日志目录 logs：路径中包含非目录项"),
                ("Failed to create log directory logs : Input/output error", 4, 1, "无法创建日志目录 logs：输入/输出错误"),
                ("Failed to create log directory logs : Disk quota exceeded", 4, 1, "无法创建日志目录 logs：磁盘配额已用尽"),
                ("Failed to create log directory logs : Too many links", 4, 1, "无法创建日志目录 logs：目录链接数过多"),
                ("Failed to create log directory logs : Operation not permitted", 4, 1, "无法创建日志目录 logs：操作不被允许"),
                ("Scripting: failed to create (./scripts)", 6, 1, "脚本：无法创建目录 ./scripts"),
                ("Scripting: failed to create (scripts)", 6, 1, null),
                ("Scripting: failed to create (./scripts)", 4, 1, null),
                ("Scripting: failed to create (./scripts)", 6, 42, null),
                (permission, 4, 1, "无法创建日志目录 logs：权限不足"),
                (permission, 3, 1, null),
                (permission, 4, 42, null),
                ("Failed to create log directory logs : Permission denie", 4, 1, null),
                ("Failed to create log directory logs : Directory not empty", 4, 1, null),
                ("Failed to create log directory custom : Permission denied", 4, 1, null),
            };
            var english = cases.Select(item => (item.Raw, item.Severity, item.Component, (string)null)).ToArray();
            foreach (var (version, hash) in new[] { (0x040702ffu, "fb773567"), (0x040703ffu, "d9c5097c") })
            {
                foreach (var vehicle in new[] { MAVLink.MAV_TYPE.SUBMARINE, MAVLink.MAV_TYPE.GROUND_ROVER,
                    MAVLink.MAV_TYPE.ANTENNA_TRACKER, MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.FIXED_WING })
                {
                    InCulture("zh-CN", () => CheckDisplayPlayback(vehicle, version, hash, cases));
                    InCulture("zh-Hans", () => CheckDisplayPlayback(vehicle, version, hash, english));
                    InCulture("en-US", () => CheckDisplayPlayback(vehicle, version, hash, english));
                }
            }
            InCulture("zh-CN", () =>
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "fb773567", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04070380, "d9c5097c", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.AIRSHIP, 0x040703ff, "d9c5097c", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SURFACE_BOAT, 0x040703ff, "d9c5097c", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "7881f753", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "7881f752", cases);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "fb773567", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", cases);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "7881f752", cases);
            });
        }

        [TestMethod]
        public void DisplayCatalogKeepsHardwareCalibrationAndFaultScope() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("ESC calibration: Auto calibration", (byte)6, (byte)1, "电调校准：自动校准"),
                ("LTC2946: Failed to configure device", (byte)4, (byte)1, "LTC2946：设备配置失败"),
                ("u-blox supports L5 Band", (byte)6, (byte)1, "u-blox 支持 L5 频段"),
                ("TFS20L: No response from sensor", (byte)4, (byte)1, (string)null),
                ("Failed", (byte)5, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, 0x040702ff, "fb773567", new[]
            {
                ("Starting ESC calibration", (byte)6, (byte)1, "正在开始电调校准"),
                ("PreArm: VTOL Fwd Throttle is not zero", (byte)2, (byte)1, "解锁前：VTOL 前向油门未归零"),
                ("ESC calibration: Auto calibration", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void DisplayCatalogKeepsSharedMissionAndConnectionScope() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Landing abort sequence start", (byte)6, (byte)1, "已启动着陆中止序列"),
                ("Passthru timed out", (byte)6, (byte)1, "串口直通已超时"),
            }, expectedSpeechNotices: new[] { ("Passthru timed out", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567", new[]
            {
                ("Clearing Mission", (byte)6, (byte)1, "正在清除任务"),
                ("Landing abort sequence start", (byte)6, (byte)1, "已启动着陆中止序列"),
                ("Passthru timed out", (byte)6, (byte)1, "串口直通已超时"),
            }, expectedSpeechNotices: new[] { ("Passthru timed out", (byte)6) });
        });

        [TestMethod]
        public void DisplayCatalogMatchesLinkedMissionNoticesByBuildAndSeverity() => InCulture("zh-CN", () =>
        {
            var messages = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("Landing abort sequence start", (byte)MAVLink.MAV_SEVERITY.INFO, 1, "已启动着陆中止序列"),
                ("Unable to start find a landing abort sequence", (byte)MAVLink.MAV_SEVERITY.WARNING, 1, "无法找到可启动的中止着陆序列"),
                ("Landing sequence start", (byte)MAVLink.MAV_SEVERITY.INFO, 1, "开始着陆序列"),
                ("Unable to start landing sequence", (byte)MAVLink.MAV_SEVERITY.WARNING, 1, "无法开始着陆序列"),
            };
            var builds = new (MAVLink.MAV_TYPE Vehicle, uint Version, string Hash, bool BothSequences)[]
            {
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040500ffu, "53ad2c2a", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040501ffu, "71a2f169", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040502ffu, "291be848", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040503ffu, "ee14ff38", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040504ffu, "fd1bcc61", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040505ffu, "142aece2", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040506ffu, "7ce11b41", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040507ffu, "2a3dc4b7", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040600ffu, "9cc2b9d5", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040601ffu, "57591cb8", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040602ffu, "1ebd4d99", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x04060380u, "3fc7011a", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040700ffu, "1511f271", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040701ffu, "dbe79216", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040702ffu, "fb773567", false),
                (MAVLink.MAV_TYPE.HELICOPTER, 0x04060380u, "3fc7011a", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040500ffu, "53ad2c2a", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040501ffu, "71a2f169", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040502ffu, "291be848", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040503ffu, "548b0b2c", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040504ffu, "fe4831dd", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040505ffu, "9064e226", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040506ffu, "c61efecb", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040507ffu, "52bed8d5", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040600ffu, "9cc2b9d5", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040601ffu, "57591cb8", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040602ffu, "1ebd4d99", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040603ffu, "3fc7011a", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ffu, "1511f271", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040701ffu, "dbe79216", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ffu, "fb773567", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040501ffu, "ed138794", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040503ffu, "80e8c23a", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040505ffu, "f0d55140", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040506ffu, "1a196cab", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040507ffu, "30257f01", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040700ffu, "1511f271", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040701ffu, "dbe79216", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040702ffu, "fb773567", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040500ffu, "7bd52436", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040501ffu, "58e2fb1e", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040502ffu, "d7321ab6", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040503ffu, "bec947e3", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040504ffu, "f677461a", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040505ffu, "096c637e", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040506ffu, "eade8be7", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040507ffu, "a6c06e8b", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040600ffu, "9cc2b9d5", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040601ffu, "57591cb8", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040602ffu, "1ebd4d99", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040603ffu, "3fc7011a", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040700ffu, "1511f271", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040701ffu, "dbe79216", true),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040702ffu, "fb773567", true),
            };
            foreach (var build in builds)
            {
                var cases = build.BothSequences ? messages : messages.Take(2).ToArray();
                // The Copter native route starts a landing. The abort sender is reached by Plane.
                var speech = build.Vehicle == MAVLink.MAV_TYPE.QUADROTOR && build.Hash == "3fc7011a" ||
                    build.Vehicle == MAVLink.MAV_TYPE.HELICOPTER
                    ? new[] { ("Unable to start landing sequence", (byte)MAVLink.MAV_SEVERITY.WARNING) }
                    : Array.Empty<(string, byte)>();
                CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, cases, expectedSpeechNotices: speech);
            }

            var notice = messages[0];
            var exact = new[] { (notice.Raw, notice.Severity, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567", new[]
            {
                (notice.Raw, (byte)MAVLink.MAV_SEVERITY.WARNING, (byte)1, (string)null),
                (notice.Raw, notice.Severity, (byte)42, (string)null),
                (notice.Raw.Substring(0, notice.Raw.Length - 1), notice.Severity, (byte)1, (string)null),
                (notice.Raw + "!", notice.Severity, (byte)1, (string)null),
                ("Lua: " + notice.Raw, notice.Severity, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773568", exact);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x04070280, "fb773567", exact);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "3fc7011a", exact);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040603ff, "3fc7011a", exact);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04060380, "3fc7011a", exact);
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567", exact));
        });

        [TestMethod]
        public void DisplayCatalogKeepsRoverAndSubMessageFamiliesSeparate() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Crash: Going to HOLD", (byte)0, (byte)1, "已触发碰撞保护：正在切换至 HOLD"),
                ("Reached waypoint #8. Loiter for 12 seconds", (byte)6, (byte)1, "已到达航点 #8，将在此驻留 12 秒"),
                ("Reached waypoint #-8", (byte)6, (byte)1, (string)null),
                ("#Input Hold Set", (byte)6, (byte)1, (string)null),
            }, expectedSpeechNotices: new[]
            {
                ("Crash: Going to HOLD", (byte)0),
                ("Reached waypoint #8. Loiter for 12 seconds", (byte)6),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c", new[]
            {
                ("#Input Hold Set", (byte)6, (byte)1, "#输入保持已设置"),
                ("bad throttle type 2.25", (byte)4, (byte)1, "油门类型 2.25 无效"),
                ("Reached waypoint #8", (byte)6, (byte)1, (string)null),
            }, expectedSpeechNotices: new[]
            {
                ("#Input Hold Set", (byte)6),
                ("bad throttle type 2.25", (byte)4),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("#Input Hold Set", (byte)6, (byte)1, (string)null),
                ("Reached waypoint #8", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void DisplayCatalogReusesVerifiedEarlierArduPilotSenders() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040507ff, "a6c06e8b", new[]
            {
                ("Pressure alt delta=-12.125000", (byte)6, (byte)1, "气压高度差：-12.125000"),
                ("Pressure alt delta=-12.125", (byte)6, (byte)1, (string)null),
            }, expectedSpeechNotices: new[] { ("Pressure alt delta=-12.125000", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040701ff, "dbe79216", new[]
            {
                ("Pressure alt delta=-12.125000", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040701ff, "dbe79216", new[]
            {
                ("Rangefinder engaged at 8.25m", (byte)6, (byte)1, "测距仪已介入，测距为 8.25m"),
            }, expectedSpeechNotices: new[] { ("Rangefinder engaged at 8.25m", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ff, "1511f271", new[]
            {
                ("Dock: Docking complete", (byte)6, (byte)1, "靠泊：已完成"),
                ("Dock: Docking complete", (byte)5, (byte)1, (string)null),
            }, expectedSpeechNotices: new[] { ("Dock: Docking complete", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", new[]
            {
                ("Bad thrust read, trying to push the other way...", (byte)6, (byte)1,
                    "推力读数异常，正在尝试向另一方向施力……"),
            }, expectedSpeechNotices: new[] { ("Bad thrust read, trying to push the other way...", (byte)6) });
        });

        [TestMethod]
        public void OtherPx4ReleasesUsePinnedSeveritySourceAndCompleteBody() => InCulture("zh-CN", () =>
        {
            const string oldGcs = "Preflight Fail: No connection to the ground control station\t";
            const string newGcs = "Preflight Fail: No connection to the GCS";
            const string pos = "Preflight Fail: horizontal position unstable";
            const string high = "High ESC temperature. Reduce throttle!";
            var v1154 = new byte[] { 0, 0, 0, 0xff, 0x07, 0x04, 0xc4, 0x99 };
            var v1162 = new byte[] { 0, 0, 0, 0xfc, 0x5f, 0x45, 0xf0, 0x54 };
            var v1180 = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
            var old = new Fixture(autopilot: 12, vehicle: 2, version: 0x010f04ff, binaryHash: v1154);
            Assert.AreEqual("预检失败：未连接地面站", old.TranslateAssembled(oldGcs, 4));
            Assert.IsNull(old.Translate(newGcs, severity: 4, id: 7, listOnly: true));
            Assert.IsNull(old.Translate(pos, severity: 2, id: 7, listOnly: true));
            Assert.IsNull(old.Translate(oldGcs.Substring(0, 50), severity: 4, id: 7, listOnly: true));

            var middle = new Fixture(autopilot: 12, vehicle: 2, version: 0x011002ff, binaryHash: v1162);
            Assert.IsNotNull(middle.Translate(pos, severity: 2, id: 7, listOnly: true));
            Assert.IsNotNull(middle.Translate("Low battery\t", severity: 0, id: 7, listOnly: true));
            Assert.IsNull(middle.Translate("Low battery\t", severity: 2, id: 7, listOnly: true));

            var recent = new Fixture(autopilot: 12, vehicle: 2, version: 0x011200ff, binaryHash: v1180);
            Assert.IsNotNull(recent.Translate(newGcs, severity: 4, id: 7, listOnly: true));
            Assert.AreEqual("电调温度过高。请降低油门！", recent.Translate(high, severity: 4, id: 7, listOnly: true));
            Assert.IsNull(recent.Translate(high, severity: 2, id: 7, listOnly: true));
            Assert.IsNull(new Fixture(autopilot: 12, vehicle: 1, version: 0x011200ff, binaryHash: v1180)
                .Translate(high, severity: 4, id: 7, listOnly: true));
            var vendor = (byte[])v1180.Clone();
            vendor[0] = 7;
            Assert.IsNull(new Fixture(autopilot: 12, vehicle: 2, version: 0x011200ff, binaryHash: vendor)
                .Translate(high, severity: 4, id: 7, listOnly: true));
        });

        [TestMethod]
        public void DisplayCatalogAcceptsCompleteQuadPlaneChunksAndKeepsFullSingleFieldRaw() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("VTOL position1 v=24.5 d=1200000.5 h=45000.2 dc=22.1", (byte)6, (byte)1,
                    "VTOL 定位阶段 1：地速 24.5，距离 1200000.5，对地高度 45000.2，目标接近速度 22.1"),
                ("VTOL position1 v=24.5 d=120000.5 h=45000.2 dc=22.1", (byte)6, (byte)1, (string)null),
                ("Pullup level roll bad r=-45.0 p=30.0", (byte)1, (byte)1,
                    "拉起改平时横滚异常：横滚 -45.0°，俯仰 30.0°"),
            }, expectedSpeechNotices: new[] { ("Pullup level roll bad r=-45.0 p=30.0", (byte)1) });
        });

        [TestMethod]
        public void DisplayCatalogUsesTheArmingPrefixActuallyEmittedByEachRelease() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: Safety Switch", (byte)2, (byte)1, "解锁前：安全开关尚未解除"),
                ("PreArm: EKF compass variance", (byte)2, (byte)1, "解锁前：EKF 罗盘估计方差过大"),
                ("Arm: Safety Switch", (byte)2, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.OCTOROTOR, 0x040404ff, "db53a28f", new[]
            {
                ("Arm: Safety Switch", (byte)2, (byte)1, "解锁：安全开关尚未解除"),
                ("PreArm: Safety Switch", (byte)2, (byte)1, (string)null),
                ("Arm: EKF position variance", (byte)2, (byte)1, "解锁：EKF 位置估计方差过大"),
            }, expectedSpeechNotices: new[] { ("Arm: Safety Switch", (byte)2), ("Arm: EKF position variance", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2", new[]
            {
                ("PreArm: FS_LONG_TIMEOUT < FS_SHORT_TIMEOUT", (byte)2, (byte)1,
                    "解锁前：FS_LONG_TIMEOUT 小于 FS_SHORT_TIMEOUT"),
            });
        });

        [TestMethod]
        public void DisplayCatalogReusesEarlierCopterAndPlaneFlightSenders() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Stand By Enabled", (byte)6, (byte)1, "待机已开启"),
                ("Reached waypoint #3 dist 12m", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040404ff, "db53a28f", new[]
            {
                ("Autorotation initiated", (byte)6, (byte)1, "已开始自转降落"),
                ("Autorotation initiated", (byte)4, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2", new[]
            {
                ("Reached waypoint #3 dist 12m", (byte)6, (byte)1, "已到达航点 #3，距离 12m"),
                ("Transition done", (byte)6, (byte)1, "已完成模式转换"),
            });
        });

        [TestMethod]
        public void DisplayCatalogRestrictsSkyViperMessagesToRegisteredQuadrotorBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Tmode: WiFi reset", (byte)6, (byte)1, "Tmode：正在重置 Wi-Fi"),
                ("Tmode: action 5", (byte)6, (byte)1, "Tmode：操作编号 5"),
                ("Tmode: load_test on", (byte)6, (byte)1, (string)null),
                ("Tmode: trim 1 2 3 4", (byte)3, (byte)1, "Tmode：微调值 1 2 3 4"),
                ("Tmode: trim 1 2 3", (byte)3, (byte)1, (string)null),
            }, expectedSpeechNotices: new[] { ("Tmode: trim 1 2 3 4", (byte)3) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("Tmode: WiFi reset", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void DisplayCatalogRecognizesEarlierRoverAndSubBuilds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040100ff, "60a7194b", new[]
            {
                ("Reached waypoint #12", (byte)6, (byte)1, "已到达航点 #12"),
                ("Cruise Learning started", (byte)2, (byte)1, "巡航学习已启动"),
                ("Cruise Learning started", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", new[]
            {
                ("#Input Hold Set", (byte)6, (byte)1, "#输入保持已设置"),
                ("Video Toggle: Source 2", (byte)6, (byte)1, "视频已切换至信号源 2"),
                ("Reached waypoint #12", (byte)6, (byte)1, (string)null),
            }, expectedSpeechNotices: new[] { ("#Input Hold Set", (byte)6), ("Video Toggle: Source 2", (byte)6) });
        });

        [TestMethod]
        public void DisplayCatalogKeepsEarlierFailsafeLevelsAndVariables() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2", new[]
            {
                ("Short Failsafe Cleared", (byte)4, (byte)1, "短时失效保护已解除"),
                ("Short Failsafe Cleared", (byte)6, (byte)1, (string)null),
            }, expectedSpeechNotices: new[] { ("Short Failsafe Cleared", (byte)4) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("GCS Failsafe - Continuing Auto Mode", (byte)4, (byte)1, "地面站失效保护：继续 AUTO 模式"),
                ("Short Failsafe Cleared", (byte)4, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", new[]
            {
                ("MYGCS: 255, heartbeat lost", (byte)4, (byte)1, "MYGCS：255，已丢失心跳"),
                ("MYGCS: X, heartbeat lost", (byte)4, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void OtherPx4ReleaseSensorChecksKeepAuditedInstanceLimits() => InCulture("zh-CN", () =>
        {
            var v1154 = new byte[] { 0, 0, 0, 0xff, 0x07, 0x04, 0xc4, 0x99 };
            var v1180 = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
            var older = new Fixture(autopilot: 12, vehicle: 2, version: 0x010f04ff, binaryHash: v1154);
            Assert.AreEqual("预检失败：陀螺仪 2 无有效数据",
                older.Translate("Preflight Fail: No valid data from Gyro 2", severity: 2, id: 23, listOnly: true));
            Assert.AreEqual("预检失败：缺少 FMU 的 SD 卡",
                older.Translate("Preflight Fail: Missing FMU SD Card", severity: 2, id: 23, listOnly: true));
            Assert.IsNull(older.Translate("Preflight Fail: No valid data from Gyro 4",
                severity: 2, id: 23, listOnly: true));
            Assert.IsNull(older.Translate("Preflight Fail: No valid data from Gyro 02",
                severity: 2, id: 23, listOnly: true));
            var newer = new Fixture(autopilot: 12, vehicle: 2, version: 0x011200ff, binaryHash: v1180);
            Assert.AreEqual("预检失败：罗盘 3 未校准",
                newer.Translate("Preflight Fail: Compass 3 uncalibrated", severity: 2, id: 23, listOnly: true));
            Assert.IsNull(newer.Translate("Preflight Fail: Compass 3 uncalibrated", severity: 4, id: 23, listOnly: true));
        });

        [TestMethod]
        public void StatusTextCatalogShowsConfirmedLegacyDirectSenders() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040102ff, "20416b38", new[]
            {
                ("Takeoff skipped - circling", (byte)6, (byte)1, "已跳过起飞，正在盘旋"),
                ("Invalid coord frame in SET_POSTION_TARGET_GLOBAL_INT", (byte)4, (byte)1,
                    "SET_POSTION_TARGET_GLOBAL_INT 中的坐标系无效"),
                ("Invalid coord frame in SET_POSTION_TARGET_GLOBAL_INT", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040000ff, "799ac6f7", new[]
            {
                ("Arming motors", (byte)6, (byte)1, "电机正在解锁"),
                ("Initialising APM", (byte)6, (byte)1, "正在初始化 APM"),
                ("Initialising APM", (byte)6, (byte)100, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Initialising APM", (byte)6, (byte)1, "正在初始化 APM"),
                ("Current", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogUsesActualArmingPrefixAndNumericFormat() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040102ff, "20416b38", new[]
            {
                ("PreArm: LIM_ROLL_CD too small (200)", (byte)2, (byte)1, "解锁前：LIM_ROLL_CD 过小（200）"),
                ("Arm: LIM_ROLL_CD too small (200)", (byte)2, (byte)1, null),
                ("PreArm: LIM_ROLL_CD too small (-200)", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040300ff, "4f0932b7", new[]
            {
                ("Arm: LIM_PITCH_MIN too large (4294967196)", (byte)2, (byte)1,
                    "解锁：LIM_PITCH_MIN 过大（4294967196）"),
                ("PreArm: LIM_ROLL_CD too small (200)", (byte)4, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsPinnedSafetySubsystems() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Landing gear was not deployed", (byte)2, (byte)1, "起落架未放下"),
                ("Fence validation failed", (byte)4, (byte)1, "围栏验证失败"),
                ("Parachute: Released", (byte)6, (byte)1, "降落伞已释放"),
                // QuadPlane uses the same AC_AutoTune message and can advertise FIXED_WING.
                ("AutoTune: Paused: Pilot Override Active", (byte)6, (byte)1, "AutoTune：飞手接管，已暂停"),
                ("AutoTune: Paused: Pilot Override Active", (byte)4, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Landing gear was not deployed", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Paused: Pilot Override Active", (byte)6, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Paused: Pilot Override Active", (byte)6, (byte)1, "AutoTune：飞手接管，已暂停"),
                ("Landing gear was not deployed", (byte)2, (byte)1, null),
                ("Fence validation failed", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsPinnedNavigationBackends() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("GPS 2: was not found", (byte)6, (byte)1, "GPS 2：未找到"),
                ("GPS 1: u-blox configured", (byte)6, (byte)1, "GPS 1：u-blox 配置完成"),
                ("Compass cal requires GPS lock", (byte)3, (byte)1, "罗盘校准需要 GPS 定位"),
                ("GPS 2: was not found", (byte)4, (byte)1, null),
                ("GPS 2: was not found", (byte)6, (byte)100, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040000ff, "799ac6f7", new[]
            {
                ("NavEKF3: lane switch 1", (byte)2, (byte)1, "NavEKF3：已切换至通道 1"),
                ("NavEKF3: lane switch -1", (byte)2, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsPinnedMissionProgress() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Mission: 5 Jump 2/7", (byte)6, (byte)1, "任务 5：跳转 2/7"),
                ("Mission: Returned to interrupted WP", (byte)6, (byte)1, "任务：已返回中断时的航点"),
                ("Mission: 5 Jump now", (byte)6, (byte)1, null),
                ("Mission: 5 Jump 2/7", (byte)6, (byte)100, null),
            });
        });

        [TestMethod]
        public void Px4AirspeedMessagesRequireFixedWingOrReviewedVtolHeartbeat() => InCulture("zh-CN", () =>
        {
            const string preflight = "Preflight Fail: Airspeed too high";
            const string failure = "Airspeed sensor failure detected. Check connection and reboot.\t";
            const string switchSource = "Airspeed sensor healthy, start using again (-1, 3)\t";
            var fixedWing = Px4(vehicle: (byte)MAVLink.MAV_TYPE.FIXED_WING);
            Assert.AreEqual("预检失败：空速过高", fixedWing.Translate(preflight, severity: 2, id: 9, listOnly: true));
            Assert.AreEqual("检测到空速传感器故障，请检查连接并重启", fixedWing.TranslateAssembled(failure, severity: 2));
            Assert.AreEqual("空速传感器已恢复，重新使用（-1, 3）", fixedWing.TranslateAssembled(switchSource, severity: 2));
            Assert.AreEqual("空速传感器 1 的 ASPD_SCALE 已更新：0.9000 → 1.0200", fixedWing.TranslateAssembled(
                "Airspeed sensor Nr. 1 ASPD_SCALE updated: 0.9000 --> 1.0200", severity: 6));
            Assert.IsNull(fixedWing.Translate("Airspeed sensor failure detected. Check connecti", severity: 2, id: 9, listOnly: true));
            Assert.IsNull(fixedWing.TranslateAssembled(switchSource.Replace("3)", "5)"), severity: 2));
            Assert.IsNull(fixedWing.Translate(preflight, severity: 4, listOnly: true));

            foreach (var vehicle in new[] { MAVLink.MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, MAVLink.MAV_TYPE.VTOL_TILTROTOR, MAVLink.MAV_TYPE.VTOL_FIXEDROTOR })
                Assert.AreEqual("预检失败：空速过高", Px4(vehicle: (byte)vehicle).Translate(preflight, severity: 2, listOnly: true));

            Assert.IsNull(Px4().Translate(preflight, severity: 2, listOnly: true));
            Assert.IsNull(Px4(marker: 1, vehicle: 1).Translate(preflight, severity: 2, listOnly: true));
            fixedWing.ObserveHeartbeat(12, (byte)MAVLink.MAV_TYPE.VTOL_TILTROTOR);
            Assert.IsNull(fixedWing.Translate(preflight, severity: 2, listOnly: true));
        });

        [TestMethod]
        public void LegacyRoverHomeUsesVerifiedCoordinatesAndAltitude() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040100ff, "60a7194b", new[]
            {
                ("Set HOME to -12.34568 123.4568 at -19.30m", (byte)6, (byte)1,
                    "返航点已设置：-12.34568 123.4568，高度 -19.30m"),
                ("Set HOME to 90.001 123.4568 at -19.30m", (byte)6, (byte)1, null),
                ("Set HOME to -12.34568 180.02 at -19.30m", (byte)6, (byte)1, null),
                ("Set HOME to -12.34568 123.4568 at -19.30m", (byte)6, (byte)100, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsPinnedSensorDiagnosticsTyped() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("Failed to register gyro id 123456", (byte)4, (byte)1, "陀螺仪 ID 123456 注册失败"),
                ("TCAL[1]: failed fit", (byte)4, (byte)1, "温度校准[1]：拟合失败"),
                ("Failed to register gyro id -1", (byte)4, (byte)1, null),
                ("TCAL[1]: failed fit", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogLimitsEkf2ToAuditedSubBuilds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040000ff, "799ac6f7", new[]
            {
                ("NavEKF2: lane switch 1", (byte)2, (byte)1, "NavEKF2：已切换至通道 1"),
                ("EKF2 IMU0 is using GPS", (byte)6, (byte)1, "EKF2 IMU0 正在使用 GPS"),
                ("NavEKF2: lane switch -1", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c", new[]
            {
                ("NavEKF2: lane switch 1", (byte)2, (byte)1, "NavEKF2：已切换至通道 1"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097d", new[]
            {
                ("NavEKF2: lane switch 1", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsPinnedTelemetryDiagnostics() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Need mavlink2 for item transfer", (byte)4, (byte)1, "传输任务项需要 MAVLink 2"),
                ("Unknown mavlink coordinate frame 19", (byte)6, (byte)1, "未知的 MAVLink 坐标系 19"),
                ("Need mavlink2 for item transfer", (byte)6, (byte)1, null),
                ("Unknown mavlink coordinate frame 19", (byte)6, (byte)100, null),
            }, expectedSpeechNotices: new[]
            {
                ("Need mavlink2 for item transfer", (byte)4),
                ("Unknown mavlink coordinate frame 19", (byte)6),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsPinnedOptionalComponents() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Restored watchdog attitude -4 3 90", (byte)6, (byte)1, "已恢复看门狗复位前的姿态 -4 3 90"),
                ("Scripting: failed to start", (byte)3, (byte)1, "脚本：启动失败"),
                ("VisOdom: reset", (byte)4, (byte)1, "视觉里程计：已重置"),
                ("Scripting: failed to start", (byte)4, (byte)1, null),
                ("Scripting: file execution failed", (byte)3, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Restored watchdog attitude -4 3 90", (byte)6), ("Scripting: failed to start", (byte)3) });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsConfirmedEarlyCopterArmingMessages() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Arm: Motor Emergency Stopped", (byte)2, (byte)1, "解锁：电机处于急停状态"),
                ("Arm: Motor Emergency Stopped", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040700ff, "1511f271", new[]
            {
                ("Arm: Compass 2 not healthy", (byte)2, (byte)1, "解锁：罗盘 2 状态异常"),
                ("Arm: Compass 4 not healthy", (byte)2, (byte)1, null),
                ("Arm: Altitude disparity", (byte)2, (byte)1, "解锁：高度估计与气压计高度相差过大"),
            }, expectedSpeechNotices: new[] { ("Arm: Compass 2 not healthy", (byte)2), ("Arm: Altitude disparity", (byte)2) });
        });

        [TestMethod]
        public void SharedArduPilotArmingCatalogUsesVerifiedReleasePhases() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: Compass calibration running", (byte)2, (byte)1, "解锁前：罗盘正在校准"),
                ("Arm: Compass calibration running", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: IOMCU is unhealthy", (byte)2, (byte)1, "解锁前：I/O 微控制器状态异常"),
                ("Arm: Compass calibration running", (byte)2, (byte)1, "解锁：罗盘正在校准"),
                ("Arm: Compass calibration running", (byte)7, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Compass calibration running", (byte)2) });
        });

        [TestMethod]
        public void Px4AirspeedMessagesKeepReleaseSpecificBodyAndSeverity() => InCulture("zh-CN", () =>
        {
            const string legacyHigh = "Preflight Fail: Airspeed too high - check airspeed calibration";
            const string currentHigh = "Preflight Fail: Airspeed too high";
            const string legacyRecovered = "Airspeed sensor healthy, start using again (-2, 3)\t";
            foreach (var vehicle in new byte[] { 1, 21 })
            {
                var earlier = new[]
                {
                    new Fixture(12, vehicle, version: 0x010f04ff, binaryHash: new byte[] { 0, 0, 0, 0xff, 0x07, 0x04, 0xc4, 0x99 }),
                    new Fixture(12, vehicle, version: 0x011002ff, binaryHash: new byte[] { 0, 0, 0, 0xfc, 0x5f, 0x45, 0xf0, 0x54 }),
                };
                foreach (var fixture in earlier)
                {
                    Assert.AreEqual("预检失败：空速过高，请检查空速校准", fixture.TranslateAssembled(legacyHigh, severity: 2));
                    Assert.AreEqual("空速传感器已恢复，重新使用（-2, 3）", fixture.TranslateAssembled(legacyRecovered, severity: 6));
                    Assert.IsNull(fixture.TranslateAssembled(legacyRecovered, severity: 2));
                    Assert.IsNull(fixture.Translate(currentHigh, severity: 2, listOnly: true));
                }
            }

            var latest = new Fixture(12, 22, version: 0x011200ff, binaryHash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
            Assert.AreEqual("预检失败：空速过高", latest.Translate(currentHigh, severity: 2, listOnly: true));
            Assert.AreEqual("空速传感器已恢复，重新使用（0, 4）", latest.TranslateAssembled(
                "Airspeed sensor healthy, start using again (0, 4)\t", severity: 2));
            Assert.IsNull(latest.TranslateAssembled(legacyHigh, severity: 2));
            Assert.IsNull(latest.TranslateAssembled(legacyRecovered, severity: 6));
        });

        [TestMethod]
        public void StatusTextCatalogPreservesPinnedHexadecimalFields() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("GPS 2: SBF error changed (0x0000000a/0x0102b4ff)", (byte)6, (byte)1,
                    "GPS 2：SBF 错误状态已变化（0x0000000a/0x0102b4ff）"),
                ("GPS 2: Found unexpected valget key 0x103100a4 reset required", (byte)4, (byte)1,
                    "GPS 2：发现非预期的 VALGET 键 0x103100a4，需要重置"),
                ("GPS 2: SBF error changed (0x0a/0x0102b4ff)", (byte)6, (byte)1, null),
                ("GPS 2: SBF error changed (0x0000000A/0x0102b4ff)", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedFenceAndPrecisionLandingDiagnostics() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Received incorrect vertex type (want=2 got=3)", (byte)4, (byte)1, "收到的围栏顶点类型不符（预期 2，收到 3）"),
                ("Invalid fence point, index past total (12 >= 5)", (byte)4, (byte)1, "围栏点无效，索引超出总数（12 >= 5）"),
                ("Received incorrect vertex type (want=2 got=3)", (byte)6, (byte)1, null),
                ("PrecLand: Target Lost", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PrecLand: Target Lost", (byte)2, (byte)1, "精确着陆：目标丢失"),
                ("PrecLand: Target Found", (byte)6, (byte)1, "精确着陆：已找到目标"),
            }, expectedSpeechNotices: new[] { ("PrecLand: Target Lost", (byte)2) });
        });

        [TestMethod]
        public void StatusTextCatalogPreservesVerifiedTerrainAndSensorBackendValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Unexpected state 63", (byte)6, (byte)1, "出现非预期的状态 63"),
                ("Unexpected state 63", (byte)6, (byte)100, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("RangeFinder_PWM: Failed to attach to pin 24", (byte)4, (byte)1, "PWM 测距仪：无法绑定引脚 24"),
                ("RangeFinder_PWM: Failed to attach to pin -1", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", new[]
            {
                ("Terrain: clamping offset -401 to -300", (byte)4, (byte)1, "地形数据：偏移由 -401 限制为 -300"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedAdsbAndProximityComponents() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("ADSB: RF Mode: ON-ALT", (byte)6, (byte)1, "ADSB：射频模式为开启并报告高度（ON-ALT）"),
                ("ADSB: RF Mode: TEST", (byte)6, (byte)1, null),
                ("ODID: lost transmitter", (byte)4, (byte)1, "ODID：发射器失联"),
            }, expectedSpeechNotices: new[] { ("ODID: lost transmitter", (byte)4) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("RPLidar A2M12 hw=5 fw=27.2", (byte)6, (byte)1, "RPLidar A2M12：硬件版本 5，固件版本 27.2"),
                ("RPLidar A9 hw=5 fw=27.2", (byte)6, (byte)1, null),
                ("ADSB: RF Mode: ON-ALT", (byte)6, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("RPLidar A2M12 hw=5 fw=27.2", (byte)6) });
        });

        [TestMethod]
        public void StatusTextCatalogUsesVerifiedCameraAndMountStates() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("RunCam initialized, features 0x040A, 5-key OSD", (byte)6, (byte)1, "RunCam 已初始化，功能位 0x040A，5 键 OSD"),
                ("RunCam initialized, features 0x040A, 4-key OSD", (byte)6, (byte)1, null),
                ("Mount: Topotek tracking unsupported lens", (byte)6, (byte)1, "云台：Topotek 跟踪所用镜头不受支持"),
                ("Xacti: time not set", (byte)6, (byte)1, "Xacti：时间尚未设置"),
                ("Xacti: recording UNKNOWN", (byte)6, (byte)1, null),
                ("Viewpro: tracking Lost", (byte)6, (byte)1, "Viewpro：跟踪目标丢失"),
                ("Viewpro: tracking Lost", (byte)6, (byte)100, null),
            }, expectedSpeechNotices: new[]
            {
                ("RunCam initialized, features 0x040A, 5-key OSD", (byte)6),
                ("Mount: Topotek tracking unsupported lens", (byte)6),
                ("Xacti: time not set", (byte)6),
                ("Viewpro: tracking Lost", (byte)6),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsReviewedIpv4AndPortValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("NET: IP      192.0.2.1", (byte)6, (byte)1, "网络：IP 地址 192.0.2.1"),
                ("TCP[1]: connection from 198.51.100.1:65535", (byte)6, (byte)1, "TCP[1]：收到来自 198.51.100.1:65535 的连接"),
                ("TCP[1]: connection from 198.51.100.1:65536", (byte)6, (byte)1, null),
                ("TCP[1]: connection from 198.51.100.256:14550", (byte)6, (byte)1, null),
                ("UDP[1]: bound to localhost:14550", (byte)6, (byte)1, null),
                ("CAN_MCAST[1]: failed to register", (byte)3, (byte)1, "CAN_MCAST[1]：注册失败"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedCalibrationStatesAndAxes() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Roll complete", (byte)5, (byte)1, "自动调参：横滚调参完成"),
                ("AutoTune: Yaw(E) Rate D Up 75%", (byte)6, (byte)1, "自动调参：Yaw(E)，Rate D Up，进度 75%"),
                ("AutoTune: Yaw(E) Unrecognized 75%", (byte)6, (byte)1, null),
                ("AutoTune: Yaw(E) Rate D Up 101%", (byte)6, (byte)1, null),
                ("AutoTune: Dwell", (byte)6, (byte)1, null),
                ("FlowCal: x:30% y:75%", (byte)6, (byte)1, "光流校准：x 轴 30% y 轴 75%"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Dwell", (byte)6, (byte)1, "自动调参：保持测试频率"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedBoatAndWinchStatePairs() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Torqeedo: err:5 propeller blocked", (byte)2, (byte)1, "Torqeedo：错误 5，螺旋桨卡住"),
                ("Torqeedo: err:6 propeller blocked", (byte)2, (byte)1, null),
                ("Torqeedo: err:99", (byte)2, (byte)1, "Torqeedo：错误代码 99"),
                ("Winch: raising", (byte)6, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Torqeedo: err:5 propeller blocked", (byte)2),
                ("Torqeedo: err:99", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Winch: raising", (byte)6, (byte)1, "绞盘：正在收缆"),
                ("Winch: lowering 12.5m to 32.0m", (byte)6, (byte)1, "绞盘：放缆 12.5m，目标 32.0m"),
                ("Winch: lowering 12.5m to 32.0m", (byte)4, (byte)1, null),
            });
        });

        [TestMethod]
        public void Px4PowertrainMessagesKeepPinnedFaultReasonsAndSeverity() => InCulture("zh-CN", () =>
        {
            var fixture = Px4();
            Assert.AreEqual("3 号电池：欠压。请立即着陆", fixture.Translate(
                "Battery 3: under voltage. Land now! \t", severity: 0, id: 9, listOnly: true));
            Assert.AreEqual("电调 12：电机温度过高。请降低油门", fixture.Translate(
                "ESC12: motor over temperature. Reduce throttle \t", severity: 0, id: 9, listOnly: true));
            Assert.AreEqual("ESC1 ESC12 离线。请立即着陆", fixture.Translate(
                "ESC1 ESC12 offline. Land now!\t", severity: 2, id: 9, listOnly: true));
            Assert.IsNull(fixture.Translate("Battery 4: under voltage. Land now! \t", severity: 0, listOnly: true));
            Assert.IsNull(fixture.Translate("ESC1: unknown. Land now! \t", severity: 0, listOnly: true));
            Assert.IsNull(fixture.Translate("ESC1: motor stall. Reduce throttle \t", severity: 0, listOnly: true));
            Assert.IsNull(fixture.Translate("ESC1: motor stall. Land now! \t", severity: 2, listOnly: true));
            Assert.IsNull(Px4(vehicle: 1).Translate("ESC1: motor stall. Land now! \t", severity: 0, listOnly: true));
            InCulture("en-US", () => Assert.IsNull(Px4().Translate(
                "Battery 3: under voltage. Land now! \t", severity: 0, id: 9, listOnly: true)));
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedBackendEnumAndNumericValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Battery 2: powering OFF Retry", (byte)6, (byte)1, "电池 2：正在关闭 MPPT 输出（重试）"),
                ("Battery 2: powering DEFERRED Retry", (byte)6, (byte)1, null),
                ("GPS 2: Requesting all config (BBR) pos=128", (byte)6, (byte)1, "GPS 2：正在从 BBR 请求全部配置，位置=128"),
                ("GPS 2: Requesting all config (RAM) pos=128", (byte)6, (byte)1, null),
                ("RangeFinder: MCU Temperature alert", (byte)4, (byte)1, "测距仪：MCU 温度告警"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogUsesReleaseSpecificMissionCommandLabels() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Mission: 18 WP", (byte)6, (byte)1, "任务 18：航点"),
                ("Mission: 18 ArcWP", (byte)6, (byte)1, "任务 18：圆弧航点"),
                ("Mission: 18 JumpToTag 32", (byte)6, (byte)1, "任务 18：跳转至标签 32"),
                ("Mission: 18 JumpToTag", (byte)6, (byte)1, null),
                ("Mission: 18 ?", (byte)6, (byte)1, null),
                ("Mission: 18 ArcWP", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Mission: 18 WP", (byte)6, (byte)1, "任务 18：航点"),
                ("Mission: 18 ArcWP", (byte)6, (byte)1, null),
                ("Mission: 18 WP", (byte)6, (byte)100, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedArmingChannelAndPhaseValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: SERVO2_MAX is less than SERVO2_TRIM", (byte)2, (byte)1, "解锁前：SERVO2_MAX 小于 SERVO2_TRIM"),
                ("Arm: SERVO12_MIN is greater than SERVO12_TRIM", (byte)2, (byte)1, "解锁：SERVO12_MIN 大于 SERVO12_TRIM"),
                ("PreArm: SERVO2_MAX is less than SERVO3_TRIM", (byte)2, (byte)1, null),
                ("PreArm: SERVO2_MAX is less than SERVO2_TRIM", (byte)7, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: SERVO12_MIN is greater than SERVO12_TRIM", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: SERVO2 maximum is less than trim", (byte)2, (byte)1, "解锁前：舵机通道 2 的最大值小于中位值"),
                ("Arm: SERVO2 maximum is less than trim", (byte)2, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedPlaneQuicktuneLabelsAndValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TILTROTOR, 0x040702ff, "fb773567", new[]
            {
                ("Starting Pitch tune", (byte)6, (byte)1, "快速调参：开始调整俯仰轴"),
                ("Adjusting Roll P 0.133 -> 0.140", (byte)6, (byte)1, "快速调参：调整 横滚 P，0.133 → 0.140"),
                ("Quicktune: Yaw done", (byte)5, (byte)1, "快速调参：偏航轴已完成"),
                ("Quicktune: Yaw done", (byte)6, (byte)1, null),
                ("Adjusting UNKNOWN 0.133 -> 0.140", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Starting Pitch tune", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedFirmwareAndProtocolDiagnostics() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Bootloader not signed", (byte)3, (byte)1, "引导程序未签名"),
                ("Refusing DFU for secure firmware", (byte)3, (byte)1, "安全固件拒绝进入 DFU 模式"),
                ("Sending unknown message (1234)", (byte)7, (byte)1, "正在发送未知消息（1234）"),
                ("Unsupported FTP: 12", (byte)7, (byte)1, "不支持的 FTP 操作码：12"),
                ("Unsupported FTP: 12", (byte)7, (byte)100, null),
                ("Magic not set", (byte)6, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Bootloader not signed", (byte)3),
                ("Refusing DFU for secure firmware", (byte)3),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedAutomaticFenceStates() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040400ff, "9279df61", new[]
            {
                ("Fence: auto-enabled", (byte)6, (byte)1, "围栏：已自动启用"),
                ("Fence: auto-enabled", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Min Alt fence enabled (auto enable)", (byte)5, (byte)1, "最低高度围栏已自动启用"),
                ("Min Alt fence enabled (auto enable)", (byte)5, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Min Alt fence enabled (auto enable)", (byte)5) });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedVehicleStateLabels() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("ZigZag: moving to forward", (byte)6, (byte)1, "ZigZag：正在移向前方"),
                ("ZigZag: moving to unknown", (byte)6, (byte)1, null),
                ("Takeoff blocked: CPU overload (92.6%)", (byte)2, (byte)1, "起飞受阻：CPU 过载（92.6%）"),
                ("Takeoff blocked: CPU overload (92.6%)", (byte)4, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Takeoff blocked: CPU overload (92.6%)", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("QFwdThr: ON", (byte)6, (byte)1, "QuadPlane 前向油门已启用"),
                ("QFwdThr: UNKNOWN", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedSharedComponentStates() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("GPS 2: u-blox PVT rate configuration 0x80", (byte)6, (byte)1, "GPS 2：u-blox PVT 速率配置未完成（0x80）"),
                ("GPS 2: u-blox unknown configuration 0x80", (byte)6, (byte)1, null),
                ("Battery 1: over voltage", (byte)6, (byte)1, "电池 1：过压"),
                ("Battery 1: vendor message", (byte)6, (byte)1, null),
                ("Param write denied (EK3_ENABLE)", (byte)4, (byte)1, "参数 EK3_ENABLE 的写入请求被拒绝"),
                ("Param write denied (arbitrary value)", (byte)4, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Param write denied (EK3_ENABLE)", (byte)4) });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedFlightModeReportingNames() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Dead Reckoning timeout", (byte)2, (byte)1, "航位推算已超时"),
                ("EKF Failsafe: changed to Altitude Hold Mode", (byte)2, (byte)1, "EKF 失效保护：已切换为定高模式"),
                ("EKF Failsafe: changed to Beta Mode", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Dead Reckoning timeout", (byte)2), ("EKF Failsafe: changed to Altitude Hold Mode", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Flight mode RTL restored", (byte)6, (byte)1, "飞行模式已恢复为返航"),
                ("Flight mode RTL restored", (byte)4, (byte)1, null),
                ("Flight mode RTL restored", (byte)6, (byte)100, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsVerifiedArmingLabelsAndFixedPhase() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Roll (RC1) is not neutral", (byte)2, (byte)1, "解锁：横滚（RC1）未居中"),
                ("PreArm: Roll (RC1) is not neutral", (byte)2, (byte)1, null),
                ("Arm: Auxiliary (RC1) is not neutral", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Roll (RC1) is not neutral", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: Internal errors (0x8ab)", (byte)2, (byte)1, "解锁前：内部错误（0x8ab）"),
                ("Arm: Internal errors (0x8ab)", (byte)2, (byte)1, null),
            });
        });

        [TestMethod]
        public void Px4DriverMessagesKeepVerifiedBoardFormatsAndSensorFlags() => InCulture("zh-CN", () =>
        {
            var fixture = Px4();
            Assert.AreEqual("电调 3 的板卡版本为 1a", fixture.Translate("esc_id 3 found board revision: 1a", severity: 6, id: 9, listOnly: true));
            Assert.IsNull(fixture.Translate("esc_id 8 found board revision: 1a", severity: 6, id: 9, listOnly: true));
            Assert.AreEqual("磁力计 #3 失效：超时、错误次数过多！", fixture.Translate("MAG #3 failed:  TIMEOUT ERR CNT!\t", severity: 0, id: 9, listOnly: true));
            Assert.IsNull(fixture.Translate("MAG #3 failed:  ERR CNT TIMEOUT!\t", severity: 0, id: 9, listOnly: true));
            Assert.IsNull(fixture.Translate("MAG #3 failed:  TIMEOUT ERR CNT!\t", severity: 2, id: 9, listOnly: true));
            Assert.IsNull(fixture.Translate("BARO #4 failed:  STALE!\t", severity: 0, id: 9, listOnly: true));
            Assert.AreEqual("Septentrio：不支持波特率 123456，改用默认值 230400", fixture.TranslateAssembled(
                "Septentrio: Baud rate 123456 is unsupported, falling back to default 230400", severity: 2));
            Assert.IsNull(fixture.TranslateAssembled(
                "Septentrio: Baud rate 123456 is unsupported, falling back to default 230401", severity: 2));
            Assert.IsNull(Px4(vehicle: 1).Translate("esc_id 3 found board revision: 1a", severity: 6, id: 9, listOnly: true));
        });

        [TestMethod]
        public void StatusTextCatalogUsesVerifiedSkyViperModeCodes() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Tmode: mode ALTH", (byte)6, (byte)1, "玩具模式：飞行模式为定高"),
                ("Tmode: mode ZZZZ", (byte)6, (byte)1, null),
                ("Tmode: mode ALTH", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("Tmode: mode ALTH", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsUnreachableShortFailsafeModesInEnglish() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040701ff, "dbe79216", new[]
            {
                ("RC Short Failsafe: switched to QHover", (byte)4, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("RC Short Failsafe: switched to QHover", (byte)4, (byte)1, (string)null),
                ("RC Short Failsafe: switched to FBWA", (byte)4, (byte)1, "遥控短时失联保护：已切换至 FBWA"),
                ("Flight mode RTL restored", (byte)6, (byte)1, "飞行模式已恢复为返航"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogUsesFiniteNestedArmingFailures() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: PRX2: No Data", (byte)2, (byte)1, "解锁前：PRX2：无数据"),
                ("Arm: PRX5: Not Connected", (byte)2, (byte)1, "解锁：PRX5：未连接"),
                ("PreArm: PRX0: No Data", (byte)2, (byte)1, null),
                ("Arm: PRX6: Not Connected", (byte)2, (byte)1, null),
                ("PreArm: RPM2_PIN=38, set SERVO12_FUNCTION=-1", (byte)2, (byte)1,
                    "解锁前：RPM2_PIN=38，请将 SERVO12_FUNCTION 设为 -1"),
                ("PreArm: RPM3_PIN not set", (byte)2, (byte)1, null),
                ("PreArm: OpenDroneID: DID_ENABLE must be 1", (byte)2, (byte)1,
                    "解锁前：OpenDroneID：DID_ENABLE 必须为 1"),
                ("PreArm: OpenDroneID: external device diagnostic", (byte)2, (byte)1, null),
                ("PreArm: Camera not ready", (byte)2, (byte)100, null),
                ("Arm: FENCE_ALT_MAX < FENCE_ALT_MIN", (byte)2, (byte)1,
                    "解锁：FENCE_ALT_MAX 小于 FENCE_ALT_MIN"),
                ("PreArm: Invalid FENCE_MARGIN value", (byte)4, (byte)1, null),
                ("PreArm: Baro: GPS alt error 126m (see BARO_ALTERR_MAX)", (byte)2, (byte)1,
                    "解锁前：气压计：GPS 高度误差 126 m（参见 BARO_ALTERR_MAX）"),
                ("PreArm: Baro: GPS alt error 126m", (byte)2, (byte)1, null),
                ("PreArm: SERIAL2_OPTIONS bit 10 ('no forward mavlink') must not be set; use MAVn_OPTIONS bit 1 instead",
                    (byte)2, (byte)1, "解锁前：SERIAL2_OPTIONS 的第 10 位（不转发 MAVLink）必须清除，请改用 MAVn_OPTIONS 的第 1 位"),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: PRX5: Not Connected", (byte)2),
                ("Arm: FENCE_ALT_MAX < FENCE_ALT_MIN", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Airspeed: 2 need pre-flight calibration", (byte)2, (byte)1,
                    "解锁前：空速计：2 需要在飞行前校准"),
                ("PreArm: Airspeed: 0 need pre-flight calibration", (byte)2, (byte)1, null),
                ("Arm: Missing mission item: vtol land", (byte)2, (byte)1, "解锁：缺少任务项：VTOL 着陆"),
                ("Arm: Missing mission item: custom", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Missing mission item: vtol land", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "unknown", new[]
            {
                ("PreArm: PRX2: No Data", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsAuditedHardwarePreArmVariants() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2", new[]
            {
                ("PreArm: vehicle outside fence", (byte)2, (byte)1, "解锁前：载具位于围栏外"),
                ("Arm: Invalid FENCE_ALT_MAX value", (byte)2, (byte)1, "解锁：FENCE_ALT_MAX 值无效"),
                ("PreArm: vehicle outside fence", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Arm: Invalid FENCE_ALT_MAX value", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: winch unhealthy", (byte)2, (byte)1, "解锁前：绞盘工作异常"),
                ("Arm: winch unhealthy", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Generator: Generator disabled, reboot required", (byte)2, (byte)1,
                    "解锁：发电机：已禁用，需要重启"),
                ("PreArm: Generator: No backend driver", (byte)2, (byte)1, "解锁前：发电机：缺少后端驱动"),
                ("PreArm: Generator: external controller status", (byte)2, (byte)1, null),
                ("PreArm: SERIAL10_OPTIONS bit 10 ('no forward mavlink') must not be set; use MAVn_OPTIONS bit 1 instead",
                    (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Generator: Generator disabled, reboot required", (byte)2) });
        });

        [TestMethod]
        public void StatusTextCatalogUsesTrackerMissionSelectionJumpProvenance() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040500ff, "7bd52436", new[]
            {
                ("Mission: 7 Jump 2/4", (byte)6, (byte)1, "任务 7：跳转 2/4"),
                ("Mission: 7 Jump 2/unlimited", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("Mission: 18 Jump 10/12", (byte)6, (byte)1, "任务 18：跳转 10/12"),
                ("Mission: 18 Jump 11/unlimited", (byte)6, (byte)1, "任务 18：跳转 11/不限次数"),
                ("Mission: 18 Jump 11/unlimited", (byte)6, (byte)100, null),
                ("Mission: 18 Jump 11/unlimited", (byte)4, (byte)1, null),
                ("Mission: 18 Jump 11/unknown", (byte)6, (byte)1, null),
                ("Mission: Returned to interrupted WP", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void CopterFrameRejectionSpeechKeepsTheOriginalAirframeScope() => InCulture("zh-CN", () =>
        {
            const string runup = "Mode change to Loiter failed: runup not complete";
            const string throttle = "Mode change to Acro failed: throttle too high";
            var cases = new[]
            {
                (runup, (byte)4, (byte)1, "切换为盘旋模式失败：旋翼尚未加速到工作转速"),
                (throttle, (byte)4, (byte)1, "切换为特技模式失败：油门过高"),
            };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", cases,
                expectedSpeechNotices: new[] { (runup, (byte)4) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", cases,
                expectedSpeechNotices: new[] { (throttle, (byte)4) });
        });

        [TestMethod]
        public void StatusTextCatalogUsesExactFlightStateValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Mode change to Loiter failed: requires position", (byte)4, (byte)1,
                    "切换为盘旋模式失败：需要有效位置"),
                ("Mode change to Unsupported failed: requires position", (byte)4, (byte)1, null),
                ("Mode change to Loiter failed: external condition", (byte)4, (byte)1, null),
                ("Mode change to Acro failed: requires position", (byte)4, (byte)1,
                    "切换为特技模式失败：需要有效位置"),
                ("Mode change to Avoid ADSB failed: init failed", (byte)4, (byte)1,
                    "切换为ADS-B 避让模式失败：初始化失败"),
                ("Mode change to Autotune failed: init failed", (byte)4, (byte)1,
                    "切换为自动调参模式失败：初始化失败"),
                ("Mode change to Acro failed: in RC failsafe", (byte)4, (byte)1,
                    "切换为特技模式失败：遥控失效保护已触发"),
                ("Mode change to Loiter failed: requires position", (byte)2, (byte)1, null),
                ("Radio Failsafe - Continuing Guided Mode", (byte)4, (byte)1,
                    "遥控链路失效保护：继续 GUIDED 模式"),
                ("Radio Failsafe - Continuing Guided Mode", (byte)4, (byte)100, null),
                ("PayloadPlace: Manual release", (byte)6, (byte)1, "载荷放置：手动释放"),
            }, expectedSpeechNotices: new[]
            {
                ("Mode change to Loiter failed: requires position", (byte)4),
                ("Mode change to Autotune failed: init failed", (byte)4),
                ("Mode change to Acro failed: in RC failsafe", (byte)4),
                ("Radio Failsafe - Continuing Guided Mode", (byte)4),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "92b0cd78", new[]
            {
                ("ZIGZAG: point A stored", (byte)6, (byte)1, "折线航行：已保存 A 点"),
                ("ZIGZAG: moving to nowhere", (byte)6, (byte)1, null),
                ("EKF Failsafe: changed to LAND Mode", (byte)2, (byte)1, "EKF 失效保护：已切换为着陆模式"),
                ("EKF Failsafe: changed to ACRO Mode", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("EKF Failsafe: changed to LAND Mode", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("Autotuning roll pitch yaw", (byte)6, (byte)1, "正在自动调参：横滚、俯仰、偏航"),
                ("Autotuning yaw roll", (byte)6, (byte)1, null),
                ("Soaring: Reached SOAR_ALT_MAX, restoring Cruise", (byte)6, (byte)1,
                    "滑翔：已达到 SOAR_ALT_MAX，正在恢复巡航模式"),
            });
        });

        [TestMethod]
        public void StatusTextCatalogChecksArmingValuesAndKnownInternalFlags() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Internal errors 0x100000 l:7 flow_of_ctrl", (byte)2, (byte)1,
                    "解锁前：内部错误（0x100000，第 7 行）：程序执行流程异常"),
                ("PreArm: Internal errors 0x100000 l:42 flow_of_ctrl", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x100000 l:4200 flow_of_ctrl", (byte)2, (byte)1,
                    "解锁前：内部错误（0x100000，第 4200 行）：程序执行流程异常"),
                ("Arm: Internal errors 0x1 l:65535 mapfailure", (byte)2, (byte)1,
                    "解锁：内部错误（0x1，第 65535 行）：日志映射失败"),
                ("Arm: Internal errors 0x1 l:65536 mapfailure", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x1 l:42 flow_of_ctrl", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x100001 l:7 mapfailure,flow_of_ctrl", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x100000 l:42 flow_of", (byte)2, (byte)1, null),
                ("PreArm: Pitch radio max too low", (byte)2, (byte)1, "解锁前：俯仰的遥控校准最大值过低"),
                ("PreArm: Steer radio max too low", (byte)2, (byte)1, null),
                ("Arm: Collective too high", (byte)2, (byte)1, null),
                ("PreArm: Throttle below failsafe", (byte)2, (byte)1, "解锁前：油门低于失效保护阈值"),
                ("PreArm: EKF velocity variance", (byte)2, (byte)1, "解锁前：EKF 速度估计方差过大"),
                ("PreArm: Internal errors 0x1 l:2 mapfailure", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Arm: Internal errors 0x1 l:65535 mapfailure", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Collective too high", (byte)2, (byte)1, "解锁：总距过高"),
                ("PreArm: Collective too high", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Collective too high", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Compass 2 not healthy", (byte)2, (byte)1, "解锁前：罗盘 2 状态异常"),
                ("PreArm: Compass 4 not healthy", (byte)2, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsOfficialGcsDiagnosticBoundaries() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("No ap_message for mavlink id (420)", (byte)6, (byte)1,
                    "没有与 MAVLink 消息 ID 420 对应的内部消息"),
                ("No ap_message for mavlink id (4294967295)", (byte)6, (byte)1,
                    "没有与 MAVLink 消息 ID 4294967295 对应的内部消息"),
                ("No ap_message for mavlink id (4294967296)", (byte)6, (byte)1, null),
                ("No ap_message for mavlink id (420)", (byte)6, (byte)100, null),
                ("No ap_message for mavlink id (420)", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("Received message (MOUNT_CONFIGURE) is deprecated", (byte)4, (byte)1,
                    "收到的消息（MOUNT_CONFIGURE）已弃用"),
                ("Received message (UNKNOWN_MESSAGE) is deprecated", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Ignoring SET_POSITION_TARGET_LOCAL_NED; set ACC_IGNORE in mask", (byte)6, (byte)1,
                    "已忽略 SET_POSITION_TARGET_LOCAL_NED，请在掩码中设置 ACC_IGNORE"),
                ("Ignoring SET_POSITION_TARGET_LOCAL; set ACC_IGNORE in mask", (byte)6, (byte)1, null),
                ("No ap_message for mavlink id (420)", (byte)6, (byte)1,
                    "没有与 MAVLink 消息 ID 420 对应的内部消息"),
            }, expectedSpeechNotices: new[]
            {
                ("Ignoring SET_POSITION_TARGET_LOCAL_NED; set ACC_IGNORE in mask", (byte)6),
            });
        });

        [TestMethod]
        public void StatusTextCatalogKeepsFiniteFirmwareLabelsAndBounds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Configure PRX2_MIN and PRX2_MAX", (byte)2, (byte)1, "请配置 PRX2_MIN 和 PRX2_MAX"),
                ("Configure PRX2_MIN and PRX1_MAX", (byte)2, (byte)1, null),
                ("Configure PRX5_MIN and PRX5_MAX", (byte)2, (byte)1, null),
                ("Circle and Polygon fences in 7.5m", (byte)5, (byte)1, "圆形、多边形围栏：距离边界 7.5 m"),
                ("Circle and Polygon fences in -7.5m", (byte)5, (byte)1, null),
                ("Circle fence active", (byte)5, (byte)1, "圆形围栏：已启用"),
                ("RCInput: decoding SBUS (Bytes)", (byte)7, (byte)1, "遥控输入：正在解码 SBUS（串口字节）"),
                ("RCInput: decoding SBUS (Unknown)", (byte)7, (byte)1, null),
                ("AHRS: External active", (byte)6, (byte)1, "AHRS：外部姿态航向参考系统已启用"),
            }, expectedSpeechNotices: new[] { ("Circle and Polygon fences in 7.5m", (byte)5) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Saved gains for Yaw(E)", (byte)5, (byte)1, "自动调参：已保存偏航（E）增益"),
                ("AutoTune: Roll Rate D Up", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("AutoTune: Roll Rate D Up", (byte)6, (byte)1, "自动调参：横滚，提高角速度 D"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("Frame: QUAD", (byte)6, (byte)1, "机架：四旋翼"),
                ("Frame: CUSTOM", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("QuadPlane initialised, Frame: QUAD/X", (byte)6, (byte)1, "QuadPlane 已初始化，机架：四旋翼/X"),
                ("QuadPlane initialised, Frame: QUAD/custom", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogUsesReviewedFailurePhaseAndVariant() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: VTOL Fwd Throttle is not zero", (byte)2, (byte)1, "解锁：VTOL 前向油门未归零"),
                ("PreArm: VTOL Fwd Throttle is not zero", (byte)2, (byte)1, null),
                ("Arm: winch unhealthy", (byte)2, (byte)1, "解锁：绞盘工作异常"),
                ("PreArm: Airspeed: 2 need pre-flight calibration", (byte)2, (byte)1,
                    "解锁前：空速计：2 需要在飞行前校准"),
                ("PreArm: Airspeed: 0 need pre-flight calibration", (byte)2, (byte)1, null),
                ("Motor Test: Check frame class and type", (byte)2, (byte)1, "电机测试：请检查机架类别和类型"),
                ("Motor Test: Disabled on heli", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: VTOL Fwd Throttle is not zero", (byte)2),
                ("Arm: winch unhealthy", (byte)2),
                ("Motor Test: Check frame class and type", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("Motor Test: Disabled on heli", (byte)2, (byte)1, "电机测试：直升机不支持此功能"),
            }, expectedSpeechNotices: new[] { ("Motor Test: Disabled on heli", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: Check fence", (byte)2, (byte)1, "解锁前：请检查围栏"),
                ("Arm: Check fence", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040603ff, "3fc7011a", new[]
            {
                ("Soaring: Thermal detected, entering THERMAL", (byte)6, (byte)1,
                    "滑翔：探测到热气流，正在进入热气流盘旋模式"),
                ("Soaring: Thermal detected, entering EXTERNAL", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogUsesRecoveredLegacyProviderValues() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: fence requires position", (byte)2, (byte)1, "解锁前：围栏需要有效位置"),
                ("PreArm: Fences invalid", (byte)2, (byte)1, "解锁前：围栏无效"),
                ("PreArm: custom fence failure", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040400ff, "502702df", new[]
            {
                ("Arm: winch unhealthy", (byte)2, (byte)1, "解锁：绞盘工作异常"),
                ("Arm: winch unhealthy", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Arm: winch unhealthy", (byte)2) });
            const string deprecated = "Received message (MAVLINK_MSG_ID_SET_HOME_POSITION) is deprecated";
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", new[]
            {
                (deprecated, (byte)4, (byte)1, "收到的消息（MAVLINK_MSG_ID_SET_HOME_POSITION）已弃用"),
                ("Received message (MAVLINK_MSG_ID_SET_HOME_POSITION)", (byte)4, (byte)1, null),
                ("Received message (SET_HOME_POSITION) is deprecated", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040200ff, "ce668594", new[]
            {
                (deprecated, (byte)4, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040102ff, "20416b38", new[]
            {
                ("QuadPlane initialised, class: QUAD, type: X", (byte)6, (byte)1, "QuadPlane 已初始化，机架类别：四旋翼，类型：X"),
                ("QuadPlane initialised, class: QUAD, type: CUSTOM", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040200ff, "44735215", new[]
            {
                ("QuadPlane initialised, Frame: QUAD/X", (byte)6, (byte)1, "QuadPlane 已初始化，机架：四旋翼/X"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040500ff, "53ad2c2a", new[]
            {
                ("Motor Test: Check frame class and type", (byte)2, (byte)1, "电机测试：请检查机架类别和类型"),
                ("Motor Test: Disabled on heli", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Motor Test: Check frame class and type", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040500ff, "53ad2c2a", new[]
            {
                ("Motor Test: Disabled on heli", (byte)2, (byte)1, "电机测试：直升机不支持此功能"),
            }, expectedSpeechNotices: new[] { ("Motor Test: Disabled on heli", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040100ff, "f2af3c7e", new[]
            {
                ("Frame: VECTORED_6DOF", (byte)6, (byte)1, "机架：矢量六自由度"),
                ("Frame: CUSTOM", (byte)6, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogChecksLegacyInternalErrorCallbackBounds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: Internal errors 0x100000 l:7 flow_of_ctrl", (byte)2, (byte)1,
                    "解锁前：内部错误（0x100000，第 7 行）：程序执行流程异常"),
                ("PreArm: Internal errors 0x100000 l:42 flow_of_ctrl", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x100000 l:4200 flow_of_ctrl", (byte)2, (byte)1,
                    "解锁前：内部错误（0x100000，第 4200 行）：程序执行流程异常"),
                ("PreArm: Internal errors 0x100000 l:4200 flow_of", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", new[]
            {
                ("PreArm: Internal errors 0x1 l:65535 mapfailure", (byte)2, (byte)1,
                    "解锁前：内部错误（0x1，第 65535 行）：日志映射失败"),
                ("PreArm: Internal errors 0x1 l:65536 mapfailure", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x1 l:65535 mapfailure", (byte)2, (byte)100, null),
                ("Arm: Internal errors 0x1 l:65535 mapfailure", (byte)2, (byte)1, null),
                ("PreArm: Internal errors 0x1 l:42 flow_of_ctrl", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("Arm: Internal errors 0x1 l:0 mapfailure", (byte)2, (byte)1,
                    "解锁：内部错误（0x1，第 0 行）：日志映射失败"),
                ("Arm: Internal errors 0x1 l:0 mapfailure", (byte)4, (byte)1, null),
                ("Arm: Internal errors 0x100001 l:7 mapfailure,flow_of_ctrl", (byte)2, (byte)1, null),
                ("Arm: Internal errors 0x40000000 l:7 unknown", (byte)2, (byte)1, null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogMatchesBoundedPrimaryIoPreArmDiagnostics() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: RELAY2_PIN=-32768 invalid", (byte)2, (byte)1, "解锁前：RELAY2_PIN=-32768 无效"),
                ("Arm: RELAY4_PIN=53, set SERVO12_FUNCTION=-1", (byte)2, (byte)1,
                    "解锁：RELAY4_PIN=53，请将 SERVO12_FUNCTION 设为 -1"),
                ("PreArm: pin conflict RELAY1_PIN = RELAY6_PIN", (byte)2, (byte)1,
                    "解锁前：引脚冲突，RELAY1_PIN = RELAY6_PIN"),
                ("PreArm: BTN_PIN4=-128 invalid", (byte)2, (byte)1, "解锁前：BTN_PIN4=-128 无效"),
                ("Arm: BTN_PIN2=53, set SERVO12_FUNCTION=-1", (byte)2, (byte)1,
                    "解锁：BTN_PIN2=53，请将 SERVO12_FUNCTION 设为 -1"),
                ("Arm: OSD_TYPE2 not compatible with first OSD", (byte)2, (byte)1, "解锁：OSD_TYPE2 与第一个 OSD 不兼容"),
                ("PreArm: In OSD menu", (byte)2, (byte)1, "解锁前：仍在 OSD 菜单中"),
                ("PreArm: BTN_PIN5=12 invalid", (byte)2, (byte)1, null),
                ("PreArm: BTN_PIN2=128 invalid", (byte)2, (byte)1, null),
                ("PreArm: BTN_PIN2=-1 invalid", (byte)2, (byte)1, null),
                ("PreArm: RELAY17_PIN=12 invalid", (byte)2, (byte)1, null),
                ("PreArm: RELAY2_PIN=-32769 invalid", (byte)2, (byte)1, null),
                ("PreArm: RELAY2_PIN=32768 invalid", (byte)2, (byte)1, null),
                ("Arm: RELAY4_PIN=53, set SERVO12_FUNCTION=-", (byte)2, (byte)1, null),
                ("PreArm: OSD_TYPE2 not compatible with first OSD", (byte)4, (byte)1, null),
                ("PreArm: OSD_TYPE2 not compatible with first OSD", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: RELAY4_PIN=53, set SERVO12_FUNCTION=-1", (byte)2),
                ("Arm: BTN_PIN2=53, set SERVO12_FUNCTION=-1", (byte)2),
                ("Arm: OSD_TYPE2 not compatible with first OSD", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ff, "1511f271", new[]
            {
                ("PreArm: OSD_TYPE2 not compatible with first OSD", (byte)2, (byte)1, "解锁前：OSD_TYPE2 与第一个 OSD 不兼容"),
                ("PreArm: RELAY2_PIN=32767 invalid", (byte)2, (byte)1, "解锁前：RELAY2_PIN=32767 无效"),
                ("PreArm: local callback text", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: RELAY2_PIN=53 invalid", (byte)2, (byte)1, (string)null),
            });
            InCulture("en-US", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: BTN_PIN2=53 invalid", (byte)2, (byte)1, (string)null),
            }));
        });

        [TestMethod]
        public void StatusTextCatalogMatchesOfficialIoMcuBannerFields() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231"),
                ("IOMCU: fff ffff ffffffff", (byte)6, (byte)1, "IOMCU：设备 ID fff，修订号 ffff，CPU ID ffffffff"),
                ("IOMCU: 0 0 0", (byte)6, (byte)1, "IOMCU：设备 ID 0，修订号 0，CPU ID 0"),
                ("IOMCU: ffff 2003 411fc231", (byte)6, (byte)1, null),
                ("IOMCU: 410 20030 411fc231", (byte)6, (byte)1, null),
                ("IOMCU: 410 2003 411fc2310", (byte)6, (byte)1, null),
                ("IOMCU: 041 2003 411fc231", (byte)6, (byte)1, null),
                ("IOMCU: 410 2003", (byte)6, (byte)1, null),
                ("IOMCU: 410 2003 411fc231", (byte)4, (byte)1, null),
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)100, null),
            }, expectedSpeechNotices: new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6),
                ("IOMCU: fff ffff ffffffff", (byte)6),
                ("IOMCU: 0 0 0", (byte)6),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040701ff, "dbe79216", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231"),
            }, expectedSpeechNotices: new[] { ("IOMCU: 410 2003 411fc231", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097d", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogMatchesIoMcuBannerOnVerifiedLegacyBuilds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.OCTOROTOR, 0x040500ff, "53ad2c2a", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231"),
                ("IOMCU: fff ffff ffffffff", (byte)6, (byte)1, "IOMCU：设备 ID fff，修订号 ffff，CPU ID ffffffff"),
                ("IOMCU: 410 2003", (byte)6, (byte)1, null),
                ("IOMCU: 410 2003 411fc231", (byte)4, (byte)1, null),
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)100, null),
            }, expectedSpeechNotices: new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6),
                ("IOMCU: fff ffff ffffffff", (byte)6),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040603ff, "3fc7011a", new[]
            {
                ("IOMCU: 0 0 0", (byte)6, (byte)1, "IOMCU：设备 ID 0，修订号 0，CPU ID 0"),
                ("IOMCU: 410 2003 411FC231", (byte)6, (byte)1, null),
                ("IOMCU: 410 2003 411fc2310", (byte)6, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("IOMCU: 0 0 0", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040600ff, "9cc2b9d5", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231"),
            }, expectedSpeechNotices: new[] { ("IOMCU: 410 2003 411fc231", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231"),
            }, expectedSpeechNotices: new[] { ("IOMCU: 410 2003 411fc231", (byte)6) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040603ff, "3fc7011b", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, (string)null),
            });
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040603ff, "3fc7011a", new[]
            {
                ("IOMCU: 410 2003 411fc231", (byte)6, (byte)1, (string)null),
            }));
        });

        [TestMethod]
        public void StatusTextCatalogUsesLegacyProximityInstanceBounds() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("PreArm: PRX1: No Data", (byte)2, (byte)1, "解锁前：PRX1：无数据"),
                ("Arm: PRX3: Not Connected", (byte)2, (byte)1, "解锁：PRX3：未连接"),
                ("PreArm: PRX4: No Data", (byte)2, (byte)1, null),
                ("PreArm: PRX01: No Data", (byte)2, (byte)1, null),
                ("PreArm: PRX1: No Data", (byte)2, (byte)100, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040400ff, "710b94a8", new[]
            {
                ("PreArm: PRX2: Not Connected", (byte)2, (byte)1, "解锁前：PRX2：未连接"),
                ("Arm: PRX3: No Data", (byte)2, (byte)1, "解锁：PRX3：无数据"),
                ("Arm: PRX4: Not Connected", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: PRX3: No Data", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", new[]
            {
                ("PreArm: PRX3: No Data", (byte)2, (byte)1, "解锁前：PRX3：无数据"),
                ("PreArm: PRX5: No Data", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040600ff, "9cc2b9d5", new[]
            {
                ("PreArm: PRX5: No Data", (byte)2, (byte)1, "解锁前：PRX5：无数据"),
                ("Arm: PRX4: Not Connected", (byte)2, (byte)1, "解锁：PRX4：未连接"),
                ("PreArm: PRX6: No Data", (byte)2, (byte)1, null),
                ("PreArm: PRX5: No Data", (byte)4, (byte)1, null),
                ("Arm: PRX4: Not Connect", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: PRX4: Not Connected", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", new[]
            {
                ("PreArm: PRX1: No Data", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsNativeTrackerRepeatDistanceOnly() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040500ff, "7bd52436", new[]
            {
                ("Resume repeat dist set to 42 m", (byte)6, (byte)1, "任务恢复重走距离设为 42 m"),
                ("Resume repeat dist set to 0 m", (byte)6, (byte)1, "任务恢复重走距离设为 0 m"),
                ("Resume repeat dist set to -1 m", (byte)6, (byte)1, null),
                ("Resume repeat dist set to 42", (byte)6, (byte)1, null),
                ("Mission: Returned to interrupted WP", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("Resume repeat dist set to 65535 m", (byte)6, (byte)1, "任务恢复重走距离设为 65535 m"),
                ("Resume repeat dist set to 42 m", (byte)4, (byte)1, null),
                ("Resume repeat dist set to 42 m", (byte)6, (byte)100, null),
                ("Landing abort sequence start", (byte)6, (byte)1, null),
                ("Return path active", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097d", new[]
            {
                ("Resume repeat dist set to 42 m", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogMatchesOnlyFixedAvoidancePreArmBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: BendyRuler OA requires reboot", (byte)2, (byte)1, "解锁前：BendyRuler 避障需要重启"),
                ("PreArm: Dijkstra OA requires reboot", (byte)2, (byte)1, "解锁前：Dijkstra 避障需要重启"),
                ("PreArm: OA requires reboot", (byte)2, (byte)1, null),
                ("Arm: Dijkstra OA requires reboot", (byte)2, (byte)1, null),
                ("PreArm: Check Object Avoidance", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040400ff, "9279df61", new[]
            {
                ("PreArm: Dijkstra OA requires reboot", (byte)2, (byte)1, "解锁前：Dijkstra 避障需要重启"),
                ("Arm: OA requires reboot", (byte)2, (byte)1, "解锁：避障功能需要重启"),
                ("Arm: OA requires reboot", (byte)4, (byte)1, null),
                ("PreArm: OA requires reboot", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Arm: OA requires reboot", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HEXAROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: BendyRuler OA requires reboot", (byte)2, (byte)1, "解锁：BendyRuler 避障需要重启"),
                ("PreArm: OA requires reboot", (byte)2, (byte)1, "解锁前：避障功能需要重启"),
                ("PreArm: BendyRuler OA requires reboo", (byte)2, (byte)1, null),
                ("PreArm: OA requires reboot now", (byte)2, (byte)1, null),
                ("Arm: Scripting: failed to start", (byte)2, (byte)1, null),
                ("PreArm: Scripting: external device said to reboot", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: BendyRuler OA requires reboot", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: OA requires reboot", (byte)2, (byte)1, (string)null),
            });
            InCulture("en-US", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: OA requires reboot", (byte)2, (byte)1, (string)null),
            }));
        });

        [TestMethod]
        public void StatusTextCatalogMatchesVerifiedLegacyGeneratorBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: Generator: Generator disabled, reboot reqired", (byte)2, (byte)1, "解锁前：发电机：已禁用，需要重启"),
                ("PreArm: Generator: Generator disabled, reboot reqi", (byte)2, (byte)1, null),
                ("PreArm: Generator: Generator disabled, reboot required", (byte)2, (byte)1, null),
                ("PreArm: Generator: No backend driver", (byte)2, (byte)1, "解锁前：发电机：缺少后端驱动"),
                ("Arm: Generator: No backend driver", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040200ff, "44735215", new[]
            {
                ("PreArm: Generator: Not healthy", (byte)2, (byte)1, "解锁前：发电机：工作异常"),
                ("PreArm: Generator: Status not running", (byte)2, (byte)1, "解锁前：发电机：状态为未运行"),
                ("PreArm: Generator: error: Overload", (byte)2, (byte)1, "解锁前：发电机：错误：过载"),
                ("PreArm: Generator: error: LowBatteryVoltage", (byte)2, (byte)1, "解锁前：发电机：错误：电池电压低"),
                ("PreArm: Generator: Status not running", (byte)4, (byte)1, null),
                ("PreArm: Generator: Not healthy", (byte)2, (byte)100, null),
                ("PreArm: Generator: error: external message", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040200ff, "ce668594", new[]
            {
                ("PreArm: Generator: need a servo output channel", (byte)2, (byte)1, "解锁前：发电机：需要一个舵机输出通道"),
                ("PreArm: Generator: requested state is not RUN", (byte)2, (byte)1, "解锁前：发电机：请求状态不是 RUN"),
                ("PreArm: Generator: not running", (byte)2, (byte)1, "解锁前：发电机：未运行"),
                ("PreArm: Generator: requires maintenance", (byte)2, (byte)1, null),
                ("PreArm: Generator: Fuel cell err code <12>", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040100ff, "f2af3c7e", new[]
            {
                ("PreArm: Generator: error: MaintenanceRequired", (byte)2, (byte)1, "解锁前：发电机：错误：需要维护"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a57", new[]
            {
                ("PreArm: Generator: No backend driver", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsFixedCopterAndRoverAhrsPreArmBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: AHRS: Not healthy", (byte)2, (byte)1, "解锁前：AHRS：工作异常"),
                ("PreArm: AHRS: EKF3 not started", (byte)2, (byte)1, "解锁前：AHRS：EKF3 尚未启动"),
                ("PreArm: AHRS: EK3_MAG_CAL and EK3_SRC1_YAW inconsistent", (byte)2, (byte)1,
                    "解锁前：AHRS：EK3_MAG_CAL 与 EK3_SRC1_YAW 不一致"),
                ("PreArm: AHRS: not using configured AHRS type", (byte)2, (byte)1, null),
                ("Arm: AHRS: Not healthy", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HEXAROTOR, 0x040300ff, "93448b71", new[]
            {
                ("PreArm: AHRS: not using configured AHRS type", (byte)2, (byte)1, null),
                ("Arm: AHRS: EKF3 not started", (byte)2, (byte)1, "解锁：AHRS：EKF3 尚未启动"),
                ("Arm: AHRS: invalid EKF type", (byte)2, (byte)1, null),
                ("Arm: AHRS: no EKF3 cores", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: AHRS: Not healthy", (byte)2, (byte)1, "解锁：AHRS：工作异常"),
                ("PreArm: AHRS: not using configured AHRS type", (byte)2, (byte)1, "解锁前：AHRS：未使用配置的 AHRS 后端"),
                ("Arm: AHRS: EK3_MAG_CAL and EK3_SRC1_YAW inconsistent", (byte)2, (byte)1,
                    "解锁：AHRS：EK3_MAG_CAL 与 EK3_SRC1_YAW 不一致"),
                ("PreArm: AHRS: EK3_MAG_CAL and EK3_SRC1_YAW inconsi", (byte)2, (byte)1, null),
                ("PreArm: AHRS: EKF3 not started", (byte)4, (byte)1, null),
                ("PreArm: AHRS: Not healthy", (byte)2, (byte)100, null),
                ("PreArm: AHRS: external backend supplied text", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: AHRS: Not healthy", (byte)2),
                ("Arm: AHRS: EK3_MAG_CAL and EK3_SRC1_YAW inconsistent", (byte)2),
            });
            // AP_Arming_Plane runs the same AHRS pre-arm check for this pinned source.
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AHRS: Not healthy", (byte)2, (byte)1, "解锁前：AHRS：工作异常"),
                ("PreArm: AHRS: Not healthy", (byte)2, (byte)100, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: AHRS: EKF3 not started", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogMatchesFixedCopterAndQuadPlaneMotorPreArmBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("PreArm: Motors: Check frame class and type", (byte)2, (byte)1, "解锁前：电机：请检查机架类别和类型"),
                ("Arm: Motors: SPIN_ARM higher than SPIN_MIN", (byte)2, (byte)1, "解锁：电机：SPIN_ARM 大于 SPIN_MIN"),
                ("PreArm: Motors: Check MOT_PWM_MIN and MOT_PWM_MAX", (byte)2, (byte)1, null),
                ("PreArm: Motors: no SERVOx_FUNCTION set to Motor2", (byte)2, (byte)1,
                    "解锁前：电机：未将任何 SERVOx_FUNCTION 设为 Motor2"),
                ("PreArm: Motors: no SERVOx_FUNCTION set to Motor13", (byte)2, (byte)1, null),
                ("PreArm: Motors: Check frame class and type", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040300ff, "93448b71", new[]
            {
                ("Arm: Motors: Servo Test is still running", (byte)2, (byte)1, "解锁：电机：舵机测试仍在进行"),
                ("PreArm: Motors: H_RSC_MODE invalid", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HEXAROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Motors: Check MOT_PWM_MIN and MOT_PWM_MAX", (byte)2, (byte)1,
                    "解锁前：电机：请检查 MOT_PWM_MIN 和 MOT_PWM_MAX"),
                ("Arm: Motors: MOT_SPIN_ARM > MOT_SPIN_MIN", (byte)2, (byte)1, "解锁：电机：MOT_SPIN_ARM 大于 MOT_SPIN_MIN"),
                ("PreArm: Motors: H_RSC_MODE invalid", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Motors: MOT_SPIN_ARM > MOT_SPIN_MIN", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Motors: H_RSC_MODE invalid", (byte)2, (byte)1, "解锁前：电机：H_RSC_MODE 无效"),
                ("Arm: Motors: H_SW1_H3_PHANG out of range", (byte)2, (byte)1, "解锁：电机：H_SW1_H3_PHANG 超出范围"),
                ("PreArm: Motors: Set H_COL_ANG_MIN to measured min blade pitch in deg", (byte)2, (byte)1,
                    "解锁前：电机：将 H_COL_ANG_MIN 设为实测最小桨距角（度）"),
                ("PreArm: Motors: Set H_COL_ANG_MIN to measured min ", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Motors: H_SW1_H3_PHANG out of range", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040500ff, "53ad2c2a", new[]
            {
                ("PreArm: Motors: Set H_COL_ANG_MIN to measured min blade pitch in deg", (byte)2, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Motors: Check Q_M_PWM_MIN and Q_M_PWM_MAX", (byte)2, (byte)1,
                    "解锁前：电机：请检查 Q_M_PWM_MIN 和 Q_M_PWM_MAX"),
                ("Arm: Motors: Q_M_SPIN_ARM > Q_M_SPIN_MIN", (byte)2, (byte)1, "解锁：电机：Q_M_SPIN_ARM 大于 Q_M_SPIN_MIN"),
                ("PreArm: Motors: Servo Test is still running", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Motors: Q_M_SPIN_ARM > Q_M_SPIN_MIN", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Motors: no SERVOx_FUNCTION set to Motor7 for tail servo", (byte)2, (byte)1,
                    "解锁：电机：未将任何 SERVOx_FUNCTION 设为尾舵机 Motor7"),
                ("PreArm: Motors: Check MOT_PWM_MIN and MOT_PWM_MAX", (byte)2, (byte)1, null),
                ("PreArm: Motors: Check Q_M_PWM_MIN and Q_M_PWM_MAX", (byte)2, (byte)100, null),
            }, expectedSpeechNotices: new[] { ("Arm: Motors: no SERVOx_FUNCTION set to Motor7 for tail servo", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Motors: Check frame class and type", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedGenericPreArmCallbacks() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Pin 255 disabled (ISR flood)", (byte)2, (byte)1, "解锁前：引脚 255 已禁用（中断过于频繁）"),
                ("PreArm: Pin 256 disabled (ISR flood)", (byte)2, (byte)1, null),
                ("PreArm: Pin 255 disabled (ISR flood)", (byte)4, (byte)1, null),
                ("PreArm: Pin 255 disabled (ISR flood)", (byte)2, (byte)42, null),
                ("PreArm: Rangefinder A: Not Detected", (byte)2, (byte)1, "解锁前：测距仪 A：未检测到"),
                ("PreArm: Rangefinder a: Not Detected", (byte)2, (byte)1, null),
                ("PreArm: Rangefinder B: Not Detected", (byte)2, (byte)1, null),
                ("PreArm: RNGFND10_PIN=-128 invalid", (byte)2, (byte)1, "解锁前：RNGFND10_PIN=-128 无效"),
                ("PreArm: RNGFND10_PIN=-1 invalid", (byte)2, (byte)1, null),
                ("PreArm: waiting for terrain data", (byte)2, (byte)1, "解锁前：正在等待地形数据"),
                ("PreArm: Compass 2 not found", (byte)2, (byte)1, "解锁前：未找到罗盘 2"),
                ("PreArm: Compass 4 not found", (byte)2, (byte)1, null),
                ("Arm: FFT config MAXHZ 240Hz > 120Hz", (byte)2, (byte)1, "解锁：FFT 配置 MAXHZ 240 Hz 超过 120 Hz"),
                ("Arm: FFT self-test failed, max error 3.125000Hz", (byte)2, (byte)1,
                    "解锁：FFT 自检失败，最大误差为 3.125000 Hz"),
                ("Arm: FFT self-test failed, max error NaNHz", (byte)2, (byte)1, null),
                ("Arm: Gyro 2 rate 500Hz < loop rate*1.8 720Hz", (byte)2, (byte)1,
                    "解锁：陀螺仪 2 的采样率 500 Hz 低于循环频率的 1.8 倍（720 Hz）"),
                ("PreArm: GPS[2] yaw not available", (byte)2, (byte)1, "解锁前：GPS[2] 航向不可用"),
                ("Arm: Same Node Id 12 set for multiple GPS", (byte)2, (byte)1, "解锁：多个 GPS 配置了相同的节点 ID 12"),
                ("Arm: Same Node Id 0 set for multiple GPS", (byte)2, (byte)1, null),
                ("Arm: Battery 9 unhealthy", (byte)2, (byte)1, "解锁：电池 9：工作异常"),
                ("Arm: Battery 10 unhealthy", (byte)2, (byte)1, null),
                ("PreArm: Battery 2 voltage failsafe critical >= low", (byte)2, (byte)1, null),
                ("PreArm: IM_STB_COL_1 out of range", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: FFT config MAXHZ 240Hz > 120Hz", (byte)2),
                ("Arm: FFT self-test failed, max error 3.125000Hz", (byte)2),
                ("Arm: Gyro 2 rate 500Hz < loop rate*1.8 720Hz", (byte)2),
                ("Arm: Same Node Id 12 set for multiple GPS", (byte)2),
                ("Arm: Battery 9 unhealthy", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: IM_STB_COL_1 out of range", (byte)2, (byte)1, "解锁前：IM_STB_COL_1 超出范围"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040600ff, "9cc2b9d5", new[]
            {
                ("PreArm: Vehicle breaching Max Alt and Polygon fences", (byte)2, (byte)1,
                    "解锁前：载具正在违反最大高度围栏、多边形围栏"),
                ("PreArm: Vehicle breaching Max Alt and Polygon fence", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040400ff, "502702df", new[]
            {
                ("PreArm: winch unhealthy", (byte)2, (byte)1, "解锁前：绞盘工作异常"),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: AHRS not healthy", (byte)2, (byte)1, "解锁前：姿态航向参考系统状态异常"),
                ("PreArm: Need 3D Fix", (byte)2, (byte)1, "解锁前：需要三维定位"),
                ("PreArm: no EKF3 cores", (byte)2, (byte)1, "解锁前：未建立 EKF3 核心"),
                ("PreArm: EKF3 still initialising", (byte)2, (byte)1, "解锁前：EKF3 仍在初始化"),
                ("PreArm: EKF starting GPS checks", (byte)2, (byte)1, "解锁前：EKF 正在开始 GPS 检查"),
                ("PreArm: Waiting for 3D fix", (byte)2, (byte)1, "解锁前：正在等待三维定位"),
            }, expectedSpeechNotices: new[] { ("PreArm: AHRS not healthy", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: waiting for terrain data", (byte)2, (byte)1, (string)null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Pin 255 disabled (ISR flood)", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsOnlyCompleteVerifiedNumericPreArmReasons() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040000ff, "49693540", new[]
            {
                ("PreArm: GPS drift 4.2m (needs 3.0)", (byte)2, (byte)1, "解锁前：GPS 漂移 4.2 m（要求 3.0）"),
                ("PreArm: GPS vertical speed 1.25m/s (needs 0.30)", (byte)2, (byte)1,
                    "解锁前：GPS 垂向速度 1.25 m/s（要求 0.30）"),
                ("PreArm: GPS vertical speed 10.00m/s (needs 0.30", (byte)2, (byte)1, null),
                ("PreArm: GPS horizontal speed 1.25m/s (needs 0.3", (byte)2, (byte)1, null),
                ("PreArm: GPS horiz error 12.5m (needs 5.0)", (byte)2, (byte)1, "解锁前：GPS 水平误差 12.5 m（要求 5.0）"),
                ("PreArm: GPS horiz error 1.0e+08m (needs 5.0)", (byte)2, (byte)1, "解锁前：GPS 水平误差 1.0e+08 m（要求 5.0）"),
                ("PreArm: GPS horiz error 10000000.0m (needs 1000.0)", (byte)2, (byte)1, null),
                ("PreArm: GPS vert error 12.5m (needs < 7.5)", (byte)2, (byte)1, "解锁前：GPS 垂直误差 12.5 m（要求低于 7.5）"),
                ("PreArm: GPS speed error 1.4 (needs < 1.0)", (byte)2, (byte)1, "解锁前：GPS 速度误差 1.4（要求低于 1.0）"),
                ("PreArm: GPS speed error 1.4 (needs 1.0)", (byte)2, (byte)1, null),
                ("PreArm: GPS HDOP 2.5 (needs 2.5)", (byte)2, (byte)1, "解锁前：GPS 水平精度因子 2.5（要求 2.5）"),
                ("PreArm: GPS HDOP 655.3 (needs 2.5)", (byte)2, (byte)1, "解锁前：GPS 水平精度因子 655.3（要求 2.5）"),
                ("PreArm: GPS HDOP 655.4 (needs 2.5)", (byte)2, (byte)1, null),
                ("PreArm: GPS numsats 5 (needs 6)", (byte)2, (byte)1, "解锁前：GPS 卫星数 5（要求 6）"),
                ("PreArm: GPS numsats 6 (needs 6)", (byte)2, (byte)1, null),
                ("PreArm: Mag yaw error x=1.7 y=0.8", (byte)2, (byte)1, "解锁前：磁航向误差 x=1.7 y=0.8"),
                ("PreArm: Mag yaw error x=1000000. y=9999999.", (byte)2, (byte)1,
                    "解锁前：磁航向误差 x=1000000. y=9999999."),
                ("PreArm: Mag yaw error x=-9999999.0 y=-9999999.0", (byte)2, (byte)1, null),
                ("PreArm: Mag yaw error x=1.7 y=nan", (byte)2, (byte)1, null),
                ("PreArm: GPS numsats 5 (needs 6)", (byte)4, (byte)1, null),
                ("PreArm: GPS numsats 5 (needs 6)", (byte)2, (byte)42, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: GPS numsats 5 (needs 6)", (byte)2, (byte)1, null),
                ("PreArm: Generator: no messages in 2001ms", (byte)2, (byte)1, "解锁前：发电机：2001 ms 内未收到消息"),
                ("PreArm: Generator: no messages in 2000ms", (byte)2, (byte)1, null),
                ("PreArm: Generator: no messages in 4294967295ms", (byte)2, (byte)1, "解锁前：发电机：4294967295 ms 内未收到消息"),
                ("PreArm: Generator: unknown error: 1U<<15", (byte)2, (byte)1, "解锁前：发电机：未知错误：1U<<15"),
                ("PreArm: Generator: unknown error: 1U<<16", (byte)2, (byte)1, null),
                ("PreArm: Generator: Generator warming up (78%)", (byte)2, (byte)1, "解锁前：发电机：正在预热（78%）"),
                ("PreArm: Generator: Generator warming up (78%", (byte)2, (byte)1, null),
                ("PreArm: Generator: Fuel cell err code <32>", (byte)2, (byte)1, "解锁前：发电机：燃料电池故障码 <32>"),
                ("PreArm: Generator: Fuel cell err code <34>", (byte)2, (byte)1, null),
                ("PreArm: Generator: Fuel cell err code <0x4000000>", (byte)2, (byte)1, "解锁前：发电机：燃料电池故障码 <0x4000000>"),
                ("PreArm: Generator: Fuel cell err code <0x80000000>", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("Arm: Motors: no SERVOx_FUNCTION set to Motor12", (byte)2, (byte)1,
                    "解锁：电机：未将任何 SERVOx_FUNCTION 设为 Motor12"),
                ("Arm: Motors: no SERVOx_FUNCTION set to Motor13", (byte)2, (byte)1, null),
                ("PreArm: Motors: SPIN_MIN too high 0.30, max 0.3", (byte)2, (byte)1, "解锁前：电机：SPIN_MIN 0.30 过高（上限 0.3）"),
                ("PreArm: Motors: SPIN_MIN too high 0.29, max 0.3", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Motors: Q_M_SPIN_MIN too high 0.35 > 0.3", (byte)2, (byte)1, "解锁：电机：Q_M_SPIN_MIN 0.35 过高（> 0.3）"),
                ("Arm: Motors: MOT_SPIN_MIN too high 0.35 > 0.3", (byte)2, (byte)1, null),
                ("PreArm: Motors: no SERVOx_FUNCTION set to Motor13", (byte)2, (byte)1,
                    "解锁前：电机：未将任何 SERVOx_FUNCTION 设为 Motor13"),
                ("PreArm: Motors: no SERVOx_FUNCTION set to Motor33", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Motors: Q_M_SPIN_MIN too high 0.35 > 0.3", (byte)2) });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedControllerAndPeripheralPreArmReasons() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Bad parameter: PSC_NE_POS_P must be > 0", (byte)2, (byte)1, "解锁前：参数无效：PSC_NE_POS_P 必须大于 0"),
                ("Arm: Bad parameter: ATC_RAT_YAW_D must be >= 0", (byte)2, (byte)1, "解锁：参数无效：ATC_RAT_YAW_D 必须大于或等于 0"),
                ("PreArm: Bad parameter: ATC_ANGLE_MAX must be >= 10 and <= 80", (byte)2, (byte)1,
                    "解锁前：参数无效：ATC_ANGLE_MAX 必须大于或等于 10 且小于或等于 80"),
                ("PreArm: Bad parameter: ATC_RAT_YAW_D must be > 0", (byte)2, (byte)1, null),
                ("PreArm: Bad parameter: Q_P_NE_POS_P must be > 0", (byte)2, (byte)1, null),
                ("PreArm: Failed to open APM/mission.stg", (byte)2, (byte)1, "解锁前：无法打开 APM/mission.stg"),
                ("PreArm: Failed to open APM/unknown.stg", (byte)2, (byte)1, null),
                ("PreArm: PiccoloCAN: Servo 16 not detected", (byte)2, (byte)1, "解锁前：PiccoloCAN：未检测到舵机 16"),
                ("PreArm: PiccoloCAN: Servo 17 not detected", (byte)2, (byte)1, null),
                ("PreArm: FETtec: 2 of 16 ESCs are not sending telemetry", (byte)2, (byte)1,
                    "解锁前：FETtec：16 个电调中有 2 个未发送遥测"),
                ("PreArm: FETtec: Invalid pole count 255", (byte)2, (byte)1, "解锁前：FETtec：极数 255 无效"),
                ("PreArm: FETtec: Invalid pole count 2", (byte)2, (byte)1, null),
                ("PreArm: DroneCAN: Node 125 unhealthy!", (byte)2, (byte)1, "解锁前：DroneCAN：节点 125 工作异常！"),
                ("PreArm: DroneCAN: Node 125 unhealthy!", (byte)4, (byte)1, null),
                ("PreArm: DroneCAN: Node 125 unhealthy!", (byte)2, (byte)42, null),
                ("PreArm: DroneCAN: Node 126 unhealthy!", (byte)2, (byte)1, null),
                ("PreArm: DroneCAN: Duplicate Node fixture../18!", (byte)2, (byte)1, null),
                ("Arm: Mount: not healthy", (byte)2, (byte)1, "解锁：云台：工作异常"),
                ("PreArm: AROT: RPM128 not enabled", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: Bad parameter: ATC_RAT_YAW_D must be >= 0", (byte)2),
                ("Arm: Mount: not healthy", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AROT: RPM128 not enabled", (byte)2, (byte)1, "解锁前：自转降落：RPM 128 未启用"),
                ("PreArm: AROT: RPM129 not enabled", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Bad parameter: Q_P_NE_POS_P must be > 0", (byte)2, (byte)1, "解锁前：参数无效：Q_P_NE_POS_P 必须大于 0"),
                ("PreArm: Bad parameter: PSC_NE_POS_P must be > 0", (byte)2, (byte)1, null),
                ("Arm: Failed to open mission.stg", (byte)2, (byte)1, "解锁：无法打开 mission.stg"),
            }, expectedSpeechNotices: new[] { ("Arm: Failed to open mission.stg", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: Torqeedo: not healthy", (byte)2, (byte)1, "解锁：Torqeedo：工作异常"),
                ("Arm: Torqeedo: not initialised", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: Torqeedo: not healthy", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: FETtec: No uart", (byte)2, (byte)1, (string)null),
                ("PreArm: Failed to open APM/mission.stg", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: Mount: check TYPE", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedPlaneModePreArmReasons() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040400ff, "710b94a8", new[]
            {
                ("PreArm: AUTO not in VTOL takeoff", (byte)2, (byte)1, "解锁前：AUTO：当前并非垂直起飞"),
                ("Arm: AUTO missing takeoff waypoint", (byte)2, (byte)1, "解锁：AUTO：缺少起飞航点"),
                ("PreArm: FLY_BY_WIRE_A not Q mode", (byte)2, (byte)1, "解锁前：FLY_BY_WIRE_A：当前并非 Q 模式"),
                ("PreArm: Auto not in VTOL takeoff", (byte)2, (byte)1, null),
                ("PreArm: QSTABILIZE not Q mode", (byte)2, (byte)1, null),
                ("Arm: GUIDED mode not armable", (byte)2, (byte)1, null),
                ("Arm: AUTO missing takeoff waypoint", (byte)4, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: AUTO missing takeoff waypoint", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Auto not in VTOL takeoff", (byte)2, (byte)1, "解锁前：Auto：当前并非垂直起飞"),
                ("Arm: QRTL mode not armable", (byte)2, (byte)1, "解锁：QRTL：当前模式无法解锁"),
                ("PreArm: FBWA not Q mode", (byte)2, (byte)1, "解锁前：FBWA：当前并非 Q 模式"),
                ("PreArm: FLY_BY_WIRE_A not Q mode", (byte)2, (byte)1, null),
                ("Arm: QRTL mode not armable", (byte)2, (byte)42, null),
                ("PreArm: Custom not Q mode", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: QRTL mode not armable", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: Auto not in VTOL takeoff", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsNativeAhrsSourceAndCoreReasons() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AHRS: Check EK3_SRC3_POSXY", (byte)2, (byte)1, "解锁前：AHRS：检查 EK3_SRC3_POSXY"),
                ("PreArm: AHRS: Check EK3_SRC4_POSXY", (byte)2, (byte)1, null),
                ("PreArm: AHRS: Check EK3_SRC3_UNKNOWN", (byte)2, (byte)1, null),
                ("Arm: AHRS: EK3 sources require RangeFinder", (byte)2, (byte)1, "解锁：AHRS：EK3 来源需要测距仪"),
                ("Arm: AHRS: EK3 sources require RemoteSensor", (byte)2, (byte)1, null),
                ("Arm: AHRS: EKF3 core 2 unhealthy", (byte)2, (byte)1, "解锁：AHRS：EKF3 核心 2 工作异常"),
                ("Arm: AHRS: EKF3 core 3 unhealthy", (byte)2, (byte)1, null),
                ("PreArm: AHRS: EKF3[3] vel error 2.0", (byte)2, (byte)1, "解锁前：AHRS：EKF3[3] 速度误差 2.0"),
                ("PreArm: AHRS: EKF3[3] vel error 1.9", (byte)2, (byte)1, null),
                ("PreArm: AHRS: EKF3[0] vel error 2.1", (byte)2, (byte)1, null),
                ("PreArm: AHRS: GPS horiz error 12.5m (needs 5.0)", (byte)2, (byte)1,
                    "解锁前：AHRS：GPS 水平误差 12.5 m（要求 5.0）"),
                ("PreArm: AHRS: GPS vertical speed 1.25m/s (needs 0.30)", (byte)2, (byte)1,
                    "解锁前：AHRS：GPS 垂向速度 1.25 m/s（要求 0.30）"),
                ("PreArm: AHRS: GPS horizontal speed 1.25m/s (needs 0.3", (byte)2, (byte)1, null),
                ("PreArm: AHRS: Check EK3_SRC3_POSXY", (byte)4, (byte)1, null),
                ("PreArm: AHRS: Check EK3_SRC3_POSXY", (byte)2, (byte)42, null),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: AHRS: EK3 sources require RangeFinder", (byte)2),
                ("Arm: AHRS: EKF3 core 2 unhealthy", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AHRS: Check EK3_SRC2_YAW", (byte)2, (byte)1, "解锁前：AHRS：检查 EK3_SRC2_YAW"),
                ("PreArm: AHRS: Check EK3_SRC2_POSXY", (byte)2, (byte)1, null),
                ("Arm: AHRS: EK3 sources require VisualOdom", (byte)2, (byte)1, "解锁：AHRS：EK3 来源需要视觉里程计"),
                ("Arm: AHRS: EK3 sources require RangeFinder", (byte)2, (byte)1, null),
                ("PreArm: AHRS: EKF3[2] vel error 2.5", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: AHRS: EK3 sources require VisualOdom", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", new[]
            {
                ("Arm: AHRS: AHRS: not using configured AHRS type", (byte)2, (byte)1,
                    "解锁：AHRS：AHRS：未使用配置的 AHRS 后端"),
                ("PreArm: AHRS: AHRS: not using configured AHRS type", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: AHRS: Check EK3_SRC3_POSXY", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogScopesTrackerNativeRoutesByVersion() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040500ff, "7bd52436", new[]
            {
                ("EKF3 refusing set origin", (byte)4, (byte)1, "EKF3 拒绝设置原点"),
                ("EKF3 refusing set origin", (byte)2, (byte)1, null),
                ("EKF3 refusing set origin", (byte)4, (byte)42, null),
                ("Gripper Released", (byte)6, (byte)1, null),
                ("Gripper Grabbed", (byte)6, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040600ff, "9cc2b9d5", new[]
            {
                ("Gripper Released", (byte)6, (byte)1, "夹持器已松开"),
                ("Gripper Grabbed", (byte)6, (byte)1, "夹持器已夹紧"),
                ("EKF3 refusing set origin", (byte)4, (byte)1, null),
                ("Terrain: Allocation failed", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", new[]
            {
                ("Gripper Released", (byte)6, (byte)1, "夹持器已松开"),
                ("Gripper Grabbed", (byte)6, (byte)42, null),
                ("Gripper Grabbed", (byte)4, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097d", new[]
            {
                ("Gripper Released", (byte)6, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogShowsVerifiedExternalAhrsPreArmBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AHRS: VectorNav no GPS1 lock", (byte)2, (byte)1, "解锁前：AHRS：VectorNav 未获得 GPS1 定位"),
                ("PreArm: AHRS: VectorNav no GPS3 lock", (byte)2, (byte)1, null),
                ("Arm: AHRS: Aeron Not Initialised", (byte)2, (byte)1, "解锁：AHRS：Aeron 尚未初始化"),
                ("PreArm: AHRS: ExternalAHRS: Incorrect number of GPS sensors configured for EAHRS", (byte)2, (byte)1,
                    "解锁前：AHRS：外置 AHRS：为 EAHRS 配置的 GPS 传感器数量不正确"),
                ("PreArm: AHRS: MicroStrain7 ExternalAHRS: missing 3D GPS fix on either GPS", (byte)2, (byte)1,
                    "解锁前：AHRS：MicroStrain7 外置 AHRS：任一 GPS 缺少三维定位"),
                ("PreArm: AHRS: MicroStrain7 ExternalAHRS: unhealthy", (byte)2, (byte)1, null),
                ("Arm: AHRS: MicroStrain7 ExternalAHRS: unhealthy", (byte)2, (byte)1,
                    "解锁：AHRS：MicroStrain7 外置 AHRS：工作异常"),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: AHRS: Aeron Not Initialised", (byte)2),
                ("Arm: AHRS: MicroStrain7 ExternalAHRS: unhealthy", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", new[]
            {
                ("PreArm: AHRS: MicroStrain7 ExternalAHRS: data is stale", (byte)2, (byte)1,
                    "解锁前：AHRS：MicroStrain7 外置 AHRS：数据已过期"),
                ("PreArm: AHRS: MicroStrain7 ExternalAHRS: data is stal", (byte)2, (byte)1, null),
                ("PreArm: AHRS: MicroStrain7 ExternalAHRS: missing 3D GPS fix on either GPS", (byte)2, (byte)1, null),
                ("PreArm: AHRS: ExternalAHRS: Incorrect number of GPS sensors configured for EAHRS", (byte)2, (byte)1, null),
                ("PreArm: AHRS: VectorNav no GPS1 lock", (byte)4, (byte)1, null),
                ("PreArm: AHRS: VectorNav no GPS1 lock", (byte)2, (byte)42, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c", new[]
            {
                ("Arm: AHRS: GSOF ExternalAHRS: unhealthy", (byte)2, (byte)1, "解锁：AHRS：GSOF 外置 AHRS：工作异常"),
                ("Arm: AHRS: UnregisteredDevice ExternalAHRS: unhealthy", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: AHRS: GSOF ExternalAHRS: unhealthy", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097d", new[]
            {
                ("PreArm: AHRS: VectorNav no GPS1 lock", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void StatusTextCatalogMatchesVerifiedLegacyExternalAhrsBodies() => InCulture("zh-CN", () =>
        {
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", new[]
            {
                ("PreArm: AHRS: VectorNav unhealthy", (byte)2, (byte)1, "解锁前：AHRS：VectorNav 工作异常"),
                ("PreArm: AHRS: VectorNav setup failed", (byte)2, (byte)1, null),
                ("PreArm: AHRS: LORD no GPS lock", (byte)2, (byte)1, null),
                ("Arm: AHRS: VectorNav unhealthy", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", new[]
            {
                ("PreArm: AHRS: LORD no GPS lock", (byte)2, (byte)1, "解锁前：AHRS：LORD 未获得 GPS 定位"),
                ("PreArm: AHRS: LORD no GPS lock", (byte)4, (byte)1, null),
                ("PreArm: AHRS: LORD no GPS lock", (byte)2, (byte)42, null),
                ("PreArm: AHRS: LORD filter not runnin", (byte)2, (byte)1, null),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040503ff, "548b0b2c", new[]
            {
                ("Arm: AHRS: MicroStrain5 no GPS lock", (byte)2, (byte)1, "解锁：AHRS：MicroStrain5 未获得 GPS 定位"),
                ("Arm: AHRS: MicroStrain7", (byte)2, (byte)1, null),
                ("Arm: AHRS: MicroStrain7 ExternalAHRS: filter is unhealthy", (byte)2, (byte)1, null),
            }, expectedSpeechNotices: new[] { ("Arm: AHRS: MicroStrain5 no GPS lock", (byte)2) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040600ff, "9cc2b9d5", new[]
            {
                ("PreArm: AHRS: ExternalAHRS: Incorrect number of GPS sensors configured for EAHRS", (byte)2, (byte)1,
                    "解锁前：AHRS：外置 AHRS：为 EAHRS 配置的 GPS 传感器数量不正确"),
                ("Arm: AHRS: MicroStrain7 ExternalAHRS: filter is unhealthy", (byte)2, (byte)1,
                    "解锁：AHRS：MicroStrain7 外置 AHRS：滤波器工作异常"),
            }, expectedSpeechNotices: new[]
            {
                ("Arm: AHRS: MicroStrain7 ExternalAHRS: filter is unhealthy", (byte)2),
            });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "92b0cd79", new[]
            {
                ("PreArm: AHRS: VectorNav unhealthy", (byte)2, (byte)1, (string)null),
            });
        });

        [TestMethod]
        public void OfficialBarometerStartupNoticeUsesOnlyTheExactBuildAndBody() => InCulture("zh-CN", () =>
        {
            const string raw = "Baro: no sensors found, skipping calibration";
            const string translation = "气压计：未检测到传感器，跳过校准";
            var cases = new[]
            {
                (raw, (byte)6, (byte)1, translation),
                (raw, (byte)4, (byte)1, (string)null),
                (raw, (byte)6, (byte)42, (string)null),
                ("Baro: no sensors found, skipping calibratio", (byte)6, (byte)1, (string)null),
            };
            var checkedVersions = new (uint Version, string Hash)[]
            {
                (0x040600ff, "9cc2b9d5"), (0x040601ff, "57591cb8"), (0x040602ff, "1ebd4d99"),
                (0x040603ff, "3fc7011a"), (0x040700ff, "1511f271"), (0x040701ff, "dbe79216"),
                (0x040702ff, "fb773567"), (0x040703ff, "d9c5097c"),
            };
            foreach (var build in checkedVersions.Take(3))
                CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, build.Version, build.Hash, cases);
            foreach (var build in checkedVersions.Take(4))
                CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, build.Version, build.Hash, cases);
            foreach (var build in checkedVersions)
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, build.Version, build.Hash, cases);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, build.Version, build.Hash, cases);
            }
            foreach (var build in checkedVersions.Skip(4))
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, build.Version, build.Hash, cases);

            const uint archivedBeta = 0x04060380;
            const string archivedHash = "3fc7011a";
            // Both Pixhawk6C archives contain the same AP_Baro INFO body and advertise the beta wire version.
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, archivedBeta, archivedHash, cases);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, archivedBeta, archivedHash, cases);

            var original = new[] { (raw, (byte)6, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, archivedHash, original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040603ff, archivedHash, original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, archivedBeta, "3fc7011b", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "92b0cd78", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040601ff, "9cc2b9d5", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097d", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, 0x040703ff, "d9c5097c", original);
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", original));
            InCulture("en-US", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", original));
        });

        [TestMethod]
        public void ArchivedCopterHeliBetaDisplaysVerifiedSbfDiskStatus() => InCulture("zh-CN", () =>
        {
            const uint betaVersion = 0x04060380;
            const string hash = "3fc7011a";
            var messages = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("SBF unmounting disk", 7, 1, "SBF 正在卸载存储盘"),
                ("GPS 1: SBF disk is not mounted", 6, 1, "GPS 1：SBF 存储盘未挂载"),
                ("GPS 2: SBF disk is not mounted", 6, 1, "GPS 2：SBF 存储盘未挂载"),
                ("GPS 1: Attempting to mount disk", 6, 1, "GPS 1：正在尝试挂载存储盘"),
                ("GPS 2: Attempting to mount disk", 6, 1, "GPS 2：正在尝试挂载存储盘"),
                ("GPS 1: SBF disk is full", 6, 1, "GPS 1：SBF 存储盘已满"),
                ("GPS 2: SBF disk is full", 6, 1, "GPS 2：SBF 存储盘已满"),
                ("GPS 1: SBF is not currently logging", 6, 1, "GPS 1：SBF 当前未记录日志"),
                ("GPS 2: SBF is not currently logging", 6, 1, "GPS 2：SBF 当前未记录日志"),
            };
            var negatives = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("GPS 0: SBF disk is full", 6, 1, null),
                ("GPS 3: SBF disk is full", 6, 1, null),
                ("GPS 01: SBF disk is full", 6, 1, null),
                ("GPS 1: SBF disk is full", 7, 1, null),
                ("SBF unmounting disk", 6, 1, null),
                ("GPS 2: SBF is not currently logging", 6, 42, null),
                ("GPS 1: SBF disk is fu", 6, 1, null),
            };
            var english = messages.Select(item => (item.Raw, item.Severity, item.Component, (string)null)).ToArray();

            foreach (var vehicle in new[] { MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.HELICOPTER })
            {
                CheckDisplayPlayback(vehicle, betaVersion, hash, messages.Concat(negatives).ToArray(),
                    expectedSpeechNotices: new[]
                    {
                        ("GPS 1: SBF is not currently logging", (byte)6),
                        ("GPS 2: SBF is not currently logging", (byte)6),
                    });
                CheckDisplayPlayback(vehicle, 0x040603ff, hash, english);
                CheckDisplayPlayback(vehicle, betaVersion, "3fc7011b", english);
            }

            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, betaVersion, hash, english);
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, betaVersion, hash, english));
        });

        [TestMethod]
        public void ArchivedCopterHeliBetaKeepsSourceVerifiedStartupAndSensorDisplay() => InCulture("zh-CN", () =>
        {
            const uint version = 0x04060380;
            const string hash = "3fc7011a";
            var messages = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("INS: unable to initialise driver", 7, 1, "INS：无法初始化驱动"),
                ("u-blox supports L5 Band", 6, 1, "u-blox 支持 L5 频段"),
                ("Baro: skipping calibration after WDG reset", 6, 1, "气压计：看门狗复位后跳过校准"),
                ("Compass cal object not initialised", 3, 1, "罗盘校准对象尚未初始化"),
                ("Compass cal requires GPS lock", 3, 1, "罗盘校准需要 GPS 定位"),
                ("Compass cal requires reboot after priority change", 3, 1, "罗盘优先级变更后，校准前需重启飞控"),
                ("CompassCalibrator: Cannot start compass thread.", 2, 1, "罗盘校准器无法启动罗盘线程"),
                ("CompassLearn: Finished", 6, 1, "罗盘学习已完成"),
                ("CompassLearn: Initialised", 6, 1, "罗盘学习已初始化"),
                ("Disarm to allow compass calibration", 5, 1, "请先锁定飞行器以便校准罗盘"),
                ("Failed to Set Field Elevation: Armed", 1, 1, "地面高程设置失败：飞行器已解锁"),
                ("Mag: WMM table error", 3, 1, "磁场检查：WMM 表错误"),
                ("Mag: no position available", 3, 1, "磁场检查：无法获取位置"),
                ("MagCal: No location, fix_radius skipped", 4, 1, "磁场校准：没有位置，已跳过 fix_radius"),
                ("Mag(3) bad orientation: 3/3 -3.2", 2, 1, "磁力计(3) 朝向异常：3/3 -3.2"),
                ("Mag(3) good orientation: 3 -3.2", 6, 1, "磁力计(3) 朝向正常：3 -3.2"),
                ("Mag(3) internal bad orientation: 3 -3.2", 2, 1, "内置磁力计(3) 朝向异常：3 -3.2"),
                ("Mag(3) new orientation: 3 was 3 -3.2", 6, 1, "磁力计(3) 新朝向：3，原为 3，-3.2"),
                ("GPS 17: was not found", 6, 1, "GPS 17：未找到"),
                ("Mag: Compass #17 with DEVID 3 replaced", 1, 1, "磁力计：已更换罗盘 #17（DEVID 3）"),
                ("Mag: Compass #17 with DEVID 3 removed", 1, 1, "磁力计：已移除罗盘 #17（DEVID 3）"),
                ("Mag[3]: unhealthy\n", 3, 1, "磁力计[3]：状态异常"),
                ("Mag[3]: bad uncorrected field", 3, 1, "磁力计[3]：未校正的磁场数据异常"),
                ("Mag(3) bad radius -3 expected -3", 3, 1, "磁力计(3) 半径 -3 异常，预期 -3"),
                ("GPS 3: SBF is not fully configured (3/3/3/3)", 6, 1, "GPS 3：SBF 配置未完成（3/3/3/3）"),
                ("Same Node Id 3 set for multiple GPS", 3, 1, "多个 GPS 使用同一节点 ID 3"),
                ("u-blox 17: failed RTCMv3 parser allocation", 3, 1, "u-blox 17：RTCMv3 解析器分配失败"),
                ("DroneCAN3-3: failed RTCMv3 parser allocation", 3, 1, "DroneCAN3-3：RTCMv3 解析器分配失败"),
                ("Incorrect Role set for DroneCAN GPS, 17 should be Base", 3, 1, "DroneCAN GPS 的角色设置有误，17 应设为基站"),
                ("GSOF instance 17 has invalid COM port setting of 17", 3, 1, "GSOF 实例 17 的 COM 端口设置 17 无效"),
                ("GPS 17: u-blox saving config", 6, 1, "GPS 17：u-blox 正在保存配置"),
                ("GPS: RTCM parsing for chan 3", 6, 1, "GPS：正在解析通道 3 的 RTCM 数据"),
                ("GSOF instance 17 has no port", 3, 1, "GSOF 实例 17 没有可用端口"),
                ("INS: alloc 3 bytes for ISB (free=3)", 7, 1, "惯性导航传感器：为批量采样分配 3 字节（空闲=3）"),
                ("Failed to allocate 3 bytes for IMU batch sampling", 4, 1, "无法为 IMU 批量采样分配 3 字节"),
                ("Failed to register gyro id 3", 4, 1, "陀螺仪 ID 3 注册失败"),
                ("Failed to register accel id 3", 4, 1, "加速度计 ID 3 注册失败"),
                ("Failed to allocate window for INS", 4, 1, "无法为惯性导航系统分配采样窗口"),
                ("trim over maximum of 10 degrees", 6, 1, "微调超过 10 度上限"),
                ("TCAL finished all IMUs", 4, 1, "TCAL：所有 IMU 的温度校准均已完成"),
                ("TCAL[3]: started calibration t=-3.2C tmax=-3.2C", 4, 1, "温度校准[3]：已开始，当前温度=-3.2C 最高温度=-3.2C"),
                ("TCAL[3]: failed fit", 4, 1, "温度校准[3]：拟合失败"),
                ("TCAL[3]: completed calibration tmin=-3.2 tmax=8.2", 4, 1, "温度校准[3]：已完成，最低温度=-3.2 最高温度=8.2"),
                ("TCAL[3]: completed calibration tmin=-13.2 tmax=28.2", 4, 1, "温度校准[3]：已完成，最低温度=-13.2 最高温度=28.2"),
                ("Trim OK: roll=-3.25 pitch=-3.25 yaw=-3.25", 6, 1, "配平成功：横滚=-3.25 俯仰=-3.25 偏航=-3.25"),
                ("Restored watchdog home", 6, 1, "已恢复看门狗复位前的返航点"),
                ("Restored watchdog attitude -3 -3 -3", 6, 1, "已恢复看门狗复位前的姿态 -3 -3 -3"),
                ("GPS 3: SBF error changed (0x0000000a/0x0000000a)", 6, 1, "GPS 3：SBF 错误状态已变化（0x0000000a/0x0000000a）"),
                ("GPS 3: unable to configure band 0x0a", 4, 1, "GPS 3：无法配置频段 0x0a"),
                ("Field Elevation Set: -3m", 6, 1, "地面高程已设置：-3m"),
                ("Calibrating barometer", 6, 1, "正在校准气压计"),
                ("Barometer 2 calibration complete", 6, 1, "气压计 2 校准完成"),
                ("Barometer 1 calibration complete", 6, 1, "气压计 1 校准完成"),
                ("Barometer 3 calibration complete", 6, 1, "气压计 3 校准完成"),
                ("AHRS: DCM active", 6, 1, "AHRS：当前使用 DCM"),
                ("AHRS: EKF3 active", 6, 1, "AHRS：当前使用 EKF3"),
            };
            foreach (var vehicle in new[] { MAVLink.MAV_TYPE.QUADROTOR, MAVLink.MAV_TYPE.HELICOPTER })
            {
                CheckDisplayPlayback(vehicle, version, hash, messages, verifySharedBarometer: false,
                    expectedSpeechNotices: new[]
                    {
                        ("Restored watchdog home", (byte)6),
                        ("Restored watchdog attitude -3 -3 -3", (byte)6),
                    });
                CheckDisplayPlayback(vehicle, version, hash, new (string Raw, byte Severity, byte Component, string Display)[]
                {
                    ("Barometer 0 calibration complete", 6, 1, null),
                    ("Barometer 4 calibration complete", 6, 1, null),
                    ("Barometer 1 calibration complet", 6, 1, null),
                    ("AHRS: SIM active", 6, 1, null),
                    ("AHRS: External active", 6, 1, null),
                    ("AHRS: DCM active", 4, 1, null),
                    ("AHRS: EKF3 active", 6, 42, null),
                    ("CompassLearn: Initialised!", 6, 1, null),
                    ("Unexpected state 3", 6, 1, null),
                    // The pinned sender uses id 0 at exactly 50 bytes, leaving no terminator on the wire.
                    ("TCAL[3]: completed calibration tmin=-3.2 tmax=-3.2", 4, 1, null),
                    ("AK09916: Could not start measurements\n", 6, 1, null),
                }, verifySharedBarometer: false);
            }
            var negative = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("Calibrating barometer", 6, 1, null),
                ("AHRS: DCM active", 6, 1, null),
                ("u-blox supports L5 Band", 6, 1, null),
            };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, hash, negative, verifySharedBarometer: false);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.HELICOPTER, version, "3fc7011b", negative, verifySharedBarometer: false);
            InCulture("zh-Hans", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, version, hash,
                negative, verifySharedBarometer: false));
        });

        [TestMethod]
        public void OfficialSoloDiagnosticsRequireTheOriginalSenderSeverityAndBody() => InCulture("zh-CN", () =>
        {
            const string detected = "GoPro in Solo gimbal detected";
            const string unavailable = "GoPro Not Available";
            const string unsupported = "GoPro Unsupported Capture Mode";
            var detectionCases = new[]
            {
                (detected, (byte)5, (byte)1, "检测到 Solo 云台中的 GoPro"),
                (detected, (byte)6, (byte)1, (string)null),
                (detected, (byte)5, (byte)42, (string)null),
                ("GoPro in Solo gimbal detecte", (byte)5, (byte)1, (string)null),
            };
            var detectionBuilds = new (MAVLink.MAV_TYPE Vehicle, uint Version, string Hash)[]
            {
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040500ff, "233f344a"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040501ff, "91d4ca63"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040502ff, "4327a381"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040503ff, "6cedbcb0"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040504ff, "e8f937aa"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040505ff, "d6ebfc21"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040506ff, "bbf0b066"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040603ff, "3fc7011a"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040500ff, "53ad2c2a"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040501ff, "71a2f169"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040502ff, "291be848"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040503ff, "548b0b2c"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040504ff, "fe4831dd"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040505ff, "9064e226"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040506ff, "c61efecb"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040507ff, "52bed8d5"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040603ff, "3fc7011a"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040501ff, "ed138794"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040503ff, "80e8c23a"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040505ff, "f0d55140"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040506ff, "1a196cab"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c"),
            };
            foreach (var build in detectionBuilds)
                CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, detectionCases,
                    expectedSpeechNotices: new[] { (detected, (byte)5) });

            var errorCases = new[]
            {
                (unavailable, (byte)3, (byte)1, "GoPro 不可用"),
                (unsupported, (byte)3, (byte)1, "GoPro 采集模式不受支持"),
                (unavailable, (byte)4, (byte)1, (string)null),
                (unsupported, (byte)4, (byte)1, (string)null),
                (unavailable, (byte)3, (byte)42, (string)null),
                (unsupported, (byte)3, (byte)42, (string)null),
                ("GoPro Not Availabl", (byte)3, (byte)1, (string)null),
                ("GoPro Unsupported Capture Mod", (byte)3, (byte)1, (string)null),
            };
            var errorBuilds = new (MAVLink.MAV_TYPE Vehicle, uint Version, string Hash)[]
            {
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c"),
            };
            foreach (var build in errorBuilds)
                CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, errorCases,
                    expectedSpeechNotices: new[] { (unavailable, (byte)3), (unsupported, (byte)3) });

            var original = new[]
            {
                (detected, (byte)5, (byte)1, (string)null),
                (unavailable, (byte)3, (byte)1, (string)null),
                (unsupported, (byte)3, (byte)1, (string)null),
            };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040500ff, "cb15fd0a", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040600ff, "9cc2b9d6", original);
        });

        [TestMethod]
        public void Sub450SoloNoticeMatchesThePublishedArchiveIdentity() => InCulture("zh-CN", () =>
        {
            const string raw = "GoPro in Solo gimbal detected";
            var cases = new[]
            {
                (raw, (byte)5, (byte)1, "检测到 Solo 云台中的 GoPro"),
                (raw, (byte)5, (byte)42, (string)null),
                ("GoPro in Solo gimbal detecte", (byte)5, (byte)1, (string)null),
            };
            var original = new[] { (raw, (byte)5, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040500ff, "03c12698", cases,
                expectedSpeechNotices: new[] { (raw, (byte)5) });
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040500ff, "cb15fd0a", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04050080, "03c12698", original);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040500ff, "03c12698", original);
        });

        private static readonly (string Raw, byte Severity, byte Component, string Display)[] Ekf2DiagnosticRows = new (string Raw, byte Severity, byte Component, string Display)[]
        {
            ("NavEKF2: lane switch 0", (byte)2, (byte)1, "NavEKF2：已切换至通道 0"),
            ("NavEKF2: memory allocation failed", (byte)2, (byte)1, "NavEKF2：内存分配失败"),
            ("NavEKF2: core 0 setup failed", (byte)4, (byte)1, "NavEKF2：内核 0 初始化失败"),
            ("NavEKF2: not enough memory available", (byte)2, (byte)1, "NavEKF2：可用内存不足"),
            ("EKF2 refusing set origin", (byte)4, (byte)1, "EKF2 拒绝设置原点"),
            ("EKF2 IMU0 initial pos NE = -3.5,2.0 (m)", (byte)6, (byte)1, "EKF2 IMU0 初始 NE 位置 = -3.5,2.0 (m)"),
            ("EKF2 IMU0 tilt alignment complete", (byte)6, (byte)1, "EKF2 IMU0 倾斜对准完成"),
            ("EKF2 IMU0 initial beacon pos D offset = -3.5 (m)", (byte)6, (byte)1, "EKF2 IMU0 初始信标垂向偏移 = -3.5 (m)"),
            ("EKF2 IMU0 is using GPS", (byte)6, (byte)1, "EKF2 IMU0 正在使用 GPS"),
            ("EKF2 IMU0 is using range beacons", (byte)6, (byte)1, "EKF2 IMU0 正在使用测距信标"),
            ("EKF2 IMU0 initial pos NED = -3.5,2.0,-1.2 (m)", (byte)6, (byte)1, "EKF2 IMU0 初始 NED 位置 = -3.5,2.0,-1.2 (m)"),
            ("EKF2 IMU0 is using external nav data", (byte)6, (byte)1, "EKF2 IMU0 正在使用外部导航数据"),
            ("EKF2 IMU0 is using optical flow", (byte)6, (byte)1, "EKF2 IMU0 正在使用光流"),
            ("EKF2 IMU0 has stopped aiding", (byte)4, (byte)1, "EKF2 IMU0 已停止使用辅助观测"),
            ("EKF2 IMU0 origin set", (byte)6, (byte)1, "EKF2 IMU0 原点已设置"),
            ("EKF2 IMU0 MAG1 ground mag anomaly, yaw re-aligned", (byte)4, (byte)1, "EKF2 IMU0 MAG1 检测到地面磁场异常，偏航已重新对准"),
            ("EKF2 IMU0 MAG1 in-flight yaw alignment complete", (byte)6, (byte)1, "EKF2 IMU0 MAG1 飞行中偏航对准完成"),
            ("EKF2 IMU0 yaw aligned using GPS", (byte)6, (byte)1, "EKF2 IMU0 已用 GPS 对准偏航"),
            ("EKF2 IMU0 MAG1 initial yaw alignment complete", (byte)6, (byte)1, "EKF2 IMU0 MAG1 初始偏航对准完成"),
            ("EKF2 IMU0 emergency yaw reset", (byte)4, (byte)1, "EKF2 IMU0 已紧急重置偏航"),
            ("EKF2 IMU0 yaw aligned to GPS velocity", (byte)6, (byte)1, "EKF2 IMU0 已按 GPS 速度方向对准偏航"),
            ("EKF2 IMU0 ext nav yaw alignment complete", (byte)6, (byte)1, "EKF2 IMU0 外部导航偏航对准完成"),
            ("EKF2 IMU0 switching to compass 1", (byte)6, (byte)1, "EKF2 IMU0 正在切换至罗盘 1"),
            ("EKF2 IMU0 forced reset", (byte)4, (byte)1, "EKF2 IMU0 已强制重置"),
            ("EKF2 IMU0GSF: allocation failed", (byte)2, (byte)1, "EKF2 IMU0 GSF：分配失败"),
            ("EKF2 IMU0 GSF: not enough memory", (byte)2, (byte)1, "EKF2 IMU0 GSF：内存不足"),
        };

        [TestMethod]
        public void WindowsSimulatorEkf2DiagnosticsUseTheProvenBuildOnly() => InCulture("zh-CN", () =>
        {
            const uint stable = 0x040703ff;
            const string simulatorHash = "7881f752";
            var originalCases = Ekf2DiagnosticRows;
            var simulatorCases = originalCases.Concat(originalCases.Select(row =>
                (row.Raw, (byte)1, (byte)1, (string)null))).Concat(new[]
                {
                    ("EKF2 IMU0 tilt alignment complete", (byte)6, (byte)42, (string)null),
                    ("EKF2 IMU0 initial pos NED = -3.5,2.0,-1.2 (m", (byte)6, (byte)1, (string)null),
                    ("EKF2 IMU0 initial pos NED = -3.5,2,-1.2 (m)", (byte)6, (byte)1, (string)null),
                }).ToArray();
            foreach (var vehicle in new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR,
                MAVLink.MAV_TYPE.HELICOPTER,
                MAVLink.MAV_TYPE.FIXED_WING,
                MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR,
                MAVLink.MAV_TYPE.GROUND_ROVER,
            })
                CheckDisplayPlayback(vehicle, stable, simulatorHash, simulatorCases);

            var english = originalCases.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070380, simulatorHash, english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, stable, "7881f753", english);
        });

        [TestMethod]
        public void LinuxStableSimulatorEkf2UsesExactMavTypeVersionAndHash() => InCulture("zh-CN", () =>
        {
            const uint stable = 0x040703ff;
            const string origin = "d9c5097c";
            var negativeCases = new[]
            {
                ("EKF2 IMU0 tilt alignment complete", (byte)4, (byte)1, (string)null),
                ("EKF2 IMU0 tilt alignment complete", (byte)6, (byte)42, (string)null),
                ("EKF2 IMU0 initial pos NED = -3.5,2.0,-1.2 (m", (byte)6, (byte)1, (string)null),
                ("EKF2 IMU0 initial pos NED = -3.5,2,-1.2 (m)", (byte)6, (byte)1, (string)null),
            };
            var cases = Ekf2DiagnosticRows.Concat(negativeCases).ToArray();
            foreach (var vehicle in new[]
            {
                MAVLink.MAV_TYPE.QUADROTOR,
                MAVLink.MAV_TYPE.HELICOPTER,
                MAVLink.MAV_TYPE.FIXED_WING,
                MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR,
                MAVLink.MAV_TYPE.GROUND_ROVER,
            })
                CheckDisplayPlayback(vehicle, stable, origin, cases);

            var english = Ekf2DiagnosticRows.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, stable, "d9c5097d", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070380, origin, english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.AIRSHIP, stable, origin, english);
        });

        [TestMethod]
        public void SimulatorEkf2DevUsesOnlyTheTwoDatedBuildIdentities() => InCulture("zh-CN", () =>
        {
            const uint dev = 0x04080000;
            var negatives = new[]
            {
                ("EKF2 IMU0 tilt alignment complete", (byte)4, (byte)1, (string)null),
                ("EKF2 IMU0 tilt alignment complete", (byte)6, (byte)42, (string)null),
                ("EKF2 IMU0 initial pos NED = -3.5,2.0,-1.2 (m", (byte)6, (byte)1, (string)null),
                ("EKF2 IMU0 initial pos NED = -3.5,2,-1.2 (m)", (byte)6, (byte)1, (string)null),
            };
            var cases = Ekf2DiagnosticRows.Concat(negatives).ToArray();
            foreach (var hash in new[] { "fe7540b4", "373b86e8" })
                foreach (var vehicle in new[]
                {
                    MAVLink.MAV_TYPE.QUADROTOR,
                    MAVLink.MAV_TYPE.HELICOPTER,
                    MAVLink.MAV_TYPE.FIXED_WING,
                    MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR,
                    MAVLink.MAV_TYPE.GROUND_ROVER,
                })
                    CheckDisplayPlayback(vehicle, dev, hash, cases);

            var english = Ekf2DiagnosticRows.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, dev, "da4c6314", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, dev, "4d74c387", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04080080, "373b86e8", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, dev, "fe7540b4", english);
        });

        [TestMethod]
        public void OfficialEkf2DiagnosticsRequireRecognizedFirmwareAndCompletePrimaryText() => InCulture("zh-CN", () =>
        {
            var releasedBuilds = new (MAVLink.MAV_TYPE Vehicle, uint WireVersion, string Hash)[]
            {
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040500ff, "53ad2c2a"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040501ff, "71a2f169"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040502ff, "291be848"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040503ff, "ee14ff38"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040504ff, "fd1bcc61"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040505ff, "142aece2"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040506ff, "7ce11b41"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040507ff, "2a3dc4b7"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "92b0cd78"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040500ff, "233f344a"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040501ff, "91d4ca63"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040502ff, "4327a381"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040503ff, "6cedbcb0"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040504ff, "e8f937aa"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040505ff, "d6ebfc21"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040506ff, "bbf0b066"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040507ff, "0358a9c2"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040603ff, "3fc7011a"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040500ff, "53ad2c2a"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040501ff, "71a2f169"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040502ff, "291be848"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040503ff, "548b0b2c"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040504ff, "fe4831dd"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040505ff, "9064e226"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040506ff, "c61efecb"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040507ff, "52bed8d5"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040603ff, "3fc7011a"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040500ff, "cb15fd0a"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040501ff, "ed138794"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040503ff, "80e8c23a"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040505ff, "f0d55140"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040506ff, "1a196cab"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040507ff, "30257f01"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040500ff, "7bd52436"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040501ff, "58e2fb1e"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040502ff, "d7321ab6"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040503ff, "bec947e3"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040504ff, "f677461a"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040505ff, "096c637e"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040506ff, "eade8be7"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040507ff, "a6c06e8b"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040600ff, "9cc2b9d5"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040601ff, "57591cb8"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040602ff, "1ebd4d99"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040603ff, "3fc7011a"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040700ff, "1511f271"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040701ff, "dbe79216"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040702ff, "fb773567"),
                (MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c"),
            };
            var boundaryCases = new[]
            {
                ("EKF2 IMU0 origin set", (byte)4, (byte)1, (string)null),
                ("EKF2 IMU0 origin set", (byte)6, (byte)42, (string)null),
                ("EKF2 IMU0 initial pos NED = -1234.5,678.9,42.0 (m)", (byte)6, (byte)1, (string)null),
                ("EKF2 IMU0 initial pos NED = -1234.5,678.9,142.0 (m)", (byte)6, (byte)1,
                    "EKF2 IMU0 初始 NED 位置 = -1234.5,678.9,142.0 (m)"),
                ("EKF2 IMU0 initial pos NED = -1234.5,678.9,142 (m)", (byte)6, (byte)1, (string)null),
            };
            var scenarios = Ekf2DiagnosticRows.Concat(boundaryCases).ToArray();
            foreach (var build in releasedBuilds)
                CheckDisplayPlayback(build.Vehicle, build.WireVersion, build.Hash, scenarios);

            var english = Ekf2DiagnosticRows.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04060380, "3fc7011a", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "3fc7011a", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x04070380, "d9c5097c", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097d", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.AIRSHIP, 0x040703ff, "d9c5097c", english);
        });

        [TestMethod]
        public void PublishedSub450ArchiveUsesItsOwnEkf2BuildIdentity() => InCulture("zh-CN", () =>
        {
            const uint version = 0x040500ff;
            const string actualArchive = "03c12698";
            var cases = Ekf2DiagnosticRows.Concat(new[]
            {
                ("EKF2 IMU0 origin set", (byte)4, (byte)1, (string)null),
                ("EKF2 IMU0 origin set", (byte)6, (byte)42, (string)null),
                ("EKF2 IMU0 tilt alignment complet", (byte)6, (byte)1, (string)null),
            }).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, version, actualArchive, cases);

            var english = Ekf2DiagnosticRows.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04050080, actualArchive, english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, version, actualArchive, english);
        });

        [TestMethod]
        public void HigherMotorNumbersUseOnlyTheVerifiedArduPilot47Builds() => InCulture("zh-CN", () =>
        {
            const string raw = "Motors: no SERVOx_FUNCTION set to Motor";
            const string caption = "电机：未将任何 SERVOx_FUNCTION 设为 Motor";
            var motorNumbers = new[] { 13, 20, 29, 32 };
            var positives = motorNumbers.SelectMany(i => new[]
            {
                ("PreArm: " + raw + i, (byte)2, (byte)1, "解锁前：" + caption + i),
                ("Arm: " + raw + i, (byte)2, (byte)1, "解锁：" + caption + i),
            });
            var negatives = new[]
            {
                ("PreArm: " + raw + "33", (byte)2, (byte)1, (string)null),
                ("Arm: " + raw + "0", (byte)2, (byte)1, (string)null),
                ("Arm: " + raw + "013", (byte)2, (byte)1, (string)null),
                ("PreArm: " + raw, (byte)2, (byte)1, (string)null),
                ("Arm: " + raw + "13", (byte)4, (byte)1, (string)null),
                ("PreArm: " + raw + "32", (byte)2, (byte)42, (string)null),
            };
            var cases = positives.Concat(negatives).ToArray();
            var builds = new (uint Version, string Hash)[]
            {
                (0x040700ff, "1511f271"),
                (0x040701ff, "dbe79216"),
                (0x040702ff, "fb773567"),
                (0x040703ff, "d9c5097c"),
            };
            var expectedSpeech = motorNumbers.Select(i => ("Arm: " + raw + i, (byte)2)).ToArray();
            foreach (var build in builds)
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, build.Version, build.Hash, cases,
                    expectedSpeechNotices: expectedSpeech);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, build.Version, build.Hash, cases,
                    expectedSpeechNotices: expectedSpeech);
            }

            var english = positives.Select(row => (row.Item1, row.Item2, row.Item3, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x040602ff, "1ebd4d99", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ff, "d9c5097d", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070380, "d9c5097c", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", english);
        });

        [TestMethod]
        public void OfficialAhrsEkf2StartupPreservesExactPreArmAndArmStages() => InCulture("zh-CN", () =>
        {
            const string preArm = "PreArm: AHRS: EKF2 not started";
            const string arm = "Arm: AHRS: EKF2 not started";
            var cases = new[]
            {
                (preArm, (byte)2, (byte)1, "解锁前：AHRS：EKF2 尚未启动"),
                (arm, (byte)2, (byte)1, "解锁：AHRS：EKF2 尚未启动"),
                (preArm, (byte)7, (byte)1, (string)null),
                (arm, (byte)2, (byte)42, (string)null),
                ("PreArm: AHRS: EKF2 not starte", (byte)2, (byte)1, (string)null),
                ("Arm: AHRS: EKF2", (byte)2, (byte)1, (string)null),
            };
            var builds = new (MAVLink.MAV_TYPE Vehicle, uint Version, string Hash, bool HasArmStage)[]
            {
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040100ff, "ea559a56", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040101ff, "01d1aa1e", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040102ff, "03bf772a", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040103ff, "2fb939a1", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040104ff, "6fa4bfec", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040105ff, "1002fd6e", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040106ff, "7898097b", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040200ff, "67892169", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040201ff, "c8b6b674", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040202ff, "4fcfa4b2", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040203ff, "a480c0a7", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040204ff, "245996c8", false),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040300ff, "93448b71", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040301ff, "22f45675", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040302ff, "fcef79e7", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040303ff, "34e8e02c", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040304ff, "43447be8", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040305ff, "02ff7ea3", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040306ff, "0c5e999c", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040307ff, "c8506ed4", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040308ff, "60ebf6fb", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040400ff, "502702df", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040401ff, "e010f979", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040402ff, "656c12a5", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040403ff, "b44b804b", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040404ff, "db53a28f", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040500ff, "53ad2c2a", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040501ff, "71a2f169", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040502ff, "291be848", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040503ff, "ee14ff38", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040504ff, "fd1bcc61", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040505ff, "142aece2", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040506ff, "7ce11b41", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040507ff, "2a3dc4b7", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040600ff, "9cc2b9d5", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040601ff, "57591cb8", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040602ff, "1ebd4d99", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040603ff, "92b0cd78", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040700ff, "1511f271", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040701ff, "dbe79216", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040702ff, "fb773567", true),
                (MAVLink.MAV_TYPE.QUADROTOR, 0x040703ff, "d9c5097c", true),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040700ff, "1511f271", true),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040701ff, "dbe79216", true),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040702ff, "fb773567", true),
                (MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040100ff, "60a7194b", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040101ff, "7b9f15d8", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040102ff, "34cab60f", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040103ff, "718a8061", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040104ff, "ceb1e903", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040105ff, "3ef2b3f4", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040200ff, "ce668594", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040201ff, "fbf719b2", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040202ff, "712b9bc2", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040203ff, "2172cfb3", false),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040400ff, "9279df61", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040500ff, "53ad2c2a", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040501ff, "71a2f169", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040502ff, "291be848", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040503ff, "548b0b2c", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040504ff, "fe4831dd", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040505ff, "9064e226", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040506ff, "c61efecb", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040507ff, "52bed8d5", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040600ff, "9cc2b9d5", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040601ff, "57591cb8", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040602ff, "1ebd4d99", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040603ff, "3fc7011a", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040700ff, "1511f271", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040701ff, "dbe79216", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040702ff, "fb773567", true),
                (MAVLink.MAV_TYPE.GROUND_ROVER, 0x040703ff, "d9c5097c", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040700ff, "1511f271", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040701ff, "dbe79216", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040702ff, "fb773567", true),
                (MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "d9c5097c", true),
            };
            var preArmOnly = cases.Select(row =>
                (row.Item1, row.Item2, row.Item3, row.Item1 == arm ? null : row.Item4)).ToArray();
            var spokenArmStage = new[] { (arm, (byte)2) };
            foreach (var build in builds)
            {
                var expectedSpeech = build.HasArmStage && build.Version >= 0x04040000u
                    ? spokenArmStage
                    : Array.Empty<(string, byte)>();
                CheckDisplayPlayback(build.Vehicle, build.Version, build.Hash, build.HasArmStage ? cases : preArmOnly,
                    expectedSpeechNotices: expectedSpeech);
            }

            var english = new[] { (preArm, (byte)2, (byte)1, (string)null), (arm, (byte)2, (byte)1, (string)null) };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, 0x040703ff, "d9c5097c", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097d", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.QUADROTOR, 0x04070380, "d9c5097c", english);
        });

        [TestMethod]
        public void OfficialSubLoggerCrashDumpNoticeKeepsExactPathAndOriginalInfo()
        {
            const string raw = "Logging @SYS/crash_dump.bin";
            var scenarios = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                (raw, 6, 1, "正在将 @SYS/crash_dump.bin 写入日志"),
                ("Logging @SYS/threads.txt", 6, 1, null),
                ("Logging @SYS/crash_dump", 6, 1, null),
                ("Logging @SYS/crash_dump.bin.bak", 6, 1, null),
                (raw, 5, 1, null),
                (raw, 6, 42, null),
                (raw, 6, 1, "正在将 @SYS/crash_dump.bin 写入日志"),
            };
            var english = scenarios.Select(item => (item.Raw, item.Severity, item.Component, (string)null)).ToArray();

            foreach (var (version, hash) in new[] { (0x040702ffu, "fb773567"), (0x040703ffu, "d9c5097c") })
            {
                InCulture("zh-CN", () => CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, version, hash, scenarios));
                foreach (var language in new[] { "zh-Hans", "en-US" })
                    InCulture(language, () => CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, version, hash, english));
            }

            InCulture("zh-CN", () =>
            {
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x040703ff, "fb773567", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, 0x04070380, "d9c5097c", english);
                CheckDisplayPlayback(MAVLink.MAV_TYPE.AIRSHIP, 0x040703ff, "d9c5097c", english);
            });
        }

        [TestMethod]
        public void OfficialSoloCameraStatusUsesExactFirmwareAndCompleteInfoText() => InCulture("zh-CN", () =>
        {
            const uint stable = 0x040703ff;
            const string origin = "d9c5097c";
            var known = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("GoPro Photo Trigger", 6, 1, "GoPro 已触发拍照"),
                ("GoPro Recording Stop", 6, 1, "GoPro 已停止录像"),
                ("GoPro Recording Start", 6, 1, "GoPro 已开始录像"),
                ("GoPro recording, can't change modes", 6, 1, "GoPro 正在录像，无法切换模式"),
                ("GoPro changing to mode photo", 6, 1, "GoPro 正在切换至拍照模式"),
                ("GoPro changing to mode video", 6, 1, "GoPro 正在切换至录像模式"),
            };
            var cases = known.Concat(new[]
            {
                ("GoPro Recording Stop", (byte)5, (byte)1, (string)null),
                ("GoPro Recording Start", (byte)6, (byte)42, (string)null),
                ("GoPro changing to mode vide", (byte)6, (byte)1, (string)null),
            }).ToArray();
            foreach (var vehicle in new[] { MAVLink.MAV_TYPE.FIXED_WING, MAVLink.MAV_TYPE.GROUND_ROVER, MAVLink.MAV_TYPE.SUBMARINE })
                CheckDisplayPlayback(vehicle, stable, origin, cases,
                    expectedSpeechNotices: known.Select(item => (item.Raw, item.Severity)).ToArray());

            var english = known.Select(row => (row.Raw, row.Severity, row.Component, (string)null)).ToArray();
            CheckDisplayPlayback(MAVLink.MAV_TYPE.ANTENNA_TRACKER, stable, origin, english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040702ff, "fb773567", english);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.SUBMARINE, stable, "d9c5097d", english);
        });

        [TestMethod]
        public void PlaneRcFailsafeKeepsTheFirmwareModeAndWarningInMessagesAndSpeech() => InCulture("zh-CN", () =>
        {
            const string on = "Throttle failsafe on";
            const string off = "Throttle failsafe off";
            const string shortPrefix = "RC Short Failsafe: switched to ";
            const string longPrefix = "RC Long Failsafe On: switched to ";
            foreach (var plane in new[] { new Fixture(hash: "fb773567", version: 0x040702ff), new Fixture() })
            {
                void Check(string raw, string chinese)
                {
                    Assert.AreEqual(chinese, plane.Translate(raw, severity: 4, listOnly: true, expectedVoice: chinese));
                }

                Check(on, "油门失效保护已触发");
                Check(off, "油门失效保护已解除");
                foreach (var mode in new[] { "Circle", "FBWA", "FBWB", "QLand", "QRTL", "RTL" })
                    Check(shortPrefix + mode, $"遥控短时失联保护：已切换至 {mode}");
                foreach (var mode in new[] { "RTL", "Loiter to QLand", "Manual", "Avoid ADSB", "Autoland" })
                    Check(longPrefix + mode, $"遥控长时失联保护已触发：已切换至 {mode}");
            }

            var verified = new Fixture();
            foreach (var raw in new[]
            {
                "Throttle failsafe active", off + " ", shortPrefix + "Manual", shortPrefix + "rtl",
                longPrefix + "Loiter to", longPrefix + "FBWA ", "GCS Failsafe On: switched to RTL",
            })
                Assert.IsNull(verified.Translate(raw, severity: 4, listOnly: true));
            Assert.IsNull(verified.Translate(on, severity: 6, listOnly: true));
            Assert.IsNull(verified.Translate(off, severity: 4, id: 9, listOnly: true));
            Assert.IsNull(verified.Translate(off, severity: 4, sequence: 1, listOnly: true));
            Assert.IsNull(verified.TranslateAssembled(off, severity: 4));
            Assert.IsNull(verified.Translate(off, severity: 4, packetText: off + "\0x", listOnly: true));

            foreach (var other in new[]
            {
                new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff),
                new Fixture(vehicle: (byte)MAVLink.MAV_TYPE.VTOL_TAILSITTER_QUADROTOR),
                new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff),
                new Fixture(hash: "3fc7011a", version: 0x040603ff),
                new Fixture(hash: "4197cedf"),
                new Fixture(autopilot: null),
            })
                Assert.IsNull(other.Translate(off, severity: 4, listOnly: true));

            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture().Translate(off, severity: 4, listOnly: true)));
        });

        [TestMethod]
        public void PlaneRcFailsafeThroughPlaybackRequiresThePrimarySource() => InCulture("zh-CN", () =>
        {
            var cases = new (string Raw, byte Severity, byte Component, string Display)[]
            {
                ("Throttle failsafe on", 4, 1, "油门失效保护已触发"),
                ("RC Short Failsafe: switched to FBWA", 4, 1, "遥控短时失联保护：已切换至 FBWA"),
                ("RC Long Failsafe On: switched to Loiter to QLand", 4, 1,
                    "遥控长时失联保护已触发：已切换至 Loiter to QLand"),
                ("Throttle failsafe off", 4, 1, "油门失效保护已解除"),
                ("Throttle failsafe off", 4, 42, null),
                ("Throttle failsafe off", 6, 1, null),
            };
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040702ff, "fb773567", cases);
            CheckDisplayPlayback(MAVLink.MAV_TYPE.FIXED_WING, 0x040703ff, "d9c5097c", cases);
        });

        private static void InCulture(string name, Action run)
        {
            var saved = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
                run();
            }
            finally
            {
                CultureInfo.CurrentUICulture = saved;
            }
        }

        [TestMethod]
        public void Gps2DetectionOnlyAddsAnAuditedDisplaySuffix() => InCulture("zh-CN", () =>
        {
            var fixture = new Fixture();
            const string raw = "GPS 2: detected u-blox";
            Assert.AreEqual("检测到 GPS 2：u-blox", fixture.Translate(raw));
            Assert.AreEqual("检测到 GPS 1：u-blox", fixture.Translate("GPS 1: detected u-blox"));
            Assert.AreEqual(2, fixture.Rows.Count);
        });

        [TestMethod]
        public void Gps2DetectionWithoutEnhancedResourceHasNoSuffix()
        {
            const string raw = "GPS 2: detected u-blox";
            foreach (var name in new[] { "zh-Hans", "en-US" })
                InCulture(name, () =>
                {
                    Assert.AreEqual(raw, MissionPlanner.Utilities.UiText.Translate(raw));
                    Assert.IsNull(new Fixture().Translate(raw));
                });
        }

        [TestMethod]
        public void OtherOriginsAndMessagesKeepTheirOriginalText() => InCulture("zh-CN", () =>
        {
            const string raw = "GPS 2: detected u-blox";
            Assert.IsNull(new Fixture(autopilot: null).Translate(raw));
            Assert.IsNull(new Fixture(autopilot: 12).Translate(raw));
            Assert.IsNull(new Fixture(vehicle: 2).Translate(raw));
            Assert.IsNull(new Fixture(hash: null).Translate(raw));
            Assert.IsNull(new Fixture(hash: "d9c50971").Translate(raw));
            Assert.IsNull(new Fixture(hash: "3fc7011a", version: 0x040603ff).Translate(raw));
            Assert.IsNull(new Fixture().Translate(raw, severity: 4));
            Assert.IsNull(new Fixture().Translate(raw, id: 99));
            Assert.IsNull(new Fixture().Translate(raw, sequence: 1));
            Assert.IsNull(new Fixture().Translate(raw, packetText: "GPS 3: detected u-blox"));
            var exact = new Fixture();
            foreach (var variant in new[] { "GPS 3: detected u-blox", "GPS 02: detected u-blox",
                "GPS 2: detected u-blo", raw + " ", "GPS 2: detected OtherBrand", "GPS 2: detected U-BLOX" })
                Assert.IsNull(exact.Translate(variant));
            Assert.AreEqual(6, exact.Rows.Count);
        });
    }
}
