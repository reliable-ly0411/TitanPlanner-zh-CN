using MissionPlanner.Controls;
using MissionPlanner.Utilities;
using System;
using System.Windows.Forms;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    public partial class ConfigESCCalibration : MyUserControl, IActivate
    {
        public ConfigESCCalibration()
        {
            InitializeComponent();
            BuildLayout();
        }

        private void BuildLayout()
        {
            SuspendLayout();

            var settings = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                TabIndex = mavlinkComboBox1.TabIndex,
                Margin = Padding.Empty
            };
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            AddSettingRow(settings, 0, label3, mavlinkComboBox1);
            AddSettingRow(settings, 1, label4, mavlinkNumericUpDown1, label9);
            AddSettingRow(settings, 2, label5, mavlinkNumericUpDown2, label10);
            AddSettingRow(settings, 3, label6, mavlinkNumericUpDown3, label11);
            AddSettingRow(settings, 4, label7, mavlinkNumericUpDown4, label12);
            AddSettingRow(settings, 5, label8, mavlinkNumericUpDown5, label13);

            var content = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                ColumnCount = 1,
                Padding = new Padding(8, 4, 8, 8)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            label2.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            buttonStart.Anchor = AnchorStyles.Left;
            content.Controls.Add(label1, 0, 0);
            content.Controls.Add(groupBox1, 0, 1);
            content.Controls.Add(label2, 0, 2);
            content.Controls.Add(buttonStart, 0, 3);
            content.Controls.Add(groupBox3, 0, 4);
            content.Controls.Add(settings, 0, 5);
            content.Controls.Add(groupBox2, 0, 6);

            var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            viewport.Controls.Add(content);
            Controls.Add(viewport);
            ResumeLayout(true);
        }

        private static void AddSettingRow(TableLayoutPanel table, int row, Label label, Control input,
            Label description = null)
        {
            label.Anchor = AnchorStyles.Left;
            input.Anchor = AnchorStyles.Left;
            table.Controls.Add(label, 0, row);
            table.Controls.Add(input, 1, row);
            if (description != null)
            {
                description.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                table.Controls.Add(description, 2, row);
            }
        }

        public void Activate()
        {
            mavlinkComboBox1.setup(SetupParameterOptions.FromMetadata("MOT_PWM_TYPE", MainV2.comPort.MAV.cs.firmware),
                "MOT_PWM_TYPE", MainV2.comPort.MAV.param);
            SetupParameterOptions.FitDropDown(mavlinkComboBox1);

            mavlinkNumericUpDown1.setup(0, 1500, 1, 1, "MOT_PWM_MIN", MainV2.comPort.MAV.param);
            mavlinkNumericUpDown2.setup(0, 2200, 1, 1, "MOT_PWM_MAX", MainV2.comPort.MAV.param);

            mavlinkNumericUpDown3.setup(0, 1, 1, 0.01f, "MOT_SPIN_ARM", MainV2.comPort.MAV.param);
            mavlinkNumericUpDown4.setup(0, 1, 1, 0.01f, "MOT_SPIN_MIN", MainV2.comPort.MAV.param);
            mavlinkNumericUpDown5.setup(0, 1, 1, 0.01f, "MOT_SPIN_MAX", MainV2.comPort.MAV.param);
        }

        private void buttonStart_Click(object sender, EventArgs e)
        {
            try
            {
                if (!MainV2.comPort.setParam(MainV2.comPort.sysidcurrent, (byte)MainV2.comPort.compidcurrent, "ESC_CALIBRATION", 3))
                {
                    CustomMessageBox.Show(UiText.Translate("Set param error. Please ensure your version is AC3.3+."));
                    return;
                }
            }
            catch
            {
                CustomMessageBox.Show(UiText.Translate("Set param error. Please ensure your version is AC3.3+."));
                return;
            }

            buttonStart.Enabled = false;
        }
    }
}