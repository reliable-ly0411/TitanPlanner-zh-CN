using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using MissionPlanner.Utilities;
using static MAVLink;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class Px4GnssMessageDisplayTests
    {
        private const string FusionStarted = "GNSS data fusion started\t";
        private const string FusionStopped = "GNSS data fusion stopped\t";
        private const string SignalSpoofed = "GNSS signal spoofed\t";
        private static readonly byte[] Px4Hash = { 0, 0, 0, 0xc4, 0xd1, 0x2a, 0xf1, 0xd6 };

        private sealed class SpeechQueue : ISpeech, ISpeechSubmission
        {
            internal readonly List<string> Accepted = new List<string>();
            public bool speechEnable { get; set; } = true;
            public bool IsReady { get; set; } = true;
            public void SpeakAsync(string text) => TrySpeakAsync(text);
            public void SpeakAsyncCancelAll() { }
            public bool TrySpeakAsync(string text)
            {
                Accepted.Add(text);
                return true;
            }
        }

        private sealed class Replay : IDisposable
        {
            private readonly MemoryStream log = new MemoryStream();
            private readonly MavlinkParse codec = new MavlinkParse();
            private readonly CultureInfo originalCulture = CultureInfo.CurrentUICulture;
            internal readonly MAVLinkInterface Receiver;

            internal Replay()
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                Receiver = new MAVLinkInterface(log);
            }

            private void Send(MAVLINK_MSG_ID id, object payload, byte system = 1, byte component = 1)
            {
                var frame = codec.GenerateMAVLinkPacket20(id, payload, sysid: system, compid: component);
                var timestamp = BitConverter.GetBytes((ulong)1789574400000000);
                Array.Reverse(timestamp);
                var start = log.Position;
                log.Write(timestamp, 0, timestamp.Length);
                log.Write(frame, 0, frame.Length);
                var end = log.Position;
                log.Position = start;

                var received = Receiver.readPacket();
                Assert.AreEqual((uint)id, received.msgid);
                CollectionAssert.AreEqual(frame, received.buffer);
                Assert.AreEqual(end, log.Position);
            }

            internal void Prove(MAV_AUTOPILOT autopilot = MAV_AUTOPILOT.PX4,
                MAV_TYPE vehicle = MAV_TYPE.QUADROTOR, uint version = 0x011100ff,
                byte[] hash = null, byte system = 1)
            {
                Send(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)autopilot, type = (byte)vehicle, mavlink_version = 3,
                }, system);
                Send(MAVLINK_MSG_ID.AUTOPILOT_VERSION, new mavlink_autopilot_version_t
                {
                    flight_sw_version = version, flight_custom_version = hash ?? Px4Hash,
                    middleware_custom_version = new byte[8], os_custom_version = new byte[8], uid2 = new byte[18],
                }, system);
            }

            internal void Status(string raw, MAV_SEVERITY severity, ushort id, byte sequence = 0,
                byte system = 1, byte component = 1)
            {
                var text = new byte[50];
                Encoding.UTF8.GetBytes(raw).CopyTo(text, 0);
                Send(MAVLINK_MSG_ID.STATUSTEXT, new mavlink_statustext_t
                {
                    severity = (byte)severity, text = text, id = id, chunk_seq = sequence,
                }, system, component);
            }

            internal string Suffix(int index, byte system = 1, byte component = 1)
            {
                var rows = Receiver.MAVlist[system, component].cs.messages;
                return Receiver.MessagesDisplaySuffix(rows, rows[index]);
            }

            public void Dispose()
            {
                try { Receiver.Dispose(); }
                finally { CultureInfo.CurrentUICulture = originalCulture; }
            }
        }

        [TestMethod]
        public void Px4GnssReplayPreservesRawPacketsRowsAndSeverity()
        {
            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 0);
                replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 1);
                replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 257);
                replay.Status(FusionStopped, MAV_SEVERITY.WARNING, 258);
                replay.Status("Uncatalogued\nmessage", MAV_SEVERITY.INFO, 259);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var snapshot = state.messages.ToArray();

                CollectionAssert.AreEqual(
                    new[] { FusionStarted, SignalSpoofed, SignalSpoofed, FusionStopped, "Uncatalogued\nmessage" },
                    snapshot.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(new byte[] { 6, 2, 2, 4, 6 }, snapshot.Select(row => row.severity).ToArray());
                Assert.AreEqual("GNSS 数据融合已开始", replay.Suffix(0));
                Assert.AreEqual("检测到 GNSS 信号欺骗", replay.Suffix(1));
                Assert.AreEqual("检测到 GNSS 信号欺骗", replay.Suffix(2));
                Assert.AreEqual("GNSS 数据融合已停止", replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                CollectionAssert.AreEqual(snapshot, state.messages.ToArray());

                foreach (var culture in new[] { "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    Assert.IsNull(replay.Suffix(0));
                    Assert.IsNull(replay.Suffix(1));
                }
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4GnssSpeechReplayHonorsSeverityAndSharesTheHudAlert()
        {
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var settings = Settings.Instance;
            var previousSettings = Settings.config;
            var speakHighMessage = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                BindingFlags.Instance | BindingFlags.NonPublic);
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                settings["speechenable"] = "True";
                settings["severity"] = "4";
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove();

                    replay.Status(FusionStarted, MAV_SEVERITY.INFO, 1);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    replay.Status(FusionStopped, MAV_SEVERITY.WARNING, 2);
                    Assert.AreEqual("GNSS 数据融合已停止", speaker.Accepted.Single());
                    var state = replay.Receiver.MAV.cs;
                    Assert.AreEqual(MAV_SEVERITY.WARNING, state.messageHighSeverity);
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    Assert.AreEqual(state.messageHigh,
                        speakHighMessage.Invoke(state, new object[] { speaker, "" }));
                    Assert.AreEqual(1, speaker.Accepted.Count);

                    replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 3);
                    Assert.AreEqual(MAV_SEVERITY.CRITICAL, state.messageHighSeverity);
                    settings["severity"] = "6";
                    replay.Status(FusionStarted, MAV_SEVERITY.INFO, 4);
                    replay.Status(FusionStopped.TrimEnd(), MAV_SEVERITY.WARNING, 5);
                    replay.Status(SignalSpoofed, MAV_SEVERITY.WARNING, 6);
                    replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 7, system: 2);

                    settings["speechenable"] = "False";
                    replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 8);
                    Assert.AreEqual(6, speaker.Accepted.Count);
                    settings["speechenable"] = "True";
                    foreach (var culture in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                        replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 9);
                    }
                    CollectionAssert.AreEqual(new[]
                    {
                        "GNSS 数据融合已停止", "检测到 GNSS 信号欺骗", "GNSS 数据融合已开始",
                        FusionStopped.TrimEnd(), SignalSpoofed, SignalSpoofed, SignalSpoofed, SignalSpoofed
                    }, speaker.Accepted);

                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                    settings["severity"] = "4";
                    const string missingData = "Preflight Fail: ekf2 missing data";
                    replay.Status(missingData, MAV_SEVERITY.CRITICAL, 10);
                    Assert.AreEqual("飞行前检查失败：EKF2 缺少数据", speaker.Accepted.Last());
                    Assert.AreEqual(9, speaker.Accepted.Count);
                    Assert.AreEqual(missingData, state.messageHighDisplay);
                    Assert.AreEqual(missingData,
                        speakHighMessage.Invoke(state, new object[] { speaker, "" }));
                    Assert.AreEqual(9, speaker.Accepted.Count);

                    replay.Status(missingData + "\t", MAV_SEVERITY.CRITICAL, 11);
                    Assert.AreEqual(missingData + "\t", speaker.Accepted.Last());
                    replay.Status(missingData, MAV_SEVERITY.CRITICAL, 12, system: 2);
                    Assert.AreEqual(missingData, speaker.Accepted.Last());
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        public void Px4Ekf2PreflightReplayPreservesRowsAndRequiresExactMessage()
        {
            const string missingData = "Preflight Fail: ekf2 missing data";
            const string translation = "飞行前检查失败：EKF2 缺少数据";
            using (var replay = new Replay())
            {
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 10);
                replay.Prove();
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 11);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 12);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(missingData, state.messageHighDisplay);
                replay.Status(missingData, MAV_SEVERITY.INFO, 13);
                replay.Status(missingData + "\t", MAV_SEVERITY.CRITICAL, 14);
                replay.Status(missingData + "\0extra", MAV_SEVERITY.CRITICAL, 15);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 16, component: 2);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 17, system: 2);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 18, sequence: 1);

                var snapshot = state.messages.ToArray();
                CollectionAssert.AreEqual(
                    new[] { missingData, missingData, missingData, missingData, missingData + "\t", missingData },
                    snapshot.Take(6).Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(new byte[] { 2, 2, 2, 6, 2, 2 },
                    snapshot.Take(6).Select(row => row.severity).ToArray());
                foreach (var index in new[] { 0, 3, 4, 5 })
                    Assert.IsNull(replay.Suffix(index));
                Assert.IsNull(replay.Suffix(0, component: 2));
                Assert.IsNull(replay.Suffix(0, system: 2));
                for (int index = 6; index < snapshot.Length; index++)
                    Assert.IsNull(replay.Suffix(index));
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                Assert.AreEqual(translation, replay.Suffix(1));
                Assert.AreEqual(translation, replay.Suffix(2));
                CollectionAssert.AreEqual(snapshot, state.messages.ToArray());

                foreach (var culture in new[] { "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    Assert.IsNull(replay.Suffix(1));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }
        }


        [TestMethod]
        [DoNotParallelize]
        public void Px4EstimatorPreflightReusesDisplayAndSpeechTranslation()
        {
            var notices = new[]
            {
                (Wire: "Preflight Fail: heading estimate not stable", Translation: "飞行前检查失败：航向估计不稳定"),
                (Wire: "Preflight Fail: horizontal velocity unstable", Translation: "飞行前检查失败：水平速度不稳定"),
                (Wire: "Preflight Fail: vertical velocity unstable", Translation: "飞行前检查失败：垂直速度不稳定"),
                (Wire: "Preflight Fail: horizontal position unstable", Translation: "飞行前检查失败：水平位置不稳定"),
                (Wire: "Preflight Fail: height estimate not stable", Translation: "飞行前检查失败：高度估计不稳定"),
                (Wire: "Preflight Fail: Strong magnetic interference", Translation: "飞行前检查失败：强磁干扰"),
            };
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove();

                    for (int index = 0; index < notices.Length; index++)
                    {
                        var notice = notices[index];
                        replay.Status(notice.Wire, MAV_SEVERITY.CRITICAL, (ushort)(index + 257));
                        Assert.AreEqual(notice.Translation, replay.Suffix(index), notice.Wire);
                    }

                    CollectionAssert.AreEqual(notices.Select(notice => notice.Translation).ToArray(), speaker.Accepted);
                    replay.Status(notices[0].Wire, MAV_SEVERITY.INFO, 290);
                    Assert.IsNull(replay.Suffix(notices.Length));
                    Assert.AreEqual(notices.Length, speaker.Accepted.Count);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }


        [TestMethod]
        [DoNotParallelize]
        public void Px4RemainingPreflightUsesExactSeverityAndExistingSpeechGates()
        {
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";

                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove();
                    var notices = new[]
                    {
                        (Wire: "Preflight Fail: GPS PDOP too high", Chinese: "预检失败：GPS PDOP 过大", Severity: MAV_SEVERITY.CRITICAL),
                        (Wire: "Preflight: GPS PDOP too high", Chinese: "预检提示：GPS PDOP 过大", Severity: MAV_SEVERITY.WARNING),
                        (Wire: "Preflight Fail: High Accelerometer Bias", Chinese: "预检失败：加速度计偏置过大", Severity: MAV_SEVERITY.CRITICAL),
                        (Wire: "Preflight Fail: High Gyro Bias", Chinese: "预检失败：陀螺仪偏置过大", Severity: MAV_SEVERITY.CRITICAL),
                        (Wire: "Compass needs calibration - Land now!\t", Chinese: "罗盘需要校准，请立即降落", Severity: MAV_SEVERITY.CRITICAL),
                        (Wire: "GNSS heading not reliable - Land now!\t", Chinese: "GNSS 航向不可靠，请立即降落", Severity: MAV_SEVERITY.CRITICAL),
                        (Wire: "GPS jamming detected\t", Chinese: "检测到 GPS 信号干扰", Severity: MAV_SEVERITY.CRITICAL),
                    };

                    for (int i = 0; i < notices.Length; i++)
                    {
                        var notice = notices[i];
                        replay.Status(notice.Wire, notice.Severity, (ushort)(330 + i));
                        Assert.AreEqual(notice.Chinese, replay.Suffix(i));
                    }
                    CollectionAssert.AreEqual(notices.Select(notice => notice.Chinese).ToArray(), speaker.Accepted);

                    replay.Status(notices[1].Wire, MAV_SEVERITY.CRITICAL, 350);
                    replay.Status(notices[0].Wire, MAV_SEVERITY.WARNING, 351);
                    Assert.IsNull(replay.Suffix(notices.Length));
                    Assert.IsNull(replay.Suffix(notices.Length + 1));
                    CollectionAssert.AreEqual(new[] { notices[1].Wire, notices[0].Wire },
                        speaker.Accepted.Skip(notices.Length).ToArray());

                    var count = speaker.Accepted.Count;
                    Settings.Instance["severity"] = "2";
                    replay.Status(notices[1].Wire, MAV_SEVERITY.WARNING, 352);
                    Assert.AreEqual(notices[1].Chinese, replay.Suffix(notices.Length + 2));

                    Settings.Instance["speechenable"] = "False";
                    replay.Status(notices[0].Wire, MAV_SEVERITY.CRITICAL, 353);
                    Assert.AreEqual(notices[0].Chinese, replay.Suffix(notices.Length + 3));

                    Settings.Instance["speechenable"] = "True";
                    replay.Receiver.speechenabled = false;
                    replay.Status(notices[0].Wire, MAV_SEVERITY.CRITICAL, 354);
                    Assert.AreEqual(notices[0].Chinese, replay.Suffix(notices.Length + 4));
                    Assert.AreEqual(count, speaker.Accepted.Count);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4InFlightEstimatorUsesExactSourceAndCompleteTextForDisplayAndSpeech()
        {
            const string lowAccuracy = "Position estimate has low accuracy\t";
            const string threshold = "Estimated position error is approaching the failsafe threshold\t";
            const string lowTranslation = "位置估计精度较低";
            const string thresholdTranslation = "估计的位置误差已接近失效保护阈值";
            var head = threshold.Substring(0, 50);
            var tail = threshold.Substring(50);
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove();

                    replay.Status(lowAccuracy, MAV_SEVERITY.WARNING, 357);
                    replay.Status(head, MAV_SEVERITY.CRITICAL, 358);
                    var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                    Assert.AreEqual(1, rows.Count);
                    CollectionAssert.AreEqual(new[] { lowTranslation }, speaker.Accepted);

                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 358, sequence: 1);
                    Assert.AreEqual(threshold, rows[1].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[1].severity);
                    Assert.IsTrue(rows[1].time >= rows[0].time);
                    Assert.AreEqual(lowTranslation, replay.Suffix(0));
                    Assert.AreEqual(thresholdTranslation, replay.Suffix(1));
                    CollectionAssert.AreEqual(new[] { lowTranslation, thresholdTranslation }, speaker.Accepted);
                    Assert.AreEqual(threshold.TrimEnd(), replay.Receiver.MAVlist[1, 1].cs.messageHighDisplay);

                    Settings.Instance["severity"] = "2";
                    replay.Status(lowAccuracy, MAV_SEVERITY.WARNING, 359);
                    Assert.AreEqual(lowTranslation, replay.Suffix(2));
                    Assert.AreEqual(2, speaker.Accepted.Count);

                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 360, sequence: 1);
                    replay.Status(head, MAV_SEVERITY.CRITICAL, 360);
                    Assert.AreEqual(threshold, rows[3].message);
                    Assert.AreEqual(thresholdTranslation, replay.Suffix(3));
                    Assert.AreEqual(thresholdTranslation, speaker.Accepted[2]);

                    replay.Status(head, MAV_SEVERITY.WARNING, 361);
                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 361, sequence: 1);
                    Assert.AreEqual(threshold, rows[4].message);
                    Assert.IsNull(replay.Suffix(4));
                    Assert.AreEqual(threshold, speaker.Accepted[3]);

                    replay.Status(head, MAV_SEVERITY.CRITICAL, 362);
                    replay.Status(tail.TrimEnd() + " 2.75 m", MAV_SEVERITY.CRITICAL, 362, sequence: 1);
                    Assert.AreEqual(threshold.TrimEnd() + " 2.75 m", rows[5].message);
                    Assert.IsNull(replay.Suffix(5));

                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, system: 2);
                    replay.Status(head, MAV_SEVERITY.CRITICAL, 363, system: 2);
                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 363, sequence: 1, system: 2);
                    Assert.IsNull(replay.Suffix(0, system: 2));
                    replay.Status(head, MAV_SEVERITY.CRITICAL, 364, component: 2);
                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 364, sequence: 1, component: 2);
                    Assert.IsNull(replay.Suffix(0, component: 2));

                    var snapshot = rows.ToArray();
                    foreach (var culture in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                        Assert.IsNull(replay.Suffix(0));
                        Assert.IsNull(replay.Suffix(1));
                    }
                    CollectionAssert.AreEqual(snapshot, rows.ToArray());
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        public void Px4InFlightEstimatorIncompleteChunksRetainRawFallback()
        {
            const string threshold = "Estimated position error is approaching the failsafe threshold\t";
            var head = threshold.Substring(0, 50);
            var tail = threshold.Substring(50);
            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status(head, MAV_SEVERITY.CRITICAL, 365);
                replay.Status(tail, MAV_SEVERITY.CRITICAL, 366, sequence: 1);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                Assert.AreEqual(0, rows.Count);

                System.Threading.Thread.Sleep(1150);
                replay.Prove();
                CollectionAssert.AreEqual(new[] { head, " ... " + tail }, rows.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(new byte[] { 2, 2 }, rows.Select(row => row.severity).ToArray());
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4DiagnosticHudSpeechFallsBackToRawAfterTLogSeek()
        {
            const string raw = "EKF2_MAG_TYPE invalid, resetting to default";
            var speaker = new SpeechQueue { IsReady = false };
            var previousSpeaker = MAVLinkInterface.Speech;
            var settings = Settings.Instance;
            var previousSettings = Settings.config;
            var speakHighMessage = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                settings["speechenable"] = "True";
                settings["severity"] = "4";
                using (var replay = new Replay())
                {
                    var receiver = replay.Receiver;
                    receiver.sysidcurrent = 1;
                    receiver.compidcurrent = 1;
                    receiver.speechenabled = true;
                    replay.Prove();
                    replay.Status(raw, MAV_SEVERITY.CRITICAL, 0);

                    var state = receiver.MAV.cs;
                    var messagesBeforeSeek = state.messages;
                    Assert.IsTrue(receiver.logreadmode);
                    Assert.AreEqual(raw, state.messageHigh);
                    Assert.AreEqual(MAV_SEVERITY.CRITICAL, state.messageHighSeverity);
                    Assert.AreNotEqual(raw, UiText.Translate(raw));
                    Assert.AreEqual(UiText.Translate(raw), replay.Suffix(0));
                    Assert.AreEqual(0, speaker.Accepted.Count);

                    receiver.SeekLogPlayback(0);
                    Assert.AreNotSame(messagesBeforeSeek, state.messages);
                    speaker.IsReady = true;

                    Assert.AreEqual(raw, speakHighMessage.Invoke(state, new object[] { speaker, "" }));
                    Assert.AreEqual(raw, speakHighMessage.Invoke(state, new object[] { speaker, "" }));
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        public void Px4GnssReplayNeedsExactSourceAndCompleteText()
        {
            using (var replay = new Replay())
            {
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 1);
                Assert.IsNull(replay.Suffix(0));
                replay.Prove();
                replay.Status(FusionStarted, MAV_SEVERITY.WARNING, 2);
                replay.Status(FusionStarted.TrimEnd(), MAV_SEVERITY.INFO, 3);
                replay.Status(FusionStarted + "\0extra", MAV_SEVERITY.INFO, 4);
                replay.Status(new string('X', 50), MAV_SEVERITY.INFO, 5);
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 5, sequence: 1);
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 6, sequence: 1);
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 7, component: 2);
                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 8, system: 2);
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                Assert.IsNull(replay.Suffix(0, component: 2));
                Assert.IsNull(replay.Suffix(0, system: 2));
                Assert.AreEqual(6, replay.Receiver.MAVlist[1, 1].cs.messages.Count);

                replay.Status(FusionStarted, MAV_SEVERITY.INFO, 9);
                Assert.AreEqual("GNSS 数据融合已开始", replay.Suffix(6));
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                Assert.IsNull(replay.Suffix(6));
            }

            using (var replay = new Replay())
            {
                replay.Prove(autopilot: MAV_AUTOPILOT.ARDUPILOTMEGA);
                replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011002ff);
                replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                var vendor = (byte[])Px4Hash.Clone();
                vendor[0] = 1;
                replay.Prove(hash: vendor);
                replay.Status(SignalSpoofed, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }
        }
    }
}
