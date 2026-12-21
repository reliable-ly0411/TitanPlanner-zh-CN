using DirectShowLib;
using MissionPlanner.Controls;
using MissionPlanner.Joystick;
using MissionPlanner.Maps;
using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WebCamService;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    public partial class ConfigPlanner : MyUserControl, IActivate
    {
        private List<CultureInfo> _languages;
        private bool startup;
        static temp temp;
        private GroupColumnsPanel layoutRoot;
        private readonly CheckBox CHK_startFullscreen;
        private readonly CheckBox CHK_paramsOthers;
        private readonly CheckBox CHK_flightSummary;

        internal Control SettingsLayoutRoot => layoutRoot;

        public ConfigPlanner()
        {
            startup = true;

            CHK_startFullscreen = new CheckBox
            {
                Name = "CHK_startFullscreen",
                AutoSize = true,
                Text = UiText.Translate("Always start full screen")
            };
            CHK_startFullscreen.CheckedChanged += CHK_startFullscreen_CheckedChanged;

            // the parameters of a link's other aircraft, downloaded after the connect
            CHK_paramsOthers = new CheckBox
            {
                Name = "CHK_paramsOthers",
                AutoSize = true,
                Text = UiText.Translate("Download other aircraft's parameters in the background"),
                Checked = VehicleParamLoader.Enabled
            };
            CHK_paramsOthers.CheckedChanged += (sender, e) =>
                Settings.Instance[VehicleParamLoader.EnabledSetting] = CHK_paramsOthers.Checked.ToString();

            // the summary after a flight, the same setting as the summary's own Show me again
            CHK_flightSummary = new CheckBox
            {
                Name = "CHK_flightSummary",
                AutoSize = true,
                Text = UiText.Translate("Show a flight summary on disarm"),
                Checked = FlightTracking.ShowSummary
            };
            CHK_flightSummary.CheckedChanged += (sender, e) =>
                FlightTracking.ShowSummary = CHK_flightSummary.Checked;

            InitializeComponent();
            AddCustomSpeechTemplateHelp(CHK_speechcustom);
            CMB_distunits.Format += FormatUnit;
            CMB_speedunits.Format += FormatUnit;
            CMB_altunits.Format += FormatUnit;
            CMB_theme.Format += (sender, e) =>
            {
                if (e.ListItem is string filename)
                    e.Value = FormatThemeCaption(filename);
            };
            var themeCaptionTip = new ToolTip();
            CMB_theme.SelectedIndexChanged += (sender, e) =>
                themeCaptionTip.SetToolTip(CMB_theme, CMB_theme.GetItemText(CMB_theme.SelectedItem));
            CMB_theme.Disposed += (sender, e) => themeCaptionTip.Dispose();
            CMB_theme.DropDown += (sender, e) =>
            {
                SizeThemeDropDown(CMB_theme);
                PlaceDropDownWithinWorkingArea(CMB_theme);
            };
            CMB_osdcolor.DropDown += (sender, e) =>
            {
                if (CultureInfo.CurrentUICulture.Name != "zh-CN")
                    return;

                SizeHudColorDropDown(CMB_osdcolor);
                PlaceDropDownWithinWorkingArea(CMB_osdcolor);
            };
            // Format display text only; SelectedItem remains the original enum.
            CMB_Layout.Format += (sender, e) => e.Value = UiText.Translate(e.ListItem.ToString());
            CMB_severity.Format += (sender, e) => e.Value = UiText.Translate(e.ListItem.ToString());
            CMB_language.Format += (sender, e) =>
            {
                var culture = e.ListItem as CultureInfo;
                if (culture != null)
                    e.Value = culture.Name == "zh-CN" ? "中文(简体)2"
                        : culture.Name == "zh-Hans" ? "中文(简体)"
                        : culture.NativeName + " [" + culture.Name + "]";
            };
            CMB_language.DropDownWidth = 300;
            CMB_Layout.Items.Add(DisplayNames.Basic);
            CMB_Layout.Items.Add(DisplayNames.Advanced);
            CMB_Layout.Items.Add(DisplayNames.Custom);

            txt_log_dir.TextChanged += OnLogDirTextChanged;

            CMB_severity.Items.Add(SeverityLevel.Emergency);
            CMB_severity.Items.Add(SeverityLevel.Alert);
            CMB_severity.Items.Add(SeverityLevel.Critical);
            CMB_severity.Items.Add(SeverityLevel.Error);
            CMB_severity.Items.Add(SeverityLevel.Warning);
            CMB_severity.Items.Add(SeverityLevel.Notice);
            CMB_severity.Items.Add(SeverityLevel.Info);
            CMB_severity.Items.Add(SeverityLevel.Debug);

            BuildLayout();
        }

        private void BuildLayout()
        {
            SuspendLayout();
            try
            {
                BuildLayoutContents();
            }
            finally
            {
                ResumeLayout(true);
            }
        }

        private void BuildLayoutContents()
        {
            layoutRoot = new GroupColumnsPanel
            {
                Name = "layoutRoot",
                // The page is still suspended. Start at its client size so the first pass
                // doesn't wrap every group to the default Panel width before docking.
                Size = ClientSize,
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10),
                Margin = new Padding(0)
            };

            layoutRoot.SuspendLayout();
            try
            {
                layoutRoot.Controls.Add(CreateConfigurationGroup());
                layoutRoot.Controls.Add(CreateConnectivityGroup());
                layoutRoot.Controls.Add(CreateLayoutAndAppearanceGroup());
                layoutRoot.Controls.Add(CreateTelemetryGroup());
                layoutRoot.Controls.Add(CreateUnitsGroup());
                layoutRoot.Controls.Add(CreateSpeechAndAudioGroup());
                layoutRoot.Controls.Add(CreateUpdatesGroup());
#if !LIB
                layoutRoot.Controls.Add(CreateDesktopAppearanceGroup());
                layoutRoot.Controls.Add(new ToolbarBrandGroupBox
                {
                    Text = UiText.Translate(CultureInfo.CurrentUICulture.Name.StartsWith("zh-", StringComparison.Ordinal)
                        ? "顶栏品牌标志" : "Toolbar brand")
                });
#endif
                layoutRoot.Controls.Add(CreateKeyboardShortcutsGroup());

                PrepareLayoutControls(layoutRoot);
                Controls.Clear();
                Controls.Add(layoutRoot);
            }
            finally
            {
                layoutRoot.ResumeLayout(true);
            }
        }

        private void ReloadSettingsLayout()
        {
            bool wasStartingUp = startup;
            startup = true;
            try
            {
                // The page host owns visibility. Rebuilding controls must not leave the active tab hidden.
                BuildLayout();
                ThemeManager.ApplyThemeTo(this);
            }
            finally
            {
                startup = wasStartingUp;
            }
        }

        /// <summary>
        /// Lays the setting groups out in equal-width columns, putting each in turn under the shortest column, so
        /// boxes of different heights pack without gaps. Groups tagged <see cref="FullWidth"/> go under all the
        /// columns, as wide as they are together.
        /// </summary>
        private class GroupColumnsPanel : Panel
        {
            private static readonly bool ClientWidthIncludesScrollBar = Type.GetType("Mono.Runtime") != null;
            private const int MinColumnWidth = 400;
            private const int Gap = 10;

            public static readonly object FullWidth = new object();

            protected override void OnVisibleChanged(EventArgs e)
            {
                // Showing a restored settings page propagates visibility to every child.
                // Let their preferred sizes settle before packing the columns again.
                SuspendLayout();
                try
                {
                    base.OnVisibleChanged(e);
                }
                finally
                {
                    ResumeLayout(true);
                }
            }

            protected override void OnLayout(LayoutEventArgs levent)
            {
                var visible = Controls.Cast<Control>().Where(c => c.Visible).ToList();
                var groups = visible.Where(c => c.Tag != FullWidth).ToList();
                var wide = visible.Where(c => c.Tag == FullWidth).ToList();
                int width = ClientSize.Width - Padding.Horizontal;
                // Mono's client width still includes its vertical scrollbar.
                if (ClientWidthIncludesScrollBar && VerticalScroll.Visible)
                    width -= SystemInformation.VerticalScrollBarWidth;
                if (visible.Count == 0 || width <= 0)
                {
                    base.OnLayout(levent);
                    return;
                }

                int minColumnWidth = (int)Math.Ceiling(MinColumnWidth * DeviceDpi / 96.0);
                int columns = Math.Max(1, Math.Min(3, Math.Min(groups.Count, (width + Gap) / (minColumnWidth + Gap))));
                int columnWidth = Math.Max(1, (width - (columns - 1) * Gap) / columns);
                int fullWidth = columns * columnWidth + (columns - 1) * Gap;

                // the groups size their height to their content; pin their width to the column's (or all of them)
                SuspendLayout();
                foreach (var group in visible)
                {
                    // Each column includes the group's outer margins, just as the
                    // previous flow layout did. Otherwise its right margin overflows
                    // the padded viewport even when the group's border fits.
                    int groupWidth = Math.Max(1, (wide.Contains(group) ? fullWidth : columnWidth) - group.Margin.Horizontal);
                    // Docking the help table and rewrapping its descriptions both request layout.
                    // Measure the rows once after the group and the labels have their new widths.
                    var table = group.Tag == FullWidth && group.Width != groupWidth
                        ? group.Controls.OfType<TableLayoutPanel>().FirstOrDefault()
                        : null;
                    table?.SuspendLayout();
                    try
                    {
                        group.MinimumSize = Size.Empty;
                        group.MaximumSize = new Size(groupWidth, 0);
                        group.MinimumSize = new Size(groupWidth, 0);
                        group.Width = groupWidth;
                    }
                    finally
                    {
                        table?.ResumeLayout(true);
                    }
                }
                ResumeLayout(false);

                base.OnLayout(levent);

                var bottoms = new int[columns];
                var origin = DisplayRectangle.Location;
                SuspendLayout();
                foreach (var group in groups)
                {
                    int column = Array.IndexOf(bottoms, bottoms.Min());
                    group.Location = new Point(origin.X + column * (columnWidth + Gap) + group.Margin.Left,
                        origin.Y + bottoms[column] + group.Margin.Top);
                    bottoms[column] += group.Height + group.Margin.Vertical + Gap;
                }

                int bottom = bottoms.Max();
                foreach (var group in wide)
                {
                    // Width excludes the outer margins, so position and stacking
                    // must account for them just like ordinary column groups.
                    group.Location = new Point(origin.X + group.Margin.Left, origin.Y + bottom + group.Margin.Top);
                    bottom += group.Height + group.Margin.Vertical + Gap;
                }
                ResumeLayout(false);

                // the scroll range follows the groups' new places
                AdjustFormScrollbars(AutoScroll);
            }
        }

        private static void PrepareLayoutControls(Control parent)
        {
            if (!parent.HasChildren)
                return;

            // Apply sibling sizing and anchoring before laying out their parent.
            parent.SuspendLayout();
            try
            {
                foreach (Control child in parent.Controls)
                {
                    // The profile row aligns both buttons to the clipped native combo's frame.
                    if (child is TableLayoutPanel profileRow && profileRow.Controls.OfType<FlatComboFrame>().Any())
                        continue;
                    if (child is Label || child is CheckBox || child is RadioButton)
                        child.AutoSize = true;
                    if (child is Button button)
                    {
                        button.AutoSize = true;
                        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    }
                    if (child is ComboBox || child is TextBox)
                        child.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                    PrepareLayoutControls(child);
                }
            }
            finally
            {
                parent.ResumeLayout(true);
            }
        }

        private GroupBox CreateGroupBox(string title)
        {
            return new GroupBox
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10),
                Text = UiText.Translate(title),
                Margin = new Padding(5)
            };
        }

        // On Mono, a filled table feeds its previous height back into the auto-sized
        // group on every layout. Dock to the top there so the rows determine height.
        private static readonly DockStyle SettingsTableDock =
            Type.GetType("Mono.Runtime") != null ? DockStyle.Top : DockStyle.Fill;

        private static readonly bool UseNativeTableMeasurement =
            Environment.OSVersion.Platform == PlatformID.Win32NT && Type.GetType("Mono.Runtime") == null;

        // Only checkbox rows with AutoSize columns use this grid. Their preferred size
        // is independent of the offer. Let WinForms cache and invalidate the natural size.
        private sealed class CheckBoxGrid : TableLayoutPanel
        {
            public override Size GetPreferredSize(Size proposedSize)
            {
                return base.GetPreferredSize(Size.Empty);
            }
        }

        private sealed class ShortcutHelpTable : TableLayoutPanel
        {
            public override Size GetPreferredSize(Size proposedSize)
            {
                // Only the unconstrained-width probe can use the natural size.
                // The percent column needs the proposed width for wrapped descriptions.
                if (proposedSize == new Size(0, 1))
                    proposedSize = Size.Empty;

                return base.GetPreferredSize(proposedSize);
            }
        }

        private TableLayoutPanel CreateTableLayout(int columns, bool shortcutHelp = false)
        {
            var table = shortcutHelp && UseNativeTableMeasurement
                ? new ShortcutHelpTable()
                : new TableLayoutPanel();
            table.AutoSize = true;
            table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            table.Dock = SettingsTableDock;
            table.ColumnCount = columns;

            if (columns > 0)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }
            if (columns > 1)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            }
            if (columns > 2)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            }

            return table;
        }

        private FlowLayoutPanel CreateWrapFlow(FlowDirection direction = FlowDirection.LeftToRight)
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = direction,
                WrapContents = true,
                Dock = DockStyle.Top
            };
        }

        // check boxes in columns, filled across then down, so they line up rather than wrap ragged
        private TableLayoutPanel CreateCheckGrid(int columns, params CheckBox[] checks)
        {
            var grid = UseNativeTableMeasurement ? new CheckBoxGrid() : new TableLayoutPanel();
            grid.AutoSize = true;
            grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grid.ColumnCount = columns;
            grid.Margin = new Padding(0);
            // Measure the complete grid once instead of reflowing the existing rows for every checkbox.
            grid.SuspendLayout();
            try
            {
                for (int i = 0; i < columns; i++)
                    grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                for (int i = 0; i < checks.Length; i++)
                {
                    checks[i].Margin = new Padding(3, 3, 16, 3);
                    grid.Controls.Add(checks[i], i % columns, i / columns);
                }
            }
            finally
            {
                grid.ResumeLayout(true);
            }

            return grid;
        }

        private Control CreateLayoutAndAppearanceGroup()
        {
            var group = CreateGroupBox($"{label5.Text} / {label4.Text}");
            var table = CreateTableLayout(3);
            // Measure the option rows at their own preferred height, not at the previous filled height.
            table.Dock = DockStyle.Top;

            table.SuspendLayout();
            try
            {
                table.Controls.Add(label5, 0, 0);
                table.Controls.Add(CMB_Layout, 1, 0);
                table.SetColumnSpan(CMB_Layout, 2);

                table.Controls.Add(label4, 0, 1);
                table.Controls.Add(CMB_theme, 1, 1);
                table.Controls.Add(BUT_themecustom, 2, 1);

                table.Controls.Add(label93, 0, 2);
                table.Controls.Add(CMB_language, 1, 2);
                table.SetColumnSpan(CMB_language, 2);

                table.Controls.Add(label94, 0, 3);
                table.Controls.Add(CMB_osdcolor, 1, 3);
                table.SetColumnSpan(CMB_osdcolor, 2);

                var options = CreateCheckGrid(1, CHK_beta, CHK_startFullscreen, CHK_Password, CHK_AutoParamCommit,
                    chk_slowMachine, CHK_flightSummary, chk_analytics, FirmwareListSettings.CreateToggle());
                options.Margin = new Padding(0, 6, 0, 0);
                table.Controls.Add(options, 0, 4);
                table.SetColumnSpan(options, 3);

                // the maps' settings: the same windows their gears open
                var mapsFlow = CreateWrapFlow();
                var map2D = new MyButton {Text = UiText.Translate("2D Map Settings"), Width = 140, Height = 26};
                map2D.Click += (s, e) =>
                {
                    if (FlightData.instance != null)
                        FlightData.instance.ShowMap2DSettings();
                    else
                        Map2DSettingsDialog.Show(this);
                };
                var map3D = new MyButton {Text = UiText.Translate("3D Map Settings"), Width = 140, Height = 26};
                map3D.Click += (s, e) =>
                {
                    if (FlightData.instance != null)
                        FlightData.instance.ShowMap3DSettings();
                    else
                        Map3DSettingsDialog.Show(this, Map3DSettings.Load());
                };
                mapsFlow.Controls.Add(map2D);
                mapsFlow.Controls.Add(map3D);
                table.Controls.Add(mapsFlow, 0, 5);
                table.SetColumnSpan(mapsFlow, 3);
            }
            finally
            {
                table.ResumeLayout(true);
            }

            group.Controls.Add(table);
            return group;
        }

#if !LIB
        private Control CreateDesktopAppearanceGroup()
        {
            var group = CreateGroupBox("Window icon and startup image");
            group.Name = "desktopAppearanceGroup";
            group.Controls.Add(new ConfigAppearance(embedded: true));
            return group;
        }

        private sealed class ToolbarBrandGroupBox : GroupBox
        {
            private readonly ConfigToolbarBrand brand = new ConfigToolbarBrand();

            public ToolbarBrandGroupBox()
            {
                Name = "toolbarBrandGroup";
                Tag = ThemeManager.StandardGroupBoxTheme;
                AutoSize = true;
                AutoSizeMode = AutoSizeMode.GrowAndShrink;
                Padding = new Padding(10);
                Margin = new Padding(5);
                Controls.Add(brand);
            }

            public override Size GetPreferredSize(Size proposedSize)
            {
                var size = base.GetPreferredSize(proposedSize);
                var content = DisplayRectangle;
                // The column width is pinned before measuring the group. Include any wrapped rows.
                var brandSize = brand.GetPreferredSize(new Size(Math.Max(1, content.Width), 0));
                size.Height = content.Top + brandSize.Height + Padding.Bottom;
                return size;
            }
        }
#endif

        // the profile's box in a flat frame as tall as the buttons (a ComboBox is as tall as its font), made once and
        // kept as the page is laid out again (BuildLayout)
        private FlatComboFrame _profileFrame;
        private const int ConfigRowHeight = 26;

        /// <summary>
        /// Configuration, first on the page, on one row: the profile in use, its box taking the room the buttons leave,
        /// then Save, which asks for the name to keep the settings under (BUT_saveconfig_Click), and Reset in red.
        /// </summary>
        private Control CreateConfigurationGroup()
        {
            var group = CreateGroupBox("Configuration");
            var table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = SettingsTableDock,
                ColumnCount = 4,
                RowCount = 1
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            if (_profileFrame == null)
                _profileFrame = new FlatComboFrame(CMB_configprofile);
            _profileFrame.MinimumSize = new Size(120, ConfigRowHeight);
            _profileFrame.Height = ConfigRowHeight;
            _profileFrame.Margin = new Padding(3);
            _profileFrame.Anchor = AnchorStyles.Left | AnchorStyles.Right;

            label_configprofile.AutoSize = true;
            label_configprofile.Anchor = AnchorStyles.Left;
            label_configprofile.Margin = new Padding(3, 3, 12, 3);

            BUT_saveconfig.Size = new Size(70, ConfigRowHeight);
            BUT_saveconfig.Margin = new Padding(8, 3, 3, 3);
            BUT_saveconfig.Anchor = AnchorStyles.None;

            // every setting back to its default, in red as the parameter list's Write Params: it can't be undone
            var reset = new MyButton
            {
                Text = UiText.Translate("Reset"),
                Size = new Size(70, ConfigRowHeight),
                Margin = new Padding(3),
                Anchor = AnchorStyles.None
            };
            TuningLayout.StyleWrite(reset);
            reset.Click += (s, e) => ResetAllSettings();

            table.Controls.Add(label_configprofile, 0, 0);
            table.Controls.Add(_profileFrame, 1, 0);
            table.Controls.Add(BUT_saveconfig, 2, 0);
            table.Controls.Add(reset, 3, 0);

            group.Controls.Add(table);
            return group;
        }

        /// <summary>
        /// Reset: once confirmed, TitanPlanner closes and starts again with the settings in use (the
        /// current profile's) back to their defaults, as at a first launch (Program.RestartResettingSettings).
        /// </summary>
        private void ResetAllSettings()
        {
            var profile = Settings.CurrentConfigName;
            var question = profile == "Default"
                ? UiText.Translate("Reset all settings to their defaults?\n\nTitanPlanner will close and start again.")
                : UiText.Format($"Reset all settings to their defaults in the '{profile}' profile?\n\nTitanPlanner will close and start again.");
            if (CustomMessageBox.Show(question, UiText.Translate("Reset All Settings"), MessageBoxButtons.YesNo) != (int) DialogResult.Yes)
                return;

            Program.RestartResettingSettings();
        }

        /// <summary>
        /// The keyboard shortcuts, by where they work, read from their [KeyboardShortcut] declarations: a shortcut
        /// added or changed in the code shows here as it is.
        /// </summary>
        private static string ShortcutHelpText(string source, bool heading)
        {
            if (string.IsNullOrEmpty(source) || CultureInfo.CurrentUICulture.Name != "zh-CN")
                return source;

            // Keep shortcut wording separate from other screens that use the same English label.
            string key = (heading ? "Shortcut heading: " : "Shortcut help: ") + source;
            string translated = UiText.Translate(key);
            return translated == key ? source : translated + (heading ? " / " : Environment.NewLine) + source;
        }

        private Control CreateKeyboardShortcutsGroup()
        {
            var group = CreateGroupBox("Keyboard Shortcuts");
            group.Text = ShortcutHelpText("Keyboard Shortcuts", heading: true);
            group.Tag = GroupColumnsPanel.FullWidth;
            // Measure the descriptions against the available row, not a new GroupBox's width.
            // SizeChanged still handles column rounding, scrollbars and later resizes.
            group.Width = Math.Max(1, layoutRoot.ClientSize.Width - layoutRoot.Padding.Horizontal - group.Margin.Horizontal);
            var table = CreateTableLayout(2, shortcutHelp: true);
            // Let the parent grow to the table's preferred height, not the previous filled height.
            table.Dock = DockStyle.Top;
            var descriptions = new List<Label>();
            var keysLabels = new List<Label>();

            // Fill the detached table before measuring it. Each cell add and header span
            // would otherwise lay out the rows already in the table.
            table.SuspendLayout();
            try
            {
                string scope = null;
                int row = 0;
                foreach (var shortcut in KeyboardShortcuts.All)
                {
                    if (shortcut.Scope != scope)
                    {
                        scope = shortcut.Scope;
                        var header = new Label
                        {
                            AutoSize = true,
                            Text = ShortcutHelpText(scope, heading: true),
                            Margin = new Padding(3, row == 0 ? 3 : 12, 3, 3)
                        };
                        header.Font = new Font(header.Font, FontStyle.Bold);
                        table.Controls.Add(header, 0, row);
                        table.SetColumnSpan(header, 2);
                        row++;
                    }

                    var keys = new Label
                    {
                        AutoSize = true,
                        Text = shortcut.KeysText,
                        Margin = new Padding(15, 3, 20, 3)
                    };
                    var description = new Label
                    {
                        AutoSize = true,
                        Text = ShortcutHelpText(shortcut.Description, heading: false)
                    };
                    keysLabels.Add(keys);
                    descriptions.Add(description);
                    table.Controls.Add(keys, 0, row);
                    table.Controls.Add(description, 1, row);
                    row++;
                }
            }
            finally
            {
                table.ResumeLayout(true);
            }

            group.Controls.Add(table);
            // All languages must measure long descriptions within the visible settings width.
            Action constrainDescriptions = () =>
            {
                if (group.ClientSize.Width <= 0)
                    return;
                int keysWidth = keysLabels.Count == 0 ? 0 : keysLabels.Max(label => label.PreferredWidth + label.Margin.Horizontal);
                int width = Math.Max(1, group.ClientSize.Width - group.Padding.Horizontal - table.Margin.Horizontal - keysWidth - 6);
                int firstChanged = descriptions.FindIndex(description => description.MaximumSize.Width != width);
                if (firstChanged < 0)
                    return;

                // Avoid laying out the whole shortcut table for each changed description.
                table.SuspendLayout();
                try
                {
                    for (int i = firstChanged; i < descriptions.Count; i++)
                        if (descriptions[i].MaximumSize.Width != width)
                            descriptions[i].MaximumSize = new Size(width, 0);
                }
                finally
                {
                    table.ResumeLayout(true);
                }
            };
            group.SizeChanged += (sender, args) => constrainDescriptions();
            constrainDescriptions();
            return group;
        }

        private static void AddCustomSpeechTemplateHelp(CheckBox control)
        {
            if (!string.Equals(CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.Ordinal))
                return;
            var tip = new ToolTip();
            tip.SetToolTip(control, UiText.Translate(
                "Template variables: {wpn} waypoint, {alt} altitude, {gsp} ground speed. Keep the braces and variable names unchanged."));
            control.Disposed += (sender, args) => tip.Dispose();
        }

        private Control CreateSpeechAndAudioGroup()
        {
            var group = CreateGroupBox(label95.Text);
            var table = CreateTableLayout(2);

            table.SuspendLayout();
            try
            {
                table.Controls.Add(CHK_enablespeech, 0, 0);
                table.SetColumnSpan(CHK_enablespeech, 2);

                // what is spoken, in two even columns under Enable speech
                var speech = CreateCheckGrid(2, CHK_speechArmedOnly, CHK_speechwaypoint, CHK_speechmode, CHK_speechbattery,
                    CHK_speechaltwarning, CHK_speechlowspeed, CHK_speecharmdisarm, CHK_speechadsb, CHK_speechcustom);
                speech.Margin = new Padding(16, 0, 0, 6);
                table.Controls.Add(speech, 0, 1);
                table.SetColumnSpan(speech, 2);

                // the autopilot's messages spoken, by severity
                var severityLabel = new Label
                {
                    AutoSize = true, Text = UiText.Translate("Lowest severity"), Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 10, 3)
                };
                table.Controls.Add(severityLabel, 0, 2);
                CMB_severity.Anchor = AnchorStyles.Left;
                table.Controls.Add(CMB_severity, 1, 2);
                label8.Margin = new Padding(3, 2, 3, 8);
                table.Controls.Add(label8, 0, 3);
                table.SetColumnSpan(label8, 2);

                int audioRow = 4;
#if !LIB
                if (Environment.OSVersion.Platform == PlatformID.Win32NT &&
                    Type.GetType("Mono.Runtime") == null && Speech.EnhancedSpeechLanguage)
                {
                    AddChineseVoiceSettings(group, table, audioRow);
                    audioRow += 2;
                }
#endif
                table.Controls.Add(BUT_Vario, 0, audioRow);
                table.SetColumnSpan(BUT_Vario, 2);
            }
            finally
            {
                table.ResumeLayout(true);
            }

            group.Controls.Add(table);
            return group;
        }

        private Control CreateUpdatesGroup()
        {
            var group = CreateGroupBox("Updates");
            var table = CreateTableLayout(1);

            // the running build and how many releases behind it is, filled in once GitHub answers
            var lblBuild = new Label
            {
                Text = UiText.Translate("Comparing this build with the releases..."),
                AutoSize = true,
                Margin = new Padding(3, 3, 3, 6)
            };
            table.Controls.Add(lblBuild, 0, 0);
            Task.Run(() => Utilities.Update.DescribeRunningBuild()).ContinueWith(t =>
            {
                if (!lblBuild.IsDisposed)
                    lblBuild.Text = t.Status == TaskStatus.RanToCompletion
                        ? t.Result
                        : UiText.Translate("Couldn't compare this build with the releases.");
            }, TaskScheduler.FromCurrentSynchronizationContext());

            var btnCheckUpdate = new MyButton
            {
                Text = UiText.Translate("Check for Updates"),
                AutoSize = true
            };
            btnCheckUpdate.Click += BtnCheckUpdate_Click;
            table.Controls.Add(btnCheckUpdate, 0, 1);

            var btnBetaUpdate = new MyButton
            {
                Text = UiText.Translate("Download tested build"),
                AutoSize = true
            };
            btnBetaUpdate.Click += BtnBetaUpdate_Click;
            table.Controls.Add(btnBetaUpdate, 0, 2);

            var lnkReleases = new LinkLabel
            {
                Text = UiText.Translate("Manual downloads (GitHub releases)"),
                AutoSize = true,
                Margin = new Padding(3, 6, 3, 3)
            };
            lnkReleases.LinkClicked += LnkReleases_LinkClicked;
            table.Controls.Add(lnkReleases, 0, 3);

            // wrap the text to the group's width, as the speech options do
            group.SizeChanged += (s, e) => lblBuild.MaximumSize = new Size(
                Math.Max(1, group.DisplayRectangle.Width - table.Padding.Horizontal - lblBuild.Margin.Horizontal), 0);

            var updateNotice = new Label
            {
                AutoSize = true,
                Text = UiText.Translate("Download updates from this fork to keep both Chinese language options. Extract the complete package to a new folder."),
                Margin = new Padding(3, 8, 3, 3)
            };
            table.SizeChanged += (sender, e) => updateNotice.MaximumSize =
                new Size(Math.Max(1, table.ClientSize.Width - updateNotice.Margin.Horizontal), 0);
            table.Controls.Add(updateNotice, 0, 4);

            group.Controls.Add(table);
            return group;
        }

        private void LnkReleases_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Utilities.Update.ForkReleasePage ?? "https://github.com/reliable-ly0411/TitanPlanner-zh-CN/releases")
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.ToString(), Strings.ERROR);
            }
        }

        private void BtnCheckUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                if (Program.WindowsStoreApp)
                {
                    return;
                }
                Utilities.Update.CheckForUpdate(true);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.ToString(), Strings.ERROR);
            }
        }

        private void BtnBetaUpdate_Click(object sender, EventArgs e)
        {
            try
            {
                Utilities.Update.dobeta = true;
                if (Control.ModifierKeys == Keys.Control)
                {
                    Utilities.Update.domaster = true;
                    CustomMessageBox.Show(UiText.Translate("This will update to MASTER release"));
                }

                Utilities.Update.DoUpdate();
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.ToString(), Strings.ERROR);
            }
        }

        private Control CreateTelemetryGroup()
        {
            var group = CreateGroupBox(label101.Text);
            var table = CreateTableLayout(2);

            table.Controls.Add(label102, 0, 0);
            table.Controls.Add(CMB_rateattitude, 1, 0);

            table.Controls.Add(label103, 0, 1);
            table.Controls.Add(CMB_rateposition, 1, 1);

            table.Controls.Add(label104, 0, 2);
            table.Controls.Add(CMB_ratestatus, 1, 2);

            table.Controls.Add(label107, 0, 3);
            table.Controls.Add(CMB_raterc, 1, 3);

            table.Controls.Add(label33, 0, 4);
            table.Controls.Add(CMB_ratesensors, 1, 4);

            // presets, in Hz for attitude, position, mode/status, RC and sensors
            var presets = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 6, 0, 0)
            };
            presets.Controls.Add(RatePresetButton("Fast", 4, 4, 4, 4, 4));
            // CurrentState's defaults
            presets.Controls.Add(RatePresetButton("Medium", 4, 2, 2, 2, 2));
            presets.Controls.Add(RatePresetButton("Slow", 2, 1, 1, 0, 1));
            table.Controls.Add(presets, 0, 5);
            table.SetColumnSpan(presets, 2);

            group.Controls.Add(table);
            return group;
        }

        private MyButton RatePresetButton(string text, int attitude, int position, int status, int rc, int sensors)
        {
            var button = new MyButton {Text = UiText.Translate(text), AutoSize = true};
            button.Click += (s, e) => SetRates(attitude, position, status, rc, sensors);
            return button;
        }

        // sets the rate boxes, then applies each as choosing it in its box does: saved, and requested of the vehicle
        private void SetRates(int attitude, int position, int status, int rc, int sensors)
        {
            startup = true;
            try
            {
                CMB_rateattitude.Text = attitude.ToString();
                CMB_rateposition.Text = position.ToString();
                CMB_ratestatus.Text = status.ToString();
                CMB_raterc.Text = rc.ToString();
                CMB_ratesensors.Text = sensors.ToString();
            }
            finally
            {
                startup = false;
            }

            try
            {
                CMB_rateattitude_SelectedIndexChanged(CMB_rateattitude, EventArgs.Empty);
                CMB_rateposition_SelectedIndexChanged(CMB_rateposition, EventArgs.Empty);
                CMB_ratestatus_SelectedIndexChanged(CMB_ratestatus, EventArgs.Empty);
                CMB_raterc_SelectedIndexChanged(CMB_raterc, EventArgs.Empty);
                CMB_ratesensors_SelectedIndexChanged(CMB_ratesensors, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(ex.Message, Strings.ERROR);
            }
        }

        private Control CreateUnitsGroup()
        {
            var group = CreateGroupBox("Units");
            var table = CreateTableLayout(2);

            table.Controls.Add(label97, 0, 0);
            table.Controls.Add(CMB_distunits, 1, 0);

            table.Controls.Add(label98, 0, 1);
            table.Controls.Add(CMB_speedunits, 1, 1);

            table.Controls.Add(label6, 0, 2);
            table.Controls.Add(CMB_altunits, 1, 2);

            table.Controls.Add(label99, 0, 3);
            table.SetColumnSpan(label99, 2);

            group.Controls.Add(table);
            return group;
        }

        private Control CreateConnectivityGroup()
        {
            var group = CreateGroupBox("Connection && Data");
            var table = CreateTableLayout(3);

            table.SuspendLayout();
            try
            {
                table.Controls.Add(label7, 0, 0);
                table.Controls.Add(num_gcsid, 1, 0);
                table.SetColumnSpan(num_gcsid, 2);

                var checks = CreateCheckGrid(1, CHK_loadwponconnect, CHK_resetapmonconnect, CHK_autoconnectusb,
                    chk_norcreceiver, CHK_params_bg, CHK_paramsOthers, CHK_mavdebug);
                checks.Margin = new Padding(0, 4, 0, 4);
                table.Controls.Add(checks, 0, 1);
                table.SetColumnSpan(checks, 3);

                txt_log_dir.Width = 260;
                txt_log_dir.MaximumSize = new Size(500, txt_log_dir.Height);
                // stretch with the column rather than run into the Browse button when the group is narrower
                txt_log_dir.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                table.Controls.Add(label3, 0, 2);
                table.Controls.Add(txt_log_dir, 1, 2);
                table.Controls.Add(BUT_logdirbrowse, 2, 2);

                table.Controls.Add(BUT_Joystick, 0, 3);
                table.SetColumnSpan(BUT_Joystick, 3);
            }
            finally
            {
                table.ResumeLayout(true);
            }

            group.Controls.Add(table);
            return group;
        }

        // Called every time that this control is made current in the backstage view
        public void Activate()
        {
            startup = true; // flag to ignore changes while we programatically populate controls
            if (MainV2.DisplayConfiguration.displayName == DisplayNames.Advanced)
            {
                CMB_Layout.SelectedIndex = 1;
            }
            else if (MainV2.DisplayConfiguration.displayName == DisplayNames.Basic)
            {
                CMB_Layout.SelectedIndex = 0;
            }
            else if (MainV2.DisplayConfiguration.displayName == DisplayNames.Custom)
            {
                CMB_Layout.SelectedIndex = 2;
            }
            else
            {
                CMB_Layout.SelectedIndex = 0;
            }

            if (!MainV2.DisplayConfiguration.displayPlannerLayout)
            {
                label5.Visible = false;
                CMB_Layout.Visible = false;
            }

            CMB_osdcolor.DataSource = Enum.GetNames(typeof(KnownColor));
            if (CultureInfo.CurrentUICulture.Name == "zh-CN")
            {
                SizeHudColorDropDown(CMB_osdcolor);
            }

            // set distance/speed unit states
            CMB_distunits.DataSource = Enum.GetNames(typeof(distances));
            CMB_speedunits.DataSource = Enum.GetNames(typeof(speeds));
            CMB_altunits.DataSource = Enum.GetNames(typeof(altitudes));

            CMB_theme.DataSource = ThemeManager.ThemeNames;

            CMB_theme.SelectedItem = MatchActiveThemeFilename(ThemeManager.ThemeNames, ThemeManager.thmColor.strThemeName);

            num_gcsid.Maximum = uint.MaxValue;
            num_gcsid.Value = MAVLinkInterface.gcssysid;

            // setup severity selection
            if (Settings.Instance["severity"] != null)
            {
                CMB_severity.SelectedIndex = Settings.Instance.GetInt32("severity");
            }
            else
            {
                CMB_severity.SelectedIndex = 4;  // SeverityLevel.Warning
                Settings.Instance["severity"] = CMB_severity.SelectedIndex.ToString();
            }

            SetupLanguageSelector();

            // setup up camera button states
            if (MainV2.cam != null)
            {
                BUT_videostart.Enabled = false;
            }
            else
            {
                BUT_videostart.Enabled = true;
            }

            // Sync HUD overlay checkbox with saved setting
            CHK_hudshow.Checked = Settings.Instance.GetBoolean("CHK_hudshow", FlightData.myhud.hudon);

            // setup speech states
            SetCheckboxFromConfig("speechenable", CHK_enablespeech);
            SetCheckboxFromConfig("speechwaypointenabled", CHK_speechwaypoint);
            SetCheckboxFromConfig("speechmodeenabled", CHK_speechmode);
            SetCheckboxFromConfig("speechcustomenabled", CHK_speechcustom);
            SetCheckboxFromConfig("speechbatteryenabled", CHK_speechbattery);
            SetCheckboxFromConfig("speechaltenabled", CHK_speechaltwarning);
            SetCheckboxFromConfig("speecharmenabled", CHK_speecharmdisarm);
            SetCheckboxFromConfig("speechlowspeedenabled", CHK_speechlowspeed);
            SetCheckboxFromConfig("speechadsbenabled", CHK_speechadsb);
#if !LIB
            RefreshChineseVoiceSettings();
#endif
            SetCheckboxFromConfig("beta_updates", CHK_beta);
            SetCheckboxFromConfig("password_protect", CHK_Password);
            SetCheckboxFromConfig("norcreceiver", chk_norcreceiver);
            SetCheckboxFromConfig("autoParamCommit", CHK_AutoParamCommit);
            SetCheckboxFromConfig("Params_BG", CHK_params_bg);
            SetCheckboxFromConfig("SlowMachine", chk_slowMachine);
            SetCheckboxFromConfig("speech_armed_only", CHK_speechArmedOnly);
            // what is spoken shown as speech is on or off, ADS-B alerts too (the designer showed it alone, unticked)
            ShowSpeechOptions(CHK_enablespeech.Checked);

            // get wps on connect
            SetCheckboxFromConfig("loadwpsonconnect", CHK_loadwponconnect);

            // setup other config state
            SetCheckboxFromConfig("CHK_resetapmonconnect", CHK_resetapmonconnect);

            CMB_rateattitude.Text = MainV2.comPort.MAV.cs.rateattitude.ToString();
            CMB_rateposition.Text = MainV2.comPort.MAV.cs.rateposition.ToString();
            CMB_raterc.Text = MainV2.comPort.MAV.cs.raterc.ToString();
            CMB_ratestatus.Text = MainV2.comPort.MAV.cs.ratestatus.ToString();
            CMB_ratesensors.Text = MainV2.comPort.MAV.cs.ratesensors.ToString();

            SetCheckboxFromConfig("analyticsoptout", chk_analytics);

            SetCheckboxFromConfig("CHK_GDIPlus", CHK_GDIPlus);

            CHK_AutoParamCommit.Visible = MainV2.DisplayConfiguration.displayParamCommitButton;

            CHK_startFullscreen.Checked = Settings.Instance.GetBoolean("always_fullscreen", true);

            //set hud color state
            var hudcolor = Settings.Instance["hudcolor"];
            if (hudcolor != null)
            {
                var index = CMB_osdcolor.Items.IndexOf(hudcolor ?? "White");
                try
                {
                    CMB_osdcolor.SelectedIndex = index;
                }
                catch
                {
                }
            }


            RestoreUnitSelection(CMB_distunits, Settings.Instance["distunits"]);
            RestoreUnitSelection(CMB_speedunits, Settings.Instance["speedunits"]);
            RestoreUnitSelection(CMB_altunits, Settings.Instance["altunits"]);

            try
            {
                if (Settings.Instance["video_device"] != null)
                {
                    CMB_videosources_Click(this, null);
                    var device = Settings.Instance.GetInt32("video_device");
                    if(CMB_videosources.Items.Count > device)
                        CMB_videosources.SelectedIndex = device;

                    if (Settings.Instance["video_options"] != "" && CMB_videosources.Text != "")
                    {
                        CMB_videoresolutions.SelectedIndex = Settings.Instance.GetInt32("video_options");
                    }
                }
            }
            catch
            {
            }


            txt_log_dir.Text = Settings.Instance.LogDir;

            // the map's settings (the Map & Display group these controls were in) are the 2D map's settings window's
            // now (Map2DSettingsDialog): their controls here aren't shown, or loaded, so they write nothing

            CHK_autoconnectusb.Checked = Settings.Instance.GetBoolean("auto_connect_usb", true);

            EnsureVideoSourcesLoaded();

            LoadConfigProfiles();

            startup = false;
        }

        private void EnsureVideoSourcesLoaded()
        {
            if (MainV2.MONO)
                return;

            try
            {
                if (CMB_videosources.Items.Count == 0)
                {
                    CMB_videosources_Click(this, null);
                }

                if (Settings.Instance["video_device"] != null)
                {
                    var device = Settings.Instance.GetInt32("video_device");
                    if (CMB_videosources.Items.Count > device)
                        CMB_videosources.SelectedIndex = device;
                }

                if (Settings.Instance["video_options"] != null && CMB_videosources.Text != "" && CMB_videoresolutions.Items.Count > 0)
                {
                    CMB_videoresolutions.SelectedIndex = Math.Min(Settings.Instance.GetInt32("video_options"), CMB_videoresolutions.Items.Count - 1);
                }
            }
            catch
            {
            }
        }

        private void BUT_videostart_Click(object sender, EventArgs e)
        {
            if (MainV2.MONO)
                return;

            // stop first
            BUT_videostop_Click(sender, e);

            var bmp = (GCSBitmapInfo)CMB_videoresolutions.SelectedItem;

            try
            {
                MainV2.cam = new Capture(CMB_videosources.SelectedIndex, bmp.Media);

                MainV2.cam.Start();

                Settings.Instance["video_device"] = CMB_videosources.SelectedIndex.ToString();

                Settings.Instance["video_options"] = CMB_videoresolutions.SelectedIndex.ToString();

                BUT_videostart.Enabled = false;
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Camera Fail: ") + ex.Message);
            }
        }

        private void BUT_videostop_Click(object sender, EventArgs e)
        {
            BUT_videostart.Enabled = true;
            if (MainV2.cam != null)
            {
                MainV2.cam.Dispose();
                MainV2.cam = null;
            }
        }

        private void CMB_videosources_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (MainV2.MONO)
                return;

            int hr;
            int count;
            int size;
            object o;
            IBaseFilter capFilter = null;
            ICaptureGraphBuilder2 capGraph = null;
            AMMediaType media = null;
            VideoInfoHeader v;
            VideoStreamConfigCaps c;
            var modes = new List<GCSBitmapInfo>();

            // Get the ICaptureGraphBuilder2
            capGraph = (ICaptureGraphBuilder2)new CaptureGraphBuilder2();
            var m_FilterGraph = (IFilterGraph2)new FilterGraph();

            DsDevice[] capDevices;
            capDevices = DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice);

            // Add the video device
            hr = m_FilterGraph.AddSourceFilterForMoniker(capDevices[CMB_videosources.SelectedIndex].Mon, null,
                "Video input", out capFilter);
            try
            {
                DsError.ThrowExceptionForHR(hr);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Can not add video source\n") + ex);
                return;
            }

            // Find the stream config interface
            hr = capGraph.FindInterface(PinCategory.Capture, MediaType.Video, capFilter, typeof(IAMStreamConfig).GUID,
                out o);
            DsError.ThrowExceptionForHR(hr);

            var videoStreamConfig = o as IAMStreamConfig;
            if (videoStreamConfig == null)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to get IAMStreamConfig"));
                return;
            }

            hr = videoStreamConfig.GetNumberOfCapabilities(out count, out size);
            DsError.ThrowExceptionForHR(hr);
            var TaskMemPointer = Marshal.AllocCoTaskMem(size);
            for (var i = 0; i < count; i++)
            {
                var ptr = IntPtr.Zero;

                hr = videoStreamConfig.GetStreamCaps(i, out media, TaskMemPointer);
                v = (VideoInfoHeader)Marshal.PtrToStructure(media.formatPtr, typeof(VideoInfoHeader));
                c = (VideoStreamConfigCaps)Marshal.PtrToStructure(TaskMemPointer, typeof(VideoStreamConfigCaps));
                modes.Add(new GCSBitmapInfo(v.BmiHeader.Width, v.BmiHeader.Height, c.MaxFrameInterval,
                    c.VideoStandard.ToString(), media));
            }
            Marshal.FreeCoTaskMem(TaskMemPointer);
            DsUtils.FreeAMMediaType(media);

            CMB_videoresolutions.DataSource = modes;

            if (Settings.Instance["video_options"] != "" && CMB_videosources.Text != "")
            {
                try
                {
                    CMB_videoresolutions.SelectedIndex = Settings.Instance.GetInt32("video_options");
                }
                catch
                {
                } // ignore bad entries
            }
        }

        private void CHK_hudshow_CheckedChanged(object sender, EventArgs e)
        {
            FlightData.myhud.hudon = CHK_hudshow.Checked;
            Settings.Instance["CHK_hudshow"] = CHK_hudshow.Checked.ToString();
        }

        private void CHK_enablespeech_CheckedChanged(object sender, EventArgs e)
        {
            MainV2.speechEnable = CHK_enablespeech.Checked;
#if !LIB
            if (voicePreview != null)
                voicePreview.Enabled = CHK_enablespeech.Checked && MainV2.speechEngine is Speech;
#endif
            Settings.Instance["speechenable"] = CHK_enablespeech.Checked.ToString();
            if (MainV2.speechEngine != null)
                MainV2.speechEngine.SpeakAsyncCancelAll();

            ShowSpeechOptions(CHK_enablespeech.Checked);
        }

        // what is spoken, shown only while speech is on
        private void ShowSpeechOptions(bool shown)
        {
            foreach (var check in new Control[]
                     {
                         CHK_speechArmedOnly, CHK_speechwaypoint, CHK_speechaltwarning, CHK_speechbattery,
                         CHK_speechcustom, CHK_speechmode, CHK_speecharmdisarm, CHK_speechlowspeed, CHK_speechadsb
                     })
                check.Visible = shown;
        }

        private void CMB_severity_SelectedIndexChanged(object sender, EventArgs e)
        {
            Settings.Instance["severity"] = CMB_severity.SelectedIndex.ToString();
        }

        private void SetupLanguageSelector()
        {
            // setup language selection
            var cultureCodes = new[]
            {
                "en-US", "zh-Hans", "zh-CN", "zh-TW", "ru-RU", "Fr", "Pl", "it-IT", "es-ES", "de-DE", "ja-JP", "id-ID", "ko-KR",
                "ar", "pt", "tr", "ru-KZ", "uk"
            };

            _languages = cultureCodes
                .Select(CultureInfoEx.GetCultureInfo)
                .Where(c => c != null)
                .ToList();

            CMB_language.DisplayMember = "NativeName";
            CMB_language.DataSource = _languages;
            var currentUiCulture = string.IsNullOrEmpty(Settings.Instance["language"])
                ? Thread.CurrentThread.CurrentUICulture
                : CultureInfoEx.GetCultureInfo(Settings.Instance["language"]) ?? Thread.CurrentThread.CurrentUICulture;

            // Prefer the exact variant before its parent (zh-CN inherits zh-Hans).
            CMB_language.SelectedItem = _languages.FirstOrDefault(c => c.Name == currentUiCulture.Name)
                ?? _languages.FirstOrDefault(c => currentUiCulture.IsChildOf(c));

        }

        private void CMB_language_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selectedCulture = CMB_language.SelectedItem as CultureInfo;
            if (startup || selectedCulture == null || Settings.Instance["language"] == selectedCulture.Name)
                return;

            // Save the preference for the next launch. Keep this session's UI and
            // vehicle connection intact instead of partially relocalizing and closing.
            var previousLanguage = Settings.Instance["language"];
            Settings.Instance["language"] = selectedCulture.Name;
            try
            {
                Settings.Instance.Save();
            }
            catch (Exception ex)
            {
                Settings.Instance["language"] = previousLanguage;
                startup = true;
                try
                {
                    CMB_language.SelectedItem = _languages.FirstOrDefault(c => c.Name == previousLanguage)
                        ?? _languages.FirstOrDefault(c => c.Name == Thread.CurrentThread.CurrentUICulture.Name)
                        ?? _languages.FirstOrDefault(c => Thread.CurrentThread.CurrentUICulture.IsChildOf(c));
                }
                finally
                {
                    startup = false;
                }
                CustomMessageBox.Show(ex.Message, Strings.ERROR);
                return;
            }

            CustomMessageBox.Show(UiText.Translate(
                "Language saved. It will take effect the next time you start TitanPlanner. You can continue working in this session."));
        }

        private void CMB_osdcolor_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
/*
            if (CMB_osdcolor.Text != "")
            {
                Settings.Instance["hudcolor"] = CMB_osdcolor.Text;
                FlightData.myhud.hudcolor =
                    Color.FromKnownColor((KnownColor)Enum.Parse(typeof(KnownColor), CMB_osdcolor.Text));
            }
            */
        }

        private void CHK_speechwaypoint_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechwaypointenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = UiText.Translate("Heading to Waypoint {wpn}");
                if (Settings.Instance["speechwaypoint"] != null)
                    speechstring = Settings.Instance["speechwaypoint"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Notification"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechwaypoint"] = speechstring;
            }
        }

        private void CHK_speechmode_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechmodeenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = SpeechWording.Default("Mode changed to {mode}");
                if (Settings.Instance["speechmode"] != null)
                    speechstring = Settings.Instance["speechmode"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Notification"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechmode"] = speechstring;
            }
        }

        private static string PeriodicSpeechEditorDefault(string saved)
        {
            return saved ?? SpeechWording.Default("Heading to Waypoint {wpn}, altitude is {alt}, Ground speed is {gsp} ");
        }

        private void CHK_speechcustom_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechcustomenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = PeriodicSpeechEditorDefault(Settings.Instance["speechcustom"]);
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Notification"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechcustom"] = speechstring;
            }
        }

        private void BUT_rerequestparams_Click(object sender, EventArgs e)
        {
            if (!MainV2.comPort.BaseStream.IsOpen)
                return;
            ((MyButton)sender).Enabled = false;
            try
            {
                MainV2.comPort.getParamList();
            }
            catch
            {
                CustomMessageBox.Show(UiText.Translate("Error: getting param list"));
            }


            ((MyButton)sender).Enabled = true;
            startup = true;


            startup = false;
        }

        private void CHK_speechbattery_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechbatteryenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = SpeechWording.Default("WARNING, Battery at {batv} Volt, {batp} percent");
                if (Settings.Instance["speechbattery"] != null)
                    speechstring = Settings.Instance["speechbattery"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Notification"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechbattery"] = speechstring;

                speechstring = "9.6";
                if (Settings.Instance["speechbatteryvolt"] != null)
                    speechstring = Settings.Instance["speechbatteryvolt"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Battery Level"), UiText.Translate("What Voltage do you want to warn at?"), ref speechstring))
                    return;
                Settings.Instance["speechbatteryvolt"] = speechstring;

                speechstring = "20";
                if (Settings.Instance["speechbatterypercent"] != null)
                    speechstring = Settings.Instance["speechbatterypercent"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Battery Level"), UiText.Translate("What percentage do you want to warn at?"), ref speechstring))
                    return;
                Settings.Instance["speechbatterypercent"] = speechstring;
            }
        }

        private void BUT_Joystick_Click(object sender, EventArgs e)
        {
            JoystickSetup.Open();
        }

        private static void FormatUnit(object sender, ListControlConvertEventArgs e)
        {
            if (e.ListItem is string key)
                e.Value = UiText.Translate(key);
        }

        private static void RestoreUnitSelection(ComboBox combo, string savedKey)
        {
            if (savedKey == null)
                return;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i] as string, savedKey, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }

        private void CMB_distunits_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup || !(CMB_distunits.SelectedItem is string key))
                return;
            Settings.Instance["distunits"] = key;
            MainV2.instance.ChangeUnits();
        }

        private void CMB_speedunits_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup || !(CMB_speedunits.SelectedItem is string key))
                return;
            Settings.Instance["speedunits"] = key;
            MainV2.instance.ChangeUnits();
        }

        private void CMB_rateattitude_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance[((ComboBox)sender).Name] = ((ComboBox)sender).Text;
            MainV2.comPort.MAV.cs.rateattitude = int.Parse(((ComboBox)sender).Text);

            CurrentState.rateattitudebackup = MainV2.comPort.MAV.cs.rateattitude;

            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.EXTRA1, MainV2.comPort.MAV.cs.rateattitude);
            // request attitude
            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.EXTRA2, MainV2.comPort.MAV.cs.rateattitude);
            // request vfr
        }

        private void CMB_rateposition_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance[((ComboBox)sender).Name] = ((ComboBox)sender).Text;
            MainV2.comPort.MAV.cs.rateposition = int.Parse(((ComboBox)sender).Text);

            CurrentState.ratepositionbackup = MainV2.comPort.MAV.cs.rateposition;

            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.POSITION, MainV2.comPort.MAV.cs.rateposition);
            // request gps
        }

        private void CMB_ratestatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance[((ComboBox)sender).Name] = ((ComboBox)sender).Text;
            MainV2.comPort.MAV.cs.ratestatus = int.Parse(((ComboBox)sender).Text);

            CurrentState.ratestatusbackup = MainV2.comPort.MAV.cs.ratestatus;

            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.EXTENDED_STATUS, MainV2.comPort.MAV.cs.ratestatus);
            // mode
        }

        private void CMB_raterc_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance[((ComboBox)sender).Name] = ((ComboBox)sender).Text;
            MainV2.comPort.MAV.cs.raterc = int.Parse(((ComboBox)sender).Text);

            CurrentState.ratercbackup = MainV2.comPort.MAV.cs.raterc;

            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.RC_CHANNELS, MainV2.comPort.MAV.cs.raterc);
            // request rc info
        }

        private void CMB_ratesensors_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance[((ComboBox)sender).Name] = ((ComboBox)sender).Text;
            MainV2.comPort.MAV.cs.ratesensors = int.Parse(((ComboBox)sender).Text);

            CurrentState.ratesensorsbackup = MainV2.comPort.MAV.cs.ratesensors;

            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.EXTRA3, MainV2.comPort.MAV.cs.ratesensors);
            // request extra stuff - tridge
            MainV2.comPort.requestDatastream(MAVLink.MAV_DATA_STREAM.RAW_SENSORS, MainV2.comPort.MAV.cs.ratesensors);
            // request raw sensor
        }

        private void CHK_mavdebug_CheckedChanged(object sender, EventArgs e)
        {
            MainV2.comPort.debugmavlink = CHK_mavdebug.Checked;
        }

        private void CHK_resetapmonconnect_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance[((CheckBox)sender).Name] = ((CheckBox)sender).Checked.ToString();
        }




        private void CHK_speechaltwarning_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechaltenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = SpeechWording.Default("WARNING, low altitude {alt}");
                if (Settings.Instance["speechalt"] != null)
                    speechstring = Settings.Instance["speechalt"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Notification"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechalt"] = speechstring;

                speechstring = "2";
                if (Settings.Instance["speechaltheight"] != null)
                    speechstring = Settings.Instance["speechaltheight"].ToString();
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Min Alt"), UiText.Translate("What altitude do you want to warn at? (relative to home)"),
                        ref speechstring))
                    return;
                Settings.Instance["speechaltheight"] = (double.Parse(speechstring) / CurrentState.multiplieralt).ToString();
                // save as m
            }
        }

        private void NUM_tracklength_ValueChanged(object sender, EventArgs e)
        {
            Settings.Instance["NUM_tracklength"] = NUM_tracklength.Value.ToString();
        }

        private void CHK_loadwponconnect_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["loadwpsonconnect"] = CHK_loadwponconnect.Checked.ToString();
        }

        private void CHK_GDIPlus_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            CustomMessageBox.Show(UiText.Translate("You need to restart the planner for this to take effect"));
            Settings.Instance["CHK_GDIPlus"] = CHK_GDIPlus.Checked.ToString();
        }

        // This load handler now only contains code that should execute once
        // on start up. See Activate() for the remainder
        private void ConfigPlanner_Load(object sender, EventArgs e)
        {
        }

        internal static void SizeHudColorDropDown(ComboBox combo)
        {
            var width = Enum.GetNames(typeof(KnownColor))
                .Select(key => TextRenderer.MeasureText(FormatHudColorCaption(key), combo.Font).Width)
                .Max();
            int desiredWidth = width + 35 + SystemInformation.VerticalScrollBarWidth;
            int workingWidth = Screen.FromControl(combo).WorkingArea.Width;
            combo.DropDownWidth = Math.Max(combo.Width, Math.Min(desiredWidth, workingWidth));
        }

        internal static string FormatHudColorCaption(string key)
        {
            if (CultureInfo.CurrentUICulture.Name != "zh-CN")
                return key;

            var resource = "HUD color: " + key;
            var caption = UiText.Translate(resource);
            return caption == resource ? key : caption;
        }

        internal static string CompactHudColorCaption(string key)
        {
            if (CultureInfo.CurrentUICulture.Name != "zh-CN")
                return null;

            var resource = "HUD color compact: " + key;
            var caption = UiText.Translate(resource);
            return caption == resource ? null : caption;
        }

        private void CMB_osdcolor_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            var g = e.Graphics;
            var rect = e.Bounds;
            Brush brush = null;

            if ((e.State & DrawItemState.Selected) == 0)
                brush = new SolidBrush(CMB_osdcolor.BackColor);
            else
                brush = SystemBrushes.Highlight;

            g.FillRectangle(brush, rect);

            brush = new SolidBrush(Color.FromName((string)CMB_osdcolor.Items[e.Index]));

            g.FillRectangle(brush, rect.X + 2, rect.Y + 2, 30, rect.Height - 4);
            g.DrawRectangle(Pens.Black, rect.X + 2, rect.Y + 2, 30, rect.Height - 4);

            if ((e.State & DrawItemState.Selected) == 0)
                brush = new SolidBrush(CMB_osdcolor.ForeColor);
            else
                brush = SystemBrushes.HighlightText;
            var key = (string)CMB_osdcolor.Items[e.Index];
            var caption = FormatHudColorCaption(key);
            var font = CMB_osdcolor.Font;
            int x = rect.X + 35, y = rect.Bottom - font.Height;
            var compact = (e.State & DrawItemState.ComboBoxEdit) != 0 ? CompactHudColorCaption(key) : null;
            if (compact != null && g.MeasureString(caption, font).Width > rect.Right - x)
            {
                if (rect.Right > x)
                {
                    using (var format = new StringFormat(StringFormat.GenericTypographic)
                    {
                        FormatFlags = StringFormatFlags.NoWrap,
                        Trimming = StringTrimming.EllipsisCharacter
                    })
                        g.DrawString(compact, font, brush, new RectangleF(x, y, rect.Right - x, font.Height + 1), format);
                }
                return;
            }

            g.DrawString(caption, font, brush, x, y);
        }

        private void CMB_videosources_Click(object sender, EventArgs e)
        {
            if (MainV2.MONO)
                return;
            // the reason why i dont populate this list is because on linux/mac this call will fail.
            var capt = new Capture();

            var devices = WebCamService.Capture.getDevices();

            CMB_videosources.DataSource = devices;

            capt.Dispose();
        }

        private void CHK_maprotation_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["CHK_maprotation"] = CHK_maprotation.Checked.ToString();
            if (CHK_maprotation.Checked)
            {
                chk_shownofly.Checked = false;
            }
            FlightData.instance.gMapControl1.Bearing = 0;
        }

        private static void SetCheckboxFromConfig(string configKey, CheckBox chk)
        {
            if (Settings.Instance[configKey] != null)
                chk.Checked = Settings.Instance.GetBoolean(configKey);
        }

        private void CHK_disttohomeflightdata_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["CHK_disttohomeflightdata"] = CHK_disttohomeflightdata.Checked.ToString();
        }

        private void BUT_logdirbrowse_Click(object sender, EventArgs e)
        {
            var ofd = new FolderBrowserDialog();
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                txt_log_dir.Text = ofd.SelectedPath;
            }
        }

        private void OnLogDirTextChanged(object sender, EventArgs e)
        {
            string path = txt_log_dir.Text;
            if (!string.IsNullOrEmpty(path) && System.IO.Directory.Exists(path))
            {
                Settings.Instance.LogDir = path;
            }
        }

        private static void PlaceDropDownWithinWorkingArea(ComboBox combo)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT || !combo.IsHandleCreated)
                return;

            // The native list gets its final rectangle after the DropDown event returns.
            IntPtr handle = combo.Handle;
            combo.BeginInvoke((Action)(() =>
            {
                if (combo.IsDisposed || !combo.IsHandleCreated || combo.Handle != handle || !combo.DroppedDown)
                    return;

                var info = new NativeComboBoxInfo { Size = Marshal.SizeOf(typeof(NativeComboBoxInfo)) };
                if (!GetComboBoxInfo(handle, ref info) || info.List == IntPtr.Zero ||
                    !GetWindowRect(info.List, out var list))
                    return;

                var area = Screen.FromControl(combo).WorkingArea;
                int x = FitPopupLeft(list.Left, list.Right, area.Left, area.Right);
                if (x != list.Left)
                {
                    const uint moveOnly = 0x0001 | 0x0004 | 0x0010; // NOSIZE | NOZORDER | NOACTIVATE
                    SetWindowPos(info.List, IntPtr.Zero, x, list.Top, 0, 0, moveOnly);
                }
            }));
        }

        private static int FitPopupLeft(int left, int right, int areaLeft, int areaRight)
        {
            int width = right - left;
            if (width <= 0 || width > areaRight - areaLeft)
                return left;

            return Math.Max(areaLeft, Math.Min(left, areaRight - width));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePopupRect
        {
            internal int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeComboBoxInfo
        {
            internal int Size;
            internal NativePopupRect Item, Button;
            internal int ButtonState;
            internal IntPtr Combo, Edit, List;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr combo, ref NativeComboBoxInfo info);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativePopupRect rectangle);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        private static void SizeThemeDropDown(ComboBox combo)
        {
            // Measure the same formatted text the native popup will display, on demand.
            int widest = 0;
            foreach (var item in combo.Items)
            {
                int width = TextRenderer.MeasureText(combo.GetItemText(item), combo.Font, Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
                widest = Math.Max(widest, width);
            }

            int workingWidth = Screen.FromControl(combo).WorkingArea.Width;
            int desiredWidth = widest + SystemInformation.VerticalScrollBarWidth + 8;
            int popupWidth = Math.Max(combo.Width, workingWidth > 0 ? Math.Min(desiredWidth, workingWidth) : desiredWidth);
            if (combo.DropDownWidth != popupWidth)
                combo.DropDownWidth = popupWidth;
        }

        internal static string MatchActiveThemeFilename(IEnumerable<string> filenames, string activeTheme)
        {
            // The first-launch preset can use a different casing than the shipped filename.
            return filenames.FirstOrDefault(filename => string.Equals(filename, activeTheme, StringComparison.Ordinal))
                ?? filenames.FirstOrDefault(filename => string.Equals(filename, activeTheme, StringComparison.OrdinalIgnoreCase))
                ?? activeTheme;
        }

        private static string FormatThemeCaption(string filename)
        {
            var key = "Theme file: " + filename;
            var translated = UiText.Translate(key);
            return translated == key ? filename : translated + " (" + filename + ")";
        }

        private void CMB_theme_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup || !(CMB_theme.SelectedItem is string filename))
                return;

            ThemeManager.LoadTheme(filename);
            ThemeManager.ApplyThemeTo(MainV2.instance);
            CustomMessageBox.Show(UiText.Translate("You may need to select another tab or restart to see the full effect."));
        }

        private void BUT_themecustom_Click(object sender, EventArgs e)
        {
            ThemeManager.StartThemeEditor();
        }

        private void CHK_speecharmdisarm_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speecharmenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = UiText.Translate("Armed");
                if (Settings.Instance["speecharm"] != null)
                    speechstring = Settings.Instance["speecharm"];
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Arm"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speecharm"] = speechstring;

                speechstring = UiText.Translate("Disarmed");
                if (Settings.Instance["speechdisarm"] != null)
                    speechstring = Settings.Instance["speechdisarm"];
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Disarmed"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechdisarm"] = speechstring;
            }
        }

        private void CHK_speechadsb_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechadsbenabled"] = ((CheckBox)sender).Checked.ToString();
        }   

        private void BUT_Vario_Click(object sender, EventArgs e)
        {
            if (Vario.run)
            {
                Vario.Stop();
            }
            else
            {
                Vario.Start();
            }
        }

        private void chk_analytics_CheckedChanged(object sender, EventArgs e)
        {
            Tracking.OptOut = chk_analytics.Checked;
            Settings.Instance["analyticsoptout"] = chk_analytics.Checked.ToString();
        }

        private void CHK_beta_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["beta_updates"] = CHK_beta.Checked.ToString();

            MissionPlanner.Utilities.Update.dobeta = CHK_beta.Checked;

            // turned on by the user (not loaded from settings): offer the development build now
            if (!startup && CHK_beta.Checked)
                BtnCheckUpdate_Click(sender, e);
        }

        private void CHK_Password_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;

            Settings.Instance["password_protect"] = CHK_Password.Checked.ToString();
            if (CHK_Password.Checked)
            {
                // keep this one local
                string pw = "";

                InputBox.Show(UiText.Translate("Enter Password"), UiText.Translate("Please enter a password"), ref pw, true);

                Password.EnterPassword(pw);
            }
        }

        private void CHK_speechlowspeed_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["speechlowspeedenabled"] = ((CheckBox)sender).Checked.ToString();

            if (((CheckBox)sender).Checked)
            {
                var speechstring = SpeechWording.Default("Low Ground Speed {gsp}");
                if (Settings.Instance["speechlowgroundspeed"] != null)
                    speechstring = Settings.Instance["speechlowgroundspeed"];
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("Ground Speed"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechlowgroundspeed"] = speechstring;

                speechstring = "0";
                if (Settings.Instance["speechlowgroundspeedtrigger"] != null)
                    speechstring = Settings.Instance["speechlowgroundspeedtrigger"];
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("speed trigger"), UiText.Translate("What speed do you want to warn at (m/s)?"), ref speechstring))
                    return;
                Settings.Instance["speechlowgroundspeedtrigger"] = speechstring;

                speechstring = SpeechWording.Default("Low Air Speed {asp}");
                if (Settings.Instance["speechlowairspeed"] != null)
                    speechstring = Settings.Instance["speechlowairspeed"];
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Air Speed"), UiText.Translate("What do you want it to say?"), ref speechstring))
                    return;
                Settings.Instance["speechlowairspeed"] = speechstring;

                speechstring = "0";
                if (Settings.Instance["speechlowairspeedtrigger"] != null)
                    speechstring = Settings.Instance["speechlowairspeedtrigger"];
                if (DialogResult.Cancel ==
                    InputBox.Show(UiText.Translate("speed trigger"), UiText.Translate("What speed do you want to warn at (m/s)?"), ref speechstring))
                    return;
                Settings.Instance["speechlowairspeedtrigger"] = speechstring;
            }
        }

        private void CHK_showairports_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["showairports"] = CHK_showairports.Checked.ToString();
            MainV2.ShowAirports = CHK_showairports.Checked;
        }

        private void chk_ADSB_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;

            if (((CheckBox)sender).Checked)
            {
                var server = adsb.MigrateServer(Settings.Instance["adsbserverv2"] ?? Settings.Instance["adsbserver"]) ?? adsb.DefaultServer;
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("ADSB Server"), UiText.Translate("Server IP or API base URL (see https://ardupilot.org/planner/docs/common-adsb.html)\nDefault: live data from adsb.fi (https://adsb.fi), for personal, non-commercial use"), ref server))
                    return;
                // Strip ending slash off server
                if (server.EndsWith("/"))
                    server = server.Substring(0, server.Length - 1);
                Settings.Instance["adsbserverv2"] = server;

                // if server isn't an HTTP(S) URL, assume TCP and ask for a port
                if (!server.StartsWith("http", StringComparison.InvariantCultureIgnoreCase))
                {
                    var port = "30003";
                    if (Settings.Instance["adsbport"] != null)
                        port = Settings.Instance["adsbport"];
                    if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Server port"), UiText.Translate("Server port?"), ref port))
                        return;
                    Settings.Instance["adsbport"] = port;
                }
            }
            else
            {
                // if we're disabling ADSB, clear the list of planes
                MainV2.instance.adsbPlanes.Clear();
            }

            Settings.Instance["enableadsb"] = chk_ADSB.Checked.ToString();
            MainV2.instance.EnableADSB = chk_ADSB.Checked;
        }

        private void chk_tfr_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["showtfr"] = chk_tfr.Checked.ToString();
            MainV2.ShowTFR = chk_tfr.Checked;
        }

        public class GCSBitmapInfo
        {
            public GCSBitmapInfo(int width, int height, long fps, string standard, AMMediaType media)
            {
                Width = width;
                Height = height;
                Fps = fps;
                Standard = standard;
                Media = media;
            }

            public int Width { get; set; }
            public int Height { get; set; }
            public long Fps { get; set; }
            public string Standard { get; set; }
            public AMMediaType Media { get; set; }

            public override string ToString()
            {
                return Width + " x " + Height + string.Format(" {0:0.00} fps ", 10000000.0 / Fps) + Standard;
            }
        }

        private void chk_temp_CheckedChanged(object sender, EventArgs e)
        {
            if (chk_temp.Checked)
            {
                temp = new temp();
                temp.FormClosing += chk_temp_FormClosing;
                temp.Show();
            }
            else
            {
                if (temp != null)
                {
                    temp.Close();
                }
            }
        }

        private void chk_temp_FormClosing(object sender, EventArgs e)
        {
            chk_temp.Checked = false;
        }

        private void chk_norcreceiver_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["norcreceiver"] = chk_norcreceiver.Checked.ToString();
        }

        private void CMB_Layout_SelectedIndexChanged(object sender, EventArgs e)
        {
            if ((DisplayNames)CMB_Layout.SelectedItem == DisplayNames.Advanced)
            {
                MainV2.DisplayConfiguration = MainV2.DisplayConfiguration.Advanced();
            }
            else if ((DisplayNames)CMB_Layout.SelectedItem == DisplayNames.Basic)
            {
                MainV2.DisplayConfiguration = MainV2.DisplayConfiguration.Basic();
            }
            else if ((DisplayNames)CMB_Layout.SelectedItem == DisplayNames.Custom)
            {
                MainV2.DisplayConfiguration = MainV2.DisplayConfiguration.Custom();
            }
            Settings.Instance["displayview"] = MainV2.DisplayConfiguration.ConvertToString();
        }

        private void CHK_AutoParamCommit_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["autoParamCommit"] = CHK_AutoParamCommit.Checked.ToString();
        }

        private void chk_shownofly_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["ShowNoFly"] = chk_shownofly.Checked.ToString();
            if (chk_shownofly.Checked)
            {
                CHK_maprotation.Checked = false;
            }
        }

        private void CMB_altunits_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup || !(CMB_altunits.SelectedItem is string key))
                return;
            Settings.Instance["altunits"] = key;
            MainV2.instance.ChangeUnits();
        }

        private void num_gcsid_ValueChanged(object sender, EventArgs e)
        {
            MAVLinkInterface.gcssysid = (uint)num_gcsid.Value;
            Settings.Instance["gcsid"] = num_gcsid.Value.ToString();
        }

        private void CHK_params_bg_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["Params_BG"] = CHK_params_bg.Checked.ToString();
        }

        private void chk_slowMachine_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["SlowMachine"] = chk_slowMachine.Checked.ToString();
        }

        private void CHK_speechArmedOnly_CheckedChanged(object sender, EventArgs e)
        {
            MainV2.speech_armed_only = CHK_speechArmedOnly.Checked;
            Settings.Instance["speech_armed_only"] = CHK_speechArmedOnly.Checked.ToString();
        }

        private void chk_displaycog_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_DisplayCOG"] = chk_displaycog.Checked.ToString();
            Maps.GMapMarkerBase.DisplayCOGSetting = chk_displaycog.Checked;
        }

        private void chk_displayheading_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_DisplayHeading"] = chk_displayheading.Checked.ToString();
            Maps.GMapMarkerBase.DisplayHeadingSetting = chk_displayheading.Checked;
        }

        private void chk_displaynavbearing_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_DisplayNavBearing"] = chk_displaynavbearing.Checked.ToString();
            Maps.GMapMarkerBase.DisplayNavBearingSetting = chk_displaynavbearing.Checked;
        }

        private void chk_displayradius_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_DisplayRadius"] = chk_displayradius.Checked.ToString();
            Maps.GMapMarkerBase.DisplayRadiusSetting = chk_displayradius.Checked;
        }

        private void chk_displaytarget_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_DisplayTarget"] = chk_displaytarget.Checked.ToString();
            Maps.GMapMarkerBase.DisplayTargetSetting = chk_displaytarget.Checked;
        }

        private void chk_displaytooltip_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
            {
                return;
            }
            if (chk_displaytooltip.Checked)
            {
                // Prompt user for text
                var descstring = Settings.Instance["mapicondesc_default",
                    "{alt}{altunit} {airspeed}{speedunit} id:{sysid} Sats:{satcount} HDOP:{gpshdop} Volts:{battery_voltage}"];

                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Description"), UiText.Translate("What do you want it to show?"), ref descstring))
                {
                    return;
                }

                Settings.Instance["mapicondesc"] = descstring;
                Settings.Instance["mapicondesc_default"] = descstring;
            }
            else
            {
                Settings.Instance["mapicondesc"] = "";
            }

        }

        private void num_linelength_ValueChanged(object sender, EventArgs e)
        {
            Settings.Instance["GMapMarkerBase_length"] = num_linelength.Value.ToString();
            Maps.GMapMarkerBase.length = (int)(num_linelength.Value);
        }

        private void cmb_secondarydisplaystyle_SelectedIndexChanged(object sender, EventArgs e)
        {
            if(startup)
            {
                return;
            }
            if (cmb_secondarydisplaystyle.SelectedItem is string key &&
                Enum.TryParse(key, out Maps.GMapMarkerBase.InactiveDisplayStyleEnum result))
            {
                Settings.Instance["GMapMarkerBase_InactiveStyle"] = key;
                Maps.GMapMarkerBase.InactiveDisplayStyle = result;
            }
            else
            {
                Settings.Instance["GMapMarkerBase_InactiveStyle"] = Maps.GMapMarkerBase.InactiveDisplayStyleEnum.Transparent.ToString();
                Maps.GMapMarkerBase.InactiveDisplayStyle = Maps.GMapMarkerBase.InactiveDisplayStyleEnum.Transparent;
            }
        }

        private void CMB_mapCache_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup || !(CMB_mapCache.SelectedItem is string key) ||
                !Enum.TryParse(key, out GMap.NET.AccessMode mode))
                return;
            Settings.Instance["mapCache"] = key;
            GMap.NET.GMaps.Instance.Mode = mode;
        }

        private void BUT_mapCacheDir_Click(object sender, EventArgs e)
        {
            try
            {
                string folderPath = MyImageCache.Instance.CacheLocation;
                if (Directory.Exists(folderPath))
                {
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        Arguments = folderPath,
                        FileName = "explorer.exe"
                    };

                    Process.Start(startInfo);
                }
                else
                {
                    MessageBox.Show(UiText.Format($"{folderPath} Directory does not exist!"));
                }
            }
            catch (Exception)
            {
            }
        }

        private void CHK_autoconnectusb_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["auto_connect_usb"] = CHK_autoconnectusb.Checked.ToString();
            MainV2.instance?.SetAutoConnectUSB(CHK_autoconnectusb.Checked);
        }

        private void CHK_startFullscreen_CheckedChanged(object sender, EventArgs e)
        {
            if (startup)
                return;
            Settings.Instance["always_fullscreen"] = CHK_startFullscreen.Checked.ToString();
        }

        private void BUT_customicon_Click(object sender, EventArgs e)
        {
            var customIconPath = Settings.Instance["custom_aircraft_icon"];
            bool hasCustomIcon = !string.IsNullOrEmpty(customIconPath);

            if (hasCustomIcon)
            {
                // Reset - clear the setting
                Settings.Instance["custom_aircraft_icon"] = null;
                GMapMarkerBase.ClearCustomIcon();
                UpdateCustomIconUI();
            }
            else
            {
                // Set - open file dialog
                var ofd = new OpenFileDialog();
                ofd.Filter = UiText.Translate("Image Files") + " (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp";
                ofd.Title = UiText.Translate("Select Custom Aircraft Icon");

                if (ofd.ShowDialog(MainV2.instance) == DialogResult.OK)
                {
                    Settings.Instance["custom_aircraft_icon"] = ofd.FileName;
                    if (GMapMarkerBase.LoadCustomIcon())
                    {
                        UpdateCustomIconUI();
                    }
                    else
                    {
                        Settings.Instance["custom_aircraft_icon"] = null;
                    }
                }
            }
        }

        private void UpdateCustomIconUI()
        {
            try
            {
                var customIconPath = Settings.Instance["custom_aircraft_icon"];
                if (!string.IsNullOrEmpty(customIconPath))
                {
                    BUT_customicon.Text = Path.GetFileName(customIconPath);
                }
                else
                {
                    BUT_customicon.Text = UiText.Translate("Set");
                }
            }
            catch
            {
                BUT_customicon.Text = UiText.Translate("Set");
            }
        }

        private void LoadConfigProfiles()
        {
            try
            {
                CMB_configprofile.Items.Clear();
                var configs = Settings.GetAvailableConfigs();
                foreach (var config in configs)
                {
                    CMB_configprofile.Items.Add(config);
                }

                // Select current config
                var currentConfig = Settings.CurrentConfigName;
                var index = CMB_configprofile.Items.IndexOf(currentConfig);
                if (index >= 0)
                {
                    CMB_configprofile.SelectedIndex = index;
                }
                else if (CMB_configprofile.Items.Count > 0)
                {
                    CMB_configprofile.SelectedIndex = 0;
                }
            }
            catch { }
        }

        private void CMB_configprofile_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (startup)
                return;

            var selectedConfig = CMB_configprofile.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(selectedConfig))
                return;

            if (selectedConfig != Settings.CurrentConfigName)
            {
                // Save current config first
                Settings.Instance.Save();

                // Load the selected config
                if (Settings.Instance.LoadConfig(selectedConfig))
                {
                    // Apply the theme from the loaded config
                    var themeName = Settings.Instance["theme"];
                    if (!string.IsNullOrEmpty(themeName))
                    {
                        ThemeManager.LoadTheme(themeName);
                        ThemeManager.ApplyThemeTo(MainV2.instance);
                    }

                    // Reload ConfigPlanner to reflect new settings.
                    ReloadSettingsLayout();
                }
            }
        }

        /// <summary>
        /// Save: the settings in use kept as a profile under a name asked for (letters, numbers and underscores, as many
        /// as the designer's name box took), asked again while it isn't one, and confirmed before replacing a profile.
        /// </summary>
        private void BUT_saveconfig_Click(object sender, EventArgs e)
        {
            string title = UiText.Translate("Save Configuration");
            var name = "";
            while (true)
            {
                if (InputBox.Show(title, UiText.Translate("Save the current settings as a profile named:"), ref name) != DialogResult.OK)
                    return;

                name = (name ?? "").Trim();
                string problem = null;
                if (string.IsNullOrEmpty(name))
                    problem = UiText.Translate("Please enter a configuration name.");
                else if (name.Length > TXT_newconfigname.MaxLength)
                    problem = UiText.Format($"Configuration names can be at most {TXT_newconfigname.MaxLength} characters long.");
                else if (!Settings.IsValidConfigName(name))
                    problem = UiText.Translate("Configuration name can only contain letters (A-Z), numbers (0-9), and underscores.");

                if (problem == null)
                    break;
                CustomMessageBox.Show(problem, title);
            }

            var existing = name;
            if (CMB_configprofile.Items.Cast<object>().Any(a => string.Equals(a?.ToString(), existing,
                    StringComparison.OrdinalIgnoreCase)) &&
                CustomMessageBox.Show(UiText.Format($"A profile named '{name}' exists. Replace it with the current settings?"),
                    title, MessageBoxButtons.YesNo) != (int) DialogResult.Yes)
                return;

            if (Settings.Instance.SaveConfigAs(name))
            {
                LoadConfigProfiles();
                CustomMessageBox.Show(UiText.Format($"Configuration saved as '{name}'."), title);
            }
            else
            {
                CustomMessageBox.Show(UiText.Translate("Failed to save configuration."), title);
            }
        }
    }
}
