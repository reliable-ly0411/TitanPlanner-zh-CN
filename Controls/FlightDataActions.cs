using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.Controls
{
    public partial class FlightDataActions : UserControl
    {
        private const int MinGroupBoxWidth = 350;
        private const int GroupBoxHeight = 154;

        public FlightDataActions()
        {
            InitializeComponent();
#if !LIB
            SidebarTouchScroll.Attach(scrollPanel, scrollPanel, mainFlowLayout,
                grpCommand, tableCommand, grpSetpoints, tableSetpoints, grpTools, tableTools,
                grpAux, tableAux, grpPayload, tablePayload, grpServos, flowServos, grpRelays, flowRelays);
#endif
            ConfigureCommandDisplay(cmbAction);
            ConfigureCommandDisplay(cmbModes);
            CreateAuxRows();
            CreateServoRows();
            scrollPanel.Resize += ScrollPanel_Resize;
        }

        public static string DisplayCommandLabel(string raw)
        {
            var translated = UiText.Translate(raw);
            return translated == raw ? raw : translated + " (" + raw + ")";
        }

        // Paint bilingual labels without changing Text/SelectedValue used by command handlers.
        private static void ConfigureCommandDisplay(ComboBox combo)
        {
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Math.Max(combo.ItemHeight, combo.Font.Height + 6);
            combo.DrawItem += (sender, e) =>
            {
                e.DrawBackground();
                if (e.Index >= 0 && e.Index < combo.Items.Count)
                {
                    var raw = combo.GetItemText(combo.Items[e.Index]);
                    var label = DisplayCommandLabel(raw);
                    TextRenderer.DrawText(e.Graphics, label, combo.Font, e.Bounds, e.ForeColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                e.DrawFocusRectangle();
            };
            combo.DropDown += (sender, e) =>
            {
                var width = combo.Width;
                foreach (var item in combo.Items)
                {
                    var raw = combo.GetItemText(item);
                    var label = DisplayCommandLabel(raw);
                    width = Math.Max(width, TextRenderer.MeasureText(label, combo.Font).Width + 30);
                }
                combo.DropDownWidth = Math.Min(width, Screen.FromControl(combo).WorkingArea.Width);
            };
        }

        private void ScrollPanel_Resize(object sender, EventArgs e)
        {
            UpdateGroupBoxWidths();
        }

        private void UpdateGroupBoxWidths()
        {
            if (scrollPanel == null) return;

            // Account for vertical scrollbar if visible
            int scrollBarWidth = scrollPanel.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
            int availableWidth = GetVisibleActionsWidth() - scrollBarWidth - mainFlowLayout.Padding.Horizontal;

            // FlowLayoutPanel default margin is 3 on each side = 6 total per control
            int marginPerBox = 6;

            // Calculate how many boxes fit per row at minimum width
            int boxesPerRow = Math.Max(1, availableWidth / (MinGroupBoxWidth + marginPerBox));
            if (boxesPerRow > 4) boxesPerRow = 4;

            // Calculate the width for each box to fill the row
            int boxWidth = (availableWidth / boxesPerRow) - marginPerBox;
            boxWidth = Math.Max(boxWidth, MinGroupBoxWidth);

            grpCommand.Width = boxWidth;
            grpCommand.Height = GroupBoxHeight;
            grpSetpoints.Width = boxWidth;
            grpSetpoints.Height = GroupBoxHeight;
            grpTools.Width = boxWidth;
            grpTools.Height = GroupBoxHeight;
            int auxiliaryWidth = Math.Max(0, availableWidth - grpAux.Margin.Horizontal);
            grpAux.Width = Math.Min(boxWidth, auxiliaryWidth);
            SizeAuxiliaryColumns(grpAux.Width < boxWidth);
            grpAux.Height = Math.Max(GroupBoxHeight, tableAux.Bottom + grpAux.Padding.Bottom);
            grpPayload.Width = boxWidth;
            grpPayload.Height = GroupBoxHeight;

            // Servos and Relays share the width of the row of boxes above them, or take a row each when only one
            // box fits, as tall as their rows wrapped to that width
            int rowWidth = boxesPerRow * (boxWidth + marginPerBox) - marginPerBox;
            bool sideBySide = boxesPerRow > 1;
            int width = sideBySide ? (rowWidth - marginPerBox) / 2 : rowWidth;
            int servosHeight = FitToRows(grpServos, flowServos, width);
            int relaysHeight = FitToRows(grpRelays, flowRelays, width);
            if (sideBySide)
                grpServos.Height = grpRelays.Height = Math.Max(servosHeight, relaysHeight);
        }

        private int GetVisibleActionsWidth()
        {
            // The docked Actions panel can retain a wider client area than its visible split pane.
            int left = 0;
            int right = scrollPanel.ClientSize.Width;
            for (Control child = scrollPanel; child.Parent != null; child = child.Parent)
            {
                left = Math.Max(0, left + child.Left);
                right = Math.Min(child.Parent.ClientSize.Width, right + child.Left);
            }
            return Math.Max(0, right - left);
        }

        private void SizeAuxiliaryColumns(bool compact)
        {
            // Keep the position buttons readable when only the picker can give up width.
            tableAux.SuspendLayout();
            var buttons = _auxRows[0].Buttons;
            for (int i = 0; i < buttons.Length; i++)
            {
                var style = tableAux.ColumnStyles[i + 1];
                var button = buttons[i];
                style.SizeType = compact ? SizeType.Absolute : SizeType.Percent;
                style.Width = compact
                    ? TextRenderer.MeasureText(button.Text, button.Font).Width + button.Margin.Horizontal + 4
                    : 17;
            }
            tableAux.ResumeLayout();
        }

        // Sizes the box to the width and to the height of its rows wrapped to it, and returns that height
        private static int FitToRows(GroupBox box, FlowLayoutPanel rows, int width)
        {
            box.Width = width;
            var inner = box.DisplayRectangle;
            box.Height += rows.GetPreferredSize(new Size(inner.Width, 0)).Height - inner.Height;
            return box.Height;
        }

        #region Aux functions

        private static readonly Dictionary<(int, string), string> AuxiliaryOptionLabels =
            new Dictionary<(int, string), string>
            {
                [(0, "Do Nothing")] = "无操作",
                [(3, "Simple Mode")] = "简单模式",
                [(4, "ModeRTL")] = "返航模式",
                [(4, "RTL")] = "返航",
                [(5, "Save Trim")] = "保存微调",
                [(5, "Save Trim (4.1 and lower)")] = "保存微调（4.1 及更早）",
                [(7, "Save WP")] = "保存航点",
                [(9, "Camera Trigger")] = "相机触发",
                [(10, "RangeFinder")] = "测距仪",
                [(11, "Fence")] = "地理围栏",
                [(13, "Super Simple Mode")] = "超简单模式",
                [(15, "Sprayer")] = "喷洒器",
                [(16, "Auto")] = "自动模式",
                [(16, "ModeAuto")] = "自动模式",
                [(17, "AutoTune")] = "自动调参",
                [(18, "Land")] = "降落",
                [(19, "Gripper")] = "抓取器",
                [(27, "Retract Mount")] = "收起云台",
                [(28, "Relay On/Off")] = "继电器开／关",
                [(29, "Landing Gear")] = "起落架",
                [(34, "Relay2 On/Off")] = "继电器 2 开／关",
                [(35, "Relay3 On/Off")] = "继电器 3 开／关",
                [(36, "Relay4 On/Off")] = "继电器 4 开／关",
                [(42, "SmartRTL")] = "智能返航",
                [(47, "User Function 1")] = "用户功能 1",
                [(48, "User Function 2")] = "用户功能 2",
                [(49, "User Function 3")] = "用户功能 3",
                [(51, "Manual")] = "手动模式",
                [(51, "ModeManual")] = "手动模式",
                [(53, "Steering")] = "转向模式",
                [(54, "Hold")] = "保持模式",
                [(55, "Guided")] = "引导模式",
                [(55, "ModeGuided")] = "引导模式",
                [(57, "Follow")] = "跟随模式",
                [(58, "Clear Waypoints")] = "清除航点",
                [(59, "Simple Mode")] = "简单模式",
                [(62, "Compass Learn")] = "罗盘学习",
                [(66, "Relay5 On/Off")] = "继电器 5 开／关",
                [(67, "Relay6 On/Off")] = "继电器 6 开／关",
                [(68, "Stabilize")] = "自稳模式",
                [(69, "PosHold")] = "定点模式",
                [(70, "AltHold")] = "定高模式",
                [(72, "ModeCircle")] = "盘旋模式",
                [(77, "ModeTakeoff")] = "起飞模式",
                [(90, "EKF Pos Source")] = "EKF 位置来源",
                [(94, "VTX Power")] = "图传发射功率",
                [(102, "Camera Mode Toggle")] = "切换相机模式",
                [(108, "ModeQRTL")] = "垂直返航模式",
            };

        // Camera captions verified against the ArduPilot RC input-option metadata.
        private static readonly Dictionary<(int, string), string> AuxiliaryCameraOptionLabels =
            new Dictionary<(int, string), string>
            {
                [(78, "RunCam Control")] = "RunCam 控制",
                [(79, "RunCam OSD Control")] = "RunCam 屏显控制",
                [(166, "Camera Record Video")] = "相机录像",
                [(167, "Camera Zoom")] = "相机变焦",
                [(168, "Camera Manual Focus")] = "相机手动对焦",
                [(169, "Camera Auto Focus")] = "相机自动对焦",
            };

        // Match the vehicle-specific RC_OPTION metadata by both value and original spelling.
        private static readonly HashSet<(string Firmware, int Id, string Label)> AuxiliaryResourceOptionLabels =
            new HashSet<(string, int, string)>
            {
                ("ArduCopter2", 10, "RangeFinder Enable"),
                ("ArduCopter2", 11, "Fence Enable"),
                ("ArduPlane", 11, "Fence Enable"),
                ("ArduRover", 11, "Fence Enable"),
                ("ArduCopter2", 38, "ADSB Avoidance Enable"),
                ("ArduPlane", 38, "ADSB Avoidance Enable"),
                ("ArduCopter2", 39, "PrecLoiter Enable"),
                ("ArduCopter2", 40, "Proximity Avoidance Enable"),
                ("ArduRover", 40, "Proximity Avoidance Enable"),
                ("ArduCopter2", 27, "Retract Mount1"),
                ("ArduPlane", 27, "Retract Mount1"),
                ("ArduRover", 27, "Retract Mount1"),
                ("ArduSub", 27, "Retract Mount1"),
                ("ArduCopter2", 113, "Retract Mount2"),
                ("ArduPlane", 113, "Retract Mount2"),
                ("ArduRover", 113, "Retract Mount2"),
                ("ArduSub", 113, "Retract Mount2"),
                ("ArduCopter2", 16, "AUTO Mode"),
                ("ArduPlane", 16, "AUTO Mode"),
                ("ArduRover", 16, "AUTO Mode"),
                ("ArduPlane", 51, "MANUAL Mode"),
                ("ArduRover", 51, "MANUAL Mode"),
                ("ArduCopter2", 55, "GUIDED Mode"),
                ("ArduPlane", 55, "GUIDED Mode"),
                ("ArduRover", 55, "GUIDED Mode"),
                ("ArduCopter2", 68, "STABILIZE Mode"),
                ("ArduCopter2", 69, "POSHOLD Mode"),
                ("ArduCopter2", 70, "ALTHOLD Mode"),
                ("ArduCopter2", 2, "FLIP Mode"),
                ("ArduCopter2", 15, "Sprayer Enable"),
                ("ArduCopter2", 17, "AUTOTUNE Mode"),
                ("ArduCopter2", 18, "LAND Mode"),
                ("ArduCopter2", 28, "Relay1 On/Off"),
                ("ArduCopter2", 33, "BRAKE Mode"),
                ("ArduCopter2", 37, "THROW Mode"),
                ("ArduCopter2", 42, "SMARTRTL Mode"),
                ("ArduCopter2", 44, "Winch Enable"),
                ("ArduCopter2", 45, "Winch Control"),
                ("ArduCopter2", 57, "FOLLOW Mode"),
                ("ArduCopter2", 60, "ZigZag Mode"),
                ("ArduCopter2", 61, "ZigZag SaveWP"),
                ("ArduCopter2", 71, "FLOWHOLD Mode"),
                ("ArduCopter2", 72, "CIRCLE Mode"),
                ("ArduCopter2", 73, "DRIFT Mode"),
                ("ArduCopter2", 76, "STANDBY Mode"),
                ("ArduCopter2", 83, "ZigZag Auto"),
                ("ArduCopter2", 90, "EKF Source Set"),
                ("ArduCopter2", 99, "AUTO RTL"),
                ("ArduCopter2", 103, "EKF lane switch attempt"),
                ("ArduCopter2", 104, "EKF yaw reset"),
                ("ArduCopter2", 112, "SwitchExternalAHRS"),
                ("ArduCopter2", 151, "TURTLE Mode"),
                ("ArduCopter2", 152, "SIMPLE heading reset"),
                ("ArduCopter2", 163, "Mount Yaw Lock"),
                ("ArduCopter2", 171, "Calibrate Compasses"),
                ("ArduCopter2", 172, "Battery MPPT Enable"),
                ("ArduCopter2", 177, "Mount LRF enable"),
                ("ArduCopter2", 178, "FlightMode Pause/Resume"),
                ("ArduCopter2", 185, "Mount Roll/Pitch Lock"),
                ("ArduCopter2", 186, "Mount POI Lock"),
                ("ArduCopter2", 187, "EKF Reset"),
                ("ArduCopter2", 212, "Mount1 Roll"),
                ("ArduCopter2", 213, "Mount1 Pitch"),
                ("ArduCopter2", 214, "Mount1 Yaw"),
                ("ArduCopter2", 215, "Mount2 Roll"),
                ("ArduCopter2", 216, "Mount2 Pitch"),
                ("ArduCopter2", 217, "Mount2 Yaw"),
                ("ArduCopter2", 219, "Transmitter Tuning"),
                ("ArduCopter2", 316, "Stop-Restart Scripting"),
                ("ArduPlane", 28, "Relay1 On/Off"),
                ("ArduPlane", 72, "CIRCLE Mode"),
                ("ArduPlane", 77, "TAKEOFF Mode"),
                ("ArduPlane", 88, "Soaring Enable"),
                ("ArduPlane", 89, "Landing Flare"),
                ("ArduPlane", 90, "EKF Source Set"),
                ("ArduPlane", 91, "Airspeed Ratio Calibration"),
                ("ArduPlane", 92, "FBWA Mode"),
                ("ArduPlane", 96, "Trigger re-reading of mode switch"),
                ("ArduPlane", 98, "TRAINING Mode"),
                ("ArduPlane", 103, "EKF lane switch attempt"),
                ("ArduPlane", 104, "EKF yaw reset"),
                ("ArduPlane", 108, "QRTL Mode"),
                ("ArduPlane", 112, "SwitchExternalAHRS"),
                ("ArduPlane", 150, "CRUISE Mode"),
                ("ArduPlane", 163, "Mount Yaw Lock"),
                ("ArduPlane", 170, "QSTABILIZE Mode"),
                ("ArduPlane", 171, "Calibrate Compasses"),
                ("ArduPlane", 172, "Battery MPPT Enable"),
                ("ArduPlane", 177, "Mount LRF enable"),
                ("ArduPlane", 183, "AUTOLAND mode"),
                ("ArduPlane", 185, "Mount Roll/Pitch Lock"),
                ("ArduPlane", 186, "Mount POI Lock"),
                ("ArduPlane", 187, "EKF Reset"),
                ("ArduPlane", 208, "Flap"),
                ("ArduPlane", 209, "VTOL Forward Throttle"),
                ("ArduPlane", 210, "Airbrakes"),
                ("ArduPlane", 212, "Mount1 Roll"),
                ("ArduPlane", 213, "Mount1 Pitch"),
                ("ArduPlane", 214, "Mount1 Yaw"),
                ("ArduPlane", 215, "Mount2 Roll"),
                ("ArduPlane", 216, "Mount2 Pitch"),
                ("ArduPlane", 217, "Mount2 Yaw"),
                ("ArduPlane", 316, "Stop-Restart Scripting"),
                ("ArduRover", 28, "Relay1 On/Off"),
                ("ArduRover", 42, "SMARTRTL Mode"),
                ("ArduRover", 50, "LearnCruise Speed"),
                ("ArduRover", 53, "STEERING Mode"),
                ("ArduRover", 54, "HOLD Mode"),
                ("ArduRover", 57, "FOLLOW Mode"),
                ("ArduRover", 63, "Sailboat Tack"),
                ("ArduRover", 72, "CIRCLE Mode"),
                ("ArduRover", 90, "EKF Source Set"),
                ("ArduRover", 103, "EKF lane switch attempt"),
                ("ArduRover", 104, "EKF yaw reset"),
                ("ArduRover", 112, "SwitchExternalAHRS"),
                ("ArduRover", 163, "Mount Yaw Lock"),
                ("ArduRover", 171, "Calibrate Compasses"),
                ("ArduRover", 172, "Battery MPPT Enable"),
                ("ArduRover", 177, "Mount LRF enable"),
                ("ArduRover", 185, "Mount Roll/Pitch Lock"),
                ("ArduRover", 186, "Mount POI Lock"),
                ("ArduRover", 187, "EKF Reset"),
                ("ArduRover", 201, "Roll"),
                ("ArduRover", 202, "Pitch"),
                ("ArduRover", 207, "MainSail"),
                ("ArduRover", 208, "Flap"),
                ("ArduRover", 212, "Mount1 Roll"),
                ("ArduRover", 213, "Mount1 Pitch"),
                ("ArduRover", 214, "Mount1 Yaw"),
                ("ArduRover", 215, "Mount2 Roll"),
                ("ArduRover", 216, "Mount2 Pitch"),
                ("ArduRover", 217, "Mount2 Yaw"),
                ("ArduRover", 316, "Stop-Restart Scripting"),
                ("ArduSub", 11, "Fence Enable"),
                ("ArduSub", 28, "Relay1 On/Off"),
                ("ArduSub", 90, "EKF Source Set"),
                ("ArduSub", 103, "EKF lane switch attempt"),
                ("ArduSub", 104, "EKF yaw reset"),
                ("ArduSub", 112, "SwitchExternalAHRS"),
                ("ArduSub", 163, "Mount Yaw Lock"),
                ("ArduSub", 164, "Pause Stream Logging"),
                ("ArduSub", 166, "Camera Record Video"),
                ("ArduSub", 167, "Camera Zoom"),
                ("ArduSub", 168, "Camera Manual Focus"),
                ("ArduSub", 169, "Camera Auto Focus"),
                ("ArduSub", 174, "Camera Image Tracking"),
                ("ArduSub", 175, "Camera Lens"),
                ("ArduSub", 177, "Mount LRF enable"),
                ("ArduSub", 185, "Mount Roll/Pitch Lock"),
                ("ArduSub", 186, "Mount POI Lock"),
                ("ArduSub", 187, "EKF Reset"),
                ("ArduSub", 212, "Mount1 Roll"),
                ("ArduSub", 213, "Mount1 Pitch"),
                ("ArduSub", 214, "Mount1 Yaw"),
                ("ArduSub", 215, "Mount2 Roll"),
                ("ArduSub", 216, "Mount2 Pitch"),
                ("ArduSub", 217, "Mount2 Yaw"),
                ("ArduSub", 316, "Stop-Restart Scripting"),
                ("ArduTracker", 103, "EKF lane switch attempt"),
                ("ArduTracker", 104, "EKF yaw reset"),
                ("ArduTracker", 112, "SwitchExternalAHRS"),
                ("ArduTracker", 316, "Stop-Restart Scripting"),
                ("ArduCopter2", 14, "Acro Trainer"),
                ("ArduCopter2", 21, "Parachute Enable"),
                ("ArduCopter2", 22, "Parachute Release"),
                ("ArduCopter2", 23, "Parachute 3pos"),
                ("ArduCopter2", 24, "Auto Mission Reset"),
                ("ArduCopter2", 25, "AttCon Feed Forward"),
                ("ArduCopter2", 26, "AttCon Accel Limits"),
                ("ArduCopter2", 31, "Motor Emergency Stop"),
                ("ArduCopter2", 32, "Motor Interlock"),
                ("ArduCopter2", 43, "InvertedFlight Enable"),
                ("ArduCopter2", 46, "RC Override Enable"),
                ("ArduCopter2", 65, "GPS Disable"),
                ("ArduCopter2", 75, "SurfaceTrackingUpDown"),
                ("ArduCopter2", 80, "VisOdom Align"),
                ("ArduCopter2", 81, "Disarm"),
                ("ArduCopter2", 85, "Generator"),
                ("ArduCopter2", 100, "KillIMU1"),
                ("ArduCopter2", 101, "KillIMU2"),
                ("ArduCopter2", 105, "GPS Disable Yaw"),
                ("ArduCopter2", 109, "use Custom Controller"),
                ("ArduCopter2", 110, "KillIMU3"),
                ("ArduCopter2", 111, "Loweheiser starter"),
                ("ArduCopter2", 153, "ArmDisarm"),
                ("ArduCopter2", 153, "ArmDisarm (4.2 and higher)"),
                ("ArduCopter2", 154, "ArmDisarm with AirMode"),
                ("ArduCopter2", 154, "ArmDisarm with AirMode  (4.2 and higher)"),
                ("ArduCopter2", 159, "Force IS_Flying"),
                ("ArduCopter2", 161, "Turbine Start(heli)"),
                ("ArduCopter2", 162, "FFT Tune"),
                ("ArduCopter2", 165, "Arm/Emergency Motor Stop"),
                ("ArduCopter2", 180, "Test autotuned gains after tune is complete"),
                ("ArduCopter2", 182, "AHRS AutoTrim"),
                ("ArduCopter2", 218, "Loweheiser throttle"),
                ("ArduPlane", 22, "Parachute Release"),
                ("ArduPlane", 24, "Auto Mission Reset"),
                ("ArduPlane", 31, "Motor Emergency Stop"),
                ("ArduPlane", 43, "InvertedFlight Enable"),
                ("ArduPlane", 46, "RC Override Enable"),
                ("ArduPlane", 64, "Reverse Throttle"),
                ("ArduPlane", 65, "GPS Disable"),
                ("ArduPlane", 81, "Disarm"),
                ("ArduPlane", 82, "QAssist 3pos"),
                ("ArduPlane", 85, "Generator"),
                ("ArduPlane", 86, "Non Auto Terrain Follow Disable"),
                ("ArduPlane", 87, "Crow Select"),
                ("ArduPlane", 95, "FBWA taildragger takeoff mode"),
                ("ArduPlane", 100, "KillIMU1"),
                ("ArduPlane", 101, "KillIMU2"),
                ("ArduPlane", 105, "GPS Disable Yaw"),
                ("ArduPlane", 106, "Disable Airspeed Use"),
                ("ArduPlane", 107, "Enable FW Autotune"),
                ("ArduPlane", 109, "use Custom Controller"),
                ("ArduPlane", 110, "KillIMU3"),
                ("ArduPlane", 111, "Loweheiser starter"),
                ("ArduPlane", 153, "ArmDisarm"),
                ("ArduPlane", 153, "ArmDisarm (4.2 and higher)"),
                ("ArduPlane", 154, "ArmDisarm with Quadplane AirMode"),
                ("ArduPlane", 154, "ArmDisarm with Quadplane AirMode (4.2 and higher)"),
                ("ArduPlane", 155, "Set roll pitch and yaw trim to current servo and RC"),
                ("ArduPlane", 157, "Force FS Action to FBWA"),
                ("ArduPlane", 157, "Force-enable Glide failsafe action"),
                ("ArduPlane", 160, "Weathervane Enable"),
                ("ArduPlane", 162, "FFT Tune"),
                ("ArduPlane", 165, "Arm/Emergency Motor Stop"),
                ("ArduPlane", 173, "Plane AUTO Mode Landing Abort"),
                ("ArduPlane", 176, "Quadplane Fwd Throttle Override enable"),
                ("ArduPlane", 179, "ICEngine start / stop"),
                ("ArduPlane", 180, "Test autotuned gains after tune is complete"),
                ("ArduPlane", 181, "QuickTune"),
                ("ArduPlane", 184, "System ID Chirp"),
                ("ArduPlane", 218, "Loweheiser throttle"),
                ("ArduRover", 24, "Auto Mission Reset"),
                ("ArduRover", 31, "Motor Emergency Stop"),
                ("ArduRover", 46, "RC Override Enable"),
                ("ArduRover", 65, "GPS Disable"),
                ("ArduRover", 74, "Sailboat motoring 3pos"),
                ("ArduRover", 80, "VisoOdom Align"),
                ("ArduRover", 81, "Disarm"),
                ("ArduRover", 97, "Windvane home heading direction offset"),
                ("ArduRover", 100, "KillIMU1"),
                ("ArduRover", 101, "KillIMU2"),
                ("ArduRover", 105, "GPS Disable Yaw"),
                ("ArduRover", 106, "Disable Airspeed Use"),
                ("ArduRover", 110, "KillIMU3"),
                ("ArduRover", 111, "Loweheiser starter"),
                ("ArduRover", 153, "ArmDisarm"),
                ("ArduRover", 153, "ArmDisarm (4.2 and higher)"),
                ("ArduRover", 155, "Set steering trim to current servo and RC"),
                ("ArduRover", 156, "Torqeedo Clear Err"),
                ("ArduRover", 162, "FFT Tune"),
                ("ArduRover", 165, "Arm/Emergency Motor Stop"),
                ("ArduRover", 211, "Walking Height"),
                ("ArduRover", 218, "Loweheiser throttle"),
                ("ArduSub", 24, "Auto Mission Reset"),
                ("ArduSub", 31, "Motor Emergency Stop"),
                ("ArduSub", 46, "RC Override Enable"),
                ("ArduSub", 65, "GPS Disable"),
                ("ArduSub", 78, "RunCam Control"),
                ("ArduSub", 79, "RunCam OSD Control"),
                ("ArduSub", 81, "Disarm"),
                ("ArduSub", 100, "KillIMU1"),
                ("ArduSub", 101, "KillIMU2"),
                ("ArduSub", 105, "GPS Disable Yaw"),
                ("ArduSub", 110, "KillIMU3"),
                ("ArduSub", 111, "Loweheiser starter"),
                ("ArduSub", 153, "ArmDisarm"),
                ("ArduSub", 153, "ArmDisarm (4.2 and higher)"),
                ("ArduSub", 165, "Arm/Emergency Motor Stop"),
                ("ArduSub", 218, "Loweheiser throttle"),
            };

        // The same firmware caption can refer to different modes or vehicle-specific behavior.
        private static readonly Dictionary<(string Firmware, int Id, string Label), string> AuxiliaryContextResourceLabels =
            new Dictionary<(string, int, string), string>
            {
                [("ArduCopter2", 56, "LOITER Mode")] = "Copter auxiliary: LOITER Mode",
                [("ArduPlane", 56, "LOITER Mode")] = "Plane auxiliary: LOITER Mode",
                [("ArduRover", 56, "LOITER Mode")] = "Rover auxiliary: LOITER Mode",
                [("ArduCopter2", 84, "AirMode")] = "Copter auxiliary: AirMode",
                [("ArduPlane", 84, "AirMode")] = "QuadPlane auxiliary: AirMode",
            };

        internal static string FormatAuxiliaryOption(string firmware, int id, string raw, bool enhancedChinese)
        {
            if (!enhancedChinese || string.IsNullOrWhiteSpace(raw))
                return raw;

            string translation = null;
            // Verify both metadata id and original label: unknown/new aliases remain unchanged.
            // ArduPilot RC_Channel.cpp at 7250f9d4: option 52 is ACRO Mode for Copter, Rover, and Plane.
            if (id == 52)
            {
                if (firmware == "ArduPlane" && (raw == "ModeACRO" || raw == "ACRO Mode")) translation = "特技模式";
                else if (firmware == "ArduCopter2" && (raw == "Acro" || raw == "ACRO Mode"))
                    translation = "特技模式";
                else if (firmware == "ArduRover" && (raw == "Acro" || raw == "ACRO Mode"))
                    translation = "转向率与速度控制";
            }

            if (translation == null &&
                (firmware == "ArduCopter2" || firmware == "ArduRover" || firmware == "ArduPlane"))
                AuxiliaryCameraOptionLabels.TryGetValue((id, raw), out translation);

            // The pinned ArduPilot OPTION metadata declares 300–315 as Scripting1–Scripting16.
            // Keep other firmware, alternate names, and nearby options on the existing fallback path.
            if (translation == null && id >= 300 && id <= 315 &&
                (firmware == "ArduCopter2" || firmware == "ArduRover" || firmware == "ArduPlane" ||
                 firmware == "ArduSub" || firmware == "ArduTracker"))
            {
                var scriptNumber = (id - 299).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (raw == "Scripting" + scriptNumber)
                    translation = "脚本功能 " + scriptNumber;
            }

            // RC6_OPTION metadata in Copter/Plane 4.7.1 and Rover 4.6.3.
            if (translation == null && id == 164 && raw == "Pause Stream Logging" &&
                (firmware == "ArduCopter2" || firmware == "ArduRover" || firmware == "ArduPlane"))
                translation = "暂停流式日志记录";

            if (translation == null)
                AuxiliaryOptionLabels.TryGetValue((id, raw), out translation);

            // Option 158 uses this exact label only for Copter and Plane in RC_Channel.cpp at 7250f9d4.
            if (translation == null && id == 158 && raw == "Optflow Calibration" &&
                (firmware == "ArduCopter2" || firmware == "ArduPlane"))
            {
                var caption = UiText.Translate(raw);
                if (!string.Equals(caption, raw, StringComparison.Ordinal))
                    translation = caption;
            }

            // RC_Channel.cpp at 7250f9d4 lists option 30 separately for each firmware family.
            if (translation == null && id == 30 &&
                ((firmware == "ArduCopter2" && raw == "Lost Copter Sound") ||
                 (firmware == "ArduRover" && raw == "Lost Rover Sound") ||
                 (firmware == "ArduPlane" && raw == "Lost Plane Sound")))
            {
                var caption = UiText.Translate(raw);
                if (!string.IsNullOrEmpty(caption) && !string.Equals(caption, raw, StringComparison.Ordinal))
                    translation = caption;
            }

            // Copter, Plane and Rover 4.6.3 RC6_OPTION metadata, and RC_Channel.cpp at 7250f9d4.
            if (translation == null && id == 174 && raw == "Camera Image Tracking" &&
                (firmware == "ArduCopter2" || firmware == "ArduPlane" || firmware == "ArduRover"))
            {
                var caption = UiText.Translate(raw);
                if (!string.IsNullOrEmpty(caption) && !string.Equals(caption, raw, StringComparison.Ordinal))
                    translation = caption;
            }

            // Same pinned RC6_OPTION metadata as Camera Image Tracking above.
            if (translation == null && id == 175 && raw == "Camera Lens" &&
                (firmware == "ArduCopter2" || firmware == "ArduPlane" || firmware == "ArduRover"))
            {
                var caption = UiText.Translate(raw);
                if (!string.IsNullOrEmpty(caption) && !string.Equals(caption, raw, StringComparison.Ordinal))
                    translation = caption;
            }

            if (translation == null)
            {
                var option = (firmware, id, raw);
                if (!AuxiliaryContextResourceLabels.TryGetValue(option, out var source) &&
                    AuxiliaryResourceOptionLabels.Contains(option))
                    source = raw;

                if (source != null)
                {
                    var caption = UiText.Translate(source);
                    if (!string.IsNullOrEmpty(caption) && !string.Equals(caption, source, StringComparison.Ordinal))
                        translation = caption;
                }
            }

            return translation == null ? raw : raw + " · " + translation;
        }

        private string DisplayAuxiliaryOption(ComboBox combo, int index, bool enhancedChinese = true)
        {
            if (index < 0 || index >= combo.Items.Count) return "";
            var item = combo.Items[index];
            var raw = combo.GetItemText(item);
            return enhancedChinese && item is KeyValuePair<int, string> option
                ? FormatAuxiliaryOption(_auxFunctionsFirmware, option.Key, raw, true)
                : raw;
        }

        private void ConfigureAuxiliaryDisplay(ComboBox combo)
        {
            bool enhancedChinese = string.Equals(System.Globalization.CultureInfo.CurrentUICulture.Name,
                "zh-CN", StringComparison.Ordinal);
            const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            // Set the height mode before the native handle is created.
            combo.IntegralHeight = false;
            if (enhancedChinese)
            {
                combo.DrawMode = DrawMode.OwnerDrawFixed;
                combo.ItemHeight = Math.Max(combo.ItemHeight, combo.Font.Height + 6);
                combo.DrawItem += (sender, args) =>
                {
                    args.DrawBackground();
                    if (args.Index >= 0 && args.Index < combo.Items.Count)
                        TextRenderer.DrawText(args.Graphics, DisplayAuxiliaryOption(combo, args.Index), combo.Font,
                            args.Bounds, args.ForeColor, flags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                    args.DrawFocusRectangle();
                };
            }

            var tip = new ToolTip();
            combo.Disposed += (sender, args) => tip.Dispose();
            Action refreshSelectedTip = () =>
            {
                if (combo.Disposing || combo.IsDisposed) return;
                var label = DisplayAuxiliaryOption(combo, combo.SelectedIndex, enhancedChinese);
                // Keep the full visible caption available when the closed field is narrow.
                if (combo.AccessibleDescription != label)
                    combo.AccessibleDescription = label;
                if (tip.GetToolTip(combo) == label) return;
                tip.Hide(combo);
                tip.SetToolTip(combo, label);
            };
            combo.MouseEnter += (sender, args) => refreshSelectedTip();
            combo.SelectedIndexChanged += (sender, args) => refreshSelectedTip();
            combo.DataSourceChanged += (sender, args) => refreshSelectedTip();
            combo.DropDownClosed += (sender, args) => refreshSelectedTip();
            combo.DropDown += (sender, args) =>
            {
                int width = combo.Width;
                var area = Screen.FromControl(combo).WorkingArea;
                int padding = Math.Max(24, SystemInformation.VerticalScrollBarWidth + 10);
                using (var graphics = combo.CreateGraphics())
                    for (int i = 0; i < combo.Items.Count; i++)
                        width = Math.Max(width, TextRenderer.MeasureText(graphics,
                            DisplayAuxiliaryOption(combo, i, enhancedChinese), combo.Font,
                            new Size(int.MaxValue, int.MaxValue), flags).Width + padding);
                combo.DropDownWidth = Math.Max(1, Math.Min(width, area.Width));

                var field = combo.RectangleToScreen(combo.ClientRectangle);
                int availableHeight = Math.Max(field.Top - area.Top, area.Bottom - field.Bottom);
                int border = SystemInformation.BorderSize.Height * 2;
                int itemHeight = combo.ItemHeight;
                int rows = Math.Max(1, Math.Min(combo.Items.Count, (availableHeight - border) / itemHeight));
                combo.DropDownHeight = rows * itemHeight + border;
            };
        }

        // DO_AUX_FUNCTION switch positions
        private static readonly (string Text, int Position)[] AuxPositions = { ("Low", 0), ("Mid", 1), ("High", 2) };

        private readonly List<(ComboBox Function, MyButton[] Buttons)> _auxRows =
            new List<(ComboBox Function, MyButton[] Buttons)>();

        // the vehicle type the function lists were made for: the functions differ between vehicle types
        private string _auxFunctionsFirmware;

        /// <summary>
        /// Rows that each run an aux function (any RCx_OPTION) on the vehicle at a switch position, as an RC switch
        /// assigned to it would. The function a row runs is kept in the settings (AuxN_desc).
        /// </summary>
        internal static string AuxiliaryFunctionAccessibleName(string groupCaption, int rowIndex)
            => groupCaption + " " + (rowIndex + 1).ToString(System.Globalization.CultureInfo.CurrentUICulture);

        private void CreateAuxRows()
        {
            tableAux.SuspendLayout();
            for (int row = 0; row < tableAux.RowCount; row++)
            {
                // sized and styled from the Control box, which the designer scaled
                var function = new ComboBox
                {
                    AccessibleName = AuxiliaryFunctionAccessibleName(grpAux.Text, row),
                    Anchor = cmbAction.Anchor,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = cmbAction.Font,
                    FormattingEnabled = true,
                    ItemHeight = cmbAction.ItemHeight,
                    Margin = cmbAction.Margin,
                };
                // a vehicle of another type connected since the lists were made
                function.DropDown += (sender, e) => UpdateAuxFunctions();
                ConfigureAuxiliaryDisplay(function);
                tableAux.Controls.Add(function, 0, row);

                var buttons = new MyButton[AuxPositions.Length];
                for (int i = 0; i < AuxPositions.Length; i++)
                {
                    int index = row, position = AuxPositions[i].Position;
                    buttons[i] = new MyButton
                    {
                        Anchor = btnDoAction.Anchor,
                        Enabled = false,
                        Height = btnDoAction.Height,
                        Margin = btnDoAction.Margin,
                        Text = UiText.Translate(AuxPositions[i].Text),
                        TextColorNotEnabled = btnDoAction.TextColorNotEnabled,
                        UseVisualStyleBackColor = true,
                    };
                    buttons[i].Click += (sender, e) => RunAuxFunction(index, position);
                    tableAux.Controls.Add(buttons[i], i + 1, row);
                }

                _auxRows.Add((function, buttons));
            }

            tableAux.ResumeLayout(false);

            // the lists are made when the box is first shown
            grpAux.VisibleChanged += (sender, e) =>
            {
                if (grpAux.Visible)
                    UpdateAuxFunctions();
            };
        }

        /// <summary>
        /// Fills the function lists for the vehicle type, the first time and again when the type changes.
        /// </summary>
        private void UpdateAuxFunctions()
        {
            string firmware;
            try
            {
                firmware = MainV2.comPort.MAV.cs.firmware.ToString();
            }
            catch
            {
                return;
            }

            if (firmware == _auxFunctionsFirmware)
                return;
            _auxFunctionsFirmware = firmware;

            for (int row = 0; row < _auxRows.Count; row++)
            {
                var function = _auxRows[row].Function;
                function.SelectedValueChanged -= AuxFunction_SelectedValueChanged;

                // each row its own list: rows bound to the same one would share a selection
                function.DisplayMember = "Value";
                function.ValueMember = "Key";
                function.DataSource = ParameterMetaDataRepository.GetParameterOptionsInt("RC6_OPTION", firmware);
                if (int.TryParse(Settings.Instance["Aux" + row + "_desc"], out var saved))
                    function.SelectedValue = saved;

                function.SelectedValueChanged += AuxFunction_SelectedValueChanged;
                UpdateAuxButtons(row);
            }
        }

        private void AuxFunction_SelectedValueChanged(object sender, EventArgs e)
        {
            int row = _auxRows.FindIndex(r => r.Function == sender);
            if (row < 0 || !(_auxRows[row].Function.SelectedValue is int function))
                return;

            Settings.Instance["Aux" + row + "_desc"] = function.ToString();
            UpdateAuxButtons(row);
        }

        // a row on Do Nothing (0) has nothing to run
        private void UpdateAuxButtons(int row)
        {
            bool set = _auxRows[row].Function.SelectedValue is int function && function != 0;
            foreach (var button in _auxRows[row].Buttons)
                button.Enabled = set;
        }

        private void RunAuxFunction(int row, int position)
        {
            if (!(_auxRows[row].Function.SelectedValue is int function))
                return;

            try
            {
                if (!MainV2.comPort.doCommand(MainV2.comPort.sysidcurrent, (byte)MainV2.comPort.compidcurrent,
                        MAVLink.MAV_CMD.DO_AUX_FUNCTION, function, position, 0, 0, 0, 0, 0))
                    CustomMessageBox.Show(Strings.CommandFailed, Strings.ERROR);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(Strings.CommandFailed + ex, Strings.ERROR);
            }
        }

        #endregion

        /// <summary>
        /// The servo and relay rows. Each numbers itself in the order made, servos 5 to 16 and relays 1 to 16, which
        /// their saved names and PWM values are kept under.
        /// </summary>
        private void CreateServoRows()
        {
            flowServos.SuspendLayout();
            for (int i = 0; i < 12; i++)
                flowServos.Controls.Add(new ServoOptions());
            flowServos.ResumeLayout(false);

            flowRelays.SuspendLayout();
            for (int i = 0; i < 16; i++)
            {
                // narrowed to its buttons and name, so more fit on a line
                var relay = new RelayOptions();
                relay.Width = relay.Controls.Cast<Control>().Max(c => c.Right) + relay.Margin.Right;
                flowRelays.Controls.Add(relay);
            }
            flowRelays.ResumeLayout(false);

            // Servos and Relays start a row of their own (the Payload box between is never shown)
            mainFlowLayout.SetFlowBreak(grpAux, true);
        }

        public void Initialize()
        {
            ThemeManager.ApplyThemeTo(this);
            UpdateGroupBoxWidths();
        }

        #region Exposed Controls - for FlightData.cs to wire up existing event handlers

        // Command group
        public ComboBox CMB_action => cmbAction;
        public MyButton BUTactiondo => btnDoAction;
        public ComboBox CMB_setwp => cmbWaypoint;
        public MyButton BUT_setwp => btnSetWP;
        public ComboBox CMB_modes => cmbModes;
        public MyButton BUT_setmode => btnSetMode;
        public ComboBox CMB_mountmode => cmbMount;
        public MyButton BUT_mountmode => btnSetMount;
        public MyButton BUTrestartmission => btnRestartMission;
        public MyButton BUT_resumemis => btnResumeMission;

        // Setpoints group
        public ModifyandSet modifyandSetSpeed => modSetSpeed;
        public ModifyandSet modifyandSetAlt => modSetAlt;
        public ModifyandSet modifyandSetLoiterRad => modSetLoiterRad;
        public MyButton BUT_Homealt => btnHomeAlt;

        // Tools group
        public MyButton BUT_RAWSensor => btnRawSensor;
        public MyButton BUT_joystick => btnJoystick;
        public MyButton BUT_SendMSG => btnMessage;
        public MyButton BUT_clear_track => btnClearTrack;
        public MyButton BUT_Reboot => btnReboot;
        public MyButton BUT_abortland => btnAbortLanding;

        // Payload group
        public TrackBar TrackBarPitch => trackBarPitch;
        public TrackBar TrackBarRoll => trackBarRoll;
        public TrackBar TrackBarYaw => trackBarYaw;
        public TextBox TXT_gimbalPitchPos => txtPitchPos;
        public TextBox TXT_gimbalRollPos => txtRollPos;
        public TextBox TXT_gimbalYawPos => txtYawPos;
        public MyButton BUT_resetGimbalPos => btnResetGimbal;
        public MyButton BUT_GimbalVideo => btnGimbalVideo;

        #endregion
    }
}
