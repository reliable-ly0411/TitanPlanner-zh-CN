using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    /// <summary>
    /// The selected vehicle's sensors as SYS_STATUS reports them: enabled, present, and healthy. Those present come
    /// first; the rest are dimmed, as their health means nothing.
    /// </summary>
    public partial class ControlSensorsStatus : UserControl
    {
        private static readonly Dictionary<string, string> SensorHelp = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["3D_GYRO"] = "三轴陀螺仪：测量机体绕三个轴的转动角速度。",
            ["3D_ACCEL"] = "三轴加速度计：测量三个轴上的加速度。",
            ["3D_MAG"] = "三轴磁罗盘：测量磁场，用于辅助确定航向。",
            ["ABSOLUTE_PRESSURE"] = "绝对气压传感器：测量大气压力，用于估算气压高度。",
            ["DIFFERENTIAL_PRESSURE"] = "差压传感器：通常用于通过皮托管测量空速。",
            ["GPS"] = "卫星定位：提供位置、速度等导航数据。此处不显示定位精度。",
            ["OPTICAL_FLOW"] = "光流：利用地面图像变化估计相对运动。",
            ["VISION_POSITION"] = "视觉定位：接收视觉系统提供的位置估计。",
            ["LASER_POSITION"] = "激光定位：表示飞控报告的激光定位设备或数据状态。",
            ["EXTERNAL_GROUND_TRUTH"] = "外部真实位置参考：例如动作捕捉系统提供的参考数据。",
            ["ANGULAR_RATE_CONTROL"] = "角速度控制：控制机体绕各轴旋转的速度。",
            ["ATTITUDE_STABILIZATION"] = "姿态稳定：控制机体的姿态角。",
            ["YAW_POSITION"] = "偏航角控制：控制机体的航向角。",
            ["Z_ALTITUDE_CONTROL"] = "高度控制：控制垂直方向的位置。",
            ["XY_POSITION_CONTROL"] = "水平位置控制：控制水平方向的位置。",
            ["MOTOR_OUTPUTS"] = "电机输出：表示飞控报告的输出状态，不表示电机正在转动。",
            ["RC_RECEIVER"] = "遥控接收机：接收遥控器输入。",
            ["3D_GYRO2"] = "第二组三轴陀螺仪：测量机体转动角速度。",
            ["3D_ACCEL2"] = "第二组三轴加速度计：测量机体加速度。",
            ["3D_MAG2"] = "第二组三轴磁罗盘：测量磁场并辅助确定航向。",
            ["GEOFENCE"] = "地理围栏：表示飞控报告的围栏状态。",
            ["AHRS"] = "姿态与航向参考系统：估计姿态和航向。",
            ["TERRAIN"] = "地形数据：供飞控估算相对地面的高度。",
            ["REVERSE_MOTOR"] = "电机反转：表示飞控报告的反转功能状态。",
            ["LOGGING"] = "机载日志：表示飞控报告的日志记录功能状态。",
            ["BATTERY"] = "电池监测：表示飞控报告的电池监测状态，不是电量读数。",
            ["PROXIMITY"] = "近距感知：报告近处障碍物的距离等信息。",
            ["SATCOM"] = "卫星通信：表示飞控报告的卫星通信状态。",
            ["PREARM_CHECK"] = "解锁前检查：报告飞控解锁前的检查状态，不表示已解锁。",
            ["OBSTACLE_AVOIDANCE"] = "避障：表示飞控报告的避障功能状态。",
            ["PROPULSION"] = "推进系统：表示飞控报告的动力系统状态。",
            ["EXTENSION_USED"] = "扩展状态标志：表示系统状态还使用了扩展字段，并非一个传感器。"
        };

        private static readonly string[] ColumnHelp =
        {
            "从左到右：启用、存在、健康状态。",
            "启用：“开启”表示已启用，“关闭”表示未启用。",
            "存在：“是”表示飞控报告存在，“否”表示未报告存在。",
            "健康：“正常”表示飞控报告健康，“异常”表示健康位未置位。未报告存在时显示短横线。"
        };

        private ToolTip chineseToolTip;

        internal void UseReadableLayout(Font font, bool showChineseHelp)
        {
            Font = font;
            if (showChineseHelp && chineseToolTip == null)
                chineseToolTip = new ToolTip(components) { InitialDelay = 400, AutoPopDelay = 9000 };
            if (chineseToolTip != null)
                chineseToolTip.Active = showChineseHelp;
            if (Dock == DockStyle.None)
            {
                int nameWidth = Sensors.Max(sensor => TextRenderer.MeasureText(SensorLabel(sensor.Name), font).Width);
                Size = new Size(nameWidth + 12 + Headings.Sum(title => ColumnWidth(title)),
                    RowHeight * (Sensors.Length + 1));
            }
        }

        private static string[] Headings => new[] {UiText.Translate("Enabled"), UiText.Translate("Present"), UiText.Translate("Health")};
        private int ColumnWidth(string title) => TextRenderer.MeasureText(title, Font).Width + 8;

        // The grid is owner-drawn. Resolve the row in the same presence order and scroll position as OnPaint.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (chineseToolTip == null || !chineseToolTip.Active)
                return;

            string tip = null;
            int row = (e.Y - AutoScrollPosition.Y) / RowHeight;
            if (shown.Seen && row >= 0 && row <= Sensors.Length)
            {
                var headings = Headings;
                int column = headings.Length;
                int right = ClientSize.Width - 4;
                while (column > 0 && e.X < (right -= ColumnWidth(headings[column - 1])))
                    column--;
                if (row == 0)
                    tip = ColumnHelp[column] + Environment.NewLine + SensorHelp["EXTENSION_USED"];
                else
                {
                    var sensor = Sensors.OrderBy(s => (shown.Present & s.Bit) == 0).ElementAt(row - 1);
                    string key = ((MAVLink.MAV_SYS_STATUS_SENSOR)sensor.Bit).ToString()
                        .Replace("MAV_SYS_STATUS_", "").Trim('_');
                    if (!SensorHelp.TryGetValue(key, out string description))
                        description = sensor.Name + "：飞控报告的系统状态。";
                    tip = description + Environment.NewLine + ColumnHelp[column];
                }
            }
            if (chineseToolTip.GetToolTip(this) != (tip ?? ""))
                chineseToolTip.SetToolTip(this, tip);
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            chineseToolTip?.SetToolTip(this, null);
        }

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            {"3D_GYRO", "Gyro"},
            {"3D_ACCEL", "Accelerometer"},
            {"3D_MAG", "Compass"},
            {"3D_GYRO2", "Gyro 2"},
            {"3D_ACCEL2", "Accelerometer 2"},
            {"3D_MAG2", "Compass 2"},
            {"ABSOLUTE_PRESSURE", "Barometer"},
            {"DIFFERENTIAL_PRESSURE", "Airspeed"},
            {"ANGULAR_RATE_CONTROL", "Rate Control"},
            {"ATTITUDE_STABILIZATION", "Attitude Control"},
            {"Z_ALTITUDE_CONTROL", "Altitude Control"},
            {"XY_POSITION_CONTROL", "Position Control"},
            {"RC_RECEIVER", "RC Receiver"},
            {"PREARM_CHECK", "Pre-arm Checks"},
            {"GPS", "GPS"},
            {"AHRS", "AHRS"},
        };

        private static readonly (uint Bit, string Name)[] Sensors = Enum.GetValues(typeof(MAVLink.MAV_SYS_STATUS_SENSOR))
            .Cast<MAVLink.MAV_SYS_STATUS_SENSOR>()
            .Where(s => s != MAVLink.MAV_SYS_STATUS_SENSOR.MAV_SYS_STATUS_EXTENSION_USED)
            .Select(s => ((uint) s, Pretty(s.ToString())))
            .ToArray();

        private (bool Seen, uint Enabled, uint Present, uint Health) shown;

        public ControlSensorsStatus()
        {
            InitializeComponent();
            DoubleBuffered = true;
            ResizeRedraw = true;
            AutoScroll = true;
        }

        private static string SensorLabel(string name) =>
            name == "Terrain" && CultureInfo.CurrentUICulture.Name == "zh-CN"
                ? UiText.Translate("Terrain data")
                : UiText.Translate(name);

        private static string Pretty(string name)
        {
            name = name.Replace("MAV_SYS_STATUS_", "").Trim('_');
            if (Names.TryGetValue(name, out var pretty))
                return pretty;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('_', ' ').ToLowerInvariant());
        }

        private int RowHeight => Font.Height + 8;

        private static (bool, uint, uint, uint) Read()
        {
            var cs = MainV2.comPort?.MAV?.cs;
            if (cs == null)
                return (false, 0, 0, 0);
            return (cs.sensors_present.seen, cs.sensors_enabled.Value, cs.sensors_present.Value, cs.sensors_health.Value);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            shown = Read();
            AutoScrollMinSize = new Size(0, RowHeight * (Sensors.Length + 1));
            timer1.Start();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            AutoScrollMinSize = new Size(0, RowHeight * (Sensors.Length + 1));
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            var now = Read();
            if (now.Equals(shown))
                return;
            if (now.Item1 != shown.Seen || now.Item3 != shown.Present)
                chineseToolTip?.SetToolTip(this, null);
            shown = now;
            Invalidate();
        }

        private static Color Blend(Color from, Color to, double amount)
        {
            return Color.FromArgb(
                (int) (from.R + (to.R - from.R) * amount),
                (int) (from.G + (to.G - from.G) * amount),
                (int) (from.B + (to.B - from.B) * amount));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var fore = ForeColor;
            var dim = Blend(BackColor, ForeColor, 0.5);
            var line = Blend(BackColor, ForeColor, 0.15);
            bool dark = BackColor.GetBrightness() < 0.5f;
            var good = dark ? Color.FromArgb(102, 187, 106) : Color.FromArgb(46, 125, 50);
            var bad = dark ? Color.FromArgb(239, 83, 80) : Color.FromArgb(198, 40, 40);

            if (!shown.Seen)
            {
                TextRenderer.DrawText(g, UiText.Translate("Connect to see the vehicle's sensors."), Font, ClientRectangle, dim,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
                return;
            }

            int row = RowHeight;
            int width = ClientSize.Width;
            int top = AutoScrollPosition.Y;

            // three columns on the right, each as wide as its heading; the name has the rest
            var headings = Headings;
            var lefts = new int[headings.Length];
            var widths = new int[headings.Length];
            int right = width - 4;
            for (int c = headings.Length - 1; c >= 0; c--)
            {
                widths[c] = ColumnWidth(headings[c]);
                right -= widths[c];
                lefts[c] = right;
            }

            void Cell(string text, int column, int cellTop, Color color)
            {
                TextRenderer.DrawText(g, text, Font, new Rectangle(lefts[column], cellTop, widths[column], row), color,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            var nameFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                            TextFormatFlags.NoPrefix;
            int nameWidth = lefts[0] - 4;

            TextRenderer.DrawText(g, UiText.Translate("Sensor"), Font, new Rectangle(4, top, nameWidth, row), dim, nameFlags);
            for (int c = 0; c < headings.Length; c++)
                Cell(headings[c], c, top, dim);
            using (var pen = new Pen(line))
                g.DrawLine(pen, 4, top + row - 1, width - 4, top + row - 1);

            int y = top + row;
            foreach (var sensor in Sensors.OrderBy(s => (shown.Present & s.Bit) == 0))
            {
                bool enabled = (shown.Enabled & sensor.Bit) != 0;
                bool present = (shown.Present & sensor.Bit) != 0;
                bool healthy = (shown.Health & sensor.Bit) != 0;

                if (y + row >= 0 && y <= ClientSize.Height)
                {
                    TextRenderer.DrawText(g, SensorLabel(sensor.Name), Font, new Rectangle(4, y, nameWidth, row),
                        present ? fore : dim, nameFlags);
                    Cell(enabled ? UiText.Translate("On") : UiText.Translate("Off"), 0, y, enabled ? fore : dim);
                    Cell(present ? UiText.Translate("Yes") : UiText.Translate("No"), 1, y, present ? fore : dim);
                    if (present)
                        Cell(healthy ? (CultureInfo.CurrentUICulture.Name == "zh-CN" ? UiText.Translate("Healthy") : "OK") : UiText.Translate("Bad"), 2, y, healthy ? good : bad);
                    else
                        Cell("–", 2, y, dim);
                }

                y += row;
            }
        }
    }
}