using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Controls;
using MissionPlanner.GCSViews.ConfigurationView;

namespace MissionPlannerTests.Controls
{
    [TestClass]
    public class ConfigTuningDisplayTests
    {
        [TestMethod]
        public void TuneOptionsStageOriginalKeysAndRetainTheOriginalMetadata()
        {
            RunOnSta(() =>
            {
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(ConfigArducopter);
                var format = type.GetMethod("FormatCopterTuneOption", BindingFlags.Static | BindingFlags.NonPublic);
                foreach (var language in new[] { "zh-CN", "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    using (var host = new Form())
                    using (var view = new ConfigArducopter())
                    {
                        host.Controls.Add(view);
                        var combo = (MavlinkComboBox)type.GetField("TUNE", fields).GetValue(view);
                        type.GetField("rcOptionFirmware", fields).SetValue(view, "ArduCopter2");
                        type.GetField("canPresentRcOption", fields).SetValue(view, new Func<string, bool>(key => key == "TUNE"));
                        var options = new List<KeyValuePair<int, string>>
                        {
                            new KeyValuePair<int, string>(0, "None"),
                            new KeyValuePair<int, string>(49, "Rate Roll kP"),
                            new KeyValuePair<int, string>(59, "PSC Angle Max"),
                            new KeyValuePair<int, string>(60, "Loiter Speed"),
                            new KeyValuePair<int, string>(22, "Loiter Rate kP"),
                            new KeyValuePair<int, string>(28, "Loiter Rate kI"),
                            new KeyValuePair<int, string>(23, "Loiter Rate kD"),
                            new KeyValuePair<int, string>(17, "OF Loiter kP"),
                            new KeyValuePair<int, string>(18, "OF Loiter kI"),
                            new KeyValuePair<int, string>(19, "OF Loiter kD"),
                            new KeyValuePair<int, string>(30, "AHRS Yaw kP"),
                            new KeyValuePair<int, string>(31, "AHRS kP"),
                            new KeyValuePair<int, string>(253, "Loiter Speed (custom)")
                        };
                        var parameters = new MAVLink.MAVLinkParamList();
                        parameters.Add(new MAVLink.MAVLinkParam("TUNE", 0, MAVLink.MAV_PARAM_TYPE.INT32));
                        combo.setup(options, "TUNE", parameters);
                        type.GetField("startup", fields).SetValue(view, false);
                        host.Show();
                        var enhanced = language == "zh-CN";
                        Assert.AreEqual(enhanced ? DrawMode.OwnerDrawFixed : DrawMode.Normal, combo.DrawMode);
                        Assert.AreEqual("TUNE", combo.ParamName);
                        var pending = (Hashtable)type.GetField("changes", fields).GetValue(view);
                        var expectedCaptions = new[]
                        {
                            "横滚角速度 P 增益 (Rate Roll kP)",
                            "位置控制最大倾角 (PSC Angle Max)",
                            "悬停最大水平速度 (Loiter Speed)",
                            "悬停水平速度 P 增益 (Loiter Rate kP)",
                            "悬停水平速度 I 增益 (Loiter Rate kI)",
                            "悬停水平速度 D 增益 (Loiter Rate kD)",
                            "光流悬停 P 增益 (OF Loiter kP)",
                            "光流悬停 I 增益 (OF Loiter kI)",
                            "光流悬停 D 增益 (OF Loiter kD)",
                            "AHRS 偏航 P 增益 (AHRS Yaw kP)",
                            "AHRS 横滚／俯仰 P 增益 (AHRS kP)",
                            "Loiter Speed (custom)"
                        };

                        for (int index = 1; index < options.Count; index++)
                        {
                            var option = options[index];
                            combo.SelectedValue = option.Key;
                            string expected = enhanced ? expectedCaptions[index - 1] : option.Value;
                            Assert.AreEqual(expected, format.Invoke(null, new object[] { option.Value }));
                            if (enhanced)
                                Assert.AreEqual(expected, combo.AccessibleDescription);
                            Assert.AreEqual(option, combo.SelectedItem);
                            Assert.AreEqual(option.Value, combo.GetItemText(combo.SelectedItem));
                            Assert.AreEqual((float)option.Key, pending["TUNE"]);
                        }

                        Assert.AreEqual(0f, parameters["TUNE"].Value, "Selection should only stage the change.");
                    }
                }
            });
        }

        [TestMethod]
        public void ExtendedTuningExplainsTheFilterBesideTheBoundInput()
        {
            RunOnSta(() =>
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(ConfigArducopter);
                using (var view = new ConfigArducopter())
                {
                    var pairs = new[]
                    {
                        ("label12", "RATE_RLL_FILT", "RLL_FLTE"),
                        ("P_FLTD", "ATC_RAT_RLL_FLTD", "RLL_FLTD"),
                        ("label28", "ATC_RAT_RLL_FLTT", "RLL_FLTT"),
                        ("label14", "RATE_PIT_FILT", "PIT_FLTE"),
                        ("label29", "ATC_RAT_PIT_FLTD", "PIT_FLTD"),
                        ("label30", "ATC_RAT_PIT_FLTT", "PIT_FLTT"),
                        ("label18", "RATE_YAW_FILT", "YAW_FLTE"),
                        ("label32", "ATC_RAT_YAW_FLTD", "YAW_FLTD"),
                        ("label33", "ATC_RAT_YAW_FLTT", "YAW_FLTT")
                    };
                    type.GetField("rcOptionFirmware", fields).SetValue(view, "ArduCopter2");
                    var update = type.GetMethod("UpdateFilterCaptions", fields);
                    var tips = (ToolTip)type.GetField("toolTip1", fields).GetValue(view);
                    foreach (var pair in pairs)
                    {
                        var label = (Label)type.GetField(pair.Item1, fields).GetValue(view);
                        var input = (MavlinkNumericUpDown)type.GetField(pair.Item2, fields).GetValue(view);
                        Assert.AreSame(label.Parent, input.Parent);
                        input.ParamName = "ATC_RAT_" + pair.Item3;
                        input.Value = 17;
                        update.Invoke(view, new object[] { new Func<string, bool>(key => key == input.ParamName) });
                        StringAssert.StartsWith(tips.GetToolTip(label), label.Text + " · ");
                        Assert.AreEqual(tips.GetToolTip(label), input.AccessibleDescription);
                        Assert.AreEqual(17m, input.Value);
                        Assert.AreEqual(1, pairs.Count(other =>
                            !string.IsNullOrEmpty(tips.GetToolTip((Label)type.GetField(other.Item1, fields).GetValue(view)))));
                    }
                }
            });
        }

        [TestMethod]
        public void ExtendedRcOptionsKeepReadableListsAndFullCaptionsAcrossLanguages()
        {
            RunOnSta(() =>
            {
                const string key = "RC6_OPTION";
                const string selected = "RunCam OSD Control";
                const string longLabel = "A new firmware option with a long original caption";
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(ConfigArducopter);
                foreach (var language in new[] { "zh-CN", "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    using (var host = new Form { ClientSize = new Size(900, 700) })
                    using (var view = new ConfigArducopter { Dock = DockStyle.Fill })
                    {
                        host.Controls.Add(view);
                        var combo = (MavlinkComboBox)type.GetField("CH6_OPTION", fields).GetValue(view);
                        var tips = (ToolTip)type.GetField("toolTip1", fields).GetValue(view);
                        type.GetField("rcOptionFirmware", fields).SetValue(view, "ArduCopter2");
                        type.GetField("canPresentRcOption", fields).SetValue(view, new Func<string, bool>(candidate => candidate == key));
                        var source = new List<KeyValuePair<int, string>>
                        {
                            new KeyValuePair<int, string>(79, selected),
                            new KeyValuePair<int, string>(901, longLabel)
                        };
                        var parameters = new MAVLink.MAVLinkParamList();
                        parameters.Add(new MAVLink.MAVLinkParam(key, 79, MAVLink.MAV_PARAM_TYPE.INT32));
                        combo.setup(source, key, parameters);
                        host.Show();
                        combo.DroppedDown = true;
                        Application.DoEvents();
                        Assert.IsTrue(combo.DropDownWidth >= TextRenderer.MeasureText(longLabel, combo.Font).Width);
                        Assert.IsFalse(combo.IntegralHeight);
                        Assert.AreEqual(source.Count * combo.ItemHeight + SystemInformation.BorderSize.Height * 2,
                            combo.DropDownHeight);
                        combo.DroppedDown = false;
                        Application.DoEvents();

                        bool enhanced = language == "zh-CN";
                        string expected = enhanced ? selected + " · RunCam 屏显控制" : selected;
                        Assert.AreEqual(enhanced ? DrawMode.OwnerDrawFixed : DrawMode.Normal, combo.DrawMode);
                        Assert.AreEqual(expected, tips.GetToolTip(combo));
                        Assert.AreEqual(expected, combo.AccessibleDescription);
                        Assert.AreEqual(key, combo.ParamName);
                        Assert.AreEqual(79, combo.SelectedValue);
                        Assert.AreEqual(79d, parameters[key].Value);
                        CollectionAssert.AreEqual(source, combo.Items.Cast<KeyValuePair<int, string>>().ToList());
                    }
                }
            });
        }

        [TestMethod]
        public void WarningPreservesParameterNamesAndUnitsInAllThreeLanguages()
        {
            RunOnSta(() =>
            {
                var format = typeof(ConfigArducopter).GetMethod("FormatUnitChangeWarning",
                    BindingFlags.Static | BindingFlags.NonPublic);
                const string prefix = "ATC_ACCEL_R_MAX → ATC_ACC_R_MAX: ";
                const string original = "units changed from cm/s/s to m/s/s";
                foreach (var language in new[] { "zh-CN", "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    string expected = language == "zh-CN" ? "单位由 cm/s/s 改为 m/s/s" : original;
                    Assert.AreEqual(prefix + expected, format.Invoke(null, new object[] { prefix + original }));
                    Assert.AreEqual(prefix + "unknown detail",
                        format.Invoke(null, new object[] { prefix + "unknown detail" }));
                }
            });
        }

        [TestMethod]
        public void BasicTuningTextFitsAboveTheSliderWithoutChangingTheParameter()
        {
            RunOnSta(() =>
            {
                using (var host = new Form())
                using (var range = new RangeControl("ATC_RAT_RLL_P",
                    string.Concat(Enumerable.Repeat("响应迟缓时向右调，响应过于敏感时向左调。", 12)),
                    "横滚／俯仰灵敏度：", 0.01f, 1, 0, 1, "0.25"))
                {
                    host.Controls.Add(range);
                    int events = 0;
                    range.ValueChanged += (sender, name, value) => events++;
                    range.Width = 640;
                    range.FitTextAboveInputs();
                    int wideHeight = range.Height;
                    range.Width = 320;
                    range.FitTextAboveInputs();
                    Assert.IsTrue(range.Height > wideHeight);
                    int narrowHeight = range.Height;
                    using (var largerFont = new Font(range.Font.FontFamily, range.Font.Size * 1.5f))
                    {
                        range.Font = largerFont;
                        range.FitTextAboveInputs();
                        Assert.IsTrue(range.Height > narrowHeight);
                    }
                    Assert.AreEqual("ATC_RAT_RLL_P", range.Name);
                    Assert.AreEqual("0.25", range.Value);
                    Assert.AreEqual(0, events);
                }
            });
        }

        [TestMethod]
        public void BasicTuningRowFitsAHeightenedTrackBarAndKeepsItsLayoutOnRepeat()
        {
            RunOnSta(() =>
            {
                using (var host = new Form())
                using (var range = new RangeControl("ATC_RAT_RLL_P", "Slider help", "Slider title",
                    0.01f, 1, 0, 1, "0.25"))
                {
                    host.Controls.Add(range);
                    host.Show();
                    var trackBar = range.TrackBarControl;
                    trackBar.AutoSize = false;
                    trackBar.Height = range.ClientSize.Height - trackBar.Top + 18;
                    Assert.IsTrue(trackBar.Bottom > range.ClientSize.Height);

                    range.FitTextAboveInputs();
                    Assert.IsTrue(trackBar.Bottom < range.ClientSize.Height);
                    var rowSize = range.ClientSize;
                    var trackBounds = trackBar.Bounds;

                    range.FitTextAboveInputs();
                    Assert.AreEqual(rowSize, range.ClientSize);
                    Assert.AreEqual(trackBounds, trackBar.Bounds);
                    Assert.AreEqual("0.25", range.Value);
                }
            });
        }

        [TestMethod]
        public void BasicTuningPreservesOffStepNumbersAndNotifiesOncePerAdjustment()
        {
            RunOnSta(() =>
            {
                const string key = "ATC_RAT_RLL_P";
                using (var host = new Form())
                using (var range = new RangeControl(key, "", "", 0.005f, 1, 0.01f, 0.5f, "0.135"))
                {
                    host.Controls.Add(range);
                    host.Show();

                    range.AttachEvents();
                    var updates = new List<string>();
                    range.ValueChanged += (sender, name, value) =>
                    {
                        Assert.AreEqual(key, name);
                        updates.Add(value);
                    };

                    range.TrackBarControl.Value = 295;
                    Assert.AreEqual(0.15455m, range.NumericUpDownControl.Value);
                    CollectionAssert.AreEqual(new[] { "0.15455" }, updates);

                    updates.Clear();
                    range.NumericUpDownControl.Value = 0.135m;
                    Assert.AreEqual(255, range.TrackBarControl.Value);
                    Assert.AreEqual(0.135m, range.NumericUpDownControl.Value);
                    Assert.AreEqual("0.135", range.Value);
                    CollectionAssert.AreEqual(new[] { "0.135" }, updates);
                }
            });
        }

        [TestMethod]
        public void ExtendedTuningWarningStaysVisibleWhileTuningControlsScroll()
        {
            RunOnSta(() =>
            {
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                using (var host = new Form { ClientSize = new Size(560, 380) })
                using (var view = new ConfigArducopter { Dock = DockStyle.Fill })
                {
                    host.Controls.Add(view);
                    host.Show();
                    var type = typeof(ConfigArducopter);
                    var warning = (Label)type.GetField("lblUnitWarning", fields).GetValue(view);
                    var content = (UserControl)type.GetField("tuningContent", fields).GetValue(view);
                    // TuningLayout scrolls only the group columns, leaving the action bar and warning fixed.
                    var body = content.Controls.OfType<GroupColumnsPanel>().Single();
                    Assert.IsTrue(body.AutoScroll);

                    warning.Text = "4.7 版本变更：ATC_ACCEL_R_MAX → ATC_ACC_R_MAX：单位由 cm/s/s 改为 m/s/s";
                    warning.Visible = true;
                    view.PerformLayout();
                    var bounds = warning.Bounds;
                    Assert.IsTrue(view.ClientRectangle.Contains(bounds));
                    Assert.IsTrue(content.Bottom <= bounds.Top);

                    body.AutoScrollPosition = new Point(100, 180);
                    Assert.IsTrue(body.AutoScrollPosition.Y < 0);
                    Assert.IsTrue(warning.Visible);
                    Assert.AreEqual(bounds, warning.Bounds);

                    host.ClientSize = new Size(420, 300);
                    Assert.IsTrue(view.ClientRectangle.Contains(warning.Bounds));
                    Assert.IsTrue(content.Bottom <= warning.Top);
                }
            });
        }

        private static void RunOnSta(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                try { action(); }
                catch (Exception error) { failure = error; }
            }) { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(25)), "Tuning display test timed out.");
            if (failure != null)
                throw new Exception("Tuning display test failed.", failure);
        }
    }
}
