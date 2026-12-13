using System;
using System.Text.RegularExpressions;

namespace MissionPlanner
{
    internal sealed partial class MessageDisplayContext
    {
        // Complete C printf fields from the reviewed fixed PX4 senders.
        private const string CalibrationOrientation = "(?:back|front|left|right|up|down)";
        private const string DecimalWidth0Precision2 = "(?:(?:0|[1-9][0-9]*)|-(?:0|[1-9][0-9]*))\\.[0-9]{2}";
        private const string DecimalWidth0Precision6 = "(?:(?:0|[1-9][0-9]*)|-(?:0|[1-9][0-9]*))\\.[0-9]{6}";
        private const string DecimalWidth5Precision0 = "(?:    [0-9]|   [1-9][0-9]{1}|  [1-9][0-9]{2}| [1-9][0-9]{3}|[1-9][0-9]{4,}|   -[0-9]|  -[1-9][0-9]{1}| -[1-9][0-9]{2}|-[1-9][0-9]{3,})";
        private const string DecimalWidth5Precision1 = "(?:  [0-9]| [1-9][0-9]{1}|[1-9][0-9]{2,}| -[0-9]|-[1-9][0-9]{1,})\\.[0-9]{1}";
        private const string DecimalWidth5Precision2 = "(?: [0-9]|[1-9][0-9]{1,}|-(?:0|[1-9][0-9]*))\\.[0-9]{2}";
        private const string DecimalWidth6Precision2 = "(?:  [0-9]| [1-9][0-9]{1}|[1-9][0-9]{2,}| -[0-9]|-[1-9][0-9]{1,})\\.[0-9]{2}";
        private const string DecimalWidth8Precision4 = "(?:  [0-9]| [1-9][0-9]{1}|[1-9][0-9]{2,}| -[0-9]|-[1-9][0-9]{1,})\\.[0-9]{4}";
        private const string GeneralWidthThree = "(?:  [0-9]| (?:-[0-9]|[1-9][0-9])|-[1-9][0-9]|-?[1-9][0-9]{2,5}|-?(?:0\\.0{0,3}(?:[1-9]|[1-9][0-9]{0,4}[1-9])|[1-9][0-9]{0}\\.[0-9]{0,4}[1-9]|[1-9][0-9]{1}\\.[0-9]{0,3}[1-9]|[1-9][0-9]{2}\\.[0-9]{0,2}[1-9]|[1-9][0-9]{3}\\.[0-9]{0,1}[1-9]|[1-9][0-9]{4}\\.[0-9]{0,0}[1-9])|-?[1-9](?:\\.[0-9]{0,4}[1-9])?e(?:\\+(?:0[6-9]|[1-9][0-9]{1,2})|-(?:0[5-9]|[1-9][0-9]{1,2})))";
        private const string IndexBelow10 = "[0-9]";
        private const string IndexBelow4 = "[0-3]";
        private const string NonnegativeInt = "(?:0|[1-9][0-9]{0,8}|1[0-9]{9}|20[0-9]{8}|21[0-3][0-9]{7}|214[0-6][0-9]{6}|2147[0-3][0-9]{5}|21474[0-7][0-9]{4}|214748[0-2][0-9]{3}|2147483[0-5][0-9]{2}|21474836[0-3][0-9]{1}|214748364[0-6]|2147483647)";
        private const string PendingOrientations = "(?: back)?(?: front)?(?: left)?(?: right)?(?: up)?(?: down)?";
        private const string SignedInt = "(?:(?:0|[1-9][0-9]{0,8}|1[0-9]{9}|20[0-9]{8}|21[0-3][0-9]{7}|214[0-6][0-9]{6}|2147[0-3][0-9]{5}|21474[0-7][0-9]{4}|214748[0-2][0-9]{3}|2147483[0-5][0-9]{2}|21474836[0-3][0-9]{1}|214748364[0-6]|2147483647)|-(?!0)(?:0|[1-9][0-9]{0,8}|1[0-9]{9}|20[0-9]{8}|21[0-3][0-9]{7}|214[0-6][0-9]{6}|2147[0-3][0-9]{5}|21474[0-7][0-9]{4}|214748[0-2][0-9]{3}|2147483[0-5][0-9]{2}|21474836[0-3][0-9]{1}|214748364[0-7]|2147483648))";
        private const string UnsignedInt = "(?:0|[1-9][0-9]{0,8}|[1-3][0-9]{9}|4[0-1][0-9]{8}|42[0-8][0-9]{7}|429[0-3][0-9]{6}|4294[0-8][0-9]{5}|42949[0-5][0-9]{4}|429496[0-6][0-9]{3}|4294967[0-1][0-9]{2}|42949672[0-8][0-9]{1}|429496729[0-4]|4294967295)";
        private const string UnsignedLong = "(?:0|[1-9][0-9]{0,18}|1[0-7][0-9]{18}|18[0-3][0-9]{17}|184[0-3][0-9]{16}|1844[0-5][0-9]{15}|18446[0-6][0-9]{14}|184467[0-3][0-9]{13}|1844674[0-3][0-9]{12}|184467440[0-6][0-9]{10}|1844674407[0-2][0-9]{9}|18446744073[0-6][0-9]{8}|1844674407370[0-8][0-9]{6}|18446744073709[0-4][0-9]{5}|184467440737095[0-4][0-9]{4}|18446744073709550[0-9]{3}|18446744073709551[0-5][0-9]{2}|1844674407370955160[0-9]{1}|1844674407370955161[0-4]|18446744073709551615)";

        private const string ElapsedSeconds = "(?:0|[1-9][0-9]*)\\.[0-9]";
        private const string RcChannel = "(?:[1-9]|1[0-8])";

        private static readonly (uint[] Tags, (byte Severity, Regex Pattern, string Key)[] Formats)[]
            HistoricalPx4FormattedScopes =
        {
            (new uint[]
            {
                0x010000, 0x010001,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[sdlog2\] wrote (" + UnsignedLong + @") msgs, skipped (" + UnsignedLong + @") msgs"),
                    "[sdlog2] wrote {0} msgs, skipped {1} msgs"),
            }),
            (new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[cal\] ERROR: NaN in sphere fit for mag #(" + UnsignedInt + @")"),
                    "[cal] ERROR: NaN in sphere fit for mag #{0}"),
                (2, ExactHistoricalFormat(@"\[cal\] ERROR: failed to get current calibration #(" + UnsignedInt + @")"),
                    "[cal] ERROR: failed to get current calibration #{0}"),
                (2, ExactHistoricalFormat(@"\[cal\] ERROR: missing data, sensor (" + NonnegativeInt + @")"),
                    "[cal] ERROR: missing data, sensor {0}"),
                (2, ExactHistoricalFormat(@"\[cal\] ERROR: unable to open mag device #(" + UnsignedInt + @")"),
                    "[cal] ERROR: unable to open mag device #{0}"),
                (2, ExactHistoricalFormat(@"\[cal\] Mag #(" + UnsignedInt + @") not found, abort"),
                    "[cal] Mag #{0} not found, abort"),
                (2, ExactHistoricalFormat(@"\[cal\] Offset of (" + SignedInt + @") Pascal"),
                    "[cal] Offset of {0} Pascal"),
                (2, ExactHistoricalFormat(@"\[cal\] Unable to reset CAL_GYRO(" + UnsignedInt + @")_ID"),
                    "[cal] Unable to reset CAL_GYRO{0}_ID"),
                (6, ExactHistoricalFormat(@"\[cal\] (" + CalibrationOrientation + @") side calibration: progress <(" + UnsignedInt + @")>"),
                    "[cal] {0} side calibration: progress <{1}>"),
                (6, ExactHistoricalFormat(@"\[cal\] (" + CalibrationOrientation + @") side done, rotate to a different side"),
                    "[cal] {0} side done, rotate to a different side"),
                (6, ExactHistoricalFormat(@"\[cal\] Continue rotation for (" + UnsignedInt + @") seconds"),
                    "[cal] Continue rotation for {0} seconds"),
                (6, ExactHistoricalFormat(@"\[cal\] Create air pressure! \(got (" + SignedInt + @"), wanted: 50 Pa\)"),
                    "[cal] Create air pressure! (got {0}, wanted: 50 Pa)"),
                (6, ExactHistoricalFormat(@"\[cal\] Hold still, measuring (" + CalibrationOrientation + @") side"),
                    "[cal] Hold still, measuring {0} side"),
                (6, ExactHistoricalFormat(@"\[cal\] Positive pressure: OK \((" + SignedInt + @") Pa\)"),
                    "[cal] Positive pressure: OK ({0} Pa)"),
                (6, ExactHistoricalFormat(@"\[cal\] Skipped scale calibration, sensor (" + UnsignedInt + @")"),
                    "[cal] Skipped scale calibration, sensor {0}"),
                (6, ExactHistoricalFormat(@"\[cal\] Unable to reset CAL_MAG(" + UnsignedInt + @")_ID"),
                    "[cal] Unable to reset CAL_MAG{0}_ID"),
                (6, ExactHistoricalFormat(@"\[cal\] mag #(" + UnsignedInt + @") off: x:(" + DecimalWidth0Precision2 + @") y:(" + DecimalWidth0Precision2 + @") z:(" + DecimalWidth0Precision2 + @") Ga"),
                    "[cal] mag #{0} off: x:{1} y:{2} z:{3} Ga"),
                (6, ExactHistoricalFormat(@"\[cal\] mag #(" + UnsignedInt + @") scale: x:(" + DecimalWidth0Precision2 + @") y:(" + DecimalWidth0Precision2 + @") z:(" + DecimalWidth0Precision2 + @")"),
                    "[cal] mag #{0} scale: x:{1} y:{2} z:{3}"),
                (6, ExactHistoricalFormat(@"\[cal\] pending:(" + PendingOrientations + @")"),
                    "[cal] pending:{0}"),
            }),
            (new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301,
                0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501,
                0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700,
                0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901,
                0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03,
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"command denied during calibration: (" + UnsignedInt + @")"),
                    "command denied during calibration: {0}"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[log\] wrote (" + UnsignedLong + @") msgs, skipped (" + UnsignedLong + @") msgs"),
                    "[log] wrote {0} msgs, skipped {1} msgs"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] S_I: (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] S_I: {0} {1} {2} {3} {4} {5}"),
                (6, ExactHistoricalFormat(@"\[lpe\] baro fault, beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] baro fault, beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] baro offs: (" + SignedInt + @") m"),
                    "[lpe] baro offs: {0} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] flow init: quality (" + SignedInt + @")"),
                    "[lpe] flow init: quality {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] gps fault nSat: (" + SignedInt + @") eph: (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] gps fault nSat: {0} eph: {1}"),
                (6, ExactHistoricalFormat(@"\[lpe\] gps fault, beta: (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] gps fault, beta: {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] gps init: lat (" + SignedInt + @"), lon (" + SignedInt + @"), alt (" + SignedInt + @") m"),
                    "[lpe] gps init: lat {0}, lon {1}, alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] home: lat (" + DecimalWidth5Precision0 + @"), lon (" + DecimalWidth5Precision0 + @"), alt (" + DecimalWidth5Precision0 + @")"),
                    "[lpe] home: lat {0}, lon {1}, alt {2}"),
                (6, ExactHistoricalFormat(@"\[lpe\] lidar fault, beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] lidar fault, beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] lidar init: alt (" + SignedInt + @") cm"),
                    "[lpe] lidar init: alt {0} cm"),
                (6, ExactHistoricalFormat(@"\[lpe\] mocap fault, beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] mocap fault, beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] mocap init: (" + DecimalWidth0Precision6 + @"), (" + DecimalWidth0Precision6 + @"), (" + DecimalWidth0Precision6 + @") m"),
                    "[lpe] mocap init: {0}, {1}, {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] r: (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] r: {0} {1} {2} {3} {4} {5}"),
                (6, ExactHistoricalFormat(@"\[lpe\] sonar init: alt (" + SignedInt + @") cm"),
                    "[lpe] sonar init: alt {0} cm"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010602, 0x010603, 0x010604,
                0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01,
                0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00,
                0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] flow fault,  beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] flow fault,  beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] sonar fault,  beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] sonar fault,  beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] vision position fault, beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] vision position fault, beta {0}"),
            }),
            (new uint[]
            {
                0x010101, 0x010102, 0x010103, 0x010200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[cal\] ERROR: Excessive offset for mag #(" + UnsignedInt + @")"),
                    "[cal] ERROR: Excessive offset for mag #{0}"),
            }),
            (new uint[]
            {
                0x010200, 0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404,
                0x010500, 0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604,
                0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[blackbox\] wrote (" + UnsignedLong + @") msgs, skipped (" + UnsignedLong + @") msgs"),
                    "[blackbox] wrote {0} msgs, skipped {1} msgs"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] gps init lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] gps init lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] home lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] home lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] sonar init mean (" + SignedInt + @") cm std (" + SignedInt + @") cm"),
                    "[lpe] sonar init mean {0} cm std {1} cm"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] gps delayed data too old: (" + DecimalWidth8Precision4 + @")"),
                    "[lpe] gps delayed data too old: {0}"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] Lidar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Lidar detected with ID {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] Sonar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Sonar detected with ID {0}"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[blackbox\] stopped \((" + UnsignedLong + @") drops\)"),
                    "[blackbox] stopped ({0} drops)"),
            }),
            (new uint[]
            {
                0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404, 0x010500,
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02,
                0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01,
                0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] baro init (" + SignedInt + @") m std (" + SignedInt + @") cm"),
                    "[lpe] baro init {0} m std {1} cm"),
                (6, ExactHistoricalFormat(@"\[lpe\] flow init: quality (" + SignedInt + @") std (" + SignedInt + @")"),
                    "[lpe] flow init: quality {0} std {1}"),
                (6, ExactHistoricalFormat(@"\[lpe\] lidar fault,  beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] lidar fault,  beta {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] lidar init: mean (" + SignedInt + @") cm stddev (" + SignedInt + @") cm"),
                    "[lpe] lidar init: mean {0} cm stddev {1} cm"),
            }),
            (new uint[]
            {
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01,
                0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01,
                0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[lpe\] baro fault, r (" + DecimalWidth5Precision2 + @") m, beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] baro fault, r {0} m, beta {1}"),
                (2, ExactHistoricalFormat(@"\[lpe\] gps fault (" + GeneralWidthThree + @") (" + GeneralWidthThree + @") (" + GeneralWidthThree + @") (" + GeneralWidthThree + @") (" + GeneralWidthThree + @") (" + GeneralWidthThree + @")"),
                    "[lpe] gps fault {0} {1} {2} {3} {4} {5}"),
            }),
            (new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] delayed data too old: (" + DecimalWidth8Precision4 + @")"),
                    "[lpe] delayed data too old: {0}"),
            }),
            (new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] reinit P \((" + IndexBelow10 + @"), (" + IndexBelow10 + @")\) negative"),
                    "[lpe] reinit P ({0}, {1}) negative"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit P \((" + IndexBelow10 + @"), (" + IndexBelow10 + @")\) not finite"),
                    "[lpe] reinit P ({0}, {1}) not finite"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit x, x\((" + IndexBelow10 + @")\) not finite"),
                    "[lpe] reinit x, x({0}) not finite"),
            }),
            (new uint[]
            {
                0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604, 0x010605,
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802, 0x010900,
                0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02,
                0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02,
                0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01,
                0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] land fault,  beta (" + DecimalWidth5Precision2 + @")"),
                    "[lpe] land fault,  beta {0}"),
            }),
            (new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702, 0x010703,
                0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01,
                0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02,
                0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02,
                0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000,
                0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] delayed data old: (" + DecimalWidth8Precision4 + @")"),
                    "[lpe] delayed data old: {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit x"),
                    "[lpe] reinit x"),
            }),
            (new uint[]
            {
                0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] Downward-facing Lidar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Downward-facing Lidar detected with ID {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] Downward-facing Sonar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Downward-facing Sonar detected with ID {0}"),
            }),
            (new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01,
                0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01,
                0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00,
                0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] Downward-facing Lidar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Downward-facing Lidar detected with ID {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] Downward-facing Sonar detected with ID (" + IndexBelow4 + @")"),
                    "[lpe] Downward-facing Sonar detected with ID {0}"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit P \((" + IndexBelow10 + @"), (" + IndexBelow10 + @")\) negative"),
                    "[lpe] reinit P ({0}, {1}) negative"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit P \((" + IndexBelow10 + @"), (" + IndexBelow10 + @")\) not finite"),
                    "[lpe] reinit P ({0}, {1}) not finite"),
                (6, ExactHistoricalFormat(@"\[lpe\] reinit x, x\((" + IndexBelow10 + @")\) not finite"),
                    "[lpe] reinit x, x({0}) not finite"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[lpe\] global origin init \(gps\) : lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] global origin init (gps) : lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] global origin init \(mocap\) : lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] global origin init (mocap) : lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] global origin init \(parameter\) : lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] global origin init (parameter) : lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] global origin init \(vision\) : lat (" + DecimalWidth6Precision2 + @") lon (" + DecimalWidth6Precision2 + @") alt (" + DecimalWidth5Precision1 + @") m"),
                    "[lpe] global origin init (vision) : lat {0} lon {1} alt {2} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] mocap data invalid\. eph: (" + DecimalWidth0Precision6 + @") epv: (" + DecimalWidth0Precision6 + @")"),
                    "[lpe] mocap data invalid. eph: {0} epv: {1}"),
                (6, ExactHistoricalFormat(@"\[lpe\] mocap position init: (" + DecimalWidth5Precision2 + @"), (" + DecimalWidth5Precision2 + @"), (" + DecimalWidth5Precision2 + @") m std (" + DecimalWidth5Precision2 + @"), (" + DecimalWidth5Precision2 + @"), (" + DecimalWidth5Precision2 + @") m"),
                    "[lpe] mocap position init: {0}, {1}, {2} m std {3}, {4}, {5} m"),
                (6, ExactHistoricalFormat(@"\[lpe\] vision data invalid\. eph: (" + DecimalWidth0Precision6 + @") epv: (" + DecimalWidth0Precision6 + @")"),
                    "[lpe] vision data invalid. eph: {0} epv: {1}"),
                (6, ExactHistoricalFormat(@"\[lpe\] vision position init: (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") m std (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") (" + DecimalWidth5Precision2 + @") m"),
                    "[lpe] vision position init: {0} {1} {2} m std {3} {4} {5} m"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"command denied during calibration: (" + UnsignedInt + @")\t"),
                    "command denied during calibration: {0}\t"),
            }),
            (new uint[]
            {
                0x010000, 0x010001,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"RC SIGNAL LOST \(at t=(" + UnsignedLong + @")ms\)"),
                    "RC SIGNAL LOST (at t={0}ms)"),
                (6, ExactHistoricalFormat(@"RC SIGNAL REGAINED after (" + UnsignedLong + @")ms"),
                    "RC SIGNAL REGAINED after {0}ms"),
            }),
            (new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103, 0x010200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"(" + CalibrationOrientation + @") side already completed"),
                    "{0} side already completed"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"MANUAL CONTROL LOST \(at t=(" + UnsignedLong + @")ms\)"),
                    "MANUAL CONTROL LOST (at t={0}ms)"),
                (6, ExactHistoricalFormat(@"MANUAL CONTROL REGAINED after (" + UnsignedLong + @")ms"),
                    "MANUAL CONTROL REGAINED after {0}ms"),
            }),
            (new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"Manual control regained after (" + UnsignedLong + @")ms"),
                    "Manual control regained after {0}ms"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_MIN < (500)\."),
                    "RC ERROR: RC{0}_MIN < {1}."),
                (6, ExactHistoricalFormat(@"Manual control regained after (" + ElapsedSeconds + @")s"),
                    "Manual control regained after {0}s"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_DZ > (500)\."),
                    "RC ERROR: RC{0}_DZ > {1}."),
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_MAX > (2500)\."),
                    "RC ERROR: RC{0}_MAX > {1}."),
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_TRIM < MIN \((" + SignedInt + @")/(" + SignedInt + @")\)\."),
                    "RC ERROR: RC{0}_TRIM < MIN ({1}/{2})."),
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_TRIM > MAX \((" + SignedInt + @")/(" + SignedInt + @")\)\."),
                    "RC ERROR: RC{0}_TRIM > MAX ({1}/{2})."),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"RC ERROR: RC(" + RcChannel + @")_MIN < (0)\."),
                    "RC ERROR: RC{0}_MIN < {1}."),
                (6, ExactHistoricalFormat(@"Manual control regained after (" + ElapsedSeconds + @")s\t"),
                    "Manual control regained after {0}s\t"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Preflight Fail: RC ERROR: RC(" + RcChannel + @")_DZ > (500)"),
                    "Preflight Fail: RC ERROR: RC{0}_DZ > {1}"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Preflight Fail: RC ERROR: RC(" + RcChannel + @")_MAX > (2500)"),
                    "Preflight Fail: RC ERROR: RC{0}_MAX > {1}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: RC ERROR: RC(" + RcChannel + @")_MIN < (0)"),
                    "Preflight Fail: RC ERROR: RC{0}_MIN < {1}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: RC ERROR: RC(" + RcChannel + @")_TRIM < MIN \((" + SignedInt + @")/(" + SignedInt + @")\)"),
                    "Preflight Fail: RC ERROR: RC{0}_TRIM < MIN ({1}/{2})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: RC ERROR: RC(" + RcChannel + @")_TRIM > MAX \((" + SignedInt + @")/(" + SignedInt + @")\)"),
                    "Preflight Fail: RC ERROR: RC{0}_TRIM > MAX ({1}/{2})"),
            }),
            (new uint[]
            {
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[logger\] Storage full: (0) MiB free\t"),
                    "[logger] Storage full: {0} MiB free\t"),
            }),
            (new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"HIGH VIBRATION! g: ((?:0|-?[1-9][0-9]{0,9})) a: ((?:0|-?[1-9][0-9]{0,9})) m: ((?:0|-?[1-9][0-9]{0,9}))"),
                    "HIGH VIBRATION! g: {0} a: {1} m: {2}"),
            }),
            (new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Accel ([0-3]) clipping, not safe to fly!"),
                    "Accel {0} clipping, not safe to fly!"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): command inconsistency"),
                    "ESC{0}: command inconsistency"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): generic failure - code ((?:[0-9]|[1-9][0-9]|1[0-9]{2}|2[0-4][0-9]|25[0-5]))"),
                    "ESC{0}: generic failure - code {1}"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): motor stuck"),
                    "ESC{0}: motor stuck"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): over RPM"),
                    "ESC{0}: over RPM"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): over current"),
                    "ESC{0}: over current"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): over temperature"),
                    "ESC{0}: over temperature"),
                (2, ExactHistoricalFormat(@"ESC([1-8]): over voltage"),
                    "ESC{0}: over voltage"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Battery ([1-4]) disconnected\. Land now! \t"),
                    "Battery {0} disconnected. Land now! \t"),
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in auto discharging mode! \t"),
                    "Battery {0} is in auto discharging mode! \t"),
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in hot-swap mode! \t"),
                    "Battery {0} is in hot-swap mode! \t"),
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in unknown mode! \t"),
                    "Battery {0} is in unknown mode! \t"),
                (2, ExactHistoricalFormat(@"High wind speed detected \(((?:0|[1-9][0-9]*)\.[0-9]) m/s\), landing advised\t"),
                    "High wind speed detected ({0} m/s), landing advised\t"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Battery ([1-4]): critical temperature\.  \t"),
                    "Battery {0}: critical temperature.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): critical temperature\. Land now! \t"),
                    "Battery {0}: critical temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): near temperature limit\.  \t"),
                    "Battery {0}: near temperature limit.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): near temperature limit\. Land now! \t"),
                    "Battery {0}: near temperature limit. Land now! \t"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Battery ([1-4]): cell fault\.  \t"),
                    "Battery {0}: cell fault.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): cell fault\. Land now! \t"),
                    "Battery {0}: cell fault. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): hardware fault\.  \t"),
                    "Battery {0}: hardware fault.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): hardware fault\. Land now! \t"),
                    "Battery {0}: hardware fault. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): incompatible firmware\.  \t"),
                    "Battery {0}: incompatible firmware.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): incompatible firmware\. Land now! \t"),
                    "Battery {0}: incompatible firmware. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): incompatible model\.  \t"),
                    "Battery {0}: incompatible model.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): incompatible model\. Land now! \t"),
                    "Battery {0}: incompatible model. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over current\.  \t"),
                    "Battery {0}: over current.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over current\. Land now! \t"),
                    "Battery {0}: over current. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over voltage\.  \t"),
                    "Battery {0}: over voltage.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over voltage\. Land now! \t"),
                    "Battery {0}: over voltage. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): under temperature\.  \t"),
                    "Battery {0}: under temperature.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): under temperature\. Land now! \t"),
                    "Battery {0}: under temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): under voltage\.  \t"),
                    "Battery {0}: under voltage.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): under voltage\. Land now! \t"),
                    "Battery {0}: under voltage. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): voltage mismatch\.  \t"),
                    "Battery {0}: voltage mismatch.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): voltage mismatch\. Land now! \t"),
                    "Battery {0}: voltage mismatch. Land now! \t"),
                (2, ExactHistoricalFormat(@"Accel ([0-3]) clipping, not safe to fly!\t"),
                    "Accel {0} clipping, not safe to fly!\t"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in auto discharging mode!\t"),
                    "Battery {0} is in auto discharging mode!\t"),
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in hot-swap mode!\t"),
                    "Battery {0} is in hot-swap mode!\t"),
                (2, ExactHistoricalFormat(@"Battery ([1-4]) is in unknown mode!\t"),
                    "Battery {0} is in unknown mode!\t"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Gyro ([0-3]) clipping, not safe to fly!\t"),
                    "Gyro {0} clipping, not safe to fly!\t"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Distance Sensor ([0-9]) missing"),
                    "Preflight Fail: Distance Sensor {0} missing"),
                (2, ExactHistoricalFormat(@"Preflight Fail: no valid data from distance sensor ([0-9])"),
                    "Preflight Fail: no valid data from distance sensor {0}"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f01, 0x010f02, 0x010f03,
                0x010f04, 0x011001, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Battery ([1-4]) disconnected\t"),
                    "Battery {0} disconnected\t"),
            }),
            (new uint[]
            {
                0x011000, 0x011001, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Battery ([1-4]): failed to arm\.  \t"),
                    "Battery {0}: failed to arm.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): failed to arm\. Land now! \t"),
                    "Battery {0}: failed to arm. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over temperature\.  \t"),
                    "Battery {0}: over temperature.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-4]): over temperature\. Land now! \t"),
                    "Battery {0}: over temperature. Land now! \t"),
            }),
            (new uint[]
            {
                0x011001, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Battery ([1-4]) missing\t"),
                    "Battery {0} missing\t"),
            }),
            (new uint[]
            {
                0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Battery ([1-3]): cell fault\.  \t"),
                    "Battery {0}: cell fault.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): cell fault\. Land now! \t"),
                    "Battery {0}: cell fault. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): failed to arm\.  \t"),
                    "Battery {0}: failed to arm.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): failed to arm\. Land now! \t"),
                    "Battery {0}: failed to arm. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): hardware fault\.  \t"),
                    "Battery {0}: hardware fault.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): hardware fault\. Land now! \t"),
                    "Battery {0}: hardware fault. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): incompatible firmware\.  \t"),
                    "Battery {0}: incompatible firmware.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): incompatible firmware\. Land now! \t"),
                    "Battery {0}: incompatible firmware. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): incompatible model\.  \t"),
                    "Battery {0}: incompatible model.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): incompatible model\. Land now! \t"),
                    "Battery {0}: incompatible model. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over current\.  \t"),
                    "Battery {0}: over current.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over current\. Land now! \t"),
                    "Battery {0}: over current. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over temperature\.  \t"),
                    "Battery {0}: over temperature.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over temperature\. Land now! \t"),
                    "Battery {0}: over temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over voltage\.  \t"),
                    "Battery {0}: over voltage.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): over voltage\. Land now! \t"),
                    "Battery {0}: over voltage. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): under temperature\.  \t"),
                    "Battery {0}: under temperature.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): under temperature\. Land now! \t"),
                    "Battery {0}: under temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): under voltage\.  \t"),
                    "Battery {0}: under voltage.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): under voltage\. Land now! \t"),
                    "Battery {0}: under voltage. Land now! \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): voltage mismatch\.  \t"),
                    "Battery {0}: voltage mismatch.  \t"),
                (0, ExactHistoricalFormat(@"Battery ([1-3]): voltage mismatch\. Land now! \t"),
                    "Battery {0}: voltage mismatch. Land now! \t"),
                (2, ExactHistoricalFormat(@"Battery ([1-3]) missing\t"),
                    "Battery {0} missing\t"),
            }),
            (new uint[]
            {
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Battery ([1-3]) disconnected\t"),
                    "Battery {0} disconnected\t"),
            }),
            (new uint[]
            {
                0x010000, 0x010001,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[sdlog2\] failed opening: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[sdlog2] failed opening: {0}"),
                (6, ExactHistoricalFormat(@"\[sdlog2\] log dir: (/fs/microsd/log/(?:sess(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])))"),
                    "[sdlog2] log dir: {0}"),
                (6, ExactHistoricalFormat(@"\[sdlog2\] starting: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[sdlog2] starting: {0}"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[log\] failed: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[log] failed: {0}"),
                (6, ExactHistoricalFormat(@"\[log\] log dir: (/fs/microsd/log/(?:sess(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])))"),
                    "[log] log dir: {0}"),
                (6, ExactHistoricalFormat(@"\[log\] start: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[log] start: {0}"),
            }),
            (new uint[]
            {
                0x010200, 0x010301, 0x010303, 0x010304, 0x010401, 0x010402, 0x010403, 0x010404,
                0x010500, 0x010501, 0x010502, 0x010504, 0x010505, 0x010602, 0x010603, 0x010604,
                0x010605, 0x010700, 0x010701, 0x010702, 0x010703, 0x010800, 0x010801, 0x010802,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"\[blackbox\] failed: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[blackbox] failed: {0}"),
                (6, ExactHistoricalFormat(@"\[blackbox\] (/fs/microsd/log/(?:sess(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])))"),
                    "[blackbox] {0}"),
                (6, ExactHistoricalFormat(@"\[blackbox\] recording: ((?:log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))\.px4log)"),
                    "[blackbox] recording: {0}"),
            }),
            (new uint[]
            {
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[logger\] file: (/fs/microsd/log/sess(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})/log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})\.ulg)"),
                    "[logger] file: {0}"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[logger\] (/fs/microsd/log/(?:sess(?:[0-9]{3}|(?:[1-9][0-9]{3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5]))/log(?:00[1-9]|0[1-9][0-9]|[1-9][0-9]{2})|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])/(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))(?:_replayed)?\.ulg)"),
                    "[logger] {0}"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[logger\] (/fs/microsd/log/(?:sess(?:[0-9]{3}|(?:[1-9][0-9]{3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5]))/log[1-9][0-9]{2}|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])/(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))(?:_replayed)?\.ulg[c]?)\t"),
                    "[logger] {0}\t"),
            }),
            (new uint[]
            {
                0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[logger\] (/fs/microsd/log/(?:sess(?:[0-9]{3}|(?:[1-9][0-9]{3}|[1-5][0-9]{4}|6[0-4][0-9]{3}|65[0-4][0-9]{2}|655[0-2][0-9]|6553[0-5]))/log[1-9][0-9]{2}|[0-9]{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12][0-9]|3[01])/(?:[01][0-9]|2[0-3])_[0-5][0-9]_(?:[0-5][0-9]|60))(?:_replayed)?\.ulg[e]?)\t"),
                    "[logger] {0}\t"),
            }),
            (new uint[]
            {
                0x010000, 0x010001,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"\[cmd\] home: (-?(?:(?:[0-9]|[1-8][0-9])\.[0-9]{7}|90\.0000000)), (-?(?:(?:[0-9]|[1-9][0-9]|1[0-7][0-9])\.[0-9]{7}|180\.0000000)), (-?(?:0|[1-9][0-9]*)\.[0-9]{2})"),
                    "[cmd] home: {0}, {1}, {2}"),
            }),
            (new uint[]
            {
                0x010000, 0x010001, 0x010100, 0x010101, 0x010102, 0x010103,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"home: (-?(?:(?:[0-9]|[1-8][0-9])\.[0-9]{7}|90\.0000000)), (-?(?:(?:[0-9]|[1-9][0-9]|1[0-7][0-9])\.[0-9]{7}|180\.0000000)), (-?(?:0|[1-9][0-9]*)\.[0-9]{2})"),
                    "home: {0}, {1}, {2}"),
            }),
            (new uint[]
            {
                0x010100, 0x010101, 0x010102, 0x010103, 0x010200, 0x010301, 0x010303, 0x010304,
                0x010401, 0x010402, 0x010403, 0x010404, 0x010500, 0x010501, 0x010502, 0x010504,
                0x010505, 0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"Home position: (-?(?:(?:[0-9]|[1-8][0-9])\.[0-9]{7}|90\.0000000)), (-?(?:(?:[0-9]|[1-9][0-9]|1[0-7][0-9])\.[0-9]{7}|180\.0000000)), (-?(?:0|[1-9][0-9]*)\.[0-9]{2})"),
                    "Home position: {0}, {1}, {2}"),
            }),
            (new uint[]
            {
                0x010900, 0x010901, 0x010902, 0x010a00, 0x010a01, 0x010a02,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"ASPD DATA FAULTY  - stopping use, RTL in ([1-9][0-9]{0,3}) sec"),
                    "ASPD DATA FAULTY  - stopping use, RTL in {0} sec"),
                (2, ExactHistoricalFormat(@"ASPD DATA MISSING - stopping use, RTL in ([1-9][0-9]{0,3}) sec"),
                    "ASPD DATA MISSING - stopping use, RTL in {0} sec"),
            }),
            (new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03, 0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"Preflight Advice: Accel ([0-3]) inconsistent - Check Cal"),
                    "Preflight Advice: Accel {0} inconsistent - Check Cal"),
            }),
            (new uint[]
            {
                0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002,
                0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Septentrio: Baud rate ((?!(?:0|38400|57600|115200|230400|460800|500000|576000|921600|1000000|1500000) is unsupported)(?:0|-?[1-9][0-9]{0,9})) is unsupported, falling back to default (230400)"),
                    Px4SeptentrioBaudKey),
            }),
            (new uint[]
            {
                0x010f04, 0x011002,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Preflight Fail: Accel ([0-3]) inconsistent - check cal"),
                    "Preflight Fail: Accel {0} inconsistent - check cal"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Accel ([0-3]) uncalibrated"),
                    "Preflight Fail: Accel {0} uncalibrated"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Accel Sensor ([0-3]) missing"),
                    "Preflight Fail: Accel Sensor {0} missing"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Compass ([0-3]) fault"),
                    "Preflight Fail: Compass {0} fault"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Compass ([0-3]) uncalibrated"),
                    "Preflight Fail: Compass {0} uncalibrated"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Compass Sensor ([0-3]) missing"),
                    "Preflight Fail: Compass Sensor {0} missing"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Compasses ((?:[0-9]|[1-9][0-9]|1[0-7][0-9]|180))° inconsistent"),
                    "Preflight Fail: Compasses {0}° inconsistent"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (0) compass \(required: (1)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (0) compass \(required: (2)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (0) compass \(required: (3)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (0) compass \(required: (4)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (1) compass \(required: (2)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (1) compass \(required: (3)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (1) compass \(required: (4)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (2) compass \(required: (3)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (2) compass \(required: (4)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Found (3) compass \(required: (4)\)"),
                    "Preflight Fail: Found {0} compass (required: {1})"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Gyro ([0-3]) inconsistent - check cal"),
                    "Preflight Fail: Gyro {0} inconsistent - check cal"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Gyro ([0-3]) uncalibrated"),
                    "Preflight Fail: Gyro {0} uncalibrated"),
                (2, ExactHistoricalFormat(@"Preflight Fail: Gyro Sensor ([0-3]) missing"),
                    "Preflight Fail: Gyro Sensor {0} missing"),
                (2, ExactHistoricalFormat(@"Preflight Fail: No valid data from Accel ([0-3])"),
                    "Preflight Fail: No valid data from Accel {0}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: No valid data from Baro ([0-3])"),
                    "Preflight Fail: No valid data from Baro {0}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: No valid data from Compass ([0-3])"),
                    "Preflight Fail: No valid data from Compass {0}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: No valid data from Gyro ([0-3])"),
                    "Preflight Fail: No valid data from Gyro {0}"),
                (2, ExactHistoricalFormat(@"Preflight Fail: barometer ([0-3]) missing"),
                    "Preflight Fail: barometer {0} missing"),
            }),
            (new uint[]
            {
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Motor failure: Motor ((?:[1-9]|1[0-2])) overcurrent detected"),
                    "Motor failure: Motor {0} overcurrent detected"),
                (2, ExactHistoricalFormat(@"Motor failure: Motor ((?:[1-9]|1[0-2])) undercurrent detected"),
                    "Motor failure: Motor {0} undercurrent detected"),
                (4, ExactHistoricalFormat(@"CAN node (10[0-5]) blocked by MAV camera \(reassign ID\)\t"),
                    "CAN node {0} blocked by MAV camera (reassign ID)\t"),
                (4, ExactHistoricalFormat(@"MAVLink signing: SETUP_SIGNING for ((?:[0-9]|[1-9][0-9]|1[0-9]{2}|2[0-4][0-9]|25[0-5]))/((?:[0-9]|[1-9][0-9]|1[0-9]{2}|2[0-4][0-9]|25[0-5])) not forwarded"),
                    "MAVLink signing: SETUP_SIGNING for {0}/{1} not forwarded"),
            }),
            (new uint[]
            {
                0x010a00, 0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00,
                0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"((?=ESC)(?:ESC1 )?(?:ESC2 )?(?:ESC3 )?(?:ESC4 )?(?:ESC5 )?(?:ESC6 )?(?:ESC7 )?(?:ESC8 )?)offline"),
                    "{0}offline"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03,
            }, new (byte, Regex, string)[]
            {
                (6, ExactHistoricalFormat(@"Armed by RC \(switch\)"),
                    "Armed by RC (switch)"),
                (6, ExactHistoricalFormat(@"Armed by RC"),
                    "Armed by RC"),
                (6, ExactHistoricalFormat(@"Armed by auto preflight disarming"),
                    "Armed by auto preflight disarming"),
                (6, ExactHistoricalFormat(@"Armed by external command"),
                    "Armed by external command"),
                (6, ExactHistoricalFormat(@"Armed by failure detector"),
                    "Armed by failure detector"),
                (6, ExactHistoricalFormat(@"Armed by internal command"),
                    "Armed by internal command"),
                (6, ExactHistoricalFormat(@"Armed by kill-switch"),
                    "Armed by kill-switch"),
                (6, ExactHistoricalFormat(@"Armed by landing"),
                    "Armed by landing"),
                (6, ExactHistoricalFormat(@"Armed by lockdown"),
                    "Armed by lockdown"),
                (6, ExactHistoricalFormat(@"Armed by safety button"),
                    "Armed by safety button"),
                (6, ExactHistoricalFormat(@"Armed by shutdown request"),
                    "Armed by shutdown request"),
                (6, ExactHistoricalFormat(@"Disarmed by RC \(switch\)"),
                    "Disarmed by RC (switch)"),
                (6, ExactHistoricalFormat(@"Disarmed by RC"),
                    "Disarmed by RC"),
                (6, ExactHistoricalFormat(@"Disarmed by auto preflight disarming"),
                    "Disarmed by auto preflight disarming"),
                (6, ExactHistoricalFormat(@"Disarmed by external command"),
                    "Disarmed by external command"),
                (6, ExactHistoricalFormat(@"Disarmed by failure detector"),
                    "Disarmed by failure detector"),
                (6, ExactHistoricalFormat(@"Disarmed by internal command"),
                    "Disarmed by internal command"),
                (6, ExactHistoricalFormat(@"Disarmed by kill-switch"),
                    "Disarmed by kill-switch"),
                (6, ExactHistoricalFormat(@"Disarmed by landing"),
                    "Disarmed by landing"),
                (6, ExactHistoricalFormat(@"Disarmed by lockdown"),
                    "Disarmed by lockdown"),
                (6, ExactHistoricalFormat(@"Disarmed by safety button"),
                    "Disarmed by safety button"),
                (6, ExactHistoricalFormat(@"Disarmed by shutdown request"),
                    "Disarmed by shutdown request"),
            }),
            (new uint[]
            {
                0x010b00, 0x010b01, 0x010b02, 0x010b03, 0x010c00, 0x010c01, 0x010c02, 0x010c03,
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"((?:1(?= config error for)|(?:[2-9]|[1-8][0-9]|90)(?= config errors for))) config errors? for ((?:1(?= RC channel\.)|(?:[2-9]|1[0-8])(?= RC channels\.))) RC channels?\."),
                    "{0} config errors for {1} RC channels."),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"((?=ESC)(?:ESC1 )?(?:ESC2 )?(?:ESC3 )?(?:ESC4 )?(?:ESC5 )?(?:ESC6 )?(?:ESC7 )?(?:ESC8 )?)offline\. Land now!\t"),
                    "{0}offline. Land now!\t"),
                (2, ExactHistoricalFormat(@"((?=ESC)(?:ESC1 )?(?:ESC2 )?(?:ESC3 )?(?:ESC4 )?(?:ESC5 )?(?:ESC6 )?(?:ESC7 )?(?:ESC8 )?)offline\. \t"),
                    "{0}offline. \t"),
            }),
            (new uint[]
            {
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"((?=ESC)(?:ESC1 )?(?:ESC2 )?(?:ESC3 )?(?:ESC4 )?(?:ESC5 )?(?:ESC6 )?(?:ESC7 )?(?:ESC8 )?(?:ESC9 )?(?:ESC10 )?(?:ESC11 )?(?:ESC12 )?)offline\. Land now!\t"),
                    "{0}offline. Land now!\t"),
                (2, ExactHistoricalFormat(@"((?=ESC)(?:ESC1 )?(?:ESC2 )?(?:ESC3 )?(?:ESC4 )?(?:ESC5 )?(?:ESC6 )?(?:ESC7 )?(?:ESC8 )?(?:ESC9 )?(?:ESC10 )?(?:ESC11 )?(?:ESC12 )?)offline\. \t"),
                    "{0}offline. \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over RPM\. Reduce throttle \t"),
                    "ESC{0}: over RPM. Reduce throttle \t"),
            }),
            (new uint[]
            {
                0x010602, 0x010603, 0x010604, 0x010605, 0x010700, 0x010701, 0x010702,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Accel #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TOUT)?(?: ECNT)?(?: EDNST)?)!"),
                    "Accel #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Baro #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TOUT)?(?: ECNT)?(?: EDNST)?)!"),
                    "Baro #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Gyro #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TOUT)?(?: ECNT)?(?: EDNST)?)!"),
                    "Gyro #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Mag #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TOUT)?(?: ECNT)?(?: EDNST)?)!"),
                    "Mag #{0} fail: {1}!"),
            }),
            (new uint[]
            {
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Baro #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Baro #{0} fail: {1}!"),
            }),
            (new uint[]
            {
                0x010703, 0x010800, 0x010801, 0x010802, 0x010900, 0x010901, 0x010902, 0x010a00,
                0x010a01, 0x010a02, 0x010b00, 0x010b01, 0x010b02, 0x010b03,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Accel #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Accel #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Gyro #([0-2]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Gyro #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Mag #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Mag #{0} fail: {1}!"),
            }),
            (new uint[]
            {
                0x010c00, 0x010c01, 0x010c02, 0x010c03,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Accel #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Accel #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"Gyro #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "Gyro #{0} fail: {1}!"),
                (0, ExactHistoricalFormat(@"MAG #([0-3]) failed: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!"),
                    "MAG #{0} failed: {1}!"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"ESC([1-8]): control failure\.  \t"),
                    "ESC{0}: control failure.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): control failure\. Land now! \t"),
                    "ESC{0}: control failure. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): critical temperature\.  \t"),
                    "ESC{0}: critical temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): critical temperature\. Land now! \t"),
                    "ESC{0}: critical temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): hardware failure\.  \t"),
                    "ESC{0}: hardware failure.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): hardware failure\. Land now! \t"),
                    "ESC{0}: hardware failure. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor critical temperature\.  \t"),
                    "ESC{0}: motor critical temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor critical temperature\. Land now! \t"),
                    "ESC{0}: motor critical temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor over temperature\.  \t"),
                    "ESC{0}: motor over temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor over temperature\. Reduce throttle \t"),
                    "ESC{0}: motor over temperature. Reduce throttle \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor stall\.  \t"),
                    "ESC{0}: motor stall.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): motor stall\. Land now! \t"),
                    "ESC{0}: motor stall. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over RPM\.  \t"),
                    "ESC{0}: over RPM.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over RPM\. Land now! \t"),
                    "ESC{0}: over RPM. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over current\.  \t"),
                    "ESC{0}: over current.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over current\. Land now! \t"),
                    "ESC{0}: over current. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over temperature\.  \t"),
                    "ESC{0}: over temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over temperature\. Reduce throttle \t"),
                    "ESC{0}: over temperature. Reduce throttle \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over voltage\.  \t"),
                    "ESC{0}: over voltage.  \t"),
                (0, ExactHistoricalFormat(@"ESC([1-8]): over voltage\. Land now! \t"),
                    "ESC{0}: over voltage. Land now! \t"),
            }),
            (new uint[]
            {
                0x010d00, 0x010d01, 0x010d02, 0x010d03, 0x010e00, 0x010e01, 0x010e02, 0x010e03,
                0x010e04, 0x010f00, 0x010f01, 0x010f02, 0x010f03, 0x010f04, 0x011000, 0x011001,
                0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"Accel #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!\t"),
                    "Accel #{0} fail: {1}!\t"),
                (0, ExactHistoricalFormat(@"BARO #([0-3]) failed: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!\t"),
                    "BARO #{0} failed: {1}!\t"),
                (0, ExactHistoricalFormat(@"Gyro #([0-3]) fail: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!\t"),
                    "Gyro #{0} fail: {1}!\t"),
                (0, ExactHistoricalFormat(@"MAG #([0-3]) failed: ((?= )(?: OFF)?(?: STALE)?(?: TIMEOUT)?(?: ERR CNT)?(?: ERR DNST)?)!\t"),
                    "MAG #{0} failed: {1}!\t"),
            }),
            // PX4 1.14–1.17 reports up to eight ESCs in channel order.
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"((?:ESC(?:[1-9]|1[0-2]) ){1,8})offline\. Land now!\t"),
                    "{0}offline. Land now!\t"),
                (2, ExactHistoricalFormat(@"((?:ESC(?:[1-9]|1[0-2]) ){1,8})offline\. \t"),
                    "{0}offline. \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over RPM\. Land now! \t"),
                    "ESC{0}: over RPM. Land now! \t"),
            }),
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100,
                0x011200,
            }, new (byte, Regex, string)[]
            {
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): control failure\.  \t"),
                    "ESC{0}: control failure.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): control failure\. Land now! \t"),
                    "ESC{0}: control failure. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): critical temperature\.  \t"),
                    "ESC{0}: critical temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): critical temperature\. Land now! \t"),
                    "ESC{0}: critical temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): hardware failure\.  \t"),
                    "ESC{0}: hardware failure.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): hardware failure\. Land now! \t"),
                    "ESC{0}: hardware failure. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor critical temperature\.  \t"),
                    "ESC{0}: motor critical temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor critical temperature\. Land now! \t"),
                    "ESC{0}: motor critical temperature. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor over temperature\.  \t"),
                    "ESC{0}: motor over temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor over temperature\. Reduce throttle \t"),
                    "ESC{0}: motor over temperature. Reduce throttle \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor stall\.  \t"),
                    "ESC{0}: motor stall.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): motor stall\. Land now! \t"),
                    "ESC{0}: motor stall. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over RPM\.  \t"),
                    "ESC{0}: over RPM.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over current\.  \t"),
                    "ESC{0}: over current.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over current\. Land now! \t"),
                    "ESC{0}: over current. Land now! \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over temperature\.  \t"),
                    "ESC{0}: over temperature.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over temperature\. Reduce throttle \t"),
                    "ESC{0}: over temperature. Reduce throttle \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over voltage\.  \t"),
                    "ESC{0}: over voltage.  \t"),
                (0, ExactHistoricalFormat(@"ESC((?:[1-9]|1[0-2])): over voltage\. Land now! \t"),
                    "ESC{0}: over voltage. Land now! \t"),
            }),
            // DistanceSensorChecks uses the newer data wording in 1.17 and 1.18.
            (new uint[] { 0x011100, 0x011200 }, new (byte, Regex, string)[]
            {
                (2, Px4MissingDistanceSensor.Pattern, Px4MissingDistanceSensor.Key),
                (2, Px4InvalidDistanceSensorData.Pattern, Px4InvalidDistanceSensorData.Key),
            }),
            // Commander emits CRITICAL with three fractional digits and a trailing tab.
            (new uint[]
            {
                0x010e00, 0x010e01, 0x010e02, 0x010e03, 0x010e04, 0x010f00, 0x010f01, 0x010f02,
                0x010f03, 0x010f04, 0x011000, 0x011001, 0x011002, 0x011100, 0x011200,
            }, new (byte, Regex, string)[]
            {
                (2, ExactHistoricalFormat(@"Unsupported ARM_DISARM param: (-?(?:0|[1-9][0-9]*)\.[0-9]{3})\t"),
                    "Unsupported ARM_DISARM param: {0}\t"),
            }),
        };

        private static Regex ExactHistoricalFormat(string pattern)
            => new Regex(@"\A" + pattern + @"\z", RegexOptions.CultureInvariant);

        private static bool IsSharedPx4HealthFormat(string key)
        {
            // Modern entries in this battery group come from Commander BatteryChecks.
            if (key.StartsWith("Battery {0}", StringComparison.Ordinal))
                return true;

            switch (key)
            {
                case "Preflight Fail: Accel {0} inconsistent - check cal":
                case "Preflight Fail: Accel {0} uncalibrated":
                case "Preflight Fail: Accel Sensor {0} missing":
                case "Preflight Fail: No valid data from Accel {0}":
                case "Preflight Fail: Gyro {0} inconsistent - check cal":
                case "Preflight Fail: Gyro {0} uncalibrated":
                case "Preflight Fail: Gyro Sensor {0} missing":
                case "Preflight Fail: No valid data from Gyro {0}":
                case "Preflight Fail: Compass {0} fault":
                case "Preflight Fail: Compass {0} uncalibrated":
                case "Preflight Fail: Compass Sensor {0} missing":
                case "Preflight Fail: No valid data from Compass {0}":
                case "Preflight Fail: Compasses {0}° inconsistent":
                case "Preflight Fail: Found {0} compass (required: {1})":
                case "Preflight Fail: No valid data from Baro {0}":
                case "Preflight Fail: barometer {0} missing":
                case "Preflight Fail: Distance Sensor {0} missing":
                case "Preflight Fail: No valid distance sensor {0} data":
                case "Preflight Fail: no valid data from distance sensor {0}":
                    return true;
                default:
                    return false;
            }
        }

        // PX4 v1.16.0 (6ea3539157): Commander airspeed_calibration.cpp and
        // calibration_messages.h. The 2 in the start banner is the protocol version.
        private static readonly (Regex Pattern, string Key)[] Px416AirspeedCalibration =
        {
            (ExactHistoricalFormat(@"\[cal\] Offset of (" + SignedInt + @") Pascal"), "[cal] Offset of {0} Pascal"),
            (ExactHistoricalFormat(@"\[cal\] Create air pressure! \(got (" + SignedInt + @"), wanted: 50 Pa\)"),
                "[cal] Create air pressure! (got {0}, wanted: 50 Pa)"),
            (ExactHistoricalFormat(@"\[cal\] Positive pressure: OK \((" + SignedInt + @") Pa\)"),
                "[cal] Positive pressure: OK ({0} Pa)"),
        };

        private static readonly Regex Px416CalibrationProgress =
            ExactHistoricalFormat(@"\[cal\] progress <(0|[1-9][0-9]?|100)>");

        private static Func<string> Px416StatusListTranslation(State state, string raw, byte severity)
        {
            if (state.Version != Px4Release1160 || !IsEarlierPx4DiagnosticSource(state))
                return null;

            bool plane = state.HeartbeatType == (byte)MAVLink.MAV_TYPE.FIXED_WING;
            if (severity == (byte)MAVLink.MAV_SEVERITY.CRITICAL)
            {
                if (raw == "Failsafe activated\t" || raw == "Preflight Fail: Attitude failure (roll)" ||
                    (plane && (raw == Px4LegacyAirspeedTooHigh || raw == "[cal] Ensure sensor is not measuring wind" ||
                               raw == "[cal] Blow into front of pitot without touching")))
                    return () => IsEarlierPx4DiagnosticSource(state) ? ReviewedLiteral(raw) : null;
                return null;
            }

            if (severity != (byte)MAVLink.MAV_SEVERITY.INFO)
                return null;
            if (raw.StartsWith("[logger] ", StringComparison.Ordinal))
                return Px4LogFileReplayTranslation(state, raw);
            if (!raw.StartsWith("[cal] ", StringComparison.Ordinal))
                return null;

            // Progress is common to several calibrations. Do not infer a sensor.
            var progress = Px416CalibrationProgress.Match(raw);
            if (progress.Success)
            {
                var render = ReviewedNumericFormat("[cal] progress <{0}>", progress);
                return () => IsEarlierPx4DiagnosticSource(state) ? render() : null;
            }
            if (!plane)
                return null;
            if (raw == "[cal] calibration started: 2 airspeed" || raw == "[cal] calibration done: airspeed")
                return () => IsEarlierPx4DiagnosticSource(state) ? ReviewedLiteral(raw) : null;

            foreach (var rule in Px416AirspeedCalibration)
            {
                var match = rule.Pattern.Match(raw);
                if (!match.Success) continue;
                var render = ReviewedNumericFormat(rule.Key, match);
                return () => IsEarlierPx4DiagnosticSource(state) ? render() : null;
            }
            return null;
        }

        private static Func<string> HistoricalPx4FormattedReplayTranslation(State state, string raw, byte severity)
        {
            var status = Px416StatusListTranslation(state, raw, severity);
            if (status != null) return status;

            bool sharedHealthOnly = !IsEarlierPx4DiagnosticSource(state);
            var translation = HistoricalPx4FormattedText(HistoricalPx4SourceTag(state.Version), raw, severity, sharedHealthOnly);
            if (translation == null)
                return null;
            return () => (sharedHealthOnly ? IsPx4SharedHealthDisplaySource(state) : IsEarlierPx4DiagnosticSource(state))
                ? translation() : null;
        }

        private static Func<string> HistoricalPx4FormattedText(uint tag, string raw, byte severity, bool sharedHealthOnly = false)
        {
            foreach (var scope in HistoricalPx4FormattedScopes)
            {
                if (Array.IndexOf(scope.Tags, tag) < 0)
                    continue;

                foreach (var format in scope.Formats)
                {
                    if (format.Severity != severity || (sharedHealthOnly && !IsSharedPx4HealthFormat(format.Key)))
                        continue;

                    var match = format.Pattern.Match(raw);
                    if (match.Success)
                    {
                        // The sender formats a signed int. The lexical rule also excludes supported rates.
                        return format.Key == Px4SeptentrioBaudKey
                            ? Px4SeptentrioBaudTranslation(raw)
                            : ReviewedNumericFormat(format.Key, match);
                    }
                }
            }
            return null;
        }
    }
}
