using System.Globalization;
using System.Reflection;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner;
using Autopilot = MAVLink.MAV_AUTOPILOT;
using Severity = MAVLink.MAV_SEVERITY;
using Vehicle = MAVLink.MAV_TYPE;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class ArduPilotStatusTextCatalogTests
    {
        private static string Translate(Vehicle vehicle, uint version, string hash, Severity severity, string raw,
            string language = "zh-CN", Autopilot autopilot = Autopilot.ARDUPILOTMEGA,
            string entryPoint = "Translate")
        {
            var previous = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                var catalog = typeof(MAVLinkInterface).Assembly.GetType("MissionPlanner.ArduPilotStatusTextCatalog", true);
                return (string)catalog.GetMethod(entryPoint, BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { autopilot, vehicle, version, Encoding.ASCII.GetBytes(hash),
                        (byte)severity, raw });
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [TestMethod]
        public void SitlCopterBannersFollowReportedBuildAndAircraftType()
        {
            const string display = "TranslateDisplay";
            const string beta = "ArduCopter V4.7.4-beta1 (87818d91)";
            const string dev = "ArduCopter V4.8.0-dev (f6f7ff25)";
            Assert.AreEqual("ArduCopter 固件 4.7.4 测试版 1（87818d91）",
                Translate(Vehicle.HELICOPTER, 0x04070480, "87818d91", Severity.INFO, beta, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.HELICOPTER, 0x040704ff, "87818d91", Severity.INFO, beta, entryPoint: display));
            Assert.AreEqual("ArduCopter 固件 4.8.0 开发版（f6f7ff25）",
                Translate(Vehicle.QUADROTOR, 0x04080000, "f6f7ff25", Severity.INFO, dev, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x04080000, "a74db4b1", Severity.INFO, dev, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, 0x04080000, "f6f7ff25", Severity.INFO, dev, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x04080000, "f6f7ff25", Severity.INFO, dev));
        }

        [TestMethod]
        public void LegacyAutoTuneUsesExactWireHashAndIsDisplayOnly()
        {
            const string hash = "cb570c0\0";
            const uint version = 0x03060cff;
            const string display = "TranslateDisplay";
            const string message = "AutoTune: p=0.148837 d=0.003600";
            Assert.AreEqual("自动调参：P=0.148837，D=0.003600",
                Translate(Vehicle.QUADROTOR, version, hash, Severity.INFO, message, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, version, hash, Severity.INFO, message));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, version, "cb570c01", Severity.INFO, message, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, version, "cb570c0", Severity.INFO, message, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x03060dff, hash, Severity.INFO, message, entryPoint: display));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, version, hash, Severity.INFO, message + "0", entryPoint: display));
        }

        [TestMethod]
        public void CopterBetaAlertUsesTheVersionTypeSentByTheVehicle()
        {
            const uint beta = 0x04040080;
            const string hash = "07f11531";
            const string message = "failed to initialize MAVFTP";
            Assert.AreEqual("MAVFTP 初始化失败",
                Translate(Vehicle.QUADROTOR, beta, hash, Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x04040082, hash, Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x040400ff, hash, Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, beta, hash, Severity.INFO, message));
        }

        [TestMethod]
        public void PlaneShortFailsafeKeepsVersionSeverityAndCompleteText()
        {
            const uint version = 0x040602ff;
            const string hash = "1ebd4d99";
            const string message = "RC Short Failsafe: switched to CIRCLE";
            Assert.AreEqual("遥控短时失效保护：已切换为绕圈",
                Translate(Vehicle.FIXED_WING, version, hash, Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, hash, Severity.INFO, message));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, hash, Severity.WARNING, message, "en-US"));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, "00000000", Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, hash, Severity.WARNING, message + "!"));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, hash, Severity.WARNING, message.Substring(0, message.Length - 1)));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, version, hash, Severity.WARNING, message));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, version, hash, Severity.WARNING, message, autopilot: Autopilot.PX4));
        }

        [TestMethod]
        public void ArduPilotCatalogUsesVerifiedBuildsAcrossSixFamilies()
        {
            const uint latest = 0x040703ff;
            Assert.AreEqual("偏航不平衡 17%", Translate(Vehicle.HELICOPTER, latest, "d9c5097c",
                Severity.EMERGENCY, "Yaw Imbalance 17%"));
            Assert.AreEqual("高度辅助 -3.2 米", Translate(Vehicle.VTOL_TAILSITTER_QUADROTOR, latest, "d9c5097c",
                Severity.WARNING, "Alt assist -3.2m"));
            Assert.AreEqual("电机测试：PWM 值 17 过高", Translate(Vehicle.SURFACE_BOAT, 0x040603ff, "3fc7011a",
                Severity.CRITICAL, "Motor Test: pwm (17) too high"));
            Assert.AreEqual("深度传感器故障！", Translate(Vehicle.SUBMARINE, 0x040507ff, "30257f01",
                Severity.CRITICAL, "Depth sensor error!"));
            Assert.AreEqual("目标偏航角 -3.252525，俯仰角 2.000000", Translate(Vehicle.ANTENNA_TRACKER,
                latest, "d9c5097c", Severity.INFO, "target_yaw=-3.252525 target_pitch=2.000000"));
            Assert.AreEqual("正在设置 FishBlimp。", Translate(Vehicle.AIRSHIP, 0x04080000, "6034266b",
                Severity.INFO, "Setting up FishBlimp."));
        }

        [TestMethod]
        public void ArduSubOfficialVariantBuildsUseOnlyTheirReviewedSpeechRules()
        {
            const string leak = "Leak Detected";
            const string monitor = "LTC2946: Failed to configure device";
            const string compass = "Arm: Compass calibration running";
            foreach (var (version, hash) in new[]
            {
                (0x040500ffu, "87ad4123"), (0x040500ffu, "cede211a"), (0x040502ffu, "a7dbabce"),
            })
            {
                Assert.AreEqual("检测到渗漏", Translate(Vehicle.SUBMARINE, version, hash, Severity.CRITICAL, leak));
                Assert.AreEqual("LTC2946：设备配置失败",
                    Translate(Vehicle.SUBMARINE, version, hash, Severity.WARNING, monitor, entryPoint: "TranslateDisplay"));
                Assert.AreEqual("LTC2946：设备配置失败", Translate(Vehicle.SUBMARINE, version, hash, Severity.WARNING,
                    monitor, entryPoint: "TranslateReviewedDisplaySpeech"));
                Assert.IsNull(Translate(Vehicle.SUBMARINE, version, hash, Severity.WARNING, monitor));
                Assert.IsNull(Translate(Vehicle.SUBMARINE, version, hash, Severity.WARNING, leak));
                Assert.IsNull(Translate(Vehicle.SUBMARINE, version + 0x100u, hash, Severity.CRITICAL, leak));
                Assert.IsNull(Translate(Vehicle.QUADROTOR, version, hash, Severity.CRITICAL, leak));
                Assert.IsNull(Translate(Vehicle.SUBMARINE, version, hash, Severity.CRITICAL, leak, "zh-Hans"));
                Assert.AreEqual("解锁：罗盘正在校准",
                    Translate(Vehicle.SUBMARINE, version, hash, Severity.CRITICAL, compass, entryPoint: "TranslateDisplay"));
                Assert.AreEqual("解锁：罗盘正在校准",
                    Translate(Vehicle.SUBMARINE, version, hash, Severity.CRITICAL, compass));
                Assert.IsNull(Translate(Vehicle.SUBMARINE, version, hash, Severity.CRITICAL, compass,
                    entryPoint: "TranslateReviewedDisplaySpeech"));
            }

            Assert.IsNotNull(Translate(Vehicle.SUBMARINE, 0x040500ffu, "cb15fd0a", Severity.CRITICAL,
                compass, entryPoint: "TranslateDisplay"));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040507ffu, "b09fafe2", Severity.CRITICAL, leak));
        }

        [TestMethod]
        public void RoverTorqeedoSpeechPreservesTheOriginalFaultCodeAndStatusLevel()
        {
            foreach (var (version, hash) in new[]
            {
                (0x040400ffu, "9279df61"), (0x040603ffu, "3fc7011a"), (0x040703ffu, "d9c5097c"),
            })
            {
                string Speak(string text, Severity level = Severity.CRITICAL) =>
                    Translate(Vehicle.SURFACE_BOAT, version, hash, level, text);

                Assert.AreEqual("Torqeedo：电压过低", Speak("Torqeedo: low voltage"));
                Assert.AreEqual("Torqeedo：错误 42，充电电压异常", Speak("Torqeedo: err:42 charge voltage bad"));
                Assert.AreEqual("Torqeedo：错误代码 251", Speak("Torqeedo: err:251"));
                Assert.IsNull(Speak("Torqeedo: err:256"));
                Assert.IsNull(Speak("Torqeedo: err:0"));
                Assert.IsNull(Speak("Torqeedo: err:42"));
                Assert.IsNull(Speak("Torqeedo: err:41 charge voltage bad!"));
                Assert.IsNull(Speak("Torqeedo: low voltage", Severity.WARNING));
                Assert.AreEqual("Torqeedo：故障已解除", Speak("Torqeedo: OK", Severity.INFO));
                Assert.IsNull(Speak("Torqeedo: OK"));
                Assert.IsNotNull(Speak("Arm: Torqeedo: not healthy"));
                Assert.AreEqual(version < 0x04060000,
                    Speak("Arm: Torqeedo: not initialised") != null);
            }

            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x040703ffu, "d9c5097c",
                Severity.CRITICAL, "Torqeedo: low voltage"));
            Assert.IsNull(Translate(Vehicle.SURFACE_BOAT, 0x040703ffu, "00000000",
                Severity.CRITICAL, "Torqeedo: low voltage"));
        }

        [TestMethod]
        public void ArduPilotAhrsSpeechUsesTheVerifiedArmMessagesAtCriticalSeverity()
        {
            const uint oldCopter = 0x040400ff;
            const uint latest = 0x040703ff;
            const string waiting = "Arm: AHRS: waiting for home";
            const string external = "Arm: AHRS: ExternalAHRS: Incorrect number of GPS sensors configured for EAHRS";
            const string gsof = "Arm: AHRS: GSOF ExternalAHRS: data is stale";

            Assert.AreEqual("解锁：AHRS：GPS 卫星数 5（要求 6）", Translate(Vehicle.QUADROTOR, oldCopter,
                "502702df", Severity.CRITICAL, "Arm: AHRS: GPS numsats 5 (needs 6)"));
            Assert.AreEqual("解锁：AHRS：检查 EK3_SRC3_YAW", Translate(Vehicle.QUADROTOR, latest, "d9c5097c",
                Severity.CRITICAL, "Arm: AHRS: Check EK3_SRC3_YAW"));
            Assert.AreEqual("解锁：AHRS：外置 AHRS：为 EAHRS 配置的 GPS 传感器数量不正确",
                Translate(Vehicle.QUADROTOR, latest, "d9c5097c", Severity.CRITICAL, external));
            Assert.AreEqual("解锁：AHRS：GSOF 外置 AHRS：数据已过期",
                Translate(Vehicle.FIXED_WING, latest, "d9c5097c", Severity.CRITICAL, gsof));
            Assert.AreEqual("解锁：AHRS 正在等待返航点",
                Translate(Vehicle.SURFACE_BOAT, latest, "7881f752", Severity.CRITICAL, waiting));
            Assert.IsNull(Translate(Vehicle.SURFACE_BOAT, latest, "7881f752", Severity.WARNING, waiting));
            Assert.IsNull(Translate(Vehicle.SURFACE_BOAT, latest, "00000000", Severity.CRITICAL, waiting));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, oldCopter, "502702df", Severity.CRITICAL, gsof));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, latest, "d9c5097c", Severity.CRITICAL, external));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, "d9c5097c", Severity.CRITICAL,
                "Arm: AHRS: Check EK3_SRC4_YAW"));
        }

        [TestMethod]
        public void ArduPilotArmSensorSpeechKeepsTheNativeBuildAndVehicleScope()
        {
            const uint release = 0x040703ff;
            const uint dev = 0x04080000;
            const string official = "d9c5097c";
            const string devWindows = "fe7540b4";
            const string baro = "Arm: Baro: GPS alt error 127m (see BARO_ALTERR_MAX)";
            const string compass = "Arm: Compass calibration running";
            const string inertial = "Arm: Gyros not calibrated";
            const string reviewed = "TranslateReviewedDisplaySpeech";

            Assert.AreEqual("解锁：罗盘正在校准",
                Translate(Vehicle.QUADROTOR, 0x040400ff, "502702df", Severity.CRITICAL, compass));
            Assert.AreEqual("解锁：气压计：GPS 高度误差 127 m（参见 BARO_ALTERR_MAX）",
                Translate(Vehicle.HEXAROTOR, release, official, Severity.CRITICAL, baro));
            Assert.AreEqual("解锁：所选 GPS 节点 12 未设为实例 2", Translate(Vehicle.FIXED_WING, release,
                official, Severity.CRITICAL, "Arm: Selected GPS Node 12 not set as instance 2"));
            Assert.AreEqual("解锁：EKF 高度估计方差过大", Translate(Vehicle.QUADROTOR, release, official,
                Severity.CRITICAL, "Arm: EKF height variance"));
            Assert.AreEqual("解锁：GPS 水平精度因子 HDOP 过高", Translate(Vehicle.QUADROTOR, release,
                "7881f752", Severity.CRITICAL, "Arm: High GPS HDOP"));
            Assert.AreEqual("解锁：陀螺仪未校准", Translate(Vehicle.QUADROTOR, dev, devWindows,
                Severity.CRITICAL, inertial, entryPoint: reviewed));
            Assert.AreEqual("解锁：陀螺仪未校准", Translate(Vehicle.FIXED_WING, dev, "373b86e8",
                Severity.CRITICAL, inertial, entryPoint: reviewed));

            Assert.IsNull(Translate(Vehicle.HEXAROTOR, dev, devWindows, Severity.CRITICAL, inertial,
                entryPoint: reviewed));
            Assert.IsNull(Translate(Vehicle.SURFACE_BOAT, dev, devWindows, Severity.CRITICAL, inertial,
                entryPoint: reviewed));
            Assert.IsNull(Translate(Vehicle.SURFACE_BOAT, release, official, Severity.CRITICAL, baro));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, release, "00000000", Severity.CRITICAL, baro));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, release, official, Severity.WARNING, baro));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, release, official, Severity.CRITICAL,
                "Arm: Selected GPS Node 12 not set as instance 3"));
        }

        [TestMethod]
        public void CopterModeRejectionSpeechUsesNativeModeNamesAndWarningReasons()
        {
            const string oldLoiter = "Mode change to LOITER failed: requires position";
            const string loiter = "Mode change to Loiter failed: requires position";
            const string gcsBlock = "Mode change to Loiter failed: GCS entry disabled (FLTMODE_GCSBLOCK)";
            const uint old = 0x040400ff;
            const uint latest = 0x040703ff;

            Assert.AreEqual("切换为盘旋模式失败：需要有效位置",
                Translate(Vehicle.QUADROTOR, old, "502702df", Severity.WARNING, oldLoiter));
            Assert.AreEqual("切换为盘旋模式失败：需要有效位置",
                Translate(Vehicle.HEXAROTOR, latest, "d9c5097c", Severity.WARNING, loiter));
            Assert.AreEqual("切换为盘旋模式失败：已禁止通过地面站进入（FLTMODE_GCSBLOCK）",
                Translate(Vehicle.QUADROTOR, latest, "7881f752", Severity.WARNING, gcsBlock));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, old, "502702df", Severity.WARNING, loiter));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, "d9c5097c", Severity.WARNING, oldLoiter));
            Assert.IsNull(Translate(Vehicle.FIXED_WING, latest, "d9c5097c", Severity.WARNING, loiter));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, "00000000", Severity.WARNING, loiter));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, "d9c5097c", Severity.CRITICAL, loiter));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, "d9c5097c", Severity.WARNING,
                "Mode change to Acro failed: requires position"));
        }

        [TestMethod]
        public void CopterRotorTypeSelectsOnlyItsOriginalWarningSpeech()
        {
            const string runup = "Mode change to Loiter failed: runup not complete";
            const string throttle = "Mode change to Acro failed: throttle too high";
            const uint latest = 0x040703ff;

            foreach (var hash in new[] { "d9c5097c", "7881f752" })
            {
                Assert.AreEqual("切换为盘旋模式失败：旋翼尚未加速到工作转速",
                    Translate(Vehicle.HELICOPTER, latest, hash, Severity.WARNING, runup));
                Assert.IsNull(Translate(Vehicle.HELICOPTER, latest, hash, Severity.WARNING, throttle));
                foreach (var vehicle in new[]
                {
                    Vehicle.QUADROTOR, Vehicle.COAXIAL, Vehicle.TRICOPTER, Vehicle.HEXAROTOR,
                    Vehicle.OCTOROTOR, Vehicle.DECAROTOR, Vehicle.DODECAROTOR,
                })
                {
                    Assert.AreEqual("切换为特技模式失败：油门过高",
                        Translate(vehicle, latest, hash, Severity.WARNING, throttle));
                    Assert.IsNull(Translate(vehicle, latest, hash, Severity.WARNING, runup));
                }
            }

            Assert.IsNull(Translate(Vehicle.HELICOPTER, latest, "d9c5097c", Severity.CRITICAL, runup));
            Assert.IsNull(Translate(Vehicle.HELICOPTER, latest, "00000000", Severity.WARNING, runup));
            Assert.IsNull(Translate(Vehicle.GENERIC_MULTIROTOR, latest, "d9c5097c", Severity.WARNING, throttle));
        }

        [TestMethod]
        public void ArduPilotWildcardsPreserveValuesAndValidateTheWireShape()
        {
            const uint latest = 0x040703ff;
            const string hash = "d9c5097c";
            const string low = "Battery 2 is low 14.25V used 382 mAh";
            Assert.AreEqual("电池 2电量低，电压 14.25 伏，已用 382 毫安时",
                Translate(Vehicle.QUADROTOR, latest, hash, Severity.WARNING, low));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, hash, Severity.WARNING,
                "Battery 27 is low 14.25V used 382 mAh"));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, hash, Severity.WARNING,
                "Battery 2 is unstable 14.25V used 382 mAh"));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, hash, Severity.WARNING,
                "Battery 2 is low 14,25V used 382 mAh"));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, hash, Severity.WARNING, low + "\nnext"));
            Assert.IsNull(Translate(Vehicle.QUADROTOR, latest, hash, Severity.EMERGENCY, "Yaw Imbalance 17*"));
        }

        [TestMethod]
        public void ArduPilotCatalogRejectsMismatchedIdentitySeverityAndCulture()
        {
            const string loss = "Depth sensor error!";
            Assert.IsNull(Translate(Vehicle.QUADROTOR, 0x040703ff, "d9c5097c", Severity.CRITICAL, loss));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040703ff, "00000000", Severity.CRITICAL, loss));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040703ff, "30257f01", Severity.CRITICAL, loss));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040703ff, "d9c5097c", Severity.INFO, loss));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040703ff, "d9c5097c", Severity.CRITICAL, loss, "zh-Hans"));
            Assert.IsNull(Translate(Vehicle.SUBMARINE, 0x040703ff, "d9c5097c", Severity.CRITICAL, loss,
                autopilot: Autopilot.PX4));
            Assert.IsNull(Translate(Vehicle.AIRSHIP, 0x040800ff, "6034266b", Severity.INFO, "Setting up FishBlimp."));
        }
    }
}
