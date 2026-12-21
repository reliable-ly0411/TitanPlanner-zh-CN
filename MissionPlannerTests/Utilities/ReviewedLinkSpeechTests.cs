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

        private sealed class CaptionSpeaker : Speaker, ISpeechWithCaption
        {
            internal readonly List<string> Captions = new List<string>();
            public bool TrySpeakAsync(string spoken, string caption)
            {
                Captions.Add(caption);
                return TrySpeakAsync(spoken);
            }
        }

        private class Speaker : ISpeech, ISpeechSubmission
        {
            internal readonly List<string> Accepted = new List<string>();
            public bool speechEnable { get; set; } = true;
            public bool IsReady { get; set; } = true;
            public void SpeakAsync(string text) => TrySpeakAsync(text);
            public void SpeakAsyncCancelAll() { }
            public bool TrySpeakAsync(string text) { Accepted.Add(text); return true; }
        }

        [DoNotParallelize]
        [TestMethod]
        public void Plane434PlaybackUsesOnlyAlreadyIdentifiedArmDiagnostics()
        {
            WithSpeech(speaker =>
            {
                const string landing = "Arm: In landing sequence";
                const string off = "GCS Failsafe Off";
                using (var p = new Replay())
                {
                    p.Heartbeat(MAV_TYPE.FIXED_WING, MAV_AUTOPILOT.ARDUPILOTMEGA);
                    p.Status(off);
                    p.Status(landing, MAV_SEVERITY.CRITICAL);
                    p.Prove(MAV_TYPE.FIXED_WING, 0x040304ffu, "f73e812f");
                    p.Status(landing, MAV_SEVERITY.CRITICAL);
                    p.Status(landing, MAV_SEVERITY.WARNING);
                    p.Status("PreArm: In landing sequence", MAV_SEVERITY.CRITICAL);
                    p.Status("Arm: Rangefinder A: No Data", MAV_SEVERITY.CRITICAL);
                    p.Status("Arm: Rangefinder B: No Data", MAV_SEVERITY.CRITICAL);
                    p.Status("Arm: GPS 2 failing configuration checks", MAV_SEVERITY.CRITICAL);
                    p.Status("Arm: GPS 3 failing configuration checks", MAV_SEVERITY.CRITICAL);
                    p.Status("Arm: AHRS: not using configured AHRS type", MAV_SEVERITY.CRITICAL);
                }
                using (var other = new Replay())
                {
                    other.Prove(MAV_TYPE.FIXED_WING, 0x040304ffu, "f73e812e");
                    other.Status(landing, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] {
                    off, landing, "解锁：正在执行着陆序列", landing, "解锁：测距仪 A：无数据",
                    "Arm: Rangefinder B: No Data", "解锁：GPS 2 配置检查未通过",
                    "Arm: GPS 3 failing configuration checks", "解锁：AHRS：未使用配置的 AHRS 后端", landing
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void Px4101PlaybackKeepsOriginalHandoverAndGpsWarningLevels()
        {
            WithSpeech(speaker =>
            {
                const string pilot = "Autonomy off! Returned control to pilot";
                const string drift = "Preflight: GPS Horizontal Pos Drift too high";
                var hash = new byte[] { 0, 0, 0, 0xb3, 0xc2, 0x16, 0xf0, 0xe0 };
                using (var p = new Replay())
                {
                    p.ProveVersion(MAV_TYPE.QUADROTOR, 0x010a01ffu, MAV_AUTOPILOT.PX4, hash);
                    p.Status(pilot, MAV_SEVERITY.CRITICAL);
                    p.Status(pilot);
                    p.Status(drift);
                    p.Status(drift, MAV_SEVERITY.CRITICAL);
                    p.Status(pilot + "!", MAV_SEVERITY.CRITICAL);
                }
                using (var other = new Replay())
                {
                    hash[7]++;
                    other.ProveVersion(MAV_TYPE.QUADROTOR, 0x010a01ffu, MAV_AUTOPILOT.PX4, hash);
                    other.Status(pilot, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] {
                    "自主控制已停用，控制权已交还飞手", pilot, "预检提示：GPS 水平位置漂移过大",
                    drift, pilot + "!", pilot
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReplayStartupSpeechPreservesCanonicalCopterIndexRanges()
        {
            WithSpeech(speaker =>
            {
                using (var beta = new Replay())
                {
                    beta.Prove(MAV_TYPE.QUADROTOR, 0x04010080u, "9e517b7d");
                    beta.Status("ArduCopter V4.1.0-beta5 (9e517b7d)", MAV_SEVERITY.INFO);
                    beta.Status("EKF3 lane switch 0", MAV_SEVERITY.CRITICAL);
                    beta.Status("EKF3 lane switch 2", MAV_SEVERITY.CRITICAL);
                    beta.Status("EKF3 lane switch 3", MAV_SEVERITY.CRITICAL);
                    beta.Status("EKF3 lane switch 01", MAV_SEVERITY.CRITICAL);
                    beta.Status("EKF primary changed:2");
                    beta.Status("EKF primary changed:-1");
                    beta.Status("EKF3 IMU2 emergency yaw reset");
                    beta.Status("EKF3 IMU3 emergency yaw reset");
                    beta.Status("EKF3 IMU2 emergency yaw reset!");
                }
                using (var dev = new Replay())
                {
                    dev.Heartbeat(MAV_TYPE.QUADROTOR, MAV_AUTOPILOT.ARDUPILOTMEGA);
                    dev.Status("ArduCopter V4.3.0-dev (f5462df0)", MAV_SEVERITY.INFO);
                    dev.Status("Potential Thrust Loss (2)", MAV_SEVERITY.EMERGENCY);
                    dev.Status("Potential Thrust Loss (4)", MAV_SEVERITY.EMERGENCY);
                    dev.Status("Potential Thrust Loss (0)", MAV_SEVERITY.EMERGENCY);
                    dev.Status("Potential Thrust Loss (5)", MAV_SEVERITY.EMERGENCY);
                    dev.Status("Potential Thrust Loss (4", MAV_SEVERITY.EMERGENCY);
                }
                CollectionAssert.AreEqual(new[] {
                    "EKF3 切换到通道 0", "EKF3 切换到通道 2", "EKF3 lane switch 3", "EKF3 lane switch 01",
                    "主 EKF 已切换至 2", "EKF primary changed:-1", "EKF3 IMU2 紧急重置偏航",
                    "EKF3 IMU3 emergency yaw reset", "EKF3 IMU2 emergency yaw reset!",
                    "可能出现推力损失（2）", "可能出现推力损失（4）", "Potential Thrust Loss (0)",
                    "Potential Thrust Loss (5)", "Potential Thrust Loss (4"
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReplayStartupSpeechKeepsMissingVersionOutOfDisplayAndRequiresPrimaryBanner()
        {
            WithSpeech(speaker =>
            {
                const string banner = "ArduCopter V4.3.0-dev (f5462df0)";
                const string lane = "EKF3 lane switch 0";
                using (var replay = new Replay())
                {
                    replay.Heartbeat(MAV_TYPE.QUADROTOR, MAV_AUTOPILOT.ARDUPILOTMEGA);
                    replay.Status(banner, MAV_SEVERITY.INFO, component: 42);
                    replay.Status(lane, MAV_SEVERITY.CRITICAL);
                    replay.Status(banner, MAV_SEVERITY.INFO);
                    replay.Status(lane, MAV_SEVERITY.CRITICAL);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.IsTrue(string.IsNullOrEmpty(replay.Receiver.MessagesDisplaySuffix(rows, rows[rows.Count - 1])));
                    replay.Status(lane, MAV_SEVERITY.WARNING);
                    replay.Status("EKF3 lane switch 10", MAV_SEVERITY.CRITICAL);
                    replay.Status("Potential Thrust Loss (3)", MAV_SEVERITY.EMERGENCY);
                    replay.Status("GPS Glitch", MAV_SEVERITY.CRITICAL);
                    replay.Status("Glitch cleared", MAV_SEVERITY.CRITICAL);
                    replay.Status("ArduCopter V4.3.0-dev (f5462df1)", MAV_SEVERITY.INFO);
                    replay.Status(lane, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] {
                    lane, "EKF3 切换到通道 0", lane, "EKF3 lane switch 10", "可能出现推力损失（3）",
                    "GPS Glitch", "信号异常已恢复", lane
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReplayStartupSpeechChecksBetaIdentitySeverityAndExactParameters()
        {
            WithSpeech(speaker =>
            {
                const string banner = "ArduPlane V4.6.0-beta2 (b0943909)";
                const string warning = "Warning: Arming Checks Disabled";
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x04060080u, "b0943909");
                    replay.Status(warning);
                    replay.Status(banner, MAV_SEVERITY.INFO);
                    replay.Status(warning);
                    replay.Status(warning, MAV_SEVERITY.ERROR);
                    replay.Status(warning + "!");
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x04060080u, "b0943908");
                    replay.Status(warning);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x04010080u, "9e517b7d");
                    replay.Status("ArduCopter V4.1.0-beta5 (9e517b7d)", MAV_SEVERITY.INFO);
                    replay.Status("GPS Glitch", MAV_SEVERITY.CRITICAL);
                    replay.Status("EKF3 IMU1 emergency yaw reset");
                    replay.Status("EKF primary changed:0");
                    replay.Status("Crash: Disarming: AngErr=168>30, Accel=0.3<3.0", MAV_SEVERITY.EMERGENCY);
                    replay.Status("Crash: Disarming: AngErr=168>30, Accel=0.3<", MAV_SEVERITY.EMERGENCY);
                    replay.Status("Vibration compensation ON", MAV_SEVERITY.CRITICAL);
                    Settings.Instance["severity"] = "1";
                    replay.Status("Vibration compensation ON", MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] {
                    warning, "警告：解锁检查已禁用", warning, warning + "!", warning,
                    "GPS 信号异常", "EKF3 IMU1 紧急重置偏航", "主 EKF 已切换至 0",
                    "检测到坠机，正在上锁。角度误差 168 大于 30，加速度 0.3 小于 3.0",
                    "Crash: Disarming: AngErr=168>30, Accel=0.3<", "振动补偿已开启"
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void CommanderDiagnosticsSpeakOnlyTheExactCriticalStatusText()
        {
            const string cancel = "[cal] calibration cancelled";
            const string denied = "Calibration denied: not supported in SIH mode\t";
            const string unsupported = "Unsupported main mode\t";
            var hash = new byte[] { 0, 0, 0, 0xd6, 0xf1, 0xdd, 0x5a, 0x93 };
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Heartbeat(MAV_TYPE.QUADROTOR, MAV_AUTOPILOT.PX4);
                    replay.Status(cancel, MAV_SEVERITY.CRITICAL);
                    replay.ProveVersion(MAV_TYPE.QUADROTOR, 0x011200ffu, MAV_AUTOPILOT.PX4, hash);
                    replay.Status(cancel, MAV_SEVERITY.CRITICAL);
                    replay.Status(denied, MAV_SEVERITY.CRITICAL, id: 1);
                    replay.Status("Unsupported base mode\t", MAV_SEVERITY.CRITICAL);
                    replay.Status(unsupported, MAV_SEVERITY.CRITICAL);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(unsupported, rows[rows.Count - 1].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[rows.Count - 1].severity);
                    replay.Status(unsupported.TrimEnd(), MAV_SEVERITY.CRITICAL);
                    replay.Status(denied, MAV_SEVERITY.ERROR);
                    replay.Status(cancel, MAV_SEVERITY.CRITICAL, component: 42);
                }
                using (var earlier = new Replay())
                {
                    earlier.ProveVersion(MAV_TYPE.FIXED_WING, 0x010e00ffu, MAV_AUTOPILOT.PX4,
                        new byte[] { 0, 0, 0, 0x72, 0xdd, 0x41, 0xc5, 0xb8 });
                    earlier.Status(cancel, MAV_SEVERITY.CRITICAL);
                    earlier.Status(unsupported, MAV_SEVERITY.CRITICAL);
                }
                using (var unknown = new Replay())
                {
                    hash[7]++;
                    unknown.ProveVersion(MAV_TYPE.QUADROTOR, 0x011200ffu, MAV_AUTOPILOT.PX4, hash);
                    unknown.Status(cancel, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] { cancel, "[cal] 校准已取消", "拒绝校准：SIH 模式下不支持校准",
                    "不支持此基础模式", "不支持此主模式", unsupported.TrimEnd(), denied, cancel,
                    "[cal] 校准已取消", unsupported, cancel }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotStatusSpeechKeepsNoticeAndInfoOptIn()
        {
            const string initialized = "EKF3 IMU0 initialised";
            const string ins = "Beginning INS calibration. Do not move vehicle";
            const string camera = "GoPro in Solo gimbal detected";
            const string calibration = "Disarm to allow calibration";
            WithSpeech(speaker =>
            {
                using (var sub = new Replay())
                {
                    sub.Prove(MAV_TYPE.SUBMARINE, 0x040502ffu, "a7dbabce");
                    sub.Status(camera, MAV_SEVERITY.NOTICE);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "5";
                    sub.Status(camera, MAV_SEVERITY.NOTICE);
                    sub.Status(calibration, MAV_SEVERITY.NOTICE);
                }
                foreach (var hash in new[] { "87ad4123", "cede211a" })
                using (var sub = new Replay())
                {
                    sub.Prove(MAV_TYPE.SUBMARINE, 0x040500ffu, hash);
                    sub.Status(calibration, MAV_SEVERITY.NOTICE);
                    sub.Status(camera, MAV_SEVERITY.NOTICE);
                }
                using (var copter = new Replay())
                {
                    copter.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "c10adf90");
                    copter.Status(initialized, MAV_SEVERITY.INFO);
                    Assert.AreEqual(6, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    copter.Status(initialized, MAV_SEVERITY.INFO);
                    copter.Status("EKF3 IMU1 tilt alignment complete", MAV_SEVERITY.INFO);
                    copter.Status("EKF3 IMU2 MAG1 initial yaw alignment complete", MAV_SEVERITY.INFO);
                    copter.Status("EKF3 IMU0 MAG2 in-flight yaw alignment complete", MAV_SEVERITY.INFO);
                    copter.Status("EKF3 IMU3 initialised", MAV_SEVERITY.INFO);
                    copter.Status("EKF3 IMU0 MAG3 initial yaw alignment complete", MAV_SEVERITY.INFO);
                    copter.Status(initialized, MAV_SEVERITY.WARNING);
                }
                foreach (var (version, hash) in new[]
                {
                    (0x040703ffu, "4197cedf"), (0x04070480u, "87818d91"), (0x04080000u, "a74db4b1")
                })
                using (var rover = new Replay())
                {
                    rover.Prove(MAV_TYPE.GROUND_ROVER, version, hash);
                    rover.Status(ins, MAV_SEVERITY.INFO);
                }
                using (var boat = new Replay())
                {
                    boat.Prove(MAV_TYPE.SURFACE_BOAT, 0x04070480u, "87818d91");
                    boat.Status(ins, MAV_SEVERITY.INFO);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "检测到 Solo 云台中的 GoPro", "请先锁定，再进行校准", "请先锁定，再进行校准", camera,
                    "请先锁定，再进行校准", camera, "EKF3 IMU0 已初始化", "EKF3 IMU1 倾斜对准完成",
                    "EKF3 IMU2 MAG1 初始偏航对准完成", "EKF3 IMU0 MAG2 飞行中偏航对准完成",
                    "EKF3 IMU3 initialised", "EKF3 IMU0 MAG3 initial yaw alignment complete", initialized,
                    "开始校准 INS。请保持载具静止", "开始校准 INS。请保持载具静止", "开始校准 INS。请保持载具静止", ins
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void Px416AirspeedVoiceRequiresVerifiedPlaneAndCompleteCriticalPrompts()
        {
            WithSpeech(_ =>
            {
                var speaker = new CaptionSpeaker();
                MAVLinkInterface.Speech = speaker;
                const string wind = "[cal] Ensure sensor is not measuring wind";
                const string pitot = "[cal] Blow into front of pitot without touching";
                var hash = new byte[] { 0, 0, 0, 0x57, 0x91, 0x53, 0xa3, 0x6e };
                using (var plane = new Replay())
                {
                    plane.ProveVersion(MAV_TYPE.FIXED_WING, 0x011000ffu, MAV_AUTOPILOT.PX4, hash);
                    plane.Status(wind, MAV_SEVERITY.CRITICAL, id: 1);
                    plane.Status(pitot, MAV_SEVERITY.CRITICAL, id: 2);
                    plane.Status(wind, MAV_SEVERITY.ERROR, id: 3);
                    plane.Status(pitot + "!", MAV_SEVERITY.CRITICAL, id: 4);
                }
                using (var copter = new Replay())
                {
                    copter.ProveVersion(MAV_TYPE.QUADROTOR, 0x011000ffu, MAV_AUTOPILOT.PX4, hash);
                    copter.Status(pitot, MAV_SEVERITY.CRITICAL, id: 1);
                }
                using (var unknown = new Replay())
                {
                    hash[7]++;
                    unknown.ProveVersion(MAV_TYPE.FIXED_WING, 0x011000ffu, MAV_AUTOPILOT.PX4, hash);
                    unknown.Status(wind, MAV_SEVERITY.CRITICAL, id: 1);
                }
                CollectionAssert.AreEqual(new[] {
                    "空速校准，请确保传感器未测到气流。", "空速校准，请向空速管前端吹气，不要触碰空速管。",
                    wind, pitot + "!", pitot, wind
                }, speaker.Accepted);
                CollectionAssert.AreEqual(new[] {
                    "[cal] 请确保传感器未测到气流", "[cal] 请向空速管前端吹气，不要触碰空速管"
                }, speaker.Captions);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void PlaneAirspeedErrorsKeepExactBuildNumberSpellingAndThreshold()
        {
            WithSpeech(_ =>
            {
                var speaker = new CaptionSpeaker();
                MAVLinkInterface.Speech = speaker;
                const string missing = "MS4525[0]: no sensor found";
                const string failed = "Airspeed 1 init failed";
                const string uncalibrated = "Airspeed 1 not initalized, cannot cal";
                using (var plane = new Replay())
                {
                    plane.Prove(MAV_TYPE.FIXED_WING, 0x040506ffu, "bbf0b066");
                    Settings.Instance["severity"] = "2";
                    plane.Status(failed, MAV_SEVERITY.ERROR);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "4";
                    plane.Status(missing, MAV_SEVERITY.ERROR);
                    plane.Status(failed, MAV_SEVERITY.ERROR);
                    plane.Status(uncalibrated, MAV_SEVERITY.ERROR);
                    Assert.AreEqual(uncalibrated, plane.Receiver.MAV.cs.messageHigh);
                    plane.Status(missing, MAV_SEVERITY.WARNING);
                    plane.Status("Airspeed 2 init failed", MAV_SEVERITY.ERROR);
                    plane.Status("Airspeed 1 not initialized, cannot cal", MAV_SEVERITY.ERROR);
                }
                using (var unknown = new Replay())
                {
                    unknown.Prove(MAV_TYPE.FIXED_WING, 0x040506ffu, "bbf0b067");
                    unknown.Status(failed, MAV_SEVERITY.ERROR);
                }
                CollectionAssert.AreEqual(new[] {
                    "MS4525，0 号传感器未检测到。", "1 号空速计初始化失败。", "1 号空速计未初始化，无法校准。",
                    missing, "Airspeed 2 init failed", "Airspeed 1 not initialized, cannot cal", failed
                }, speaker.Accepted);
                CollectionAssert.AreEqual(new[] {
                    "MS4525[0]：未检测到传感器", "空速计 1 初始化失败", "空速计 1 未初始化，无法校准"
                }, speaker.Captions);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ChineseReadingKeepsVerifiedCaptionsAndExactWireFallback()
        {
            WithSpeech(_ =>
            {
                var speaker = new CaptionSpeaker();
                MAVLinkInterface.Speech = speaker;
                const string sbf = "GPS 2: SBF is not currently logging";
                using (var ap = new Replay())
                {
                    ap.Prove(MAV_TYPE.QUADROTOR, 0x040700ffu, "1511f271");
                    ap.Status(sbf, MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    ap.Status(sbf, MAV_SEVERITY.INFO);
                    Assert.AreEqual(sbf, ap.Receiver.MAV.cs.messageHigh);
                    ap.Status("GPS 3: SBF is not currently logging", MAV_SEVERITY.INFO);
                    ap.Status("PreArm: No SD card", MAV_SEVERITY.CRITICAL);
                }
                const string baro = "[lpe] baro fault, r  1.25 m, beta  2.50";
                using (var px = new Replay())
                {
                    px.ProveVersion(MAV_TYPE.QUADROTOR, 0x011100ffu, MAV_AUTOPILOT.PX4,
                        BitConverter.GetBytes(0xd6f12ad1c4000000UL));
                    px.Status(baro, MAV_SEVERITY.CRITICAL, id: 1);
                    px.Status(baro, MAV_SEVERITY.WARNING, id: 2);
                    px.Status("[lpe] GPS timeout ", MAV_SEVERITY.CRITICAL, id: 3);
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    px.Status(baro, MAV_SEVERITY.CRITICAL, id: 4);
                }
                CollectionAssert.AreEqual(new[] { "GPS 2：SBF 当前未记录日志",
                    "[lpe] 气压计故障：残差 r  1.25 m，beta  2.50", "[lpe] GPS数据超时" }, speaker.Captions);
                CollectionAssert.AreEqual(new[] { "2 号 GPS，SBF 当前没有记录日志。",
                    "GPS 3: SBF is not currently logging", "气压计故障，残差 r 为 1.25 米，贝塔值为 2.50。",
                    baro, "GPS 数据超时。", baro }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void LocalSpeechDoesNotRewriteAnIdenticalUserWarningOrFirmwareFallback()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    var cs = replay.Receiver.MAV.cs;
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var set = typeof(CurrentState).GetMethod("SetLocalHudText", flags);
                    var poll = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged", flags);
                    const string raw = "PERIPH_OVERCURRENT";
                    set.Invoke(cs, new object[] { raw, "外设供电过流。" });
                    var last = poll.Invoke(cs, new object[] { speaker, "" });
                    Assert.AreEqual(raw, last);
                    poll.Invoke(cs, new object[] { speaker, last });
                    cs.messageHigh = raw;
                    poll.Invoke(cs, new object[] { speaker, "" });
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { "外设供电过流。", raw, raw }, speaker.Accepted);
                    set.Invoke(cs, new object[] { " ", "不应新增播报" });
                    poll.Invoke(cs, new object[] { speaker, raw });
                    Assert.AreEqual(" ", speaker.Accepted[3]); // Original backend rejects whitespace.
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SpeechDefaultsAndUnitsLeaveSavedTextAndLegacyConversionUntouched()
        {
            WithSpeech(_ =>
            {
                const string source = "WARNING, Battery at {batv} Volt, {batp} percent";
                Assert.AreEqual("警告，电池电压 {batv} 伏，剩余电量百分之 {batp}。", SpeechWording.Default(source));
                Assert.AreEqual("警告，{name} 当前为 {value}。", SpeechWording.Default("WARNING: {name} is {value}"));
                var alt = CurrentState.AltUnit;
                var speed = CurrentState.SpeedUnit;
                try
                {
                    using (var replay = new Replay())
                    {
                        var mav = replay.Receiver.MAV;
                        mav.cs.mode = "Unknown";
                        CurrentState.AltUnit = "ft";
                        CurrentState.SpeedUnit = "kts";
                        const string saved = "My NAV {mode} {altunit} {speedunit}";
                        Assert.AreEqual("My NAV 未知模式 英尺 节",
                            MissionPlanner.ArduPilot.Common.SpeechConversionForPlayback(mav, saved));
                        Assert.AreEqual("My NAV Unknown ft kts",
                            MissionPlanner.ArduPilot.Common.speechConversion(mav, saved));
                        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                        Assert.AreEqual(source, SpeechWording.Default(source, englishFallback: true));
                        Assert.AreEqual("My NAV Unknown ft kts",
                            MissionPlanner.ArduPilot.Common.SpeechConversionForPlayback(mav, saved));
                    }
                }
                finally
                {
                    CurrentState.AltUnit = alt;
                    CurrentState.SpeedUnit = speed;
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void PlaneReplayBeforeVersionSpeaksOnlyTheOriginalRecoveryNotice()
        {
            const string raw = "Throttle failsafe off";
            const string expected = "油门失效保护已解除";
            WithSpeech(_ =>
            {
                var speaker = new CaptionSpeaker();
                MAVLinkInterface.Speech = speaker;
                using (var replay = new Replay())
                {
                    replay.Heartbeat(MAV_TYPE.FIXED_WING, MAV_AUTOPILOT.ARDUPILOTMEGA);
                    Settings.Instance["severity"] = "3";
                    replay.Status(raw);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "4";
                    replay.Status(raw);
                    var state = replay.Receiver.MAV.cs;
                    Assert.AreEqual(raw, state.messages[1].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, state.messages[1].severity);
                    Assert.AreEqual(raw, state.messageHigh);
                    CollectionAssert.AreEqual(new[] { expected }, speaker.Accepted);
                    CollectionAssert.AreEqual(new[] { expected }, speaker.Captions);

                    replay.Prove(MAV_TYPE.FIXED_WING, 0x04070480u, "87818d91");
                    var readback = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.AreEqual(raw, readback.Invoke(state, new object[] { speaker, "" }));
                    CollectionAssert.AreEqual(new[] { expected }, speaker.Accepted);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void PlaneReplayBeforeVersionRequiresCompleteUncontestedSource()
        {
            const string raw = "Throttle failsafe off";
            const MAV_AUTOPILOT ap = MAV_AUTOPILOT.ARDUPILOTMEGA;
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Heartbeat(MAV_TYPE.FIXED_WING, ap, system: 2);
                    replay.Status(raw);
                    replay.Heartbeat(MAV_TYPE.FIXED_WING, ap);
                    replay.Status(raw, component: 42);
                    replay.Status(raw, MAV_SEVERITY.CRITICAL);
                    replay.Status(raw + "\0X");
                    replay.Status(raw, id: 11);
                    replay.Status(raw + "!");
                    replay.Status("Throttle failsafe on");
                    replay.Heartbeat(MAV_TYPE.QUADROTOR, ap);
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { raw, raw, raw, raw, raw, raw + "!", "Throttle failsafe on", raw },
                        speaker.Accepted);
                }
                foreach (var autopilot in new[] { MAV_AUTOPILOT.PX4, ap })
                using (var replay = new Replay())
                {
                    speaker.Accepted.Clear();
                    replay.Heartbeat(MAV_TYPE.FIXED_WING, autopilot);
                    if (autopilot == ap)
                        replay.Status("ArduCopter V4.3.0-dev (f5462df0)", MAV_SEVERITY.INFO);
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted);
                }
                using (var replay = new Replay())
                {
                    speaker.Accepted.Clear();
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040704ffu, "87818d91");
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void RecordedPlaneThrottleWarningsKeepTheOriginalLevelAndBuild() =>
            CheckPlaneThrottleWarning("Throttle failsafe off", "油门失效保护已解除");

        [DoNotParallelize]
        [TestMethod]
        public void PlaneThrottleOnUsesReviewedCaptionAndOriginalThreshold() =>
            CheckPlaneThrottleWarning("Throttle failsafe on", "油门失效保护已触发");

        private static void CheckPlaneThrottleWarning(string raw, string expected)
        {
            WithSpeech(_ =>
            {
                var voice = new CaptionSpeaker();
                MAVLinkInterface.Speech = voice;
                foreach (var (version, hash) in new[]
                {
                    (0x040703ffu, "4197cedf"), (0x04070480u, "87818d91"),
                    (0x04080000u, "fe7540b4"), (0x04080000u, "a74db4b1")
                })
                using (var replay = new Replay())
                {
                    voice.Accepted.Clear();
                    voice.Captions.Clear();
                    replay.Prove(MAV_TYPE.FIXED_WING, version, hash);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Settings.Instance["severity"] = "3";
                    replay.Status(raw);
                    Assert.AreEqual(0, voice.Accepted.Count);
                    Settings.Instance["severity"] = "4";
                    replay.Status(raw);
                    Assert.AreEqual(raw, replay.Receiver.MAV.cs.messageHigh);
                    Assert.AreEqual(expected, replay.Receiver.MessagesDisplaySuffix(rows, rows[1]));
                    replay.Status(raw, MAV_SEVERITY.CRITICAL);
                    Assert.IsNull(replay.Receiver.MessagesDisplaySuffix(rows, rows[2]));
                    replay.Status(raw + "!");
                    replay.Status(raw, component: 42);
                    CollectionAssert.AreEqual(new[] { expected },
                        voice.Captions, hash);
                    CollectionAssert.AreEqual(new[] { expected, raw, raw + "!", raw },
                        voice.Accepted, hash);
                }

                foreach (var (type, version, hash) in new[]
                {
                    (MAV_TYPE.QUADROTOR, 0x040703ffu, "4197cedf"),
                    (MAV_TYPE.FIXED_WING, 0x040800ffu, "a74db4b1"),
                    (MAV_TYPE.FIXED_WING, 0x040704ffu, "87818d91"),
                    (MAV_TYPE.FIXED_WING, 0x04080000u, "fe7540b5")
                })
                using (var replay = new Replay())
                {
                    voice.Accepted.Clear();
                    replay.Prove(type, version, hash);
                    replay.Status(raw);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.IsNull(replay.Receiver.MessagesDisplaySuffix(rows, rows[0]));
                    CollectionAssert.AreEqual(new[] { raw }, voice.Accepted, hash);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void RecordedCopterWarningsPreserveBothOccurrencesAndRejectUnprovenVariants()
        {
            const string reset = "EKF3 IMU0 forced reset";
            const string disabled = "Warning: Arming Checks Disabled";
            WithSpeech(_ =>
            {
                var voice = new CaptionSpeaker();
                MAVLinkInterface.Speech = voice;
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "c10adf90");
                    replay.Status(reset);
                    replay.Status(disabled);
                    replay.Status(disabled);
                    replay.Status("EKF3 IMU1 forced reset");
                    replay.Status("EKF3 IMU2 forced reset");
                    replay.Status("EKF3 IMU3 forced reset");
                    replay.Status("EKF3 IMU00 forced reset");
                    replay.Status("EKF3 IMU256 forced reset");
                    replay.Status(reset, MAV_SEVERITY.CRITICAL);
                    replay.Status(disabled, component: 42);
                    replay.Status(disabled + "!");
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    replay.Status(reset);
                    CollectionAssert.AreEqual(new[] { "EKF3，0 号惯性测量单元已强制重置。",
                        "警告，解锁检查已禁用。", "警告，解锁检查已禁用。",
                        "EKF3，1 号惯性测量单元已强制重置。", "EKF3，2 号惯性测量单元已强制重置。",
                        "EKF3 IMU3 forced reset", "EKF3 IMU00 forced reset", "EKF3 IMU256 forced reset", reset, disabled, disabled + "!", reset },
                        voice.Accepted);
                    CollectionAssert.AreEqual(new[] { "EKF3 IMU0 已强制重置", "警告：解锁检查已禁用",
                        "警告：解锁检查已禁用", "EKF3 IMU1 已强制重置", "EKF3 IMU2 已强制重置" }, voice.Captions);
                }
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                foreach (var (type, version, hash) in new[]
                {
                    (MAV_TYPE.FIXED_WING, 0x040603ffu, "c10adf90"),
                    (MAV_TYPE.QUADROTOR, 0x04060380u, "c10adf90"),
                    (MAV_TYPE.QUADROTOR, 0x040603ffu, "c10adf91")
                })
                using (var replay = new Replay())
                {
                    voice.Accepted.Clear();
                    replay.Prove(type, version, hash);
                    replay.Status(reset);
                    replay.Status(disabled);
                    CollectionAssert.AreEqual(new[] { reset, disabled }, voice.Accepted);
                }
            });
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

            internal void Prove(MAV_TYPE vehicle, uint version, string hash, byte system = 1) =>
                ProveVersion(vehicle, version, MAV_AUTOPILOT.ARDUPILOTMEGA, Encoding.ASCII.GetBytes(hash), system);

            internal void Heartbeat(MAV_TYPE vehicle, MAV_AUTOPILOT autopilot, byte system = 1)
            {
                Feed(MAVLINK_MSG_ID.HEARTBEAT, new mavlink_heartbeat_t
                {
                    autopilot = (byte)autopilot,
                    type = (byte)vehicle,
                    mavlink_version = 3,
                }, system);
            }

            internal void ProveVersion(MAV_TYPE vehicle, uint version, MAV_AUTOPILOT autopilot, byte[] hash, byte system = 1)
            {
                Heartbeat(vehicle, autopilot, system);
                Feed(MAVLINK_MSG_ID.AUTOPILOT_VERSION, new mavlink_autopilot_version_t
                {
                    flight_sw_version = version,
                    flight_custom_version = hash,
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
        public void LoggerOperationsAndSoftwareNamesRequireTheExactDisplayRule()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    foreach (var operation in new[] { "write", "close", "disk_space_avail", "fsync" })
                    {
                        replay.Status($"AP_Logger: stuck thread ({operation})", MAV_SEVERITY.CRITICAL);
                        Assert.AreEqual($"AP_Logger：I/O 线程卡住（{operation}）", speaker.Accepted[speaker.Accepted.Count - 1]);
                    }
                    replay.Status("AP_Logger: stuck thread (unlink)", MAV_SEVERITY.CRITICAL);
                    replay.Status("AP_Logger: stuck thread (write)", MAV_SEVERITY.WARNING);
                    replay.Status("AP_Logger: stuck thread (write)", MAV_SEVERITY.CRITICAL, component: 42);
                    CollectionAssert.AreEqual(new[]
                    {
                        "AP_Logger: stuck thread (unlink)", "AP_Logger: stuck thread (write)", "AP_Logger: stuck thread (write)",
                    }, speaker.Accepted.GetRange(4, 3));
                    Assert.AreEqual(7, speaker.Accepted.Count);
                }
                speaker.Accepted.Clear();
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.SUBMARINE, 0x040702ffu, "fb773567");
                    Settings.Instance["severity"] = "7";
                    replay.Status("Lua: Running /APM/scripts/test.lua", MAV_SEVERITY.DEBUG);
                    replay.Status("Lua: Running /APM/scripts/../test.lua", MAV_SEVERITY.DEBUG);
                    replay.Status("Lua: Running @ROMFS/scripts/test.lua", MAV_SEVERITY.DEBUG);
                    CollectionAssert.AreEqual(new[]
                    {
                        "Lua：正在运行 /APM/scripts/test.lua", "Lua: Running /APM/scripts/../test.lua",
                        "Lua：正在运行 @ROMFS/scripts/test.lua",
                    }, speaker.Accepted);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void StartupSpeechKeepsItsOwnFrameNameAndVehicle()
        {
            const string frame = "QuadPlane initialised, Frame: QUAD/X";
            WithSpeech(speaker =>
            {
                Settings.Instance["severity"] = "6";
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040703ffu, CopterHash);
                    replay.Status(frame, MAV_SEVERITY.INFO);
                    replay.Status(frame + "_other", MAV_SEVERITY.INFO);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(frame, MAV_SEVERITY.INFO);
                }
                CollectionAssert.AreEqual(new[] { "QuadPlane 已初始化，机架：四旋翼/X", frame + "_other", frame },
                    speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SoftwareDiagnosticsKeepBuildLevelAndCompleteBody()
        {
            const string error = "Scripting: failed to start";
            const string directory = "Failed to create log directory logs : No space left on device";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040702ffu, "fb773567");
                    replay.Status(error, MAV_SEVERITY.ERROR);
                    replay.Status("Lua: Unable to allocate a heap", MAV_SEVERITY.CRITICAL);
                    replay.Status(directory.Substring(0, 50), id: 31);
                    CollectionAssert.AreEqual(new[] { "脚本：启动失败", "Lua：无法分配堆内存" }, speaker.Accepted);
                    replay.Status(directory.Substring(50), id: 31, chunkSequence: 1);
                    Assert.AreEqual("无法创建日志目录 logs：设备空间不足", speaker.Accepted[2]);
                    Assert.AreEqual(directory, replay.Receiver.MAV.cs.messages[2].message);
                    replay.Status(error);
                    replay.Status(error + "!", MAV_SEVERITY.ERROR);
                    replay.Status(error, MAV_SEVERITY.ERROR, component: 2);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040702ffu, "fb773568");
                    replay.Status(error, MAV_SEVERITY.ERROR);
                }
                CollectionAssert.AreEqual(new[] { error, error + "!", error, error }, speaker.Accepted.GetRange(3, 4));
                Assert.AreEqual(7, speaker.Accepted.Count);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void DiagnosticNoticeInfoAndDebugRequireTheirOwnThreshold()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    foreach (var threshold in new[] { 4, 5, 6, 7 })
                    {
                        speaker.Accepted.Clear();
                        Settings.Instance["severity"] = threshold.ToString(CultureInfo.InvariantCulture);
                        replay.Status("Saved crash_dump.bin", MAV_SEVERITY.NOTICE);
                        replay.Status("FlowCal: Started", MAV_SEVERITY.INFO);
                        replay.Status("Lua: No scripts to run", MAV_SEVERITY.DEBUG);
                        var expected = new[] { "已保存 crash_dump.bin", "光流校准：已开始", "Lua：没有可运行的脚本" };
                        CollectionAssert.AreEqual(new List<string>(expected).GetRange(0, threshold - 4),
                            speaker.Accepted);
                    }
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void HudExpiryAllowsTheSameWarningToBeReadWhenImmediateSpeechWasBusy()
        {
            const string raw = "Synthetic sensor warning";
            WithSpeech(speaker =>
            {
                var hudPoll = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var hudTime = typeof(CurrentState).GetField("_messageHighTime",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    var state = replay.Receiver.MAV.cs;
                    string Poll(string priorText) => (string)hudPoll.Invoke(state, new object[] { speaker, priorText });
                    replay.Status(raw);
                    var previous = Poll("");
                    Assert.AreEqual(raw, previous);
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted.ToArray());

                    hudTime.SetValue(state, DateTime.Now.AddSeconds(-11));
                    Assert.AreEqual("", state.messageHigh);
                    previous = Poll(previous);
                    Assert.AreEqual("", previous);
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted.ToArray());

                    replay.Status("PreArm: Synthetic sensor warning");
                    Assert.AreEqual("", Poll(previous));
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted.ToArray());

                    speaker.IsReady = false;
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { raw }, speaker.Accepted.ToArray());
                    speaker.IsReady = true;
                    Assert.AreEqual(raw, Poll(previous));
                    Assert.AreEqual(raw, Poll(raw));
                    CollectionAssert.AreEqual(new[] { raw, raw }, speaker.Accepted.ToArray());
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReplaySeekKeepsSpeechInTheCurrentLogSegment()
        {
            const string diagnostic = "RangeFinder: Temperature alert";
            const string translated = "测距仪：温度告警";
            var oldHead = new string('X', 50);
            const string laterSuffix = "unrelated sensor diagnostic";

            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(diagnostic);
                    replay.Status(oldHead, id: 70);
                    CollectionAssert.AreEqual(new[] { translated }, speaker.Accepted.ToArray());

                    replay.Receiver.SeekLogPlayback(0);
                    replay.Status(laterSuffix, id: 70, chunkSequence: 1);
                    replay.Status(diagnostic);
                    CollectionAssert.AreEqual(new[] { translated, diagnostic }, speaker.Accepted.ToArray());

                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(diagnostic);
                    Assert.AreEqual(translated, speaker.Accepted[speaker.Accepted.Count - 1]);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReplayExpiredTailKeepsGapWithoutImmediateOrHudSpeech()
        {
            const string diagnostic = "RangeFinder: Temperature alert";
            const string tail = "unrelated sensor diagnostic";
            var head = new string('X', 50);
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(head, id: 70);
                    replay.Receiver.SeekLogPlayback(0);
                    replay.Status(tail, id: 70, chunkSequence: 1);
                    replay.Status(diagnostic);
                    CollectionAssert.AreEqual(new[] { diagnostic }, speaker.Accepted.ToArray());

                    // Age only the pending fragment. The next heartbeat drives normal expiry.
                    const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                    var context = typeof(MAVLinkInterface).GetField("playbackStatusTextDisplay", fields)
                        .GetValue(replay.Receiver);
                    var assembler = context.GetType().GetField("Assembler", fields).GetValue(context);
                    var pending = (System.Collections.IDictionary)assembler.GetType().GetField("pending", fields)
                        .GetValue(assembler);
                    void ExpireOnHeartbeat()
                    {
                        Assert.AreEqual(1, pending.Count);
                        foreach (var item in pending.Values)
                            item.GetType().GetField("LastChunk", fields).SetValue(item, DateTime.MinValue);
                        replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                        Assert.AreEqual(0, pending.Count);
                    }

                    ExpireOnHeartbeat();
                    var state = replay.Receiver.MAV.cs;
                    var row = state.messages[state.messages.Count - 1];
                    Assert.AreEqual(" ... " + tail, row.message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, row.severity);
                    Assert.IsTrue(state.messageHigh.EndsWith(tail, StringComparison.Ordinal));
                    CollectionAssert.AreEqual(new[] { diagnostic }, speaker.Accepted.ToArray());
                    var poll = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged", fields);
                    poll.Invoke(state, new object[] { speaker, "" });
                    CollectionAssert.AreEqual(new[] { diagnostic }, speaker.Accepted.ToArray());

                    replay.Status(diagnostic);
                    replay.Status(head, id: 71);
                    ExpireOnHeartbeat();
                    replay.Status(tail, id: 72, chunkSequence: 1);
                    replay.Status(head, id: 72);
                    CollectionAssert.AreEqual(new[] { diagnostic, "测距仪：温度告警", head, head + tail },
                        speaker.Accepted.ToArray());
                }
            });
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
        public void PlaneRcSpeechReusesThePinnedDisplaySourceAndCompleteFrames()
        {
            const string shortRaw = "RC Short Failsafe: switched to FBWA";
            const string longRaw = "RC Long Failsafe On: switched to Loiter to QLand";
            const string unknown = "RC Short Failsafe: switched to Manual";
            const string shortChinese = "遥控短时失联保护：已切换至 FBWA";
            const string longChinese = "遥控长时失联保护已触发：已切换至 Loiter to QLand";
            WithSpeech(speaker =>
            {
                foreach (var (version, hash) in new[] { (0x040702ffu, "fb773567"), (0x040703ffu, CopterHash) })
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, version, hash);
                    replay.Status(shortRaw);
                    var state = replay.Receiver.MAV.cs;
                    var row = state.messages[state.messages.Count - 1];
                    Assert.AreEqual(shortRaw, row.message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, row.severity);
                    Assert.AreEqual(shortChinese, replay.Receiver.MessagesDisplaySuffix(state.messages, row));

                    var speakHud = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.AreEqual(shortRaw, speakHud.Invoke(state, new object[] { speaker, "" }));
                    replay.Status(longRaw);
                    replay.Status(unknown);
                    replay.Status(shortRaw, MAV_SEVERITY.INFO);
                    replay.Status(shortRaw, component: 42);
                    replay.Status(shortRaw, id: 9);
                }
                CollectionAssert.AreEqual(new[]
                {
                    shortChinese, longChinese, unknown, shortRaw, shortRaw,
                    shortChinese, longChinese, unknown, shortRaw, shortRaw,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void RoverLinkClearSpeechUsesTheExistingInfoThreshold()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status("Radio Failsafe Cleared", MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status("Radio Failsafe Cleared", MAV_SEVERITY.INFO);
                    replay.Status("GCS Failsafe Cleared", MAV_SEVERITY.INFO);
                    replay.Status("GCS Failsafe Cleared", MAV_SEVERITY.WARNING);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "遥控失联保护已解除", "地面站失联保护已解除", "GCS Failsafe Cleared",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void StorageAndLoggingSpeechPreserveThePublishedLevelsAndRawText()
        {
            const string watchdog = "Forcing logging for watchdog reset";
            const string saved = "Saved crash_dump.bin";
            const string logger = "GPS 2: SBF is not currently logging";
            const string invalidLogger = "GPS 3: SBF is not currently logging";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040700ffu, "1511f271");
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    replay.Status(saved, MAV_SEVERITY.NOTICE);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "5";
                    replay.Status(saved, MAV_SEVERITY.NOTICE);
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    Assert.AreEqual(1, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    replay.Status(logger, MAV_SEVERITY.INFO);
                    replay.Status(invalidLogger, MAV_SEVERITY.INFO);

                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(logger, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.INFO, rows[rows.Count - 2].severity);
                    replay.Status("PreArm: No SD card", MAV_SEVERITY.CRITICAL);
                    replay.Status("Arm: No SD card", MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "已保存 crash_dump.bin",
                    "看门狗复位后强制开启日志记录",
                    "GPS 2：SBF 当前未记录日志",
                    invalidLogger,
                    "解锁：未检测到 SD 卡",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SbfInfoSpeechUsesOnlyPhysicalReceiverNumbers()
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040700ffu, "1511f271");
                    Settings.Instance["severity"] = "6";
                    var notices = new[]
                    {
                        ("SBF is not currently logging", "SBF 当前未记录日志"),
                        ("SBF disk is full", "SBF 存储盘已满"),
                        ("SBF disk is not mounted", "SBF 存储盘未挂载"),
                        ("Attempting to mount disk", "正在尝试挂载存储盘"),
                        ("SBF is not fully configured (1/2/3/4)", "SBF 配置未完成（1/2/3/4）"),
                        ("SBF error changed (0x00000001/0x00000002)", "SBF 错误状态已变化（0x00000001/0x00000002）"),
                    };
                    foreach (var (text, chinese) in notices)
                    foreach (var number in new[] { "1", "2", "3", "0", "01" })
                    {
                        var raw = $"GPS {number}: {text}";
                        speaker.Accepted.Clear();
                        replay.Status(raw, MAV_SEVERITY.INFO);
                        var expected = number == "1" || number == "2" ? $"GPS {number}：{chinese}" : raw;
                        CollectionAssert.AreEqual(new[] { expected }, speaker.Accepted, raw);
                    }
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void RangeAndProximitySpeechKeepsTheInfoThresholdAndNativeNumbers()
        {
            const string range = "Rangefinder engaged at 8.25m";
            const string lidar = "RPLidar A2M12 hw=5 fw=27.2";
            const string unknown = "RPLidar A9 hw=5 fw=27.2";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040701ffu, "dbe79216");
                    replay.Status(range, MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(range, MAV_SEVERITY.INFO);
                    replay.Status(range, MAV_SEVERITY.WARNING);
                }

                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status(lidar, MAV_SEVERITY.INFO);
                    replay.Status(unknown, MAV_SEVERITY.INFO);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(lidar, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.INFO, rows[rows.Count - 2].severity);
                }

                CollectionAssert.AreEqual(new[]
                {
                    "测距仪已介入，测距为 8.25m",
                    range,
                    "RPLidar A2M12：硬件版本 5，固件版本 27.2",
                    unknown,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void CameraDiagnosticsKeepTheOriginalNoticeInfoAndErrorLevels()
        {
            const string detected = "GoPro in Solo gimbal detected";
            const string photo = "GoPro Photo Trigger";
            const string unavailable = "GoPro Not Available";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(detected, MAV_SEVERITY.NOTICE);
                    replay.Status(photo, MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    replay.Status(unavailable, MAV_SEVERITY.ERROR);
                    Settings.Instance["severity"] = "5";
                    replay.Status(detected, MAV_SEVERITY.NOTICE);
                    replay.Status(photo, MAV_SEVERITY.INFO);
                    Assert.AreEqual(2, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(photo, MAV_SEVERITY.INFO);
                    replay.Status(unavailable, MAV_SEVERITY.WARNING);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(photo, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.INFO, rows[rows.Count - 2].severity);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "GoPro 不可用", "检测到 Solo 云台中的 GoPro", "GoPro 已触发拍照", unavailable,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SystemDiagnosticSpeechKeepsTheErrorFlagAndInfoThreshold()
        {
            const string internalError = "Arm: Internal errors 0x1 l:65535 mapfailure";
            const string mismatchedFlag = "Arm: Internal errors 0x1 l:7 flow_of_ctrl";
            const string multipleFlags = "Arm: Internal errors 0x21 l:7 mapfailure,panic";
            const string ioFault = "Arm: IOMCU is unhealthy";
            const string ioBanner = "IOMCU: 410 2003 411fc231";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040701ffu, "dbe79216");
                    replay.Status(internalError, MAV_SEVERITY.CRITICAL);
                    replay.Status(mismatchedFlag, MAV_SEVERITY.CRITICAL);
                    replay.Status(multipleFlags, MAV_SEVERITY.CRITICAL);
                    replay.Status(ioFault, MAV_SEVERITY.CRITICAL);
                    replay.Status(ioBanner, MAV_SEVERITY.INFO);
                    Assert.AreEqual(4, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(ioBanner, MAV_SEVERITY.INFO);
                    replay.Status(ioBanner, MAV_SEVERITY.WARNING);
                    replay.Status("PreArm: IOMCU is unhealthy", MAV_SEVERITY.CRITICAL);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(internalError, rows[0].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[0].severity);
                    Assert.AreEqual(ioBanner, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, rows[rows.Count - 2].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040701ffu, "dbe79217");
                    replay.Status(ioFault, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：内部错误（0x1，第 65535 行）：日志映射失败", mismatchedFlag, multipleFlags,
                    "解锁：I/O 微控制器状态异常", "IOMCU：设备 ID 410，修订号 2003，CPU ID 411fc231",
                    ioBanner, ioFault,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void FenceSpeechPreservesNativeNoticeInfoAndCompleteBodies()
        {
            const string approach = "Max Alt, Circle, Polygon and Min Alt fences in 125.5m";
            const string minimum = "Min Alt fence enabled (auto enable)";
            const string wrongDistance = "Circle and Polygon fences in -12.5m";
            const string debugOnly = "Circle fence active";
            const string mismatchedCount = "Incorrect item count";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(minimum, MAV_SEVERITY.NOTICE);
                    replay.Status(mismatchedCount, MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "5";
                    replay.Status(approach.Substring(0, 50), MAV_SEVERITY.NOTICE, id: 2);
                    Assert.AreEqual(0, speaker.Accepted.Count);
                    replay.Status(approach.Substring(50), MAV_SEVERITY.NOTICE, id: 2, chunkSequence: 1);
                    replay.Status(minimum, MAV_SEVERITY.NOTICE);
                    replay.Status(wrongDistance, MAV_SEVERITY.NOTICE);
                    replay.Status(debugOnly, MAV_SEVERITY.NOTICE);
                    replay.Status(mismatchedCount, MAV_SEVERITY.INFO);
                    Assert.AreEqual(4, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(mismatchedCount, MAV_SEVERITY.INFO);
                    replay.Status(minimum, MAV_SEVERITY.WARNING);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(approach, rows[2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.NOTICE, rows[2].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040500ffu, "53ad2c2a");
                    replay.Status("Fence Breached", MAV_SEVERITY.NOTICE);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "最高高度、圆形、多边形、最低高度围栏：距离边界 125.5 m",
                    "最低高度围栏已自动启用", wrongDistance, debugOnly,
                    "围栏项数量不符", minimum, "已越过围栏",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void PlanePreflightSpeechPreservesModeWordingAndInhibitsPreArmText()
        {
            const string oldMode = "Arm: FLY_BY_WIRE_A not Q mode";
            const string currentMode = "Arm: FBWA not Q mode";
            const string autoMission = "Arm: AUTO missing takeoff waypoint";
            const string motorValue = "Arm: Motors: Q_M_SPIN_MIN too high 0.35 > 0.3";
            const string copterParameter = "Arm: Motors: MOT_SPIN_MIN too high 0.35 > 0.3";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040400ffu, "710b94a8");
                    replay.Status(oldMode, MAV_SEVERITY.CRITICAL);
                    replay.Status(autoMission, MAV_SEVERITY.CRITICAL);
                    replay.Status(currentMode, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(currentMode, MAV_SEVERITY.CRITICAL);
                    replay.Status(oldMode, MAV_SEVERITY.CRITICAL);
                    replay.Status(motorValue, MAV_SEVERITY.CRITICAL);
                    replay.Status(copterParameter, MAV_SEVERITY.CRITICAL);
                    replay.Status(motorValue, MAV_SEVERITY.WARNING);
                    replay.Status("PreArm: FBWA not Q mode", MAV_SEVERITY.CRITICAL);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(motorValue, rows[2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[2].severity);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：FLY_BY_WIRE_A：当前并非 Q 模式", "解锁：AUTO：缺少起飞航点", currentMode,
                    "解锁：FBWA：当前并非 Q 模式", oldMode, "解锁：电机：Q_M_SPIN_MIN 0.35 过高（> 0.3）",
                    copterParameter, motorValue,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void CopterPreflightSpeechKeepsNativeModeAndMotorScopes()
        {
            const string collective = "Arm: Collective too high";
            const string allowedMode = "Arm: ACRO mode not armable";
            const string brake = "Arm: BRAKE mode not armable";
            const string motor13 = "Arm: Motors: no SERVOx_FUNCTION set to Motor13";
            const string motor32 = "Arm: Motors: no SERVOx_FUNCTION set to Motor32";
            const string motor33 = "Arm: Motors: no SERVOx_FUNCTION set to Motor33";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040400ffu, "502702df");
                    replay.Status(brake, MAV_SEVERITY.CRITICAL);
                    replay.Status(allowedMode, MAV_SEVERITY.CRITICAL);
                    replay.Status(motor13, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.HEXAROTOR, 0x040703ffu, CopterHash);
                    replay.Status(collective, MAV_SEVERITY.CRITICAL);
                    replay.Status(motor13, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.HELICOPTER, 0x040703ffu, CopterHash);
                    replay.Status(collective, MAV_SEVERITY.CRITICAL);
                    replay.Status(motor13, MAV_SEVERITY.CRITICAL);
                    replay.Status("PreArm: Collective too high", MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.VTOL_TAILSITTER_QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(motor13, MAV_SEVERITY.CRITICAL);
                    replay.Status(motor32, MAV_SEVERITY.CRITICAL);
                    replay.Status(motor33, MAV_SEVERITY.CRITICAL);
                    Assert.AreEqual(motor32, replay.Receiver.MAV.cs.messages[1].message);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：BRAKE 模式不允许解锁", allowedMode, motor13,
                    collective, "解锁：电机：未将任何 SERVOx_FUNCTION 设为 Motor13",
                    "解锁：总距过高", motor13,
                    "解锁：电机：未将任何 SERVOx_FUNCTION 设为 Motor13",
                    "解锁：电机：未将任何 SERVOx_FUNCTION 设为 Motor32", motor33,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void RoverDiagnosticSpeechPreservesFirmwareModeNamesAndSeverity()
        {
            const string crash = "Crash: Going to HOLD";
            const string waypoint = "Reached waypoint #8. Loiter for 12 seconds";
            const string current = "Mode change to Circle denied, GCS entry disabled (FLTMODE_GCSBLOCK)";
            const string older = "Mode change to CIRC denied, GCS entry disabled (FLTMODE_GCSBLOCK)";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status(crash, MAV_SEVERITY.EMERGENCY);
                    replay.Status(waypoint, MAV_SEVERITY.INFO);
                    Assert.AreEqual(1, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "5";
                    replay.Status(current.Substring(0, 50), MAV_SEVERITY.NOTICE, id: 5);
                    Assert.AreEqual(1, speaker.Accepted.Count);
                    replay.Status(current.Substring(50), MAV_SEVERITY.NOTICE, id: 5, chunkSequence: 1);
                    replay.Status(older.Substring(0, 50), MAV_SEVERITY.NOTICE, id: 6);
                    replay.Status(older.Substring(50), MAV_SEVERITY.NOTICE, id: 6, chunkSequence: 1);
                    replay.Status(waypoint, MAV_SEVERITY.INFO);
                    Assert.AreEqual(3, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(waypoint, MAV_SEVERITY.INFO);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(waypoint, rows[rows.Count - 1].message);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040600ffu, "9cc2b9d5");
                    replay.Status(older.Substring(0, 50), MAV_SEVERITY.NOTICE, id: 5);
                    replay.Status(older.Substring(50), MAV_SEVERITY.NOTICE, id: 5, chunkSequence: 1);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "已触发碰撞保护：正在切换至 HOLD", "拒绝通过地面站切换为绕圈模式（FLTMODE_GCSBLOCK）",
                    older, "已到达航点 #8，将在此驻留 12 秒",
                    "拒绝通过地面站切换为绕圈模式（FLTMODE_GCSBLOCK）",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SubDiagnosticSpeechPreservesArchiveScopeAndInfoThreshold()
        {
            const string missingBackup = "Backup location parameters are missing or zero";
            const string usingBackup = "Using backup location";
            const string frame = "Frame: VECTORED_6DOF";
            const string unknownFrame = "Frame: VECTOR_6DOF";
            const string badThrottleType = "bad throttle type 2.25";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.SUBMARINE, 0x040502ffu, "a7dbabce");
                    replay.Status(missingBackup, MAV_SEVERITY.WARNING);
                    replay.Status(usingBackup, MAV_SEVERITY.INFO);
                    replay.Status(frame, MAV_SEVERITY.INFO);
                    Assert.AreEqual(1, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(usingBackup, MAV_SEVERITY.INFO);
                    replay.Status(frame, MAV_SEVERITY.INFO);
                    replay.Status(unknownFrame, MAV_SEVERITY.INFO);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(frame, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.INFO, rows[rows.Count - 2].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.SUBMARINE, 0x040703ffu, CopterHash);
                    replay.Status(missingBackup, MAV_SEVERITY.WARNING);
                    replay.Status(badThrottleType, MAV_SEVERITY.WARNING);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "备用位置参数缺失或为零", "正在使用备用位置", "机架：矢量六自由度", unknownFrame,
                    missingBackup, "油门类型 2.25 无效",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void HardwarePreflightSpeechKeepsTheVerifiedChannelAndInfoThreshold()
        {
            const string servo = "Arm: SERVO12_MIN is greater than SERVO12_TRIM";
            const string wrongPair = "Arm: SERVO12_MIN is greater than SERVO13_TRIM";
            const string generator = "Arm: Generator: No backend driver";
            const string pressure = "Pressure alt delta=-12.125000";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status(servo, MAV_SEVERITY.CRITICAL);
                    replay.Status(wrongPair, MAV_SEVERITY.CRITICAL);
                    replay.Status(generator, MAV_SEVERITY.CRITICAL);
                    replay.Status(generator, MAV_SEVERITY.WARNING);
                    replay.Status("PreArm: Generator: No backend driver", MAV_SEVERITY.CRITICAL);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(servo, rows[0].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[0].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.ANTENNA_TRACKER, 0x040507ffu, "a6c06e8b");
                    replay.Status(pressure, MAV_SEVERITY.INFO);
                    Assert.AreEqual(4, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(pressure, MAV_SEVERITY.INFO);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：SERVO12_MIN 大于 SERVO12_TRIM", wrongPair,
                    "解锁：发电机：缺少后端驱动", generator, "气压高度差：-12.125000",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SharedFenceDiagnosticSpeechKeepsFirmwareScopeAndProximityBounds()
        {
            const string breach = "Arm: Vehicle breaching Circle fence";
            const string boundary = "Arm: FENCE_ALT_MAX < FENCE_ALT_MIN";
            const string knownSensor = "Arm: PRX5: Not Connected";
            const string unknownSensor = "Arm: PRX6: Not Connected";
            const string trackerCheck = "Arm: Check fence";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(knownSensor, MAV_SEVERITY.CRITICAL);
                    replay.Status(unknownSensor, MAV_SEVERITY.CRITICAL);
                    replay.Status(boundary, MAV_SEVERITY.CRITICAL);
                    replay.Status("PreArm: FENCE_ALT_MAX < FENCE_ALT_MIN", MAV_SEVERITY.CRITICAL);
                    replay.Status(breach, MAV_SEVERITY.CRITICAL);
                    replay.Status(breach, MAV_SEVERITY.WARNING);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(breach, rows[rows.Count - 2].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[rows.Count - 2].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040507ffu, "0358a9c2");
                    replay.Status(breach, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.ANTENNA_TRACKER, 0x040507ffu, "a6c06e8b");
                    replay.Status(trackerCheck, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：PRX5：未连接", unknownSensor, "解锁：FENCE_ALT_MAX 小于 FENCE_ALT_MIN",
                    "解锁：载具正在违反圆形围栏", breach, breach, trackerCheck,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void GcsDiagnosticSpeechPreservesProtocolValuesAndOptionalLevels()
        {
            const string transfer = "Need mavlink2 for item transfer";
            const string refused = "Param write denied (EK3_ENABLE)";
            const string unverified = "Param write denied (arbitrary value)";
            const string latency = "High Latency enabled";
            const string coordinateFrame = "Unknown mavlink coordinate frame 19";
            const string deprecated = "Received message (MOUNT_CONTROL) is deprecated";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status(transfer, MAV_SEVERITY.WARNING);
                    replay.Status(refused, MAV_SEVERITY.WARNING);
                    replay.Status(unverified, MAV_SEVERITY.WARNING);
                    replay.Status(latency, MAV_SEVERITY.NOTICE);
                    Assert.AreEqual(3, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "5";
                    replay.Status(latency, MAV_SEVERITY.NOTICE);
                    replay.Status(coordinateFrame, MAV_SEVERITY.INFO);
                    Assert.AreEqual(4, speaker.Accepted.Count);
                    Settings.Instance["severity"] = "6";
                    replay.Status(coordinateFrame, MAV_SEVERITY.INFO);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(coordinateFrame, rows[rows.Count - 1].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.INFO, rows[rows.Count - 1].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040400ffu, "502702df");
                    replay.Status(deprecated, MAV_SEVERITY.WARNING);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "传输任务项需要 MAVLink 2", "参数 EK3_ENABLE 的写入请求被拒绝", unverified,
                    "高延迟链路已启用", "未知的 MAVLink 坐标系 19", "收到的消息（MOUNT_CONTROL）已弃用",
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void CommonReadinessSpeechPreservesNumbersAndFixedFailureReasons()
        {
            const string battery = "Arm: Battery 9 unhealthy";
            const string unknownBattery = "Arm: Battery 10 unhealthy";
            const string frequency = "Arm: Main loop slow (25Hz < 100Hz)";
            const string mission = "Arm: Missing mission item: vtol land";
            const string unknownMission = "Arm: Missing mission item: custom";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, 0x040703ffu, CopterHash);
                    replay.Status(battery, MAV_SEVERITY.CRITICAL);
                    replay.Status(unknownBattery, MAV_SEVERITY.CRITICAL);
                    replay.Status("PreArm: Battery 9 unhealthy", MAV_SEVERITY.CRITICAL);
                    replay.Status(frequency, MAV_SEVERITY.CRITICAL);
                    replay.Status(frequency, MAV_SEVERITY.WARNING);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(frequency, rows[3].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.CRITICAL, rows[3].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040703ffu, CopterHash);
                    replay.Status(mission, MAV_SEVERITY.CRITICAL);
                    replay.Status(unknownMission, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "解锁：电池 9：工作异常", unknownBattery, "解锁：主循环频率过低（25Hz < 100Hz）",
                    frequency, "解锁：缺少任务项：VTOL 着陆", unknownMission,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void NativeArduPilotWarningSpeechKeepsOriginalLevelAndVehicleScope()
        {
            const string battery = "Battery Failsafe - Continuing Landing";
            const string governor = "Governor Fault: Rotor Overspeed";
            const string inverted = "Inverted flight not available in Acro mode";
            const string targetLost = "PrecLand: Target Lost";
            const string shortFailsafe = "RC Short Failsafe: switched to QHover";
            const string earlyEkf = "EKF Failsafe: changed to LAND Mode";
            const string skyViper = "Tmode: trim 1 2 3 4";
            const string adsb = "ADSB Sagetech MXS: System Failure";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(battery, MAV_SEVERITY.WARNING);
                    replay.Status(battery, MAV_SEVERITY.INFO);
                    replay.Status(governor, MAV_SEVERITY.WARNING);
                    replay.Status(inverted, MAV_SEVERITY.WARNING);
                    replay.Status(targetLost, MAV_SEVERITY.CRITICAL);
                    replay.Status(skyViper, MAV_SEVERITY.ERROR);
                    replay.Status("Tmode: trim 1 2 3", MAV_SEVERITY.ERROR);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(battery, rows[0].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.WARNING, rows[0].severity);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.HELICOPTER, 0x040703ffu, CopterHash);
                    replay.Status(inverted, MAV_SEVERITY.WARNING);
                    replay.Status(governor, MAV_SEVERITY.WARNING);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(earlyEkf, MAV_SEVERITY.CRITICAL);
                    replay.Status(skyViper, MAV_SEVERITY.ERROR);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040701ffu, "dbe79216");
                    replay.Status(shortFailsafe, MAV_SEVERITY.WARNING);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040703ffu, CopterHash);
                    replay.Status(adsb, MAV_SEVERITY.WARNING);
                    replay.Status(adsb, MAV_SEVERITY.ERROR);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "电池失效保护：继续降落", governor, inverted, "精确着陆：目标丢失",
                    "Tmode：微调值 1 2 3 4", "Tmode: trim 1 2 3", "特技模式不支持倒飞",
                    "调速器故障：旋翼转速过高", "EKF 失效保护：已切换为着陆模式", skyViper,
                    shortFailsafe, "ADSB Sagetech MXS：系统故障", adsb,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void SkyViperArchived463SpeechUsesTheCompiledBetaIdentity()
        {
            const string trim = "Tmode: trim 1 2 3 4";
            const string trimChinese = "Tmode：微调值 1 2 3 4";
            const string shortTrim = "Tmode: trim 1 2 3";
            var cases = new (string Raw, string Chinese)[]
            {
                ("Tmode: 7 FAILED", "Tmode：操作 7 失败"),
                ("Tmode: ACRO is disabled", "Tmode：ACRO 已禁用"),
                ("Tmode: ALT_HOLD arm failed", "Tmode：ALT_HOLD 解锁失败"),
                ("Tmode: Force disarm", "Tmode：强制上锁"),
                ("Tmode: GPS armed motors", "Tmode：已带 GPS 解锁电机"),
                ("Tmode: GPS arming failed", "Tmode：带 GPS 解锁失败"),
                ("Tmode: LANDING", "Tmode：正在着陆"),
                ("Tmode: THROW is disabled", "Tmode：THROW 已禁用"),
                ("Tmode: non-GPS armed motors", "Tmode：已在未使用 GPS 的情况下解锁电机"),
                ("Tmode: non-GPS arming failed", "Tmode：不使用 GPS 的解锁失败"),
                ("Tmode: sticks not centered", "Tmode：摇杆未回中"),
                ("Tmode: thr mid -123", "Tmode：油门中位 -123"),
                (trim, trimChinese),
            };
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x04060380u, "3fc7011a");
                    foreach (var notice in cases)
                        replay.Status(notice.Raw, MAV_SEVERITY.ERROR);
                    var rows = replay.Receiver.MAV.cs.messages;
                    Assert.AreEqual(trim, rows[rows.Count - 1].message);
                    Assert.AreEqual((byte)MAV_SEVERITY.ERROR, rows[rows.Count - 1].severity);
                    CollectionAssert.AreEqual(Array.ConvertAll(cases, notice => notice.Chinese), speaker.Accepted);

                    replay.Status(shortTrim, MAV_SEVERITY.ERROR);
                    replay.Status(trim, MAV_SEVERITY.WARNING);
                    replay.Status(trim, MAV_SEVERITY.INFO);
                }

                foreach (var (vehicle, version, hash) in new[]
                {
                    (MAV_TYPE.QUADROTOR, 0x040603ffu, "3fc7011a"),
                    (MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78"),
                    (MAV_TYPE.HELICOPTER, 0x04060380u, "3fc7011a"),
                })
                    using (var replay = new Replay())
                    {
                        replay.Prove(vehicle, version, hash);
                        replay.Status(trim, MAV_SEVERITY.ERROR);
                    }

                Assert.AreEqual(cases.Length + 5, speaker.Accepted.Count);
                Assert.AreEqual(shortTrim, speaker.Accepted[cases.Length]);
                for (var i = cases.Length + 1; i < speaker.Accepted.Count; i++)
                    Assert.AreEqual(trim, speaker.Accepted[i]);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void NativeArduPilotWarningSpeechRequiresTheProvenDevelopmentIdentity()
        {
            const string landing = "Unable to start landing sequence";
            const string abort = "Unable to start find a landing abort sequence";
            const string frameCheck = "Motor Test: Check frame class and type";
            const string flip = "Inverted flight not available in Flip mode";
            const string autorotate = "Inverted flight not available in Autorotate mode";
            const string throwMode = "Inverted flight not available in Throw mode";
            WithSpeech(speaker =>
            {
                foreach (var hash in new[] { "fe7540b4", "373b86e8" })
                {
                    using (var replay = new Replay())
                    {
                        replay.Prove(MAV_TYPE.FIXED_WING, 0x04080000u, hash);
                        replay.Status(landing, MAV_SEVERITY.WARNING);
                        replay.Status(abort, MAV_SEVERITY.WARNING);
                        replay.Status(frameCheck, MAV_SEVERITY.CRITICAL);
                    }
                    using (var replay = new Replay())
                    {
                        replay.Prove(MAV_TYPE.QUADROTOR, 0x04080000u, hash);
                        replay.Status(landing, MAV_SEVERITY.WARNING);
                        replay.Status(abort, MAV_SEVERITY.WARNING);
                    }
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.FIXED_WING, 0x040800ffu, "fe7540b4");
                    replay.Status(landing, MAV_SEVERITY.WARNING);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.HELICOPTER, 0x040703ffu, "7881f752");
                    replay.Status(flip, MAV_SEVERITY.WARNING);
                    replay.Status(autorotate, MAV_SEVERITY.WARNING);
                    replay.Status(throwMode, MAV_SEVERITY.WARNING);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, "7881f752");
                    replay.Status(flip, MAV_SEVERITY.WARNING);
                }
                CollectionAssert.AreEqual(new[]
                {
                    "无法开始着陆序列", "无法找到可启动的中止着陆序列", "电机测试：请检查机架类别和类型",
                    "无法开始着陆序列", abort, "无法开始着陆序列", "无法找到可启动的中止着陆序列",
                    "电机测试：请检查机架类别和类型", "无法开始着陆序列", abort, landing,
                    "翻滚模式不支持倒飞", "自转降落模式不支持倒飞", throwMode, flip,
                }, speaker.Accepted);
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotEstimatorAndImuSpeechPreservesRawTextAndQueue()
        {
            var cases = new (string Raw, MAV_SEVERITY Severity, string Chinese)[]
            {
                ("NavEKF2: not enough memory available", MAV_SEVERITY.CRITICAL, "NavEKF2：可用内存不足"),
                ("NavEKF2: memory allocation failed", MAV_SEVERITY.CRITICAL, "NavEKF2：内存分配失败"),
                ("NavEKF2: lane switch 1", MAV_SEVERITY.CRITICAL, "NavEKF2：已切换至通道 1"),
                ("NavEKF2: core 1 setup failed", MAV_SEVERITY.WARNING, "NavEKF2：内核 1 初始化失败"),
                ("EKF2 refusing set origin", MAV_SEVERITY.WARNING, "EKF2 拒绝设置原点"),
                ("EKF3 refusing set origin", MAV_SEVERITY.WARNING, "EKF3 拒绝设置原点"),
                ("EKF2 IMU1 has stopped aiding", MAV_SEVERITY.WARNING, "EKF2 IMU1 已停止使用辅助观测"),
                ("EKF2 IMU1 forced reset", MAV_SEVERITY.WARNING, "EKF2 IMU1 已强制重置"),
                ("EKF2 IMU1 MAG2 ground mag anomaly, yaw re-aligned", MAV_SEVERITY.WARNING,
                    "EKF2 IMU1 MAG2 检测到地面磁场异常，偏航已重新对准"),
                ("EKF2 IMU1 emergency yaw reset", MAV_SEVERITY.WARNING, "EKF2 IMU1 已紧急重置偏航"),
                ("EKF2 IMU1 GSF: not enough memory", MAV_SEVERITY.CRITICAL, "EKF2 IMU1 GSF：内存不足"),
                ("EKF2 IMU1GSF: allocation failed", MAV_SEVERITY.CRITICAL, "EKF2 IMU1 GSF：分配失败"),
                ("Failed to allocate 65536 bytes for IMU batch sampling", MAV_SEVERITY.WARNING,
                    "无法为 IMU 批量采样分配 65536 字节"),
                ("Failed to register gyro id 123", MAV_SEVERITY.WARNING, "陀螺仪 ID 123 注册失败"),
                ("Failed to register accel id 456", MAV_SEVERITY.WARNING, "加速度计 ID 456 注册失败"),
                ("Failed to allocate window for INS", MAV_SEVERITY.WARNING, "无法为惯性导航系统分配采样窗口"),
                ("TCAL finished all IMUs", MAV_SEVERITY.WARNING, "TCAL：所有 IMU 的温度校准均已完成"),
                ("TCAL[1]: started calibration t=25.5C tmax=70.0C", MAV_SEVERITY.WARNING,
                    "温度校准[1]：已开始，当前温度=25.5C 最高温度=70.0C"),
                ("TCAL[1]: failed fit", MAV_SEVERITY.WARNING, "温度校准[1]：拟合失败"),
                ("TCAL[1]: completed calibration tmin=25.5 tmax=70.0", MAV_SEVERITY.WARNING,
                    "温度校准[1]：已完成，最低温度=25.5 最高温度=70.0"),
            };
            foreach (var alert in cases)
                VerifyEstimatorAndImuSpeech(alert.Raw, alert.Severity, alert.Chinese);
        }

        private static void VerifyEstimatorAndImuSpeech(string raw, MAV_SEVERITY severity, string chinese)
        {
            if (raw == "EKF3 refusing set origin")
                VerifyReviewedSpeech(0x040507ffu, "2a3dc4b7", raw, severity, chinese);
            else
                VerifyReviewedSpeech(0x040603ffu, "92b0cd78", raw, severity, chinese);
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotSensorDiagnosticsUseTheSourceLevelAndCompleteWireText()
        {
            VerifyReviewedSpeechGroup(0x040404ffu, "db53a28f",
                ("UAVCAN0-42: failed RTCMv3 parser allocation", MAV_SEVERITY.ERROR, "UAVCAN0-42：RTCMv3 解析器分配失败"),
                ("Incorrect Role set for UAVCAN GPS, 1 should be Base", MAV_SEVERITY.ERROR,
                    "UAVCAN GPS 的角色设置有误，1 应设为基站"));

            VerifyReviewedSpeechGroup(0x040603ffu, "92b0cd78",
                ("Compass cal object not initialised", MAV_SEVERITY.ERROR, "罗盘校准对象尚未初始化"),
                ("Compass cal requires GPS lock", MAV_SEVERITY.ERROR, "罗盘校准需要 GPS 定位"),
                ("Compass cal requires reboot after priority change", MAV_SEVERITY.ERROR, "罗盘优先级变更后，校准前需重启飞控"),
                ("CompassCalibrator: Cannot start compass thread.", MAV_SEVERITY.CRITICAL, "罗盘校准器无法启动罗盘线程"),
                ("Failed to Set Field Elevation: Armed", MAV_SEVERITY.ALERT, "地面高程设置失败：飞行器已解锁"),
                ("Mag: WMM table error", MAV_SEVERITY.ERROR, "磁场检查：WMM 表错误"),
                ("Mag: no position available", MAV_SEVERITY.ERROR, "磁场检查：无法获取位置"),
                ("MagCal: No location, fix_radius skipped", MAV_SEVERITY.WARNING, "磁场校准：没有位置，已跳过 fix_radius"),
                ("Mag(1) bad orientation: 2/3 1.2", MAV_SEVERITY.CRITICAL, "磁力计(1) 朝向异常：2/3 1.2"),
                ("Mag(1) internal bad orientation: 2 1.2", MAV_SEVERITY.CRITICAL, "内置磁力计(1) 朝向异常：2 1.2"),
                ("Mag: Compass #2 with DEVID 197637 replaced", MAV_SEVERITY.ALERT, "磁力计：已更换罗盘 #2（DEVID 197637）"),
                ("Mag: Compass #2 with DEVID 197637 removed", MAV_SEVERITY.ALERT, "磁力计：已移除罗盘 #2（DEVID 197637）"),
                ("Mag[1]: unhealthy\n", MAV_SEVERITY.ERROR, "磁力计[1]：状态异常"),
                ("Mag[1]: bad uncorrected field", MAV_SEVERITY.ERROR, "磁力计[1]：未校正的磁场数据异常"),
                ("Mag(1) bad radius 120 expected 320", MAV_SEVERITY.ERROR, "磁力计(1) 半径 120 异常，预期 320"),
                ("Same Node Id 42 set for multiple GPS", MAV_SEVERITY.ERROR, "多个 GPS 使用同一节点 ID 42"),
                ("u-blox 1: failed RTCMv3 parser allocation", MAV_SEVERITY.ERROR, "u-blox 1：RTCMv3 解析器分配失败"),
                ("DroneCAN0-42: failed RTCMv3 parser allocation", MAV_SEVERITY.ERROR,
                    "DroneCAN0-42：RTCMv3 解析器分配失败"),
                ("Incorrect Role set for DroneCAN GPS, 1 should be Base", MAV_SEVERITY.ERROR,
                    "DroneCAN GPS 的角色设置有误，1 应设为基站"),
                ("GSOF instance 1 has invalid COM port setting of 17", MAV_SEVERITY.ERROR,
                    "GSOF 实例 1 的 COM 端口设置 17 无效"),
                ("GSOF instance 1 has no port", MAV_SEVERITY.ERROR, "GSOF 实例 1 没有可用端口"),
                ("TFMini: FW ver 2.0.2 (need>=2.0.3)", MAV_SEVERITY.ERROR, "TFMini：当前固件版本 2.0.2（要求 ≥2.0.3）"),
                ("RangeFinder: Temperature alert", MAV_SEVERITY.WARNING, "测距仪：温度告警"),
                ("RangeFinder: Voltage alert", MAV_SEVERITY.WARNING, "测距仪：电压告警"),
                ("RangeFinder: IF signal saturation alert", MAV_SEVERITY.WARNING, "测距仪：中频信号饱和"),
                ("RangeFinder: Altitude reading overflow alert", MAV_SEVERITY.WARNING, "测距仪：高度读数溢出"),
                ("GPS 1: unable to configure band 0x0a", MAV_SEVERITY.WARNING, "GPS 1：无法配置频段 0x0a"));

            VerifyReviewedSpeechGroup(0x040703ffu, "d9c5097c",
                ("TFS20L: No response from sensor", MAV_SEVERITY.ERROR, "TFS20L：传感器无响应"),
                ("Mag[1]: unhealthy", MAV_SEVERITY.ERROR, "磁力计[1]：状态异常"),
                ("GPS 1: u-blox protocol too old for CFG-VALGET/VALSET", MAV_SEVERITY.WARNING,
                    "GPS 1：u-blox 协议版本过旧，无法使用 CFG-VALGET/VALSET"),
                ("GPS 1: CFG-VALDEL acknowledged, resetting module", MAV_SEVERITY.WARNING,
                    "GPS 1：CFG-VALDEL 已获确认，正在重置模块"),
                ("GPS 1: CFG-VALGET NACK for BBR, trying FLASH", MAV_SEVERITY.WARNING,
                    "GPS 1：BBR 的 CFG-VALGET 返回 NACK，正在尝试 FLASH"),
                ("GPS 1: CFG-VALGET NACK for FLASH, skipping reset check", MAV_SEVERITY.WARNING,
                    "GPS 1：FLASH 的 CFG-VALGET 返回 NACK，跳过重置检查"),
                ("GPS 1: VALSET NACK, falling back to single key setting", MAV_SEVERITY.WARNING,
                    "GPS 1：VALSET 返回 NACK，改为逐键设置"),
                ("GPS 1: Deleting all config and resetting", MAV_SEVERITY.WARNING, "GPS 1：正在删除全部配置并重置"),
                ("FlowCal: failed to start", MAV_SEVERITY.CRITICAL, "光流校准：启动失败"),
                ("VisOdom: reset", MAV_SEVERITY.WARNING, "视觉里程计：已重置"),
                ("GPS 1: Found unexpected valget key 0x0000000a reset required", MAV_SEVERITY.WARNING,
                    "GPS 1：发现非预期的 VALGET 键 0x0000000a，需要重置"),
                ("RangeFinder: MCU Temperature alert", MAV_SEVERITY.WARNING, "测距仪：MCU 温度告警"),
                ("RangeFinder: MCU Voltage alert", MAV_SEVERITY.WARNING, "测距仪：MCU 电压告警"),
                ("RangeFinder: IF Temperature alert", MAV_SEVERITY.WARNING, "测距仪：中频电路温度告警"),
                ("RangeFinder: IF Signal Saturation alert", MAV_SEVERITY.WARNING, "测距仪：中频信号饱和"),
                ("RangeFinder: Software alert", MAV_SEVERITY.WARNING, "测距仪：软件告警"),
                ("RangeFinder: Altitude Reading Overflow alert", MAV_SEVERITY.WARNING, "测距仪：高度读数溢出"),
                ("Configure PRX2_MIN and PRX2_MAX", MAV_SEVERITY.CRITICAL, "请配置 PRX2_MIN 和 PRX2_MAX"));
        }

        private static void VerifyReviewedSpeechGroup(uint version, string hash,
            params (string Raw, MAV_SEVERITY Severity, string Chinese)[] alerts)
        {
            foreach (var alert in alerts)
                VerifyReviewedSpeech(version, hash, alert.Raw, alert.Severity, alert.Chinese);
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotSensorDiagnosticsRetainUnverifiedFallbackAndTheSeverityThreshold()
        {
            const string mcuAlert = "RangeFinder: MCU Temperature alert";
            const string unreviewedAlert = "RangeFinder: Unlisted alert";
            const string wrongCase = "RangeFinder: MCU temperature alert";
            const string longText = "GPS 1: Found unexpected valget key 0x0000000a reset required";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(mcuAlert);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(mcuAlert, MAV_SEVERITY.CRITICAL);
                    replay.Status(unreviewedAlert);
                    replay.Status(wrongCase);
                    replay.Status(mcuAlert, MAV_SEVERITY.INFO);
                    replay.Status(longText.Substring(0, 50), id: 2);
                    replay.Status("Configure PRX2_MIN and PRX3_MAX", MAV_SEVERITY.CRITICAL);
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    replay.Status(mcuAlert);
                }

                CollectionAssert.AreEqual(new[]
                {
                    mcuAlert, mcuAlert, unreviewedAlert, wrongCase, "Configure PRX2_MIN and PRX3_MAX", mcuAlert,
                }, speaker.Accepted.ToArray());
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotBarometerSpeechUsesOfficialIdentityAndOriginalInfoThreshold()
        {
            const string noSensor = "Baro: no sensors found, skipping calibration";
            const string watchdog = "Baro: skipping calibration after WDG reset";
            const string noSensorChinese = "气压计：未检测到传感器，跳过校准";
            const string watchdogChinese = "气压计：看门狗复位后跳过校准";
            const uint release = 0x040703ffu;

            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, release, CopterHash);
                    replay.Status(noSensor, MAV_SEVERITY.INFO);
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    Assert.AreEqual(0, speaker.Accepted.Count, "INFO remains silent at the default threshold.");

                    Settings.Instance["severity"] = "6";
                    replay.Status(noSensor, MAV_SEVERITY.INFO);
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    replay.Status(watchdog, MAV_SEVERITY.WARNING);
                    replay.Status(watchdog, MAV_SEVERITY.INFO, component: 2);

                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, release, "7881f752");
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                    replay.Status(noSensor, MAV_SEVERITY.INFO);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.GROUND_ROVER, release, "deadbeef");
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.SUBMARINE, release, CopterHash);
                    replay.Status(watchdog, MAV_SEVERITY.INFO);
                }

                CollectionAssert.AreEqual(new[]
                {
                    noSensorChinese, watchdogChinese,
                    watchdog, watchdog, watchdog, // WARNING, secondary component, original Chinese UI
                    watchdogChinese, noSensor, watchdog, watchdog,
                }, speaker.Accepted.ToArray());
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotInfrastructureDiagnosticsSpeakExactTextWithOriginalValues()
        {
            VerifyReviewedSpeechGroup(0x040603ffu, "92b0cd78",
                ("LTC2946: Failed to configure device", MAV_SEVERITY.WARNING, "LTC2946：设备配置失败"),
                ("Terrain: Allocation failed", MAV_SEVERITY.CRITICAL, "地形：内存分配失败"),
                ("failed to initialize MAVFTP", MAV_SEVERITY.WARNING, "MAVFTP 初始化失败"),
                ("AP_Logger: IO thread died", MAV_SEVERITY.CRITICAL, "AP_Logger：I/O 线程已停止"),
                ("Log recovery complete", MAV_SEVERITY.WARNING, "日志恢复完成"),
                ("FuelFlow: Failed to attach to pin 3", MAV_SEVERITY.WARNING, "燃油流量传感器：无法连接到引脚 3"),
                ("LTC2946: found monitor on bus 3", MAV_SEVERITY.WARNING, "LTC2946：在总线 3 找到了监测器"),
                ("No last page of log 17 at top=2A or bot=1C", MAV_SEVERITY.ERROR,
                    "日志 17 的末页未在 top=2A 或 bot=1C 找到"),
                ("LTC2946: Failed to find device 0x0064", MAV_SEVERITY.WARNING, "LTC2946：未找到设备 0x0064"),
                ("Terrain: clamping offset -150 to -100", MAV_SEVERITY.WARNING, "地形数据：偏移由 -150 限制为 -100"));

            VerifyReviewedSpeechGroup(0x040703ffu, "d9c5097c",
                ("NET: Failed to allocate buffers", MAV_SEVERITY.ERROR, "网络：无法分配缓冲区"),
                ("NET: macInit failed", MAV_SEVERITY.ERROR, "网络：macInit 初始化失败"),
                ("CAN_MCAST[3]: failed to create socket", MAV_SEVERITY.ERROR, "CAN_MCAST[3]：套接字创建失败"),
                ("CAN_MCAST[3]: failed to connect", MAV_SEVERITY.ERROR, "CAN_MCAST[3]：连接失败"),
                ("CAN_MCAST[3]: failed to register", MAV_SEVERITY.ERROR, "CAN_MCAST[3]：注册失败"),
                ("CAN_MCAST[3]: failed to allocate buffers", MAV_SEVERITY.ERROR, "CAN_MCAST[3]：缓冲区分配失败"),
                ("UDP[3]: Failed to connect to 192.0.2.1", MAV_SEVERITY.ERROR, "UDP[3]：无法连接到 192.0.2.1"),
                ("UDP[3]: Failed to bind to 192.0.2.1:14550", MAV_SEVERITY.ERROR, "UDP[3]：无法绑定到 192.0.2.1:14550"),
                ("TCP[3]: Failed to bind to 192.0.2.1:14550", MAV_SEVERITY.ERROR, "TCP[3]：无法绑定到 192.0.2.1:14550"));

            VerifyReviewedSpeech(0x04080000u, "fe7540b4", "AP_Logger: stuck thread (disk_space_avail)",
                MAV_SEVERITY.CRITICAL, "AP_Logger：I/O 线程卡住（disk_space_avail）");
            VerifyReviewedSpeech(0x04080000u, "373b86e8", "AP_Logger: stuck thread (write)",
                MAV_SEVERITY.CRITICAL, "AP_Logger：I/O 线程卡住（write）", MAV_TYPE.HELICOPTER);
            VerifyReviewedSpeech(0x04080000u, "fe7540b4", "AP_Logger: stuck thread (close)",
                MAV_SEVERITY.CRITICAL, "AP_Logger：I/O 线程卡住（close）", MAV_TYPE.FIXED_WING);
            VerifyReviewedSpeech(0x04080000u, "373b86e8", "AP_Logger: stuck thread (fsync)",
                MAV_SEVERITY.CRITICAL, "AP_Logger：I/O 线程卡住（fsync）", MAV_TYPE.GROUND_ROVER);
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotInfrastructureDiagnosticsKeepIdentityFormatAndSeverityGates()
        {
            const string logger = "AP_Logger: stuck thread (write)";
            const string otherOperation = "AP_Logger: stuck thread (open)";
            const string wrongAddress = "UDP[3]: Failed to bind to 999.0.2.1:14550";
            const string wrongPort = "TCP[3]: Failed to bind to 192.0.2.1:65536";
            const string buffers = "NET: Failed to allocate buffers";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.HEXAROTOR, 0x04080000u, "fe7540b4");
                    replay.Status(logger, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x04080000u, "fe7540b4");
                    replay.Status(otherOperation, MAV_SEVERITY.CRITICAL);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(wrongAddress, MAV_SEVERITY.ERROR);
                    replay.Status(wrongPort, MAV_SEVERITY.ERROR);
                    replay.Status(buffers);
                    replay.Status(buffers, MAV_SEVERITY.INFO);
                    replay.Status(logger, MAV_SEVERITY.CRITICAL);
                }
                CollectionAssert.AreEqual(new[] { logger, otherOperation, wrongAddress, wrongPort, buffers,
                    "AP_Logger：I/O 线程卡住（write）" },
                    speaker.Accepted.ToArray());
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotFenceDiagnosticsRetainWarningTextAndReviewedVehicles()
        {
            VerifyReviewedSpeechGroup(0x040703ffu, CopterHash,
                ("Fence corrupt", MAV_SEVERITY.WARNING, "围栏数据损坏"),
                ("AC_Fence: invalid polygon vertex count 2", MAV_SEVERITY.WARNING, "AC_Fence：多边形顶点数 2 无效"),
                ("AC_Fence: polygon read failed", MAV_SEVERITY.WARNING, "AC_Fence：读取多边形失败"),
                ("AC_Fence: latlon read failed", MAV_SEVERITY.WARNING, "AC_Fence：读取经纬度失败"),
                ("AC_Fence: non-positive circle radius", MAV_SEVERITY.WARNING, "AC_Fence：圆形围栏半径须大于零"),
                ("PolyFence: Multiple return points found", MAV_SEVERITY.WARNING, "PolyFence：发现多个返回点"),
                ("PolyFence: latlon read failed", MAV_SEVERITY.WARNING, "PolyFence：读取经纬度失败"),
                ("Fence validation failed", MAV_SEVERITY.WARNING, "围栏验证失败"),
                ("Fence exceeds storage size", MAV_SEVERITY.WARNING, "围栏超出可用存储空间"),
                ("FENCE_AUTOENABLE is 2, will be removed in 4.7, use 3", MAV_SEVERITY.WARNING,
                    "FENCE_AUTOENABLE 当前为 2，将在 4.7 移除，请使用 3"),
                ("Invalid vertex count (2)", MAV_SEVERITY.WARNING, "围栏顶点数无效（2）"),
                ("Received incorrect vertex type (want=98 got=97)", MAV_SEVERITY.WARNING, "收到的围栏顶点类型不符（预期 98，收到 97）"),
                ("Unexpected vertex count want=4 got=7", MAV_SEVERITY.WARNING, "围栏顶点数不符，预期 4，收到 7"),
                ("Received incorrect type (want=98 got=93)", MAV_SEVERITY.WARNING, "收到的围栏项类型不符（预期 98，收到 93）"),
                ("Non-positive circle radius", MAV_SEVERITY.WARNING, "圆形围栏半径必须大于零"),
                ("Multiple return points", MAV_SEVERITY.WARNING, "围栏包含多个返回点"),
                ("Bad lat or lon", MAV_SEVERITY.WARNING, "围栏纬度或经度无效"),
                ("Vehicle contains advanced fences", MAV_SEVERITY.WARNING, "载具已存有高级围栏"),
                ("Invalid FENCE_TOTAL", MAV_SEVERITY.WARNING, "FENCE_TOTAL 无效"),
                ("Invalid fence point, index past total(7 >= 4)", MAV_SEVERITY.WARNING, "围栏点无效，索引超出总数（7 >= 4）"),
                ("Failed to get return point", MAV_SEVERITY.WARNING, "获取围栏返回点失败"),
                ("Fence read failed", MAV_SEVERITY.WARNING, "读取围栏失败"),
                ("Invalid fence point, bad count (4 vs 7)", MAV_SEVERITY.WARNING, "围栏点无效，数量不符（4 与 7）"),
                ("Invalid fence point, index past total (7 >= 4)", MAV_SEVERITY.WARNING, "围栏点无效，索引超出总数（7 >= 4）"),
                ("Invalid fence point, bad lat or lng", MAV_SEVERITY.WARNING, "围栏点无效，纬度或经度错误"),
                ("PolyFence: storage write failed", MAV_SEVERITY.WARNING, "多边形围栏：写入存储失败"));
            foreach (var vehicle in new[] { MAV_TYPE.FIXED_WING, MAV_TYPE.GROUND_ROVER, MAV_TYPE.SUBMARINE })
                VerifyReviewedSpeech(0x040703ffu, CopterHash, "Fence validation failed", MAV_SEVERITY.WARNING,
                    "围栏验证失败", vehicle);
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotFenceDiagnosticsFallbackForUnknownSourcesAndBodies()
        {
            const string validationFailed = "Fence validation failed";
            const string addedText = "Fence validation failed: polygon";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(validationFailed);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040703ffu, CopterHash);
                    replay.Status(validationFailed, MAV_SEVERITY.ERROR);
                    replay.Status(addedText);
                    replay.Status(validationFailed, MAV_SEVERITY.INFO);
                    replay.Status(validationFailed, id: 3, chunkSequence: 1);
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    replay.Status(validationFailed);
                }
                CollectionAssert.AreEqual(new[] { validationFailed, validationFailed, addedText, validationFailed },
                    speaker.Accepted.ToArray());
            });
        }

        private static void VerifyReviewedSpeech(uint version, string hash, string raw, MAV_SEVERITY severity, string chinese,
            MAV_TYPE vehicle = MAV_TYPE.QUADROTOR)
        {
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(vehicle, version, hash);

                    if (raw.Length >= 50)
                    {
                        replay.Status(raw.Substring(0, 50), severity, id: 2);
                        Assert.AreEqual(0, speaker.Accepted.Count);
                        replay.Status(raw.Substring(50), severity, id: 2, chunkSequence: 1);
                    }
                    else
                        replay.Status(raw, severity);

                    var state = replay.Receiver.MAV.cs;
                    var row = state.messages[state.messages.Count - 1];
                    Assert.AreEqual(raw, row.message);
                    Assert.AreEqual((byte)severity, row.severity);
                    string hud = raw.TrimEnd('\n');
                    Assert.AreEqual(hud, state.messageHigh);
                    Assert.AreEqual(hud, state.messageHighDisplay);
                    Assert.AreEqual(severity, state.messageHighSeverity);
                    Assert.AreEqual(chinese, replay.Receiver.MessagesDisplaySuffix(state.messages, row));

                    var method = typeof(CurrentState).GetMethod("SpeakHighMessageIfChanged",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.AreEqual(hud, method.Invoke(state, new object[] { speaker, "" }));
                    CollectionAssert.AreEqual(new[] { chinese }, speaker.Accepted.ToArray(), raw);
                }
            });
        }

        [DoNotParallelize]
        [TestMethod]
        public void ReviewedArduPilotEstimatorAndImuSpeechRetainsIdentityLevelAndLanguageGates()
        {
            const string raw = "EKF2 IMU1 has stopped aiding";
            WithSpeech(speaker =>
            {
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "deadbeef");
                    replay.Status(raw);
                }
                using (var replay = new Replay())
                {
                    replay.Prove(MAV_TYPE.QUADROTOR, 0x040603ffu, "92b0cd78");
                    replay.Status(raw, component: 2);
                    replay.Status(raw, MAV_SEVERITY.CRITICAL);
                    replay.Status("EKF2 IMU1 has stopped");
                    replay.Status(raw, MAV_SEVERITY.INFO);
                    replay.Status(raw, id: 3, chunkSequence: 1);
                    CollectionAssert.AreEqual(new[] { raw, raw, raw, "EKF2 IMU1 has stopped" },
                        speaker.Accepted.ToArray());

                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    replay.Status(raw);
                    CollectionAssert.AreEqual(new[] { raw, raw, raw, "EKF2 IMU1 has stopped", raw },
                        speaker.Accepted.ToArray());
                }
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
