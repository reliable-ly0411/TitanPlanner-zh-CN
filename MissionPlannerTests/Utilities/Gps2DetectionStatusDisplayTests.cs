using System;
using System.Collections.Generic;
using System.Globalization;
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
                uint version = 0x040703ff)
            {
                const string typeName = "MissionPlanner.MessageDisplayContext";
                type = typeof(Fixture).Assembly.GetType(typeName) ??
                    typeof(MissionPlanner.MAVLinkInterface).Assembly.GetType(typeName, true);
                context = Activator.CreateInstance(type, true);
                if (autopilot.HasValue)
                    ObserveHeartbeat(autopilot.Value, vehicle);
                if (hash != null)
                    Call("Observe", Rows, Packet(MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION,
                        new MAVLink.mavlink_autopilot_version_t {
                            flight_sw_version = version, flight_custom_version = Encoding.ASCII.GetBytes(hash),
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

            internal string Translate(string raw, byte severity = 6, ushort id = 0, byte sequence = 0,
                string packetText = null, bool listOnly = false)
            {
                var bytes = new byte[50];
                Encoding.UTF8.GetBytes(packetText ?? raw).CopyTo(bytes, 0);
                var text = new MAVLink.mavlink_statustext_t { text = bytes, severity = severity, id = id, chunk_seq = sequence };
                var packet = Packet(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, text);
                var row = (new DateTime(2026, 11, 27, 2, 0, Rows.Count, DateTimeKind.Utc), raw, severity);
                Rows.Add(row);
                Call("Mark", Rows, packet, packet.ToStructure<MAVLink.mavlink_statustext_t>(), row);
                Assert.AreEqual(row, Rows[Rows.Count - 1]);
                Assert.IsNull(Call("VoiceSuffix", Rows, row));
                var hud = (string)Call("Suffix", Rows, row);
                if (!listOnly) return hud;
                Assert.IsNull(hud);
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
        public void PlaneRcFailsafeKeepsTheFirmwareModeAndWarningInMessagesOnly() => InCulture("zh-CN", () =>
        {
            const string on = "Throttle failsafe on";
            const string off = "Throttle failsafe off";
            const string shortPrefix = "RC Short Failsafe: switched to ";
            const string longPrefix = "RC Long Failsafe On: switched to ";
            foreach (var plane in new[] { new Fixture(hash: "fb773567", version: 0x040702ff), new Fixture() })
            {
                Assert.AreEqual("油门失效保护已触发", plane.Translate(on, severity: 4, listOnly: true));
                Assert.AreEqual("油门失效保护已解除", plane.Translate(off, severity: 4, listOnly: true));
                foreach (var mode in new[] { "Circle", "FBWA", "FBWB", "QLand", "QRTL", "RTL" })
                    Assert.AreEqual($"遥控短时失联保护：已切换至 {mode}",
                        plane.Translate(shortPrefix + mode, severity: 4, listOnly: true));
                foreach (var mode in new[] { "RTL", "Loiter to QLand", "Manual", "Avoid ADSB", "Autoland" })
                    Assert.AreEqual($"遥控长时失联保护已触发：已切换至 {mode}",
                        plane.Translate(longPrefix + mode, severity: 4, listOnly: true));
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
            Assert.IsNull(verified.Translate(off, severity: 4, packetText: off + "\0x", listOnly: true));

            foreach (var other in new[]
            {
                new Fixture(vehicle: 10, hash: "fb773567", version: 0x040702ff),
                new Fixture(vehicle: 5, hash: "dbe79216", version: 0x040701ff),
                new Fixture(hash: "3fc7011a", version: 0x040603ff),
                new Fixture(hash: "4197cedf"),
                new Fixture(autopilot: null),
            })
                Assert.IsNull(other.Translate(off, severity: 4, listOnly: true));

            foreach (var culture in new[] { "zh-Hans", "en-US" })
                InCulture(culture, () => Assert.IsNull(new Fixture().Translate(off, severity: 4, listOnly: true)));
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
