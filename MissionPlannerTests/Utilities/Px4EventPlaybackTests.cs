using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using MissionPlanner.Utilities;
using static MAVLink;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class Px4EventPlaybackTests
    {
        private const uint Known = 0x01001001;
        private const uint Position = 0x01001002;
        private const uint GeneralCrc = 0xdf0c0667;
        private const string ComponentUri = "mftp://etc/extras/component_general.json.xz";

        // A v2 catalog with a float/enum pair, and a diagnostic with a reviewed suffix.
        private const string GeneralXz = "/Td6WFoAAATm1rRGAgAhARYAAAB0L+WjAQBreyJ2ZXJzaW9uIjoxLCJtZXRhZGF0YVR5cGVzIjpbeyJ0eXBlIjo0LCJ1cmkiOiJtZnRwOi8vZXRjL2V4dHJhcy9hbGxfZXZlbnRzLmpzb24ueHoiLCJmaWxlQ3JjIjozNDUwMTY1MzYzfV19ADSE/fgbsTciAAGEAWwAAAAY4+QKscRn+wIAAAAABFla";
        private const string CatalogXz = "/Td6WFoAAATm1rRGAgAhARYAAAB0L+Wj4AGeAQddAD2IisaUU5CGpmN9JTuW2FSd7f0XNkAuIfioqVKvQ1gL2IdZ8SBbhuQZe7A63DBRjgC8e9MfDLjQlKI8QpJyQWt3ybnO0q+C2kkMZlaaV9Ak8+mTxXz5TDq5JLvkqtjWPUMJFgQOqxAz7GGfUWWvCHdew1iS/P8UbAKSWMk3HzP2Jdp74zqS4S8q76RHMxavkhhSzITLiVR5Z1E2A8urND+wrdG4NJcY+SzyShyQrxfIpYxg5fybC3dvc1u6ySdll52ScgoYovN2x2SEGH9VobtVYaqH17NlaCSKEMeGa8ouGppMx41erWWyPhoWioc6/eFvA2SP+PxNPAQWwL/WfJJw9TuOjwIAAAAbKcibi04qoQABowKfAwAAVqt4wbHEZ/sCAAAAAARZWg==";

        private sealed class Recording : IDisposable
        {
            private readonly string directory = Path.Combine(Path.GetTempPath(), "px4-event-test-" + Guid.NewGuid());
            private readonly MavlinkParse codec = new MavlinkParse();
            private readonly MemoryStream capture = new MemoryStream();
            private readonly List<(uint id, byte[] frame)> packets = new List<(uint, byte[])>();
            private string LogPath => Path.Combine(directory, "replay.tlog");

            internal Recording(bool corruptCatalog = false, bool includeCatalog = true, bool corruptGeneral = false)
            {
                Directory.CreateDirectory(directory);
                if (!includeCatalog)
                    return;
                var general = Convert.FromBase64String(GeneralXz);
                if (corruptGeneral)
                    general[0] ^= 1;
                File.WriteAllBytes(LogPath + ".px4-component.json.xz", general);
                var events = Convert.FromBase64String(CatalogXz);
                if (corruptCatalog)
                    events[events.Length / 2] ^= 1;
                File.WriteAllBytes(LogPath + ".px4-events.json.xz", events);
            }

            private void Write(MAVLINK_MSG_ID id, object value, byte system = 1, byte component = 1)
            {
                var frame = codec.GenerateMAVLinkPacket20(id, value, sysid: system, compid: component);
                var stamp = BitConverter.GetBytes(1796000000000000UL + (ulong)packets.Count * 20000);
                Array.Reverse(stamp);
                capture.Write(stamp, 0, stamp.Length);
                capture.Write(frame, 0, frame.Length);
                packets.Add(((uint)id, frame));
            }

            internal void Heartbeat(byte system = 1, MAV_AUTOPILOT autopilot = MAV_AUTOPILOT.PX4) =>
                Write(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)autopilot, type = (byte)MAV_TYPE.QUADROTOR, mavlink_version = 3,
                }, system);

            internal void Metadata(uint crc = GeneralCrc, byte system = 1, byte component = 1)
            {
                var uri = new byte[100];
                Encoding.ASCII.GetBytes(ComponentUri).CopyTo(uri, 0);
                Write(MAVLINK_MSG_ID.COMPONENT_METADATA,
                    new mavlink_component_metadata_t { file_crc = crc, uri = uri }, system, component);
            }

            internal void Reset(ushort seq) =>
                Write(MAVLINK_MSG_ID.CURRENT_EVENT_SEQUENCE,
                    new mavlink_current_event_sequence_t { sequence = seq, flags = 1 });

            internal void Event(ushort seq, uint id = Known, byte level = 0x94,
                byte system = 1, byte component = 1, byte destination = 0, byte[] arguments = null)
            {
                var args = new byte[40];
                // The synthetic catalog uses a little-endian float 12.5 followed by enum value 1.
                (arguments ?? new byte[] { 0, 0, 0x48, 0x41, 1 }).CopyTo(args, 0);
                Write(MAVLINK_MSG_ID.EVENT, new mavlink_event_t
                {
                    id = id, sequence = seq, log_levels = level, event_time_boot_ms = seq,
                    destination_system = destination, arguments = args,
                }, system, component);
            }

            internal void Status()
            {
                var text = new byte[50];
                Encoding.ASCII.GetBytes("Original STATUSTEXT").CopyTo(text, 0);
                Write(MAVLINK_MSG_ID.STATUSTEXT, new mavlink_statustext_t { severity = 6, text = text });
            }

            internal void Replay(Action<MAVLinkInterface> check)
            {
                byte[] original = capture.ToArray();
                File.WriteAllBytes(LogPath, original);
                using (var stream = File.OpenRead(LogPath))
                using (var receiver = new MAVLinkInterface(stream))
                {
                    foreach (var packet in packets)
                    {
                        var actual = receiver.readPacket();
                        Assert.AreEqual(packet.id, actual.msgid);
                        CollectionAssert.AreEqual(packet.frame, actual.buffer);
                    }
                    Assert.AreEqual(stream.Length, stream.Position);
                    check(receiver);
                }
                CollectionAssert.AreEqual(original, File.ReadAllBytes(LogPath));
            }

            public void Dispose()
            {
                capture.Dispose();
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void MatchesTheRecordedComponentAndRetainsUntranslatedAndForeignRows()
        {
            using (var recording = new Recording())
            {
                recording.Heartbeat();
                recording.Metadata(component: 2);
                recording.Event(2);
                recording.Metadata();
                recording.Event(3);
                recording.Event(4, 0x01009999);
                recording.Heartbeat(system: 2);
                recording.Event(3, system: 2);
                recording.Heartbeat(system: 3, autopilot: MAV_AUTOPILOT.ARDUPILOTMEGA);
                recording.Metadata(system: 3);
                recording.Event(3, system: 3);
                recording.Event(5, component: 2);
                recording.Event(6, destination: 47);
                recording.Status();

                recording.Replay(receiver =>
                {
                    var state = receiver.MAVlist[1, 1].cs;
                    var rows = state.messages;
                    CollectionAssert.AreEqual(new[]
                    {
                        "[PX4 1/1] EVENT 0x01001001", "[PX4 1/1] Distance 12.5 m, enabled",
                        "[PX4 1/1] EVENT 0x01009999", "Original STATUSTEXT",
                    }, rows.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(new byte[] { 4, 4, 4, 6 }, rows.Select(row => row.severity).ToArray());
                    Assert.AreEqual(TimeSpan.FromMilliseconds(40), rows[1].time - rows[0].time);
                    Assert.AreEqual("[PX4 2/1] EVENT 0x01001001", receiver.MAVlist[2, 1].cs.messages.Single().message);
                    Assert.AreEqual(0, receiver.MAVlist[3, 1].cs.messages.Count);
                    Assert.AreEqual(0, receiver.MAVlist[1, 2].cs.messages.Count);
                    Assert.IsTrue(string.IsNullOrEmpty(state.messageHigh));
                });
            }
        }

        [TestMethod]
        public void SequenceRolloverResetAndReorderingKeepUniqueCapturedEvents()
        {
            using (var recording = new Recording())
            {
                recording.Reset(65534);
                recording.Heartbeat();
                recording.Metadata();
                recording.Event(65534, Position, 0x83);
                recording.Event(0, level: 0x88);
                recording.Event(65535);
                recording.Event(65534, Position, 0x83);
                recording.Event(1);
                recording.Reset(65534);
                recording.Heartbeat();
                recording.Event(65534, Position, 0x83);

                recording.Replay(receiver =>
                {
                    var rows = receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(new[]
                    {
                        "[PX4 1/1 arming check] Navigation error: No valid position estimate",
                        "[PX4 1/1] Distance 12.5 m, enabled", "[PX4 1/1] Distance 12.5 m, enabled",
                        "[PX4 1/1] EVENT 0x01001002",
                    }, rows.Select(row => row.message).ToArray());
                    var originalCulture = CultureInfo.CurrentUICulture;
                    try
                    {
                        receiver.logreadmode = false;
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                        Assert.AreEqual("导航错误：没有有效的本地位置估计", receiver.MessagesDisplaySuffix(rows, rows[0]));
                        var snapshot = rows.ToArray();
                        var original = snapshot[0];
                        Assert.AreEqual("导航错误：没有有效的本地位置估计", receiver.MessagesDisplaySuffix(rows, original));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows.ToList(), original));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows,
                            (original.time.AddTicks(1), original.message, original.severity)));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, (original.time, original.message, (byte)6)));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows,
                            (original.time, new string(original.message.ToCharArray()), original.severity)));
                        CollectionAssert.AreEqual(snapshot, rows.ToArray());
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[3]));
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[0]));
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[0]));
                    }
                    finally { CultureInfo.CurrentUICulture = originalCulture; }
                });
            }
        }

        [TestMethod]
        public void SeekingAndRebuildingEventRowsRequiresFreshDisplayProof()
        {
            using (var recording = new Recording())
            {
                recording.Heartbeat();
                recording.Metadata();
                recording.Event(1, Position, 0x83);
                recording.Replay(receiver =>
                {
                    var previous = CultureInfo.CurrentUICulture;
                    try
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                        var before = receiver.MAVlist[1, 1].cs.messages;
                        var original = before.Single();
                        var caption = receiver.MessagesDisplaySuffix(before, original);
                        Assert.IsNotNull(caption);
                        receiver.SeekLogPlayback(0);
                        Assert.IsNull(receiver.MessagesDisplaySuffix(before, original));
                        receiver.readPacket(); // heartbeat
                        receiver.readPacket(); // metadata
                        receiver.readPacket(); // event
                        var after = receiver.MAVlist[1, 1].cs.messages;
                        var rebuilt = after.Single();
                        Assert.AreEqual(original, rebuilt);
                        Assert.AreNotSame(original.message, rebuilt.message);
                        Assert.AreEqual(caption, receiver.MessagesDisplaySuffix(after, rebuilt));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(after, original));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(before, original));
                    }
                    finally { CultureInfo.CurrentUICulture = previous; }
                });
            }
        }

        [TestMethod]
        public void MissingOrMismatchedMetadataKeepsNumericEvent()
        {
            foreach (bool corrupt in new[] { false, true })
            {
                using (var recording = new Recording(corruptCatalog: corrupt, includeCatalog: corrupt))
                {
                    recording.Heartbeat();
                    recording.Metadata();
                    recording.Event(2);
                    recording.Replay(receiver => Assert.AreEqual("[PX4 1/1] EVENT 0x01001001",
                        receiver.MAVlist[1, 1].cs.messages.Single().message));
                }
            }

            using (var recording = new Recording())
            {
                recording.Heartbeat();
                recording.Metadata(GeneralCrc + 1);
                recording.Event(2);
                recording.Replay(receiver => Assert.AreEqual("[PX4 1/1] EVENT 0x01001001",
                    receiver.MAVlist[1, 1].cs.messages.Single().message));
            }
        }

        [DataTestMethod]
        [DataRow(0x1d70b376u)]
        [DataRow(0x33590837u)]
        [DataRow(0x39b0e507u)]
        [DataRow(0x3b3c4b94u)]
        [DataRow(0x56a49d75u)]
        [DataRow(0x79031430u)]
        [DataRow(0x9af2af7au)]
        [DataRow(0xa2d3b80cu)]
        [DataRow(0xaa38dae8u)]
        [DataRow(0xc4004d2du)]
        public void BundledV115MetadataDecodesBareTlogOnlyAfterMatchingRecordedIdentity(uint crc)
        {
            const uint windSpeedHigh = 0x01ae2860;
            const string unknown = "[PX4 1/1] EVENT 0x01AE2860";
            const string windSpeed = "[PX4 1/1 arming check] Wind speed is above limit (12.5 m/s)";
            var args = new byte[] { 0, 0, 0, 0, 0, 0, 0, 0x48, 0x41 };
            using (var recording = new Recording(includeCatalog: false))
            {
                recording.Heartbeat();
                recording.Event(1, windSpeedHigh, arguments: args);
                recording.Metadata(0x12344567);
                recording.Event(2, windSpeedHigh, arguments: args);
                recording.Metadata(crc);
                recording.Event(3, windSpeedHigh, arguments: args);
                recording.Event(4, windSpeedHigh, level: 0x66, arguments: args);

                recording.Replay(receiver =>
                {
                    var rows = receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(new[] { unknown, unknown, windSpeed, windSpeed },
                        rows.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(new byte[] { 4, 4, 4, 6 },
                        rows.Select(row => row.severity).ToArray());
                    var originalCulture = CultureInfo.CurrentUICulture;
                    try
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[0]));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[1]));
                        Assert.AreEqual("风速超过限制（12.5 m/s）", receiver.MessagesDisplaySuffix(rows, rows[2]));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[3]));
                        foreach (var culture in new[] { "zh-Hans", "en-US" })
                        {
                            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                            Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[2]));
                        }
                    }
                    finally { CultureInfo.CurrentUICulture = originalCulture; }
                });
            }
        }

        [TestMethod]
        public void CubeOrangePlusRecordedCatalogRequiresPrimaryMetadataAndMatchingCrc()
        {
            const uint noSignal = 0x012f1dc7;
            const string unknown = "[PX4 1/1] EVENT 0x012F1DC7";
            using (var recording = new Recording(includeCatalog: false))
            {
                recording.Heartbeat();
                recording.Metadata(0xb99aa152, component: 42);
                recording.Event(1, noSignal, level: 0x33);
                recording.Metadata(0xb99aa153);
                recording.Event(2, noSignal, level: 0x33);
                recording.Metadata(0xb99aa152);
                recording.Event(3, noSignal, level: 0x33);
                recording.Replay(receiver =>
                {
                    var rows = receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(new[] { unknown, unknown, "[PX4 1/1 arming check] No offboard signal" },
                        rows.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(new byte[] { 3, 3, 3 }, rows.Select(row => row.severity).ToArray());
                    var previous = CultureInfo.CurrentUICulture;
                    try
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[0]));
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[1]));
                        Assert.AreEqual("无外部控制信号", receiver.MessagesDisplaySuffix(rows, rows[2]));
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                        Assert.IsNull(receiver.MessagesDisplaySuffix(rows, rows[2]));
                    }
                    finally { CultureInfo.CurrentUICulture = previous; }
                });
            }
        }

        [TestMethod]
        public void CorruptXzHeaderDoesNotSwallowTheRecordedEvent()
        {
            using (var recording = new Recording(corruptGeneral: true))
            {
                recording.Heartbeat();
                recording.Metadata();
                recording.Event(2, level: 0x73);
                recording.Status();
                recording.Replay(receiver =>
                {
                    var rows = receiver.MAVlist[1, 1].cs.messages;
                    Assert.AreEqual("[PX4 1/1] EVENT 0x01001001", rows[0].message);
                    Assert.AreEqual((byte)3, rows[0].severity);
                    Assert.AreEqual("Original STATUSTEXT", rows[1].message);
                });
            }
        }
    }
}
