using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using MissionPlanner.Utilities;
using static MAVLink;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class ReviewedLinkSpeechTests
    {
        private const string GcsFailsafe = "GCS Failsafe";
        private const string ChineseGcsFailsafe = "地面站失效保护已触发";
        private const string CopterHash = "d9c5097c";

        private sealed class Speaker : ISpeech, ISpeechSubmission
        {
            internal readonly List<string> Accepted = new List<string>();
            public bool speechEnable { get; set; } = true;
            public bool IsReady { get; set; } = true;
            public void SpeakAsync(string text) => TrySpeakAsync(text);
            public void SpeakAsyncCancelAll() { }
            public bool TrySpeakAsync(string text) { Accepted.Add(text); return true; }
        }

        private sealed class Replay : IDisposable
        {
            private readonly MemoryStream log = new MemoryStream();
            private readonly MavlinkParse codec = new MavlinkParse();
            internal readonly MAVLinkInterface Receiver;

            internal Replay()
            {
                Receiver = new MAVLinkInterface(log) { sysidcurrent = 1, compidcurrent = 1, speechenabled = true };
            }

            private void Feed(MAVLINK_MSG_ID message, object value, byte system = 1, byte component = 1)
            {
                var frame = codec.GenerateMAVLinkPacket20(message, value, sysid: system, compid: component);
                var timestamp = BitConverter.GetBytes(1785974400000000UL);
                Array.Reverse(timestamp);
                long start = log.Position;
                log.Write(timestamp, 0, timestamp.Length);
                log.Write(frame, 0, frame.Length);
                log.Position = start;
                var received = Receiver.readPacket();
                Assert.AreEqual((uint)message, received.msgid);
                CollectionAssert.AreEqual(frame, received.buffer);
            }

            internal void Prove(MAV_TYPE vehicle, uint version, string hash, byte system = 1)
            {
                Feed(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)MAV_AUTOPILOT.ARDUPILOTMEGA,
                    type = (byte)vehicle,
                    mavlink_version = 3,
                }, system);
                Feed(MAVLINK_MSG_ID.AUTOPILOT_VERSION, new mavlink_autopilot_version_t
                {
                    flight_sw_version = version,
                    flight_custom_version = Encoding.ASCII.GetBytes(hash),
                    middleware_custom_version = new byte[8],
                    os_custom_version = new byte[8],
                    uid2 = new byte[18],
                }, system);
            }

            internal void Status(string raw, MAV_SEVERITY severity = MAV_SEVERITY.WARNING,
                byte component = 1, ushort id = 0, byte chunkSequence = 0)
            {
                var text = new byte[50];
                Encoding.ASCII.GetBytes(raw).CopyTo(text, 0);
                Feed(MAVLINK_MSG_ID.STATUSTEXT, new mavlink_statustext_t
                {
                    severity = (byte)severity, text = text, id = id, chunk_seq = chunkSequence,
                }, component: component);
            }

            public void Dispose() { Receiver.Dispose(); }
        }

        private static void WithSpeech(Action<Speaker> test)
        {
            var previous = MAVLinkInterface.Speech;
            var originalSettings = Settings.config;
            var ui = CultureInfo.CurrentUICulture;
            try
            {
                var speaker = new Speaker();
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(originalSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                test(speaker);
            }
            finally
            {
                CultureInfo.CurrentUICulture = ui;
                MAVLinkInterface.Speech = previous;
                Settings.config = originalSettings;
            }
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedLinkAlertsShareQueueWhileHudAndMessagesRetainTheirOwnText()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(GcsFailsafe);
                    var state = replay.Receiver.MAV.cs;
                    Assert.AreEqual(GcsFailsafe, state.messageHigh);
                    Assert.AreEqual(GcsFailsafe, state.messageHighDisplay);
                    Assert.AreEqual(MAV_SEVERITY.WARNING, state.messageHighSeverity);
                    var row = state.messages[state.messages.Count - 1];
                    Assert.AreEqual(GcsFailsafe, row.message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, row.severity);
                    Assert.AreEqual(ChineseGcsFailsafe, replay.Receiver.MessagesDisplaySuffix(state.messages, row));

                    var method = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.AreEqual(GcsFailsafe, method.Invoke(state, new object[] { speaker, "" }));
                    CollectionAssert.AreEqual(new[] { ChineseGcsFailsafe }, speaker.Accepted.ToArray());
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedPlaneAndSubSpeechPreservesModeAndSystemNumber()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040603ffu, "3fc7011a");
                    replay.Status("GCS Failsafe On: QRTL");
                    replay.Status("Throttle failsafe off");
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.SUBMARINE, 0x040507ffu, "30257f01");
                    replay.Status("MYGCS: 47, heartbeat lost");
                }
                CollectionAssert.AreEqual(new[]
                {
                    "地面站失效保护已触发，当前模式为垂直返航",
                    "油门失效保护已解除",
                    "MYGCS：47，已丢失心跳",
                }, speaker.Accepted.ToArray());
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void UnverifiedLinkTextAndLanguagesRetainTheOriginalSpeechContract()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, "deadbeef");
                    replay.Status(GcsFailsafe);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(GcsFailsafe, component: 2);
                    replay.Status("GCS Failsafe on");
                    replay.Status(GcsFailsafe, MAV_SEVERITY.INFO);
                    Settings.Instance["severity"] = "6";
                    replay.Status(GcsFailsafe, MAV_SEVERITY.INFO);
                    replay.Status(GcsFailsafe, id: 3, chunkSequence: 1);
                    foreach (var language in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                        replay.Status(GcsFailsafe);
                    }
                }
                CollectionAssert.AreEqual(new[]
                {
                    GcsFailsafe, GcsFailsafe, "GCS Failsafe on", GcsFailsafe, GcsFailsafe, GcsFailsafe,
                }, speaker.Accepted.ToArray());
            });
        }
    }
}
