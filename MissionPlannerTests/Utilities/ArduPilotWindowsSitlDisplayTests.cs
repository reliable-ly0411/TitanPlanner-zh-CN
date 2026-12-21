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
    public class ArduPilotWindowsSitlDisplayTests
    {
        private const uint Dev = 0x04080000;
        private const uint Beta = 0x04070480;
        private const string DevHash = "f6f7ff25";
        private const string BetaHash = "87818d91";

        private static string Read(Vehicle vehicle, string text, Severity level = Severity.INFO,
            uint version = Dev, string hash = DevHash, string method = "TranslateDisplay",
            string culture = "zh-CN", Autopilot autopilot = Autopilot.ARDUPILOTMEGA)
        {
            var previous = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
                var catalog = typeof(MAVLinkInterface).Assembly.GetType("MissionPlanner.ArduPilotStatusTextCatalog", true);
                return (string)catalog.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)
                    .Invoke(null, new object[] { autopilot, vehicle, version, Encoding.ASCII.GetBytes(hash), (byte)level, text });
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [TestMethod]
        public void SitlStatusUsesVerifiedBuildAndReportedAircraft()
        {
            foreach (var version in new[] { Dev, Beta })
            {
                var hash = version == Dev ? DevHash : BetaHash;
                string Display(Vehicle type, string raw, Severity severity = Severity.INFO) =>
                    Read(type, raw, severity, version, hash);

                Assert.AreEqual("机架：直升机", Display(Vehicle.HELICOPTER, "Frame: HELI"));
                Assert.AreEqual("ArduPilot 已就绪", Display(Vehicle.HELICOPTER, "ArduPilot Ready"));
                Assert.AreEqual("遥控输入：正在解码 UDP（脉冲）",
                    Display(Vehicle.HELICOPTER, "RCInput: decoding UDP (Pulses)", Severity.DEBUG));
                Assert.AreEqual("遥控通道 8：电机联锁开关处于中位", Display(Vehicle.HELICOPTER, "RC8: MotorInterlock MIDDLE"));
                Assert.AreEqual("遥控通道 7：保存航点开关处于低位", Display(Vehicle.QUADROTOR, "RC7: SaveWaypoint LOW"));
                Assert.AreEqual("空速计 1 校准完成", Display(Vehicle.FIXED_WING, "Airspeed 1 calibrated"));
                Assert.AreEqual("返航点已设置：-1.2500 13.00001，高度 2.50m",
                    Display(Vehicle.GROUND_ROVER, "Set HOME to -1.2500 13.00001 at 2.50m"));
                Assert.IsNull(Display(Vehicle.GROUND_ROVER, "Set HOME to 90.01 13.0 at 2.50m"));
                Assert.IsNull(Display(Vehicle.GROUND_ROVER, "Set HOME to 1.0 180.1 at 2.50m"));
                Assert.IsNull(Display(Vehicle.HELICOPTER, "RCInput: decoding UDP (Pulses)"));
                Assert.IsNull(Display(Vehicle.QUADROTOR, "RC8: MotorInterlock MIDDLE"));
                Assert.IsNull(Display(Vehicle.HELICOPTER, "RC7: SaveWaypoint LOW"));

                foreach (var type in new[] { Vehicle.HELICOPTER, Vehicle.QUADROTOR, Vehicle.FIXED_WING, Vehicle.GROUND_ROVER })
                    Assert.AreEqual("GPS 1：以 230400 baud 探测 u-blox", Display(type, "GPS 1: probing for u-blox at 230400 baud"));
            }
        }

        [TestMethod]
        public void DevEkfDisplayDoesNotGrantSpeechOrAcceptOtherInstances()
        {
            foreach (var type in new[] { Vehicle.HELICOPTER, Vehicle.QUADROTOR, Vehicle.FIXED_WING, Vehicle.GROUND_ROVER })
            {
                Assert.AreEqual("GPS 1：检测到 u-blox", Read(type, "GPS 1: detected u-blox"));
                foreach (var index in new[] { 0, 1 })
                {
                    string imu = "EKF3 IMU" + index;
                    Assert.AreEqual(imu + " 已初始化", Read(type, imu + " initialised"));
                    Assert.IsNull(Read(type, imu + " initialised", method: "Translate"));
                    Assert.IsNull(Read(type, imu + " initialised", method: "TranslateReviewedDisplaySpeech"));
                    if (type == Vehicle.FIXED_WING) continue;
                    Assert.AreEqual(imu + " 倾斜对准完成", Read(type, imu + " tilt alignment complete"));
                    Assert.AreEqual(imu + " MAG0 初始偏航对准完成", Read(type, imu + " MAG0 initial yaw alignment complete"));
                }
            }
            Assert.IsNull(Read(Vehicle.HELICOPTER, "EKF3 IMU2 initialised"));
            Assert.IsNull(Read(Vehicle.HELICOPTER, "EKF3 IMU0 MAG1 initial yaw alignment complete"));
            Assert.IsNull(Read(Vehicle.FIXED_WING, "EKF3 IMU1 tilt alignment complete"));
        }

        [TestMethod]
        public void HeliStatusRejectsPartialOrMismatchedProof()
        {
            const string raw = "RC8: MotorInterlock MIDDLE";
            const Vehicle heli = Vehicle.HELICOPTER;
            Assert.IsNull(Read(heli, raw, Severity.DEBUG));
            Assert.IsNull(Read(heli, raw, hash: BetaHash));
            Assert.IsNull(Read(heli, raw, version: 0x040704ff, hash: BetaHash));
            Assert.IsNull(Read(heli, raw, hash: "00000000"));
            Assert.IsNull(Read(heli, raw, autopilot: Autopilot.PX4));
            Assert.IsNull(Read(heli, raw, culture: "en-US"));
            Assert.IsNull(Read(heli, raw, method: "TranslateReviewedDisplaySpeech"));
            Assert.IsNull(Read(heli, raw + "\n"));
            Assert.IsNull(Read(heli, "RC8: MotorInterlock MID"));
            Assert.IsNull(Read(heli, "RC8: MotorInterlock LOW"));
            Assert.IsNull(Read(heli, "test-machine"));
        }
    }
}
