using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using MissionPlanner.Comms;
using MissionPlanner.Utilities;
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

        private sealed class Speaker : ISpeech
        {
            internal readonly List<string> Accepted = new List<string>();
            public bool speechEnable { get; set; } = true;
            public bool IsReady { get; set; } = true;
            public void SpeakAsync(string text) => Accepted.Add(text);
            public void SpeakAsyncCancelAll() { }
        }

        [TestMethod]
        [DoNotParallelize]
        public void ReviewedLiveEventSpeechUsesSelectedSourceSeverityAndLanguage()
        {
            const string original = "Navigation error: No valid position estimate";
            const string row = "[PX4 1/1 arming check] " + original;
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var show = typeof(MAVLinkInterface).GetMethod("ShowPx4LiveEvent", flags);
            var speaker = new Speaker();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousCulture = CultureInfo.CurrentUICulture;
            var settings = Settings.Instance;
            var previousConfig = Settings.config;

            try
            {
                Settings.config = new Dictionary<string, string>(previousConfig);
                settings["speechenable"] = "True";
                settings["severity"] = "4";
                MAVLinkInterface.Speech = speaker;
                using (var link = new Link(readOnly: true))
                {
                    var receiver = link.Receiver;
                    receiver.sysidcurrent = 1;
                    receiver.compidcurrent = 1;
                    receiver.speechenabled = true;
                    var context = typeof(MAVLinkInterface).GetField("px4LiveEvents", flags).GetValue(receiver);
                    var codec = new MavlinkParse();

                    void Show(byte system, byte severity, string key, string message = row, string speech = null,
                        Func<string> listSuffix = null)
                    {
                        var frame = codec.GenerateMAVLinkPacket20(MAVLINK_MSG_ID.EVENT,
                            new mavlink_event_t { arguments = new byte[40] }, sysid: system, compid: 1);
                        var packet = new MAVLinkMessage(frame, DateTime.UtcNow);
                        if (key != null && listSuffix == null)
                            listSuffix = () => UiText.Translate(key);
                        show.Invoke(receiver, new object[] { context, packet, (message, severity, key, listSuffix), speech });
                    }

                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                    Show(1, 3, original);
                    Show(1, 6, original);
                    Show(2, 3, original);
                    Show(1, 3, null, "[PX4 1/1] EVENT 0x01D31BB9");
                    speaker.IsReady = false;
                    Show(1, 3, original);
                    speaker.IsReady = true;
                    receiver.speechenabled = false;
                    Show(1, 3, original);
                    receiver.speechenabled = true;
                    settings["speechenable"] = "False";
                    Show(1, 3, original);
                    settings["speechenable"] = "True";

                    const string optical = "[PX4 1/1 health check] Optical flow sensor missing";
                    const string opticalSpeech = "缺少光流传感器";
                    Show(1, 3, null, optical, opticalSpeech);
                    Show(1, 6, null, optical, opticalSpeech);
                    Show(2, 3, null, optical, opticalSpeech);
                    Assert.IsNull(receiver.MessagesDisplaySuffix(receiver.MAV.cs.messages, receiver.MAV.cs.messages.Last()));

                    const string settingsFailure = "[PX4 1/1] Error loading settings";
                    Show(1, 2, null, settingsFailure, listSuffix: () => UiText.Translate("Error loading settings"));
                    var rows = receiver.MAV.cs.messages;
                    Assert.AreEqual(settingsFailure, rows.Last().message);
                    Assert.AreEqual("加载设置失败", receiver.MessagesDisplaySuffix(rows, rows.Last()));

                    foreach (var culture in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                        Show(1, 3, original);
                        Show(1, 3, null, optical, opticalSpeech);
                    }

                    CollectionAssert.AreEqual(
                        new[] { "导航错误：没有有效的本地位置估计", opticalSpeech, original, original }, speaker.Accepted);
                    Assert.AreEqual(row, receiver.MAV.cs.messages.First().message);
                    Assert.AreEqual((byte)3, receiver.MAV.cs.messages.First().severity);
                    Assert.IsTrue(string.IsNullOrEmpty(receiver.MAV.cs.messageHigh));
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                CultureInfo.CurrentUICulture = previousCulture;
                Settings.config = previousConfig;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void ActiveTerminationCheckIsListOnlyWithExactModernCatalogAndCriticalText()
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var assembly = typeof(MAVLinkInterface).Assembly;
            var catalogType = assembly.GetType("MissionPlanner.Px4EventCatalog", true);
            var constructor = catalogType.GetConstructor(members, null, new[] { typeof(uint), typeof(uint) }, null);
            var entries = catalogType.GetField("events", members);
            var describe = assembly.GetType("MissionPlanner.Px4EventPlayback", true).GetMethod("Describe", members);
            var translate = assembly.GetType("MissionPlanner.Px4EventSpeech", true).GetMethod("Translate", members);
            const uint id = 0x01c2a00au;
            const string name = "check_system_flight_term_active";
            const string text = "Flight termination active";
            var item = new mavlink_event_t { id = id, log_levels = 0x32, arguments = new byte[40] };
            var frame = new MavlinkParse().GenerateMAVLinkPacket20(MAVLINK_MSG_ID.EVENT, item, sysid: 1, compid: 1);
            var packet = new MAVLinkMessage(frame, DateTime.UtcNow);
            var originalCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                var catalog = MakeCatalog(0x6b2c37c2u, 0xe43faa0bu);
                var row = Describe(catalog, item);
                Assert.AreEqual("[PX4 1/1 arming check] " + text, row.message);
                Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, row.severity);
                Assert.IsNull(row.speechKey);
                Assert.AreEqual("飞行终止功能已激活", row.suffix?.Invoke());
                Assert.IsNull(translate.Invoke(null, new object[] { (0x011100ffu, "00-00-00-C4-D1-2A-F1-D6"), catalog, item }));
                Assert.AreEqual("飞行终止功能已激活", Describe(MakeCatalog(0x21903a56u, 0x463de98bu), item).suffix?.Invoke());
                Assert.IsNull(Describe(MakeCatalog(0x6b2c37c2u, 0x463de98bu), item).suffix);
                Assert.AreEqual("飞行终止功能已激活", Describe(MakeCatalog(0xea2ce734u, 0x06740718u), item).suffix?.Invoke());
                Assert.IsNull(Describe(MakeCatalog(0xea2ce734u, 0x463de98bu), item).suffix);
                Assert.IsNull(Describe(MakeCatalog(0x6b2c37c2u, 0xe43faa0bu, group: "health"), item).suffix);
                Assert.IsNull(Describe(MakeCatalog(0x6b2c37c2u, 0xe43faa0bu, key: name + "_other"), item).suffix);
                Assert.IsNull(Describe(MakeCatalog(0x6b2c37c2u, 0xe43faa0bu, body: text + "!"), item).suffix);
                var wrongLevel = item;
                wrongLevel.log_levels = (byte)MAV_SEVERITY.ERROR;
                Assert.IsNull(Describe(catalog, wrongLevel).suffix);
                foreach (var language in new[] { "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    Assert.IsNull(row.suffix());
                }
            }
            finally { CultureInfo.CurrentUICulture = originalCulture; }

            object MakeCatalog(uint general, uint type4, string group = "arming_check", string key = name, string body = text)
            {
                var catalog = constructor.Invoke(new object[] { general, type4 });
                ((System.Collections.IDictionary)entries.GetValue(catalog))[id] =
                    (group, key, body, (Newtonsoft.Json.Linq.JArray)null, "px4");
                return catalog;
            }

            (string message, byte severity, string speechKey, Func<string> suffix) Describe(object catalog, mavlink_event_t value) =>
                ((string, byte, string, Func<string>))describe.Invoke(null, new object[] { packet, value, 255u, true, catalog });
        }

        [TestMethod]
        [DoNotParallelize]
        public void ElectricalLiveEventSpeechHasItsOwnExactCatalogAdmission()
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var assembly = typeof(MAVLinkInterface).Assembly;
            var catalogType = assembly.GetType("MissionPlanner.Px4EventCatalog", throwOnError: true);
            var translate = assembly.GetType("MissionPlanner.Px4EventSpeech", throwOnError: true)
                .GetMethod("Translate", members);
            var constructor = catalogType.GetConstructor(members, null, new[] { typeof(uint), typeof(uint) }, null);
            var entries = catalogType.GetField("events", members);
            const string hash117 = "00-00-00-C4-D1-2A-F1-D6";
            const string hash118 = "00-00-00-D6-F1-DD-5A-93";
            var firmware117 = (0x011100ffu, hash117);
            var firmware118 = (0x011200ffu, hash118);
            var reviews = new[]
            {
                (0x016a3dd7u, "health", "check_power_oc_hipower",
                    "Overcurrent detected for the hipower 5V supply", "高功率 5 V 供电过流"),
                (0x0156f62bu, "health", "check_power_oc_periph",
                    "Overcurrent detected for the peripheral 5V supply", "外设 5 V 供电过流"),
                (0x0122016au, "arming_check", "check_battery_rem_flight_time_low",
                    "Remaining flight time low", "剩余续航时间不足"),
            };
            var originalCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                foreach (var (id, group, name, english, chinese) in reviews)
                {
                    var entry = (group, name, english, (Newtonsoft.Json.Linq.JArray)null, "px4");
                    var catalog = MakeCatalog(0x6b2c37c2u, 0xe43faa0bu, id, entry);
                    Assert.AreEqual(chinese, Spoken(firmware117, catalog, id));
                    Assert.IsNull(Spoken(firmware117, catalog, id, MAV_SEVERITY.WARNING));
                    Assert.IsNull(Spoken(firmware118, catalog, id));
                    Assert.IsNull(Spoken((0x011100ffu, hash118), catalog, id));

                    var revised = (group, name, english + "!", (Newtonsoft.Json.Linq.JArray)null, "px4");
                    Assert.IsNull(Spoken(firmware117, MakeCatalog(0x6b2c37c2u, 0xe43faa0bu, id, revised), id));

                    var board117 = MakeCatalog(0x019d69ccu, 0xcd537f73u, id, entry);
                    var board118 = MakeCatalog(0xcc79d07fu, 0x57ff2b20u, id, entry);
                    Assert.AreEqual(chinese, Spoken(firmware117, board117, id));
                    Assert.AreEqual(chinese, Spoken(firmware118, board118, id));
                    Assert.IsNull(Spoken(firmware117, board118, id));

                    var mismatchedPair = MakeCatalog(0x019d69ccu, 0xe43faa0bu, id, entry);
                    var absentOnBoard = MakeCatalog(0x1ab401c9u, 0x133da601u, id, entry);
                    Assert.IsNull(Spoken(firmware117, mismatchedPair, id));
                    Assert.IsNull(Spoken(firmware117, absentOnBoard, id));
                }

                var displayOnly = constructor.Invoke(new object[] { 0x21903a56u, 0x463de98bu });
                var displayEntries = (System.Collections.IDictionary)entries.GetValue(displayOnly);
                displayEntries[0x0192cfcfu] = ("default", "check_power_oc_report",
                    "5V overcurrent detected, landing advised", (Newtonsoft.Json.Linq.JArray)null, "px4");
                Assert.IsNull(Spoken(firmware118, displayOnly, 0x0192cfcf));
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }

            object MakeCatalog(uint general, uint type4, uint id,
                (string, string, string, Newtonsoft.Json.Linq.JArray, string) entry)
            {
                var catalog = constructor.Invoke(new object[] { general, type4 });
                ((System.Collections.IDictionary)entries.GetValue(catalog))[id] = entry;
                return catalog;
            }

            string Spoken((uint, string) firmware, object catalog, uint id, MAV_SEVERITY severity = MAV_SEVERITY.ERROR) =>
                (string)translate.Invoke(null, new object[] { firmware, catalog, new mavlink_event_t
                {
                    id = id, log_levels = (byte)severity, arguments = new byte[40],
                } });
        }

        [TestMethod]
        [DoNotParallelize]
        public void EarlierHealthSpeechUsesOriginalLevelAndExactCatalogIdentity()
        {
            const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var assembly = typeof(MAVLinkInterface).Assembly;
            var catalogType = assembly.GetType("MissionPlanner.Px4EventCatalog", throwOnError: true);
            var translate = assembly.GetType("MissionPlanner.Px4EventSpeech", throwOnError: true)
                .GetMethod("Translate", members);
            var constructor = catalogType.GetConstructor(members, null, new[] { typeof(uint), typeof(uint) }, null);
            var entries = catalogType.GetField("events", members);
            var firmware115 = (0x010f00ffu, "00-00-00-78-B6-63-E7-30");
            var firmware116 = (0x011000ffu, "00-00-00-57-91-53-A3-6E");
            var firmware1162 = (0x011002ffu, "00-00-00-FC-5F-45-F0-54");
            var actual115 = constructor.Invoke(new object[] { 0x816bd4d0u, 0xf3e97021u });
            var actual116 = constructor.Invoke(new object[] { 0xea2ce734u, 0x06740718u });
            var wrongPair = constructor.Invoke(new object[] { 0xea2ce734u, 0xf3e97021u });
            var originalCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                var definitions = new[]
                {
                    (0x0122016au, "arming_check", "check_battery_rem_flight_time_low",
                        "Remaining flight time low", "剩余续航时间不足", true),
                    (0x016a3dd7u, "health", "check_power_oc_hipower",
                        "Overcurrent detected for the hipower 5V supply", "高功率 5 V 供电过流", false),
                    (0x0156f62bu, "health", "check_power_oc_periph",
                        "Overcurrent detected for the peripheral 5V supply", "外设 5 V 供电过流", false),
                    (0x01a9c4acu, "health", "check_optical_flow_sensor_invalid",
                        "No valid data from optical flow sensor", "光流传感器无有效数据", false),
                    (0x01862ac0u, "health", "check_optical_sensor_missing",
                        "Optical flow sensor missing", "缺少光流传感器", false),
                };
                foreach (var (id, group, name, english, chinese, available115) in definitions)
                {
                    var expectedEntry = (group, name, english, (Newtonsoft.Json.Linq.JArray)null, "px4");
                    foreach (var catalog in new[] { actual115, actual116, wrongPair })
                        ((System.Collections.IDictionary)entries.GetValue(catalog))[id] = expectedEntry;

                    Assert.AreEqual(available115 ? chinese : null, Spoken(firmware115, actual115, id));
                    Assert.AreEqual(chinese, Spoken(firmware116, actual116, id));
                    Assert.AreEqual(chinese, Spoken(firmware1162, actual116, id));
                    Assert.IsNull(Spoken(firmware115, actual116, id));
                    Assert.IsNull(Spoken(firmware116, wrongPair, id));
                    Assert.IsNull(Spoken((firmware116.Item1, firmware1162.Item2), actual116, id));
                    Assert.IsNull(Spoken(firmware116, actual116, id, MAV_SEVERITY.WARNING));

                    ((System.Collections.IDictionary)entries.GetValue(actual116))[id] =
                        (group, name, english + "!", (Newtonsoft.Json.Linq.JArray)null, "px4");
                    Assert.IsNull(Spoken(firmware116, actual116, id));
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }

            string Spoken((uint, string) firmware, object catalog, uint id, MAV_SEVERITY severity = MAV_SEVERITY.ERROR) =>
                (string)translate.Invoke(null, new object[] { firmware, catalog, new mavlink_event_t
                {
                    id = id, log_levels = (byte)severity, arguments = new byte[40],
                } });
        }

        [TestMethod]
        [DoNotParallelize]
        public void WindLiveEventSpeechPreservesWarningAndDecodedSpeedWithExactFirmware()
        {
            const uint highWind = 0x015761f0;
            const uint general = 0x163206c6;
            const uint type4 = 0xf3e97021;
            const string expected = "检测到强风（12.5 m/s），建议着陆";
            const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var assembly = typeof(MAVLinkInterface).Assembly;
            var catalogType = assembly.GetType("MissionPlanner.Px4EventCatalog", throwOnError: true);
            var translate = assembly.GetType("MissionPlanner.Px4EventSpeech", throwOnError: true)
                .GetMethod("Translate", members);
            var constructor = catalogType.GetConstructor(members, null, new[] { typeof(uint), typeof(uint) }, null);
            var entries = catalogType.GetField("events", members);
            var origin = (0x010f00ffu, "00-00-00-78-B6-63-E7-30");
            var originalCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                Assert.AreEqual(expected, Spoken(origin, general, type4, MAV_SEVERITY.WARNING, 12.5f));
                Assert.IsNull(Spoken(origin, general, type4, MAV_SEVERITY.ERROR, 12.5f));
                Assert.IsNull(Spoken(origin, general, type4, MAV_SEVERITY.INFO, 12.5f));
                Assert.IsNull(Spoken(origin, general, type4, MAV_SEVERITY.WARNING, -12.5f));
                Assert.IsNull(Spoken(origin, general, type4, MAV_SEVERITY.WARNING, float.NaN));
                Assert.IsNull(Spoken(origin, general, type4 ^ 1, MAV_SEVERITY.WARNING, 12.5f));
                Assert.IsNull(Spoken((0x011002ffu, "00-00-00-FC-5F-45-F0-54"),
                    general, type4, MAV_SEVERITY.WARNING, 12.5f));
                Assert.IsNull(Spoken((origin.Item1, "00-00-00-FC-5F-45-F0-54"),
                    general, type4, MAV_SEVERITY.WARNING, 12.5f));
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }

            string Spoken((uint, string) build, uint manifest, uint catalogCrc, MAV_SEVERITY severity, float speed)
            {
                var catalog = constructor.Invoke(new object[] { manifest, catalogCrc });
                var catalogEntries = (System.Collections.IDictionary)entries.GetValue(catalog);
                catalogEntries[highWind] = ("default", "check_high_wind_warning",
                    "High wind speed detected ({1:.1m/s}), landing advised",
                    new Newtonsoft.Json.Linq.JArray(new Newtonsoft.Json.Linq.JObject { ["type"] = "float" }), "px4");
                var arguments = new byte[40];
                BitConverter.GetBytes(speed).CopyTo(arguments, 0);
                return (string)translate.Invoke(null, new object[] { build, catalog, new mavlink_event_t
                {
                    id = highWind, log_levels = (byte)severity, arguments = arguments,
                } });
            }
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
