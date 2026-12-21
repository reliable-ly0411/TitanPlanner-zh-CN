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
        private static readonly (uint Version, ulong Hash)[] ModernPx4SpeechBuilds =
        {
            (0x010e00ffu, 0xb8c541dd72000000UL), (0x010e01ffu, 0xbeb834af2b000000UL),
            (0x010e02ffu, 0x9687324778000000UL), (0x010e03ffu, 0x1dacb4cdef000000UL),
            (0x010e04ffu, 0x1555f2bd22000000UL), (0x010f00ffu, 0x30e763b678000000UL),
            (0x010f01ffu, 0x93eef0c787000000UL), (0x010f02ffu, 0x4817c0618a000000UL),
            (0x010f03ffu, 0x8017135965000000UL), (0x010f04ffu, 0x99c40407ff000000UL),
            (0x011000ffu, 0x6ea3539157000000UL), (0x011001ffu, 0x94cb201279000000UL),
            (0x011001c0u, 0x94cb201279000000UL), (0x011002ffu, 0x54f0455ffc000000UL),
            (0x011100ffu, 0xd6f12ad1c4000000UL), (0x011200ffu, 0x935addf1d6000000UL),
        };

        [TestMethod]
        public void Px4RecordedFixedWingUsesOnlyCompleteDiagnostics()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x01060500,
                    hash: BitConverter.GetBytes(0xd68016a077b34d7dUL), vendor: 9900, product: 18, board: 18);
                replay.Status("Planned mission fails check. Please upload again.", critical, 0);
                replay.Status("Mission rejected: adjust landing approach.", critical, 0);
                replay.Status("Executing mission.", MAV_SEVERITY.INFO, 0);
                replay.Status("Move down -1.2m or move further away by 10.0m.", critical, 0);
                replay.Status("Move down -1.2m or move further away by 10.0m", critical, 0);
                replay.Status("Move down -1.2m or move further away by 10.0m.", MAV_SEVERITY.INFO, 0);
                Assert.AreEqual("规划的航线未通过检查，请重新上传。", replay.Suffix(0));
                Assert.AreEqual("任务被拒绝：请调整着陆进近。", replay.Suffix(1));
                Assert.AreEqual("正在执行任务", replay.Suffix(2));
                Assert.AreEqual("向下移动 -1.2m，或将距离再增加 10.0m。", replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                Assert.IsNull(replay.Suffix(5));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010900c0,
                    hash: BitConverter.GetBytes(0xfa319ece8e000000UL), vendor: 9900, product: 17, board: 17);
                replay.Status("First waypoint too far away: 1227 meters, 900 max", critical, 0);
                replay.Status("Mission rejected: adjust landing approach.", critical, 0);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        public void Px4VoxlReplayKeepsSeverityTabsAndCalibrationValues()
        {
            const ulong hash = 0x8ec5981737020069UL;
            const uint version = 0x010e0000;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string preflight = "Preflight Fail: Kill switch engaged";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: version, hash: BitConverter.GetBytes(hash),
                    vendor: 0, product: 0, board: 1);
                replay.Status(preflight, critical, 0);
                replay.Status(preflight, info, 0);
                replay.Status("Takeoff detected\t", info, 0);
                replay.Status("Takeoff detected", info, 0);
                replay.Status("[cal] pending: back left right", info, 0);
                replay.Status("[cal] pending: back back", info, 0);
                replay.Status("[cal] up side result: [0.202 0.356 9.828]", info, 0);
                replay.Status("[cal] up side result: [0.202 0.356 9.828", info, 0);
                replay.Status("[cal] progress <102>", info, 0);
                StringAssert.Contains(replay.Suffix(0), "紧急停止");
                StringAssert.Contains(replay.Suffix(2), "起飞");
                StringAssert.Contains(replay.Suffix(4), "后、左、右");
                StringAssert.Contains(replay.Suffix(6), "0.202 0.356 9.828");
                StringAssert.Contains(replay.Suffix(8), "102");
                foreach (int i in new[] { 1, 3, 5, 7 }) Assert.IsNull(replay.Suffix(i));
            }
            foreach (var wrong in new (uint Version, ulong Hash, ushort Board)[]
            {
                (0x010e00ff, hash, 1), (version, hash + 1, 1), (version, hash, 0)
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: wrong.Version, hash: BitConverter.GetBytes(wrong.Hash),
                        vendor: 0, product: 0, board: wrong.Board);
                    replay.Status(preflight, critical, 0);
                    Assert.IsNull(replay.Suffix(0));
                }
            }
        }

        [TestMethod]
        public void Px4UnmappedPlaneReplayRequiresTheRecordedBoardAndCompleteText()
        {
            const ulong hash = 0x76c6be19ac04cbe7UL;
            const uint version = 0xb40100ff;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: BitConverter.GetBytes(hash),
                    vendor: 9900, product: 18, board: 18);
                replay.Status("Launch detection running", critical, 0);
                replay.Status("Launch detection running", info, 0);
                replay.Status("[cal] progress <100>", info, 0);
                replay.Status("[cal] progress <101>", info, 0);
                replay.Status("[cal] Create air pressure! (got -5, wanted: 50 Pa", info, 0);
                replay.Status("MANUAL CONTROL LOST (at t=1958811ms)", critical, 0);
                replay.Status("MANUAL CONTROL LOST (at t=01958811ms)", critical, 0);
                replay.Status("Mag #0 fail:  TIMEOUT!", MAV_SEVERITY.EMERGENCY, 0);
                Assert.AreEqual("起飞检测正在运行", replay.Suffix(0));
                StringAssert.Contains(replay.Suffix(2), "100");
                StringAssert.Contains(replay.Suffix(5), "1958811");
                StringAssert.Contains(replay.Suffix(7), "超时");
                foreach (int i in new[] { 1, 3, 4, 6 }) Assert.IsNull(replay.Suffix(i));
                replay.Status("Launch detection running", critical, 0, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, sendVersion: false);
                Assert.IsNull(replay.Suffix(0));
            }
            foreach (var wrong in new (uint Version, ulong Hash, ushort Board)[]
            {
                (0x010800ff, hash, 18), (version, hash + 1, 18), (version, hash, 17)
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: wrong.Version,
                        hash: BitConverter.GetBytes(wrong.Hash), vendor: 9900, product: 18, board: wrong.Board);
                    replay.Status("Launch detection running", critical, 0);
                    Assert.IsNull(replay.Suffix(0));
                }
            }
        }

        [TestMethod]
        public void Px4RecordedBuildsRequireExactIdentityAndWireForm()
        {
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const string alert = "Data link lost";
            const ulong rc = 0xfa319ece8e000000UL;
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010900c0, hash: BitConverter.GetBytes(rc),
                    vendor: 9900, product: 17, board: 17);
                replay.Status(alert, critical, 0);
                replay.Status("Manual control regained after 2496ms", info, 0);
                replay.Status(alert, info, 0);
                replay.Status("Data link lost\t", critical, 0);
                replay.Status("Manual control regained after 02496ms", info, 0);
                replay.CompleteStatusText("Manual control regained after 18446744073709551616ms", info, 8);
                replay.Status("[logger] file: /fs/microsd/log/2019-05-20/18_18_2", info, 0);
                replay.Status("ARMING DENIED: Press safety switch first", critical, 0);
                Assert.AreEqual("数据链路已断开", replay.Suffix(0));
                Assert.AreEqual("手动控制信号已恢复，中断 2496 ms", replay.Suffix(1));
                for (int i = 2; i <= 6; i++) Assert.IsNull(replay.Suffix(i), "row " + i);
                Assert.AreEqual("解锁被拒绝：尚未按下安全开关", replay.Suffix(7));
                var row = replay.Receiver.MAVlist[1, 1].cs.messages[0];
                Assert.AreEqual(alert, row.message);
                Assert.AreEqual((byte)critical, row.severity);
                replay.Status(alert, critical, 0, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, sendVersion: false);
                Assert.IsNull(replay.Suffix(0));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x01060500,
                    hash: BitConverter.GetBytes(0xd68016a077b34d7dUL), vendor: 9900, product: 18, board: 18);
                replay.Status("PREFLIGHT FAIL: NO MAG SENSOR #0", critical, 0);
                replay.Status("PREFLIGHT FAIL: NO MAG SENSOR #1", critical, 0);
                replay.Status("MANUAL KILL SWITCH OFF", emergency, 0);
                Assert.AreEqual("预检失败：缺少罗盘传感器 0", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, version: 0x01060500,
                    hash: BitConverter.GetBytes(0x0a58bd309c5c1c59UL), vendor: 9900, product: 17, board: 17);
                replay.Status("MANUAL KILL SWITCH OFF", emergency, 0);
                replay.Status("Failsafe enabled: no local position", critical, 0);
                replay.Status("NOT ARMING: Preflight checks failed", critical, 0);
                replay.Status("Launch detection running", critical, 0);
                Assert.AreEqual("手动紧急停止开关已关闭", replay.Suffix(0));
                Assert.AreEqual("失效保护已启用：无本地位置信息", replay.Suffix(1));
                Assert.AreEqual("解锁被拒绝：预检未通过", replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
            }
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010c0300, hash: BitConverter.GetBytes(0x2e8918da66000000UL),
                    vendor: 12643, product: 76, board: 76);
                replay.Status("Kill-switch engaged", critical, 1);
                replay.Status("[logger] /fs/microsd/log/2023-06-01/01_02_03.ulg", info, 2);
                replay.Status("[logger] /tmp/other.ulg", info, 3);
                replay.Status("Kill-switch engaged\t", critical, 4);
                Assert.AreEqual("紧急停止开关已开启", replay.Suffix(0));
                Assert.AreEqual("[logger] 日志文件：/fs/microsd/log/2023-06-01/01_02_03.ulg", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
            }
        }

        [TestMethod]
        public void Px4RecordedReplayRejectsOtherBuildsAndBoards()
        {
            const ulong rc = 0xfa319ece8e000000UL;
            foreach (var wrong in new (uint Version, ulong Hash, ushort Vendor, ushort Product, uint Board)[]
            {
                (0x010900ff, rc, 9900, 17, 17), (0x010900c0, rc ^ 1UL, 9900, 17, 17),
                (0x010900c0, rc, 9901, 17, 17), (0x010900c0, rc, 9900, 17, 18),
                (0x010900c0, rc, 9900, 18, 17), (0x010900c0, rc, 9900, 18, 18)
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: wrong.Version,
                        hash: BitConverter.GetBytes(wrong.Hash), vendor: wrong.Vendor,
                        product: wrong.Product, board: wrong.Board);
                    replay.Status("Data link lost", MAV_SEVERITY.CRITICAL, 0);
                    Assert.IsNull(replay.Suffix(0), wrong.ToString());
                }
            }
        }

        [TestMethod]
        public void Px4ModuleDiagnosticsRequireMatchingReleaseVehicleAndSeverity()
        {
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string start = "Autotune started";
            const string timeout = "Autotune axis timeout, skipping to next axis";
            const string traffic = "Preflight Fail: Traffic avoidance system missing";
            foreach (var build in ModernPx4SpeechBuilds)
            {
                if ((build.Version & 0xff) != 0xff) continue;
                bool latest = build.Version == 0x011200ff;
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: build.Version, hash: BitConverter.GetBytes(build.Hash));
                    replay.Status(start, info, 0);
                    replay.Status("Autotune finished successfully", info, 0);
                    replay.Status("Autotune returned to idle", info, 0);
                    replay.Status("Autotune aborted before finishing", critical, 0);
                    replay.Status(timeout, critical, 0);
                    replay.Status(traffic, critical, 0);
                    Assert.AreEqual("自动调参已开始", replay.Suffix(0));
                    Assert.AreEqual("自动调参成功完成", replay.Suffix(1));
                    Assert.AreEqual("自动调参已返回空闲状态", replay.Suffix(2));
                    Assert.AreEqual("自动调参未完成，已中止", replay.Suffix(3));
                    Assert.AreEqual(latest ? "自动调参时当前轴超时，跳至下一轴" : null, replay.Suffix(4));
                    Assert.AreEqual(latest ? "预检失败：缺少空中交通避让系统" : null, replay.Suffix(5));
                }
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.VTOL_TILTROTOR);
                replay.Status(start, info, 0);
                replay.Status(start, critical, 0);
                replay.Status(start + " ", info, 0);
                replay.Status(start, info, 0, component: 42);
                Assert.AreEqual("自动调参已开始", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(0, component: 42));
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                Assert.IsNull(replay.Suffix(0));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x011200ff, hash: BitConverter.GetBytes(0x935addf1d6000000UL));
                replay.Status(start, info, 0);
                replay.Status(traffic, critical, 0);
                Assert.IsNull(replay.Suffix(0));
                Assert.AreEqual("预检失败：缺少空中交通避让系统", replay.Suffix(1));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, hash: new byte[8]);
                replay.Status(start, info, 0);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4ReportedDiagnosticsPreserveExactLegacyFields()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string range = "Maximum distance from home reached (123.45678)\t";
            const string rally = "No rally point configured\t";
            foreach (var build in ModernPx4SpeechBuilds)
            {
                if (build.Version > 0x010e04ff) break;
                using (var replay = new Replay())
                {
                    replay.Prove(version: build.Version, hash: BitConverter.GetBytes(build.Hash));
                    ushort id = 1;
                    void Expect(string raw, string zh, MAV_SEVERITY severity = critical)
                    {
                        replay.CompleteStatusText(raw, severity, id++);
                        var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                        var last = rows[rows.Count - 1];
                        Assert.AreEqual(raw, last.message);
                        Assert.AreEqual((byte)severity, last.severity);
                        Assert.AreEqual(zh, replay.Suffix(rows.Count - 1), raw);
                    }
                    Expect("TRAFFIC UPDATE: 012345abcd is no longer in conflict!", "空中交通更新：与 012345abcd 的冲突已解除");
                    Expect("Warning TRAFFIC ABC123! dst 120, hdg 91\t", "空中交通警告：ABC123！距离 120 米，方位 91 度");
                    Expect("TRAFFIC: ABC123 Returning home! dst 120, hdg 91\t", "空中交通警告：ABC123！正在返航。距离 120 米，方位 91 度");
                    Expect("TRAFFIC: ABC123 Landing! dst 120, hdg  91\t", "空中交通警告：ABC123！正在降落。距离 120 米，方位 91 度");
                    // The original list route only marks assembled lines longer than 50 characters.
                    Expect("TRAFFIC: ABC123 Holding position! dst 120, hdg 91\t", null);
                    Expect("TRAFFIC: ABC1234 Holding position! dst 120, hdg 91\t", "空中交通警告：ABC1234！正在保持位置。距离 120 米，方位 91 度");
                    Expect("TRAFFIC: ABC123 Landing! dst 120, hdg 91\t", null);
                    Expect("Transition denied: Init to Standby\t", "解锁状态切换被拒绝：从 Init 到 Standby");
                    Expect("Transition denied: Unknown to Standby\t", null);
                    Expect("Warning: Waypoint 12 below home\t", "警告：航点 12 低于起飞点");
                    Expect(range, "已达到距起飞点的最大距离（123.45678）");
                    Expect(range.TrimEnd(), null);
                    Expect(range.Replace("45678", "4567"), null);
                    Expect("Maximum altitude above home reached (12.00000)\t", "已达到相对起飞点的最大高度（12.00000）");
                    Expect("Mission item index out of bound, index: 15, max: 10.\t", "任务项索引越界，当前索引为 15，最大值为 10");
                    Expect("MissionReverse: Got a non-position mission item, ignoring it\t", "反向执行任务：收到不含位置的任务项，已忽略");
                    Expect("DO JUMP repetitions completed.\t", "DO JUMP 的重复执行已完成", info);
                    Expect("DO JUMP is cycling, giving up.\t", "DO JUMP 出现循环，已停止尝试");
                    Expect("Could not read mission.\t", "无法读取任务");
                    Expect(rally, null, MAV_SEVERITY.WARNING);
                }
            }
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011200ff, hash: BitConverter.GetBytes(0x935addf1d6000000UL));
                replay.Status(rally, MAV_SEVERITY.WARNING, 0);
                replay.Status("Geofence load failed, fence is not active\t", critical, 0);
                replay.Status(range, critical, 0);
                replay.Status(rally, critical, 0);
                Assert.AreEqual("未配置备降点", replay.Suffix(0));
                Assert.AreEqual("地理围栏加载失败，围栏未激活", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
            }
        }

        [TestMethod]
        public void Px4ObservationAndHeightRequireExactWireTypesAndCompleteText()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string frame = "target relative: coordinate frame 4 unsupported.\t";
            const string type = "target relative: type 255 unsupported.\t";
            const string other = "target relative: coordinate frame 3 unsupported when the q_sensor is not filled.\t";
            const string height = "Takeoff to 12.3 meters above home\t";
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011200ff, hash: BitConverter.GetBytes(0x935addf1d6000000UL));
                replay.Status(frame, critical, 0);
                replay.Status(type, critical, 0);
                replay.CompleteStatusText(other, critical, 1);
                replay.Status(frame.Replace("4 ", "3 "), critical, 0);
                replay.Status(type.Replace("255", "256"), critical, 0);
                replay.Status(type.Replace("255", "2"), critical, 0);
                replay.CompleteStatusText(other.Replace("3 ", "1 "), critical, 2);
                replay.Status(height, MAV_SEVERITY.INFO, 0);
                Assert.AreEqual("相对观测：不支持坐标系 4", replay.Suffix(0));
                Assert.AreEqual("相对观测：不支持类型 255", replay.Suffix(1));
                Assert.AreEqual("相对观测：未填写 q_sensor 时不支持坐标系 3", replay.Suffix(2));
                for (int i = 3; i < 8; i++) Assert.IsNull(replay.Suffix(i));
            }
            foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: 0x010e00ff, hash: BitConverter.GetBytes(0xb8c541dd72000000UL));
                replay.Status(height, MAV_SEVERITY.INFO, 0);
                replay.Status(frame, critical, 0);
                Assert.AreEqual(vehicle == MAV_TYPE.QUADROTOR ? "起飞至高于起飞点 12.3 米的位置" : null, replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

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

        [TestMethod]
        public void ArduPilotStartupReplayRequiresSameLogPrimaryHeartbeatAndPinnedVersion()
        {
            const string raw = "Barometer 2 calibration complete";
            foreach (var hash in new[] { "87818d91", "87818d92" })
            using (var replay = new Replay())
            {
                replay.Prove(MAV_AUTOPILOT.ARDUPILOTMEGA, MAV_TYPE.GROUND_ROVER, sendVersion: false);
                replay.Status(raw, MAV_SEVERITY.INFO, 0);
                replay.Status(raw, MAV_SEVERITY.WARNING, 0);
                replay.Status(raw, MAV_SEVERITY.INFO, 0, component: 42);
                replay.Status("Barometer 2 calibration complet", MAV_SEVERITY.INFO, 0);
                Assert.IsNull(replay.Suffix(0));
                replay.Prove(MAV_AUTOPILOT.ARDUPILOTMEGA, MAV_TYPE.GROUND_ROVER,
                    0x04070480, Encoding.ASCII.GetBytes(hash));
                Assert.AreEqual(hash == "87818d91" ? "气压计 2 校准完成" : null, replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(2));
                replay.Status("Airspeed 1 calibration started", MAV_SEVERITY.INFO, 0);
                Assert.IsNull(replay.Suffix(3));
            }
        }

        [TestMethod]
        public void Px416RecordedCalibrationPreservesValuesAndRejectsWrongSourceOrIncompleteText()
        {
            var hash = new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e };
            const string progress = "[cal] progress <49>";
            const string high = "Preflight Fail: Airspeed too high - check airspeed calibration";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011000ff, hash: hash);
                replay.Status(progress, MAV_SEVERITY.INFO, 1);
                replay.Status(progress, MAV_SEVERITY.WARNING, 2);
                replay.Status("[cal] progress <49", MAV_SEVERITY.INFO, 3);
                replay.Status("[cal] Offset of -55 Pascal", MAV_SEVERITY.INFO, 4);
                replay.CompleteStatusText(high, MAV_SEVERITY.CRITICAL, 5);
                replay.Status("Failsafe activated", MAV_SEVERITY.CRITICAL, 6);
                replay.Status(progress, MAV_SEVERITY.INFO, 7, component: 42);
                Assert.AreEqual("[cal] 校准进度 <49>", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.AreEqual("[cal] 偏移量为 -55 Pa", replay.Suffix(3));
                Assert.AreEqual("预检失败：空速过高，请检查空速校准", replay.Suffix(4));
                Assert.IsNull(replay.Suffix(5));
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
            using (var replay = new Replay())
            {
                hash[7] ^= 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011000ff, hash: hash);
                replay.Status(progress, MAV_SEVERITY.INFO, 1);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyReplayPreservesRowsAndDefaultSpeechOrder()
        {
            const string bias = "Preflight Fail: High Accelerometer Bias";
            const string reject = "WPM: REJ. CMD: partner id mismatch";
            const string rejected = "航点管理：对端 ID 不匹配，命令被拒绝";
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                (bias, MAV_SEVERITY.CRITICAL, "预检失败：加速度计偏置过大"),
                ("[logger] /fs/microsd/log/2024-06-30/09_08_07.ulg", MAV_SEVERITY.INFO,
                    "[logger] 日志文件：/fs/microsd/log/2024-06-30/09_08_07.ulg"),
                ("Takeoff detected", MAV_SEVERITY.INFO, "检测到起飞"),
                (reject, MAV_SEVERITY.CRITICAL, rejected),
                ("Pilot took over control using sticks", MAV_SEVERITY.INFO, "飞手已通过摇杆接管控制"),
                (reject, MAV_SEVERITY.CRITICAL, rejected),
                ("RTL HOME activated", MAV_SEVERITY.INFO, "已启动返航至返航点"),
                ("RTL: landing at home position.", MAV_SEVERITY.INFO, "RTL：正在返航点着陆"),
                ("RTL: return at 75 m (63 m above destination)", MAV_SEVERITY.INFO, "RTL：在 75 m 高度返航（高于目的地 63 m）"),
                ("RTL: descend to 8 m (-4 m above destination)", MAV_SEVERITY.INFO, "RTL：下降至 8 m（高于目的地 -4 m）"),
                ("Landing detected", MAV_SEVERITY.INFO, "检测到着陆"),
                ("DISARMED by Auto disarm initiated", MAV_SEVERITY.INFO, "上锁原因：已触发自动上锁"),
            };
            var previousSettings = Settings.config;
            var previousSpeaker = MAVLinkInterface.Speech;
            var speaker = new SpeechQueue();
            try
            {
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                MAVLinkInterface.Speech = speaker;
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(sendVersion: false);
                    for (int i = 0; i < notices.Length; i++)
                    {
                        var item = notices[i];
                        replay.Status(item.Raw, item.Level, (ushort)i);
                        Assert.AreEqual(item.Chinese, replay.Suffix(i), item.Raw);
                    }
                    var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(notices.Select(n => (n.Raw, (byte)n.Level)).ToArray(),
                        rows.Select(r => (r.message, r.severity)).ToArray());
                    CollectionAssert.AreEqual(new[] { notices[0].Chinese, rejected, rejected }, speaker.Accepted);

                    replay.Status(reject, MAV_SEVERITY.WARNING, 40);
                    Assert.IsNull(replay.Suffix(notices.Length));
                    replay.Prove(version: 0x011100ff, hash: new byte[8]);
                    Assert.IsNull(replay.Suffix(0));
                    replay.Status(bias, MAV_SEVERITY.CRITICAL, 41);
                    Assert.IsNull(replay.Suffix(notices.Length + 1));
                    CollectionAssert.AreEqual(new[] { notices[0].Chinese, rejected, rejected, reject, bias }, speaker.Accepted);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyReplayRequiresTheOriginalSourceAndCompleteBody()
        {
            const string reject = "WPM: REJ. CMD: partner id mismatch";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            using (var replay = new Replay())
            {
                replay.Prove(sendVersion: false);
                replay.Status(reject, critical, 1, system: 2);
                replay.Status(reject, critical, 2, component: 42);
                Assert.IsNull(replay.Suffix(0, system: 2));
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
            using (var replay = new Replay())
            {
                replay.Prove(sendVersion: false);
                replay.Status(reject.Substring(0, reject.Length - 1), critical, 3);
                replay.Status(reject + "\0X", critical, 4);
                replay.Status("RTL: return at 75 m (63 m above destination", MAV_SEVERITY.INFO, 5);
                replay.Status("[logger] /tmp/unverified.ulg", MAV_SEVERITY.INFO, 6);
                for (int i = 0; i < 4; i++)
                    Assert.IsNull(replay.Suffix(i));

                replay.Status(reject, critical, 7);
                Assert.IsNotNull(replay.Suffix(4));
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, sendVersion: false);
                Assert.IsNull(replay.Suffix(4));
                replay.Status(reject, critical, 8);
                Assert.IsNull(replay.Suffix(5));
            }
            using (var replay = new Replay())
            {
                replay.Prove(MAV_AUTOPILOT.ARDUPILOTMEGA, sendVersion: false);
                replay.Status(reject, critical, 1);
                Assert.IsNull(replay.Suffix(0));
            }
            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status(reject, critical, 1);
                Assert.IsNull(replay.Suffix(0)); // A known release keeps its own wire spelling.
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyReplayUsesReviewedDiagnosticsAndLinkNumbers()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("data link #0 lost", info, "数据链路 #0 已断开"),
                ("ALL DATA LINKS LOST", critical, "所有数据链路均已断开"),
                ("data link #3 regained", info, "数据链路 #3 已恢复"),
                ("ALL DATA LINKS LOST", critical, "所有数据链路均已断开"),
                ("data link #1 regained", info, "数据链路 #1 已恢复"),
                ("data link #2 lost", info, "数据链路 #2 已断开"),
                ("GPS fix lost", critical, "GPS 定位已丢失"),
                ("GPS fix regained", critical, "GPS 定位已恢复"),
                ("PREFLIGHT FAIL: CHECK AIRSPEED CAL OR PITOT", critical, "预检失败：请检查空速校准或皮托管"),
                ("Preflight Fail: check Airspeed Cal or Pitot", critical, "预检失败：请检查空速校准或皮托管"),
                ("Not enough bandwidth to enable log streaming", critical, "带宽不足，无法启用日志流"),
                ("Launch detection running", critical, "起飞检测正在运行"),
                ("Landing, flaring", info, "正在着陆，进入拉平阶段"),
                ("NOT ARMING: Switch to a manual mode first.", critical, "拒绝解锁！请先切换到手动模式"),
                ("Planned mission fails check. Please upload again.", critical, "规划的航线未通过检查，请重新上传。"),
                ("Executing mission.", info, "正在执行任务"),
                ("ARMED by arm/disarm component command", info, "解锁原因：组件解锁或上锁命令"),
                ("DISARMED by arm/disarm component command", info, "上锁原因：组件解锁或上锁命令"),
                ("Failsafe mode enabled", info, "失效保护模式已启用"),
                ("Failsafe mode disabled", info, "失效保护模式已停用"),
                ("LOW BATTERY, RETURN TO LAND ADVISED", critical, "电池电量低，建议返航降落"),
                ("CRITICAL BATTERY, RETURN TO LAUNCH ADVISED!", MAV_SEVERITY.EMERGENCY, "电池达到临界电量，建议返航！"),
                ("DANGEROUS BATTERY LEVEL, LANDING ADVISED!", MAV_SEVERITY.EMERGENCY, "电池电量极低，建议降落！"),
                ("Preflight Fail: High Gyro Bias", critical, "预检失败：陀螺仪偏置过大"),
                ("Preflight Fail: Battery unhealthy", critical, "预检失败：电池状态异常"),
                ("Preflight Fail: ESC telemetry missing", critical, "预检失败：缺少电调遥测"),
                ("Preflight Fail: GPS PDOP too high", critical, "预检失败：GPS PDOP 过大"),
                ("Error loading settings\t", critical, "加载设置失败"),
                ("Error saving settings\t", critical, "保存设置失败"),
                ("GNSS data fusion stopped\t", MAV_SEVERITY.WARNING, "GNSS 数据融合已停止"),
                ("GNSS data fusion started\t", info, "GNSS 数据融合已开始"),
            };
            var previousSettings = Settings.config;
            var previousSpeaker = MAVLinkInterface.Speech;
            var speaker = new SpeechQueue();
            try
            {
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                MAVLinkInterface.Speech = speaker;
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, sendVersion: false);
                    for (int i = 0; i < notices.Length; i++)
                    {
                        var n = notices[i];
                        replay.Status(n.Raw, n.Level, (ushort)i);
                        Assert.AreEqual(n.Chinese, replay.Suffix(i), n.Raw);
                    }
                    var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(notices.Select(n => (n.Raw, (byte)n.Level)).ToArray(),
                        rows.Select(r => (r.message, r.severity)).ToArray());
                    CollectionAssert.AreEqual(notices.Where(n => n.Level != info).Select(n => n.Chinese).ToArray(),
                        speaker.Accepted);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyReplayKeepsDiagnosticBoundaries()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string link = "ALL DATA LINKS LOST";
            using (var replay = new Replay())
            {
                replay.Receiver.sysidcurrent = 1;
                replay.Receiver.compidcurrent = 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, sendVersion: false);
                replay.Status("data link #4 lost", info, 1);
                replay.Status("data link #00 regained", info, 2);
                replay.Status("data link #1 lost", critical, 3);
                replay.Status("data link #3 regaine", info, 4);
                replay.Status(link, info, 5);
                replay.Status("Launch detection running", info, 6);
                replay.Status("GPS fix lost\0X", critical, 7);
                replay.Status("Error loading settings", critical, 8);
                replay.Status("DANGEROUS BATTERY LEVEL, LANDING ADVISED!", critical, 9);
                replay.Status("Preflight: GPS PDOP too high", critical, 10);
                replay.Status("Not enough bandwidth to enable log streaming...", critical, 11);
                for (int i = 0; i < 11; i++)
                    Assert.IsNull(replay.Suffix(i), i.ToString());
                replay.Status(link, critical, 12, system: 2);
                replay.Status(link, critical, 13, component: 42);
                Assert.IsNull(replay.Suffix(0, system: 2));
                Assert.IsNull(replay.Suffix(0, component: 42));
                // The selected system also mirrors other components into its primary list.
                Assert.AreEqual("42 : " + link, replay.Receiver.MAVlist[1, 1].cs.messages[11].message);
                Assert.IsNull(replay.Suffix(11));
                replay.Status(link, critical, 14);
                Assert.AreEqual("所有数据链路均已断开", replay.Suffix(12));
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                Assert.IsNull(replay.Suffix(12));
                replay.Status(link, critical, 15);
                Assert.IsNull(replay.Suffix(13));
            }
            using (var replay = new Replay())
            {
                replay.Prove(sendVersion: false);
                replay.Status("Launch detection running", critical, 1);
                replay.Status("Landing, flaring", info, 2);
                replay.Status("PREFLIGHT FAIL: CHECK AIRSPEED CAL OR PITOT", critical, 3);
                for (int i = 0; i < 3; i++)
                    Assert.IsNull(replay.Suffix(i));
                replay.Status("data link #3 lost", info, 4);
                Assert.AreEqual("数据链路 #3 已断开", replay.Suffix(3));
                replay.Prove(hash: new byte[8]);
                replay.Status("data link #3 lost", info, 5);
                Assert.IsNull(replay.Suffix(4));
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyFixedWingStatusKeepsOffsetsAndSpeech()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Mission rejected: land start required.", critical, "任务被拒绝：需要着陆起始项。"),
                ("Mission rejected: adjust landing approach.", critical, "任务被拒绝：请调整着陆进近。"),
                ("Mission rejected: need landing approach.", critical, "任务被拒绝：需要着陆进近段。"),
                ("Move down -3.9m or move further away by 27.4m.", critical, "向下移动 -3.9m，或将距离再增加 27.4m。"),
                ("Move down -30.7m or move further away by 218.5m.", critical, "向下移动 -30.7m，或将距离再增加 218.5m。"),
                ("Move down -0.7m or move further away by 5.1m.", critical, "向下移动 -0.7m，或将距离再增加 5.1m。"),
                ("Move down -1.0m or move further away by 20.0m.", critical, "向下移动 -1.0m，或将距离再增加 20.0m。"),
                ("Failsafe enabled: no global position", critical, "失效保护已启用：无全局位置"),
                ("Global position failure: fixed bank loiter", critical, "全局定位失效：以固定坡度角盘旋"),
                ("Landing, on slope", info, "正在着陆，已进入下滑道"),
                ("Landing, heading hold", info, "正在着陆，保持航向"),
                ("Landing, limiting throttle", info, "正在着陆，限制油门"),
            };
            var previousSettings = Settings.config;
            var previousSpeaker = MAVLinkInterface.Speech;
            var speaker = new SpeechQueue();
            try
            {
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                MAVLinkInterface.Speech = speaker;
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, sendVersion: false);
                    for (int i = 0; i < notices.Length; i++)
                    {
                        var item = notices[i];
                        replay.Status(item.Raw, item.Level, (ushort)i);
                        Assert.AreEqual(item.Chinese, replay.Suffix(i), item.Raw);
                    }
                    var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                    CollectionAssert.AreEqual(notices.Select(n => (n.Raw, (byte)n.Level)).ToArray(),
                        rows.Select(r => (r.message, r.severity)).ToArray());
                    CollectionAssert.AreEqual(notices.Where(n => n.Level == critical).Select(n => n.Chinese).ToArray(),
                        speaker.Accepted);
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    for (int i = 0; i < notices.Length; i++)
                        Assert.IsNull(replay.Suffix(i));
                }
            }
            finally
            {
                Settings.config = previousSettings;
                MAVLinkInterface.Speech = previousSpeaker;
            }
        }

        [TestMethod]
        public void Px4HeartbeatOnlyFixedWingStatusRejectsUnverifiedForms()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string offset = "Move down -3.9m or move further away by 27.4m.";
            const string landing = "Landing, on slope";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, sendVersion: false);
                var invalid = new[]
                {
                    "Move down -3.9m or move further away by 27.4m",
                    "Move down -3.90m or move further away by 27.4m.",
                    "Move down -3.9m or move further away by -2.0m.",
                    "Move down -3,9m or move further away by 27.4m.",
                    "Move down -03.9m or move further away by 27.4m.",
                    "Move down -3.9m or move further away by NaNm.",
                    "Move down -3.9m or move further away by 27.4m.\t",
                    "Mission rejected: need landing approach",
                    "Failsafe enabled: no global position\0X",
                };
                for (int i = 0; i < invalid.Length; i++)
                {
                    replay.Status(invalid[i], critical, (ushort)i);
                    Assert.IsNull(replay.Suffix(i), invalid[i]);
                }
                replay.Status(landing, critical, 20);
                replay.Status(offset, info, 21);
                replay.Status("[logger] file: /fs/microsd/log/2024-01-01/00_00_0", info, 22);
                for (int i = 0; i < 3; i++)
                    Assert.IsNull(replay.Suffix(invalid.Length + i));
                replay.Status(offset, critical, 23, system: 2);
                replay.Status(landing, info, 24, component: 42);
                Assert.IsNull(replay.Suffix(0, system: 2));
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
            using (var replay = new Replay())
            {
                replay.Prove(sendVersion: false);
                replay.Status(landing, info, 1);
                replay.Status(offset, critical, 2);
                replay.Status("Failsafe enabled: no global position", critical, 3);
                for (int i = 0; i < 3; i++)
                    Assert.IsNull(replay.Suffix(i));
            }
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                replay.Status(landing, info, 1);
                replay.Status(offset, critical, 2);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        private sealed class Replay : IDisposable
        {
            private readonly MemoryStream log = new MemoryStream();
            private readonly MavlinkParse codec = new MavlinkParse();
            private readonly bool mavlink1;
            private readonly CultureInfo originalCulture = CultureInfo.CurrentUICulture;
            internal readonly MAVLinkInterface Receiver;

            internal Replay(bool mavlink1 = false)
            {
                this.mavlink1 = mavlink1;
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                Receiver = new MAVLinkInterface(log);
            }

            private void Send(MAVLINK_MSG_ID id, object payload, byte system = 1, byte component = 1)
            {
                var frame = mavlink1
                    ? codec.GenerateMAVLinkPacket10(id, payload, sysid: system, compid: component)
                    : codec.GenerateMAVLinkPacket20(id, payload, sysid: system, compid: component);
                if (mavlink1)
                {
                    var info = MAVLINK_MESSAGE_INFOS.GetMessageInfo((uint)id);
                    if (frame[1] != info.minlength)
                    {
                        // The fixture encoder serializes the managed struct including v2 extension fields.
                        int payloadEnd = 1 + MAVLINK_CORE_HEADER_MAVLINK1_LEN + (int)info.minlength;
                        Array.Resize(ref frame, payloadEnd + MAVLINK_NUM_CHECKSUM_BYTES);
                        frame[1] = (byte)info.minlength;
                        ushort crc = MavlinkCRC.crc_accumulate(info.crc, MavlinkCRC.crc_calculate(frame, payloadEnd));
                        frame[payloadEnd] = (byte)crc;
                        frame[payloadEnd + 1] = (byte)(crc >> 8);
                    }
                }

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
                byte[] hash = null, byte system = 1, bool sendVersion = true,
                ushort vendor = 0, ushort product = 0, uint board = 0)
            {
                Send(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)autopilot, type = (byte)vehicle, mavlink_version = 3,
                }, system);
                if (!sendVersion) return;
                Send(MAVLINK_MSG_ID.AUTOPILOT_VERSION, new mavlink_autopilot_version_t
                {
                    flight_sw_version = version, flight_custom_version = hash ?? Px4Hash,
                    vendor_id = vendor, product_id = product, board_version = board,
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

            internal void CompleteStatusText(string raw, MAV_SEVERITY severity, ushort id,
                byte system = 1, byte component = 1)
            {
                for (int offset = 0; offset <= raw.Length; offset += 50)
                    Status(raw.Substring(offset, Math.Min(50, raw.Length - offset)), severity, id,
                        sequence: (byte)(offset / 50), system: system, component: component);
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
        public void Px4SharedHealthListUsesExactBuildsAcrossStockAircraft()
        {
            const string battery = "Battery 2 disconnected\t";
            const string power = "Preflight Fail: system power unavailable";
            const string sd = "Preflight Fail: Missing FMU SD Card";
            const string barometer = "Preflight Fail: barometer 3 missing";
            const string gnss = "Preflight: GPS PDOP too high";
            const string navigation = "Navigation failure! Land and recalibrate sensors\t";
            var vehicles = new[]
            {
                (MAV_TYPE.FIXED_WING, false), (MAV_TYPE.QUADROTOR, true),
                (MAV_TYPE.HEXAROTOR, true), (MAV_TYPE.OCTOROTOR, true), (MAV_TYPE.TRICOPTER, true),
                (MAV_TYPE.HELICOPTER, true), (MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, false), (MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, false),
                (MAV_TYPE.VTOL_TILTROTOR, false), (MAV_TYPE.VTOL_FIXEDROTOR, false),
            };

            foreach (var (version, fingerprint) in ModernPx4SpeechBuilds)
            foreach (var (vehicle, rotary) in vehicles)
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(fingerprint));
                var gnssLevel = version < 0x01100000 ? MAV_SEVERITY.CRITICAL : MAV_SEVERITY.WARNING;
                var cases = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    (battery, MAV_SEVERITY.CRITICAL, "2 号电池已断开"),
                    ("Battery 4 disconnected\t", MAV_SEVERITY.CRITICAL,
                        version < 0x01110000 ? "4 号电池已断开" : null),
                    (power, MAV_SEVERITY.CRITICAL, "预检失败：系统供电不可用"),
                    (sd, MAV_SEVERITY.CRITICAL, "预检失败：缺少 FMU 的 SD 卡"),
                    ("Preflight Fail: CPU load too high: 91.2%", MAV_SEVERITY.CRITICAL, "预检失败：CPU 负载过高（91.2%）"),
                    (barometer, MAV_SEVERITY.CRITICAL, "预检失败：缺少气压计 3"),
                    (gnss, gnssLevel, "预检提示：GPS PDOP 过大"),
                    (navigation, MAV_SEVERITY.CRITICAL,
                        rotary && version < 0x01100000 ? "导航故障，请降落并重新校准传感器" : null),
                };

                for (int i = 0; i < cases.Length; i++)
                {
                    var item = cases[i];
                    replay.CompleteStatusText(item.Raw, item.Level, (ushort)(i + 1));
                    Assert.AreEqual(item.Chinese, replay.Suffix(i), $"{version:X8}/{vehicle}: {item.Raw}");
                }

                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                CollectionAssert.AreEqual(cases.Select(item => (item.Raw, (byte)item.Level)).ToArray(),
                    rows.Select(row => (row.message, row.severity)).ToArray());

                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                Assert.IsNull(replay.Suffix(0));
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4SharedHealthListRejectsUnprovenAircraftIdentityAndIncompleteText()
        {
            const string battery = "Battery 2 disconnected\t";
            const string crashDump = "Preflight Fail: Crash dumps present on SD, vehicle needs service";
            const string unrelated = "Preflight Fail: ESC telemetry missing";
            const string airspeed = "Preflight Fail: Airspeed invalid";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            var (version, fingerprint) = ModernPx4SpeechBuilds[0];
            var hash = BitConverter.GetBytes(fingerprint);
            var wrongHash = (byte[])hash.Clone();
            wrongHash[0] = 1;
            foreach (var (vehicle, build) in new[]
            {
                (MAV_TYPE.HELICOPTER, wrongHash), (MAV_TYPE.GROUND_ROVER, hash), (MAV_TYPE.COAXIAL, hash),
            })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: version, hash: build);
                replay.Status(battery, critical, 1);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.HELICOPTER, version: version, hash: hash);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                replay.Status(crashDump.Substring(0, 50), warning, 1);
                Assert.AreEqual(0, rows.Count);
                replay.Status(crashDump.Substring(50), critical, 1, sequence: 1);
                Assert.AreEqual(1, rows.Count);
                Assert.AreEqual(crashDump, rows[0].message);
                Assert.AreEqual((byte)critical, rows[0].severity);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.HELICOPTER, version: version, hash: hash);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                replay.CompleteStatusText(crashDump, critical, 2, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.CompleteStatusText(crashDump, critical, 3);
                int completeRow = rows.Count - 1;
                Assert.AreEqual(crashDump, rows[completeRow].message);
                Assert.AreEqual("预检失败：SD 卡上有崩溃转储，飞行器需要检修", replay.Suffix(completeRow));

                replay.Status(battery.TrimEnd('\t'), critical, 4);
                replay.Status(battery, warning, 5);
                replay.Status(unrelated, critical, 6);
                replay.Status(airspeed, critical, 7);
                for (int i = completeRow + 1; i < rows.Count; i++)
                    Assert.IsNull(replay.Suffix(i));

                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: version, hash: hash);
                Assert.IsNull(replay.Suffix(completeRow));
                replay.Status(battery, critical, 8);
                Assert.IsNull(replay.Suffix(rows.Count - 1));
            }
        }

        [TestMethod]
        public void Px4FixedWingBatteryStatusUsesExistingListOnlyResources()
        {
            var notices = new[]
            {
                (Raw: "Preflight Fail: Battery unhealthy", Severity: MAV_SEVERITY.CRITICAL, Chinese: "预检失败：电池状态异常"),
                (Raw: "Low battery\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "电池电量低"),
                (Raw: "Critical battery\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "电池电量极低"),
                (Raw: "Battery 1 disconnected\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "1 号电池已断开"),
                (Raw: "Battery 2 disconnected\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "2 号电池已断开"),
                (Raw: "Battery 3 disconnected\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "3 号电池已断开"),
                (Raw: "Battery 2 missing\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "未检测到 2 号电池"),
                (Raw: "Battery 3 missing\t", Severity: MAV_SEVERITY.CRITICAL, Chinese: "未检测到 3 号电池"),
                (Raw: "Emergency battery level\t", Severity: MAV_SEVERITY.EMERGENCY, Chinese: "电池电量已达到紧急水平"),
            };

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                for (int i = 0; i < notices.Length; i++)
                    replay.Status(notices[i].Raw, notices[i].Severity, (ushort)(950 + i));

                var state = replay.Receiver.MAVlist[1, 1].cs;
                var snapshot = state.messages.ToArray();
                CollectionAssert.AreEqual(notices.Select(x => x.Raw).ToArray(), snapshot.Select(x => x.message).ToArray());
                CollectionAssert.AreEqual(notices.Select(x => (byte)x.Severity).ToArray(),
                    snapshot.Select(x => x.severity).ToArray());
                var found = Enumerable.Range(0, notices.Length).Select(i => replay.Suffix(i)).ToArray();
                CollectionAssert.AreEqual(notices.Select(x => x.Chinese).ToArray(), found,
                    "Actual nonempty Chinese suffixes: " + found.Count(x => x != null) + "/" + notices.Length);
                // Stock HUD strips the display-only trailing tab; the wire row above keeps it.
                Assert.AreEqual("Emergency battery level", state.messageHigh);
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);

                foreach (var culture in new[] { "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                    for (int i = 0; i < notices.Length; i++)
                        Assert.IsNull(replay.Suffix(i), culture + ": " + notices[i].Raw);
                }
                CollectionAssert.AreEqual(snapshot, state.messages.ToArray());
            }
        }

        [TestMethod]
        public void Px4FixedWingBatteryNoticesUseTheirReleaseSeverity()
        {
            var releases = new[]
            {
                (Version: 0x010f04ffu, Hash: new byte[] { 0, 0, 0, 0xff, 0x07, 0x04, 0xc4, 0x99 },
                    Legacy: true, HasFourth: true, Level: MAV_SEVERITY.EMERGENCY),
                (Version: 0x011002ffu, Hash: new byte[] { 0, 0, 0, 0xfc, 0x5f, 0x45, 0xf0, 0x54 },
                    Legacy: false, HasFourth: true, Level: MAV_SEVERITY.EMERGENCY),
                (Version: 0x011200ffu, Hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 },
                    Legacy: false, HasFourth: false, Level: MAV_SEVERITY.CRITICAL),
            };
            foreach (var release in releases)
            {
                var cases = new List<(string Raw, MAV_SEVERITY Severity, string Display)>
                {
                    ("Preflight Fail: Battery unhealthy", MAV_SEVERITY.CRITICAL, "预检失败：电池状态异常"),
                    ("Low battery level\t", MAV_SEVERITY.EMERGENCY, release.Legacy ? "电池电量低" : null),
                    ("Low battery\t", release.Level, release.Legacy ? null : "电池电量低"),
                    ("Critical battery\t", release.Level, release.Legacy ? null : "电池电量极低"),
                    ("Emergency battery level\t", MAV_SEVERITY.EMERGENCY,
                        release.Legacy ? null : "电池电量已达到紧急水平"),
                    // 1.15.4 BatteryChecks sends the same complete CRITICAL body for battery 1.
                    ("Battery 1 disconnected\t", MAV_SEVERITY.CRITICAL, "1 号电池已断开"),
                    ("Battery 1 disconnected", MAV_SEVERITY.CRITICAL, null),
                    ("Battery 1 disconnected\t", MAV_SEVERITY.WARNING, null),
                    ("Battery 2 disconnected\t", MAV_SEVERITY.CRITICAL, "2 号电池已断开"),
                    ("Battery 3 disconnected\t", MAV_SEVERITY.CRITICAL, "3 号电池已断开"),
                    ("Battery 4 disconnected\t", MAV_SEVERITY.CRITICAL, release.HasFourth ? "4 号电池已断开" : null),
                    ("Battery 5 disconnected\t", MAV_SEVERITY.CRITICAL, null),
                    ("Battery 2 missing\t", MAV_SEVERITY.CRITICAL, release.Legacy ? null : "未检测到 2 号电池"),
                    ("Battery 3 missing\t", MAV_SEVERITY.CRITICAL, release.Legacy ? null : "未检测到 3 号电池"),
                    ("Battery 4 missing\t", MAV_SEVERITY.CRITICAL,
                        !release.Legacy && release.HasFourth ? "未检测到 4 号电池" : null),
                    ("Low battery\t", release.Level == MAV_SEVERITY.CRITICAL
                        ? MAV_SEVERITY.EMERGENCY : MAV_SEVERITY.CRITICAL, null),
                };

                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: release.Version, hash: release.Hash);
                    for (int i = 0; i < cases.Count; i++)
                    {
                        var item = cases[i];
                        replay.Status(item.Raw, item.Severity, (ushort)(1000 + i));
                        Assert.AreEqual(item.Display, replay.Suffix(i),
                            $"{release.Version:X8}: {item.Raw} ({item.Severity})");
                    }

                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    CollectionAssert.AreEqual(cases.Select(x => x.Raw).ToArray(), state.messages.Select(x => x.message).ToArray());
                    CollectionAssert.AreEqual(cases.Select(x => (byte)x.Severity).ToArray(),
                        state.messages.Select(x => x.severity).ToArray());
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
            }
        }

        [TestMethod]
        public void Px4FixedWingBatteryStatusRequiresCompleteSourceProof()
        {
            const string low = "Low battery\t";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                replay.Status(low, MAV_SEVERITY.WARNING, 970);
                replay.Status("Critical battery", MAV_SEVERITY.CRITICAL, 971);
                replay.Status(low + "\0extra", MAV_SEVERITY.CRITICAL, 972);
                replay.Status("Battery 4 disconnected\t", MAV_SEVERITY.CRITICAL, 973);
                for (int i = 0; i < 4; i++)
                    Assert.IsNull(replay.Suffix(i));
                replay.Status(low, MAV_SEVERITY.CRITICAL, 974, component: 2);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 975, system: 2);
                Assert.IsNull(replay.Suffix(0, component: 2));
                Assert.IsNull(replay.Suffix(0, system: 2));
            }

            using (var replay = new Replay())
            {
                replay.Status(low, MAV_SEVERITY.CRITICAL, 976);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x01110080);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 977);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                var wrongHash = (byte[])Px4Hash.Clone();
                wrongHash[7] ^= 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, hash: wrongHash);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 978);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                var vendorHash = (byte[])Px4Hash.Clone();
                vendorHash[0] = 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, hash: vendorHash);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 979);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, autopilot: MAV_AUTOPILOT.ARDUPILOTMEGA);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 980);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.GROUND_ROVER);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 981);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 982);
                Assert.AreEqual("电池电量低", replay.Suffix(0));
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 983);
                Assert.AreEqual("电池电量低", replay.Suffix(0));
                var vendorHash = (byte[])Px4Hash.Clone();
                vendorHash[0] = 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, hash: vendorHash);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void PinnedEarlierPx4BatteryReleasesRemainMessageListOnly()
        {
            var hash1160 = new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e };
            var releases = new[]
            {
                (Version: 0x011000ffu, Hash: hash1160, CombinedWarning: false),
                (Version: 0x010f00ffu, Hash: new byte[] { 0, 0, 0, 0x78, 0xb6, 0x63, 0xe7, 0x30 },
                    CombinedWarning: true),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            {
                var notices = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>
                {
                    ("Preflight Fail: Battery unhealthy", MAV_SEVERITY.CRITICAL, "预检失败：电池状态异常"),
                    ("Low battery level\t", MAV_SEVERITY.EMERGENCY, release.CombinedWarning ? "电池电量低" : null),
                    ("Low battery\t", MAV_SEVERITY.EMERGENCY, release.CombinedWarning ? null : "电池电量低"),
                    ("Critical battery\t", MAV_SEVERITY.EMERGENCY, release.CombinedWarning ? null : "电池电量极低"),
                    ("Emergency battery level\t", MAV_SEVERITY.EMERGENCY,
                        release.CombinedWarning ? null : "电池电量已达到紧急水平"),
                    ("Low battery\t", MAV_SEVERITY.CRITICAL, null),
                    ("Low battery", MAV_SEVERITY.EMERGENCY, null),
                    ("Battery 5 disconnected\t", MAV_SEVERITY.CRITICAL, null),
                };
                for (int battery = 1; battery <= 4; battery++)
                {
                    notices.Add(($"Battery {battery} disconnected\t", MAV_SEVERITY.CRITICAL, $"{battery} 号电池已断开"));
                    notices.Add(($"Battery {battery} missing\t", MAV_SEVERITY.CRITICAL,
                        release.CombinedWarning ? null : $"未检测到 {battery} 号电池"));
                }

                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int index = 0; index < notices.Count; index++)
                    {
                        var notice = notices[index];
                        replay.Status(notice.Raw, notice.Severity, (ushort)(1200 + index));
                        Assert.AreEqual(notice.Chinese, replay.Suffix(index),
                            $"{release.Version:X8}/{vehicle}: {notice.Raw} ({notice.Severity})");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }

                    var rows = state.messages.ToArray();
                    CollectionAssert.AreEqual(notices.Select(x => x.Raw).ToArray(), rows.Select(x => x.message).ToArray());
                    CollectionAssert.AreEqual(notices.Select(x => (byte)x.Severity).ToArray(), rows.Select(x => x.severity).ToArray());
                    foreach (var culture in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                        Assert.IsNull(replay.Suffix(0));
                    }
                    CollectionAssert.AreEqual(rows, state.messages.ToArray());
                }
            }

            const string low = "Low battery\t";
            var rcHash = new byte[] { 0, 0, 0, 0x79, 0x12, 0x20, 0xcb, 0x94 };
            // RC2 and the clean 1.16.1 build share the fixed BatteryChecks source.
            foreach (uint version in new[] { 0x011001c0u, 0x011001ffu })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: rcHash);
                replay.Status(low, MAV_SEVERITY.EMERGENCY, 1247);
                replay.Status(low, MAV_SEVERITY.CRITICAL, 1248);
                replay.Status(low.TrimEnd('\t'), MAV_SEVERITY.EMERGENCY, 1249);
                Assert.AreEqual("电池电量低", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }

            var vendorHash = (byte[])hash1160.Clone();
            vendorHash[0] = 1;
            var unsupportedSources = new[]
            {
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, 0x01100180u, rcHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, 0x011001c0u, hash1160),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, 0x011000ffu, rcHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, 0x011000ffu, vendorHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.GROUND_ROVER, 0x011000ffu, hash1160),
                (MAV_AUTOPILOT.ARDUPILOTMEGA, MAV_TYPE.FIXED_WING, 0x011000ffu, hash1160),
            };
            foreach (var (autopilot, vehicle, version, hash) in unsupportedSources)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(autopilot, vehicle, version, hash);
                    replay.Status(low, MAV_SEVERITY.EMERGENCY, 1250);
                    Assert.IsNull(replay.Suffix(0), $"{autopilot}/{vehicle}/{version:X8}/{BitConverter.ToString(hash)}");
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011000ff, hash: hash1160);
                replay.Status(low + "\0extra", MAV_SEVERITY.EMERGENCY, 1251);
                replay.Status(low, MAV_SEVERITY.EMERGENCY, 1252, component: 2);
                replay.Status(low, MAV_SEVERITY.EMERGENCY, 1253, system: 2);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 2));
                Assert.IsNull(replay.Suffix(0, system: 2));
            }
        }

        [TestMethod]
        public void Px4SourcePinnedAdjacentTagsTranslateOnlyVerifiedSensorDiagnosticsInReplay()
        {
            var builds = new[]
            {
                (0x010e00ffu, new byte[] { 0x00, 0x00, 0x00, 0x72, 0xdd, 0x41, 0xc5, 0xb8 }), // 1.14.0
                (0x010e01ffu, new byte[] { 0x00, 0x00, 0x00, 0x2b, 0xaf, 0x34, 0xb8, 0xbe }), // 1.14.1
                (0x010e02ffu, new byte[] { 0x00, 0x00, 0x00, 0x78, 0x47, 0x32, 0x87, 0x96 }), // 1.14.2
                (0x010e03ffu, new byte[] { 0x00, 0x00, 0x00, 0xef, 0xcd, 0xb4, 0xac, 0x1d }), // 1.14.3
                (0x010e04ffu, new byte[] { 0x00, 0x00, 0x00, 0x22, 0xbd, 0xf2, 0x55, 0x15 }), // 1.14.4
                (0x010f01ffu, new byte[] { 0x00, 0x00, 0x00, 0x87, 0xc7, 0xf0, 0xee, 0x93 }), // 1.15.1
                (0x010f02ffu, new byte[] { 0x00, 0x00, 0x00, 0x8a, 0x61, 0xc0, 0x17, 0x48 }), // 1.15.2
                (0x010f03ffu, new byte[] { 0x00, 0x00, 0x00, 0x65, 0x59, 0x13, 0x17, 0x80 }), // 1.15.3
            };
            var notices = NumberedHealthNotices
                .SelectMany(format => Enumerable.Range(0, 4).Select(index =>
                    (Raw: string.Format(CultureInfo.InvariantCulture, format.Raw, index),
                        Chinese: string.Format(CultureInfo.InvariantCulture, format.Chinese, index))))
                .Concat(new[]
                {
                    (Raw: "Preflight Fail: Found 1 compass (required: 2)", Chinese: "预检失败：找到 1 个罗盘，需要 2 个"),
                    (Raw: "Preflight Fail: Compasses 37° inconsistent", Chinese: "预检失败：罗盘读数相差 37°"),
                }).ToArray();
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;

            foreach (var (version, hash) in builds)
            foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: version, hash: hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                for (int i = 0; i < notices.Length; i++)
                {
                    replay.Status(notices[i].Raw, critical, (ushort)(2500 + i));
                    Assert.AreEqual(notices[i].Chinese, replay.Suffix(i), $"{version:X8}/{vehicle}: {notices[i].Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }

                CollectionAssert.AreEqual(notices.Select(n => n.Raw).ToArray(), state.messages.Select(r => r.message).ToArray());
                Assert.IsTrue(state.messages.All(r => r.severity == (byte)critical));
            }

            var (exactVersion, exactHash) = builds[0];
            var vendorHash = (byte[])exactHash.Clone();
            vendorHash[0] = 1;
            foreach (var (autopilot, vehicle, version, hash) in new[]
            {
                (MAV_AUTOPILOT.PX4, MAV_TYPE.QUADROTOR, 0u, exactHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.QUADROTOR, exactVersion & ~0xffu, exactHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.QUADROTOR, exactVersion, vendorHash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.QUADROTOR, exactVersion, builds[1].Item2),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.GROUND_ROVER, exactVersion, exactHash),
                (MAV_AUTOPILOT.ARDUPILOTMEGA, MAV_TYPE.QUADROTOR, exactVersion, exactHash),
            })
            using (var replay = new Replay())
            {
                replay.Prove(autopilot, vehicle, version, hash);
                replay.Status(notices[0].Raw, critical, 2560);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: exactVersion, hash: exactHash);
                string representative = notices[0].Raw;
                replay.Status(representative, critical, 2561, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.Status(representative, critical, 2562, system: 2);
                Assert.IsNull(replay.Suffix(0, system: 2));

                var rejects = new[]
                {
                    (representative, MAV_SEVERITY.WARNING),
                    (representative + "\0more", critical),
                    ("Preflight Fail: Compass Sensor 4 missing", critical),
                    ("Preflight Fail: Found 2 compass (required: 1)", critical),
                    ("Preflight Fail: Compasses 181° inconsistent", critical),
                    ("Preflight Fail: Missing FMU SD Card", critical),
                };
                for (int i = 0; i < rejects.Length; i++)
                {
                    replay.Status(rejects[i].Item1, rejects[i].Item2, (ushort)(2563 + i));
                    Assert.IsNull(replay.Suffix(i));
                }

                replay.Status(representative, critical, 2570);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                Assert.IsNull(replay.Suffix(rejects.Length));
            }
        }

        [TestMethod]
        public void Px4SourcePinnedVintageTagsRequireExactV1IdentityAndSensorText()
        {
            var builds = new[]
            {
                (0x00000000u, new byte[] { 0x6b, 0x27, 0x63, 0x7f, 0x67, 0x35, 0x1d, 0x40 }, 0), // 1.0.0
                (0x00000000u, new byte[] { 0xe0, 0x5a, 0x21, 0x55, 0x01, 0xac, 0x80, 0x85 }, 0), // 1.0.1
                (0x00000000u, new byte[] { 0x12, 0xf9, 0xd9, 0xfb, 0xb3, 0x75, 0xa1, 0x3d }, 1), // 1.1.0
                (0x00000000u, new byte[] { 0xa5, 0xb3, 0x07, 0x2b, 0xdd, 0x87, 0xad, 0x01 }, 1), // 1.1.1
                (0x00000000u, new byte[] { 0x5a, 0xde, 0xd2, 0x8d, 0xb3, 0x28, 0xaf, 0x01 }, 1), // 1.1.2
                (0x00000000u, new byte[] { 0x14, 0x2d, 0x09, 0xe8, 0x5b, 0x33, 0xe3, 0x35 }, 1), // 1.1.3
                (0x00000000u, new byte[] { 0x28, 0x9e, 0x3e, 0x01, 0xfb, 0x0a, 0xfe, 0x5e }, 2), // 1.2.0
                (0x19df7b8fu, new byte[] { 0x43, 0x6a, 0xaa, 0x51, 0x11, 0x01, 0x24, 0x90 }, 2), // 1.3.1
                (0x00000000u, new byte[] { 0x77, 0x00, 0xb2, 0x8d, 0xec, 0x6e, 0x1f, 0x03 }, 2), // 1.3.3
                (0x00000000u, new byte[] { 0x39, 0x92, 0x6a, 0xf6, 0x08, 0x80, 0x52, 0xb1 }, 2), // 1.3.4
                (0xffffffffu, new byte[] { 0xb9, 0x1f, 0xe9, 0x44, 0xa0, 0xfd, 0xc8, 0x76 }, 2), // 1.4.1
                (0xffffffffu, new byte[] { 0xe4, 0xd8, 0x97, 0x64, 0x67, 0x2f, 0x15, 0x45 }, 2), // 1.4.2
                (0xffffffffu, new byte[] { 0xdf, 0xc9, 0xe0, 0x05, 0x68, 0xa0, 0x2a, 0xdd }, 2), // 1.4.3
                (0xffffffffu, new byte[] { 0xb4, 0x1c, 0xee, 0xfe, 0x65, 0xa1, 0x2a, 0x0c }, 2), // 1.4.4
                (0xffffffffu, new byte[] { 0x2e, 0xb1, 0x61, 0x92, 0x8f, 0x10, 0x82, 0x51 }, 2), // 1.5.0
                (0x010501ffu, new byte[] { 0x70, 0x6f, 0x54, 0x59, 0x17, 0x38, 0xb6, 0xc2 }, 3), // 1.5.1
                (0x010502ffu, new byte[] { 0x40, 0x0f, 0xea, 0xd5, 0x56, 0x52, 0xee, 0xb0 }, 3), // 1.5.2
                (0x010504ffu, new byte[] { 0x0f, 0x94, 0x54, 0x1f, 0xe3, 0x2f, 0x40, 0x40 }, 3), // 1.5.4
                (0x010505ffu, new byte[] { 0xab, 0xb5, 0x03, 0x6d, 0xd7, 0x4a, 0x33, 0x00 }, 3), // 1.5.5
                (0x010602ffu, new byte[] { 0x19, 0xbc, 0x19, 0x3b, 0x63, 0xaa, 0xba, 0x5c }, 4), // 1.6.2
                (0x010603ffu, new byte[] { 0x69, 0x5f, 0xec, 0x95, 0x96, 0x82, 0x9b, 0x33 }, 4), // 1.6.3
                (0x010604ffu, new byte[] { 0x8e, 0x97, 0x43, 0x0d, 0x16, 0x61, 0xbe, 0x48 }, 4), // 1.6.4
                (0x010605ffu, new byte[] { 0xcc, 0x9d, 0x0b, 0xf4, 0x3d, 0x74, 0x60, 0xf1 }, 4), // 1.6.5
                (0x010701ffu, new byte[] { 0xfa, 0x99, 0x61, 0xfe, 0x8a, 0x4f, 0x62, 0xe8 }, 5), // 1.7.1
                (0x010702ffu, new byte[] { 0xb4, 0xc0, 0x27, 0x80, 0x43, 0x5d, 0xab, 0x7d }, 5), // 1.7.2
                (0x010703ffu, new byte[] { 0xca, 0xae, 0xf1, 0x53, 0x8f, 0x14, 0xbd, 0x50 }, 5), // 1.7.3
            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string missing = "PREFLIGHT FAIL: NO MAG SENSOR #0";
            const string accelSelfTest = "PREFLIGHT FAIL: ACCEL #2 SELFTEST FAILED";
            const string accelResult = "PREFLIGHT FAIL: ACCEL #2 TEST FAILED: -2147483648";
            const string primaryCompass = "Warning: Primary compass not found";
            const string accelBias = "PREFLIGHT FAIL: EKF HIGH IMU ACCEL BIAS";
            const string gyroBias = "PREFLIGHT FAIL: EKF HIGH IMU GYRO BIAS";
            const string accelInconsistent = "PREFLIGHT FAIL: ACCELS INCONSISTENT - CHECK CAL";
            const string gyroInconsistent = "PREFLIGHT FAIL: GYROS INCONSISTENT - CHECK CAL";
            const string accelAdvice = "PREFLIGHT ADVICE: ACCELS INCONSISTENT - CHECK CAL";
            const string gyroAdvice = "PREFLIGHT ADVICE: GYROS INCONSISTENT - CHECK CAL";

            foreach (var (version, hash, series) in builds)
            foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(vehicle: vehicle, version: version, hash: hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var cases = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    (missing, critical, "预检失败：缺少罗盘传感器 0"),
                    ("PREFLIGHT FAIL: MAG #2 UNCALIBRATED", critical, "预检失败：罗盘 2 未校准"),
                    ("PREFLIGHT FAIL: MAG #3 UNCALIBRATED", critical, series >= 4 ? "预检失败：罗盘 3 未校准" : null),
                    ("PREFLIGHT FAIL: MAG #2 SELFTEST FAILED", critical, "预检失败：罗盘 2 自检失败"),
                    ("PREFLIGHT FAIL: NO ACCEL SENSOR #0", critical, "预检失败：缺少加速度计传感器 0"),
                    ("PREFLIGHT FAIL: ACCEL #2 UNCALIBRATED", critical, "预检失败：加速度计 2 未校准"),
                    (accelSelfTest, critical, series <= 1 ? "预检失败：加速度计 2 自检失败" : null),
                    (accelResult, critical, series >= 2 ? "预检失败：加速度计 2 自检失败（返回值 -2147483648）" : null),
                    ("PREFLIGHT FAIL: NO GYRO SENSOR #0", critical, "预检失败：缺少陀螺仪传感器 0"),
                    ("PREFLIGHT FAIL: GYRO #2 UNCALIBRATED", critical, "预检失败：陀螺仪 2 未校准"),
                    ("PREFLIGHT FAIL: GYRO #2 SELFTEST FAILED", critical, "预检失败：陀螺仪 2 自检失败"),
                    ("PREFLIGHT FAIL: NO BARO SENSOR #0", critical, "预检失败：缺少气压计 0"),
                    ("PREFLIGHT FAIL: ACCEL RANGE, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    ("PREFLIGHT FAIL: ACCEL READ", critical, "预检失败：无法读取加速度计"),
                    (primaryCompass, critical, series >= 1 ? "警告：未找到主罗盘" : null),
                    ("Warning: Primary accelerometer not found", critical, series >= 1 ? "警告：未找到主加速度计" : null),
                    ("Warning: Primary gyro not found", critical, series >= 1 ? "警告：未找到主陀螺仪" : null),
                    ("warning: primary barometer not operational", critical, series >= 1 ? "警告：主气压计无法工作" : null),
                    (accelBias, critical, series >= 3 ? "预检失败：加速度计偏置过大" : null),
                    (gyroBias, critical, series >= 3 ? "预检失败：陀螺仪偏置过大" : null),
                    (accelInconsistent, critical, series >= 4 ? "预检失败：加速度计读数不一致，请检查校准" : null),
                    (gyroInconsistent, critical, series >= 4 ? "预检失败：陀螺仪读数不一致，请检查校准" : null),
                    (accelAdvice, info, series >= 4 ? "预检提示：加速度计读数不一致，请检查校准" : null),
                    (gyroAdvice, info, series >= 4 ? "预检提示：陀螺仪读数不一致，请检查校准" : null),
                    ("PREFLIGHT FAIL: MAG SENSORS INCONSISTENT", critical, series == 5 ? "预检失败：罗盘传感器读数不一致" : null),
                    ("PREFLIGHT FAIL: ACCEL SENSORS INCONSISTENT - CHECK CALIBRATION".Substring(0, 50), critical, null),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED: 2147483648", critical, null),
                    ("PREFLIGHT FAIL: ACCEL #2 SELFTEST", critical, null),
                    (missing, MAV_SEVERITY.WARNING, null),
                };
                for (int index = 0; index < cases.Length; index++)
                {
                    var row = cases[index];
                    replay.Status(row.Raw, row.Level, 0);
                    Assert.AreEqual(row.Chinese, replay.Suffix(index), $"{version:X8}/{hash[0]:X2}/{vehicle}: {row.Raw}");
                }
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                CollectionAssert.AreEqual(cases.Select(n => n.Raw).ToArray(), state.messages.Select(r => r.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(n => (byte)n.Level).ToArray(), state.messages.Select(r => r.severity).ToArray());
            }

            var zeroHash = builds[0].Item2;
            var changedLowByte = (byte[])zeroHash.Clone();
            changedLowByte[0] ^= 1;
            var changedHighByte = (byte[])zeroHash.Clone();
            changedHighByte[7] ^= 1;
            var wrong = new[]
            {
                (0u, new byte[8], true),
                (0u, zeroHash, false),
                (0u, changedLowByte, true),
                (0u, changedHighByte, true),
                (0x010000ffu, zeroHash, true),
                (0u, new byte[] { 0xf2, 0x8b, 0x5d, 0x55, 0x08, 0xa3, 0xe2, 0xa5 }, true), // 1.3.2 parser is undefined
                (0x01060500u, new byte[] { 0x3c, 0x55, 0x68, 0x91, 0x7c, 0xc7, 0x98, 0x30 }, true), // published 1.6.5 assets sampled
            };
            foreach (var (version, hash, sendVersion) in wrong)
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: version, hash: hash, sendVersion: sendVersion);
                replay.Status(missing, critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0, hash: zeroHash);
                replay.Status(missing, critical, 0, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
        }

        [TestMethod]
        public void Px4SourcePinnedTransitionalTagsKeepTheirExactSensorWording()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            var (earlyVersion, earlyHash) = (0x010a02ffu, new byte[] { 0x00, 0x00, 0x00, 0xb2, 0x9d, 0xc6, 0x35, 0xb1 });
            var (splitVersion, splitHash) = (0x010c00ffu, new byte[] { 0x00, 0x00, 0x00, 0x03, 0xec, 0xe8, 0x24, 0x95 });
            var (modernVersion, modernHash) = (0x011001ffu, new byte[] { 0x00, 0x00, 0x00, 0x79, 0x12, 0x20, 0xcb, 0x94 });
            var early = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Preflight Fail: Accel Sensor #0 missing", critical, "预检失败：缺少加速度计传感器 0"),
                ("Preflight Fail: no valid data from Accel #2", critical, "预检失败：加速度计 2 无有效数据"),
                ("Preflight Fail: Accel #2 uncalibrated", critical, "预检失败：加速度计 2 未校准"),
                ("Preflight Fail: Gyro Sensor #0 missing", critical, "预检失败：缺少陀螺仪传感器 0"),
                ("Preflight Fail: no valid data from Gyro #2", critical, "预检失败：陀螺仪 2 无有效数据"),
                ("Preflight Fail: Gyro #2 uncalibrated", critical, "预检失败：陀螺仪 2 未校准"),
                ("Preflight Fail: Compass Sensor #0 missing", critical, "预检失败：缺少罗盘传感器 0"),
                ("Preflight Fail: no valid data from Compass #3", critical, "预检失败：罗盘 3 无有效数据"),
                ("Preflight Fail: Compass #3 uncalibrated", critical, "预检失败：罗盘 3 未校准"),
                ("Preflight Fail: Baro Sensor #0 missing", critical, "预检失败：缺少气压计 0"),
                ("Preflight Fail: no valid data from Baro #0", critical, "预检失败：气压计 0 无有效数据"),
                ("Preflight Fail: Compasses 37° inconsistent", critical, "预检失败：罗盘读数相差 37°"),
                ("Preflight Fail: High Accelerometer Bias", critical, "预检失败：加速度计偏置过大"),
                ("Preflight Fail: High Gyro Bias", critical, "预检失败：陀螺仪偏置过大"),
                ("Preflight Fail: Accel Range, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                ("Preflight Fail: Accels inconsistent - Check Cal", critical, "预检失败：加速度计读数不一致，请检查校准"),
                ("Preflight Fail: Gyros inconsistent - Check Cal", critical, "预检失败：陀螺仪读数不一致，请检查校准"),
                ("Preflight Advice: Accels inconsistent - Check Cal", info, "预检提示：加速度计读数不一致，请检查校准"),
                ("Preflight Advice: Gyros inconsistent - Check Cal", info, "预检提示：陀螺仪读数不一致，请检查校准"),
                ("Primary compass not found", critical, "未找到主罗盘"),
                ("Primary accelerometer not found", critical, "未找到主加速度计"),
                ("Primary gyro not found", critical, "未找到主陀螺仪"),
                ("Primary barometer not operational", critical, "主气压计无法工作"),
                ("Preflight Fail: Compass Sensor 0 missing", critical, null),
            };
            var split = NumberedHealthNotices.Select(n =>
                    (Raw: string.Format(CultureInfo.InvariantCulture, LegacyNumberedHealthAliases.TryGetValue(n.Raw, out var alias) ? alias : n.Raw, 0),
                     Level: critical, Chinese: string.Format(CultureInfo.InvariantCulture, n.Chinese, 0)))
                .Concat(new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    ("Preflight Fail: Compasses 37° inconsistent", critical, "预检失败：罗盘读数相差 37°"),
                    ("Preflight Fail: Accel Range, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    ("Preflight Advice: Gyro 0 inconsistent - Check Cal", info, "预检提示：陀螺仪 0 读数不一致，请检查校准"),
                    ("Preflight Advice: Accel 0 inconsistent - Check Cal", info, null),
                    ("Preflight Fail: Compass Sensor #0 missing", critical, null),
                }).ToArray();
            var modern = NumberedHealthNotices.Select(n =>
                    (Raw: string.Format(CultureInfo.InvariantCulture, n.Raw, 0),
                     Level: critical, Chinese: string.Format(CultureInfo.InvariantCulture, n.Chinese, 0)))
                .Concat(new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    ("Preflight Fail: Compasses 37° inconsistent", critical, "预检失败：罗盘读数相差 37°"),
                    ("Preflight Fail: Found 1 compass (required: 2)", critical, "预检失败：找到 1 个罗盘，需要 2 个"),
                    ("Preflight Fail: Compass Sensor #0 missing", critical, null),
                }).ToArray();

            foreach (var (version, hash, cases) in new[] { (earlyVersion, earlyHash, early), (splitVersion, splitHash, split), (modernVersion, modernHash, modern) })
            foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(vehicle: vehicle, version: version, hash: hash);
                for (int index = 0; index < cases.Length; index++)
                {
                    var row = cases[index];
                    replay.Status(row.Raw, row.Level, 0);
                    Assert.AreEqual(row.Chinese, replay.Suffix(index), $"{version:X8}/{vehicle}: {row.Raw}");
                }
            }

            using (var replay = new Replay(mavlink1: true))
            {
                // Some archived 1.12.0 downloads actually report 1.11.2. Their older wording retains its own rules.
                replay.Prove(version: 0x010b02ff, hash: new byte[] { 0, 0, 0, 0x7e, 0x27, 0x82, 0xab, 0x97 });
                replay.Status("Preflight Fail: Gyro Sensor 0 missing", critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0x011001c1, hash: modernHash);
                replay.Status("Preflight Fail: Gyro Sensor 0 missing", critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4Published1161ReleaseCandidateMatchesItsActualIdentityInReplay()
        {
            const string raw = "Preflight Fail: Gyro Sensor 0 missing";
            const string suffix = "预检失败：缺少陀螺仪传感器 0";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            var hash = new byte[] { 0, 0, 0, 0x79, 0x12, 0x20, 0xcb, 0x94 };

            foreach (var version in new[] { 0x011001c0u, 0x011001ffu })
            foreach (var airframe in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: airframe, version: version, hash: hash);
                replay.Status(raw, critical, 1);
                replay.Status(raw, critical, 2, component: 42);
                replay.Status(raw, MAV_SEVERITY.WARNING, 3);
                replay.Status("Preflight Fail: Gyro Sensor 0", critical, 4);
                Assert.AreEqual(suffix, replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));

                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(raw, state.messages[0].message);
                Assert.AreEqual((byte)critical, state.messages[0].severity);
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }

            var wrongCommit = (byte[])hash.Clone();
            wrongCommit[7] ^= 1;
            var vendor = (byte[])hash.Clone();
            vendor[0] = 1;
            foreach (var (version, fingerprint) in new[]
            {
                (0x011001c0u, wrongCommit),
                (0x011001c0u, vendor),
                (0x011001c1u, hash),
                (0x01100100u, hash),
            })
            using (var replay = new Replay())
            {
                replay.Prove(version: version, hash: fingerprint);
                replay.Status(raw, critical, 5);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalStorageUsesExactReplayIdentityFormatAndSeverity()
        {
            var builds = new (uint Version, string Hash, int Formats, bool Mavlink1)[]
            {
                (0x00000000u, "6b27637f67351d40", 0x01, true), // v1.0.0
                (0x00000000u, "e05a215501ac8085", 0x01, true), // v1.0.1
                (0x00000000u, "12f9d9fbb375a13d", 0x02, true), // v1.1.0
                (0x00000000u, "a5b3072bdd87ad01", 0x02, true), // v1.1.1
                (0x00000000u, "5aded28db328af01", 0x02, true), // v1.1.2
                (0x00000000u, "142d09e85b33e335", 0x02, true), // v1.1.3
                (0x00000000u, "289e3e01fb0afe5e", 0x04, true), // v1.2.0
                (0x19df7b8fu, "436aaa5111012490", 0x04, true), // v1.3.1
                (0x00000000u, "7700b28dec6e1f03", 0x04, true), // v1.3.3
                (0x00000000u, "39926af6088052b1", 0x04, true), // v1.3.4
                (0xffffffffu, "b91fe944a0fdc876", 0x14, true), // v1.4.1
                (0xffffffffu, "e4d89764672f1545", 0x14, true), // v1.4.2
                (0xffffffffu, "dfc9e00568a02add", 0x14, true), // v1.4.3
                (0xffffffffu, "b41ceefe65a12a0c", 0x14, true), // v1.4.4
                (0xffffffffu, "2eb161928f108251", 0x14, true), // v1.5.0
                (0x010501ffu, "706f54591738b6c2", 0x1c, true), // v1.5.1
                (0x010502ffu, "400fead55652eeb0", 0x1c, true), // v1.5.2
                (0x010504ffu, "0f94541fe32f4040", 0x1c, true), // v1.5.4
                (0x010505ffu, "abb5036dd74a3300", 0x1c, true), // v1.5.5
                (0x010602ffu, "19bc193b63aaba5c", 0x1c, true), // v1.6.2
                (0x010603ffu, "695fec9596829b33", 0x1c, true), // v1.6.3
                (0x010604ffu, "8e97430d1661be48", 0x1c, true), // v1.6.4
                (0x010605ffu, "cc9d0bf43d7460f1", 0x1c, true), // v1.6.5
                (0x010700ffu, "eac10961bb08dbcb", 0x1c, true), // v1.7.0
                (0x010701ffu, "fa9961fe8a4f62e8", 0x1c, true), // v1.7.1
                (0x010702ffu, "b4c02780435dab7d", 0x1c, true), // v1.7.2
                (0x010703ffu, "caaef1538f14bd50", 0x1c, true), // v1.7.3
                (0x010800ffu, "aeade3f33c3b4496", 0x1c, true), // v1.8.0
                (0x010801ffu, "2193a2fcad24aa82", 0x1c, true), // v1.8.1
                (0x010802ffu, "3d127752cdba3bf1", 0x1c, true), // v1.8.2
                (0x010900ffu, "0000007049cd48ea", 0x10, false), // v1.9.0
                (0x010901ffu, "000000d05086dbf8", 0x10, false), // v1.9.1
                (0x010902ffu, "0000001d87056910", 0x10, false), // v1.9.2
                (0x010a00ffu, "000000c8c2aa6f4f", 0x10, false), // v1.10.0
                (0x010a01ffu, "000000b3c216f0e0", 0x10, false), // v1.10.1
                (0x010a02ffu, "000000b29dc635b1", 0x10, false), // v1.10.2
                (0x010b00ffu, "000000a90309db71", 0x10, false), // v1.11.0
                (0x010b01ffu, "000000828df1cb9f", 0x10, false), // v1.11.1
                (0x010b02ffu, "000000ed7782ab97", 0x10, false), // v1.11.2
                (0x010b03ffu, "000000edc54b27a6", 0x10, false), // v1.11.3
                (0x010c00ffu, "00000003ece82495", 0x10, false), // v1.12.0
                (0x010c01ffu, "0000007156fd8216", 0x10, false), // v1.12.1
                (0x010c02ffu, "0000000d2f510bba", 0x10, false), // v1.12.2
                (0x010c03ffu, "00000066da18892e", 0x10, false), // v1.12.3
                (0x010d00ffu, "00000014c4cb2368", 0x20, false), // v1.13.0
                (0x010d01ffu, "000000ece2297fdc", 0x20, false), // v1.13.1
                (0x010d02ffu, "000000bf092aa146", 0x20, false), // v1.13.2
                (0x010e00ffu, "00000072dd41c5b8", 0x20, false), // v1.14.0
                (0x010e01ffu, "0000002baf34b8be", 0x20, false), // v1.14.1
                (0x010e02ffu, "0000007847328796", 0x20, false), // v1.14.2
                (0x010e03ffu, "000000efcdb4ac1d", 0x20, false), // v1.14.3
                (0x010e04ffu, "00000022bdf25515", 0x20, false), // v1.14.4
                (0x010f01ffu, "00000087c7f0ee93", 0x20, false), // v1.15.1
                (0x010f02ffu, "0000008a61c01748", 0x20, false), // v1.15.2
                (0x010f03ffu, "0000006559131780", 0x20, false), // v1.15.3
                (0x010f04ffu, "000000ff0704c499", 0x20, false), // v1.15.4
                (0x011001ffu, "000000791220cb94", 0x20, false), // v1.16.1
                (0x011001c0u, "000000791220cb94", 0x20, false), // v1.16.1-rc2
                (0x011002ffu, "000000fc5f45f054", 0x20, false), // v1.16.2
            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            var prefixes = new[] { "[sdlog2] ", "[log] ", "[blackbox] " };
            var all = new List<(string Raw, string Chinese, int Mask)>();
            for (int i = 0; i < prefixes.Length; i++)
            {
                string prefix = prefixes[i];
                int mask = 1 << i;
                all.Add((prefix + "ERR: max files 999", prefix + "日志文件数已达上限（999 个）", mask));
                all.Add((prefix + "error creating log dir", prefix + "无法创建日志目录", mask));
                all.Add((prefix + "no space on MicroSD: 49 MiB", prefix + "microSD 卡空间不足（剩余 49 MiB）", mask));
                all.Add((prefix + "space on MicroSD low: 99 MiB", prefix + "microSD 卡剩余空间偏低（剩余 99 MiB）", mask));
                all.Add((prefix + "no space on MicroSD: 50 MiB", null, 0));
                all.Add((prefix + "space on MicroSD low: 100 MiB", null, 0));
                all.Add((prefix + "ERR: max files 998", null, 0));
            }
            all.Add(("[blackbox] no microSD card, disabling logging", "[blackbox] 未检测到 microSD 卡，已停用日志记录", 0x08));
            const string logger = "[logger] Not logging; SD almost full: 0 MiB";
            const string loggerChinese = "[logger] 未记录日志，SD 卡空间即将用尽（0 MiB）";
            all.Add((logger, loggerChinese, 0x10));
            all.Add((logger + "\t", loggerChinese, 0x20));
            all.Add(("[blackbox] failed: opaque error", null, 0));
            all.Add(("[logger] Not logging; SD almost full: 50 MiB\t", null, 0));
            all.Add(("[logger] Not logging; SD almost full: 01 MiB", null, 0));
            all.Add(("[logger] Not logging; SD almost full: 0 MiB?", null, 0));

            int positives = 0;
            foreach (var build in builds)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay(build.Mavlink1))
            {
                var hash = Enumerable.Range(0, 8).Select(i =>
                    byte.Parse(build.Hash.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                replay.Prove(vehicle: vehicle, version: build.Version, hash: hash);
                for (int i = 0; i < all.Count; i++)
                {
                    var (raw, chinese, mask) = all[i];
                    string expected = (mask & build.Formats) == 0 ? null : chinese;
                    if (expected != null) positives++;
                    replay.Status(raw, critical, (ushort)(i + 1));
                    Assert.AreEqual(expected, replay.Suffix(i), $"{build.Version:X8}/{build.Hash} {vehicle}: {raw}");
                }

                var state = replay.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(all.Select(n => n.Raw).ToArray(), state.messages.Select(n => n.message).ToArray());
                Assert.IsTrue(state.messages.All(n => n.severity == (byte)critical));
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }
            Assert.AreEqual(368, positives); // 183 stable-tag pairs plus the RC2 pair, each on two airframes.

            var exactHash = new byte[] { 0x6b, 0x27, 0x63, 0x7f, 0x67, 0x35, 0x1d, 0x40 };
            const string sdlog2 = "[sdlog2] ERR: max files 999";
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0, hash: exactHash);
                replay.Status(sdlog2, MAV_SEVERITY.WARNING, 0);
                replay.Status(sdlog2, critical, 0, component: 42);
                replay.Status(sdlog2, critical, 0, system: 2);
                replay.Status(sdlog2 + "\0suffix", critical, 0);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));
                Assert.IsNull(replay.Suffix(1));
            }

            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.HEXAROTOR })
            using (var replay = new Replay(mavlink1: true))
            {
                var hash = (byte[])exactHash.Clone();
                if (vehicle == MAV_TYPE.FIXED_WING) hash[7] ^= 1;
                replay.Prove(vehicle: vehicle, version: 0, hash: hash);
                replay.Status(sdlog2, critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalLoadNoticesUseExactSourceAndReplaySpelling()
        {
            var builds = new (uint Version, string Hash, bool Legacy, bool HasRam)[]
            {
                (0x010b00ffu, "000000a90309db71", true, false), // v1.11.0
                (0x010b01ffu, "000000828df1cb9f", true, false), // v1.11.1
                (0x010b02ffu, "000000ed7782ab97", true, false), // v1.11.2
                (0x010b03ffu, "000000edc54b27a6", true, false), // v1.11.3
                (0x010c00ffu, "00000003ece82495", true, false), // v1.12.0
                (0x010c01ffu, "0000007156fd8216", true, false), // v1.12.1
                (0x010c02ffu, "0000000d2f510bba", true, false), // v1.12.2
                (0x010c03ffu, "00000066da18892e", true, false), // v1.12.3
                (0x010d00ffu, "00000014c4cb2368", true, false), // v1.13.0
                (0x010d01ffu, "000000ece2297fdc", true, false), // v1.13.1
                (0x010d02ffu, "000000bf092aa146", true, false), // v1.13.2
                (0x010d03ffu, "000000d7a0b28a1c", true, false), // v1.13.3
                (0x010e00ffu, "00000072dd41c5b8", false, false), // v1.14.0
                (0x010e01ffu, "0000002baf34b8be", false, false), // v1.14.1
                (0x010e02ffu, "0000007847328796", false, false), // v1.14.2
                (0x010e03ffu, "000000efcdb4ac1d", false, false), // v1.14.3
                (0x010e04ffu, "00000022bdf25515", false, false), // v1.14.4
                (0x010f01ffu, "00000087c7f0ee93", false, false), // v1.15.1
                (0x010f02ffu, "0000008a61c01748", false, false), // v1.15.2
                (0x010f03ffu, "0000006559131780", false, false), // v1.15.3
                (0x010f04ffu, "000000ff0704c499", false, false), // v1.15.4
                (0x011001ffu, "000000791220cb94", false, true), // v1.16.1
                (0x011001c0u, "000000791220cb94", false, true), // v1.16.1-rc2
                (0x011002ffu, "000000fc5f45f054", false, true), // v1.16.2

            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string cpuValue = "CPU load too high: 100.0%";
            const string cpuMissing = "No CPU load information";
            const string bothMissing = "No CPU and RAM load information";
            const string ramValue = "RAM usage too high: 92.7%";
            int positives = 0;
            foreach (var build in builds)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay())
            {
                var hash = Enumerable.Range(0, 8).Select(i =>
                    byte.Parse(build.Hash.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                replay.Prove(vehicle: vehicle, version: build.Version, hash: hash);
                string prefix = build.Legacy ? "Fail: " : "Preflight Fail: ";
                string wrongPrefix = build.Legacy ? "Preflight Fail: " : "Fail: ";
                var cases = new (string Raw, MAV_SEVERITY Severity, string Chinese)[]
                {
                    (prefix + cpuValue, critical, "预检失败：CPU 负载过高（100.0%）"),
                    (prefix + cpuMissing, critical, build.HasRam ? null : "预检失败：暂无 CPU 负载信息"),
                    (prefix + bothMissing, critical, build.HasRam ? "预检失败：暂无 CPU 和 RAM 负载信息" : null),
                    (prefix + ramValue, critical, build.HasRam ? "预检失败：RAM 使用率过高（92.7%）" : null),
                    (prefix + "CPU load too high: 100.1%", critical, null),
                    (prefix + "CPU load too high: 92,7%", critical, null),
                    (prefix + "CPU load too high: 92.70%", critical, null),
                    (prefix + "CPU load too high: nan%", critical, null),
                    (prefix + "CPU load too high: 20.0", critical, null),
                    (wrongPrefix + cpuValue, critical, null),
                    (prefix + "CPU load too high: 81.0%", MAV_SEVERITY.WARNING, null),
                };

                for (int i = 0; i < cases.Length; i++)
                {
                    var (raw, severity, chinese) = cases[i];
                    replay.Status(raw, severity, (ushort)(i + 1));
                    Assert.AreEqual(chinese, replay.Suffix(i), $"{build.Version:X8} {vehicle}: {raw}");
                    if (chinese != null) positives++;
                }

                var state = replay.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(cases.Select(n => n.Raw).ToArray(), state.messages.Select(n => n.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(n => (byte)n.Severity).ToArray(), state.messages.Select(n => n.severity).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);

                replay.Receiver.sysidcurrent = 1;
                replay.Receiver.compidcurrent = 1;
                replay.Status(prefix + cpuValue, critical, 50, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.AreEqual("42 : " + prefix + cpuValue, state.messages[cases.Length].message);
                Assert.IsNull(replay.Suffix(cases.Length));
            }
            Assert.AreEqual(102, positives);

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011001c0, hash: new byte[] { 1, 0, 0, 0x79, 0x12, 0x20, 0xcb, 0x94 });
                replay.Status("Preflight Fail: " + cpuValue, critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalFmuSdCardNoticesRequireCompleteReplayAndExactSpelling()
        {
            var builds = new (uint Version, string Hash, int Group)[]
            {
                (0x010c00ffu, "00000003ece82495", 0), // v1.12.0
                (0x010c01ffu, "0000007156fd8216", 0), // v1.12.1
                (0x010c02ffu, "0000000d2f510bba", 0), // v1.12.2
                (0x010c03ffu, "00000066da18892e", 0), // v1.12.3
                (0x010d00ffu, "00000014c4cb2368", 0), // v1.13.0
                (0x010d01ffu, "000000ece2297fdc", 0), // v1.13.1
                (0x010d02ffu, "000000bf092aa146", 0), // v1.13.2
                (0x010d03ffu, "000000d7a0b28a1c", 0), // v1.13.3
                (0x010e00ffu, "00000072dd41c5b8", 1), // v1.14.0
                (0x010e01ffu, "0000002baf34b8be", 1), // v1.14.1
                (0x010e02ffu, "0000007847328796", 1), // v1.14.2
                (0x010e03ffu, "000000efcdb4ac1d", 1), // v1.14.3
                (0x010e04ffu, "00000022bdf25515", 1), // v1.14.4
                (0x010f01ffu, "00000087c7f0ee93", 2), // v1.15.1
                (0x010f02ffu, "0000008a61c01748", 2), // v1.15.2
                (0x010f03ffu, "0000006559131780", 2), // v1.15.3
                (0x010f04ffu, "000000ff0704c499", 2), // v1.15.4
                (0x011001ffu, "000000791220cb94", 2), // v1.16.1
                (0x011001c0u, "000000791220cb94", 2), // v1.16.1-rc2
                (0x011002ffu, "000000fc5f45f054", 2), // v1.16.2
                (0x011200ffu, "000000d6f1dd5a93", 3), // v1.18.0

            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string legacyMissing = "Warning! Missing FMU SD Card.";
            const string missing = "Preflight Fail: Missing FMU SD Card";
            const string shortCrash = "Preflight Fail: Crash dumps present on SD";
            const string longCrash = "Preflight Fail: Crash dumps present on SD, vehicle needs service";
            const string watchdog = "Preflight Fail: Task watchdog dumps present on SD";
            int positives = 0;
            foreach (var build in builds)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay())
            {
                var hash = Enumerable.Range(0, 8).Select(i =>
                    byte.Parse(build.Hash.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                replay.Prove(vehicle: vehicle, version: build.Version, hash: hash);
                var cases = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>
                {
                    (legacyMissing, critical, build.Group == 0 ? "警告：缺少 FMU 的 SD 卡" : null),
                    (longCrash, critical, build.Group == 1 ? "预检失败：SD 卡上有崩溃转储，飞行器需要检修" : null),
                    (watchdog, critical, build.Group == 3 ? "预检失败：SD 卡上有任务看门狗转储" : null),
                    (missing, MAV_SEVERITY.WARNING, null),
                };
                if (build.Group != 3)
                {
                    cases.Add((missing, critical, build.Group != 0 ? "预检失败：缺少 FMU 的 SD 卡" : null));
                    cases.Add((shortCrash, critical, build.Group == 2 ? "预检失败：SD 卡上有崩溃转储" : null));
                }

                for (int i = 0; i < cases.Count; i++)
                {
                    var row = cases[i];
                    replay.CompleteStatusText(row.Raw, row.Severity, (ushort)(i + 1));
                    Assert.AreEqual(row.Chinese, replay.Suffix(i), $"{build.Version:X8} {vehicle}: {row.Raw}");
                    if (row.Chinese != null) positives++;
                }

                var state = replay.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(cases.Select(n => n.Raw).ToArray(), state.messages.Select(n => n.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(n => (byte)n.Severity).ToArray(), state.messages.Select(n => n.severity).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }
            Assert.AreEqual(66, positives);

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(longCrash.Substring(0, 50), critical, 55);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);
                replay.CompleteStatusText(longCrash, critical, 56, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
        }

        [TestMethod]
        public void Px4HistoricalElectricalNoticesKeepExactWordingAndFieldFormatsInReplay()
        {
            var builds = new (uint Version, string Hash, int Group)[]
            {
                (0x010800ffu, "aeade3f33c3b4496", 0), // v1.8.0
                (0x010801ffu, "2193a2fcad24aa82", 0), // v1.8.1
                (0x010802ffu, "3d127752cdba3bf1", 0), // v1.8.2
                (0x010900ffu, "0000007049cd48ea", 1), // v1.9.0
                (0x010901ffu, "000000d05086dbf8", 1), // v1.9.1
                (0x010902ffu, "0000001d87056910", 1), // v1.9.2
                (0x010a00ffu, "000000c8c2aa6f4f", 1), // v1.10.0
                (0x010a01ffu, "000000b3c216f0e0", 1), // v1.10.1
                (0x010a02ffu, "000000b29dc635b1", 1), // v1.10.2
                (0x010b00ffu, "000000a90309db71", 2), // v1.11.0
                (0x010b01ffu, "000000828df1cb9f", 2), // v1.11.1
                (0x010b02ffu, "000000ed7782ab97", 2), // v1.11.2
                (0x010b03ffu, "000000edc54b27a6", 2), // v1.11.3
                (0x010c00ffu, "00000003ece82495", 2), // v1.12.0
                (0x010c01ffu, "0000007156fd8216", 2), // v1.12.1
                (0x010c02ffu, "0000000d2f510bba", 2), // v1.12.2
                (0x010c03ffu, "00000066da18892e", 2), // v1.12.3
                (0x010d00ffu, "00000014c4cb2368", 2), // v1.13.0
                (0x010d01ffu, "000000ece2297fdc", 2), // v1.13.1
                (0x010d02ffu, "000000bf092aa146", 2), // v1.13.2
                (0x010d03ffu, "000000d7a0b28a1c", 2), // v1.13.3
                (0x010e00ffu, "00000072dd41c5b8", 3), // v1.14.0
                (0x010e01ffu, "0000002baf34b8be", 3), // v1.14.1
                (0x010e02ffu, "0000007847328796", 3), // v1.14.2
                (0x010e03ffu, "000000efcdb4ac1d", 3), // v1.14.3
                (0x010e04ffu, "00000022bdf25515", 3), // v1.14.4
                (0x010f01ffu, "00000087c7f0ee93", 3), // v1.15.1
                (0x010f02ffu, "0000008a61c01748", 3), // v1.15.2
                (0x010f03ffu, "0000006559131780", 3), // v1.15.3
                (0x010f04ffu, "000000ff0704c499", 3), // v1.15.4
                (0x011001ffu, "000000791220cb94", 3), // v1.16.1
                (0x011001c0u, "000000791220cb94", 3), // v1.16.1-rc2
                (0x011002ffu, "000000fc5f45f054", 3), // v1.16.2

            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string lowValue = "  4.25";
            const string highValue = "  5.60";
            const string modernLow = "Preflight Fail: Avionics Power low: " + lowValue + " Volt";
            const string initialLow = "PREFLIGHT FAIL: Avionics power low: " + lowValue + " Volt";
            const string modernHigh = "Preflight Fail: Avionics Power high: " + highValue + " Volt";
            const string lowCaution = "CAUTION: Avionics Power low: " + lowValue + " Volt";
            const string highCaution = "CAUTION: Avionics Power high: " + highValue + " Volt";
            const string oldRedundancy = "Power redundancy not met: 1 instead of 2";
            const string redundancyZh = "预检失败：供电冗余不足，已有 1 路，需要 2 路";

            int accepted = 0;
            foreach (var build in builds)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay(build.Group == 0))
            {
                var hash = Enumerable.Range(0, 8).Select(i =>
                    byte.Parse(build.Hash.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                replay.Prove(vehicle: vehicle, version: build.Version, hash: hash);
                bool initial = build.Group == 0;
                bool legacyChecks = build.Group == 2;
                bool modern = build.Group == 3;
                var cases = new (string Raw, MAV_SEVERITY Severity, string Chinese)[]
                {
                    (initial ? initialLow : modernLow, critical, "预检失败：航空电子设备供电电压过低（" + lowValue + " Volt）"),
                    (initial ? lowCaution.Replace("Power", "power") : lowCaution, critical,
                        modern ? null : "注意：航空电子设备供电电压偏低（" + lowValue + " Volt）"),
                    (initial ? highCaution.Replace("Power", "power") : highCaution, critical,
                        modern ? null : "注意：航空电子设备供电电压偏高（" + highValue + " Volt）"),
                    (modernHigh, critical, modern ? "预检失败：航空电子设备供电电压过高（" + highValue + " Volt）" : null),
                    ("Preflight Fail: Power module not connected", critical, modern ? "预检失败：电源模块未连接" : null),
                    (modern ? "Preflight Fail: " + oldRedundancy : oldRedundancy, critical,
                        legacyChecks || modern ? redundancyZh : null),
                    (modern ? "Preflight Fail: system power unavailable" : "system power unavailable", critical,
                        legacyChecks || modern ? "预检失败：系统供电不可用" : null),
                    (initial ? modernLow : initialLow, critical, null),
                    ("Preflight Fail: Avionics Power low: 4.25 Volt", critical, null),
                    ("Preflight Fail: Power module not connected", MAV_SEVERITY.WARNING, null),
                    (modern ? "Preflight Fail: Power redundancy not met: 2 instead of 2" :
                        "Power redundancy not met: 2 instead of 2", critical, null),
                };

                for (int i = 0; i < cases.Length; i++)
                {
                    var row = cases[i];
                    if (build.Group == 0 && Encoding.UTF8.GetByteCount(row.Raw) >= 50)
                        continue;

                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    int before = state.messages.Count;
                    replay.CompleteStatusText(row.Raw, row.Severity, (ushort)(i + 1));
                    Assert.AreEqual(row.Raw, state.messages[before].message);
                    Assert.AreEqual((byte)row.Severity, state.messages[before].severity);
                    Assert.AreEqual(row.Chinese, replay.Suffix(before), $"{build.Version:X8} {vehicle}: {row.Raw}");
                    if (row.Chinese != null) accepted++;
                }

                var display = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(display.messageHigh, display.messageHighDisplay);
            }
            Assert.AreEqual(294, accepted);

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.CompleteStatusText("Preflight Fail: " + oldRedundancy, critical, 40, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.Status(("Preflight Fail: " + oldRedundancy).Substring(0, 50), critical, 41);
                Assert.AreEqual(1, replay.Receiver.MAVlist[1, 1].cs.messages.Count);
            }
        }

        [TestMethod]
        public void Px4HistoricalDataLinkNoticesUseSourceGenerationSeverityAndCompleteWireText()
        {
            var builds = new (uint Version, string Hash, int Group)[]
            {
                (0x00000000u, "6b27637f67351d40", 0), // v1.0.0
                (0x00000000u, "e05a215501ac8085", 0), // v1.0.1
                (0x00000000u, "12f9d9fbb375a13d", 0), // v1.1.0
                (0x00000000u, "a5b3072bdd87ad01", 0), // v1.1.1
                (0x00000000u, "5aded28db328af01", 0), // v1.1.2
                (0x00000000u, "142d09e85b33e335", 0), // v1.1.3
                (0x00000000u, "289e3e01fb0afe5e", 0), // v1.2.0
                (0x19df7b8fu, "436aaa5111012490", 0), // v1.3.1
                (0x00000000u, "7700b28dec6e1f03", 0), // v1.3.3
                (0x00000000u, "39926af6088052b1", 0), // v1.3.4
                (0xffffffffu, "b91fe944a0fdc876", 0), // v1.4.1
                (0xffffffffu, "e4d89764672f1545", 0), // v1.4.2
                (0xffffffffu, "dfc9e00568a02add", 0), // v1.4.3
                (0xffffffffu, "b41ceefe65a12a0c", 0), // v1.4.4
                (0xffffffffu, "2eb161928f108251", 0), // v1.5.0
                (0x010501ffu, "706f54591738b6c2", 0), // v1.5.1
                (0x010502ffu, "400fead55652eeb0", 0), // v1.5.2
                (0x010504ffu, "0f94541fe32f4040", 0), // v1.5.4
                (0x010505ffu, "abb5036dd74a3300", 0), // v1.5.5
                (0x010602ffu, "19bc193b63aaba5c", 0), // v1.6.2
                (0x010603ffu, "695fec9596829b33", 0), // v1.6.3
                (0x010604ffu, "8e97430d1661be48", 0), // v1.6.4
                (0x010605ffu, "cc9d0bf43d7460f1", 0), // v1.6.5
                (0x010700ffu, "eac10961bb08dbcb", 0), // v1.7.0
                (0x010701ffu, "fa9961fe8a4f62e8", 0), // v1.7.1
                (0x010702ffu, "b4c02780435dab7d", 0), // v1.7.2
                (0x010703ffu, "caaef1538f14bd50", 0), // v1.7.3
                (0x010800ffu, "aeade3f33c3b4496", 0), // v1.8.0
                (0x010801ffu, "2193a2fcad24aa82", 0), // v1.8.1
                (0x010802ffu, "3d127752cdba3bf1", 0), // v1.8.2
                (0x010900ffu, "0000007049cd48ea", 1), // v1.9.0
                (0x010901ffu, "000000d05086dbf8", 1), // v1.9.1
                (0x010902ffu, "0000001d87056910", 1), // v1.9.2
                (0x010a00ffu, "000000c8c2aa6f4f", 1), // v1.10.0
                (0x010a01ffu, "000000b3c216f0e0", 1), // v1.10.1
                (0x010a02ffu, "000000b29dc635b1", 1), // v1.10.2
                (0x010b00ffu, "000000a90309db71", 2), // v1.11.0
                (0x010b01ffu, "000000828df1cb9f", 2), // v1.11.1
                (0x010b02ffu, "000000ed7782ab97", 2), // v1.11.2
                (0x010b03ffu, "000000edc54b27a6", 2), // v1.11.3
                (0x010c00ffu, "00000003ece82495", 3), // v1.12.0
                (0x010c01ffu, "0000007156fd8216", 3), // v1.12.1
                (0x010c02ffu, "0000000d2f510bba", 3), // v1.12.2
                (0x010c03ffu, "00000066da18892e", 3), // v1.12.3
                (0x010d00ffu, "00000014c4cb2368", 4), // v1.13.0
                (0x010d01ffu, "000000ece2297fdc", 4), // v1.13.1
                (0x010d02ffu, "000000bf092aa146", 4), // v1.13.2
                (0x010e00ffu, "00000072dd41c5b8", 5), // v1.14.0
                (0x010e01ffu, "0000002baf34b8be", 5), // v1.14.1
                (0x010e02ffu, "0000007847328796", 5), // v1.14.2
                (0x010e03ffu, "000000efcdb4ac1d", 5), // v1.14.3
                (0x010e04ffu, "00000022bdf25515", 5), // v1.14.4
                (0x010f01ffu, "00000087c7f0ee93", 5), // v1.15.1
                (0x010f02ffu, "0000008a61c01748", 5), // v1.15.2
                (0x010f03ffu, "0000006559131780", 5), // v1.15.3
                (0x010f04ffu, "000000ff0704c499", 5), // v1.15.4
                (0x011001ffu, "000000791220cb94", 5), // v1.16.1
                (0x011001c0u, "000000791220cb94", 5), // v1.16.1-rc2
                (0x011002ffu, "000000fc5f45f054", 5), // v1.16.2
                (0x010d03ffu, "000000d7a0b28a1c", 4), // v1.13.3
                (0x010f00ffu, "00000078b663e730", 5), // v1.15.0
                (0x011000ffu, "000000579153a36e", 5), // v1.16.0
                (0x011100ffu, "000000c4d12af1d6", 6), // v1.17.0
                (0x011200ffu, "000000d6f1dd5a93", 6), // v1.18.0

            };
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const string onboard = "Onboard controller regained";
            const string stationLost = "Connection to ground station lost";
            const string companion = "Connection to mission computer lost";
            const string delayed = "High latency data link lost";
            const string cannotControl = "Control high latency failed! Telemetry unavailable";
            const string stationRequired = "Preflight Fail: No connection to the ground control station	";

            int accepted = 0;
            foreach (var build in builds)
            foreach (var aircraft in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay(build.Group == 0))
            {
                var hash = Enumerable.Range(0, 8).Select(i =>
                    byte.Parse(build.Hash.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
                replay.Prove(vehicle: aircraft, version: build.Version, hash: hash);
                var rows = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>();
                if (build.Group == 0)
                {
                    rows.Add(("data link #3 lost", info, "数据链路 #3 已断开"));
                    rows.Add(("data link #0 regained", info, "数据链路 #0 已恢复"));
                    rows.Add(("ALL DATA LINKS LOST", critical, "所有数据链路均已断开"));
                    rows.Add(("data link #4 lost", info, null));
                    rows.Add(("data link #0 lost", warning, null));
                }
                else if (build.Group <= 3)
                {
                    rows.Add(("Data link regained", info, "数据链路已恢复"));
                    rows.Add((onboard, info, "机载控制器连接已恢复"));
                    rows.Add((delayed, critical, "高延迟数据链路已断开"));
                    rows.Add((delayed + "	", critical, null));
                    if (build.Group == 1)
                    {
                        rows.Add(("Data link lost", critical, "数据链路已断开"));
                        rows.Add(("Onboard controller lost", critical, "机载控制器连接已断开"));
                    }
                    else
                    {
                        var severity = build.Group == 2 ? critical : info;
                        rows.Add((stationLost, severity, "与地面站的连接已断开"));
                        rows.Add((stationLost, severity == info ? critical : info, null));
                        rows.Add((companion, critical, "与任务计算机的连接已断开"));
                    }
                }
                else
                {
                    rows.Add((cannotControl + "	", critical, "高延迟控制失败：遥测不可用"));
                    rows.Add((cannotControl + "?", critical, null));
                    if (build.Group != 6)
                    {
                        rows.Add((onboard + "	", info, "机载控制器连接已恢复"));
                        rows.Add((stationLost + "	", info, "与地面站的连接已断开"));
                        rows.Add((companion + "	", critical, "与任务计算机的连接已断开"));
                        rows.Add((delayed + "	", critical, "高延迟数据链路已断开"));
                        if (build.Group == 4)
                        {
                            rows.Add(("Data link regained	", info, "数据链路已恢复"));
                            rows.Add(("GCS connection regained	", info, null));
                        }
                        else
                        {
                            rows.Add(("GCS connection regained	", info, "地面站连接已恢复"));
                            rows.Add((stationRequired, warning, "预检失败：未连接地面站"));
                        }
                    }
                }

                var state = replay.Receiver.MAVlist[1, 1].cs;
                for (int index = 0; index < rows.Count; index++)
                {
                    var row = rows[index];
                    replay.CompleteStatusText(row.Raw, row.Severity, (ushort)(index + 1));
                    Assert.AreEqual(row.Raw, state.messages[index].message);
                    Assert.AreEqual((byte)row.Severity, state.messages[index].severity);
                    Assert.AreEqual(row.Chinese, replay.Suffix(index), $"{build.Version:X8} {aircraft} {row.Raw}");
                    if (row.Chinese != null) accepted++;
                }
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }
            Assert.AreEqual(568, accepted);

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(cannotControl, critical, 100);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);
                replay.CompleteStatusText(stationRequired, warning, 101, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
        }

        [TestMethod]
        public void Px4HistoricalFiniteSummariesRequireTheSenderSpelling()
        {
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010b00ff, hash: new byte[] { 0, 0, 0, 0xa9, 0x03, 0x09, 0xdb, 0x71 });
                replay.Status("1 config error for 1 RC channel.", MAV_SEVERITY.CRITICAL, 1);
                replay.Status("1 config errors for 1 RC channel.", MAV_SEVERITY.CRITICAL, 2);
                Assert.AreEqual("遥控校验：1 个通道共有 1 项配置错误", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011200ff, hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
                replay.Status("ESC1 ESC12 offline. Land now!\t", MAV_SEVERITY.CRITICAL, 3);
                replay.Status("ESC12 ESC1 offline. Land now!\t", MAV_SEVERITY.CRITICAL, 4);
                Assert.AreEqual("ESC1 ESC12 已离线，请立即降落！", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        public void Px4HistoricalOrdinaryDiagnosticsPreserveReceiverFallback()
        {
            const string oldBaud = "Septentrio: Baud rate 9600 is unsupported, falling back to default 230400";
            const string wrongDefault = "Septentrio: Baud rate 9600 is unsupported, falling back to default 115200";
            const string supportedBaud = "Septentrio: Baud rate 230400 is unsupported, falling back to default 230400";
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x011002ff, hash: new byte[] { 0, 0, 0, 0xfc, 0x5f, 0x45, 0xf0, 0x54 });
                replay.CompleteStatusText(oldBaud, MAV_SEVERITY.CRITICAL, 1);
                replay.CompleteStatusText(wrongDefault, MAV_SEVERITY.CRITICAL, 2);
                replay.CompleteStatusText(supportedBaud, MAV_SEVERITY.CRITICAL, 3);
                Assert.AreEqual("Septentrio：不支持波特率 9600，改用默认值 230400", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.AreEqual(oldBaud, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010900ff, hash: new byte[] { 0, 0, 0, 0x70, 0x49, 0xcd, 0x48, 0xea });
                replay.Status("ASPD DATA FAULTY  - stopping use, RTL in 12 sec", MAV_SEVERITY.CRITICAL, 4);
                replay.CompleteStatusText("[lpe] gps fault 1.23456 1.23456 1.23456 1.23456 1.23456 1.23456", MAV_SEVERITY.CRITICAL, 5);
                Assert.AreEqual("空速数据异常，已停用该数据，返航延时 12 秒", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        public void Px4HistoricalLogPathsRequireTheOriginalStorageFormat()
        {
            const string session = "[logger] file: /fs/microsd/log/sess001/log001.ulg";
            const string foreign = "[logger] file: /tmp/sess001/log001.ulg";
            const string historicalDate = "[logger] file: /fs/microsd/log/2026-12-03/00_00_00.ulg";
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: uint.MaxValue, hash: new byte[] { 0xb9, 0x1f, 0xe9, 0x44, 0xa0, 0xfd, 0xc8, 0x76 });
                replay.Status(session, MAV_SEVERITY.INFO, 0);
                replay.Status(foreign, MAV_SEVERITY.INFO, 0);
                replay.Status(historicalDate.Substring(0, 50), MAV_SEVERITY.INFO, 0);
                Assert.AreEqual("[logger] 日志文件：/fs/microsd/log/sess001/log001.ulg", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
            }
        }

        [TestMethod]
        public void Px4HistoricalEquipmentMatchesFiniteBatteryModes()
        {
            const string supported = "Battery 4 is in auto discharging mode!\t";
            const string unknownMode = "Battery 4 is in undisclosed mode!\t";
            const string numberOutsideSource = "Battery 5 is in auto discharging mode!\t";
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(supported, MAV_SEVERITY.CRITICAL, 1);
                replay.Status(unknownMode, MAV_SEVERITY.CRITICAL, 2);
                replay.Status(numberOutsideSource, MAV_SEVERITY.CRITICAL, 3);
                replay.Status(supported, MAV_SEVERITY.WARNING, 4);

                Assert.AreEqual("4 号电池处于自动放电模式！", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
            }
        }

        [TestMethod]
        public void Px4HistoricalRcProofRespectsSourceThresholdAndRange()
        {
            const string valid = "RC ERROR: RC18_MIN < 500.";
            const string wrongThreshold = "RC ERROR: RC18_MIN < 0.";
            const string wrongChannel = "RC ERROR: RC19_MIN < 500.";
            const string wrongWidth = "RC ERROR: RC018_MIN < 500.";
            var exactHash = new byte[] { 0, 0, 0, 0xa9, 0x03, 0x09, 0xdb, 0x71 };
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010b00ff, hash: exactHash);
                replay.Status(valid, MAV_SEVERITY.CRITICAL, 1);
                replay.Status(wrongThreshold, MAV_SEVERITY.CRITICAL, 2);
                replay.Status(wrongChannel, MAV_SEVERITY.CRITICAL, 3);
                replay.Status(wrongWidth, MAV_SEVERITY.CRITICAL, 4);

                Assert.AreEqual("遥控通道 RC18_MIN 小于 500", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                CollectionAssert.AreEqual(new[] { valid, wrongThreshold, wrongChannel, wrongWidth },
                    replay.Receiver.MAVlist[1, 1].cs.messages.Select(row => row.message).ToArray());
            }
        }

        [TestMethod]
        public void Px4HistoricalTypedNoticesPreserveWireSpellingAndSource()
        {
            const string origin = "[lpe] global origin init (parameter) : lat  -3.25 lon -123.45 alt  -4.5 m";
            const string invalidPadding = "[lpe] global origin init (parameter) : lat -3.25 lon -123.45 alt  -4.5 m";
            const string migration = "EKF2 optical flow use EKF2_OF_CTRL instead of EKF2_AID_MASK\n";
            const string missingTerminator = "ESC calibration denied! Press safety button first\t";
            var exactHash = new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 };
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: exactHash);
                replay.CompleteStatusText(origin, MAV_SEVERITY.INFO, 1);
                replay.CompleteStatusText(invalidPadding, MAV_SEVERITY.INFO, 2);
                replay.CompleteStatusText(migration, MAV_SEVERITY.CRITICAL, 3);
                replay.Status(missingTerminator, MAV_SEVERITY.CRITICAL, 4);
                replay.Status("[lpe] Downward-facing Lidar detected with ID 4", MAV_SEVERITY.INFO, 5);

                Assert.AreEqual("[lpe] 使用参数初始化全局原点：纬度  -3.25，经度 -123.45，高度  -4.5 m", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.AreEqual("EKF2 光流请改用 EKF2_OF_CTRL，原参数为 EKF2_AID_MASK", replay.Suffix(2));
                Assert.AreEqual(origin, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
                Assert.AreEqual((byte)MAV_SEVERITY.INFO, replay.Receiver.MAVlist[1, 1].cs.messages[0].severity);
                Assert.AreEqual(migration, replay.Receiver.MAVlist[1, 1].cs.messages[2].message);
                Assert.IsNull(replay.Suffix(replay.Receiver.MAVlist[1, 1].cs.messages.Count - 1));
                replay.CompleteStatusText(origin, MAV_SEVERITY.INFO, 6, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: exactHash);
                replay.Status(origin.Substring(0, 50), MAV_SEVERITY.INFO, 7);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);
                replay.CompleteStatusText(origin, MAV_SEVERITY.WARNING, 8);
                Assert.IsNull(replay.Suffix(0));
            }

            exactHash[7] ^= 1;
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: exactHash);
                replay.CompleteStatusText(origin, MAV_SEVERITY.INFO, 9);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalLpeNoticesKeepFixedBodyReleaseAndSeverity()
        {
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string gpsTimeout = "[lpe] GPS timeout ";
            const string visionTimeout = "[lpe] vision position timeout ";
            const string flowInvalid = "[lpe] bad flow data ";
            const string lidarTimeout = "[lpe] lidar timeout ";
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0, hash: new byte[] { 0x12, 0xf9, 0xd9, 0xfb, 0xb3, 0x75, 0xa1, 0x3d });
                replay.Status(flowInvalid, info, 0);
                replay.Status(visionTimeout, info, 0);
                replay.Status(gpsTimeout, info, 0);
                Assert.AreEqual("[lpe] 光流数据无效", replay.Suffix(0));
                Assert.AreEqual("[lpe] 视觉定位数据超时", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
            }

            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0x19df7b8f, hash: new byte[] { 0x43, 0x6a, 0xaa, 0x51, 0x11, 0x01, 0x24, 0x90 });
                replay.Status(gpsTimeout, critical, 0);
                replay.Status(gpsTimeout, info, 0);
                replay.Status("[lpe] reinit P", info, 0);
                Assert.IsNull(replay.Suffix(0));
                Assert.AreEqual("[lpe] GPS数据超时", replay.Suffix(1));
                Assert.AreEqual("[lpe] 重新初始化协方差矩阵 P", replay.Suffix(2));
            }

            using (var replay = new Replay())
            {
                var hash = new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 };
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010e00ff, hash: hash);
                replay.Status(lidarTimeout, info, 1);
                replay.Status(gpsTimeout, info, 2);
                replay.Status(gpsTimeout, critical, 3);
                replay.Status(gpsTimeout.TrimEnd(), critical, 4);
                replay.Status(flowInvalid, info, 5);
                Assert.AreEqual("[lpe] 激光测距数据超时", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.AreEqual("[lpe] GPS数据超时", replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));

                var state = replay.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(new[] { lidarTimeout, gpsTimeout, gpsTimeout, gpsTimeout.TrimEnd(), flowInvalid },
                    state.messages.Select(row => row.message).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                replay.Status(gpsTimeout, critical, 6, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(version: 0, hash: new byte[] { 0xf2, 0x8b, 0x5d, 0x55, 0x08, 0xa3, 0xe2, 0xa5 });
                replay.Status(gpsTimeout, info, 0);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalEstimatorPreflightNoticesRequireTheSourceSpellingAndCompleteFrames()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const string oldHeight = "Preflight Fail: Height estimate error";
            const string newHeight = "Preflight Fail: height estimate error";
            const string longVelocity = "Preflight Fail: horizontal velocity estimate not stable";
            const string shortVelocity = "Preflight Fail: horizontal velocity unstable";
            const string headingInvalid = "Preflight Fail: heading estimate invalid";
            const string bias = "Preflight Fail: High Gyro Bias";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010b00ff,
                    hash: new byte[] { 0, 0, 0, 0xa9, 0x03, 0x09, 0xdb, 0x71 });
                replay.Status(longVelocity.Substring(0, 50), critical, 100);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(0, state.messages.Count);
                replay.CompleteStatusText(longVelocity, critical, 101);
                replay.Status(oldHeight, critical, 102);
                replay.Status(newHeight, critical, 103);
                replay.Status(shortVelocity, critical, 104);
                replay.CompleteStatusText(longVelocity, MAV_SEVERITY.WARNING, 105);
                Assert.AreEqual("预检失败：水平速度估计不稳定", replay.Suffix(0));
                Assert.AreEqual("预检失败：高度估计异常", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                CollectionAssert.AreEqual(new[] { longVelocity, oldHeight, newHeight, shortVelocity, longVelocity },
                    state.messages.Select(row => row.message).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x010e00ff,
                    hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(newHeight, critical, 1);
                replay.Status(oldHeight, critical, 2);
                replay.Status(shortVelocity, critical, 3);
                replay.CompleteStatusText(longVelocity, critical, 4);
                replay.Status(headingInvalid, critical, 5);
                replay.Status(bias, critical, 6, component: 42);
                Assert.AreEqual("预检失败：高度估计异常", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.AreEqual("飞行前检查失败：水平速度不稳定", replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011200ff,
                    hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
                replay.Status(headingInvalid, critical, 1);
                Assert.AreEqual("预检失败：航向估计无效", replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalPassiveHealthNoticesUseFixedSourcesAndCompleteMessages()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const string streams = "Septentrio: Logging stream should be different from main stream";
            const string esc = "Preflight Fail: ESC telemetry missing";
            const string gnss = "GNSS data fusion started	";
            const string settings = "Error loading settings	";

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010f01ff,
                    hash: new byte[] { 0, 0, 0, 0x87, 0xc7, 0xf0, 0xee, 0x93 });
                replay.Status(streams.Substring(0, 50), warning, 100);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(0, state.messages.Count);
                replay.CompleteStatusText(streams, warning, 101);
                replay.Status(esc, critical, 102);
                replay.Status(gnss, info, 103);
                replay.Status(settings, critical, 104);
                replay.Status(gnss, critical, 105);
                replay.Status(gnss.TrimEnd(), info, 106);
                Assert.AreEqual("Septentrio：日志数据流应与主数据流分开", replay.Suffix(0));
                Assert.AreEqual("预检失败：缺少电调遥测", replay.Suffix(1));
                Assert.AreEqual("GNSS 数据融合已开始", replay.Suffix(2));
                Assert.AreEqual("加载设置失败", replay.Suffix(3));
                Assert.IsNull(replay.Suffix(4));
                Assert.IsNull(replay.Suffix(5));
                CollectionAssert.AreEqual(new[] { streams, esc, gnss, settings, gnss, gnss.TrimEnd() },
                    state.messages.Select(row => row.message).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                replay.CompleteStatusText(streams, warning, 107, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x010e00ff,
                    hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.CompleteStatusText(streams, warning, 1);
                replay.Status(esc, critical, 2);
                Assert.IsNull(replay.Suffix(0));
                Assert.AreEqual("预检失败：缺少电调遥测", replay.Suffix(1));
            }
        }

        [TestMethod]
        public void Px4ModernCommanderIndirectDisplayKeepsReleaseTextAndSeverity()
        {
            const string cancel = "[cal] calibration cancelled";
            const string kill = "Kill-switch engaged\t";
            const string newKill = "Kill engaged\t";
            const string fix = "Preflight: GPS fix too low";
            const string jam = "Preflight Fail: GPS signal jammed";
            const string horizontal = "Preflight Fail: GPS Horizontal Pos Error too high";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.CompleteStatusText(cancel, critical, 3280);
                replay.CompleteStatusText(kill, info, 3281);
                replay.CompleteStatusText(fix, critical, 3282);
                Assert.AreEqual("[cal] 校准已取消", replay.Suffix(0));
                Assert.AreEqual("紧急停止开关已开启", replay.Suffix(1));
                Assert.AreEqual("预检提示：GPS 定位等级过低", replay.Suffix(2));

                replay.CompleteStatusText(newKill, info, 3283);
                replay.CompleteStatusText(jam, critical, 3284);
                replay.CompleteStatusText(kill.TrimEnd(), info, 3285);
                replay.CompleteStatusText(fix, warning, 3286);
                replay.CompleteStatusText(cancel, critical, 3287, component: 42);
                for (int i = 3; i <= 6; i++)
                    Assert.IsNull(replay.Suffix(i));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.AreEqual(kill, replay.Receiver.MAVlist[1, 1].cs.messages[1].message);
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x011200ff,
                    hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
                replay.CompleteStatusText(newKill, critical, 3288);
                replay.CompleteStatusText(jam, critical, 3289);
                replay.CompleteStatusText("Preflight: Strong magnetic interference", warning, 3290);
                replay.CompleteStatusText(fix, warning, 3291);
                replay.CompleteStatusText(horizontal, critical, 3292);
                Assert.AreEqual("电机急停已启用", replay.Suffix(0));
                Assert.AreEqual("预检失败：GPS 信号受到干扰", replay.Suffix(1));
                Assert.AreEqual("预检提示：强磁干扰", replay.Suffix(2));
                Assert.AreEqual("预检提示：GPS 定位等级过低", replay.Suffix(3));
                Assert.AreEqual("预检失败：GPS 水平位置误差过大", replay.Suffix(4));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb9 });
                replay.CompleteStatusText(cancel, critical, 3293);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4ModernIridiumStatusTranslatesOnlyTheUnambiguousStockDevice()
        {
            const string enabled = "Enable transmitting with IRIDIUM mavlink on device /dev/iridium\t";
            const string disabled = "Disable transmitting with IRIDIUM mavlink on device /dev/iridium\t";
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(enabled.Substring(0, 50), info, 3270);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);

                replay.CompleteStatusText(enabled, info, 3271);
                replay.CompleteStatusText(disabled, info, 3272);
                Assert.AreEqual("设备 /dev/iridium 的 IRIDIUM MAVLink 发送已启用", replay.Suffix(0));
                Assert.AreEqual("设备 /dev/iridium 的 IRIDIUM MAVLink 发送已停用", replay.Suffix(1));
                replay.CompleteStatusText(enabled.Replace("/dev/iridium", "/dev/ttyS2"), info, 3273);
                replay.CompleteStatusText(enabled.Replace("\t", " by command\t"), info, 3274);
                replay.CompleteStatusText(disabled, MAV_SEVERITY.WARNING, 3275);
                replay.CompleteStatusText(enabled, info, 3276, component: 42);
                for (int i = 2; i <= 4; i++)
                    Assert.IsNull(replay.Suffix(i));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.AreEqual(enabled, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
            }
        }

        [TestMethod]
        public void Px4ModernEscDisplayKeepsMotorNumbersAndRequiresKnownFaultAndCompleteFrame()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const string offline = "ESC12 ESC2 ESC11 ESC5 ESC1 ESC3 ESC8 ESC10 offline. Land now!\t";
            const string fault = "ESC12: motor over temperature. Reduce throttle \t";
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x010e00ff,
                    hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(offline.Substring(0, 50), critical, 3260);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);

                replay.CompleteStatusText(offline, critical, 3261);
                replay.CompleteStatusText(fault, emergency, 3262);
                replay.Status("ESC13 offline. \t", critical, 3263);
                replay.Status("ESC2: motor over temperature. Land now! \t", emergency, 3264);
                replay.Status("ESC2: over voltage.  \t", critical, 3265);
                replay.Status("ESC2: over RPM. Reduce throttle \t", emergency, 3266);
                replay.CompleteStatusText(fault, emergency, 3267, component: 42);
                Assert.IsNotNull(replay.Suffix(0));
                StringAssert.Contains(replay.Suffix(0), "ESC12 ESC2 ESC11 ESC5 ESC1 ESC3 ESC8 ESC10");
                Assert.IsNotNull(replay.Suffix(1));
                StringAssert.Contains(replay.Suffix(1), "减小油门");
                for (int i = 2; i <= 5; i++)
                    Assert.IsNull(replay.Suffix(i));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.AreEqual(offline, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
            }
        }

        [TestMethod]
        public void Px4ModernArmDisarmParameterDisplayRequiresCompleteSourceText()
        {
            const string raw = "Unsupported ARM_DISARM param: -2.125\t";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            var hash = new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 };
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010e00ff, hash: hash);
                replay.CompleteStatusText(raw, critical, 3250);
                replay.CompleteStatusText(raw.TrimEnd('\t'), critical, 3251);
                replay.CompleteStatusText(raw.Replace("2.125", "2.12"), critical, 3252);
                replay.CompleteStatusText(raw.Replace("2.125", "3.125"), MAV_SEVERITY.WARNING, 3253);
                replay.CompleteStatusText(raw, critical, 3254, component: 42);
                Assert.AreEqual("不支持的 ARM_DISARM 参数：-2.125", replay.Suffix(0));
                for (int i = 1; i <= 3; i++)
                    Assert.IsNull(replay.Suffix(i));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.AreEqual(raw, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
            }

            using (var replay = new Replay())
            {
                hash[7] ^= 1;
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010e00ff, hash: hash);
                replay.CompleteStatusText(raw, critical, 3250);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalFixedCivilianNoticesRetainSourceSpellingAndFullFrames()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string airspeed = "PREFLIGHT FAIL: AIRSPEED SENSOR MISSING";
            const string settings = "settings loaded";
            const string retired = "CASA Outback Challenge rules (NAV_DLL_ACT = 4) retired";
            const string landing = "Landing detected	";
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0,
                    hash: new byte[] { 0x6b, 0x27, 0x63, 0x7f, 0x67, 0x35, 0x1d, 0x40 });
                replay.Status(airspeed, critical, 0);
                replay.Status(settings, info, 0);
                replay.Status(airspeed, info, 0);
                replay.Status("Continue mission cmd", critical, 0);
                Assert.AreEqual("预检失败：缺少空速传感器", replay.Suffix(0));
                Assert.AreEqual("设置已加载", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.AreEqual("继续航线指令", replay.Suffix(3));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010b00ff,
                    hash: new byte[] { 0, 0, 0, 0xa9, 0x03, 0x09, 0xdb, 0x71 });
                replay.Status(retired.Substring(0, 50), critical, 100);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                Assert.AreEqual(0, state.messages.Count);
                replay.CompleteStatusText(retired, critical, 101);
                replay.Status("Error loading settings", critical, 102);
                replay.Status(airspeed, critical, 103);
                Assert.AreEqual("CASA Outback Challenge 规则（NAV_DLL_ACT = 4）已停用", replay.Suffix(0));
                Assert.AreEqual("加载设置失败", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                CollectionAssert.AreEqual(new[] { retired, "Error loading settings", airspeed },
                    state.messages.Select(row => row.message).ToArray());
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x010e00ff,
                    hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                replay.Status(landing, info, 1);
                replay.Status(landing.TrimEnd(), info, 2);
                Assert.AreEqual("检测到着陆", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                replay.Status(landing, info, 3, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
        }

        [TestMethod]
        public void Px4CivilianNavigationStatusPreservesRawSeverityAndSourceFallback()
        {
            const string failure = "Critical failure detected: lockdown\t";
            const string denied = "Takeoff denied! Please disarm and retry\t";
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010d03ff,
                    hash: new byte[] { 0, 0, 0, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c });
                replay.Status(failure, MAV_SEVERITY.EMERGENCY, 1);
                replay.Status(failure, MAV_SEVERITY.CRITICAL, 2);
                replay.Status(failure.TrimEnd(), MAV_SEVERITY.EMERGENCY, 3);
                replay.Status(denied, MAV_SEVERITY.CRITICAL, 4);
                Assert.AreEqual("检测到严重故障：进入锁定保护", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.AreEqual("起飞被拒绝！请先上锁再重试", replay.Suffix(3));
                var state = replay.Receiver.MAVlist[1, 1].cs;
                CollectionAssert.AreEqual(new[] { failure, failure, failure.TrimEnd(), denied },
                    state.messages.Select(row => row.message).ToArray());
                Assert.AreEqual((byte)MAV_SEVERITY.EMERGENCY, state.messages[0].severity);
                Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                replay.Status(denied, MAV_SEVERITY.CRITICAL, 5, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010d03ff, hash: new byte[8]);
                replay.Status(denied, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4EarlierReleaseSensorAndStorageDiagnosticsStayListOnly()
        {
            const string sd = "Preflight Fail: Missing FMU SD Card";
            const string crash = "Preflight Fail: Crash dumps present on SD";
            const string logger = "[logger] Not logging; SD almost full:";
            var versions = new[]
            {
                (Version: 0x010d03ffu, Hash: new byte[] { 0, 0, 0, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c }, ModernDiagnostics: false),
                (Version: 0x010f00ffu, Hash: new byte[] { 0, 0, 0, 0x78, 0xb6, 0x63, 0xe7, 0x30 }, ModernDiagnostics: true),
                (Version: 0x011000ffu, Hash: new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e }, ModernDiagnostics: true),
            };

            foreach (var proof in versions)
            foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: vehicle, version: proof.Version, hash: proof.Hash);
                    var notices = new List<(string Raw, MAV_SEVERITY Level, string Chinese)>
                    {
                        (sd, MAV_SEVERITY.CRITICAL, proof.ModernDiagnostics ? "预检失败：缺少 FMU 的 SD 卡" : null),
                        (crash, MAV_SEVERITY.CRITICAL, proof.ModernDiagnostics ? "预检失败：SD 卡上有崩溃转储" : null),
                        (logger + " 0 MiB\t", MAV_SEVERITY.CRITICAL, "[logger] 未记录日志，SD 卡空间即将用尽（0 MiB）"),
                        (logger + " 49 MiB\t", MAV_SEVERITY.CRITICAL, "[logger] 未记录日志，SD 卡空间即将用尽（49 MiB）"),
                        (logger + " 50 MiB\t", MAV_SEVERITY.CRITICAL, null),
                        (logger + " 3 MiB", MAV_SEVERITY.CRITICAL, null),
                        (logger + " 3 MiB\t", MAV_SEVERITY.WARNING, null),
                        ("[logger] logs/private.ulg\t", MAV_SEVERITY.INFO, null),
                        ("Preflight Fail: Gyro Sensor 4 missing", MAV_SEVERITY.CRITICAL, null),
                        ("Preflight Fail: Gyro Sensor 0 missing", MAV_SEVERITY.WARNING, null),
                        ("Preflight Fail: Power module not connected", MAV_SEVERITY.CRITICAL,
                            proof.ModernDiagnostics ? "预检失败：电源模块未连接" : null),
                    };
                    foreach (var format in NumberedHealthNotices)
                    {
                        // The 1.13.3 sender shares six spellings with later releases. For the other
                        // eight entries it emits the aliases, so the later spellings remain raw here.
                        bool hasReviewedSpelling = proof.ModernDiagnostics ||
                                                    !LegacyNumberedHealthAliases.ContainsKey(format.Raw);
                        for (int index = 0; index < 4; index++)
                            notices.Add((string.Format(CultureInfo.InvariantCulture, format.Raw, index),
                                MAV_SEVERITY.CRITICAL, hasReviewedSpelling
                                    ? string.Format(CultureInfo.InvariantCulture, format.Chinese, index) : null));
                    }

                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < notices.Count; i++)
                    {
                        var row = notices[i];
                        replay.Status(row.Raw, row.Level, (ushort)(1350 + i));
                        Assert.AreEqual(row.Chinese, replay.Suffix(i), $"{proof.Version:X8}/{vehicle}: {row.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                    CollectionAssert.AreEqual(notices.Select(n => n.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(notices.Select(n => (byte)n.Level).ToArray(), state.messages.Select(row => row.severity).ToArray());
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Assert.IsNull(replay.Suffix(2));
                }
            }

            var exact = versions[2];
            var vendor = (byte[])exact.Hash.Clone();
            vendor[0] = 1;
            var unsupportedSources = new[]
            {
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, 0x01100080u, exact.Hash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, exact.Version, versions[1].Hash),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.FIXED_WING, exact.Version, vendor),
                (MAV_AUTOPILOT.PX4, MAV_TYPE.GROUND_ROVER, exact.Version, exact.Hash),
                (MAV_AUTOPILOT.ARDUPILOTMEGA, MAV_TYPE.FIXED_WING, exact.Version, exact.Hash),
            };
            foreach (var (autopilot, vehicle, version, hash) in unsupportedSources)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(autopilot, vehicle, version, hash);
                    replay.Status(sd, MAV_SEVERITY.CRITICAL, 1450);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: exact.Version, hash: exact.Hash);
                replay.Status(sd + "\0extra", MAV_SEVERITY.CRITICAL, 1451);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1452, component: 42);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1453, system: 2);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1454);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));
                int verifiedRow = replay.Receiver.MAVlist[1, 1].cs.messages.Count - 1;
                Assert.AreEqual("预检失败：缺少 FMU 的 SD 卡", replay.Suffix(verifiedRow));
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: exact.Version, hash: exact.Hash);
                Assert.IsNull(replay.Suffix(verifiedRow));
            }

            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status(logger + " 49 MiB\t", MAV_SEVERITY.CRITICAL, 1455);
                Assert.AreEqual("[logger] 未记录日志，SD 卡空间即将用尽（49 MiB）", replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px4HistoricalBatteryFaultsUseTheirOwnReasonsAndBatteryCount()
        {
            var releases = new[]
            {
                (Version: 0x010f00ffu, Hash: new byte[] { 0, 0, 0, 0x78, 0xb6, 0x63, 0xe7, 0x30 }, HasLegacyTemperature: true),
                (Version: 0x011000ffu, Hash: new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e }, HasLegacyTemperature: false),
            };
            var faults = new[]
            {
                (Reason: "under voltage", Chinese: "欠压", LegacyTemperature: (bool?)null),
                (Reason: "over voltage", Chinese: "过压", LegacyTemperature: (bool?)null),
                (Reason: "cell fault", Chinese: "电芯故障", LegacyTemperature: (bool?)null),
                (Reason: "over current", Chinese: "过流", LegacyTemperature: (bool?)null),
                (Reason: "critical temperature", Chinese: "温度达到临界值", LegacyTemperature: (bool?)true),
                (Reason: "near temperature limit", Chinese: "温度接近上限", LegacyTemperature: (bool?)true),
                (Reason: "over temperature", Chinese: "温度过高", LegacyTemperature: (bool?)false),
                (Reason: "failed to arm", Chinese: "解锁失败", LegacyTemperature: (bool?)false),
                (Reason: "under temperature", Chinese: "温度过低", LegacyTemperature: (bool?)null),
                (Reason: "voltage mismatch", Chinese: "电压不匹配", LegacyTemperature: (bool?)null),
                (Reason: "incompatible firmware", Chinese: "固件不兼容", LegacyTemperature: (bool?)null),
                (Reason: "incompatible model", Chinese: "型号不兼容", LegacyTemperature: (bool?)null),
                (Reason: "hardware fault", Chinese: "硬件故障", LegacyTemperature: (bool?)null),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                    var notices = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>
                    {
                        ("Battery 0: under voltage.  \t", MAV_SEVERITY.EMERGENCY, null),
                        ("Battery 5: under voltage.  \t", MAV_SEVERITY.EMERGENCY, null),
                        ("Battery 4: under voltage.  \t", MAV_SEVERITY.CRITICAL, null),
                        ("Battery 4: under voltage. \t", MAV_SEVERITY.EMERGENCY, null),
                        ("Battery 4: under voltage. Reduce throttle \t", MAV_SEVERITY.EMERGENCY, null),
                        ("Battery 4: unknown.  \t", MAV_SEVERITY.EMERGENCY, null),
                        // Both releases emit two spaces with an empty ESC action before the final tab.
                        ("ESC1: over current.  \t", MAV_SEVERITY.EMERGENCY, "电调 1：过流。"),
                        ("ESC1: over current. \t", MAV_SEVERITY.EMERGENCY, null),
                        ("ESC1: over current.  ", MAV_SEVERITY.EMERGENCY, null),
                        ("ESC1: over current.  \t", MAV_SEVERITY.WARNING, null),
                    };
                    foreach (var fault in faults)
                    for (int battery = 1; battery <= 4; battery++)
                    {
                        string prefix = $"Battery {battery}: {fault.Reason}. ";
                        bool supported = !fault.LegacyTemperature.HasValue ||
                                         fault.LegacyTemperature.Value == release.HasLegacyTemperature;
                        string translation = supported ? $"{battery} 号电池：{fault.Chinese}" : null;
                        notices.Add((prefix + " \t", MAV_SEVERITY.EMERGENCY, translation));
                        notices.Add((prefix + "Land now! \t", MAV_SEVERITY.EMERGENCY,
                            supported ? translation + "。请立即着陆" : null));
                    }

                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < notices.Count; i++)
                    {
                        var notice = notices[i];
                        replay.Status(notice.Raw, notice.Severity, (ushort)(1500 + i));
                        Assert.AreEqual(notice.Chinese, replay.Suffix(i),
                            $"{release.Version:X8}/{vehicle}: {notice.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                    CollectionAssert.AreEqual(notices.Select(n => n.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(notices.Select(n => (byte)n.Severity).ToArray(), state.messages.Select(row => row.severity).ToArray());
                }
            }

            using (var replay = new Replay())
            {
                var exact = releases[1];
                var vendorHash = (byte[])exact.Hash.Clone();
                vendorHash[2] = 1;
                replay.Prove(version: exact.Version, hash: vendorHash);
                replay.Status("Battery 4: under voltage.  \t", MAV_SEVERITY.EMERGENCY, 1650);
                Assert.IsNull(replay.Suffix(0));
            }

            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status("Battery 4: under voltage.  \t", MAV_SEVERITY.EMERGENCY, 1651);
                replay.Status("Battery 3: under voltage.  \t", MAV_SEVERITY.EMERGENCY, 1652);
                Assert.IsNull(replay.Suffix(0));
                Assert.AreEqual("3 号电池：欠压", replay.Suffix(1));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4CompassDiagnosticsUseVerifiedAirframeAndPreserveNumbers()
        {
            const string compassCount = "Preflight Fail: Found 0 compass (required: 4)";
            const string compassCountChinese = "预检失败：找到 0 个罗盘，需要 4 个";
            const string compassAngle = "Preflight Fail: Compasses 180° inconsistent";
            const string compassAngleChinese = "预检失败：罗盘读数相差 180°";
            var identities = new[]
            {
                (Version: 0x010f00ffu, Hash: new byte[] { 0, 0, 0, 0x78, 0xb6, 0x63, 0xe7, 0x30 }),
                (Version: 0x011000ffu, Hash: new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e }),
                (Version: 0x011100ffu, Hash: Px4Hash),
                (Version: 0x011200ffu, Hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 }),
            };
            var cases = new[]
            {
                (Raw: compassCount, Level: MAV_SEVERITY.CRITICAL, Chinese: compassCountChinese),
                (Raw: "Preflight Fail: Found 2 compass (required: 3)", Level: MAV_SEVERITY.CRITICAL,
                    Chinese: "预检失败：找到 2 个罗盘，需要 3 个"),
                (Raw: compassAngle, Level: MAV_SEVERITY.CRITICAL, Chinese: compassAngleChinese),
                (Raw: "Preflight Fail: Compasses 61° inconsistent", Level: MAV_SEVERITY.CRITICAL,
                    Chinese: "预检失败：罗盘读数相差 61°"),
                (Raw: "Preflight Fail: Found 5 compass (required: 4)", Level: MAV_SEVERITY.CRITICAL, Chinese: null),
                (Raw: "Preflight Fail: Found 0 compass (required: 0)", Level: MAV_SEVERITY.CRITICAL, Chinese: null),
                (Raw: "Preflight Fail: Compasses 181° inconsistent", Level: MAV_SEVERITY.CRITICAL, Chinese: null),
                (Raw: "Preflight Fail: Compasses 061° inconsistent", Level: MAV_SEVERITY.CRITICAL, Chinese: null),
                (Raw: compassAngle + " ", Level: MAV_SEVERITY.CRITICAL, Chinese: null),
                (Raw: compassCount, Level: MAV_SEVERITY.WARNING, Chinese: null),
            };
            var types = new[]
            {
                MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR, MAV_TYPE.HEXAROTOR, MAV_TYPE.OCTOROTOR, MAV_TYPE.TRICOPTER,
            };

            foreach (var identity in identities)
            foreach (var type in types)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: type, version: identity.Version, hash: identity.Hash);
                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < cases.Length; i++)
                    {
                        var item = cases[i];
                        replay.Status(item.Raw, item.Level, (ushort)(2100 + i));
                        Assert.AreEqual(item.Chinese, replay.Suffix(i), $"{identity.Version:X8}/{type}: {item.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                    var rows = state.messages.ToArray();
                    CollectionAssert.AreEqual(cases.Select(x => x.Raw).ToArray(), rows.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(cases.Select(x => (byte)x.Level).ToArray(), rows.Select(row => row.severity).ToArray());
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            var exact = identities[3];
            var vendor = (byte[])exact.Hash.Clone();
            vendor[0] = 1;
            foreach (var rejected in new[]
            {
                (Type: MAV_TYPE.FIXED_WING, Version: 0x01120080u, Hash: exact.Hash),
                (Type: MAV_TYPE.FIXED_WING, Version: exact.Version, Hash: Px4Hash),
                (Type: MAV_TYPE.FIXED_WING, Version: exact.Version, Hash: vendor),
                (Type: MAV_TYPE.GROUND_ROVER, Version: exact.Version, Hash: exact.Hash),
                (Type: MAV_TYPE.QUADROTOR, Version: 0x010d03ffu, Hash: new byte[] { 0, 0, 0, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c }),
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: rejected.Type, version: rejected.Version, hash: rejected.Hash);
                    replay.Status(compassCount, MAV_SEVERITY.CRITICAL, 2130);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: exact.Version, hash: exact.Hash);
                replay.Status(compassAngle + "\0x", MAV_SEVERITY.CRITICAL, 2131);
                replay.Status(compassAngle, MAV_SEVERITY.CRITICAL, 2132, component: 42);
                replay.Status(compassAngle, MAV_SEVERITY.CRITICAL, 2133, system: 2);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));

                replay.Status(compassAngle, MAV_SEVERITY.CRITICAL, 2134);
                int verifiedRow = replay.Receiver.MAVlist[1, 1].cs.messages.Count - 1;
                Assert.AreEqual(compassAngleChinese, replay.Suffix(verifiedRow));
                replay.Prove(vehicle: MAV_TYPE.TRICOPTER, version: exact.Version, hash: exact.Hash);
                Assert.IsNull(replay.Suffix(verifiedRow));
            }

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
                    replay.Prove(vehicle: MAV_TYPE.TRICOPTER, version: exact.Version, hash: exact.Hash);
                    replay.Status(compassCount, MAV_SEVERITY.CRITICAL, 2135);
                    replay.Status(compassAngle, MAV_SEVERITY.CRITICAL, 2136);
                    Assert.AreEqual(compassCountChinese, replay.Suffix(0));
                    Assert.AreEqual(compassAngleChinese, replay.Suffix(1));
                    CollectionAssert.AreEqual(new[] { compassCountChinese, compassAngleChinese }, speaker.Accepted);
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
        public void Px4GroundStationLinkDiagnosticsHaveSeparateDisplayAndSpeechScopes() =>
            AssertPx4ReplayNotices(new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Preflight Fail: No connection to the GCS", MAV_SEVERITY.WARNING, "预检失败：未连接到地面站"),
                ("Connection to ground station lost\t", MAV_SEVERITY.INFO, "与地面站的连接已断开"),
                ("GCS connection regained\t", MAV_SEVERITY.INFO, "地面站连接已恢复"),
            }, expectedSpeech: new[]
            {
                "预检失败：未连接到地面站", "与地面站的连接已断开", "地面站连接已恢复",
            });

        [TestMethod]
        [DoNotParallelize]
        public void Px4OnboardLinkDiagnosticsKeepReplayDisplayAndVerifiedLossSpeech()
        {
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Connection to mission computer lost\t", MAV_SEVERITY.CRITICAL, "与任务计算机的连接已断开"),
                ("Onboard controller regained\t", MAV_SEVERITY.INFO, "机载控制器连接已恢复"),
                ("High latency data link lost\t", MAV_SEVERITY.CRITICAL, "高延迟数据链路已断开"),
            };
            AssertPx4ReplayNotices(notices, expectedSpeech: notices.Select(n => n.Chinese).ToArray(),
                sharedHealth: true);
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4EstimatorReceiverAndLinkSpeechKeepExactWireScopes()
        {
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    Settings.Instance["severity"] = "4";
                    speaker.Accepted.Clear();
                    replay.Status("GCS connection regained\t", MAV_SEVERITY.INFO, 1);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    ushort id = 2;
                    void Check(string raw, MAV_SEVERITY level, string chinese)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, speaker.Accepted.Last(), $"{version:X8}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                    }

                    const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
                    Check("[lpe] GPS timeout ", critical, "[lpe] GPS数据超时");
                    Check("[lpe] GPS timeout", critical, null);
                    Check("[lpe] GPS timeout ", MAV_SEVERITY.WARNING, null);
                    Check("[lpe] baro fault, r  1.25 m, beta  2.50", critical, "[lpe] 气压计故障：残差 r  1.25 m，beta  2.50");
                    Check("[lpe] baro fault, r 1.25 m, beta  2.50", critical, null);
                    Check("Septentrio: Device paths must be different", critical,
                        version >= 0x010f0000 ? "Septentrio：设备路径必须不同" : null);
                    Check("Septentrio: Baud rate 115200 is unsupported, falling back to default 230400", critical, null);
                    Check("MAVLink signing: blank key rejected", critical,
                        version == 0x011200ff ? "MAVLink 签名：空密钥被拒绝" : null);
                    Check("MAVLink signing: SETUP_SIGNING for 1/2 not forwarded", MAV_SEVERITY.WARNING,
                        version == 0x011200ff ? "MAVLink 签名：发往 1/2 的 SETUP_SIGNING 未转发" : null);
                    Check("MAVLink signing: SETUP_SIGNING for 256/2 not forwarded", MAV_SEVERITY.WARNING, null);
                    Settings.Instance["severity"] = "6";
                    Check("GCS connection regained\t", MAV_SEVERITY.INFO, "地面站连接已恢复");
                    Check("GCS connection regained", MAV_SEVERITY.INFO, null);
                    Check("OpenDroneID system regained\t", MAV_SEVERITY.INFO,
                        version < 0x01100000 ? "OpenDroneID 系统连接已恢复" : null);
                    Check("Remote ID system regained\t", MAV_SEVERITY.INFO,
                        version >= 0x01100000 ? "Remote ID 系统连接已恢复" : null);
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
        public void Px4LinkDeviceSpeechRequiresStockPathOrExactNodeRange()
        {
            const string device = "Enable transmitting with IRIDIUM mavlink on device /dev/iridium\t";
            const string disabled = "Disable transmitting with IRIDIUM mavlink on device /dev/iridium\t";
            const string node = "CAN node 105 blocked by MAV camera (reassign ID)\t";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "6";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    speaker.Accepted.Clear();
                    replay.Status(device.Substring(0, 50), MAV_SEVERITY.INFO, 1);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    replay.Status(device.Substring(50), MAV_SEVERITY.INFO, 1, sequence: 1);
                    replay.CompleteStatusText(disabled, MAV_SEVERITY.INFO, 2);
                    var other = device.Replace("/dev/iridium", "/dev/ttyS2");
                    replay.CompleteStatusText(other, MAV_SEVERITY.INFO, 3);
                    replay.CompleteStatusText(device, MAV_SEVERITY.WARNING, 4);
                    replay.CompleteStatusText(node, MAV_SEVERITY.WARNING, 5);
                    replay.CompleteStatusText(node.Replace("105", "106"), MAV_SEVERITY.WARNING, 6);
                    CollectionAssert.AreEqual(new[]
                    {
                        "设备 /dev/iridium 的 IRIDIUM MAVLink 发送已启用", "设备 /dev/iridium 的 IRIDIUM MAVLink 发送已停用",
                        other, device, version == 0x011200ff ? "CAN 节点 105 与 MAVLink 相机编号冲突，请重新分配编号" : node,
                        node.Replace("105", "106"),
                    }, speaker.Accepted);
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
        public void Px4FlightDetectionNoticesAreExactAndReplayOnly() =>
            AssertPx4ReplayNotices(new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Takeoff detected\t", MAV_SEVERITY.INFO, "检测到起飞"),
                ("Landing detected\t", MAV_SEVERITY.INFO, "检测到着陆"),
            });

        [TestMethod]
        [DoNotParallelize]
        public void Px4DistanceSensorDiagnosticsUseVerifiedVersionsForSpeechAndReplayDisplay()
        {
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Preflight Fail: Distance Sensor 0 missing", MAV_SEVERITY.CRITICAL, "预检失败：缺少测距传感器 0"),
                ("Preflight Fail: No valid distance sensor 3 data", MAV_SEVERITY.CRITICAL, "预检失败：测距传感器 3 无有效数据"),
                ("Preflight Fail: Distance Sensor 3 missing", MAV_SEVERITY.CRITICAL, "预检失败：缺少测距传感器 3"),
                ("Preflight Fail: No valid distance sensor 0 data", MAV_SEVERITY.CRITICAL, "预检失败：测距传感器 0 无有效数据"),
            };
            AssertPx4ReplayNotices(notices, nonReplayType: MAV_TYPE.QUADROTOR,
                expectedSpeech: notices.Select(n => n.Chinese).ToArray(), sharedHealth: true);

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x011200ff,
                    hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
                replay.Status("Preflight Fail: Distance Sensor 10 missing", MAV_SEVERITY.CRITICAL, 2250);
                replay.Status("Preflight Fail: No valid distance sensor 03 data", MAV_SEVERITY.CRITICAL, 2251);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4GnssFusionStateNoticesKeepSeparateInfoAndWarningSpeech() =>
            AssertPx4ReplayNotices(new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                (FusionStarted, MAV_SEVERITY.INFO, "GNSS 数据融合已开始"),
                (FusionStopped, MAV_SEVERITY.WARNING, "GNSS 数据融合已停止"),
            }, nonReplayType: MAV_TYPE.QUADROTOR, expectedSpeech: new[] { "GNSS 数据融合已开始", "GNSS 数据融合已停止" },
                sharedHealth: true);

        [TestMethod]
        [DoNotParallelize]
        public void Px4ImuClippingNoticesKeepReplayDisplayAndUseVerifiedSpeech()
        {
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Accel 0 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, "加速度计 0 读数超量程，无法安全飞行！"),
                ("Gyro 3 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, "陀螺仪 3 读数超量程，无法安全飞行！"),
                ("Accel 3 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, "加速度计 3 读数超量程，无法安全飞行！"),
                ("Gyro 0 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, "陀螺仪 0 读数超量程，无法安全飞行！"),
            };
            AssertPx4ReplayNotices(notices, nonReplayType: MAV_TYPE.QUADROTOR,
                expectedSpeech: notices.Select(notice => notice.Chinese).ToArray(), sharedHealth: true);

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.QUADROTOR, version: 0x011200ff,
                    hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 });
                replay.Status("Accel 4 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, 2270);
                replay.Status("Gyro 04 clipping, not safe to fly!\t", MAV_SEVERITY.CRITICAL, 2271);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4LogFileNoticesUseVerifiedPathsReplayOnly()
        {
            var paths = new[]
            {
                "/fs/microsd/log/sess001/log100.ulg",
                "/fs/microsd/log/2026-12-02/08_27_26.ulg",
                "/fs/microsd/log/sess65535/log999.ulg",
            };
            AssertPx4ReplayNotices(paths.Select(path =>
                (Raw: "[logger] " + path + "\t", Level: MAV_SEVERITY.INFO,
                    Chinese: "[logger] 准备打开日志文件：" + path)).ToArray(), nonReplayType: MAV_TYPE.QUADROTOR);

            // The source-pinned logger fallback admits the encrypted or replayed suffixes on the reviewed airframes.
            var fallbackPaths = new[]
            {
                "/fs/microsd/log/sess001/log100.ulge",
                "/fs/microsd/log/sess001/log100_replayed.ulg",
            };
            AssertPx4ReplayNotices(fallbackPaths.Select(path =>
                (Raw: "[logger] " + path + "\t", Level: MAV_SEVERITY.INFO,
                    Chinese: "[logger] 准备打开日志文件：" + path)).ToArray(), nonReplayType: MAV_TYPE.QUADROTOR,
                replayTypes: new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR });

            using (var replay = new Replay())
            {
                replay.Prove();
                var unknownPaths = new[]
                {
                    "/fs/microsd/mission_log/sess001/log100.ulg",
                    "/fs/microsd/log/sess00001/log100.ulg",
                    "/fs/microsd/log/sess65536/log100.ulg",
                    "/fs/microsd/log/sess001/log099.ulg",
                    "/fs/microsd/log/sess001/log100.ulgef",
                    "/fs/microsd/log/sess001/notice.ulg",
                    "/fs/microsd/log/sess001/log100_replay.ulg",
                };
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                for (int i = 0; i < unknownPaths.Length; i++)
                {
                    var raw = "[logger] " + unknownPaths[i] + "\t";
                    var id = (ushort)(2260 + i);
                    replay.Status(raw.Substring(0, Math.Min(50, raw.Length)), MAV_SEVERITY.INFO, id);
                    if (raw.Length >= 50)
                        replay.Status(raw.Substring(50), MAV_SEVERITY.INFO, id, sequence: 1);
                    Assert.AreEqual(raw, rows[i].message);
                    Assert.IsNull(replay.Suffix(i), unknownPaths[i]);
                }
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4SensorVoterNoticesUseVerifiedReplaySourcesAndCompleteFrames()
        {
            const MAV_SEVERITY level = MAV_SEVERITY.EMERGENCY;
            var kinds = new (string Raw, string Chinese)[]
            {
                ("Accel #0 fail:", "加速度计 #0 失效："),
                ("Gyro #1 fail:", "陀螺仪 #1 失效："),
                ("BARO #2 failed:", "气压计 #2 失效："),
                ("MAG #3 failed:", "磁力计 #3 失效："),
            };
            var timeouts = kinds.Select(kind =>
                (kind.Raw + "  TIMEOUT ERR CNT!\t", level, kind.Chinese + "超时、错误次数过多！")).ToArray();
            AssertPx4ReplayNotices(timeouts, nonReplayType: MAV_TYPE.QUADROTOR,
                expectedSpeech: timeouts.Select(notice => notice.Item3).ToArray(), sharedHealth: true);

            var fullNotices = kinds.Select(kind => (Raw: kind.Raw + "  OFF STALE TIMEOUT ERR CNT ERR DNST!\t",
                Chinese: kind.Chinese + "无数据、数据过期、超时、错误次数过多、错误密度过高！")).ToArray();
            var latestHash = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
            var releases = new[] { (Version: 0x011100ffu, Hash: Px4Hash), (Version: 0x011200ffu, Hash: latestHash) };
            var types = new[]
            {
                MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR, MAV_TYPE.HEXAROTOR, MAV_TYPE.OCTOROTOR, MAV_TYPE.TRICOPTER,
            };
            foreach (var release in releases)
            foreach (var type in types)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: type, version: release.Version, hash: release.Hash);
                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < fullNotices.Length; i++)
                    {
                        var notice = fullNotices[i];
                        var id = (ushort)(2370 + i);
                        replay.Status(notice.Raw.Substring(0, 50), level, id);
                        Assert.AreEqual(i, state.messages.Count);
                        replay.Status(notice.Raw.Substring(50), level, id, sequence: 1);
                        Assert.AreEqual(notice.Raw, state.messages[i].message);
                        Assert.AreEqual((byte)level, state.messages[i].severity);
                        Assert.AreEqual(notice.Chinese, replay.Suffix(i), $"{release.Version:X8}/{type}: {notice.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011200ff, hash: latestHash);
                replay.Status("MAG #3 failed:  ERR CNT TIMEOUT!\t", level, 2380);
                replay.Status("BARO #4 failed:  STALE!\t", level, 2381);
                replay.Status("Gyro #1 fail: !\t", level, 2382);
                var raw = fullNotices[2].Raw;
                replay.Status(raw.Substring(0, 50), MAV_SEVERITY.WARNING, 2383);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                Assert.AreEqual(3, rows.Count);
                replay.Status(raw.Substring(50), level, 2383, sequence: 1);
                Assert.AreEqual(raw, rows[3].message);
                for (int i = 0; i < rows.Count; i++)
                    Assert.IsNull(replay.Suffix(i));

                var suffix = new mavlink_statustext_t
                {
                    text = new byte[50], severity = (byte)level, id = 2384, chunk_seq = 1,
                };
                Encoding.UTF8.GetBytes(raw.Substring(50)).CopyTo(suffix.text, 0);
                var frame = new MavlinkParse().GenerateMAVLinkPacket20(MAVLINK_MSG_ID.STATUSTEXT, suffix, sysid: 1, compid: 1);
                var row = (DateTime.Now, raw, (byte)level);
                rows.Add(row);
                const BindingFlags nonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                var display = typeof(MAVLinkInterface).GetField("messageDisplay", nonPublicInstance).GetValue(replay.Receiver);
                var mark = display.GetType().GetMethod("MarkAssembled", nonPublicInstance);
                mark.Invoke(display, new object[] { rows, new MAVLinkMessage(frame), suffix, row, false });
                Assert.IsNull(replay.Suffix(rows.Count - 1));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4CalibrationStorageNoticesKeepExactReplayAndSpeech()
        {
            const MAV_SEVERITY level = MAV_SEVERITY.CRITICAL;
            const string wrappedSaveFailure = "[cal] calibration failed: calibration save failed";
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("ERROR: cannot open calibration storage", level, "错误：无法打开校准存储"),
                ("calibration save failed", level, "保存校准数据失败"),
                (wrappedSaveFailure, level, "[cal] 校准失败：保存校准数据失败"),
            };
            AssertPx4ReplayNotices(notices, nonReplayType: MAV_TYPE.QUADROTOR, sharedHealth: true,
                expectedSpeech: notices.Select(notice => notice.Chinese).ToArray());

            using (var replay = new Replay())
            {
                replay.Prove();
                replay.Status("[cal] calibration failed: to set parameters", level, 2390);
                replay.Status(wrappedSaveFailure.Replace("save", "read"), level, 2391);
                replay.Status(wrappedSaveFailure + "\t", level, 2392);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                Assert.AreEqual(2, rows.Count);
                replay.Status(string.Empty, level, 2392, sequence: 1);
                Assert.AreEqual(wrappedSaveFailure + "\t", rows[2].message);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4SeptentrioNoticesKeepVerifiedSourcesAndCompleteReplayText()
        {
            const string stream = "Septentrio: Logging stream should be different from main stream";
            const string baud = "Septentrio: Baud rate -2147483648 is unsupported, falling back to default 230400";
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Septentrio: Device paths must be different", MAV_SEVERITY.CRITICAL, "Septentrio：设备路径必须不同"),
                (stream, MAV_SEVERITY.WARNING, "Septentrio：日志数据流应与主数据流分开"),
                ("Septentrio: Failed to configure receiver internal logging", MAV_SEVERITY.WARNING,
                    "Septentrio：配置接收机内部日志失败"),
                (baud, MAV_SEVERITY.CRITICAL, "Septentrio：不支持波特率 -2147483648，改用默认值 230400"),
            };
            AssertPx4ReplayNotices(notices, nonReplayType: MAV_TYPE.FIXED_WING,
                expectedSpeech: notices.Select(n => n.Chinese).ToArray());

            using (var replay = new Replay())
            {
                var hash = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011200ff, hash: hash);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;

                replay.Status(stream.Substring(0, 50), MAV_SEVERITY.WARNING, 2400);
                Assert.AreEqual(0, rows.Count);
                replay.Status(stream.Substring(50), MAV_SEVERITY.CRITICAL, 2400, sequence: 1);
                Assert.AreEqual(stream, rows[0].message);
                Assert.IsNull(replay.Suffix(0));

                replay.CompleteStatusText(baud.Replace("230400", "230401"), MAV_SEVERITY.CRITICAL, 2401);
                replay.CompleteStatusText(baud.Replace("-2147483648", "2147483648"), MAV_SEVERITY.CRITICAL, 2402);
                replay.CompleteStatusText(baud.Replace("-2147483648", "+123456"), MAV_SEVERITY.CRITICAL, 2403);
                replay.CompleteStatusText(baud, MAV_SEVERITY.CRITICAL, 2404, component: 42);
                Assert.IsNull(replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));
                Assert.IsNull(replay.Suffix(3));
                Assert.IsNull(replay.Suffix(0, component: 42));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4HardwareAndStorageNoticesKeepReplayDisplayAndVerifiedEquipmentSpeech()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const string storageRead = "Mission storage: Unable to read from storage, type: {0}\t";
            var notices = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
            {
                ("Unable to write on micro SD\t", critical, "无法写入 microSD 卡"),
                ("Hardware fault: Camera capture disabled\t", MAV_SEVERITY.WARNING, "硬件故障：相机捕获已禁用"),
                ("Failed to communicate with IO, abort.\t", emergency, "无法与 I/O 模块通信，已中止"),
                ("IO protocol/firmware mismatch, abort.\t", emergency, "I/O 协议或固件不匹配，已中止"),
                ("[IO] config read fail, abort.\t", emergency, "[IO] 读取配置失败，已中止"),
                ("Mission storage: Unable to write to microSD\t", critical, "任务存储：无法写入 microSD 卡"),
                (string.Format(CultureInfo.InvariantCulture, storageRead, 0), critical, "任务存储：无法读取，类型 0"),
                (string.Format(CultureInfo.InvariantCulture, storageRead, 1), critical, "任务存储：无法读取，类型 1"),
                (string.Format(CultureInfo.InvariantCulture, storageRead, 2), critical, "任务存储：无法读取，类型 2"),
                ("Not enough bandwidth to enable log streaming\t", critical, "带宽不足，无法启用日志流"),
            };
            AssertPx4ReplayNotices(notices, nonReplayType: MAV_TYPE.FIXED_WING, sharedHealth: true,
                expectedSpeech: notices.Select(notice => notice.Chinese).ToArray());

            using (var replay = new Replay())
            {
                var hash = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011200ff, hash: hash);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                var read = string.Format(CultureInfo.InvariantCulture, storageRead, 2);
                replay.Status(read.Substring(0, 50), critical, 2410);
                Assert.AreEqual(0, rows.Count);
                replay.Status(read.Substring(50), MAV_SEVERITY.WARNING, 2410, sequence: 1);
                Assert.AreEqual(read, rows[0].message);
                Assert.IsNull(replay.Suffix(0));

                foreach (var type in new[] { "-1", "3", "255", "00" })
                {
                    var raw = string.Format(CultureInfo.InvariantCulture, storageRead, type);
                    replay.CompleteStatusText(raw, critical, (ushort)(2411 + rows.Count));
                    Assert.AreEqual(raw, rows[rows.Count - 1].message);
                    Assert.IsNull(replay.Suffix(rows.Count - 1));
                }

                replay.CompleteStatusText(read, critical, 2420, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.Status("Hardware fault: GPS PPS disabled\t", MAV_SEVERITY.WARNING, 2421);
                replay.Status("IO RC config upload fail\t", critical, 2422);
                replay.Status("Transponder Failure\t", MAV_SEVERITY.INFO, 2423);
                for (int i = rows.Count - 3; i < rows.Count; i++)
                    Assert.IsNull(replay.Suffix(i));
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void TLogMessageListKeepsVerifiedCaptionsThroughPauseAndEndOfFile()
        {
            using (var replay = new Replay())
            {
                const string distance = "Preflight Fail: Distance Sensor 0 missing";
                const string mission = "Mission storage: Unable to read from storage, type: 2\t";
                var hash = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
                replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: 0x011200ff, hash: hash);
                var receiver = replay.Receiver;
                var rows = receiver.MAV.cs.messages;
                replay.Status(distance, MAV_SEVERITY.CRITICAL, 2430);
                var first = rows[0];
                Assert.AreEqual("预检失败：缺少测距传感器 0", replay.Suffix(0));

                receiver.logreadmode = false;
                Assert.AreEqual("预检失败：缺少测距传感器 0", replay.Suffix(0));
                Assert.AreEqual(first, rows[0]);
                receiver.logreadmode = true;

                replay.Status(mission.Substring(0, 50), MAV_SEVERITY.CRITICAL, 2431);
                Assert.AreEqual(1, rows.Count);
                replay.Status(mission.Substring(50), MAV_SEVERITY.CRITICAL, 2431, sequence: 1);
                replay.Status("Preflight Fail: No valid distance sensor 3 data", MAV_SEVERITY.CRITICAL, 2432, component: 42);
                Assert.AreEqual("任务存储：无法读取，类型 2", replay.Suffix(1));
                Assert.AreEqual(mission, rows[1].message);
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(2));

                var beforeEnd = rows.ToArray();
                receiver.logreadmode = false;
                CollectionAssert.AreEqual(beforeEnd, rows.ToArray());
                Assert.AreEqual("预检失败：缺少测距传感器 0", replay.Suffix(0));
                Assert.AreEqual("任务存储：无法读取，类型 2", replay.Suffix(1));
                Assert.IsNull(replay.Suffix(2));

                receiver.SeekLogPlayback(0);
                Assert.AreNotSame(rows, receiver.MAV.cs.messages);
                Assert.IsNull(receiver.MessagesDisplaySuffix(rows, first));
            }

            using (var replay = new Replay())
            {
                const string warning = "Battery 2 is low 14.25V used 382 mAh";
                const string chinese = "电池 2电量低，电压 14.25 伏，已用 382 毫安时";
                replay.Prove(autopilot: MAV_AUTOPILOT.ARDUPILOTMEGA, vehicle: MAV_TYPE.FIXED_WING,
                    version: 0x040703ff, hash: Encoding.ASCII.GetBytes("d9c5097c"));
                var receiver = replay.Receiver;
                var state = receiver.MAV.cs;
                replay.Status(warning, MAV_SEVERITY.WARNING, 0);
                var rows = state.messages;
                var first = rows[0];
                Assert.AreEqual(chinese, replay.Suffix(0));
                Assert.AreEqual(warning + "  " + chinese, state.messageHighDisplay);

                receiver.logreadmode = false;
                Assert.AreEqual(chinese, replay.Suffix(0));
                Assert.AreEqual(warning, state.messageHighDisplay);
                Assert.AreEqual(first, rows[0]);

                using (var nextLog = new BinaryReader(new MemoryStream()))
                {
                    receiver.logplaybackfile = nextLog;
                    Assert.IsNull(receiver.MessagesDisplaySuffix(rows, first));
                }
            }
        }

        private static void AssertPx4ReplayNotices((string Raw, MAV_SEVERITY Level, string Chinese)[] notices,
            MAV_TYPE nonReplayType = MAV_TYPE.TRICOPTER, MAV_TYPE[] replayTypes = null, string[] expectedSpeech = null,
            bool sharedHealth = false)
        {
            var releases = new[]
            {
                (Version: 0x011100ffu, Hash: Px4Hash),
                (Version: 0x011200ffu, Hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 }),
            };
            var types = replayTypes ?? new[]
            {
                MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR, MAV_TYPE.HEXAROTOR, MAV_TYPE.OCTOROTOR, MAV_TYPE.TRICOPTER,
            };

            foreach (var release in releases)
            foreach (var type in types)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: type, version: release.Version, hash: release.Hash);
                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < notices.Length; i++)
                    {
                        var notice = notices[i];
                        replay.CompleteStatusText(notice.Raw, notice.Level, (ushort)(2200 + i));
                        Assert.AreEqual(notice.Chinese, replay.Suffix(i), $"{release.Version:X8}/{type}: {notice.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                    var rows = state.messages.ToArray();
                    CollectionAssert.AreEqual(notices.Select(n => n.Raw).ToArray(), rows.Select(row => row.message).ToArray());
                    CollectionAssert.AreEqual(notices.Select(n => (byte)n.Level).ToArray(), rows.Select(row => row.severity).ToArray());

                    for (int i = 0; i < notices.Length; i++)
                    {
                        var notice = notices[i];
                        var wrongLevel = notice.Level == MAV_SEVERITY.INFO ? MAV_SEVERITY.WARNING : MAV_SEVERITY.INFO;
                        var wrongText = notice.Raw.EndsWith("\t", StringComparison.Ordinal)
                            ? notice.Raw.TrimEnd('\t')
                            : notice.Raw + "\t";
                        replay.CompleteStatusText(notice.Raw, wrongLevel, (ushort)(2210 + 2 * i));
                        Assert.IsNull(replay.Suffix(state.messages.Count - 1));
                        replay.CompleteStatusText(wrongText, notice.Level, (ushort)(2211 + 2 * i));
                        Assert.IsNull(replay.Suffix(state.messages.Count - 1));
                    }
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            var first = notices[0];
            var exact = releases[1];
            var vendor = (byte[])exact.Hash.Clone();
            vendor[0] = 1;
            var wrongHash = (byte[])exact.Hash.Clone();
            wrongHash[7] ^= 1;
            foreach (var rejected in new[]
            {
                (Type: MAV_TYPE.FIXED_WING, Version: (exact.Version & 0xffffff00u) | 0x80u, Hash: exact.Hash),
                (Type: MAV_TYPE.FIXED_WING, Version: exact.Version, Hash: wrongHash),
                (Type: MAV_TYPE.FIXED_WING, Version: exact.Version, Hash: vendor),
                (Type: sharedHealth ? MAV_TYPE.GROUND_ROVER : MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, Version: exact.Version, Hash: exact.Hash),
                (Type: sharedHealth ? MAV_TYPE.GROUND_ROVER : MAV_TYPE.TRICOPTER, Version: 0x011000ffu,
                    Hash: new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e }),
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: rejected.Type, version: rejected.Version, hash: rejected.Hash);
                    replay.CompleteStatusText(first.Raw, first.Level, 2220);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: nonReplayType, version: exact.Version, hash: exact.Hash);
                replay.CompleteStatusText(first.Raw + "\0extra", first.Level, 2221);
                replay.CompleteStatusText(first.Raw, first.Level, 2222, component: 42);
                replay.CompleteStatusText(first.Raw, first.Level, 2223, system: 2);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));

                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                const BindingFlags nonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;
                var display = typeof(MAVLinkInterface).GetField("messageDisplay", nonPublicInstance).GetValue(replay.Receiver);
                var mark = display.GetType().GetMethod("Mark", nonPublicInstance);
                var markAssembled = display.GetType().GetMethod("MarkAssembled", nonPublicInstance);
                var codec = new MavlinkParse();
                for (int i = 0; i < notices.Length; i++)
                {
                    var notice = notices[i];
                    byte level = (byte)notice.Level;
                    bool assembled = notice.Raw.Length > 50;
                    var payload = new mavlink_statustext_t
                    {
                        text = new byte[50], severity = level, id = (ushort)(2240 + i),
                        chunk_seq = (byte)(assembled ? 1 : 0),
                    };
                    Encoding.UTF8.GetBytes(assembled ? notice.Raw.Substring(50) : notice.Raw).CopyTo(payload.text, 0);
                    var frame = codec.GenerateMAVLinkPacket20(MAVLINK_MSG_ID.STATUSTEXT, payload, sysid: 1, compid: 1);
                    var nonReplayRow = (DateTime.Now, notice.Raw, level);
                    rows.Add(nonReplayRow);

                    (assembled ? markAssembled : mark).Invoke(display,
                        new object[] { rows, new MAVLinkMessage(frame), payload, nonReplayRow, false });
                    Assert.IsNull(replay.Suffix(rows.Count - 1));
                }

                replay.CompleteStatusText(first.Raw, first.Level, 2243);
                int verifiedRow = rows.Count - 1;
                Assert.AreEqual(notices[0].Chinese, replay.Suffix(verifiedRow));
                replay.Prove(vehicle: MAV_TYPE.OCTOROTOR, version: exact.Version, hash: exact.Hash);
                Assert.IsNull(replay.Suffix(verifiedRow));
            }

            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "6";
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: exact.Version, hash: exact.Hash);
                    for (int i = 0; i < notices.Length; i++)
                        replay.CompleteStatusText(notices[i].Raw, notices[i].Level, (ushort)(2230 + i));
                    CollectionAssert.AreEqual(expectedSpeech ?? notices.Select(n => n.Raw).ToArray(), speaker.Accepted);
                }
            }
            finally
            {
                MAVLinkInterface.Speech = previousSpeaker;
                Settings.config = previousSettings;
            }
        }

        private static readonly (string Raw, string Chinese)[] NumberedHealthNotices =
        {
            ("Preflight Fail: Compass Sensor {0} missing", "预检失败：缺少罗盘传感器 {0}"),
            ("Preflight Fail: No valid data from Compass {0}", "预检失败：罗盘 {0} 无有效数据"),
            ("Preflight Fail: Compass {0} uncalibrated", "预检失败：罗盘 {0} 未校准"),
            ("Preflight Fail: Compass {0} fault", "预检失败：罗盘 {0} 故障"),
            ("Preflight Fail: Accel {0} inconsistent - check cal", "预检失败：加速度计 {0} 读数不一致，请检查校准"),
            ("Preflight Fail: Gyro {0} inconsistent - check cal", "预检失败：陀螺仪 {0} 读数不一致，请检查校准"),
            ("Preflight Fail: Accel Sensor {0} missing", "预检失败：缺少加速度计传感器 {0}"),
            ("Preflight Fail: No valid data from Accel {0}", "预检失败：加速度计 {0} 无有效数据"),
            ("Preflight Fail: Accel {0} uncalibrated", "预检失败：加速度计 {0} 未校准"),
            ("Preflight Fail: barometer {0} missing", "预检失败：缺少气压计 {0}"),
            ("Preflight Fail: No valid data from Baro {0}", "预检失败：气压计 {0} 无有效数据"),
            ("Preflight Fail: Gyro Sensor {0} missing", "预检失败：缺少陀螺仪传感器 {0}"),
            ("Preflight Fail: No valid data from Gyro {0}", "预检失败：陀螺仪 {0} 无有效数据"),
            ("Preflight Fail: Gyro {0} uncalibrated", "预检失败：陀螺仪 {0} 未校准"),
        };

        private static readonly Dictionary<string, string> LegacyNumberedHealthAliases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Preflight Fail: No valid data from Accel {0}"] = "Preflight Fail: no valid data from Accel {0}",
            ["Preflight Fail: No valid data from Gyro {0}"] = "Preflight Fail: no valid data from Gyro {0}",
            ["Preflight Fail: No valid data from Compass {0}"] = "Preflight Fail: no valid data from Compass {0}",
            ["Preflight Fail: No valid data from Baro {0}"] = "Preflight Fail: no valid data from Baro {0}",
            ["Preflight Fail: Accel {0} inconsistent - check cal"] = "Preflight Fail: Accel {0} inconsistent - Check Cal",
            ["Preflight Fail: Gyro {0} inconsistent - check cal"] = "Preflight Fail: Gyro {0} inconsistent - Check Cal",
            ["Preflight Fail: Compass {0} fault"] = "Preflight Fail: Compass #{0} fault",
            ["Preflight Fail: barometer {0} missing"] = "Preflight Fail: Baro Sensor {0} missing",
        };

        [TestMethod]
        public void Px413SensorPreflightUsesExactOfflineReleaseAndCompleteText()
        {
            const string accelRange = "Preflight Fail: Accel Range, hold still on arming";
            const string accelAdvice = "Preflight Advice: Accel 0 inconsistent - Check Cal";
            const string gyroAdvice = "Preflight Advice: Gyro {0} inconsistent - Check Cal";
            const string gyroAdviceChinese = "预检提示：陀螺仪 {0} 读数不一致，请检查校准";
            const string missing = "Preflight Fail: Gyro Sensor 0 missing";
            var releases = new[]
            {
                (Version: 0x010d00ffu, Hash: new byte[] { 0, 0, 0, 0x14, 0xc4, 0xcb, 0x23, 0x68 }),
                (Version: 0x010d01ffu, Hash: new byte[] { 0, 0, 0, 0xec, 0xe2, 0x29, 0x7f, 0xdc }),
                (Version: 0x010d02ffu, Hash: new byte[] { 0, 0, 0, 0xbf, 0x09, 0x2a, 0xa1, 0x46 }),
                (Version: 0x010d03ffu, Hash: new byte[] { 0, 0, 0, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c }),
            };
            foreach (var release in releases)
            foreach (var airframe in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: airframe, version: release.Version, hash: release.Hash);
                var cases = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>
                {
                    (accelRange, MAV_SEVERITY.CRITICAL, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    (accelRange, MAV_SEVERITY.INFO, null),
                    (missing, MAV_SEVERITY.WARNING, null),
                    ("Preflight Fail: Gyro Sensor 4 missing", MAV_SEVERITY.CRITICAL, null),
                    ("Preflight Fail: Gyro Sensor 00 missing", MAV_SEVERITY.CRITICAL, null),
                    ("Preflight Fail: Compass 1 fault", MAV_SEVERITY.CRITICAL, null),
                    ("Preflight Fail: No valid data from Accel 0", MAV_SEVERITY.CRITICAL, null),
                    ("Preflight Fail: Gyro Sensor 0 missin", MAV_SEVERITY.CRITICAL, null),
                    ("Preflight Advice: Gyro 0 inconsistent - Check Cal", MAV_SEVERITY.CRITICAL, null),
                };
                for (int index = 0; index < 4; index++)
                {
                    foreach (var notice in NumberedHealthNotices)
                    {
                        var raw = LegacyNumberedHealthAliases.TryGetValue(notice.Raw, out var alias) ? alias : notice.Raw;
                        cases.Add((string.Format(CultureInfo.InvariantCulture, raw, index), MAV_SEVERITY.CRITICAL,
                            string.Format(CultureInfo.InvariantCulture, notice.Chinese, index)));
                    }
                    cases.Add((string.Format(CultureInfo.InvariantCulture, gyroAdvice, index), MAV_SEVERITY.INFO,
                        string.Format(CultureInfo.InvariantCulture, gyroAdviceChinese, index)));
                }

                var state = replay.Receiver.MAVlist[1, 1].cs;
                for (int i = 0; i < cases.Count; i++)
                {
                    var item = cases[i];
                    replay.Status(item.Raw, item.Severity, (ushort)(2800 + i));
                    Assert.AreEqual(item.Chinese, replay.Suffix(i), $"{release.Version:X8}/{airframe}: {item.Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
                replay.Status(accelAdvice, MAV_SEVERITY.INFO, 0);
                Assert.IsNull(replay.Suffix(cases.Count));
                CollectionAssert.AreEqual(cases.Select(x => x.Raw).Concat(new[] { accelAdvice }).ToArray(),
                    state.messages.Select(x => x.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(x => (byte)x.Severity).Concat(new[] { (byte)MAV_SEVERITY.INFO }).ToArray(),
                    state.messages.Select(x => x.severity).ToArray());
                replay.Status(missing, MAV_SEVERITY.CRITICAL, 2990, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            var exact = releases[3];
            var otherVendor = (byte[])exact.Hash.Clone();
            otherVendor[0] = 1;
            using (var newer = new Replay())
            using (var wrongHash = new Replay())
            using (var prerelease = new Replay())
            using (var vendor = new Replay())
            using (var airframe = new Replay())
            using (var anotherSystem = new Replay())
            {
                newer.Prove();
                wrongHash.Prove(version: exact.Version, hash: releases[0].Hash);
                prerelease.Prove(version: 0x010d0380u, hash: exact.Hash);
                vendor.Prove(version: exact.Version, hash: otherVendor);
                airframe.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: exact.Version, hash: exact.Hash);
                anotherSystem.Prove(version: exact.Version, hash: exact.Hash, system: 2);
                foreach (var replay in new[] { newer, wrongHash, prerelease, vendor, airframe, anotherSystem })
                {
                    replay.Status("Preflight Fail: Compass #0 fault", MAV_SEVERITY.CRITICAL, 3011);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(version: exact.Version, hash: exact.Hash);
                replay.Status("[logger] Not logging; SD almost full: 49 MiB\t", MAV_SEVERITY.CRITICAL, 3020);
                Assert.AreEqual("[logger] 未记录日志，SD 卡空间即将用尽（49 MiB）", replay.Suffix(0));
            }
        }

        [TestMethod]
        public void Px413RangefinderAndCompassDiagnosticsRequireCompleteOfflineText()
        {
            const string absent = "Preflight Fail: distance sensor {0} missing";
            const string invalid = "Preflight Fail: no valid data from distance sensor {0}";
            const string angle = "Preflight Fail: Compasses {0}° inconsistent";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            var releases = new[]
            {
                (Version: 0x010d00ffu, Hash: new byte[] { 0, 0, 0, 0x14, 0xc4, 0xcb, 0x23, 0x68 }),
                (Version: 0x010d01ffu, Hash: new byte[] { 0, 0, 0, 0xec, 0xe2, 0x29, 0x7f, 0xdc }),
                (Version: 0x010d02ffu, Hash: new byte[] { 0, 0, 0, 0xbf, 0x09, 0x2a, 0xa1, 0x46 }),
                (Version: 0x010d03ffu, Hash: new byte[] { 0, 0, 0, 0xd7, 0xa0, 0xb2, 0x8a, 0x1c }),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var cases = new List<(string Raw, string Chinese)>();
                for (int index = 0; index < 4; index++)
                {
                    cases.Add((string.Format(CultureInfo.InvariantCulture, absent, index), $"预检失败：缺少测距传感器 {index}"));
                    cases.Add((string.Format(CultureInfo.InvariantCulture, invalid, index), $"预检失败：测距传感器 {index} 无有效数据"));
                }
                foreach (int degrees in new[] { 0, 45, 179, 180 })
                    cases.Add((string.Format(CultureInfo.InvariantCulture, angle, degrees), $"预检失败：罗盘读数相差 {degrees}°"));

                for (int index = 0; index < cases.Count; index++)
                {
                    var notice = cases[index];
                    replay.CompleteStatusText(notice.Raw, critical, (ushort)(3050 + index));
                    Assert.AreEqual(notice.Chinese, replay.Suffix(index), $"{release.Version:X8}/{vehicle}: {notice.Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
                CollectionAssert.AreEqual(cases.Select(item => item.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(Enumerable.Repeat((byte)critical, cases.Count).ToArray(),
                    state.messages.Select(row => row.severity).ToArray());
            }

            using (var replay = new Replay())
            {
                var release = releases[3];
                replay.Prove(version: release.Version, hash: release.Hash);
                var rows = replay.Receiver.MAVlist[1, 1].cs.messages;
                string longText = string.Format(CultureInfo.InvariantCulture, invalid, 0);
                Assert.IsTrue(longText.Length > 50);
                string head = longText.Substring(0, 50);
                string tail = longText.Substring(50);
                replay.Status(head, critical, 3080);
                replay.Status(tail, critical, 3081, sequence: 1);
                Assert.AreEqual(0, rows.Count, "An incomplete sequence cannot produce a caption.");
                replay.Status(head, MAV_SEVERITY.WARNING, 3082);
                replay.Status(tail, critical, 3082, sequence: 1);
                Assert.AreEqual(longText, rows[0].message);
                Assert.IsNull(replay.Suffix(0));
                var rejected = new[]
                {
                    (string.Format(CultureInfo.InvariantCulture, invalid, 4), critical),
                    (string.Format(CultureInfo.InvariantCulture, absent, 4), critical),
                    (string.Format(CultureInfo.InvariantCulture, angle, 181), critical),
                    (string.Format(CultureInfo.InvariantCulture, angle, -1), critical),
                    (string.Format(CultureInfo.InvariantCulture, angle, "045"), critical),
                    (string.Format(CultureInfo.InvariantCulture, angle, 45), MAV_SEVERITY.WARNING),
                    ("Please check orientations and recalibrate", MAV_SEVERITY.WARNING),
                    ("Please check orientations and recalibrate.", critical),
                };
                for (int index = 0; index < rejected.Length; index++)
                {
                    replay.CompleteStatusText(rejected[index].Item1, rejected[index].Item2, (ushort)(3090 + index));
                    Assert.IsNull(replay.Suffix(index + 1), rejected[index].Item1);
                }
                replay.Status("Please check orientations and recalibrate", critical, 3099);
                Assert.AreEqual("请检查罗盘安装方向并重新校准", replay.Suffix(rows.Count - 1));
                replay.CompleteStatusText(longText, critical, 3100, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
                replay.CompleteStatusText(longText, critical, 3101, system: 2);
                Assert.IsNull(replay.Suffix(0, system: 2));
            }
        }

        [TestMethod]
        public void Px412SensorPreflightUsesReviewedOfficialBuildsInOfflineReplay()
        {
            const string angle = "Preflight Fail: Compasses {0}° inconsistent";
            const string compassFault = "Preflight Fail: Compass #0 fault";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            var releases = new[]
            {
                (Version: 0x010c01ffu, Hash: new byte[] { 0, 0, 0, 0x71, 0x56, 0xfd, 0x82, 0x16 }),
                (Version: 0x010c02ffu, Hash: new byte[] { 0, 0, 0, 0x0d, 0x2f, 0x51, 0x0b, 0xba }),
                (Version: 0x010c03ffu, Hash: new byte[] { 0, 0, 0, 0x66, 0xda, 0x18, 0x89, 0x2e }),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay())
            {
                replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var cases = new List<(string Raw, MAV_SEVERITY Level, string Chinese)>
                {
                    ("Preflight Fail: Accel Range, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    (string.Format(CultureInfo.InvariantCulture, angle, 45), critical, "预检失败：罗盘读数相差 45°"),
                    (string.Format(CultureInfo.InvariantCulture, angle, 180), critical, "预检失败：罗盘读数相差 180°"),
                    (string.Format(CultureInfo.InvariantCulture, angle, 181), critical, null),
                    ("Please check orientations and recalibrate", critical, "请检查罗盘安装方向并重新校准"),
                    ("Please check orientations and recalibrate", info, null),
                    ("Preflight Fail: distance sensor 0 missing", critical, null),
                    ("Preflight Fail: no valid data from distance sensor 0", critical, null),
                    ("Preflight Fail: Compass 0 fault", critical, null),
                    ("Preflight Fail: Compass #4 fault", critical, null),
                    (compassFault, info, null),
                };
                for (int index = 0; index < 4; index++)
                {
                    foreach (var notice in NumberedHealthNotices)
                    {
                        var raw = LegacyNumberedHealthAliases.TryGetValue(notice.Raw, out var alias) ? alias : notice.Raw;
                        cases.Add((string.Format(CultureInfo.InvariantCulture, raw, index), critical,
                            string.Format(CultureInfo.InvariantCulture, notice.Chinese, index)));
                    }
                    cases.Add(($"Preflight Advice: Gyro {index} inconsistent - Check Cal", info,
                        $"预检提示：陀螺仪 {index} 读数不一致，请检查校准"));
                }
                for (int index = 0; index < cases.Count; index++)
                {
                    var notice = cases[index];
                    replay.CompleteStatusText(notice.Raw, notice.Level, (ushort)(3140 + index));
                    Assert.AreEqual(notice.Chinese, replay.Suffix(index), $"{release.Version:X8}/{vehicle}: {notice.Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
                CollectionAssert.AreEqual(cases.Select(item => item.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(item => (byte)item.Level).ToArray(), state.messages.Select(row => row.severity).ToArray());
                replay.Status(compassFault, critical, 3230, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            var hash120 = new byte[] { 0, 0, 0, 0x03, 0xec, 0xe8, 0x24, 0x95 };
            // The newly pinned 1.12.0 build already emits this CRITICAL magnetometerCheck notice.
            using (var replay = new Replay())
            {
                replay.Prove(version: 0x010c00ff, hash: hash120);
                replay.Status(compassFault, critical, 3231);
                replay.Status(compassFault, info, 3232);
                Assert.AreEqual("预检失败：罗盘 0 故障", replay.Suffix(0));
                Assert.IsNull(replay.Suffix(1));
            }
            var exact = releases[2];
            var vendorHash = (byte[])exact.Hash.Clone();
            vendorHash[0] = 1;
            using (var badHash = new Replay())
            using (var vendor = new Replay())
            using (var unverifiedRelease = new Replay())
            using (var unsupportedAirframe = new Replay())
            {
                badHash.Prove(version: exact.Version, hash: releases[0].Hash);
                vendor.Prove(version: exact.Version, hash: vendorHash);
                unverifiedRelease.Prove(version: 0x010c00c0, hash: hash120);
                unsupportedAirframe.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: exact.Version, hash: exact.Hash);
                foreach (var replay in new[] { badHash, vendor, unverifiedRelease, unsupportedAirframe })
                {
                    replay.Status(compassFault, critical, 3231);
                    Assert.IsNull(replay.Suffix(0));
                }
            }
        }

        [TestMethod]
        public void Px4EarlySensorPreflightUsesExactOfficialReleasesAndSourceBounds()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string deviceCompass = "Preflight Fail: Compass #3 1601050 uncalibrated";
            const string numberedCompass = "Preflight Fail: Compass #3 uncalibrated";
            const string compassAngle = "Preflight Fail: Compasses 180° inconsistent";
            const string compassGeneric = "Preflight Fail: Compass Sensors inconsistent";
            const string primaryBaro = "Primary barometer not operational";
            var releases = new[]
            {
                (Version: 0x010900ffu, Hash: new byte[] { 0, 0, 0, 0x70, 0x49, 0xcd, 0x48, 0xea }, Series: 9, CompassHasDevice: false),
                (Version: 0x010901ffu, Hash: new byte[] { 0, 0, 0, 0xd0, 0x50, 0x86, 0xdb, 0xf8 }, Series: 9, CompassHasDevice: false),
                (Version: 0x010902ffu, Hash: new byte[] { 0, 0, 0, 0x1d, 0x87, 0x05, 0x69, 0x10 }, Series: 9, CompassHasDevice: false),
                (Version: 0x010a00ffu, Hash: new byte[] { 0, 0, 0, 0xc8, 0xc2, 0xaa, 0x6f, 0x4f }, Series: 10, CompassHasDevice: false),
                (Version: 0x010a01ffu, Hash: new byte[] { 0, 0, 0, 0xb3, 0xc2, 0x16, 0xf0, 0xe0 }, Series: 10, CompassHasDevice: false),
                (Version: 0x010b00ffu, Hash: new byte[] { 0, 0, 0, 0xa9, 0x03, 0x09, 0xdb, 0x71 }, Series: 11, CompassHasDevice: true),
                (Version: 0x010b01ffu, Hash: new byte[] { 0, 0, 0, 0x82, 0x8d, 0xf1, 0xcb, 0x9f }, Series: 11, CompassHasDevice: true),
                (Version: 0x010b02ffu, Hash: new byte[] { 0, 0, 0, 0xed, 0x77, 0x82, 0xab, 0x97 }, Series: 11, CompassHasDevice: false),
                (Version: 0x010b03ffu, Hash: new byte[] { 0, 0, 0, 0xed, 0xc5, 0x4b, 0x27, 0xa6 }, Series: 11, CompassHasDevice: false),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay(mavlink1: release.Series <= 10))
            {
                replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var cases = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    ("Preflight Fail: Accel Sensor #0 missing", critical, "预检失败：缺少加速度计传感器 0"),
                    ("Preflight Fail: no valid data from Accel #2", critical, "预检失败：加速度计 2 无有效数据"),
                    ("Preflight Fail: Accel #2 uncalibrated", critical, "预检失败：加速度计 2 未校准"),
                    ("Preflight Fail: Gyro Sensor #0 missing", critical, "预检失败：缺少陀螺仪传感器 0"),
                    ("Preflight Fail: no valid data from Gyro #2", critical, "预检失败：陀螺仪 2 无有效数据"),
                    ("Preflight Fail: Gyro #2 uncalibrated", critical, "预检失败：陀螺仪 2 未校准"),
                    ("Preflight Fail: Compass Sensor #0 missing", critical, "预检失败：缺少罗盘传感器 0"),
                    ("Preflight Fail: no valid data from Compass #3", critical, "预检失败：罗盘 3 无有效数据"),
                    ("Preflight Fail: Baro Sensor #0 missing", critical, "预检失败：缺少气压计 0"),
                    ("Preflight Fail: no valid data from Baro #0", critical, "预检失败：气压计 0 无有效数据"),
                    ("Preflight Fail: Accel Range, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    ("Preflight Fail: Accels inconsistent - Check Cal", critical, "预检失败：加速度计读数不一致，请检查校准"),
                    ("Preflight Fail: Gyros inconsistent - Check Cal", critical, "预检失败：陀螺仪读数不一致，请检查校准"),
                    ("Preflight Advice: Accels inconsistent - Check Cal", info, "预检提示：加速度计读数不一致，请检查校准"),
                    ("Preflight Advice: Gyros inconsistent - Check Cal", info, "预检提示：陀螺仪读数不一致，请检查校准"),
                    ("Primary compass not found", critical, "未找到主罗盘"),
                    ("Primary accelerometer not found", critical, "未找到主加速度计"),
                    ("Primary gyro not found", critical, "未找到主陀螺仪"),
                    (primaryBaro, critical, release.Series <= 10 ? "主气压计无法工作" : null),
                    (numberedCompass, critical, release.CompassHasDevice ? null : "预检失败：罗盘 3 未校准"),
                    (deviceCompass, critical, release.CompassHasDevice ? "预检失败：罗盘 3（设备 ID 1601050）未校准" : null),
                    (compassGeneric, critical, release.Series == 9 ? "预检失败：罗盘传感器读数不一致" : null),
                    (compassAngle, critical, release.Series >= 10 ? "预检失败：罗盘读数相差 180°" : null),
                    ("Preflight Fail: Accel Sensor #1 missing", critical, null),
                    ("Preflight Fail: no valid data from Gyro #3", critical, null),
                    ("Preflight Fail: no valid data from Baro #1", critical, null),
                    ("Preflight Fail: Compass #4 uncalibrated", critical, null),
                    ("Preflight Fail: Compass #3 0601050 uncalibrated", critical, null),
                    ("Preflight Fail: Compasses 181° inconsistent", critical, null),
                    ("Preflight Fail: Accel Sensor 0 missing", critical, null),
                    ("Please check orientations and recalibrate", critical,
                        release.Series >= 10 ? "请检查罗盘安装方向并重新校准" : null),
                    ("Preflight Advice: Gyros inconsistent - Check Cal", critical, null),
                };
                for (int index = 0; index < cases.Length; index++)
                {
                    var notice = cases[index];
                    ushort id = release.Series <= 10 ? (ushort)0 : (ushort)(3300 + index);
                    replay.Status(notice.Raw, notice.Level, id);
                    Assert.AreEqual(notice.Chinese, replay.Suffix(index), $"{release.Version:X8}/{vehicle}: {notice.Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
                CollectionAssert.AreEqual(cases.Select(item => item.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(item => (byte)item.Level).ToArray(), state.messages.Select(row => row.severity).ToArray());
                replay.Status(numberedCompass, critical, 3390, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            var exact = releases[5];
            using (var replay = new Replay())
            {
                replay.Prove(version: exact.Version, hash: exact.Hash);
                const string fullChunk = "Preflight Fail: Compass #0 4294967295 uncalibrated";
                Assert.AreEqual(50, Encoding.UTF8.GetByteCount(fullChunk));
                replay.Status(fullChunk, critical, 0);
                Assert.IsNull(replay.Suffix(0));
            }

            var vendorHash = (byte[])exact.Hash.Clone();
            vendorHash[0] = 1;
            using (var badHash = new Replay())
            using (var vendor = new Replay())
            using (var prerelease = new Replay())
            using (var airframe = new Replay())
            {
                badHash.Prove(version: exact.Version, hash: releases[0].Hash);
                vendor.Prove(version: exact.Version, hash: vendorHash);
                prerelease.Prove(version: 0x010b0080u, hash: exact.Hash);
                airframe.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: exact.Version, hash: exact.Hash);
                foreach (var replay in new[] { badHash, vendor, prerelease, airframe })
                {
                    replay.Status(deviceCompass, critical, 3391);
                    Assert.IsNull(replay.Suffix(0));
                }
            }
        }

        [TestMethod]
        public void Px4EarlyV1ReplayRequiresAllEightFingerprintBytes()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string compass = "PREFLIGHT FAIL: MAG #3 UNCALIBRATED";
            var releases = new[]
            {
                (Version: 0x010700ffu, Hash: new byte[] { 0xea, 0xc1, 0x09, 0x61, 0xbb, 0x08, 0xdb, 0xcb }, PrimaryWarn: true),
                (Version: 0x010800ffu, Hash: new byte[] { 0xae, 0xad, 0xe3, 0xf3, 0x3c, 0x3b, 0x44, 0x96 }, PrimaryWarn: false),
                (Version: 0x010801ffu, Hash: new byte[] { 0x21, 0x93, 0xa2, 0xfc, 0xad, 0x24, 0xaa, 0x82 }, PrimaryWarn: false),
                (Version: 0x010802ffu, Hash: new byte[] { 0x3d, 0x12, 0x77, 0x52, 0xcd, 0xba, 0x3b, 0xf1 }, PrimaryWarn: false),
            };
            foreach (var release in releases)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
            using (var replay = new Replay(mavlink1: true))
            {
                replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                var state = replay.Receiver.MAVlist[1, 1].cs;
                var cases = new (string Raw, MAV_SEVERITY Level, string Chinese)[]
                {
                    ("PREFLIGHT FAIL: NO MAG SENSOR #0", critical, "预检失败：缺少罗盘传感器 0"),
                    (compass, critical, "预检失败：罗盘 3 未校准"),
                    ("PREFLIGHT FAIL: MAG #3 SELFTEST FAILED", critical, "预检失败：罗盘 3 自检失败"),
                    ("PREFLIGHT FAIL: NO ACCEL SENSOR #0", critical, "预检失败：缺少加速度计传感器 0"),
                    ("PREFLIGHT FAIL: ACCEL #2 UNCALIBRATED", critical, "预检失败：加速度计 2 未校准"),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED: -2147483648", critical, "预检失败：加速度计 2 自检失败（返回值 -2147483648）"),
                    ("PREFLIGHT FAIL: NO GYRO SENSOR #0", critical, "预检失败：缺少陀螺仪传感器 0"),
                    ("PREFLIGHT FAIL: GYRO #2 UNCALIBRATED", critical, "预检失败：陀螺仪 2 未校准"),
                    ("PREFLIGHT FAIL: GYRO #2 SELFTEST FAILED", critical, "预检失败：陀螺仪 2 自检失败"),
                    ("PREFLIGHT FAIL: NO BARO SENSOR #0", critical, "预检失败：缺少气压计 0"),
                    ("PREFLIGHT FAIL: ACCELS INCONSISTENT - CHECK CAL", critical, "预检失败：加速度计读数不一致，请检查校准"),
                    ("PREFLIGHT FAIL: GYROS INCONSISTENT - CHECK CAL", critical, "预检失败：陀螺仪读数不一致，请检查校准"),
                    ("PREFLIGHT ADVICE: ACCELS INCONSISTENT - CHECK CAL", info, "预检提示：加速度计读数不一致，请检查校准"),
                    ("PREFLIGHT ADVICE: GYROS INCONSISTENT - CHECK CAL", info, "预检提示：陀螺仪读数不一致，请检查校准"),
                    ("PREFLIGHT FAIL: MAG SENSORS INCONSISTENT", critical, "预检失败：罗盘传感器读数不一致"),
                    ("PREFLIGHT FAIL: ACCEL RANGE, hold still on arming", critical, "预检失败：加速度计读数超出范围，解锁时请保持静止"),
                    ("PREFLIGHT FAIL: ACCEL READ", critical, "预检失败：无法读取加速度计"),
                    ("Primary compass not found", critical, release.PrimaryWarn ? null : "未找到主罗盘"),
                    ("Primary accelerometer not found", critical, release.PrimaryWarn ? null : "未找到主加速度计"),
                    ("Primary gyro not found", critical, release.PrimaryWarn ? null : "未找到主陀螺仪"),
                    ("Primary barometer not operational", critical, release.PrimaryWarn ? null : "主气压计无法工作"),
                    ("Warning: Primary compass not found", critical, release.PrimaryWarn ? "警告：未找到主罗盘" : null),
                    ("Warning: Primary accelerometer not found", critical, release.PrimaryWarn ? "警告：未找到主加速度计" : null),
                    ("Warning: Primary gyro not found", critical, release.PrimaryWarn ? "警告：未找到主陀螺仪" : null),
                    ("warning: primary barometer not operational", critical, release.PrimaryWarn ? "警告：主气压计无法工作" : null),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED: 2147483648", critical, null),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED: -01", critical, null),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED: 0", critical, null),
                    ("PREFLIGHT FAIL: ACCEL #3 TEST FAILED: -1", critical, null),
                    ("PREFLIGHT FAIL: NO GYRO SENSOR #1", critical, null),
                    ("PREFLIGHT FAIL: MAG #4 UNCALIBRATED", critical, null),
                    ("PREFLIGHT FAIL: ACCEL #2 TEST FAILED:", critical, null),
                    ("Preflight Fail: Accel Sensor #0 missing", critical, null),
                    (compass, MAV_SEVERITY.WARNING, null),
                };
                for (int index = 0; index < cases.Length; index++)
                {
                    var notice = cases[index];
                    replay.Status(notice.Raw, notice.Level, 0);
                    Assert.AreEqual(notice.Chinese, replay.Suffix(index), $"{release.Version:X8}/{vehicle}: {notice.Raw}");
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                }
                CollectionAssert.AreEqual(cases.Select(x => x.Raw).ToArray(), state.messages.Select(row => row.message).ToArray());
                CollectionAssert.AreEqual(cases.Select(x => (byte)x.Level).ToArray(), state.messages.Select(row => row.severity).ToArray());
                replay.Status(compass, critical, 0, component: 42);
                Assert.IsNull(replay.Suffix(0, component: 42));
            }

            var exact = releases[3];
            var wrongFingerprint = (byte[])exact.Hash.Clone();
            wrongFingerprint[0] ^= 1;
            var fiveBytesOnly = (byte[])exact.Hash.Clone();
            Array.Clear(fiveBytesOnly, 0, 3);
            using (var badHash = new Replay(mavlink1: true))
            using (var partialHash = new Replay(mavlink1: true))
            using (var prerelease = new Replay(mavlink1: true))
            using (var airframe = new Replay(mavlink1: true))
            {
                badHash.Prove(version: exact.Version, hash: wrongFingerprint);
                partialHash.Prove(version: exact.Version, hash: fiveBytesOnly);
                prerelease.Prove(version: 0x01080280u, hash: exact.Hash);
                airframe.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: exact.Version, hash: exact.Hash);
                foreach (var replay in new[] { badHash, partialHash, prerelease, airframe })
                {
                    replay.Status(compass, critical, 0);
                    Assert.IsNull(replay.Suffix(0));
                }
            }
        }

        [TestMethod]
        public void Px4SystemHealthUsesStockAirframesAndExactReleaseText()
        {
            const string cpuOnly = "Preflight Fail: No CPU load information";
            const string cpuAndRam = "Preflight Fail: No CPU and RAM load information";
            const string ram = "Preflight Fail: RAM usage too high: 89.4%";
            const string power = "Preflight Fail: Power redundancy not met: ";
            const string sd = "Preflight Fail: Missing FMU SD Card";
            const string oldLogger = "[logger] Not logging; SD almost full: 49 MiB\t";
            const string newLogger = "[logger] Storage full: 0 MiB free\t";
            var releases = new[]
            {
                (Version: 0x010f00ffu, Hash: new byte[] { 0, 0, 0, 0x78, 0xb6, 0x63, 0xe7, 0x30 },
                    CpuOnly: true, OlderPower: true, NewLogger: false),
                (Version: 0x011000ffu, Hash: new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e },
                    CpuOnly: false, OlderPower: true, NewLogger: false),
                (Version: 0x011100ffu, Hash: Px4Hash, CpuOnly: false, OlderPower: false, NewLogger: false),
                (Version: 0x011200ffu, Hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 },
                    CpuOnly: false, OlderPower: false, NewLogger: true),
            };
            var types = new[]
            {
                MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR, MAV_TYPE.HEXAROTOR, MAV_TYPE.OCTOROTOR, MAV_TYPE.TRICOPTER,
            };

            foreach (var release in releases)
            foreach (var vehicle in types)
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                    var cases = new List<(string Raw, MAV_SEVERITY Level, string Chinese)>
                    {
                        (sd, MAV_SEVERITY.CRITICAL, "预检失败：缺少 FMU 的 SD 卡"),
                        ("Preflight Fail: Crash dumps present on SD", MAV_SEVERITY.CRITICAL, "预检失败：SD 卡上有崩溃转储"),
                        ("Preflight Fail: Power module not connected", MAV_SEVERITY.CRITICAL, "预检失败：电源模块未连接"),
                        ("Preflight Fail: system power unavailable", MAV_SEVERITY.CRITICAL, "预检失败：系统供电不可用"),
                        (cpuOnly, MAV_SEVERITY.CRITICAL, release.CpuOnly ? "预检失败：暂无 CPU 负载信息" : null),
                        (cpuAndRam, MAV_SEVERITY.CRITICAL, release.CpuOnly ? null : "预检失败：暂无 CPU 和 RAM 负载信息"),
                        ("Preflight Fail: CPU load too high: 91.2%", MAV_SEVERITY.CRITICAL, "预检失败：CPU 负载过高（91.2%）"),
                        (ram, MAV_SEVERITY.CRITICAL, release.CpuOnly ? null : "预检失败：RAM 使用率过高（89.4%）"),
                        ("Preflight Fail: Avionics Power low:   4.60 Volt", MAV_SEVERITY.CRITICAL,
                            "预检失败：航空电子设备供电电压过低（  4.60 Volt）"),
                        ("Preflight Fail: Avionics Power high:   5.52 Volt", MAV_SEVERITY.CRITICAL,
                            "预检失败：航空电子设备供电电压过高（  5.52 Volt）"),
                        (power + "1 instead of 2", MAV_SEVERITY.CRITICAL,
                            release.OlderPower ? "预检失败：供电冗余不足，已有 1 路，需要 2 路" : null),
                        (power + "1 of 2", MAV_SEVERITY.CRITICAL,
                            release.OlderPower ? null : "预检失败：供电冗余不足，已有 1 路，需要 2 路"),
                        (oldLogger, MAV_SEVERITY.CRITICAL,
                            release.NewLogger ? null : "[logger] 未记录日志，SD 卡空间即将用尽（49 MiB）"),
                        (newLogger, MAV_SEVERITY.CRITICAL, release.NewLogger ? "[logger] 存储空间已满，剩余 0 MiB" : null),
                        ("[logger] Storage full: 1 MiB free\t", MAV_SEVERITY.CRITICAL, null),
                        ("[logger] Storage full: 0 MiB free", MAV_SEVERITY.CRITICAL, null),
                        ("Preflight Fail: Gyro Sensor 4 missing", MAV_SEVERITY.CRITICAL, null),
                        ("Preflight Fail: CPU load too high: 101.0%", MAV_SEVERITY.CRITICAL, null),
                        ("Preflight Fail: Avionics Power low: 4.60 Volt", MAV_SEVERITY.CRITICAL, null),
                        (sd, MAV_SEVERITY.WARNING, null),
                    };
                    foreach (var format in NumberedHealthNotices)
                    for (int index = 0; index < 4; index++)
                        cases.Add((string.Format(CultureInfo.InvariantCulture, format.Raw, index), MAV_SEVERITY.CRITICAL,
                            string.Format(CultureInfo.InvariantCulture, format.Chinese, index)));

                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < cases.Count; i++)
                    {
                        var item = cases[i];
                        ushort id = (ushort)(1900 + i);
                        int firstChunkSize = Math.Min(item.Raw.Length, 50);
                        replay.Status(item.Raw.Substring(0, firstChunkSize), item.Level, id);
                        if (item.Raw.Length >= 50)
                            replay.Status(item.Raw.Substring(50), item.Level, id, sequence: 1);
                        Assert.AreEqual(item.Chinese, replay.Suffix(i), $"{release.Version:X8}/{vehicle}: {item.Raw}");
                        Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    }
                    CollectionAssert.AreEqual(cases.Select(x => x.Raw).ToArray(), state.messages.Select(x => x.message).ToArray());
                    CollectionAssert.AreEqual(cases.Select(x => (byte)x.Level).ToArray(), state.messages.Select(x => x.severity).ToArray());
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                var older = releases[0];
                replay.Prove(vehicle: MAV_TYPE.TRICOPTER, version: older.Version, hash: older.Hash);
                string longText = power + "1 instead of 2";
                replay.Status(longText.Substring(0, 50), MAV_SEVERITY.CRITICAL, 1979);
                Assert.AreEqual(0, replay.Receiver.MAVlist[1, 1].cs.messages.Count);
                replay.Status(longText.Substring(50), MAV_SEVERITY.WARNING, 1979, sequence: 1);
                Assert.AreEqual(longText, replay.Receiver.MAVlist[1, 1].cs.messages[0].message);
                Assert.IsNull(replay.Suffix(0));
            }

            var exact = releases[3];
            var vendor = (byte[])exact.Hash.Clone();
            vendor[1] = 1;
            foreach (var proof in new[]
            {
                (MAV_TYPE.GROUND_ROVER, exact.Version, exact.Hash),
                (MAV_TYPE.COAXIAL, exact.Version, exact.Hash),
                (MAV_TYPE.HEXAROTOR, exact.Version, Px4Hash),
                (MAV_TYPE.HEXAROTOR, 0x01120080u, exact.Hash),
                (MAV_TYPE.HEXAROTOR, exact.Version, vendor),
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: proof.Item1, version: proof.Item2, hash: proof.Item3);
                    replay.Status(sd, MAV_SEVERITY.CRITICAL, 1980);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: exact.Version, hash: exact.Hash);
                replay.Status(sd + "\0extra", MAV_SEVERITY.CRITICAL, 1981);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1982, component: 42);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1983, system: 2);
                replay.Status(sd, MAV_SEVERITY.CRITICAL, 1984);
                Assert.IsNull(replay.Suffix(0));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));
                int verifiedRow = replay.Receiver.MAVlist[1, 1].cs.messages.Count - 1;
                Assert.AreEqual("预检失败：缺少 FMU 的 SD 卡", replay.Suffix(verifiedRow));
                replay.Prove(vehicle: MAV_TYPE.OCTOROTOR, version: exact.Version, hash: exact.Hash);
                Assert.IsNull(replay.Suffix(verifiedRow));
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
        public void Px4BatterySpeechKeepsTheWireTextsAndSeveritiesOfEachPinnedBuild()
        {
            var sharedFaults = new[]
            {
                ("under voltage", "欠压"), ("over voltage", "过压"), ("cell fault", "电芯故障"),
                ("over current", "过流"), ("under temperature", "温度过低"), ("voltage mismatch", "电压不匹配"),
                ("incompatible firmware", "固件不兼容"), ("incompatible model", "型号不兼容"),
                ("hardware fault", "硬件故障"),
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
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.QUADROTOR })
                {
                    var notices = new List<(string Raw, MAV_SEVERITY Severity, string Chinese)>
                    {
                        ("Preflight Fail: Battery unhealthy", MAV_SEVERITY.CRITICAL, "预检失败：电池状态异常"),
                    };
                    bool hasBatteryModes = version < 0x01100000;
                    bool hasFourBatteries = version < 0x01110000;
                    if (hasBatteryModes)
                    {
                        notices.Add(version < 0x010f0000
                            ? ("Preflight Fail: low battery\t", MAV_SEVERITY.EMERGENCY, "预检失败：电池电量低")
                            : ("Low battery level\t", MAV_SEVERITY.EMERGENCY, "电池电量低"));
                    }
                    else
                    {
                        var severity = hasFourBatteries ? MAV_SEVERITY.EMERGENCY : MAV_SEVERITY.CRITICAL;
                        notices.Add(("Low battery\t", severity, "电池电量低"));
                        notices.Add(("Critical battery\t", severity, "电池电量极低"));
                        notices.Add(("Emergency battery level\t", MAV_SEVERITY.EMERGENCY, "电池电量已达到紧急水平"));
                    }

                    var faults = hasBatteryModes
                        ? sharedFaults.Concat(new[] { ("critical temperature", "温度达到临界值"), ("near temperature limit", "温度接近上限") })
                        : sharedFaults.Concat(new[] { ("over temperature", "温度过高"), ("failed to arm", "解锁失败") });
                    for (int battery = 1; battery <= (hasFourBatteries ? 4 : 3); battery++)
                    {
                        notices.Add(($"Battery {battery} disconnected\t", MAV_SEVERITY.CRITICAL, $"{battery} 号电池已断开"));
                        if (hasBatteryModes)
                        {
                            notices.Add(($"Battery {battery} is in auto discharging mode!\t", MAV_SEVERITY.CRITICAL,
                                $"{battery} 号电池处于自动放电模式！"));
                            notices.Add(($"Battery {battery} is in hot-swap mode!\t", MAV_SEVERITY.CRITICAL,
                                $"{battery} 号电池处于热插拔模式！"));
                            notices.Add(($"Battery {battery} is in unknown mode!\t", MAV_SEVERITY.CRITICAL,
                                $"{battery} 号电池处于未知模式！"));
                        }
                        else
                        {
                            notices.Add(($"Battery {battery} missing\t", MAV_SEVERITY.CRITICAL, $"未检测到 {battery} 号电池"));
                        }

                        foreach (var (reason, chinese) in faults)
                        {
                            notices.Add(($"Battery {battery}: {reason}.  \t", MAV_SEVERITY.EMERGENCY, $"{battery} 号电池：{chinese}"));
                            notices.Add(($"Battery {battery}: {reason}. Land now! \t", MAV_SEVERITY.EMERGENCY,
                                $"{battery} 号电池：{chinese}。请立即着陆"));
                        }
                    }

                    speaker.Accepted.Clear();
                    using (var replay = new Replay())
                    {
                        replay.Receiver.sysidcurrent = 1;
                        replay.Receiver.compidcurrent = 1;
                        replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                        foreach (var notice in notices)
                        {
                            int previousCount = speaker.Accepted.Count;
                            replay.Status(notice.Raw, notice.Severity, (ushort)(previousCount + 1));
                            Assert.AreEqual(previousCount + 1, speaker.Accepted.Count);
                            Assert.AreEqual(notice.Chinese, speaker.Accepted.Last(),
                                $"{version:X8}/{vehicle}: {notice.Raw} ({notice.Severity})");
                        }

                        var rows = replay.Receiver.MAV.cs.messages;
                        CollectionAssert.AreEqual(notices.Select(n => (n.Raw, (byte)n.Severity)).ToArray(),
                            rows.Select(row => (row.message, row.severity)).ToArray());
                    }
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
        public void Px4BatterySpeechKeepsFallbackAndUsesTheExistingAlertQueue()
        {
            const string raw = "Preflight Fail: low battery\t";
            const string translated = "预检失败：电池电量低";
            var hash = new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 };
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            var speakHighMessage = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                BindingFlags.Instance | BindingFlags.NonPublic);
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
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 1);
                    replay.Prove(version: 0x010e00ff, hash: hash);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 2);
                    var state = replay.Receiver.MAV.cs;
                    Assert.AreEqual(raw.TrimEnd('\t'), state.messageHigh);
                    Assert.AreEqual(state.messageHigh, state.messageHighDisplay);
                    Assert.AreEqual(state.messageHigh, speakHighMessage.Invoke(state, new object[] { speaker, "" }));

                    replay.Status(raw, MAV_SEVERITY.CRITICAL, 3);
                    replay.Status(raw.TrimEnd('\t'), MAV_SEVERITY.EMERGENCY, 4);
                    replay.Status(raw + "\0other", MAV_SEVERITY.EMERGENCY, 5);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 6, sequence: 1);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 7, component: 2);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 8, system: 2);

                    Settings.Instance["speechenable"] = "False";
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 9);
                    Settings.Instance["speechenable"] = "True";
                    Settings.Instance["severity"] = "1";
                    replay.Status("Battery 2 disconnected\t", MAV_SEVERITY.CRITICAL, 10);
                    Settings.Instance["severity"] = "4";

                    foreach (var culture in new[] { "zh-Hans", "en-US" })
                    {
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                        replay.Status(raw, MAV_SEVERITY.EMERGENCY, 11);
                    }
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");

                    var changedHash = (byte[])hash.Clone();
                    changedHash[0] = 1;
                    replay.Prove(version: 0x010e00ff, hash: changedHash);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 12);

                    CollectionAssert.AreEqual(new[]
                    {
                        raw, translated, raw, raw.TrimEnd('\t'), raw, raw, raw, raw, raw, raw
                    }, speaker.Accepted);
                }

                using (var replay = new Replay(mavlink1: true))
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(version: 0x010e00ff, hash: hash);
                    replay.Status(raw, MAV_SEVERITY.EMERGENCY, 0);
                    Assert.AreEqual(translated, speaker.Accepted.Last());
                }

                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove();
                    foreach (var (message, severity) in new[]
                    {
                        ("Battery 4 disconnected\t", MAV_SEVERITY.CRITICAL),
                        ("Battery 1 is in hot-swap mode!\t", MAV_SEVERITY.CRITICAL),
                        ("Battery 1: near temperature limit.  \t", MAV_SEVERITY.EMERGENCY),
                        ("Battery 1: over current. Reduce throttle \t", MAV_SEVERITY.EMERGENCY),
                        ("Low battery\t", MAV_SEVERITY.EMERGENCY),
                    })
                    {
                        replay.Status(message, severity, 1);
                        Assert.AreEqual(message, speaker.Accepted.Last());
                    }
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
        public void Px4PowerResourceAndStorageSpeechUseEachFirmwareFormat()
        {
            const string redundancy = "Preflight Fail: Power redundancy not met: ";
            const string longCrash = "Preflight Fail: Crash dumps present on SD, vehicle needs service";
            const string shortCrash = "Preflight Fail: Crash dumps present on SD";
            const string ram = "Preflight Fail: RAM usage too high: 89.4%";
            const string watchdog = "Preflight Fail: Task watchdog dumps present on SD";
            const string logger = "[logger] Not logging; SD almost full: ";
            const string storage = "[logger] Storage full: 0 MiB free\t";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                {
                    bool hasRam = version >= 0x01100000;
                    bool hasModernRedundancy = version >= 0x01110000;
                    bool hasLongCrash = version < 0x010f0000;
                    bool hasNewLogger = version == 0x011200ff;
                    using (var replay = new Replay())
                    {
                        replay.Receiver.sysidcurrent = 1;
                        replay.Receiver.compidcurrent = 1;
                        replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: BitConverter.GetBytes(hash));
                        var cases = new[]
                        {
                            ("Preflight Fail: Power module not connected", "预检失败：电源模块未连接"),
                            ("Preflight Fail: system power unavailable", "预检失败：系统供电不可用"),
                            ("Preflight Fail: Avionics Power low:   4.60 Volt", "预检失败：航空电子设备供电电压过低（  4.60 Volt）"),
                            ("Preflight Fail: Avionics Power high:   5.52 Volt", "预检失败：航空电子设备供电电压过高（  5.52 Volt）"),
                            (redundancy + "1 instead of 2", hasModernRedundancy ? null : "预检失败：供电冗余不足，已有 1 路，需要 2 路"),
                            (redundancy + "1 of 2", hasModernRedundancy ? "预检失败：供电冗余不足，已有 1 路，需要 2 路" : null),
                            (redundancy + (hasModernRedundancy ? "2 of 2" : "2 instead of 2"), null),
                            ("Preflight Fail: CPU load too high: 91.2%", "预检失败：CPU 负载过高（91.2%）"),
                            ("Preflight Fail: No CPU load information", hasRam ? null : "预检失败：暂无 CPU 负载信息"),
                            ("Preflight Fail: No CPU and RAM load information", hasRam ? "预检失败：暂无 CPU 和 RAM 负载信息" : null),
                            (ram, hasRam ? "预检失败：RAM 使用率过高（89.4%）" : null),
                            ("Preflight Fail: Missing FMU SD Card", "预检失败：缺少 FMU 的 SD 卡"),
                            (shortCrash, hasLongCrash ? null : "预检失败：SD 卡上有崩溃转储"),
                            (longCrash, hasLongCrash ? "预检失败：SD 卡上有崩溃转储，飞行器需要检修" : null),
                            (watchdog, hasNewLogger ? "预检失败：SD 卡上有任务看门狗转储" : null),
                            (storage, hasNewLogger ? "[logger] 存储空间已满，剩余 0 MiB" : null),
                            (logger + "50 MiB\t", null),
                            ("Preflight Fail: Avionics Power low: 4.60 Volt", null),
                        };

                        ushort id = 1;
                        foreach (var (raw, chinese) in cases)
                        {
                            int count = speaker.Accepted.Count;
                            replay.CompleteStatusText(raw, MAV_SEVERITY.CRITICAL, id++);
                            Assert.AreEqual(count + 1, speaker.Accepted.Count);
                            Assert.AreEqual(chinese ?? raw, speaker.Accepted.Last(), $"{version:X8}: {raw}");
                            Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                            Assert.AreEqual(MAV_SEVERITY.CRITICAL, replay.Receiver.MAV.cs.messageHighSeverity);
                        }

                        if (!hasNewLogger)
                        {
                            for (int mib = 0; mib < 50; mib++)
                            {
                                replay.Status($"{logger}{mib} MiB\t", MAV_SEVERITY.CRITICAL, id++);
                                Assert.AreEqual($"[logger] 未记录日志，SD 卡空间即将用尽（{mib} MiB）", speaker.Accepted.Last());
                            }
                        }
                    }
                }

                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(version: 0x010e00ff, hash: new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                    int count = speaker.Accepted.Count;
                    replay.Status(longCrash.Substring(0, 50), MAV_SEVERITY.WARNING, 80);
                    Assert.AreEqual(count, speaker.Accepted.Count);
                    replay.Status(longCrash.Substring(50), MAV_SEVERITY.CRITICAL, 80, sequence: 1);
                    Assert.AreEqual(longCrash, speaker.Accepted.Last());
                    replay.Status(longCrash.Substring(0, 50), MAV_SEVERITY.CRITICAL, 0);
                    Assert.AreEqual(longCrash.Substring(0, 50), speaker.Accepted.Last());
                    replay.Status(longCrash.Substring(50), MAV_SEVERITY.CRITICAL, 81, sequence: 1);
                    Assert.AreEqual(count + 2, speaker.Accepted.Count);
                    replay.Status(longCrash.Substring(0, 50), MAV_SEVERITY.CRITICAL, 81);
                    Assert.AreEqual("预检失败：SD 卡上有崩溃转储，飞行器需要检修", speaker.Accepted.Last());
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
        public void Px4SensorAndLinkSpeechMatchesBuildSeverityAndVehicle()
        {
            const string oldAirspeed = "Preflight Fail: Airspeed too high - check airspeed calibration";
            const string newAirspeed = "Preflight Fail: Airspeed too high";
            const string oldDistance = "Preflight Fail: no valid data from distance sensor 9";
            const string newDistance = "Preflight Fail: No valid distance sensor 9 data";
            const string oldLink = "Preflight Fail: No connection to the ground control station\t";
            const string newLink = "Preflight Fail: No connection to the GCS";
            const string jamming = "GPS jamming detected\t";
            const string fusion = "GNSS data fusion started\t";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";

                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING, MAV_TYPE.VTOL_TILTROTOR })
                using (var replay = new Replay())
                {
                    var settings = Settings.Instance;
                    const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
                    const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
                    bool modern = version >= 0x01110000;
                    bool estimatorVehicle = vehicle == MAV_TYPE.QUADROTOR;
                    bool airspeedVehicle = !estimatorVehicle;
                    var cases = new[]
                    {
                        ("Preflight Fail: Compasses 180° inconsistent", critical,
                            "预检失败：罗盘读数相差 180°"),
                        ("Preflight Fail: Found 1 compass (required: 2)", critical,
                            "预检失败：找到 1 个罗盘，需要 2 个"),
                        ("Preflight Fail: Found 3 compass (required: 2)", critical, null),
                        ("Preflight Fail: Gyro 3 inconsistent - check cal", critical,
                            "预检失败：陀螺仪 3 读数不一致，请检查校准"),
                        ("Preflight Fail: Gyro 4 inconsistent - check cal", critical, null),
                        (oldDistance, critical, !modern ? "预检失败：测距传感器 9 无有效数据" : null),
                        (newDistance, critical, modern ? "预检失败：测距传感器 9 无有效数据" : null),
                        ("Preflight Fail: barometer 3 missing", critical, "预检失败：缺少气压计 3"),
                        ("Preflight Fail: Landing gear switch set in UP position", critical,
                            "预检失败：起落架开关处于收起位置"),
                        (oldAirspeed, critical, airspeedVehicle && !modern ? "预检失败：空速过高，请检查空速校准" : null),
                        (newAirspeed, critical, airspeedVehicle && modern ? "预检失败：空速过高" : null),
                        (oldLink, warning, !modern ? "预检失败：未连接地面站" : null),
                        (newLink, warning, modern ? "预检失败：未连接到地面站" : null),
                        ("Preflight Fail: No connection to the GCS", critical, null),
                        ("Preflight Fail: RC ERROR: RC18_DZ > 500", critical,
                            !modern ? "预检失败：遥控通道 RC18_DZ 大于 500" : null),
                        ("Preflight Fail: RC ERROR: RC18_DZ > 499", critical, null),
                        ("Preflight Fail: RC ERROR: RC1_MIN < 0", critical,
                            "预检失败：遥控器错误，RC1_MIN < 0"),
                        ("Preflight Fail: RC ERROR: RC19_MIN < 0", critical, null),
                        ("Preflight Fail: RC ERROR: RC1_TRIM < MIN (1090/1100)", critical,
                            "预检失败：遥控器错误，RC1_TRIM 低于 MIN（1090/1100）"),
                        ("Preflight Fail: ekf2 missing data", critical,
                            "飞行前检查失败：EKF2 缺少数据"),
                        ("GPS reports critical jamming state\t", critical,
                            !modern ? "GPS 报告严重干扰" : null),
                        (jamming, critical, version == 0x011100ff ? "检测到 GPS 信号干扰" : null),
                        (jamming, warning, version == 0x011200ff ? "检测到 GPS 信号干扰" : null),
                        ("GNSS signal jammed\t", critical, version == 0x011200ff ? "GNSS 信号受到干扰" : null),
                        ("Preflight Fail: Flight termination active", critical, "预检失败：飞行终止功能已激活"),
                        ("Preflight Fail: Flying with USB is not safe", critical, "预检失败：连接 USB 时飞行不安全"),
                        ("Preflight Fail: Home position required", critical, "预检失败：需要返航点"),
                        ("Preflight Fail: Press safety button first", critical, "预检失败：请先按下安全按钮"),
                        ("Preflight Fail: Press safety button first", warning, null),
                        ("Preflight Fail: Global position required", critical,
                            version < 0x01100000 ? "预检失败：需要全局位置" : null),
                        ("Preflight Fail: Global position estimate required", critical,
                            version >= 0x01100000 ? "预检失败：需要全局位置估计" : null),
                        ("Preflight Fail: Avoidance system not ready", critical,
                            version < 0x01100000 ? "预检失败：避障系统尚未就绪" : null),
                        ("Preflight Fail: Vehicle is in transition state", critical,
                            vehicle == MAV_TYPE.VTOL_TILTROTOR ? "预检失败：飞行器处于转换状态" : null),
                        ("Preflight Fail: Vehicle is not in multicopter mode", critical,
                            vehicle == MAV_TYPE.VTOL_TILTROTOR ? "预检失败：飞行器当前不在多旋翼模式" : null),
                        ("Preflight Fail: UAVCAN firmware update in progress", critical,
                            version == 0x011200ff ? "预检失败：UAVCAN 固件正在更新" : null),
                    };

                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    ushort id = 1;
                    foreach (var (wire, severity, translation) in cases)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(wire, severity, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(translation ?? wire, speaker.Accepted.Last(), $"{version:X8}/{vehicle}/{severity}: {wire}");
                        Assert.AreEqual(wire, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(severity, replay.Receiver.MAV.cs.messageHighSeverity);
                    }

                    int count = speaker.Accepted.Count;
                    replay.Status(fusion, MAV_SEVERITY.INFO, id++);
                    Assert.AreEqual(count, speaker.Accepted.Count);
                    settings["severity"] = "6";
                    replay.Status(fusion, MAV_SEVERITY.INFO, id);
                    Assert.AreEqual(count + 1, speaker.Accepted.Count);
                    Assert.AreEqual("GNSS 数据融合已开始", speaker.Accepted.Last());
                    settings["severity"] = "4";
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
        public void Px4SharedHealthSpeechWorksAcrossProvenAircraftAndRetainsVehicleConflicts()
        {
            const string battery = "Battery 2 disconnected\t";
            const string navigation = "Navigation failure! Land and recalibrate sensors\t";
            const string airspeed = "Preflight Fail: Airspeed invalid";
            var vehicles = new[]
            {
                (MAV_TYPE.HEXAROTOR, true, false), (MAV_TYPE.OCTOROTOR, true, false),
                (MAV_TYPE.TRICOPTER, true, false), (MAV_TYPE.HELICOPTER, true, false),
                (MAV_TYPE.VTOL_TAILSITTER_DUOROTOR, false, true), (MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, false, false),
                (MAV_TYPE.VTOL_TILTROTOR, false, true), (MAV_TYPE.VTOL_FIXEDROTOR, false, true),
                (MAV_TYPE.GROUND_ROVER, false, false),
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

                foreach (var (version, fingerprint) in new[] { ModernPx4SpeechBuilds.First(), ModernPx4SpeechBuilds.Last() })
                foreach (var (vehicle, rotary, supportsAirspeed) in vehicles)
                using (var replay = new Replay())
                {
                    var hash = BitConverter.GetBytes(fingerprint);
                    bool aircraft = vehicle != MAV_TYPE.GROUND_ROVER;
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: hash);
                    ushort id = 1;
                    Expect(battery, aircraft ? "2 号电池已断开" : battery);
                    Expect("Preflight Fail: system power unavailable",
                        aircraft ? "预检失败：系统供电不可用" : "Preflight Fail: system power unavailable");
                    Expect("Preflight Fail: Missing FMU SD Card",
                        aircraft ? "预检失败：缺少 FMU 的 SD 卡" : "Preflight Fail: Missing FMU SD Card");
                    Expect("Preflight Fail: barometer 3 missing",
                        aircraft ? "预检失败：缺少气压计 3" : "Preflight Fail: barometer 3 missing");
                    Expect("Preflight Fail: GPS PDOP too high",
                        aircraft ? "预检失败：GPS PDOP 过大" : "Preflight Fail: GPS PDOP too high");
                    Expect(navigation, rotary && version == 0x010e00ff ? "导航故障，请降落并重新校准传感器" : navigation);
                    Expect(airspeed, supportsAirspeed ? "预检失败：空速无效" : airspeed);
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: hash);
                    Expect(battery, battery);

                    void Expect(string wire, string translated)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(wire, MAV_SEVERITY.CRITICAL, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(translated, speaker.Accepted.Last(), $"{version:X8}/{vehicle}: {wire}");
                    }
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
        public void Px4GnssModeSpeechUsesFiniteReasonsAndTheOriginalSeverityOfEachMode()
        {
            var reasons = new[]
            {
                ("GPS fix too low", "GPS 定位等级过低"),
                ("not enough GPS Satellites", "GPS 卫星数量不足"),
                ("GPS PDOP too high", "GPS PDOP 过大"),
                ("GPS Horizontal Pos Error too high", "GPS 水平位置误差过大"),
                ("GPS Vertical Pos Error too high", "GPS 垂直位置误差过大"),
                ("GPS Speed Accuracy too low", "GPS 速度精度过低"),
                ("GPS Horizontal Pos Drift too high", "GPS 水平位置漂移过大"),
                ("GPS Vertical Pos Drift too high", "GPS 垂直位置漂移过大"),
                ("GPS Hor Speed Drift too high", "GPS 水平速度漂移过大"),
                ("GPS Vert Speed Drift too high", "GPS 垂直速度漂移过大"),
                ("Estimator not using GPS", "估计器未使用 GPS"),
                ("Poor GPS Quality", "GPS 信号质量差"),
            };
            const string fail = "Preflight Fail: ";
            const string notice = "Preflight: ";
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING, MAV_TYPE.GROUND_ROVER })
                using (var replay = new Replay())
                {
                    bool eligible = vehicle != MAV_TYPE.GROUND_ROVER;
                    bool hasSpoofing = version >= 0x01100000;
                    bool hasJamming = version == 0x011200ff;
                    var severityOfNotice = hasSpoofing ? warning : critical;
                    var oppositeSeverity = hasSpoofing ? critical : warning;
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    ushort id = 1;

                    foreach (var (english, chinese) in reasons)
                    {
                        AssertSpeech(fail + english, critical, "预检失败：" + chinese, eligible);
                        AssertSpeech(notice + english, severityOfNotice, "预检提示：" + chinese, eligible);
                        AssertSpeech(notice + english, oppositeSeverity, null, false);
                        AssertSpeech(fail + english, warning, null, false);
                    }

                    AssertSpeech(fail + "GPS signal spoofed", critical, "预检失败：GPS 信号遭欺骗", eligible && hasSpoofing);
                    AssertSpeech(notice + "GPS signal spoofed", severityOfNotice, "预检提示：GPS 信号遭欺骗", eligible && hasSpoofing);
                    AssertSpeech(fail + "GPS signal jammed", critical, "预检失败：GPS 信号受到干扰", eligible && hasJamming);
                    AssertSpeech(notice + "GPS signal jammed", warning, "预检提示：GPS 信号受到干扰", eligible && hasJamming);
                    AssertSpeech(fail + "Strong magnetic interference", critical, "飞行前检查失败：强磁干扰", eligible);
                    AssertSpeech(notice + "Strong magnetic interference", warning, "预检提示：强磁干扰", eligible && hasJamming);
                    AssertSpeech(fail + "GPS signal jammed\t", critical, null, false);
                    AssertSpeech(notice + "GPS PDOP too high for receiver 2", severityOfNotice, null, false);
                    AssertSpeech(notice + "GPS pdop too high", severityOfNotice, null, false);

                    int count = speaker.Accepted.Count;
                    replay.Status(notice + "GPS PDOP too high", MAV_SEVERITY.INFO, id);
                    Assert.AreEqual(count, speaker.Accepted.Count);

                    void AssertSpeech(string wire, MAV_SEVERITY severity, string chinese, bool translate)
                    {
                        int previous = speaker.Accepted.Count;
                        replay.CompleteStatusText(wire, severity, id++);
                        Assert.AreEqual(previous + 1, speaker.Accepted.Count);
                        Assert.AreEqual(translate ? chinese : wire, speaker.Accepted.Last(), $"{version:X8}/{vehicle}/{severity}: {wire}");
                        Assert.AreEqual(wire, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(severity, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4PairedStatusSpeechRetainsWireTextLevelAndBuildScopes()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const string remoteId = "Remote ID system lost";
            const string mag = "EKF2_MAG_TYPE invalid, resetting to default";
            const string shutdown = "Dangerously low battery! Shutting system down in 60 seconds\t";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                Settings.Instance["severity"] = "4";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.QUADROTOR, MAV_TYPE.FIXED_WING })
                using (var replay = new Replay())
                {
                    bool hasRemoteId = version >= 0x01100000;
                    bool hasTabbedRemoteId = version >= 0x01120000;
                    bool hasMag = version >= 0x010f0000;
                    var notices = new[]
                    {
                        ("Error loading settings\t", critical, "加载设置失败"),
                        ("Error saving settings\t", critical, "保存设置失败"),
                        (shutdown, critical, "电池电量危险过低！系统将在 60 秒后关闭"),
                        ("Unsupported auto mode\t", critical, "不支持该自动模式"),
                        ("parameter_rc_channel_index out of bounds\t", warning, "parameter_rc_channel_index 越界"),
                        (remoteId, critical, hasRemoteId && !hasTabbedRemoteId ? "Remote ID 系统已失联" : null),
                        (remoteId + "\t", critical, hasTabbedRemoteId ? "Remote ID 系统连接已丢失" : null),
                        (mag, critical, hasMag ? "EKF2_MAG_TYPE 无效，正在恢复默认值" : null),
                        (mag, warning, null),
                        (shutdown, MAV_SEVERITY.EMERGENCY, null),
                        ("Error loading settings", critical, null),
                        ("parameter_rc_channel_index out of bounds\t", critical, null),
                    };

                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    ushort id = 1;
                    foreach (var (wire, severity, expected) in notices)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(wire, severity, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(expected ?? wire, speaker.Accepted.Last(), $"{version:X8}/{vehicle}/{severity}: {wire}");
                        Assert.AreEqual(wire, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(severity, replay.Receiver.MAV.cs.messageHighSeverity);
                    }

                    int pending = speaker.Accepted.Count;
                    replay.Status(shutdown.Substring(0, 50), critical, id++);
                    Assert.AreEqual(pending, speaker.Accepted.Count);

                    replay.Status("Error saving settings\t\0extra", critical, id++);
                    Assert.AreEqual("Error saving settings\t", speaker.Accepted.Last());

                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    replay.Status("Error loading settings\t", critical, id);
                    Assert.AreEqual("Error loading settings\t", speaker.Accepted.Last());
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
        public void Px4NavigatorAndEquipmentSpeechKeepsRawPhasesAndFollowsOriginalInfoSetting()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string minimum = "Using minimum takeoff altitude: 5.25 m\t";
            const string defaultAltitude = "Using default takeoff altitude: 5.2 m\t";
            const string orbit = "Orbit is outside geofence";
            const string figureEight = "Figure 8 is outside geofence";
            const string hover = "Transition to hover mode and descend.\t";
            const string vtolFailure = "Preflight Fail: VTOL fixed-wing system failure detected\t";
            var legacyInfo = new[]
            {
                ("RTL HOME activated\t", "已启动返航至返航点"),
                ("RTL Mission activated, continue mission\t", "已启动任务返航，继续任务"),
                ("RTL Mission activated, fly mission in reverse\t", "已启动任务返航，沿任务航线反向飞行"),
                ("RTL Mission activated, fly to home\t", "已启动任务返航，飞往返航点"),
                ("RTL to Mission landing, continue landing\t", "返航至任务着陆点，继续着陆"),
                ("RTL: landing at home position.\t", "RTL：正在返航点着陆"),
                ("RTL: landing at mission landing.\t", "RTL：正在任务着陆点着陆"),
                ("RTL: landing at safe landing point.\t", "RTL：正在安全着陆点着陆"),
                ("RTL: climb to -5 m (13 m above destination)\t", "RTL：爬升至 -5 m（高于目的地 13 m）"),
                ("RTL: descend to 130 m (-2 m above destination)\t", "RTL：下降至 130 m（高于目的地 -2 m）"),
                ("RTL: return at 78 m (25 m above destination)\t", "RTL：在 78 m 高度返航（高于目的地 25 m）"),
                ("RTL: loiter 3.5s\t", "RTL：盘旋 3.5 秒"),
                (minimum, "使用最低起飞高度：5.25 m"),
            };
            var estimatorMigration = new[]
            {
                ("Use EKF2_GPS_CTRL instead\n", "请改用 EKF2_GPS_CTRL"),
                ("GPS lon/lat is required for altitude fusion\n", "高度融合需要 GPS 经纬度"),
                ("Baro enabled by EKF2_HGT_REF\n", "EKF2_HGT_REF 已启用气压计"),
                ("Range enabled by EKF2_HGT_REF\n", "EKF2_HGT_REF 已启用测距"),
                ("GPS enabled by EKF2_HGT_REF\n", "EKF2_HGT_REF 已启用 GPS"),
                ("EV vertical position enabled by EKF2_HGT_REF\n", "EKF2_HGT_REF 已启用外部视觉垂直位置"),
                ("EKF2 EV use EKF2_EV_CTRL instead of EKF2_AID_MASK\n", "EKF2 外部视觉请改用 EKF2_EV_CTRL，原参数为 EKF2_AID_MASK"),
                ("EKF2 IMU accel bias inhibit use EKF2_IMU_CTRL instead of EKF2_AID_MASK\n",
                    "EKF2 IMU 加速度偏置抑制请改用 EKF2_IMU_CTRL，原参数为 EKF2_AID_MASK"),
                ("EKF2 drag fusion use EKF2_DRAG_CTRL instead of EKF2_AID_MASK\n",
                    "EKF2 阻力融合请改用 EKF2_DRAG_CTRL，原参数为 EKF2_AID_MASK"),
                ("EKF2 optical flow use EKF2_OF_CTRL instead of EKF2_AID_MASK\n",
                    "EKF2 光流请改用 EKF2_OF_CTRL，原参数为 EKF2_AID_MASK"),
            };
            var voice = new SpeechQueue();
            var oldSpeaker = MAVLinkInterface.Speech;
            var oldSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = voice;
                Settings.config = new Dictionary<string, string>(oldSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.HEXAROTOR, MAV_TYPE.VTOL_TILTROTOR })
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    bool earlier = version < 0x010f0000;
                    bool latest = version == 0x011200ff;
                    bool fixedWingBehavior = vehicle != MAV_TYPE.HEXAROTOR;
                    bool vtol = vehicle == MAV_TYPE.VTOL_TILTROTOR;
                    ushort id = 1;
                    Expect("Mission cannot be completed\t", critical, "无法完成任务");
                    Expect("unable to reach heading within timeout\t", critical, "未能在时限内达到目标航向");
                    Expect("Already higher than takeoff altitude\t", critical, "当前高度已高于起飞高度");
                    Expect("Mission land item could not be read.\t", critical, !earlier ? "无法读取任务的着陆项" : null);
                    Expect("RTL: unsupported MAV_FRAME\t", critical, !latest ? "RTL：不支持该 MAV_FRAME" : null);
                    Expect(orbit, critical, fixedWingBehavior ? "盘旋轨迹超出围栏" : null);
                    Expect(figureEight, critical, fixedWingBehavior && !earlier ? "八字飞行轨迹超出围栏" : null);
                    Expect("Preflight Fail: Parachute system missing", critical, "预检失败：未检测到降落伞系统");
                    Expect("Preflight Fail: Parachute system not ready", critical, "预检失败：降落伞系统未就绪");
                    Expect("Preflight Fail: Open Drone ID system missing", critical,
                        !earlier ? "预检失败：未检测到 Open Drone ID 系统" : null);
                    Expect("Preflight Fail: Open Drone ID system not ready", critical,
                        !earlier ? "预检失败：Open Drone ID 系统未就绪" : null);
                    Expect("Blank storage, parameters reset to default\t", warning,
                        latest ? "存储区为空，参数已恢复默认值" : null);
                    Expect(minimum, critical, earlier ? "使用最低起飞高度：5.25 m" : null);
                    Expect(defaultAltitude, critical);
                    Expect(vtolFailure, critical);
                    foreach (var (wire, chinese) in estimatorMigration)
                        Expect(wire, critical, earlier ? chinese : null);
                    Expect(estimatorMigration[0].Item1, warning);
                    Expect(estimatorMigration[0].Item1.TrimEnd('\n'), critical);

                    int before = voice.Accepted.Count;
                    replay.CompleteStatusText(vtolFailure, info, id++);
                    replay.CompleteStatusText(hover, info, id++);
                    replay.CompleteStatusText("RTL: land at destination\t", info, id++);
                    Assert.AreEqual(before, voice.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    foreach (var (wire, chinese) in legacyInfo)
                        Expect(wire, info, earlier ? chinese : null);
                    Expect(defaultAltitude, info, !earlier ? "使用默认起飞高度：5.2 m" : null);
                    Expect("RTL Mission land: climb to 55 m\t", info, !earlier ? "返航任务着陆：爬升至 55 m" : null);
                    Expect("RTL: start return at 55 m (30 m above destination)\t", info,
                        !earlier ? "返航：从 55 m 高度开始返航（高于目的地 30 m）" : null);
                    Expect("RTL: completed, loitering\t", info, "RTL：返航已完成，正在盘旋");
                    Expect("RTL: land at destination\t", info, "RTL：在目的地着陆");
                    Expect(vtolFailure, info, vtol ? "预检失败：检测到 VTOL 固定翼系统故障" : null);
                    Expect(hover, info, vtol ? "切换到悬停模式并下降" : null);
                    Expect("RTL: loiter 3.55s\t", info);
                    Expect("Using minimum takeoff altitude: 5.2 m\t", info);

                    void Expect(string raw, MAV_SEVERITY level, string chinese = null)
                    {
                        int count = voice.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(count + 1, voice.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, voice.Accepted.Last(), $"{version:X8}/{vehicle}/{level}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
                }
            }
            finally
            {
                MAVLinkInterface.Speech = oldSpeaker;
                Settings.config = oldSettings;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4AirframeSpeechKeepsOriginalLimitsAndAirspeedLevels()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string healthy = "Airspeed sensor healthy, start using again (-1, 2)\t";
            const string healthyZh = "空速传感器已恢复，重新使用（-1, 2）";
            const string noSensor = "No airspeed sensor detected. Switch to non-airspeed mode.\t";
            const string tooFew = "Primary airspeed index bigger than number connected sensors. Take last sensor.\t";
            const string scale = "Airspeed sensor Nr. 2 ASPD_SCALE updated: 1.0210 --> 1.1170";
            const string quadchute = "Quad-chute triggered\t";
            var multicopter = new[]
            {
                ("Tilt constrained to safe value\t", "倾斜角已限制在安全值"),
                ("Land tilt has been constrained by max tilt\t", "着陆倾斜角已受最大倾斜角限制"),
                ("Cruise speed has been constrained by max speed\t", "巡航速度已受最大速度限制"),
                ("Manual speed has been constrained by max speed\t", "手动飞行速度已受最大速度限制"),
                ("Manual backward speed has been constrained by forward speed\t", "手动后退速度已受前进速度限制"),
                ("Manual sideways speed has been constrained by forward speed\t", "手动侧向速度已受前进速度限制"),
                ("Ascent speed has been constrained by max speed\t", "上升速度已受最大速度限制"),
                ("Descent speed has been constrained by max speed\t", "下降速度已受最大速度限制"),
                ("Hover thrust has been constrained by min/max\t", "悬停推力已受最小值和最大值限制"),
            };
            var oldVtol = new[]
            {
                ("Quadchute: external command\t", "收到外部指令，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: loss of altitude during transition\t", "转换期间高度下降，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: maximum pitch exceeded\t", "超过最大俯仰角，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: maximum roll exceeded\t", "超过最大横滚角，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: minimum altitude breached\t", "低于最低允许高度，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: transition timeout\t", "飞行模式转换超时，VTOL 已应急切换至多旋翼模式"),
                ("Quadchute: Uncommanded descent detected\t", "检测到非指令下降，VTOL 已应急切换至多旋翼模式"),
            };
            var speaker = new SpeechQueue();
            var originalSpeaker = MAVLinkInterface.Speech;
            var originalSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(originalSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.HEXAROTOR, MAV_TYPE.FIXED_WING, MAV_TYPE.VTOL_FIXEDROTOR })
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    bool isVtol = vehicle == MAV_TYPE.VTOL_FIXEDROTOR;
                    bool airspeed = vehicle != MAV_TYPE.HEXAROTOR;
                    bool legacyRecovery = version < 0x01110000;
                    bool legacyQuadchute = version < 0x010f0000;
                    ushort id = 1;
                    foreach (var (wire, chinese) in multicopter)
                        Expect(wire, critical, vehicle != MAV_TYPE.FIXED_WING ? chinese : null);
                    foreach (var (wire, chinese) in oldVtol)
                        Expect(wire, critical, isVtol && legacyQuadchute ? chinese : null);
                    Expect(quadchute, critical, isVtol && !legacyQuadchute ? "已触发 VTOL 多旋翼应急切换" : null);
                    Expect(multicopter[0].Item1, MAV_SEVERITY.WARNING);
                    Expect("Airspeed sensor failure detected. Check connection and reboot.\t", critical,
                        airspeed ? "检测到空速传感器故障，请检查连接并重启" : null);
                    Expect("Airspeed sensor failure detected. Return to launch (RTL) is advised.\t", critical,
                        airspeed ? "检测到空速传感器故障，建议返航（RTL）" : null);
                    Expect(healthy, critical, airspeed && !legacyRecovery ? healthyZh : null);

                    int before = speaker.Accepted.Count;
                    replay.CompleteStatusText(healthy, info, id++);
                    replay.CompleteStatusText(noSensor, info, id++);
                    Assert.AreEqual(before, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    Expect(healthy, info, airspeed && legacyRecovery ? healthyZh : null);
                    Expect(noSensor, info, airspeed ? "未检测到空速传感器，已切换至无空速模式" : null);
                    Expect(tooFew, info, airspeed ? "主空速传感器编号超过已连接数量，已选用最后一个传感器" : null);
                    Expect("Airspeed estimation valid\t", info, airspeed ? "空速估计有效" : null);
                    Expect(scale, info, airspeed ? "空速传感器 2 的 ASPD_SCALE 已更新：1.0210 → 1.1170" : null);
                    Expect(healthy.Replace("-1, 2", "-1, 4"), critical,
                        airspeed && !legacyRecovery ? "空速传感器已恢复，重新使用（-1, 4）" : null);
                    Expect(healthy.Replace("-1, 2", "-1, 4"), info);
                    Expect(healthy.Replace("-1, 2", "-1, 5"), legacyRecovery ? info : critical);

                    void Expect(string raw, MAV_SEVERITY level, string chinese = null)
                    {
                        int previous = speaker.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(previous + 1, speaker.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, speaker.Accepted.Last(), $"{version:X8}/{vehicle}/{level}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
                }
            }
            finally
            {
                MAVLinkInterface.Speech = originalSpeaker;
                Settings.config = originalSettings;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4FlightStatusSpeechKeepsOriginalLevelsModeNamesAndTimes()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string oldHold = "Failsafe activated, entering Hold for 25 seconds\t";
            const string hold = "Failsafe activated: entering Hold for 25 seconds\t";
            const string groundLink = "Connection to ground station lost\t";
            const string precision = "Precision landing\t";
            const string seconds = "Approaching max flight time (system will RTL in 60 seconds)\t";
            const string minutes = "Approaching max flight time (system will RTL in 12 minutes)\t";
            const string holdZh = "失效保护已触发：进入保持模式 25 秒";
            const string extOld = "Preflight Fail: Failure triggered by external system";
            const string extNew = "Preflight Fail: triggered by external system";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    bool legacy = version < 0x010f0000;
                    bool remoteId = version >= 0x01100000;
                    bool modernExternal = version >= 0x01110000;
                    bool latest = version == 0x011200ff;
                    ushort id = 1;

                    Expect("Failsafe activated\t", critical, "失效保护已触发");
                    Expect(oldHold, critical, legacy ? holdZh : null);
                    Expect(hold, critical, legacy ? null : holdZh);
                    Expect((legacy ? oldHold : hold).Replace("25", "26"), critical);
                    Expect(seconds, warning, "即将达到最长飞行时间，系统将在 60 秒后返航");
                    Expect(minutes, warning, "即将达到最长飞行时间，系统将在 12 分钟后返航");
                    Expect(seconds, critical);
                    Expect("Maximum flight time reached\t", critical, "已达到最长飞行时间");
                    Expect("System does not support shutdown\t", critical, "系统不支持关机");
                    Expect("Parachute system lost", critical, latest ? null : "降落伞系统已失联");
                    Expect("Parachute system lost\t", critical, latest ? "降落伞系统连接已丢失" : null);
                    Expect("OpenDroneID system lost", critical, remoteId ? null : "OpenDroneID 系统连接已丢失");
                    Expect("Preflight Fail: Altitude failure", critical, "预检失败：高度异常");
                    Expect("Preflight Fail: Attitude failure (pitch)", critical, "预检失败：俯仰姿态异常");
                    Expect("Preflight Fail: Attitude failure (roll)", critical, "预检失败：横滚姿态异常");
                    Expect("Preflight Fail: Imbalanced propeller detected", critical, "预检失败：检测到螺旋桨不平衡");
                    Expect("Preflight Fail: Motor failure detected", critical, latest ? null : "预检失败：检测到电机故障");
                    Expect("Preflight Fail: ESC failure detected", critical, latest ? null : "预检失败：检测到电调故障");
                    Expect(extOld, critical, modernExternal ? null : "预检失败：由外部系统触发");
                    Expect(extNew, critical, modernExternal ? "预检失败：由外部系统触发" : null);
                    ExpectMode("AUTO_RTL", legacy ? "返航" : null);
                    ExpectMode("Return", !legacy ? "返航" : null);
                    ExpectMode("AUTO_LOITER", legacy ? "保持" : null);
                    ExpectMode("Hold", !legacy ? "保持" : null);
                    ExpectMode("Altitude Cruise", modernExternal ? "定高巡航" : null);
                    ExpectMode("Guided Course", latest ? "航向引导" : null);
                    ExpectMode("External 8", !legacy ? "外部模式 8" : null);
                    ExpectMode("VTOL Takeoff", !legacy ? "垂直起飞" : null);
                    ExpectMode("External 9", null);
                    ExpectMode("9: unallocated", null);
                    string engaged = legacy ? "Kill-switch engaged\t" : "Kill engaged\t";
                    string disengaged = legacy ? "Kill-switch disengaged\t" : "Kill disengaged\t";
                    string engagedChinese = legacy ? "紧急停止开关已开启" : "电机急停已启用";
                    string disengagedChinese = legacy ? "紧急停止开关已解除" : "紧急停止已解除";
                    Expect(engaged, critical, engagedChinese);
                    Expect(disengaged, critical);
                    Expect(legacy ? "Kill engaged\t" : "Kill-switch engaged\t", critical);
                    int before = speaker.Accepted.Count;
                    replay.Status(seconds.Substring(0, 50), warning, id++);
                    replay.Status(groundLink, info, id++);
                    replay.Status(precision, info, id++);
                    replay.Status(engaged, info, id++);
                    replay.Status(disengaged, info, id++);
                    Assert.AreEqual(before, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    Expect(groundLink, info, "与地面站的连接已断开");
                    Expect(precision, info, "正在精确着陆");
                    Expect(engaged, info, engagedChinese);
                    Expect(disengaged, info, disengagedChinese);

                    void ExpectMode(string mode, string chinese)
                    {
                        Expect($"Switching to {mode} is currently not available\t", critical,
                            chinese == null ? null : $"当前无法切换到 {chinese} 模式");
                    }

                    void Expect(string raw, MAV_SEVERITY level, string chinese = null)
                    {
                        int count = speaker.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(count + 1, speaker.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, speaker.Accepted.Last(), $"{version:X8}/{level}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4ReceiverAndPeripheralSpeechKeepsWireLevelsAndByteValues()
        {
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string localFrame = "SET_POSITION_TARGET_LOCAL_NED coordinate frame 255 unsupported\t";
            const string oldLanding = "landing target: coordinate frame 255 unsupported\t";
            const string newLanding = "Landing target: coordinate frame 255 unsupported\t";
            const string transponder = "Transponder Failure\t";
            const string transponderSystem = "Transponder System Failure\t";
            var cases = new[]
            {
                ("Failed to communicate with IO, abort.\t", emergency, "无法与 I/O 模块通信，已中止"),
                ("IO protocol/firmware mismatch, abort.\t", emergency, "I/O 协议或固件不匹配，已中止"),
                ("[IO] config read fail, abort.\t", emergency, "[IO] 读取配置失败，已中止"),
                ("IO RC config upload fail\t", critical, "上传 I/O 遥控配置失败"),
                ("Hardware fault: GPS PPS disabled\t", warning, "硬件故障：GPS PPS 已禁用"),
                ("Obstacle message received in unsupported frame 255\t", critical, "收到使用不受支持坐标系 255 的障碍物消息"),
                ("SET_POSITION_TARGET_LOCAL_NED invalid\t", critical, "SET_POSITION_TARGET_LOCAL_NED 无效"),
                ("SET_POSITION_TARGET_LOCAL_NED force not supported\t", critical, "SET_POSITION_TARGET_LOCAL_NED 不支持 force 字段"),
                ("SET_POSITION_TARGET_GLOBAL_INT force not supported\t", critical, "SET_POSITION_TARGET_GLOBAL_INT 不支持 force 字段"),
                (localFrame, critical, "SET_POSITION_TARGET_LOCAL_NED 使用了不受支持的坐标系 255"),
                ("SET_POSITION_TARGET_GLOBAL_INT invalid coordinate frame 255\t", critical, "SET_POSITION_TARGET_GLOBAL_INT 的坐标系 255 无效"),
                ("ODOMETRY: estimator_type 255 unsupported\t", critical, "ODOMETRY 不支持估计器类型 estimator_type 255"),
            };
            var queue = new SpeechQueue();
            var originalSpeaker = MAVLinkInterface.Speech;
            var originalSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = queue;
                Settings.config = new Dictionary<string, string>(originalSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    bool legacyLanding = version < 0x010f0000;
                    ushort id = 1;
                    foreach (var (wire, severity, chinese) in cases)
                        Expect(wire, severity, chinese);
                    Expect(oldLanding, critical, legacyLanding ? "着陆目标使用了不受支持的坐标系 255" : null);
                    Expect(newLanding, critical, legacyLanding ? null : "着陆目标使用了不受支持的坐标系 255");
                    Expect(localFrame.Replace("255", "256"), critical);
                    Expect(localFrame, MAV_SEVERITY.ERROR);
                    Expect(cases[0].Item1, critical);
                    Expect(cases[4].Item1, critical);
                    Expect(transponder, critical);
                    int before = queue.Accepted.Count;
                    replay.Status(localFrame.Substring(0, 50), critical, id++);
                    replay.Status(transponder, info, id++);
                    replay.Status(transponderSystem, info, id++);
                    Assert.AreEqual(before, queue.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    Expect(transponder, info, "应答机故障");
                    Expect(transponderSystem, info, "应答机系统故障");

                    void Expect(string raw, MAV_SEVERITY level, string chinese = null)
                    {
                        int previous = queue.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(previous + 1, queue.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, queue.Accepted.Last(), $"{version:X8}/{level}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
                }
            }
            finally
            {
                MAVLinkInterface.Speech = originalSpeaker;
                Settings.config = originalSettings;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4MissionTransferSpeechKeepsNativeTimeoutAndStorageReadFormats()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string read = "Mission storage: Unable to read from storage, type: 2\t";
            const string readWithBytes = "Mission storage: Unable to read from storage, type: 2 bytes read: -1\t";
            const string legacyTimeout = "Operation timeout\t";
            const string newTimeout = "Mission sync timeout\t";
            const string oldId = "WPM: WP CURR CMD: Error setting ID\t";
            const string newPartner = "REJ. MIS ITEM: partner id mismatch\t";
            const string alreadyDownloading = "Mission download request ignored, already active\t";
            var common = new[]
            {
                ("Mission storage: Unable to write to microSD\t", "任务存储：无法写入 microSD 卡"),
                ("Received unknown mission type, abort.\t", "收到未知任务类型，已中止"),
                ("ERROR: Waypoint index exceeds list capacity\t", "错误：航点编号超出列表容量"),
                ("ERROR: wp index out of bounds\t", "错误：航点编号越界"),
                ("REJ. WP CMD: partner id mismatch\t", "拒绝航点命令：对端 ID 不匹配"),
                ("WPM: WP CURR CMD: Not in list\t", "航点管理：当前航点命令指定的航点不在列表中"),
                ("WPM: IGN WP CURR CMD: Busy\t", "航点管理：当前忙，已忽略当前航点命令"),
                ("WPM: REJ. CMD: Req. WP was unexpected\t", "航点管理：拒绝命令，航点请求不符合当前传输状态"),
                ("WPM: REJ. CMD: Busy\t", "航点管理：当前忙，命令被拒绝"),
                ("WPM: REJ. CMD: partner id mismatch\t", "航点管理：对端 ID 不匹配，命令被拒绝"),
                ("WPM: IGN MISSION_COUNT: Busy\t", "航点管理：当前忙，已忽略 MISSION_COUNT"),
                ("IGN MISSION_ITEM: No transfer\t", "当前无传输，已忽略 MISSION_ITEM"),
                ("IGN MISSION_ITEM: Busy\t", "当前忙，已忽略 MISSION_ITEM"),
                ("IGN MISSION_ITEM: Invalid item\t", "任务项无效，已忽略 MISSION_ITEM"),
                ("Unable to write on micro SD\t", "无法写入 microSD 卡"),
                ("WPM: IGN CLEAR CMD: Busy\t", "航点管理：当前忙，已忽略清除命令"),
            };
            var queue = new SpeechQueue();
            var originalSpeaker = MAVLinkInterface.Speech;
            var originalSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = queue;
                Settings.config = new Dictionary<string, string>(originalSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.OCTOROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    bool hasReadBytes = version < 0x010f0000;
                    bool changedTimeout = version == 0x011200ff;
                    ushort id = 1;
                    foreach (var (raw, chinese) in common)
                        Expect(raw, critical, chinese);
                    Expect(oldId, critical, hasReadBytes ? "航点管理：设置当前航点 ID 时出错" : null);
                    Expect(newPartner, critical, version >= 0x01100000 ? "拒绝任务项：对端 ID 不匹配" : null);
                    Expect(legacyTimeout, critical, changedTimeout ? null : "操作超时");
                    Expect(newTimeout, critical, changedTimeout ? "任务同步超时" : null);
                    Expect(readWithBytes, critical, hasReadBytes ? "任务存储：无法读取，类型 2，已读取字节数 -1" : null);
                    Expect(read, critical, hasReadBytes ? null : "任务存储：无法读取，类型 2");

                    Expect(readWithBytes.Replace("-1", "32768"), critical);
                    Expect(read.Replace("type: 2", "type: 3"), critical);
                    Expect(common[0].Item1, MAV_SEVERITY.ERROR);
                    int before = queue.Accepted.Count;
                    replay.Status(readWithBytes.Substring(0, 50), critical, id++);
                    replay.CompleteStatusText(alreadyDownloading, info, id++);
                    Assert.AreEqual(before, queue.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    Expect(alreadyDownloading, info, "任务下载已在进行，已忽略本次请求");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Expect(common[0].Item1, critical);

                    void Expect(string raw, MAV_SEVERITY level, string chinese = null)
                    {
                        int previous = queue.Accepted.Count;
                        replay.CompleteStatusText(raw, level, id++);
                        Assert.AreEqual(previous + 1, queue.Accepted.Count);
                        Assert.AreEqual(chinese ?? raw, queue.Accepted.Last(), $"{version:X8}/{level}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
                }
            }
            finally
            {
                MAVLinkInterface.Speech = originalSpeaker;
                Settings.config = originalSettings;
            }
        }

        [TestMethod]
        [DoNotParallelize]
        public void Px4MissionDiagnosticSpeechPreservesOriginalValidationAndStorageBody()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string unsupportedApproach =
                "Mission rejected: unsupported landing approach entrance waypoint type. Only ORBIT_TO_ALT or WAYPOINT allowed.\t";
            const string current = "First waypoint too far away: 420m, 200 max\t";
            const string home = "First waypoint far away from home: 420m. Correct mission loaded?\t";
            const string noLock = "Not yet ready for mission, no position lock.\t";
            const string closest = "Could not set mission closest to position.\t";
            const string missingJump = "Mission could not reset jump count.\t";
            const string vtolBody = "Mission rejected: Mission contains VTOL items but vehicle is not a VTOL\t";
            const string landFirst = "Mission rejected: starts with land waypoint.\t";
            const string slope = "Mission rejected: the landing glide slope is steeper than the vehicle setting of 12.3 degrees.\t";
            const string correction =
                "Reduce the glide slope, lower the entrance altitude 12 meters, or increase the landing approach distance 310 meters.\t";
            var common = new[]
            {
                ("Mission rejected: Add Landing item or remove Takeoff.\t", "任务被拒绝：请添加着陆任务项或移除起飞任务项"),
                ("Mission rejected: Add Takeoff item or remove Landing.\t", "任务被拒绝：请添加起飞任务项或移除着陆任务项"),
                ("Mission rejected: Landing waypoint/pattern required.\t", "任务被拒绝：需要着陆航点或着陆航线"),
                ("Mission rejected: Takeoff waypoint required.\t", "任务被拒绝：需要起飞航点"),
                ("Mission rejected: Takeoff or Landing item missing.\t", "任务被拒绝：缺少起飞或着陆任务项"),
                ("Mission rejected: Takeoff altitude below home altitude!\t", "任务被拒绝：起飞高度低于返航点高度"),
                ("Mission rejected: starts with landing\t", "任务被拒绝：第一项为着陆"),
                ("Invalid mission state.\t", "任务状态无效"),
                ("No valid mission available, refusing takeoff\t", "没有有效任务，拒绝起飞"),
                ("No valid mission available, loitering\t", "没有有效任务，正在盘旋"),
                ("DO JUMP waypoint could not be written.\t", "无法写入 DO JUMP 航点"),
                ("Waypoint could not be read.\t", "无法读取航点"),
                ("Mission start denied! No valid mission\t", "拒绝启动任务：没有有效任务"),
                ("Mission rejected: takeoff not first waypoint item\t", "任务被拒绝：起飞项不是首个航点项"),
                ("Mission rejected: No home pos, WP 42 uses rel alt\t", "任务被拒绝：HOME 点未设置，航点 42 使用相对高度"),
                ("Mission rejected: item 42: unsupported cmd: 65535\t", "任务被拒绝：第 42 项的命令 65535 不受支持"),
                ("Distance between waypoint and gate too close: 0 meters\t", "航点与航门距离过近：0 米"),
            };

            var queue = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = queue;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.HEXAROTOR, MAV_TYPE.FIXED_WING, MAV_TYPE.VTOL_TAILSITTER_DUOROTOR })
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    bool earlier = version < 0x010f0000;
                    bool legacyDistance = version < 0x01100000;
                    bool fixedWing = vehicle == MAV_TYPE.FIXED_WING;
                    bool vtol = vehicle == MAV_TYPE.VTOL_TAILSITTER_DUOROTOR;
                    ushort id = 1;

                    foreach (var (wire, chinese) in common)
                        Expect(wire, critical, chinese);
                    Expect("Mission item could not be set.\t", critical, earlier ? null : "无法设置任务项");
                    Expect(closest, critical, earlier ? null : "无法设置离当前位置最近的任务项");
                    Expect(missingJump, critical, earlier ? null : "任务无法重置跳转计数");
                    Expect("Mission rejected: Landing waypoint/pattern required.", critical,
                        earlier ? null : "任务被拒绝：需要着陆航点或着陆航线");
                    Expect(vtolBody, critical, !earlier && !vtol ? "任务被拒绝：任务含 VTOL 项，但当前飞行器不支持 VTOL" : null);
                    Expect(landFirst, critical, fixedWing || vtol ? "任务被拒绝：第一项为着陆" : null);
                    Expect("Mission rejected: more than one land start.\t", critical,
                        fixedWing || vtol ? "任务被拒绝：含多个着陆起始指令" : null);
                    Expect("Mission rejected: land start item before RTL item not possible.\t", critical,
                        fixedWing || vtol ? "任务被拒绝：着陆起始项不能位于 RTL 项之前" : null);
                    Expect("Mission rejected: invalid land start.\t", critical,
                        fixedWing || vtol ? "任务被拒绝：着陆起始项无效" : null);
                    Expect("Mission rejected: the approach waypoint must be above the landing point.\t", critical,
                        fixedWing ? "任务被拒绝：进近航点必须高于着陆点" : null);
                    Expect(current, critical, legacyDistance ? "首个航点距离过远：420 m（最大允许 200 m）" : null);
                    Expect(home, critical, legacyDistance ? null : "首个航点距 HOME 点 420m，距离过远。是否已加载正确的任务？");
                    Expect(slope, critical, fixedWing ? "任务被拒绝：着陆下滑角超过飞行器设置的 12.3°" : null);
                    Expect(correction, critical, fixedWing ? "请减小下滑角、将入口高度降低 12 米，或将着陆进近距离增加 310 米" : null);
                    Expect(unsupportedApproach, critical, fixedWing
                        ? "任务被拒绝：不支持该着陆进近入口航点类型，只允许 ORBIT_TO_ALT 或 WAYPOINT" : null);

                    int pending = queue.Accepted.Count;
                    replay.Status(unsupportedApproach.Substring(0, 50), critical, id++);
                    replay.Status(noLock, info, id++);
                    Assert.AreEqual(pending, queue.Accepted.Count);
                    Expect(common[0].Item1, MAV_SEVERITY.ERROR);
                    Expect("Mission rejected: No home pos, WP 0 uses rel alt\t", critical);
                    Expect("Mission rejected: item 42: unsupported cmd: 65536\t", critical);
                    Expect("Distance between waypoint and gate too close: 1 meters\t", critical);
                    Settings.Instance["severity"] = "6";
                    Expect(noLock, info, "任务尚未就绪：位置尚未锁定");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Expect(common[0].Item1, critical);

                    void Expect(string rawText, MAV_SEVERITY level, string chinese = null)
                    {
                        int before = queue.Accepted.Count;
                        replay.CompleteStatusText(rawText, level, id++);
                        Assert.AreEqual(before + 1, queue.Accepted.Count);
                        Assert.AreEqual(chinese ?? rawText, queue.Accepted.Last(), $"{version:X8}/{vehicle}/{level}: {rawText}");
                        Assert.AreEqual(rawText, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4PreflightCalibrationSpeechKeepsVersionWordingAndOriginalLevels()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string calibrating = "Arming denied: calibrating\t";
            const string unresolved = "Arming denied: Resolve system health failures first\t";
            const string throttle = "Arming denied: high throttle\t";
            const string aboveCenter = "Arming denied: throttle above center\t";
            const string manual = "Arming denied: switch to manual mode first\t";
            const string unsafeThrottle = "Arming denied: throttle not in safe position\t";
            const string oldDisarm = "Disarming denied! Not landed\t";
            const string disarm = "Disarming denied: not landed\t";
            const string yaw = "Yaw Airmode requires disabling the stick arm gesture\t";
            const string esc = "ESC calibration denied! Press safety button first\t";
            const string safety = "Preflight Fail: Vehicle is in safety configuration";
            const string trimDone = "trim cal done\t";
            var queue = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = queue;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.HEXAROTOR, MAV_TYPE.FIXED_WING })
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    Settings.Instance["severity"] = "4";
                    ushort id = 1;
                    bool legacy = version < 0x010f0000;
                    bool recentThrottle = version == 0x011200ff;

                    Expect(calibrating, critical, legacy ? null : "拒绝解锁：正在校准");
                    Expect(unresolved, critical, legacy ? null : "拒绝解锁：请先处理系统健康检查故障");
                    Expect(throttle, critical, recentThrottle ? null : "拒绝解锁：油门过高");
                    Expect(aboveCenter, critical, recentThrottle ? null : "拒绝解锁：油门高于中位");
                    Expect(manual, critical, recentThrottle ? null : "拒绝解锁：请先切换到手动模式");
                    Expect(unsafeThrottle, critical, recentThrottle ? "拒绝解锁：油门未处于安全位置" : null);
                    Expect(oldDisarm, critical, legacy ? "拒绝上锁：飞行器尚未着陆" : null);
                    Expect(disarm, critical, legacy ? null : "拒绝锁定：飞行器尚未着陆");
                    Expect(yaw, critical, vehicle == MAV_TYPE.FIXED_WING ? null : "Yaw Airmode 需要禁用摇杆解锁手势");
                    Expect("Arm stick gesture disabled if arm switch in use\t", critical, "使用解锁开关时，摇杆解锁手势被禁用");
                    Expect("Preflight Fail: ESC telemetry missing", critical, "预检失败：缺少电调遥测");
                    Expect(safety, critical, legacy ? null : "预检失败：飞行器处于安全配置");
                    Expect("TRIM: PARAM SET FAIL\t", critical, "微调：设置参数失败");
                    Expect("no inputs, aborting\t", critical, "没有输入，正在中止");
                    Expect("command denied during calibration: 4294967295\t", critical, "正在校准，命令 4294967295 被拒绝");
                    Expect("command denied during calibration: 4294967296\t", critical);
                    Expect("command denied during calibration: 042\t", critical);
                    Expect("Unsupported ARM_DISARM param: -2.125\t", critical, "不支持的 ARM_DISARM 参数：-2.125");
                    Expect("Unsupported ARM_DISARM param: -2.12\t", critical);
                    Expect("Unsupported ARM_DISARM param: -2.125\t", MAV_SEVERITY.ERROR);
                    Expect(calibrating.TrimEnd('\t'), critical);
                    Expect(esc, critical, "拒绝电调校准：请先按下安全按钮");
                    Expect("calibration save failed", critical, "保存校准数据失败");

                    int before = queue.Accepted.Count;
                    replay.Status(esc.Substring(0, 50), critical, id++);
                    replay.Status(trimDone, info, id++);
                    Assert.AreEqual(before, queue.Accepted.Count);
                    Expect(trimDone, critical);
                    Settings.Instance["severity"] = "6";
                    Expect(trimDone, info, "微调校准完成");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    Expect(esc, critical);

                    void Expect(string wire, MAV_SEVERITY level, string translated = null)
                    {
                        int previous = queue.Accepted.Count;
                        replay.CompleteStatusText(wire, level, id++);
                        Assert.AreEqual(previous + 1, queue.Accepted.Count);
                        Assert.AreEqual(translated ?? wire, queue.Accepted.Last(), $"{version:X8}/{vehicle}/{level}: {wire}");
                        Assert.AreEqual(wire, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4TerrainGeofenceSpeechPreservesSourceLevelsVersionsAndAircraft()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string terrain = "Terrain collision risk, descent is stopped\t";
            const string outside = "Geofence: approaching or outside geofence";
            const string earlyOutside = "Geofence violation: approaching or outside geofence";
            const string earlyViolation = "Preflight Fail: Geofence violation";
            const string missingHome = "Geofence invalid, doesn't contain Home position\t";
            const string missingPosition = "Geofence invalid, doesn't contain current vehicle position\t";
            const string hagl = "Target altitude higher than max HAGL\t";
            const string imported = "Geofence imported\t";
            const string orbit = "Orbit radius limit exceeded\t";
            const string landingRadius = "Mission rejected: the landing point must be outside the orbit radius.\t";
            var queue = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = queue;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                foreach (var vehicle in new[] { MAV_TYPE.HEXAROTOR, MAV_TYPE.FIXED_WING, MAV_TYPE.VTOL_TAILSITTER_DUOROTOR })
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: vehicle, version: version, hash: BitConverter.GetBytes(hash));
                    ushort id = 1;
                    bool modernTerrain = version >= 0x01100000;
                    bool splitsGeofenceViolation = version >= 0x010f0000;

                    Expect("Altitude change is outside geofence\t", critical, "高度变更超出围栏");
                    Expect("Reposition is outside geofence\t", critical, "重新定位目标超出围栏");
                    Expect("Geofence: import error\t", critical, "围栏导入错误");
                    Expect("Geofence requires valid home position\t", critical, "围栏需要有效的返航点");
                    Expect("Preflight Fail: Geofence RTL requires valid home", critical, "预检失败：围栏返航需要有效返航点");
                    Expect("Geofence violation for waypoint 42\t", critical, "航点 42 超出地理围栏");
                    Expect("Geofence violation for waypoint 0042\t", critical);
                    Expect("Geofence violation for waypoint 65536\t", critical);
                    Expect("Geofence: import error\t", MAV_SEVERITY.ERROR);
                    Expect(earlyViolation, critical, !splitsGeofenceViolation ? "预检失败：超出地理围栏" : null);
                    Expect(earlyOutside, critical, splitsGeofenceViolation && !modernTerrain
                        ? "围栏告警：接近或已超出地理围栏" : null);
                    Expect(outside, critical, modernTerrain ? "围栏：正在接近边界或已超出围栏" : null);
                    Expect(missingHome, critical, splitsGeofenceViolation ? "围栏无效：未包含返航点" : null);
                    Expect(missingPosition, critical, splitsGeofenceViolation ? "围栏无效：未包含飞行器当前位置" : null);
                    Expect(terrain, critical, modernTerrain ? "存在地形碰撞风险，已停止下降" : null);
                    Expect(orbit, critical, vehicle != MAV_TYPE.FIXED_WING ? "盘旋半径超出限制" : null);
                    Expect(orbit, MAV_SEVERITY.ALERT);

                    int before = queue.Accepted.Count;
                    replay.Status(landingRadius.Substring(0, 50), critical, id);
                    Assert.AreEqual(before, queue.Accepted.Count);
                    replay.Status(landingRadius.Substring(50), critical, id++, sequence: 1);
                    Assert.AreEqual(before + 1, queue.Accepted.Count);
                    Assert.AreEqual(vehicle == MAV_TYPE.FIXED_WING ? "任务被拒绝：着陆点必须在盘旋半径之外"
                        : landingRadius, queue.Accepted.Last());

                    before = queue.Accepted.Count;
                    replay.Status(hagl, info, id++);
                    replay.Status(imported, info, id++);
                    Assert.AreEqual(before, queue.Accepted.Count);
                    Expect(hagl, MAV_SEVERITY.ERROR);
                    Settings.Instance["severity"] = "6";
                    Expect(hagl, info, modernTerrain ? "目标高度高于最大离地高度 HAGL" : null);
                    Expect(imported, info, "围栏已导入");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Expect(terrain, critical);

                    void Expect(string rawText, MAV_SEVERITY level, string spoken = null)
                    {
                        int previous = queue.Accepted.Count;
                        replay.CompleteStatusText(rawText, level, id++);
                        Assert.AreEqual(previous + 1, queue.Accepted.Count);
                        Assert.AreEqual(spoken ?? rawText, queue.Accepted.Last(), $"{version:X8}/{vehicle}/{level}");
                        Assert.AreEqual(rawText, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4PairedEquipmentSpeechKeepsWireLevelsAndVersionSpecificEscAdvice()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const MAV_SEVERITY warning = MAV_SEVERITY.WARNING;
            const MAV_SEVERITY info = MAV_SEVERITY.INFO;
            const string airspeed = "Airspeed estimation invalid\t";
            const string camera = "Hardware fault: Camera capture disabled\t";
            const string longOffline = "ESC1 ESC2 ESC3 ESC4 ESC5 ESC6 ESC7 ESC8 ESC9 ESC10 ESC11 ESC12 offline. Land now!\t";
            var speaker = new SpeechQueue();
            var previousSpeaker = MAVLinkInterface.Speech;
            var previousSettings = Settings.config;
            try
            {
                MAVLinkInterface.Speech = speaker;
                Settings.config = new Dictionary<string, string>(previousSettings);
                Settings.Instance["speechenable"] = "True";
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    Settings.Instance["severity"] = "4";
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: BitConverter.GetBytes(hash));
                    bool newEscAdvice = version == 0x011200ffu;
                    ushort id = 1;

                    Expect("ESC1 offline. \t", critical, "ESC1 已离线");
                    Expect("ESC1 ESC3 offline. Land now!\t", critical, "ESC1 ESC3 已离线，请立即降落！");
                    Expect("ESC2: over voltage.  \t", emergency, "电调 2：过压。");
                    Expect("ESC2: motor over temperature. Reduce throttle \t", emergency, "电调 2：电机过温，请减小油门");
                    const string land = "ESC2: over RPM. Land now! \t";
                    const string reduce = "ESC2: over RPM. Reduce throttle \t";
                    Expect(land, emergency, newEscAdvice ? land : "电调 2：转速过高，请立即降落！");
                    Expect(reduce, emergency, newEscAdvice ? "电调 2：转速过高，请减小油门" : reduce);
                    Expect(camera, warning, "硬件故障：相机捕获已禁用");
                    Expect("Connection to mission computer lost\t", critical, "与任务计算机的连接已断开");
                    Expect("High latency data link lost\t", critical, "高延迟数据链路已断开");
                    Expect("Control high latency failed! Telemetry unavailable\t", critical, "高延迟控制失败：遥测不可用");
                    Expect("Not enough bandwidth to enable log streaming\t", critical, "带宽不足，无法启用日志流");
                    Expect(camera, MAV_SEVERITY.ERROR, camera);
                    Expect("ESC2: over voltage.  \t", critical, "ESC2: over voltage.  \t");
                    Expect("ESC13 offline. \t", critical, "ESC13 offline. \t");
                    Expect("ESC2: unexpected fault.  \t", emergency, "ESC2: unexpected fault.  \t");
                    Expect(airspeed, MAV_SEVERITY.ERROR, airspeed);

                    int pending = speaker.Accepted.Count;
                    replay.Status(longOffline.Substring(0, 50), critical, id);
                    Assert.AreEqual(pending, speaker.Accepted.Count);
                    replay.Status(longOffline.Substring(50), critical, id++, sequence: 1);
                    Assert.AreEqual(pending + 1, speaker.Accepted.Count);
                    Assert.AreEqual(newEscAdvice
                        ? "ESC1 ESC2 ESC3 ESC4 ESC5 ESC6 ESC7 ESC8 ESC9 ESC10 ESC11 ESC12 已离线，请立即降落！"
                        : longOffline, speaker.Accepted.Last());

                    pending = speaker.Accepted.Count;
                    replay.Status(airspeed, info, id++);
                    Assert.AreEqual(pending, speaker.Accepted.Count);

                    Settings.Instance["severity"] = "6";
                    Expect(airspeed, info, "空速估计无效");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    Expect(camera, warning, camera);

                    void Expect(string body, MAV_SEVERITY level, string speech)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(body, level, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(speech, speaker.Accepted.Last(), $"{version:X8}/{level}: {body}");
                        Assert.AreEqual(body, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(level, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
        public void Px4PairedSensorSpeechPreservesCompleteOriginalLevelsAndSensorDetails()
        {
            const MAV_SEVERITY critical = MAV_SEVERITY.CRITICAL;
            const MAV_SEVERITY emergency = MAV_SEVERITY.EMERGENCY;
            const string clipping = "Accel 3 clipping, not safe to fly!\t";
            const string allFaults = "MAG #3 failed:  OFF STALE TIMEOUT ERR CNT ERR DNST!\t";
            var notices = new[]
            {
                (clipping, critical, "加速度计 3 读数超量程，无法安全飞行！"),
                ("Gyro 0 clipping, not safe to fly!\t", critical, "陀螺仪 0 读数超量程，无法安全飞行！"),
                ("Accel #0 fail:  OFF!\t", emergency, "加速度计 #0 失效：无数据！"),
                ("Gyro #1 fail:  STALE!\t", emergency, "陀螺仪 #1 失效：数据过期！"),
                ("BARO #2 failed:  TIMEOUT ERR DNST!\t", emergency, "气压计 #2 失效：超时、错误密度过高！"),
                (allFaults, emergency, "磁力计 #3 失效：无数据、数据过期、超时、错误次数过多、错误密度过高！"),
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
                foreach (var (version, hash) in ModernPx4SpeechBuilds)
                using (var replay = new Replay())
                {
                    replay.Receiver.sysidcurrent = 1;
                    replay.Receiver.compidcurrent = 1;
                    replay.Prove(vehicle: MAV_TYPE.HEXAROTOR, version: version, hash: BitConverter.GetBytes(hash));
                    ushort id = 1;

                    foreach (var (wire, severity, expected) in notices)
                        AssertSpeech(wire, severity, expected);
                    AssertSpeech(clipping, emergency, clipping);
                    AssertSpeech(allFaults, critical, allFaults);

                    const string wrongReasonOrder = "Gyro #1 fail:  TIMEOUT STALE!\t";
                    AssertSpeech(wrongReasonOrder, emergency, wrongReasonOrder);
                    const string wrongNumber = "Gyro #4 fail:  STALE!\t";
                    AssertSpeech(wrongNumber, emergency, wrongNumber);
                    AssertSpeech(clipping.TrimEnd('\t'), critical, clipping.TrimEnd('\t'));

                    int pending = speaker.Accepted.Count;
                    replay.Status(allFaults.Substring(0, 50), emergency, id);
                    Assert.AreEqual(pending, speaker.Accepted.Count);
                    replay.Status(allFaults.Substring(50), critical, id++, sequence: 1);
                    Assert.AreEqual(pending + 1, speaker.Accepted.Count);
                    Assert.AreEqual(allFaults, speaker.Accepted.Last());

                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, version: version, hash: BitConverter.GetBytes(hash));
                    AssertSpeech(clipping, critical, clipping);

                    void AssertSpeech(string raw, MAV_SEVERITY severity, string expected)
                    {
                        int before = speaker.Accepted.Count;
                        replay.CompleteStatusText(raw, severity, id++);
                        Assert.AreEqual(before + 1, speaker.Accepted.Count);
                        Assert.AreEqual(expected, speaker.Accepted.Last(), $"{version:X8}/{severity}: {raw}");
                        Assert.AreEqual(raw, replay.Receiver.MAV.cs.messages.Last().message);
                        Assert.AreEqual(severity, replay.Receiver.MAV.cs.messageHighSeverity);
                    }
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
                replay.Prove(vehicle: MAV_TYPE.GROUND_ROVER);
                replay.Status(missingData, MAV_SEVERITY.CRITICAL, 1);
                Assert.IsNull(replay.Suffix(0));
            }
        }


        [TestMethod]
        [DoNotParallelize]
        public void Px4StockEstimatorPreflightShowsOnlyReviewedReleaseText()
        {
            const string missing = "Preflight Fail: ekf2 missing data";
            const string missingChinese = "飞行前检查失败：EKF2 缺少数据";
            const string strongInterference = "Preflight Fail: Strong magnetic interference";
            var common = new[]
            {
                (Raw: missing, Chinese: missingChinese),
                (Raw: "Preflight Fail: horizontal velocity unstable", Chinese: "飞行前检查失败：水平速度不稳定"),
                (Raw: "Preflight Fail: vertical velocity unstable", Chinese: "飞行前检查失败：垂直速度不稳定"),
                (Raw: "Preflight Fail: horizontal position unstable", Chinese: "飞行前检查失败：水平位置不稳定"),
                (Raw: "Preflight Fail: height estimate not stable", Chinese: "飞行前检查失败：高度估计不稳定"),
                (Raw: "Preflight Fail: High Accelerometer Bias", Chinese: "预检失败：加速度计偏置过大"),
                (Raw: "Preflight Fail: High Gyro Bias", Chinese: "预检失败：陀螺仪偏置过大"),
            };
            var releases = new[]
            {
                (Version: 0x011100ffu, Hash: Px4Hash, Extra: new[]
                {
                    (Raw: "Preflight Fail: heading estimate not stable", Chinese: "飞行前检查失败：航向估计不稳定"),
                    (Raw: strongInterference, Chinese: "飞行前检查失败：强磁干扰"),
                }),
                (Version: 0x011200ffu, Hash: new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 }, Extra: new[]
                {
                    (Raw: "Preflight Fail: heading estimate invalid", Chinese: "预检失败：航向估计无效"),
                    (Raw: "Preflight Fail: no heading reference", Chinese: "预检失败：缺少航向参考"),
                }),
            };

            for (int version = 0; version < releases.Length; version++)
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.HEXAROTOR, MAV_TYPE.OCTOROTOR, MAV_TYPE.TRICOPTER })
            {
                var release = releases[version];
                var notices = common.Concat(release.Extra).ToArray();
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: vehicle, version: release.Version, hash: release.Hash);
                    var state = replay.Receiver.MAVlist[1, 1].cs;
                    for (int i = 0; i < notices.Length; i++)
                    {
                        replay.Status(notices[i].Raw, MAV_SEVERITY.CRITICAL, (ushort)(2000 + i));
                        Assert.AreEqual(notices[i].Chinese, replay.Suffix(i),
                            $"{release.Version:X8}/{vehicle}: {notices[i].Raw}");
                        Assert.AreEqual(notices[i].Raw, state.messageHighDisplay);
                    }
                    var rows = state.messages.ToArray();
                    CollectionAssert.AreEqual(notices.Select(n => n.Raw).ToArray(), rows.Select(r => r.message).ToArray());
                    Assert.IsTrue(rows.All(r => r.severity == (byte)MAV_SEVERITY.CRITICAL));

                    foreach (var other in releases[1 - version].Extra)
                    {
                        replay.Status(other.Raw, MAV_SEVERITY.CRITICAL, (ushort)(2020 + state.messages.Count));
                        // The 1.18.0 shared estimator emits the same CRITICAL variant when required.
                        bool coveredByReplayFallback = release.Version == 0x011200ffu && other.Raw == strongInterference;
                        Assert.AreEqual(coveredByReplayFallback ? other.Chinese : null,
                            replay.Suffix(state.messages.Count - 1), $"{release.Version:X8}/{vehicle}: {other.Raw}");
                    }
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            var exact = releases[1];
            var vendor = (byte[])exact.Hash.Clone();
            vendor[0] = 1;
            foreach (var rejected in new[]
            {
                (Vehicle: MAV_TYPE.HEXAROTOR, Version: 0x01120080u, Hash: exact.Hash),
                (Vehicle: MAV_TYPE.HEXAROTOR, Version: exact.Version, Hash: Px4Hash),
                (Vehicle: MAV_TYPE.HEXAROTOR, Version: exact.Version, Hash: vendor),
                (Vehicle: MAV_TYPE.GROUND_ROVER, Version: exact.Version, Hash: exact.Hash),
            })
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle: rejected.Vehicle, version: rejected.Version, hash: rejected.Hash);
                    replay.Status(missing, MAV_SEVERITY.CRITICAL, 2050);
                    Assert.IsNull(replay.Suffix(0));
                }
            }

            using (var replay = new Replay())
            {
                replay.Prove(vehicle: MAV_TYPE.TRICOPTER, version: exact.Version, hash: exact.Hash);
                replay.Status(missing, MAV_SEVERITY.WARNING, 2051);
                replay.Status(missing + "\t", MAV_SEVERITY.CRITICAL, 2052);
                replay.Status(missing + "\0extra", MAV_SEVERITY.CRITICAL, 2053);
                replay.Status(missing, MAV_SEVERITY.CRITICAL, 2054, component: 42);
                replay.Status(missing, MAV_SEVERITY.CRITICAL, 2055, system: 2);
                for (int i = 0; i < 3; i++)
                    Assert.IsNull(replay.Suffix(i));
                Assert.IsNull(replay.Suffix(0, component: 42));
                Assert.IsNull(replay.Suffix(0, system: 2));

                replay.Status(missing, MAV_SEVERITY.CRITICAL, 2056);
                int verifiedRow = replay.Receiver.MAVlist[1, 1].cs.messages.Count - 1;
                Assert.AreEqual(missingChinese, replay.Suffix(verifiedRow));
                replay.Prove(vehicle: MAV_TYPE.OCTOROTOR, version: exact.Version, hash: exact.Hash);
                Assert.IsNull(replay.Suffix(verifiedRow));
            }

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
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING);
                    replay.Status(missing, MAV_SEVERITY.CRITICAL, 2057);
                    Assert.AreEqual(missingChinese, replay.Suffix(0));
                    CollectionAssert.AreEqual(new[] { missingChinese }, speaker.Accepted);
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
                    // The separately proven fixed wing is outside the selected system's speech route.
                    Assert.AreEqual(thresholdTranslation, replay.Suffix(0, system: 2));
                    var otherState = replay.Receiver.MAVlist[2, 1].cs;
                    Assert.AreEqual(otherState.messageHigh, otherState.messageHighDisplay);
                    replay.Prove(vehicle: MAV_TYPE.FIXED_WING, system: 3, sendVersion: false);
                    replay.Status(head, MAV_SEVERITY.CRITICAL, 364, system: 3);
                    replay.Status(tail, MAV_SEVERITY.CRITICAL, 364, sequence: 1, system: 3);
                    Assert.IsNull(replay.Suffix(0, system: 3));
                    Assert.IsFalse(speaker.Accepted.Skip(4).Contains(thresholdTranslation));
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
