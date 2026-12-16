using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    public partial class ControlSensorsStatus : UserControl
    {
        private static readonly string[] SensorNames = Enum.GetNames(typeof(MAVLink.MAV_SYS_STATUS_SENSOR));
        private const string SensorPrefix = "MAV_SYS_STATUS_";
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
            "从左到右：启用（En/Dis）、存在（Present/No）、健康（Ok/Bad）。",
            "启用：En 表示已启用；Dis 表示未启用。",
            "存在：Present 表示飞控报告存在；No 表示未报告存在。",
            "健康：Ok 表示飞控报告健康；Bad 表示健康位未置位。未连接或未报告时，不能据此判定故障。"
        };

        private Font readableFont;
        private ToolTip chineseToolTip;

        public ControlSensorsStatus()
        {
            InitializeComponent();

            tableLayoutPanel1.ColumnCount = SensorNames.Length;
        }

        internal void UseReadableLayout(Font font, bool showChineseHelp)
        {
            readableFont = font;
            if (showChineseHelp && chineseToolTip == null)
                chineseToolTip = new ToolTip(components) { InitialDelay = 400, AutoPopDelay = 9000 };

            AutoSize = false;
            tableLayoutPanel1.ColumnCount = 4;
            tableLayoutPanel1.RowCount = SensorNames.Length;
            tableLayoutPanel1.RowStyles.Clear();
            int rowHeight = font.Height + Math.Max(3, font.Height / 4);
            for (int row = 0; row < SensorNames.Length; row++)
                tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));

            int nameWidth = 0;
            foreach (string name in SensorNames)
                nameWidth = Math.Max(nameWidth, TextRenderer.MeasureText(GetDisplayName(name), font).Width);
            int statusWidth = TextRenderer.MeasureText("Present", font).Width + 8;
            for (int column = 1; column < 4; column++)
                tableLayoutPanel1.ColumnStyles[column].Width = statusWidth;

            Size = new Size(nameWidth + 12 + 3 * statusWidth, SensorNames.Length * rowHeight);
            foreach (Label label in tableLayoutPanel1.Controls)
                ConfigureReadableCell(label, tableLayoutPanel1.GetColumn(label), tableLayoutPanel1.GetRow(label));
        }

        private static string GetDisplayName(string name)
        {
            return name.Replace("MAV_SYS_STATUS", "").Replace("_", " ").Trim();
        }

        private Label NewStatusCell(int column, int row)
        {
            var label = new Label
            {
                Margin = new Padding(0), Padding = new Padding(0)
            };
            if (readableFont == null)
            {
                var legacyFont = new Font(Font.FontFamily, 5);
                label.Font = legacyFont;
                label.Disposed += (sender, args) => legacyFont.Dispose();
            }
            else
            {
                ConfigureReadableCell(label, column, row);
            }
            return label;
        }

        private void ConfigureReadableCell(Label label, int column, int row)
        {
            label.Font = readableFont;
            label.Dock = DockStyle.Fill;
            label.TextAlign = column == 0 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter;

            if (chineseToolTip == null)
                return;
            string name = SensorNames[row];
            if (name.StartsWith(SensorPrefix, StringComparison.Ordinal))
                name = name.Substring(SensorPrefix.Length);
            if (name.StartsWith("SENSOR_", StringComparison.Ordinal))
                name = name.Substring("SENSOR_".Length);
            name = name.TrimStart('_');
            if (!SensorHelp.TryGetValue(name, out string description))
                description = GetDisplayName(SensorNames[row]) + "：飞控报告的系统状态。";
            chineseToolTip.SetToolTip(label, description + Environment.NewLine + ColumnHelp[column]);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            update();

            timer1.Start();
        }

        public void update()
        {
            for (int row = 0; row < SensorNames.Length; row++)
            {
                if (tableLayoutPanel1.GetControlFromPosition(0, row) != null)
                    continue;

                var label = NewStatusCell(0, row);
                label.Text = GetDisplayName(SensorNames[row]);
                tableLayoutPanel1.Controls.Add(label, 0, row);
            }

            // enabled
            var a = 0;
            var mask = 1;
            foreach (var name in SensorNames)
            {
                if ((MainV2.comPort.MAV.cs.sensors_enabled.Value & mask) > 0)
                {
                    updateLabel(1, a, "En", Color.Green);
                }
                else
                {
                    updateLabel(1, a, "Dis", Color.Red);
                }
                mask = mask << 1;
                a++;
            }

            // present
            a = 0;
            mask = 1;
            foreach (var name in SensorNames)
            {
                if ((MainV2.comPort.MAV.cs.sensors_present.Value & mask) > 0)
                {
                    updateLabel(2, a, "Present", Color.Green);
                }
                else
                {
                    updateLabel(2, a, "No", Color.Red);
                }
                mask = mask << 1;
                a++;
            }

            // health
            a = 0;
            mask = 1;
            foreach (var name in SensorNames)
            {
                if ((MainV2.comPort.MAV.cs.sensors_health.Value & mask) > 0)
                {
                    updateLabel(3, a, "Ok", Color.Green);
                }
                else
                {
                    updateLabel(3, a, "Bad", Color.Red);
                }
                mask = mask << 1;
                a++;
            }
        }

        private void updateLabel(int coloum, int row, string text, Color color)
        {
            var ctl = tableLayoutPanel1.GetControlFromPosition(coloum, row);

            if (ctl == null)
            {
                ctl = NewStatusCell(coloum, row);
                tableLayoutPanel1.Controls.Add(ctl, coloum, row);
            }

            ctl.Text = text;
            if (color != null)
                ctl.BackColor = color;
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            update();
        }
    }
}