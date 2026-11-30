using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using MissionPlanner.Comms;
using static MAVLink;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class Px4LiveEventTests
    {
        private sealed class Link : IDisposable
        {
            private readonly CommsInjection stream = new CommsInjection();
            private readonly MavlinkParse codec = new MavlinkParse();
            internal readonly MAVLinkInterface Receiver;
            internal readonly List<mavlink_request_event_t> Requests = new List<mavlink_request_event_t>();

            internal Link(bool readOnly = false)
            {
                Receiver = new MAVLinkInterface { BaseStream = stream, ReadOnly = readOnly, speechenabled = false };
                stream.WriteCallback += (_, bytes) =>
                {
                    var packet = new MAVLinkMessage(bytes.ToArray(), DateTime.UtcNow);
                    if (packet.msgid == (uint)MAVLINK_MSG_ID.REQUEST_EVENT)
                        Requests.Add(packet.ToStructure<mavlink_request_event_t>());
                };
            }

            private void Inbound(MAVLINK_MSG_ID kind, object value, byte system = 1, byte component = 1)
            {
                var frame = codec.GenerateMAVLinkPacket20(kind, value, sysid: system, compid: component);
                stream.AppendBuffer(frame);
                var received = Receiver.readPacket();
                Assert.AreEqual((uint)kind, received.msgid);
                CollectionAssert.AreEqual(frame, received.buffer);
            }

            internal void Heartbeat(byte system = 1, MAV_AUTOPILOT autopilot = MAV_AUTOPILOT.PX4) =>
                Inbound(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)autopilot, type = (byte)MAV_TYPE.QUADROTOR, mavlink_version = 3,
                }, system);

            internal void Reset(ushort sequence) =>
                Inbound(MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE,
                    new mavlink_current_event_sequence_t { sequence = sequence, flags = 1 });

            internal void Event(ushort sequence, uint id, byte level = 0x93, byte system = 1) =>
                Inbound(MAVLINK_MSG_ID.EVENT, new mavlink_event_t
                {
                    id = id, sequence = sequence, log_levels = level, arguments = new byte[40]
                }, system);

            internal void Unavailable(ushort requested, ushort firstAvailable, byte target) =>
                Inbound(MAVLINK_MSG_ID.RESPONSE_EVENT_ERROR, new mavlink_response_event_error_t
                {
                    target_system = target, target_component = (byte)MAV_COMPONENT.MAV_COMP_ID_MISSIONPLANNER,
                    sequence = requested, sequence_oldest_available = firstAvailable,
                    reason = (byte)MAV_EVENT_ERROR_REASON.UNAVAILABLE,
                });

            public void Dispose() => Receiver.Dispose();
        }

        [TestMethod]
        public void LiveGapWaitsForTheSourceAcrossWrapAndSkipsAnUnavailableEvent()
        {
            using (var link = new Link())
            {
                link.Heartbeat();
                link.Reset(65534);
                link.Event(65534, 0x01234501);
                link.Event(0, 0x01234502, 0x64);
                Assert.AreEqual(1, link.Requests.Count);
                Assert.AreEqual((ushort)65535, link.Requests[0].first_sequence);
                Assert.AreEqual((ushort)65535, link.Requests[0].last_sequence);
                Assert.AreEqual((byte)1, link.Requests[0].target_system);

                var rows = link.Receiver.MAVlist[1, 1].cs.messages;
                Assert.AreEqual(1, rows.Count);
                byte ownSystem = (byte)MAVLinkInterface.gcssysid;
                byte unselectedSystem = ownSystem == 47 ? (byte)48 : (byte)47;
                link.Unavailable(65535, 0, unselectedSystem);
                Assert.AreEqual(1, rows.Count);
                link.Unavailable(65535, 0, ownSystem);
                link.Event(0, 0x01234502, 0x64);
                CollectionAssert.AreEqual(new[] { "[PX4 1/1] EVENT 0x01234501", "[PX4 1/1] EVENT 0x01234502" },
                    rows.Select(r => r.message).ToArray());
                CollectionAssert.AreEqual(new byte[] { 3, 4 }, rows.Select(r => r.severity).ToArray());
            }
        }

        [TestMethod]
        public void ReadOnlyLinkShowsVerifiedPx4IdsAndKeepsForeignSourcesAndProtocolEventsOut()
        {
            using (var link = new Link(readOnly: true))
            {
                link.Event(9, 0x01234501);
                link.Heartbeat();
                link.Event(10, 0x01234502);
                link.Event(12, 0x01234503, 0x88);
                link.Event(13, 0x01234504, 0x64);
                link.Heartbeat(2, MAV_AUTOPILOT.ARDUPILOTMEGA);
                link.Event(10, 0x01234502, system: 2);
                Assert.AreEqual(0, link.Requests.Count);
                var own = link.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(new[] { "[PX4 1/1] EVENT 0x01234502", "[PX4 1/1] EVENT 0x01234504" },
                    own.messages.Select(row => row.message).ToArray());
                Assert.AreEqual(0, link.Receiver.MAVlist[2, 1].cs.messages.Count);
                Assert.IsTrue(string.IsNullOrEmpty(own.messageHigh));
            }
        }
    }
}
