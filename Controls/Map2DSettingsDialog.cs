using MissionPlanner.Maps;
using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    /// <summary>
    /// The DATA (2D) map's settings window, from the gear in the map's corner or Config, Planner: the legend of the
    /// vehicle's lines (each can be hidden), the vehicle's icon, the map, its overlays, what clicks on it do, the wind
    /// compass, and Propagation, with the keys Config, Planner used for these. As the 3D map's window, what's changed
    /// applies as it closes, by Save or its x, and Reset puts back the defaults and closes it.
    /// </summary>
    public static class Map2DSettingsDialog
    {
        private const int InputWidth = 150;

        public static void Show(IWin32Window owner)
        {
            using (var dialog = new Form())
            {
                dialog.Text = UiText.Translate("2D Map Settings");
                dialog.FormBorderStyle = FormBorderStyle.FixedSingle;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.AutoSize = true;
                dialog.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                dialog.Padding = new Padding(10);
                dialog.Icon = MainV2.instance?.Icon;

                var left = NewColumn();
                var right = NewColumn();

                // what's chosen is applied as the window closes, by Save or its x; Reset puts back the defaults
                var pending = new Pending();
                AddLegend(AddGroup(left, "Legend"), pending);
                AddVehicle(AddGroup(left, "Vehicle"), dialog, pending);
                AddInteraction(AddGroup(left, "On the Map"), pending);
                var rotate = AddMap(AddGroup(right, "Map"), pending);
                AddOverlays(AddGroup(right, "Overlays"), rotate, pending);
                AddPropagation(AddGroup(right, "Propagation"));
                EvenWidths(left);
                EvenWidths(right);

                var columns = new FlowLayoutPanel
                {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    Margin = new Padding(0)
                };
                columns.Controls.Add(left);
                columns.Controls.Add(right);

                // Save and Reset, as the 3D map's window has them: Save closes it, which applies the changes, as its x
                // does; Reset puts back the defaults and closes it
                var save = new MyButton {Text = UiText.Translate("Save"), Width = 75, Height = 26, Margin = new Padding(0, 0, 10, 0)};
                save.Click += (s, e) => dialog.Close();
                var reset = new MyButton {Text = UiText.Translate("Reset"), Width = 75, Height = 26, Margin = new Padding(0)};
                reset.Click += (s, e) =>
                {
                    pending.ResetAll();
                    dialog.Close();
                };
                var buttons = new FlowLayoutPanel
                {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false,
                    Anchor = AnchorStyles.None,
                    Margin = new Padding(0, 12, 0, 3)
                };
                buttons.Controls.Add(save);
                buttons.Controls.Add(reset);

                var root = new TableLayoutPanel
                {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 1,
                    Dock = DockStyle.Fill
                };
                root.Controls.Add(columns, 0, 0);
                root.Controls.Add(buttons, 0, 1);
                dialog.Controls.Add(root);

                dialog.FormClosing += (s, e) =>
                {
                    pending.ApplyAll();
                    GCSViews.FlightData.mymap?.Invalidate();
                };

                ThemeManager.ApplyThemeTo(dialog);
                dialog.Load += (s, e) => FitToWorkingArea(dialog, owner, root, columns);
                dialog.ShowDialog(owner);
            }
        }

        // Measure after theming and handle creation, including the caption and borders.
        // Keep the natural layout when it fits; only the two columns should ever scroll.
        private static void FitToWorkingArea(Form dialog, IWin32Window owner, TableLayoutPanel root,
            FlowLayoutPanel columns)
        {
            var area = Screen.FromHandle(owner?.Handle ?? dialog.Handle).WorkingArea;
            var size = root.GetPreferredSize(Size.Empty) + dialog.Padding.Size + (dialog.Size - dialog.ClientSize);
            if (size.Width <= area.Width && size.Height <= area.Height)
                return;

            int width = Math.Min(area.Width, size.Width +
                (size.Height > area.Height ? SystemInformation.VerticalScrollBarWidth : 0));
            int height = Math.Min(area.Height, size.Height +
                (size.Width > area.Width ? SystemInformation.HorizontalScrollBarHeight : 0));

            dialog.SuspendLayout();
            root.SuspendLayout();
            dialog.AutoSize = false;
            root.AutoSize = false;
            root.ColumnStyles.Clear();
            root.RowStyles.Clear();
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var viewport = new Panel
            {
                Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty, TabIndex = columns.TabIndex
            };
            viewport.Controls.Add(columns);
            root.Controls.Add(viewport, 0, 0);
            ThemeManager.ApplyScrollBarTheme(viewport);
            dialog.Bounds = new Rectangle(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2,
                width, height);
            root.ResumeLayout(true);
            dialog.ResumeLayout(true);
        }

        /// <summary>
        /// The window's settings as chosen in it: each one applied as the window closes if it was changed (so a setting
        /// left alone has none of its side effects, such as ADS-B starting over), or put back to its default by Reset.
        /// </summary>
        private sealed class Pending
        {
            private readonly List<Action> _apply = new List<Action>();
            private readonly List<Action> _reset = new List<Action>();

            public void Check(CheckBox box, bool byDefault, Action<bool> apply)
            {
                bool initial = box.Checked;
                _apply.Add(() =>
                {
                    if (box.Checked != initial)
                        apply(box.Checked);
                });
                _reset.Add(() => box.Checked = byDefault);
            }

            public void Number(NumericUpDown box, decimal byDefault, Action<decimal> apply)
            {
                decimal initial = box.Value;
                _apply.Add(() =>
                {
                    if (box.Value != initial)
                        apply(box.Value);
                });
                _reset.Add(() => box.Value = Math.Max(box.Minimum, Math.Min(box.Maximum, byDefault)));
            }

            public void Choice(ComboBox box, string byDefault, Action<string> apply)
            {
                // Format translates captions, never the enum values persisted in settings.
                var initial = box.SelectedItem as string;
                _apply.Add(() =>
                {
                    if (box.SelectedItem is string key && key != initial)
                        apply(key);
                });
                _reset.Add(() => box.SelectedItem = byDefault);
            }

            // a setting kept in the window some other way than a box (the vehicle's icon, the tooltip's text)
            public void Custom(Action apply, Action reset)
            {
                _apply.Add(apply);
                _reset.Add(reset);
            }

            public void ApplyAll()
            {
                foreach (var apply in _apply)
                {
                    try
                    {
                        apply();
                    }
                    catch (Exception ex)
                    {
                        // one that can't be applied doesn't keep the rest from it
                        Console.WriteLine(ex);
                    }
                }
            }

            public void ResetAll()
            {
                foreach (var reset in _reset)
                    reset();
            }
        }

        #region Building

        // a column of group boxes, one under another
        private static FlowLayoutPanel NewColumn()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0, 0, 10, 0)
            };
        }

        // a section: a group box, its rows in a table of a label and an input, or one across both
        private static TableLayoutPanel AddGroup(FlowLayoutPanel column, string title)
        {
            var table = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var group = new GroupBox
            {
                Text = UiText.Translate(title),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 6, 8, 6),
                Margin = new Padding(0, 0, 0, 10)
            };
            group.Controls.Add(table);
            column.Controls.Add(group);
            return table;
        }

        // the column's group boxes as wide as its widest
        private static void EvenWidths(FlowLayoutPanel column)
        {
            int widest = 0;
            foreach (Control group in column.Controls)
                widest = Math.Max(widest, group.GetPreferredSize(Size.Empty).Width);
            foreach (Control group in column.Controls)
                group.MinimumSize = new Size(widest, 0);
        }

        private static void AddSpanning(TableLayoutPanel column, Control control)
        {
            int row = column.RowCount++;
            column.Controls.Add(control, 0, row);
            column.SetColumnSpan(control, 2);
        }

        private static void AddRow(TableLayoutPanel column, string label, Control input)
        {
            int row = column.RowCount++;
            column.Controls.Add(new Label
            {
                Text = UiText.Translate(label), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 10, 3)
            }, 0, row);
            input.Anchor = AnchorStyles.Left;
            column.Controls.Add(input, 1, row);
        }

        private static CheckBox AddCheck(TableLayoutPanel column, string text, bool value)
        {
            var check = new CheckBox
            {
                Text = UiText.Translate(text), Checked = value, AutoSize = true, Margin = new Padding(3, 3, 3, 3)
            };
            AddSpanning(column, check);
            return check;
        }

        private static Label Note(string text)
        {
            return new Label
            {
                Text = UiText.Translate(text),
                AutoSize = true,
                MaximumSize = new Size(330, 0),
                ForeColor = Color.Gray,
                Tag = "custom",
                Margin = new Padding(3, 2, 3, 4)
            };
        }

        #endregion

        #region Sections

        // The lines drawn from the vehicle, in their colors, each with whether it's drawn
        private static void AddLegend(TableLayoutPanel column, Pending pending)
        {
            // each line shown by default, as GMapMarkerBase starts
            pending.Check(AddLegendLine(column, "Current Heading", Color.Red, GMapMarkerBase.DisplayHeadingSetting),
                true, on =>
                {
                    Settings.Instance["GMapMarkerBase_DisplayHeading"] = on.ToString();
                    GMapMarkerBase.DisplayHeadingSetting = on;
                });
            pending.Check(AddLegendLine(column, "Direction to WP", Color.Orange, GMapMarkerBase.DisplayNavBearingSetting),
                true, on =>
                {
                    Settings.Instance["GMapMarkerBase_DisplayNavBearing"] = on.ToString();
                    GMapMarkerBase.DisplayNavBearingSetting = on;
                });
            pending.Check(AddLegendLine(column, "Target Heading", Color.Green, GMapMarkerBase.DisplayTargetSetting),
                true, on =>
                {
                    Settings.Instance["GMapMarkerBase_DisplayTarget"] = on.ToString();
                    GMapMarkerBase.DisplayTargetSetting = on;
                });
            pending.Check(AddLegendLine(column, "Ground Track", Color.Black, GMapMarkerBase.DisplayCOGSetting),
                true, on =>
                {
                    Settings.Instance["GMapMarkerBase_DisplayCOG"] = on.ToString();
                    GMapMarkerBase.DisplayCOGSetting = on;
                });
            pending.Check(AddLegendLine(column, "Turn Radius", Color.HotPink, GMapMarkerBase.DisplayRadiusSetting),
                true, on =>
                {
                    Settings.Instance["GMapMarkerBase_DisplayRadius"] = on.ToString();
                    GMapMarkerBase.DisplayRadiusSetting = on;
                });

            // how far the lines reach from the vehicle (500 by default)
            var length = new NumericUpDown
            {
                Minimum = 0, Maximum = 2000, Increment = 10, Width = 80,
                Value = Math.Max(0, Math.Min(2000, GMapMarkerBase.length))
            };
            pending.Number(length, 500, value =>
            {
                Settings.Instance["GMapMarkerBase_length"] = value.ToString(CultureInfo.InvariantCulture);
                GMapMarkerBase.length = (int) value;
            });
            AddRow(column, MapGpsPresentation.Enhanced ? "线段长度" : "Line Length", length);

            AddSpanning(column, Note("The lines drawn from the vehicle. Untick one to hide it."));
        }

        // a line of the legend: its color and a box for whether it's drawn, which is returned
        private static CheckBox AddLegendLine(TableLayoutPanel column, string name, Color color, bool shown)
        {
            // the line's color on a light chip, so the black one shows on a dark theme
            var swatch = new Panel {Width = 30, Height = 16, Margin = new Padding(3, 5, 6, 3), Tag = "IgnoreTheme"};
            swatch.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(swatch.Parent?.BackColor ?? Color.Transparent);
                using (var chip = MapButton.RoundedRect(new RectangleF(0.5f, 0.5f, swatch.Width - 1, swatch.Height - 1),
                           4))
                using (var back = new SolidBrush(Color.FromArgb(235, 236, 238)))
                    g.FillPath(back, chip);
                using (var pen = new Pen(color, 3f) {StartCap = LineCap.Round, EndCap = LineCap.Round})
                    g.DrawLine(pen, 6, swatch.Height / 2f, swatch.Width - 6, swatch.Height / 2f);
            };

            var check = new CheckBox {Text = MapGpsPresentation.LegendLabel(name), Checked = shown, AutoSize = true, Margin = new Padding(0, 4, 3, 3)};

            var line = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0)
            };
            line.Controls.Add(swatch);
            line.Controls.Add(check);
            AddSpanning(column, line);
            return check;
        }

        private static string InactiveCaption(string key)
        {
            if (!MapGpsPresentation.Enhanced)
                return key;
            switch (key)
            {
                case "Normal": return "正常显示";
                case "Transparent": return "半透明显示";
                case "Hidden": return "隐藏";
                default: return key;
            }
        }

        private static void AddVehicle(TableLayoutPanel column, Form dialog, Pending pending)
        {
            // its icon: the default for its class, or an image of the user's, loaded as the window closes
            var initialIcon = Settings.Instance["custom_aircraft_icon"] ?? "";
            var chosenIcon = initialIcon;
            var icon = new MyButton {Width = InputWidth, Height = 24};
            var reset = new MyButton {Text = UiText.Translate("Default"), Width = 70, Height = 24, Margin = new Padding(6, 3, 3, 3)};
            Action showIcon = () =>
            {
                bool custom = !string.IsNullOrEmpty(chosenIcon);
                icon.Text = custom ? Path.GetFileName(chosenIcon) : UiText.Translate("Choose Image…");
                reset.Enabled = custom;
            };
            icon.Click += (s, e) =>
            {
                using (var open = new OpenFileDialog
                       {
                           Filter = UiText.Translate("Image Files (*.png;*.jpg;*.jpeg;*.bmp)") + "|*.png;*.jpg;*.jpeg;*.bmp",
                           Title = UiText.Translate("Select Custom Aircraft Icon")
                       })
                {
                    if (open.ShowDialog(dialog) != DialogResult.OK)
                        return;

                    // turned away now rather than when the window closes, where it would quietly not be used
                    try
                    {
                        using (Image.FromFile(open.FileName))
                        {
                        }
                    }
                    catch (Exception)
                    {
                        CustomMessageBox.Show(UiText.Translate("That file isn't an image the planner can read."), Strings.ERROR);
                        return;
                    }

                    chosenIcon = open.FileName;
                    showIcon();
                }
            };
            reset.Click += (s, e) =>
            {
                chosenIcon = "";
                showIcon();
            };
            showIcon();
            pending.Custom(() =>
            {
                if (chosenIcon == initialIcon)
                    return;
                if (chosenIcon.Length == 0)
                {
                    Settings.Instance["custom_aircraft_icon"] = null;
                    GMapMarkerBase.ClearCustomIcon();
                    return;
                }

                Settings.Instance["custom_aircraft_icon"] = chosenIcon;
                if (!GMapMarkerBase.LoadCustomIcon())
                    Settings.Instance["custom_aircraft_icon"] = null;
            }, () =>
            {
                chosenIcon = "";
                showIcon();
            });
            var iconRow = new FlowLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
                Margin = new Padding(0)
            };
            iconRow.Controls.Add(icon);
            iconRow.Controls.Add(reset);
            AddRow(column, "Icon", iconRow);

            var inactive = new ComboBox {DropDownStyle = ComboBoxStyle.DropDownList, Width = InputWidth};
            inactive.FormattingEnabled = true;
            inactive.Format += (sender, e) =>
            {
                if (e.ListItem is string key)
                    e.Value = InactiveCaption(key);
            };
            inactive.Items.AddRange(Enum.GetNames(typeof(GMapMarkerBase.InactiveDisplayStyleEnum)));
            inactive.SelectedItem = GMapMarkerBase.InactiveDisplayStyle.ToString();
            pending.Choice(inactive, GMapMarkerBase.InactiveDisplayStyleEnum.Transparent.ToString(), text =>
            {
                if (!Enum.TryParse(text, out GMapMarkerBase.InactiveDisplayStyleEnum style))
                    style = GMapMarkerBase.InactiveDisplayStyleEnum.Transparent;
                Settings.Instance["GMapMarkerBase_InactiveStyle"] = style.ToString();
                GMapMarkerBase.InactiveDisplayStyle = style;
            });
            AddRow(column, "Other Vehicles", inactive);

            // its text asked for as it's ticked, kept as the window closes
            var initialTooltip = Settings.Instance["mapicondesc"] ?? "";
            var tooltipText = initialTooltip;
            var tooltip = AddCheck(column, "Show a tooltip on the vehicle", initialTooltip.Length > 0);
            tooltip.CheckedChanged += (s, e) =>
            {
                if (!tooltip.Checked)
                    return;

                var text = tooltipText.Length > 0
                    ? tooltipText
                    : Settings.Instance["mapicondesc_default",
                        "{alt}{altunit} {airspeed}{speedunit} id:{sysid} Sats:{satcount} HDOP:{gpshdop} Volts:{battery_voltage}"];
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Tooltip"), UiText.Translate("What do you want it to show?"), ref text))
                {
                    tooltip.Checked = false;
                    return;
                }

                tooltipText = text;
            };
            pending.Custom(() =>
            {
                var shown = tooltip.Checked ? tooltipText : "";
                if (shown == initialTooltip)
                    return;
                Settings.Instance["mapicondesc"] = shown;
                if (shown.Length > 0)
                    Settings.Instance["mapicondesc_default"] = shown;
            }, () => tooltip.Checked = false);
        }

        private static void AddInteraction(TableLayoutPanel column, Pending pending)
        {
            // each on by default, as Map2DSettings has them
            var flyToHere = AddCheck(column, "Double-click to go there", Map2DSettings.DoubleClickFlyToHere);
            pending.Check(flyToHere, true, on => Map2DSettings.DoubleClickFlyToHere = on);

            var waypoint = AddCheck(column, "Click on a waypoint to go there", Map2DSettings.ClickWaypointGoThere);
            pending.Check(waypoint, true, on => Map2DSettings.ClickWaypointGoThere = on);
            AddSpanning(column, Note("Makes it the current waypoint and switches to Auto, after asking."));

            var wind = AddCheck(column, "Wind compass", Map2DSettings.ShowWind);
            pending.Check(wind, true, on => Map2DSettings.ShowWind = on);

            var progress = AddCheck(column, "Mission progress", Map2DSettings.ShowMissionProgress);
            pending.Check(progress, true, on => Map2DSettings.ShowMissionProgress = on);
            AddSpanning(column, Note("Its waypoints, filled as far as the vehicle has come, while there is a mission."));

            var position = AddCheck(column, "Position", Map2DSettings.ShowPosition);
            pending.Check(position, true, on => Map2DSettings.ShowPosition = on);

            var system = new ComboBox {DropDownStyle = ComboBoxStyle.DropDownList, Width = InputWidth};
            system.FormattingEnabled = true;
            system.Format += (sender, e) =>
            {
                if (e.ListItem is string key)
                    e.Value = MapGpsPresentation.CoordinateLabel(key);
            };
            system.Items.AddRange(Enum.GetNames(typeof(Coords.CoordsSystems)));
            system.SelectedItem = Map2DSettings.CoordinateSystem;
            pending.Choice(system, Coords.CoordsSystems.GEO.ToString(), text => Map2DSettings.CoordinateSystem = text);
            AddRow(column, "Coordinates", system);
            AddSpanning(column, Note("The vehicle's position and height in the bottom-left corner: click it to switch, " +
                                     "right-click to copy it."));
        }

        // the map's own settings; returns the rotation box, which the no-fly zones turn off (AddOverlays)
        private static CheckBox AddMap(TableLayoutPanel column, Pending pending)
        {
            // the rotation's applied with the no-fly zones (AddOverlays), which turn it off
            var rotate = AddCheck(column, "Rotate the map to follow the vehicle",
                Settings.Instance.GetBoolean("CHK_maprotation"));
            var distance = AddCheck(column, "Show the distance to home",
                Settings.Instance.GetBoolean("CHK_disttohomeflightdata"));
            pending.Check(distance, false, on => Settings.Instance["CHK_disttohomeflightdata"] = on.ToString());

            var track = new NumericUpDown
            {
                Minimum = 100, Maximum = 200000, Increment = 100, Width = 90,
                Value = Math.Max(100, Math.Min(200000, Settings.Instance.GetInt32("NUM_tracklength", 200)))
            };
            pending.Number(track, 200,
                value => Settings.Instance["NUM_tracklength"] = value.ToString(CultureInfo.InvariantCulture));
            AddRow(column, "Track Length", track);

            var cache = new ComboBox {DropDownStyle = ComboBoxStyle.DropDownList, Width = InputWidth};
            cache.FormattingEnabled = true;
            cache.Format += (sender, e) =>
            {
                if (e.ListItem is string key)
                    e.Value = UiText.Translate(key);
            };
            cache.Items.AddRange(Enum.GetNames(typeof(GMap.NET.AccessMode)));
            cache.SelectedItem = Settings.Instance["mapCache"] ?? GMap.NET.GMaps.Instance.Mode.ToString();
            pending.Choice(cache, GMap.NET.AccessMode.ServerAndCache.ToString(), text =>
            {
                Settings.Instance["mapCache"] = text;
                GMap.NET.GMaps.Instance.Mode = (GMap.NET.AccessMode) Enum.Parse(typeof(GMap.NET.AccessMode), text);
            });
            AddRow(column, "Map Access", cache);

            var folder = new MyButton {Text = UiText.Translate("Open Map Cache Folder"), Width = InputWidth, Height = 24};
            folder.Click += (s, e) =>
            {
                var path = MyImageCache.Instance.CacheLocation;
                if (Directory.Exists(path))
                    Process.Start(new ProcessStartInfo {FileName = "explorer.exe", Arguments = path});
                else
                    CustomMessageBox.Show(UiText.Format($"{path} doesn't exist."), Strings.ERROR);
            };
            AddRow(column, "", folder);
            return rotate;
        }

        private static void AddOverlays(TableLayoutPanel column, CheckBox rotate, Pending pending)
        {
            // airports, no-fly zones and TFRs shown by default, ADS-B off, the map not rotated
            var airports = AddCheck(column, "Airports", MainV2.ShowAirports);
            pending.Check(airports, true, on =>
            {
                Settings.Instance["showairports"] = on.ToString();
                MainV2.ShowAirports = on;
            });

            var noFly = AddCheck(column, "No-fly zones",
                !Settings.Instance.ContainsKey("ShowNoFly") || Settings.Instance.GetBoolean("ShowNoFly"));
            pending.Check(noFly, true, on => Settings.Instance["ShowNoFly"] = on.ToString());

            // the server asked for as it's ticked, kept with it as the window closes
            string adsbServer = null, adsbPort = null;
            var adsb = AddCheck(column, "ADS-B traffic", MainV2.instance?.EnableADSB ?? false);
            adsb.CheckedChanged += (s, e) =>
            {
                if (adsb.Checked && !AskAdsbServer(out adsbServer, out adsbPort))
                    adsb.Checked = false;
            };
            pending.Check(adsb, false, on =>
            {
                if (on)
                {
                    if (adsbServer != null)
                        Settings.Instance["adsbserverv2"] = adsbServer;
                    if (adsbPort != null)
                        Settings.Instance["adsbport"] = adsbPort;
                }
                else
                {
                    MainV2.instance?.adsbPlanes.Clear();
                }

                Settings.Instance["enableadsb"] = on.ToString();
                if (MainV2.instance != null)
                    MainV2.instance.EnableADSB = on;
            });

            var tfr = AddCheck(column, "TFRs (US temporary flight restrictions)", MainV2.ShowTFR);
            pending.Check(tfr, true, on =>
            {
                Settings.Instance["showtfr"] = on.ToString();
                MainV2.ShowTFR = on;
            });

            // the map can't be rotated with the no-fly zones shown: each box unticks the other as it's ticked
            rotate.CheckedChanged += (s, e) =>
            {
                if (rotate.Checked)
                    noFly.Checked = false;
            };
            noFly.CheckedChanged += (s, e) =>
            {
                if (noFly.Checked)
                    rotate.Checked = false;
            };
            pending.Check(rotate, false, on =>
            {
                Settings.Instance["CHK_maprotation"] = on.ToString();
                if (GCSViews.FlightData.mymap != null)
                    GCSViews.FlightData.mymap.Bearing = 0;
            });
            AddSpanning(column, Note("No-fly zones change after a restart, and the map can't rotate while they're shown."));
        }

        /// <summary>
        /// The server ADS-B comes from, asked as Config, Planner asked it, and its port for a TCP server (else null);
        /// false if canceled.
        /// </summary>
        private static bool AskAdsbServer(out string server, out string port)
        {
            port = null;
            server = adsb.MigrateServer(Settings.Instance["adsbserverv2"] ?? Settings.Instance["adsbserver"]) ??
                     adsb.DefaultServer;
            if (DialogResult.Cancel == InputBox.Show(UiText.Translate("ADSB Server"),
                    UiText.Translate("Server IP or API base URL (see https://ardupilot.org/planner/docs/common-adsb.html)\n" +
                    "Default: live data from adsb.fi (https://adsb.fi), for personal, non-commercial use"), ref server))
                return false;
            if (server.EndsWith("/"))
                server = server.Substring(0, server.Length - 1);

            // not an HTTP(S) URL: a TCP server, on a port
            if (!server.StartsWith("http", StringComparison.InvariantCultureIgnoreCase))
            {
                var tcpPort = Settings.Instance["adsbport"] ?? "30003";
                if (DialogResult.Cancel == InputBox.Show(UiText.Translate("Server port"), UiText.Translate("Server port?"), ref tcpPort))
                    return false;
                port = tcpPort;
            }

            return true;
        }

        private static void AddPropagation(TableLayoutPanel column)
        {
            AddSpanning(column, Note("Terrain colors, RF coverage and the range left, drawn on the map."));
            var open = new MyButton {Text = UiText.Translate("Propagation Settings…"), Width = InputWidth, Height = 24};
            open.Click += (s, e) => PropagationSettings.ShowWindow();
            AddSpanning(column, open);
        }

        #endregion
    }
}
