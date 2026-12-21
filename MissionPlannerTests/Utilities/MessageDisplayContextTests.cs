using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class MessageDisplayContextTests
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
                    Call("Observe", Rows, Packet(MAVLink.MAVLINK_MSG_ID.HEARTBEAT,
                        new MAVLink.mavlink_heartbeat_t { autopilot = autopilot.Value, type = vehicle }));
                if (hash != null)
                    Call("Observe", Rows, Packet(MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION,
                        new MAVLink.mavlink_autopilot_version_t {
                            flight_sw_version = version, flight_custom_version = Encoding.ASCII.GetBytes(hash),
                            middleware_custom_version = new byte[8], os_custom_version = new byte[8], uid2 = new byte[18]
                        }));
            }

            private MAVLink.MAVLinkMessage Packet(MAVLink.MAVLINK_MSG_ID id, object payload)
                => new MAVLink.MAVLinkMessage(codec.GenerateMAVLinkPacket20(id, payload, sysid: 1, compid: 1));

            private object Call(string name, params object[] values)
                => type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(context, values);

            internal bool WaitingForVersion => (bool)Call("AwaitingArduPilotVersion", Rows);

            internal string Translate(string raw, byte severity = 6, ushort id = 0, byte sequence = 0,
                string packetText = null)
            {
                var bytes = new byte[50];
                Encoding.UTF8.GetBytes(packetText ?? raw).CopyTo(bytes, 0);
                var text = new MAVLink.mavlink_statustext_t { text = bytes, severity = severity, id = id, chunk_seq = sequence };
                var packet = Packet(MAVLink.MAVLINK_MSG_ID.STATUSTEXT, text);
                var row = (new DateTime(2026, 11, 27, 2, 0, Rows.Count, DateTimeKind.Utc), raw, severity);
                Rows.Add(row);
                const bool fromLogPlayback = false;
                Call("Mark", Rows, packet, packet.ToStructure<MAVLink.mavlink_statustext_t>(), row, fromLogPlayback);
                Assert.AreEqual(row, Rows[Rows.Count - 1]);
                Assert.IsNull(Call("VoiceSuffix", Rows, row));
                return (string)Call("Suffix", Rows, row);
            }
        }

        [TestMethod]
        public void RotorcraftStartupRowsWaitForArduPilotIdentity()
        {
            foreach (var model in new[] { MAVLink.MAV_TYPE.COAXIAL, MAVLink.MAV_TYPE.HELICOPTER })
            {
                var pending = new Fixture(vehicle: (byte)model, hash: null);
                Assert.IsTrue(pending.WaitingForVersion);
                Assert.IsNull(pending.Translate("EKF3 IMU0 tilt alignment complete"));
                Assert.IsFalse(new Fixture(autopilot: 12, vehicle: (byte)model, hash: null).WaitingForVersion);
            }
        }

        [TestMethod]
        public void Ekf3TiltAlignmentOnlyAddsAnAuditedDisplaySuffix()
        {
            var fixture = new Fixture();
            for (int imu = 0; imu <= 2; imu++)
                Assert.AreEqual($"EKF3 IMU{imu} 倾斜对准完成",
                    fixture.Translate($"EKF3 IMU{imu} tilt alignment complete"));
            Assert.AreEqual("EKF3 IMU0 原点已设置", fixture.Translate("EKF3 IMU0 origin set"));
            Assert.AreEqual(4, fixture.Rows.Count);
        }

        [TestMethod]
        public void Ekf3TiltAlignmentIsRawWithoutMatchingPacketAndOriginProof()
        {
            const string raw = "EKF3 IMU1 tilt alignment complete";
            Assert.IsNull(new Fixture(autopilot: null).Translate(raw));
            Assert.IsNull(new Fixture(autopilot: 12).Translate(raw));
            Assert.IsNull(new Fixture(vehicle: 2).Translate(raw));
            Assert.IsNull(new Fixture(hash: null).Translate(raw));
            Assert.IsNull(new Fixture(hash: "d9c50971").Translate(raw));
            Assert.IsNull(new Fixture(hash: "3fc7011a", version: 0x040603ff).Translate(raw));
            Assert.IsNull(new Fixture().Translate(raw, severity: 4));
            Assert.IsNull(new Fixture().Translate(raw, id: 99));
            Assert.IsNull(new Fixture().Translate(raw, sequence: 1));
            Assert.IsNull(new Fixture().Translate(raw, packetText: "EKF3 IMU0 tilt alignment complete"));
            Assert.IsNull(new Fixture().Translate("EKF3 IMU3 tilt alignment complete"));
            Assert.IsNull(new Fixture().Translate("EKF3 IMU01 tilt alignment complete"));
            Assert.IsNull(new Fixture().Translate("EKF3 IMU1 tilt alignment complet"));
            Assert.IsNull(new Fixture().Translate(raw + " "));
        }
    }
}
