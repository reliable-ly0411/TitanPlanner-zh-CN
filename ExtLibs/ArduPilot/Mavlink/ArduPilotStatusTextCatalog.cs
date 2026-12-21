using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MissionPlanner.Utilities;
using Autopilot = MAVLink.MAV_AUTOPILOT;
using Vehicle = MAVLink.MAV_TYPE;

namespace MissionPlanner
{
    internal static partial class ArduPilotStatusTextCatalog
    {
        private enum Family
        {
            Unknown, Copter, Plane, Rover, Sub, Tracker, Blimp
        }

        private sealed class StatusRule
        {
            internal readonly Regex Pattern;
            internal readonly string ResourceKey;
            internal readonly int[] Builds;
            internal readonly Vehicle? VehicleType;

            internal StatusRule(string pattern, string resourceKey, int[] builds, Vehicle? vehicleType = null)
            {
                Pattern = new Regex(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(25));
                ResourceKey = resourceKey;
                Builds = builds;
                VehicleType = vehicleType;
            }
        }

        private static readonly Dictionary<(Family, uint, string), int> BuildIndex = CreateBuildIndex();
        private static readonly StatusRule[][] BySeverity = CreateRules();

        private static class DisplayRules
        {
            internal static readonly StatusRule[][] BySeverity = CreateDisplayRules();
        }

        // Only these source-verified display rules have also been reviewed for voice.
        private static readonly HashSet<string> ReviewedDisplaySpeechKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "MS4525[0]: no sensor found",
            "Airspeed 1 init failed",
            "Airspeed 1 not initalized, cannot cal",
            "GCS Failsafe",
            "GCS Failsafe On: ACRO",
            "GCS Failsafe On: AUTO",
            "GCS Failsafe On: QRTL",
            "GCS Failsafe On: RTL",
            "GCS Failsafe Off",
            "Radio Failsafe",
            "Throttle failsafe on",
            "Throttle failsafe off",
            "MYGCS: {0}, heartbeat lost",
            "EKF3 IMU{0} initialised",
            "EKF3 IMU{0} tilt alignment complete",
            "EKF3 IMU{0} MAG{1} initial yaw alignment complete",
            "EKF3 IMU{0} MAG{1} in-flight yaw alignment complete",
            "Beginning INS calibration. Do not move vehicle",
            "Disarm to allow calibration",
            "GoPro in Solo gimbal detected",
            "NavEKF2: not enough memory available",
            "NavEKF2: memory allocation failed",
            "NavEKF2: lane switch {0}",
            "NavEKF2: core {0} setup failed",
            "EKF2 refusing set origin",
            "EKF3 refusing set origin",
            "EKF2 IMU{0} has stopped aiding",
            "EKF2 IMU{0} forced reset",
            "EKF2 IMU{0} MAG{1} ground mag anomaly, yaw re-aligned",
            "EKF2 IMU{0} emergency yaw reset",
            "EKF2 IMU{0} GSF: not enough memory",
            "EKF2 IMU{0}GSF: allocation failed",
            "Failed to allocate {0} bytes for IMU batch sampling",
            "Failed to register gyro id {0}",
            "Failed to register accel id {0}",
            "Failed to allocate window for INS",
            "TCAL finished all IMUs",
            "TCAL[{0}]: started calibration t={1}C tmax={2}C",
            "TCAL[{0}]: failed fit",
            "TCAL[{0}]: completed calibration tmin={1} tmax={2}",

            "Failed to Set Field Elevation: Armed",

            "Compass cal object not initialised",
            "Compass cal requires GPS lock",
            "Compass cal requires reboot after priority change",
            "CompassCalibrator: Cannot start compass thread.",
            "Mag({0}) bad orientation: {1}/{2} {3}",
            "Mag({0}) bad radius {1} expected {2}",
            "Mag({0}) internal bad orientation: {1} {2}",
            "Mag: Compass #{0} with DEVID {1} removed",
            "Mag: Compass #{0} with DEVID {1} replaced",
            "Mag: WMM table error",
            "Mag: no position available",
            "MagCal: No location, fix_radius skipped",
            "Mag[{0}]: bad uncorrected field",
            "Mag[{0}]: unhealthy",
            "Mag[{0}]: unhealthy\n",

            "DroneCAN{0}-{1}: failed RTCMv3 parser allocation",
            "GPS {0}: CFG-VALDEL acknowledged, resetting module",
            "GPS {0}: CFG-VALGET NACK for BBR, trying FLASH",
            "GPS {0}: CFG-VALGET NACK for FLASH, skipping reset check",
            "GPS {0}: Deleting all config and resetting",
            "GPS {0}: Found unexpected valget key 0x{1} reset required",
            "GPS {0}: VALSET NACK, falling back to single key setting",
            "GPS {0}: u-blox protocol too old for CFG-VALGET/VALSET",
            "GPS {0}: unable to configure band 0x{1}",
            "GSOF instance {0} has invalid COM port setting of {1}",
            "GSOF instance {0} has no port",
            "Incorrect Role set for DroneCAN GPS, {0} should be Base",
            "Incorrect Role set for UAVCAN GPS, {0} should be Base",
            "Same Node Id {0} set for multiple GPS",
            "UAVCAN{0}-{1}: failed RTCMv3 parser allocation",
            "u-blox {0}: failed RTCMv3 parser allocation",

            "FlowCal: failed to start",

            "Configure PRX{0}_MIN and PRX{1}_MAX",

            "RangeFinder: Altitude Reading Overflow alert",
            "RangeFinder: Altitude reading overflow alert",
            "RangeFinder: IF Signal Saturation alert",
            "RangeFinder: IF Temperature alert",
            "RangeFinder: IF signal saturation alert",
            "RangeFinder: MCU Temperature alert",
            "RangeFinder: MCU Voltage alert",
            "RangeFinder: Software alert",
            "RangeFinder: Temperature alert",
            "RangeFinder: Voltage alert",
            "TFMini: FW ver {0}.{1}.{2} (need>=2.0.3)",
            "TFS20L: No response from sensor",

            "VisOdom: reset",

            "FuelFlow: Failed to attach to pin {0}",
            "LTC2946: Failed to configure device",
            "LTC2946: Failed to find device 0x{0}",
            "LTC2946: found monitor on bus {0}",

            "AP_Logger: IO thread died",
            "AP_Logger: stuck thread ({0})",
            "Log recovery complete",
            "No last page of log {0} at top={1} or bot={2}",

            "CAN_MCAST[{0}]: failed to allocate buffers",
            "CAN_MCAST[{0}]: failed to connect",
            "CAN_MCAST[{0}]: failed to create socket",
            "CAN_MCAST[{0}]: failed to register",
            "NET: Failed to allocate buffers",
            "NET: macInit failed",
            "TCP[{0}]: Failed to bind to {1}:{2}",
            "UDP[{0}]: Failed to bind to {1}:{2}",
            "UDP[{0}]: Failed to connect to {1}",

            "Terrain: Allocation failed",
            "Terrain: clamping offset {0} to {1}",

            "failed to initialize MAVFTP",

            "AC_Fence: invalid polygon vertex count {0}",
            "AC_Fence: latlon read failed",
            "AC_Fence: non-positive circle radius",
            "AC_Fence: polygon read failed",
            "Bad lat or lon",
            "FENCE_AUTOENABLE is {0}, will be removed in 4.7, use 3",
            "Failed to get return point",
            "Fence corrupt",
            "Fence exceeds storage size",
            "Fence read failed",
            "Fence validation failed",
            "Invalid FENCE_TOTAL",
            "Invalid fence point, bad count ({0} vs {1})",
            "Invalid fence point, bad lat or lng",
            "Invalid fence point, index past total ({0} >= {1})",
            "Invalid fence point, index past total({0} >= {1})",
            "Invalid vertex count ({0})",
            "Multiple return points",
            "Non-positive circle radius",
            "PolyFence: Multiple return points found",
            "PolyFence: latlon read failed",
            "PolyFence: storage write failed",
            "Received incorrect type (want={0} got={1})",
            "Received incorrect vertex type (want={0} got={1})",
            "Unexpected vertex count want={0} got={1}",
            "Vehicle contains advanced fences",
            "Arm: 3D Accel calibration needed",
            "Arm: Accels calibrated requires reboot",
            "Arm: Accels inconsistent",
            "Arm: Accels not healthy",
            "Arm: Gyros inconsistent",
            "Arm: Gyros not calibrated",
            "Arm: Gyros not healthy",

            // Device, estimator, logging and software diagnostics. Each display rule still
            // requires its own build, vehicle, severity and complete field grammar.
            "ADSB: Found transceiver on channel {0}",
            "ADSB: IDENT!",
            "ADSB: RF Mode: OFF",
            "ADSB: RF Mode: ON",
            "ADSB: RF Mode: ON-ALT",
            "ADSB: RF Mode: STBY",
            "ADSB: Unable to initialize ADSB vehicle list",
            "AHRS: DCM active",
            "AHRS: EKF3 active",
            "AHRS: External active",
            "AHRS: using recorded origin:{0},{1},{2}",
            "AP_Logger: stuck thread (close)",
            "AP_Logger: stuck thread (disk_space_avail)",
            "AP_Logger: stuck thread (fsync)",
            "AP_Logger: stuck thread (write)",
            "ArduPilot Ready",
            "Barometer {0} calibration complete",
            "Battery {0}: Node change from {1} to {2} for Id {3}",
            "Battery {0}: powering OFF",
            "Battery {0}: powering OFF Retry",
            "Battery {0}: powering ON",
            "Battery {0}: powering ON Retry",
            "CAN_MCAST: starting",
            "Calibrating barometer",
            "Chip erase complete",
            "Chip erase started",
            "CompassLearn: Finished",
            "CompassLearn: Initialised",
            "EKF2 IMU{0} MAG{1} in-flight yaw alignment complete",
            "EKF2 IMU{0} MAG{1} initial yaw alignment complete",
            "EKF2 IMU{0} ext nav yaw alignment complete",
            "EKF2 IMU{0} initial beacon pos D offset = {1} (m)",
            "EKF2 IMU{0} initial pos NE = {1},{2} (m)",
            "EKF2 IMU{0} initial pos NED = {1},{2},{3} (m)",
            "EKF2 IMU{0} is using GPS",
            "EKF2 IMU{0} is using external nav data",
            "EKF2 IMU{0} is using optical flow",
            "EKF2 IMU{0} is using range beacons",
            "EKF2 IMU{0} origin set",
            "EKF2 IMU{0} switching to compass {1}",
            "EKF2 IMU{0} tilt alignment complete",
            "EKF2 IMU{0} yaw aligned to GPS velocity",
            "EKF2 IMU{0} yaw aligned using GPS",
            "ERROR: Failed to save signing key",
            "ERROR: Won't setup signing when armed",
            "Entering DFU mode",
            "Failed to create log directory logs : Disk quota exceeded",
            "Failed to create log directory logs : Input/output error",
            "Failed to create log directory logs : No space left on device",
            "Failed to create log directory logs : Not a directory",
            "Failed to create log directory logs : Operation not permitted",
            "Failed to create log directory logs : Permission denied",
            "Failed to create log directory logs : Read-only file system",
            "Failed to create log directory logs : Too many links",
            "FlowCal: FLOW_FXSCALER={0}, FLOW_FYSCALER={1}",
            "FlowCal: Started",
            "FlowCal: Stopped",
            "FlowCal: failed because no samples",
            "FlowCal: failed because of zero flow rate",
            "FlowCal: no better scalarx:{0} (fit:{1} > orig:{2})",
            "FlowCal: no better scalary:{0} (fit:{1} > orig:{2})",
            "FlowCal: perfect scalarx of 1.0",
            "FlowCal: perfect scalary of 1.0",
            "FlowCal: samples collected",
            "FlowCal: scalarx:{0} fit:{1}",
            "FlowCal: scalarx:{0} fit:{1} too high (>{2})",
            "FlowCal: scalarx:{0} too high (>{1})",
            "FlowCal: scalarx:{0} too low (<{1})",
            "FlowCal: scalary:{0} fit:{1}",
            "FlowCal: scalary:{0} fit:{1} too high (>{2})",
            "FlowCal: scalary:{0} too high (>{1})",
            "FlowCal: scalary:{0} too low (<{1})",
            "FlowCal: timeout",
            "FlowCal: x:{0}% y:{1}%",
            "Forcing logging for watchdog reset",
            "GPS {0}: Attempting to mount disk",
            "GPS {0}: Legacy config unsupported",
            "GPS {0}: Requesting all config (BBR) pos={1}",
            "GPS {0}: Requesting all config (FLASH) pos={1}",
            "GPS {0}: SBF disk is full",
            "GPS {0}: SBF disk is not mounted",
            "GPS {0}: SBF error changed (0x{1}/0x{2})",
            "GPS {0}: SBF is not fully configured ({1}/{2}/{3}/{4})",
            "GPS {0}: specified as DroneCAN1-{1}",
            "GPS {0}: u-blox F9 configuration 0x{1}",
            "GPS {0}: u-blox GNSS settings configuration 0x{1}",
            "GPS {0}: u-blox L5 Enable Disable configuration 0x{1}",
            "GPS {0}: u-blox M10 configuration 0x{1}",
            "GPS {0}: u-blox PVT rate configuration 0x{1}",
            "GPS {0}: u-blox RTK MB configuration 0x{1}",
            "GPS {0}: u-blox SBAS settings configuration 0x{1}",
            "GPS {0}: u-blox TIM TM2 configuration 0x{1}",
            "GPS {0}: u-blox TIMEGPS rate configuration 0x{1}",
            "GPS {0}: u-blox Time mode settings configuration 0x{1}",
            "GPS {0}: u-blox configured",
            "GPS {0}: u-blox dop rate configuration 0x{1}",
            "GPS {0}: u-blox fetching config",
            "GPS {0}: u-blox hw monitor rate configuration 0x{1}",
            "GPS {0}: u-blox hw2 monitor rate configuration 0x{1}",
            "GPS {0}: u-blox identifying signals",
            "GPS {0}: u-blox navigation rate configuration 0x{1}",
            "GPS {0}: u-blox navigation settings configuration 0x{1}",
            "GPS {0}: u-blox posllh rate configuration 0x{1}",
            "GPS {0}: u-blox protocol supports CFG-VALGET/VALSET",
            "GPS {0}: u-blox raw rate configuration 0x{1}",
            "GPS {0}: u-blox resetting to default config",
            "GPS {0}: u-blox saving config",
            "GPS {0}: u-blox solution rate configuration 0x{1}",
            "GPS {0}: u-blox status rate configuration 0x{1}",
            "GPS {0}: u-blox time pulse settings configuration 0x{1}",
            "GPS {0}: u-blox velned rate configuration 0x{1}",
            "GPS {0}: u-blox version configuration 0x{1}",
            "GPS {0}: updating GNSS mode",
            "GPS {0}: was not found",
            "GPS: RTCM parsing for chan {0}",
            "Ground start",
            "Ground start with delay",
            "INS: alloc {0} bytes for ISB (free={1})",
            "INS: unable to initialise driver",
            "Initialising ArduPilot",
            "Logging @SYS/crash_dump.bin",
            "Lua: All directory's disabled see SCR_DIR_DISABLE",
            "Lua: Couldn't allocate a lua state",
            "Lua: Insufficent memory loading {0}",
            "Lua: No scripts to run",
            "Lua: Required SCR_HEAP_SIZE over {0}",
            "Lua: Running {0}",
            "Lua: State memory usage: {0}\n",
            "Lua: Time: {0} Mem: {1} + {2}",
            "Lua: Unable to allocate a heap",
            "Lua: Unable to load the file: cannot open {0}: Cannot allocate memory",
            "Lua: Unable to load the file: cannot open {0}: Input/output error",
            "Lua: Unable to load the file: cannot open {0}: Interrupted system call",
            "Lua: Unable to load the file: cannot open {0}: No such file or directory",
            "Lua: Unable to load the file: cannot open {0}: Permission denied",
            "Lua: Unable to load the file: cannot open {0}: Too many levels of symbolic links",
            "Lua: Unable to load the file: cannot open {0}: Too many open files",
            "Lua: Unable to load the file: cannot open {0}: Too many open files in system",
            "Lua: Unable to load the file: cannot read {0}: Input/output error",
            "Lua: Unable to load the file: cannot read {0}: Interrupted system call",
            "Lua: Unable to load the file: cannot read {0}: Is a directory",
            "Lua: open directory (./scripts) failed",
            "Lua: open directory (/APM/scripts) failed",
            "Lua: {0} did not return a delay (0x{1})",
            "Lua: {0} did not return a function (0x{1})",
            "Lua: {0} exceeded time limit",
            "Lua: {0} returned bad result count ({1})",
            "Mag({0}) good orientation: {1} {2}",
            "Mag({0}) new orientation: {1} was {2} {3}",
            "NET: Gateway {0}",
            "NET: IP      {0}",
            "NET: Initialized",
            "NET: Mask    {0}",
            "NET: backend failed",
            "NET: backend init failed",
            "NET: backend_PPP init failed",
            "No ap_message for mavlink id ({0})",
            "ODID: transmitter OK",
            "PPP[{0}]: error {1}",
            "PPP[{0}]: failed to create link",
            "PPP[{0}]: got addresses",
            "PPP[{0}]: reconnecting",
            "PPP[{0}]: started",
            "Param write denied ({0})",
            "QuadPlane initialised, Frame: DECA/PLUS",
            "QuadPlane initialised, Frame: DECA/X/CW_X",
            "QuadPlane initialised, Frame: DODECAHEXA/PLUS",
            "QuadPlane initialised, Frame: DODECAHEXA/X",
            "QuadPlane initialised, Frame: HEXA/CW_X",
            "QuadPlane initialised, Frame: HEXA/DJI_X",
            "QuadPlane initialised, Frame: HEXA/H",
            "QuadPlane initialised, Frame: HEXA/PLUS",
            "QuadPlane initialised, Frame: HEXA/X",
            "QuadPlane initialised, Frame: OCTA/CW_X",
            "QuadPlane initialised, Frame: OCTA/DJI_X",
            "QuadPlane initialised, Frame: OCTA/H",
            "QuadPlane initialised, Frame: OCTA/I",
            "QuadPlane initialised, Frame: OCTA/PLUS",
            "QuadPlane initialised, Frame: OCTA/V",
            "QuadPlane initialised, Frame: OCTA/X",
            "QuadPlane initialised, Frame: OCTAQUAD/BF_X",
            "QuadPlane initialised, Frame: OCTAQUAD/CW_X",
            "QuadPlane initialised, Frame: OCTAQUAD/CW_X_COR",
            "QuadPlane initialised, Frame: OCTAQUAD/H",
            "QuadPlane initialised, Frame: OCTAQUAD/PLUS",
            "QuadPlane initialised, Frame: OCTAQUAD/V",
            "QuadPlane initialised, Frame: OCTAQUAD/X",
            "QuadPlane initialised, Frame: OCTAQUAD/X_COR",
            "QuadPlane initialised, Frame: OCTAQUAD/X_REV",
            "QuadPlane initialised, Frame: QUAD/ATAIL",
            "QuadPlane initialised, Frame: QUAD/BF_X",
            "QuadPlane initialised, Frame: QUAD/CW_X",
            "QuadPlane initialised, Frame: QUAD/DJI_X",
            "QuadPlane initialised, Frame: QUAD/H",
            "QuadPlane initialised, Frame: QUAD/NYT_PLUS",
            "QuadPlane initialised, Frame: QUAD/NYT_X",
            "QuadPlane initialised, Frame: QUAD/PLUS",
            "QuadPlane initialised, Frame: QUAD/PLUSREV",
            "QuadPlane initialised, Frame: QUAD/V",
            "QuadPlane initialised, Frame: QUAD/VTAIL",
            "QuadPlane initialised, Frame: QUAD/X",
            "QuadPlane initialised, Frame: QUAD/X_REV",
            "QuadPlane initialised, Frame: QUAD/Y4",
            "QuadPlane initialised, Frame: Y6/Y6B",
            "QuadPlane initialised, Frame: Y6/Y6F",
            "QuadPlane initialised, Frame: Y6/default",
            "RangeFinder[{0}]: added DroneCAN node {1} addr {2}",
            "SBF unmounting disk",
            "Saved crash_dump.bin",
            "Scripting: Unable to allocate memory",
            "Scripting: Unable to delete old REPL Cannot allocate memory",
            "Scripting: Unable to delete old REPL Device or resource busy",
            "Scripting: Unable to delete old REPL File name too long",
            "Scripting: Unable to delete old REPL Input/output error",
            "Scripting: Unable to delete old REPL Is a directory",
            "Scripting: Unable to delete old REPL No such file or directory",
            "Scripting: Unable to delete old REPL Not a directory",
            "Scripting: Unable to delete old REPL Operation not permitted",
            "Scripting: Unable to delete old REPL Permission denied",
            "Scripting: Unable to delete old REPL Read-only file system",
            "Scripting: Unable to delete old REPL Too many levels of symbolic links",
            "Scripting: Unable to make new REPL",
            "Scripting: failed to create (./scripts)",
            "Scripting: failed to create (/APM/scripts)",
            "Scripting: failed to start",
            "Scripting: restarted",
            "Scripting: saved checksums",
            "Scripting: stopped",
            "Sending unknown message ({0})",
            "SystemID Parameter Error",
            "TCP[{0}]: bound to {1}:{2}",
            "TCP[{0}]: closed connection",
            "TCP[{0}]: connected to {1}:{2}",
            "TCP[{0}]: connection from {1}:{2}",
            "TCP[{0}]: disconnected",
            "UDP[{0}]: bound to {1}:{2}",
            "UDP[{0}]: connected to {1}:{2}",
            "Unsupported FTP: {0}",
            "VisOdom: yaw shifted {0} to {1} deg",
            "u-blox supports L5 Band",
        };

        internal static string Translate(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw) => MatchRules(autopilot, vehicle, version, hash, severity, raw, BySeverity);

        // Windows SITL messages verified for display only. Some of their resource
        // keys also occur in ReviewedDisplaySpeechKeys for other builds.
        private static class WindowsSitlDisplay
        {
            internal static readonly StatusRule[][] BySeverity = Create();

            private static StatusRule[][] Create()
            {
                var info = new List<StatusRule>();
                var debug = new List<StatusRule>();
                // Plane and QuadPlane both reported FIXED_WING in these builds.
                foreach (var vehicle in new[] { Vehicle.QUADROTOR, Vehicle.HELICOPTER, Vehicle.FIXED_WING, Vehicle.GROUND_ROVER })
                {
                    var family = VehicleFamily(vehicle);
                    var dev = new[] { BuildIndex[(family, 0x04080000u, "f6f7ff25")] };
                    var both = new[] { BuildIndex[(family, 0x04070480u, "87818d91")], dev[0] };
                    Array.Sort(both);

                    info.Add(new StatusRule("GPS (1): probing for u-blox at 230400 baud",
                        "GPS {0}: probing for u-blox at 230400 baud", both, vehicle));
                    info.Add(new StatusRule("GPS (1): detected u-blox", "GPS {0}: detected u-blox", dev, vehicle));
                    info.Add(new StatusRule("EKF3 IMU([01]) initialised", "EKF3 IMU{0} initialised", dev, vehicle));
                    if (vehicle != Vehicle.FIXED_WING)
                    {
                        info.Add(new StatusRule("EKF3 IMU([01]) tilt alignment complete",
                            "EKF3 IMU{0} tilt alignment complete", dev, vehicle));
                        info.Add(new StatusRule("EKF3 IMU([01]) MAG(0) initial yaw alignment complete",
                            "EKF3 IMU{0} MAG{1} initial yaw alignment complete", dev, vehicle));
                    }

                    switch (vehicle)
                    {
                        case Vehicle.QUADROTOR:
                            info.Add(new StatusRule("RC7: SaveWaypoint LOW", "RC7: SaveWaypoint LOW", both, vehicle));
                            break;
                        case Vehicle.HELICOPTER:
                            info.Add(new StatusRule("Frame: HELI", "Frame: HELI", both, vehicle));
                            info.Add(new StatusRule("ArduPilot Ready", "ArduPilot Ready", both, vehicle));
                            info.Add(new StatusRule("RC8: MotorInterlock MIDDLE", "RC8: MotorInterlock MIDDLE", both, vehicle));
                            debug.Add(new StatusRule(@"RCInput: decoding UDP \(Pulses\)",
                                "RCInput: decoding UDP (Pulses)", both, vehicle));
                            break;
                        case Vehicle.FIXED_WING:
                            info.Add(new StatusRule("Airspeed (1) calibrated", "Airspeed {0} calibrated", both, vehicle));
                            break;
                        case Vehicle.GROUND_ROVER:
                            // Same bounded decimal fields as the catalog's Rover/commands.cpp rules.
                            const string latitude = @"(-?(?:(?:[0-9]|[1-8][0-9])\.[0-9]{1,6}|90\.0{1,6}))";
                            const string longitude = @"(-?(?:(?:[0-9]|[1-9][0-9]|1[0-7][0-9])\.[0-9]{1,6}|180\.0{1,6}))";
                            const string altitude = @"(-?(?:0|[1-9][0-9]{0,7})\.[0-9]{1,2})";
                            info.Add(new StatusRule("Set HOME to " + latitude + " " + longitude + " at " + altitude + "m",
                                "Set HOME to {0} {1} at {2}m", both, vehicle));
                            break;
                    }
                }

                var result = new StatusRule[8][];
                for (int i = 0; i < result.Length; i++)
                    result[i] = Array.Empty<StatusRule>();
                result[(int)MAVLink.MAV_SEVERITY.INFO] = info.ToArray();
                result[(int)MAVLink.MAV_SEVERITY.DEBUG] = debug.ToArray();
                return result;
            }
        }

        internal static string TranslateDisplay(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw)
        {
            var text = MatchRules(autopilot, vehicle, version, hash, severity, raw, DisplayRules.BySeverity);
            if (text != null || (version != 0x04070480u && version != 0x04080000u) ||
                (severity != (byte)MAVLink.MAV_SEVERITY.INFO && severity != (byte)MAVLink.MAV_SEVERITY.DEBUG))
                return text;

            return MatchRules(autopilot, vehicle, version, hash, severity, raw, WindowsSitlDisplay.BySeverity);
        }

        private static readonly HashSet<string> ReviewedBarometerSpeechKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "Baro: no sensors found, skipping calibration",
            "Baro: skipping calibration after WDG reset",
        };

        internal static string TranslateReviewedDisplaySpeech(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw)
        {
            if (version < 0x04040000u)
                return null;

            // These two INFO messages come from AP_Baro.cpp in the verified
            // ArduPilot 4.7.3 official builds. Keep the narrower display
            // scope for each message as well as the caller's INFO threshold.
            if (ReviewedBarometerSpeechKeys.Contains(raw))
            {
                if (version != 0x040703ffu || vehicle == Vehicle.SUBMARINE ||
                    severity != (byte)MAVLink.MAV_SEVERITY.INFO || hash?.Length != 8)
                    return null;

                var fingerprint = Encoding.ASCII.GetString(hash);
                if (fingerprint != "d9c5097c" && fingerprint != "7881f752")
                    return null;

                return MatchRules(autopilot, vehicle, version, hash, severity, raw,
                    DisplayRules.BySeverity, ReviewedBarometerSpeechKeys);
            }

            return MatchRules(autopilot, vehicle, version, hash, severity, raw,
                DisplayRules.BySeverity, ReviewedDisplaySpeechKeys);
        }

        private static string MatchRules(Autopilot autopilot, Vehicle vehicle, uint version, byte[] hash,
            byte severity, string raw, StatusRule[][] rules, HashSet<string> allowedKeys = null)
        {
            if (autopilot != Autopilot.ARDUPILOTMEGA || hash?.Length != 8 || severity >= rules.Length ||
                string.IsNullOrEmpty(raw) || raw.Length > 200 ||
                !BuildIndex.TryGetValue((VehicleFamily(vehicle), version, Encoding.ASCII.GetString(hash)), out var build))
                return null;

            foreach (var rule in rules[severity])
            {
                if ((allowedKeys != null && !allowedKeys.Contains(rule.ResourceKey)) ||
                    (rule.VehicleType.HasValue && rule.VehicleType.Value != vehicle) ||
                    Array.BinarySearch(rule.Builds, build) < 0)
                    continue;

                Match match;
                try { match = rule.Pattern.Match(raw); }
                catch (RegexMatchTimeoutException) { return null; }
                if (!match.Success) continue;

                // AP_GPS_SBF reports state.instance + 1 for a physical receiver.
                // The third (blended) GPS cannot own an SBF device. Keep the
                // logging notice on its existing gps_receiver speech rule.
                if (allowedKeys != null &&
                    (rule.ResourceKey.StartsWith("GPS {0}: SBF ", StringComparison.Ordinal) ||
                     rule.ResourceKey == "GPS {0}: Attempting to mount disk") &&
                    match.Groups[1].Value != "1" && match.Groups[1].Value != "2")
                    continue;

                var translated = UiText.Translate(rule.ResourceKey);
                if (translated == rule.ResourceKey) return null;
                var values = new object[match.Groups.Count - 1];
                for (int i = 0; i < values.Length; i++)
                    values[i] = match.Groups[i + 1].Value;
                return string.Format(CultureInfo.InvariantCulture, translated, values);
            }
            return null;
        }

        private static Family VehicleFamily(Vehicle vehicle)
        {
            switch (vehicle)
            {
                case Vehicle.QUADROTOR:
                case Vehicle.COAXIAL:
                case Vehicle.HELICOPTER:
                case Vehicle.HEXAROTOR:
                case Vehicle.OCTOROTOR:
                case Vehicle.TRICOPTER:
                case Vehicle.DODECAROTOR:
                case Vehicle.DECAROTOR:
                case Vehicle.GENERIC_MULTIROTOR:
                    return Family.Copter;
                case Vehicle.FIXED_WING:
                case Vehicle.VTOL_TAILSITTER_DUOROTOR:
                case Vehicle.VTOL_TAILSITTER_QUADROTOR:
                case Vehicle.VTOL_TILTROTOR:
                case Vehicle.VTOL_FIXEDROTOR:
                case Vehicle.VTOL_TAILSITTER:
                case Vehicle.VTOL_TILTWING:
                case Vehicle.VTOL_RESERVED5:
                    return Family.Plane;
                case Vehicle.GROUND_ROVER:
                case Vehicle.SURFACE_BOAT:
                    return Family.Rover;
                case Vehicle.SUBMARINE:
                    return Family.Sub;
                case Vehicle.ANTENNA_TRACKER:
                    return Family.Tracker;
                case Vehicle.AIRSHIP:
                    return Family.Blimp;
                default:
                    return Family.Unknown;
            }
        }
    }
}
