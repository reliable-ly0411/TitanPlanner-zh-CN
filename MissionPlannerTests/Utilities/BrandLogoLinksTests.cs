using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class BrandLogoLinksTests
    {
        private static void InSta(Action action)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception error) { failure = error; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(30)), "UI test timed out");
            if (failure != null) throw new Exception("STA UI test failed", failure);
        }

        [DataTestMethod]
        [DataRow(1.0, 847, false)]
        [DataRow(1.0, 847, true)]
        [DataRow(1.0, 1231, true)]
        [DataRow(1.25, 847, true)]
        [DataRow(1.5, 847, true)]
        [DataRow(2.0, 847, false)]
        [DataRow(2.0, 847, true)]
        [DataRow(2.0, 1231, true)]
        [DataRow(2.0, 1920, true)]
        public void NarrowAndScaledMenusKeepBrandWholeAndConnectionsReachable(double scale, int width, bool connected)
        {
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(scale, width, connected))
                {
                    var menu = fixture.Menu;
                    var brand = fixture.Brand;
                    Assert.IsTrue(menu.CanOverflow);
                    Assert.IsFalse(fixture.Original.Available);
                    Assert.AreEqual(ToolStripItemOverflow.Never, fixture.Connection.Overflow);
                    Assert.AreEqual(ToolStripItemOverflow.Never, fixture.Connect.Overflow);
                    Assert.AreEqual(ToolStripItemPlacement.Main, fixture.Connection.Placement);
                    Assert.AreEqual(ToolStripItemPlacement.Main, fixture.Connect.Placement);
                    Assert.IsTrue(menu.ClientRectangle.Contains(fixture.Connection.Bounds));
                    Assert.IsTrue(menu.ClientRectangle.Contains(fixture.Connect.Bounds));
                    Assert.AreEqual(fixture.Connect.Bounds.Left, fixture.Connection.Bounds.Right,
                        "Connect remains the rightmost control in the uninterrupted telemetry block");
                    Assert.IsTrue(menu.Items.Cast<ToolStripItem>().Where(item => item.Available &&
                        item.Alignment == ToolStripItemAlignment.Right && item.Placement == ToolStripItemPlacement.Main)
                        .All(item => item.Bounds.Right <= fixture.Connect.Bounds.Right),
                        "No right-aligned toolbar item may be beyond Connect");
                    if (scale == 1.0 && width == 1231)
                        Assert.AreEqual(ToolStripItemPlacement.Main, brand.Placement, "Standard layout keeps the brand visible");
                    if (scale == 2.0 && width == 847)
                        Assert.AreEqual(ToolStripItemPlacement.Overflow, brand.Placement,
                            "Compact 200%-scale toolbar overflows the brand instead of covering the telemetry controls");
                    int expectedGap = (int)Math.Round(menu.DisplayRectangle.Height * 8.0 / 58);
                    Assert.AreEqual(expectedGap, brand.Margin.Left);
                    Assert.AreEqual(expectedGap, brand.Margin.Right);
                    Assert.AreEqual(2, brand.Control.Controls.Count);
                    // Native GetChildAtPoint excludes invisible overflow controls.
                    // Check geometry now and exercise hit testing after opening it.
                    AssertPartition(brand.Control, brand.Placement == ToolStripItemPlacement.Main);
                    foreach (ToolStripItem item in menu.Items)
                    {
                        var hosted = item as ToolStripControlHost;
                        if (hosted == null || hosted == fixture.Connection || !item.Available || item.Placement != ToolStripItemPlacement.Main) continue;
                        Assert.IsFalse(hosted.Control.Bounds.IntersectsWith(fixture.Connection.Control.Bounds),
                            item.Name + " covers the serial/baud controls");
                    }
                    if (brand.Placement == ToolStripItemPlacement.Main)
                    {
                        Assert.IsTrue(menu.ClientRectangle.Contains(brand.Bounds));
                        Assert.AreEqual(expectedGap, fixture.Connection.Bounds.Left - brand.Bounds.Right,
                            "Brand must sit immediately to the left of the telemetry block with its normal gap");
                        foreach (ToolStripItem item in menu.Items)
                        {
                            if (item == brand || !item.Available || item.Placement != ToolStripItemPlacement.Main) continue;
                            Assert.IsFalse(item.Bounds.IntersectsWith(brand.Bounds), item.Name + " overlaps the logo");
                            var host = item as ToolStripControlHost;
                            if (host != null)
                                Assert.IsFalse(host.Control.Bounds.IntersectsWith(brand.Control.Bounds), item.Name + " control covers the logo");
                        }
                    }
                    else
                    {
                        Assert.AreEqual(ToolStripItemPlacement.Overflow, brand.Placement);
                        menu.OverflowButton.ShowDropDown();
                        Application.DoEvents();
                        Assert.IsTrue(brand.Control.Visible, "Whole logo must remain reachable in overflow");
                        Assert.IsTrue(brand.Control.Controls.Cast<Control>().All(control => control.Visible));
                        AssertPartition(brand.Control);
                        var parent = brand.GetCurrentParent();
                        Assert.IsTrue(parent.ClientRectangle.Contains(brand.Control.Bounds), "Overflow must contain the complete logo");
                        fixture.SaveScreenshot("overflow-" + scale + "-" + width + "-" + connected, parent);
                        menu.OverflowButton.HideDropDown();
                    }
                    fixture.SaveScreenshot("layout-" + scale + "-" + width + "-" + connected);
                }
            });
        }

        [TestMethod]
        public void UserBrandRefreshPreservesPlacementAndRoutesOnlyToFixedLinks()
        {
            InSta(() =>
            {
                var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
                var assetDir = Path.Combine(dir, "toolbar-brand");
                Directory.CreateDirectory(assetDir);
                try
                {
                    SaveFixture(Path.Combine(assetDir, "titan-planner-light.png"), Color.Lime);
                    SaveFixture(Path.Combine(assetDir, "titan-planner-dark.png"), Color.Fuchsia);
                    SaveFixture(Path.Combine(assetDir, "localized-light.png"), Color.Lime);
                    File.WriteAllText(Path.Combine(assetDir, "px4-light.png"), "invalid");
                    var clicked = new List<string>();
                    string id = null;
                    using (var form = new Form { Size = new Size(700, 200) })
                    using (var strip = new ToolStrip { Dock = DockStyle.Top })
                    {
                        var connect = new ToolStripButton("Connect") { Alignment = ToolStripItemAlignment.Right };
                        var original = new ToolStripButton("Test") { Alignment = ToolStripItemAlignment.Right };
                        strip.Items.Add(connect);
                        strip.Items.Add(original);
                        form.Controls.Add(strip);
                        var host = BrandLogoLinks.ConfigureUserBrand(strip, original, clicked.Add, () => id, () => dir, connect);
                        form.Show();
                        strip.PerformLayout();
                        Application.DoEvents();
                        var bounds = host.Bounds;
                        var left = (Button)host.Control.Controls["MenuArduPilotLink"];
                        var right = (Button)host.Control.Controls["MenuLocalizedGitHub"];
                        Assert.AreEqual(BrandLogoLinks.ArduPilotUrl, left.AccessibleDescription);
                        id = "titan-planner";
                        BrandLogoLinks.NotifyUserBrandChanged();
                        Assert.AreEqual("Titan Dynamics", left.AccessibleName);
                        Assert.AreEqual(bounds, host.Bounds);
                        AssertPartition(host.Control);
                        left.PerformClick();
                        right.PerformClick();
                        CollectionAssert.AreEqual(new[] { "https://titandynamics.aero", BrandLogoLinks.GitHubUrl }, clicked);
                        VerifyTone(strip, host.Control, Color.White, Color.Lime);
                        VerifyTone(strip, host.Control, Color.Black, Color.Fuchsia);
                        id = "px4";
                        BrandLogoLinks.NotifyUserBrandChanged();
                        Assert.AreEqual("https://px4.io/", left.AccessibleDescription);
                        left.PerformClick();
                        Assert.AreEqual("https://px4.io/", clicked[clicked.Count - 1]);
                        id = "../../titan-planner";
                        BrandLogoLinks.NotifyUserBrandChanged();
                        Assert.AreEqual(BrandLogoLinks.ArduPilotUrl, left.AccessibleDescription);
                        id = null;
                        BrandLogoLinks.NotifyUserBrandChanged();
                        Assert.AreEqual(BrandLogoLinks.ArduPilotUrl, left.AccessibleDescription);
                        Assert.AreEqual(bounds, host.Bounds);
                    }
                    // Disposal must remove the application refresh listener.
                    BrandLogoLinks.NotifyUserBrandChanged();
                }
                finally { Directory.Delete(dir, true); }
            });
        }

        [DataTestMethod]
        [DataRow("ardupilot")]
        [DataRow("titan-planner")]
        [DataRow("mfe")]
        [DataRow("px4")]
        public void BundledArtworkIsAvailableForBothToolbarTones(string presetId)
        {
            // The full test project references MissionPlanner.exe rather than compiling this internal type.
            var type = typeof(BrandLogoLinks).Assembly.GetType("MissionPlanner.Utilities.TopBarBrand", true);
            var preset = type.GetMethod("FromId").Invoke(null, new object[] { presetId });
            var load = type.GetMethod("TryLoadBundledAsset");
            using (var light = (Bitmap)load.Invoke(preset, new object[] { false }))
            using (var dark = (Bitmap)load.Invoke(preset, new object[] { true }))
            {
                Assert.IsNotNull(light);
                Assert.IsNotNull(dark);
            }
        }

        [DataTestMethod]
        [DataRow(1231, false)]
        [DataRow(1231, true)]
        [DataRow(1920, false)]
        [DataRow(1920, true)]
        public void BundledArduPilotUsesOriginalToolbarScale(int width, bool dark)
        {
            InSta(() =>
            {
                string preset = null;
                using (var fixture = new ToolbarFixture(1, width, true, () => preset))
                {
                    fixture.Menu.BackColor = dark ? Color.FromArgb(38, 38, 38) : Color.WhiteSmoke;
                    Assert.AreEqual(width, fixture.Menu.Width);
                    var originalSize = fixture.Brand.Size;
                    var connection = fixture.Connection.Bounds;
                    var connect = fixture.Connect.Bounds;
                    preset = "ardupilot";
                    BrandLogoLinks.NotifyUserBrandChanged();
                    Application.DoEvents();

                    int logoHeight = (int)Math.Round(fixture.Menu.DisplayRectangle.Height * 31.0 / 58);
                    Assert.AreEqual((int)Math.Round(logoHeight * 632.0 / 103), fixture.Brand.Width);
                    Assert.IsTrue(fixture.Brand.Width > originalSize.Width);
                    Assert.AreEqual(ToolStripItemPlacement.Main, fixture.Brand.Placement);
                    Assert.AreEqual(connection, fixture.Connection.Bounds);
                    Assert.AreEqual(connect, fixture.Connect.Bounds);
                    Assert.IsTrue(fixture.Brand.Bounds.Right < connection.Left);
                    AssertPartition(fixture.Brand.Control);
                    fixture.SaveScreenshot("ardupilot-" + (dark ? "dark-" : "light-") + width);

                    preset = null;
                    BrandLogoLinks.NotifyUserBrandChanged();
                    Application.DoEvents();
                    Assert.AreEqual(originalSize, fixture.Brand.Size);
                    Assert.AreEqual(connection, fixture.Connection.Bounds);
                }
            });
        }

        [DataTestMethod]
        [DataRow(1231, 1.0, ToolStripItemPlacement.Main)]
        // The connected 125% fixture already overflows the default brand at this width.
        [DataRow(1231, 1.25, ToolStripItemPlacement.Overflow)]
        [DataRow(1920, 1.0, ToolStripItemPlacement.Main)]
        [DataRow(1920, 1.25, ToolStripItemPlacement.Main)]
        public void BundledTitanMatchesOriginalVisibleScale(int width, double scale, ToolStripItemPlacement placement)
        {
            InSta(() =>
            {
                string preset = null;
                using (var fixture = new ToolbarFixture(scale, width, true, () => preset))
                {
                    fixture.Menu.BackColor = Color.WhiteSmoke;
                    Assert.AreEqual(width, fixture.Menu.Width);
                    Assert.AreEqual(placement, fixture.Brand.Placement, "Default brand placement in this fixture");
                    var defaultSize = fixture.Brand.Size;
                    var connection = fixture.Connection.Bounds;
                    var connect = fixture.Connect.Bounds;

                    preset = "titan-planner";
                    BrandLogoLinks.NotifyUserBrandChanged();
                    Application.DoEvents();

                    int height = fixture.Menu.DisplayRectangle.Height;
                    int visibleHeight = (int)Math.Round(height * (31.0 * 61 / 79) / 58);
                    Assert.AreEqual((int)Math.Round(visibleHeight * 331.0 / 61), fixture.Brand.Width);
                    Assert.AreEqual(placement, fixture.Brand.Placement);
                    Assert.AreEqual(ToolStripItemPlacement.Main, fixture.Connection.Placement);
                    Assert.AreEqual(ToolStripItemPlacement.Main, fixture.Connect.Placement);
                    Assert.AreEqual(connection, fixture.Connection.Bounds);
                    Assert.AreEqual(connect, fixture.Connect.Bounds);

                    var lightBounds = fixture.Brand.Bounds;
                    fixture.Menu.BackColor = Color.FromArgb(38, 38, 38);
                    Application.DoEvents();
                    Assert.AreEqual(placement, fixture.Brand.Placement);
                    Assert.AreEqual(lightBounds, fixture.Brand.Bounds);

                    if (placement == ToolStripItemPlacement.Main)
                    {
                        Assert.IsTrue(fixture.Menu.ClientRectangle.Contains(fixture.Brand.Bounds));
                        Assert.AreEqual(fixture.Brand.Margin.Right, connection.Left - fixture.Brand.Bounds.Right);
                        AssertPartition(fixture.Brand.Control);
                    }
                    else
                    {
                        fixture.Menu.OverflowButton.ShowDropDown();
                        try
                        {
                            Application.DoEvents();
                            Assert.IsTrue(fixture.Brand.Control.Visible, "Brand is reachable in overflow");
                            Assert.IsTrue(fixture.Brand.GetCurrentParent().ClientRectangle.Contains(fixture.Brand.Control.Bounds),
                                "Overflow contains the complete brand");
                            AssertPartition(fixture.Brand.Control);
                        }
                        finally { fixture.Menu.OverflowButton.HideDropDown(); }
                    }

                    preset = null;
                    BrandLogoLinks.NotifyUserBrandChanged();
                    Application.DoEvents();
                    Assert.AreEqual(defaultSize, fixture.Brand.Size);
                    Assert.AreEqual(placement, fixture.Brand.Placement);
                    Assert.AreEqual(connection, fixture.Connection.Bounds);
                    Assert.AreEqual(connect, fixture.Connect.Bounds);
                }
            });
        }

        [TestMethod]
        public void BundledPx4HasTransparentCornersAndSeparateLinks()
        {
            InSta(() =>
            {
                var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
                var assets = Path.Combine(directory, "toolbar-brand");
                Directory.CreateDirectory(assets);
                try
                {
                    using (var fixture = new ToolbarFixture(1, 1231, false, () => "px4", directory))
                    {
                        var logo = fixture.Brand.Control;
                        var bounds = fixture.Brand.Bounds;
                        var connection = fixture.Connection.Bounds;
                        var left = (Button)logo.Controls["MenuArduPilotLink"];
                        var right = (Button)logo.Controls["MenuLocalizedGitHub"];
                        foreach (var tone in new[] { Color.FromArgb(36, 36, 36), Color.WhiteSmoke })
                        {
                            fixture.Menu.BackColor = tone;
                            Application.DoEvents();
                            Assert.AreEqual(bounds, fixture.Brand.Bounds);
                            Assert.AreEqual(connection, fixture.Connection.Bounds);
                            Assert.AreEqual(logo.Height * 2 / 3, left.Top);
                            Assert.AreEqual(left.Top, right.Top);
                            Assert.AreEqual(left.Right, right.Left);
                            Assert.IsNull(logo.GetChildAtPoint(new Point(logo.Width / 2, left.Top / 2)));
                            using (var frame = new Bitmap(logo.Width, logo.Height))
                            {
                                logo.DrawToBitmap(frame, logo.ClientRectangle);
                                int mid = logo.Width / 2;
                                Assert.AreEqual(tone.ToArgb(), frame.GetPixel(mid, 1).ToArgb());
                                Assert.IsTrue(Enumerable.Range(0, left.Top).Any(y =>
                                    frame.GetPixel(mid, y).GetBrightness() < 0.05f));
                                foreach (var link in new[] { left, right })
                                    Assert.IsTrue(Enumerable.Range(link.Left, link.Width).Any(x =>
                                        frame.GetPixel(x, link.Top + link.Height / 2).ToArgb() != tone.ToArgb()));
                            }
                            fixture.SaveScreenshot(tone == Color.WhiteSmoke ? "px4-light" : "px4-dark");
                        }
                        left.PerformClick();
                        right.PerformClick();
                        CollectionAssert.AreEqual(new[] { "https://px4.io/", BrandLogoLinks.GitHubUrl }, fixture.Opened);

                        SaveFixture(Path.Combine(assets, "px4-dark.png"), Color.Lime);
                        BrandLogoLinks.NotifyUserBrandChanged();
                        VerifyTone(fixture.Menu, logo, Color.Black, Color.Lime);
                        Assert.IsTrue(left.Top > 0, "Switching back to the light toolbar restores captions.");
                        SaveFixture(Path.Combine(assets, "px4.png"), Color.Fuchsia);
                        BrandLogoLinks.NotifyUserBrandChanged();
                        AssertPartition(logo);
                        VerifyTone(fixture.Menu, logo, Color.White, Color.Fuchsia);
                        VerifyTone(fixture.Menu, logo, Color.Black, Color.Lime);
                    }
                }
                finally { Directory.Delete(directory, true); }
            });
        }

        [TestMethod]
        public void BundledMfeCaptionKeepsContrastOnBothLightThemeHitRegions()
        {
            InSta(() =>
            {
                var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
                var assets = Path.Combine(directory, "toolbar-brand");
                Directory.CreateDirectory(assets);
                try
                {
                    using (var fixture = new ToolbarFixture(1, 1231, false, () => "mfe", directory))
                    {
                        var logo = fixture.Brand.Control;
                        var bounds = fixture.Brand.Bounds;
                        var light = Color.FromArgb(238, 238, 238);
                        var dark = Color.FromArgb(32, 32, 32);
                        var backing = Color.FromArgb(48, 48, 48);
                        int height = logo.Height * 2 / 3;
                        int top = (logo.Height - height) / 2;
                        int bottom = top + height - 1;
                        int middle = logo.Width / 2;
                        using (var lightTile = new Bitmap(2, 2))
                        using (var darkTile = new Bitmap(2, 2))
                        using (var frame = new Bitmap(logo.Width, logo.Height))
                        {
                            using (var graphics = Graphics.FromImage(lightTile)) graphics.Clear(light);
                            using (var graphics = Graphics.FromImage(darkTile)) graphics.Clear(dark);
                            fixture.Menu.BackgroundImageLayout = ImageLayout.Tile;
                            fixture.Menu.BackgroundImage = lightTile;
                            logo.DrawToBitmap(frame, logo.ClientRectangle);
                            Assert.AreEqual(backing.ToArgb(), frame.GetPixel(middle - 1, bottom).ToArgb());
                            Assert.AreEqual(backing.ToArgb(), frame.GetPixel(middle, bottom).ToArgb());
                            Assert.AreEqual(light.ToArgb(), frame.GetPixel(middle + 20, top + 1).ToArgb(),
                                "The original dark mark still sits on the light toolbar.");
                            Assert.AreEqual(light.ToArgb(), frame.GetPixel(middle, bottom + 2).ToArgb());

                            fixture.Menu.BackgroundImage = darkTile;
                            logo.DrawToBitmap(frame, logo.ClientRectangle);
                            Assert.AreEqual(dark.ToArgb(), frame.GetPixel(middle, bottom).ToArgb());
                            fixture.Menu.BackgroundImage = lightTile;
                            logo.DrawToBitmap(frame, logo.ClientRectangle);
                            Assert.AreEqual(backing.ToArgb(), frame.GetPixel(middle, bottom).ToArgb());

                            Assert.AreEqual(bounds, fixture.Brand.Bounds);
                            AssertPartition(logo);
                            ((Button)logo.Controls["MenuArduPilotLink"]).PerformClick();
                            ((Button)logo.Controls["MenuLocalizedGitHub"]).PerformClick();
                            CollectionAssert.AreEqual(new[]
                            {
                                "https://ardupilot.org/?utm_source=Menu&utm_campaign=MP", BrandLogoLinks.GitHubUrl
                            }, fixture.Opened);

                            SaveFixture(Path.Combine(assets, "mfe-light.png"), Color.Lime);
                            BrandLogoLinks.NotifyUserBrandChanged();
                            logo.DrawToBitmap(frame, logo.ClientRectangle);
                            Assert.AreEqual(Color.Lime.ToArgb(), frame.GetPixel(middle, logo.Height / 2).ToArgb());
                            Assert.AreEqual(light.ToArgb(), frame.GetPixel(middle, bottom).ToArgb(),
                                "Imported MFE artwork keeps its transparent background.");
                            fixture.Menu.BackgroundImage = null;
                        }
                    }
                }
                finally { Directory.Delete(directory, true); }
            });
        }

        private static void SaveFixture(string path, Color color)
        {
            using (var bitmap = new Bitmap(20, 20))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var fill = new SolidBrush(color))
            {
                graphics.Clear(Color.Transparent);
                graphics.FillRectangle(fill, 3, 3, 14, 14);
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        private static void VerifyTone(ToolStrip strip, Control logo, Color background, Color color)
        {
            using (var tile = new Bitmap(2, 2))
            using (var bitmap = new Bitmap(logo.Width, logo.Height))
            {
                using (var graphics = Graphics.FromImage(tile)) graphics.Clear(background);
                strip.BackgroundImageLayout = ImageLayout.Tile;
                strip.BackgroundImage = tile;
                try
                {
                    logo.DrawToBitmap(bitmap, logo.ClientRectangle);
                    Assert.AreEqual(color.ToArgb(), bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2).ToArgb());
                }
                finally { strip.BackgroundImage = null; }
            }
        }

        private static void AssertPartition(Control links, bool hitTest = true)
        {
            int middle = links.Width / 2;
            var left = links.Controls["MenuArduPilotLink"];
            var right = links.Controls["MenuLocalizedGitHub"];
            Assert.AreEqual(0, left.Left);
            Assert.AreEqual(middle, left.Width);
            Assert.AreEqual(middle, right.Left);
            Assert.AreEqual(links.Width, right.Right);
            Assert.AreEqual(links.Height, left.Height);
            Assert.AreEqual(links.Height, right.Height);
            if (hitTest)
            {
                Assert.AreEqual(left, links.GetChildAtPoint(new Point(middle - 1, links.Height / 2)));
                Assert.AreEqual(right, links.GetChildAtPoint(new Point(middle, links.Height / 2)));
            }
        }

        [TestMethod]
        public void LinksExposeIndependentNamesAndExactClickBoundary()
        {
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                {
                    var links = fixture.Brand.Control;
                    var left = (Button)links.Controls["MenuArduPilotLink"];
                    var right = (Button)links.Controls["MenuLocalizedGitHub"];
                    AssertPartition(links);
                    Assert.AreEqual("ArduPilot", left.AccessibleName);
                    Assert.AreEqual("GitHub: reliable-ly0411", right.AccessibleName);
                    Assert.AreEqual(AccessibleRole.Link, left.AccessibleRole);
                    Assert.AreEqual(AccessibleRole.Link, right.AccessibleRole);
                    Assert.AreEqual(BrandLogoLinks.ArduPilotUrl, left.AccessibleDescription);
                    Assert.AreEqual(BrandLogoLinks.GitHubUrl, right.AccessibleDescription);
                    Assert.AreEqual(0, left.TabIndex);
                    Assert.AreEqual(1, right.TabIndex);
                    Assert.IsTrue(left.TabStop && right.TabStop);
                    left.PerformClick();
                    right.PerformClick();
                    CollectionAssert.AreEqual(new[] { BrandLogoLinks.ArduPilotUrl, BrandLogoLinks.GitHubUrl }, fixture.Opened);
                }
            });
        }

        [TestMethod]
        public void NativeAccessibilityDefaultActionsInvokeBothLinks()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                Assert.Inconclusive("Windows accessibility bridge is covered on the Windows runner");
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                {
                    var left = fixture.Brand.Control.Controls["MenuArduPilotLink"];
                    var right = fixture.Brand.Control.Controls["MenuLocalizedGitHub"];
                    Assert.AreEqual("ArduPilot", left.AccessibilityObject.Name);
                    Assert.AreEqual("GitHub: reliable-ly0411", right.AccessibilityObject.Name);
                    Assert.AreEqual(AccessibleRole.Link, left.AccessibilityObject.Role);
                    Assert.AreEqual(AccessibleRole.Link, right.AccessibilityObject.Role);
                    left.AccessibilityObject.DoDefaultAction();
                    right.AccessibilityObject.DoDefaultAction();
                    CollectionAssert.AreEqual(new[] { BrandLogoLinks.ArduPilotUrl, BrandLogoLinks.GitHubUrl }, fixture.Opened);
                }
            });
        }

        [TestMethod]
        public void KeyboardArrowsAndEnterReachBothLinks()
        {
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                {
                    var left = fixture.Brand.Control.Controls["MenuArduPilotLink"];
                    var right = fixture.Brand.Control.Controls["MenuLocalizedGitHub"];
                    Assert.IsTrue(left.Focus(), "Focus left link");
                    Assert.IsTrue(PreProcess(left, Keys.Tab), "Tab advances within group");
                    Assert.IsTrue(right.Focused, "Right link receives Tab");
                    Assert.IsTrue(PreProcess(right, Keys.Shift | Keys.Tab), "Shift+Tab returns within group");
                    Assert.IsTrue(left.Focused, "Left link receives Shift+Tab");
                    Assert.IsTrue(PreProcess(left, Keys.Right), "Right arrow handled");
                    Assert.IsTrue(right.Focused, "Right arrow focuses GitHub");
                    Assert.IsTrue(PreProcess(right, Keys.Enter), "Enter invokes GitHub");
                    Assert.IsTrue(PreProcess(right, Keys.Left), "Left arrow handled");
                    Assert.IsTrue(left.Focused, "Left arrow focuses ArduPilot");
                    Assert.IsTrue(PreProcess(left, Keys.Enter), "Enter invokes ArduPilot");
                    CollectionAssert.AreEqual(new[] { BrandLogoLinks.GitHubUrl, BrandLogoLinks.ArduPilotUrl }, fixture.Opened);
                }
            });
        }

        private static bool PreProcess(Control control, Keys key)
        {
            var message = Message.Create(control.Handle, 0x100, (IntPtr)key, IntPtr.Zero);
            return control.PreProcessMessage(ref message);
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [TestMethod]
        public void NativeSpaceKeyInvokesFocusedLink()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                Assert.Inconclusive("Native Windows key dispatch is covered on the Windows runner");
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                {
                    foreach (var name in new[] { "MenuArduPilotLink", "MenuLocalizedGitHub" })
                    {
                        var link = fixture.Brand.Control.Controls[name];
                        Assert.IsTrue(link.Focus());
                        SendMessage(link.Handle, 0x100, (IntPtr)Keys.Space, (IntPtr)1);
                        SendMessage(link.Handle, 0x101, (IntPtr)Keys.Space, (IntPtr)1);
                    }
                    CollectionAssert.AreEqual(new[] { BrandLogoLinks.ArduPilotUrl, BrandLogoLinks.GitHubUrl }, fixture.Opened);
                }
            });
        }

        [TestMethod]
        public void NativeMouseLeaveFromEitherLinkReachesToolbarHost()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                Assert.Inconclusive("Native mouse dispatch is covered on the Windows runner");
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                {
                    int leaves = 0;
                    fixture.Brand.MouseLeave += (sender, args) => leaves++;
                    foreach (var name in new[] { "MenuArduPilotLink", "MenuLocalizedGitHub" })
                        SendMessage(fixture.Brand.Control.Controls[name].Handle, 0x2A3, IntPtr.Zero, IntPtr.Zero);
                    Assert.IsTrue(leaves >= 2, "Auto-hide must observe leaving either child link");
                }
            });
        }

        [TestMethod]
        public void LiveToolbarResizingKeepsImageProportionsAndRebuildsHitRegions()
        {
            InSta(() =>
            {
                using (var stream = typeof(BrandLogoLinks).Assembly.GetManifestResourceStream("MissionPlanner.Resources.LocalizedBrandLogo.png"))
                using (var artwork = Image.FromStream(stream))
                using (var fixture = new ToolbarFixture(1, 1920, false))
                {
                    double aspectRatio = artwork.Width / (double)artwork.Height;
                    int previous = 0;
                    foreach (int height in new[] { 58, 73, 87, 116 })
                    {
                        fixture.Menu.Height = height;
                        fixture.Menu.PerformLayout();
                        Application.DoEvents();
                        Assert.IsTrue(fixture.Brand.Width > previous, "Resize must use the live toolbar height");
                        Assert.AreEqual((height * 2 / 3) * aspectRatio, (double)fixture.Brand.Width, 0.5,
                            "Artwork proportions must be preserved within half a pixel of width rounding");
                        AssertPartition(fixture.Brand.Control);
                        previous = fixture.Brand.Width;
                    }
                }
            });
        }

        [TestMethod]
        public void PngKeepsSuppliedDimensionsCoreColorsAndTransparentCounters()
        {
            using (var stream = typeof(BrandLogoLinks).Assembly.GetManifestResourceStream("MissionPlanner.Resources.LocalizedBrandLogo.png"))
            using (var image = new Bitmap(stream))
            {
                Assert.AreEqual(new Size(589, 174), image.Size);
                // The transparent crop removed three rows above these unchanged pixels.
                Assert.AreEqual(Color.FromArgb(255, 25, 141, 255).ToArgb(), image.GetPixel(40, 137).ToArgb());
                Assert.AreEqual(Color.FromArgb(255, 15, 129, 244).ToArgb(), image.GetPixel(145, 108).ToArgb());
                Assert.AreEqual(Color.FromArgb(255, 42, 42, 42).ToArgb(), image.GetPixel(567, 122).ToArgb());
                Assert.AreEqual(Color.FromArgb(255, 45, 40, 36).ToArgb(), image.GetPixel(382, 87).ToArgb());
                foreach (var point in new[] { Point.Empty, new Point(588, 173), new Point(380, 122) })
                    Assert.AreEqual(0, (int)image.GetPixel(point.X, point.Y).A);
                Assert.IsTrue(Enumerable.Range(0, image.Width).Any(x => image.GetPixel(x, 87).A > 0 && image.GetPixel(x, 87).A < 255));
            }
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void NavigationRefreshPaintsTheActualToolbarBackground(bool dark)
        {
            InSta(() =>
            {
                using (var fixture = new ToolbarFixture(1, 1231, false))
                using (var background = new Bitmap(2, 2))
                using (var frame = new Bitmap(fixture.Menu.Width, fixture.Menu.Height))
                {
                    var color = dark ? Color.FromArgb(64, 64, 64) : Color.WhiteSmoke;
                    using (var graphics = Graphics.FromImage(background)) graphics.Clear(color);
                    fixture.Menu.BackgroundImage = background;
                    fixture.Menu.BackgroundImageLayout = ImageLayout.Tile;
                    for (int page = 0; page < 4; page++)
                    {
                        fixture.Brand.BackColor = Color.WhiteSmoke;
                        fixture.Brand.BackgroundImage = background;
                        fixture.Brand.Control.BackColor = Color.WhiteSmoke;
                        Assert.IsTrue(BrandLogoLinks.PreserveSurface(fixture.Brand));
                        Assert.AreEqual(Color.Transparent, fixture.Brand.BackColor);
                        Assert.AreEqual(Color.Transparent, fixture.Brand.Control.BackColor);
                        Assert.IsNull(fixture.Brand.BackgroundImage);
                        Assert.IsFalse(BrandLogoLinks.PreserveSurface(fixture.Connect));
                        fixture.Menu.DrawToBitmap(frame, fixture.Menu.ClientRectangle);
                        Assert.AreEqual(color.ToArgb(), frame.GetPixel(fixture.Brand.Bounds.Left + 2, 2).ToArgb(), "No white logo rectangle");
                    }
                    fixture.SaveScreenshot(dark ? "dark" : "light");
                    fixture.Menu.BackgroundImage = null;
                }
            });
        }

        private sealed class ToolbarFixture : IDisposable
        {
            public readonly Form Form;
            public readonly MenuStrip Menu;
            public readonly ToolStripControlHost Brand;
            public readonly ToolStripControlHost Connection;
            public readonly ToolStripButton Connect;
            public readonly ToolStripButton Original;
            public readonly List<string> Opened = new List<string>();

            public ToolbarFixture(double scale, int width, bool connected, Func<string> preset = null, string dataDirectory = null)
            {
                Form = new Form { AutoScaleMode = AutoScaleMode.None, ClientSize = new Size(width, 250), StartPosition = FormStartPosition.Manual, Location = Point.Empty };
                Menu = new MenuStrip { AutoSize = false, Height = (int)Math.Round(58 * scale), Padding = Padding.Empty, BackColor = Color.FromArgb(64, 64, 64) };
                if (preset != null)
                {
                    // Headless Windows runners clamp the outer window near 1024 px.
                    // Give only the test strip the requested width; the product is unmodified.
                    Menu.Dock = DockStyle.None;
                    Menu.Width = width;
                }
                Form.Controls.Add(Menu);
                for (int index = 0; index < 6; index++)
                    Menu.Items.Add(new ToolStripButton { Name = "Navigation" + index, Text = "Tab " + index,
                        AutoSize = false, Size = new Size((int)(55 * scale), Menu.Height), Margin = Padding.Empty });
                Menu.Items.Add(new ToolStripControlHost(new Panel { Size = new Size((int)(200 * scale), (int)(32 * scale)),
                    MinimumSize = new Size((int)(180 * scale), (int)(32 * scale)) })
                    { Name = "VehicleState", AutoSize = false, Size = new Size((int)(200 * scale), (int)(32 * scale)),
                        Margin = new Padding((int)(8 * scale), 0, 0, 0), Visible = connected });
                Connect = new ToolStripButton { Name = "MenuConnect", Text = "Connect", Alignment = ToolStripItemAlignment.Right,
                    AutoSize = false, Size = new Size((int)(79 * scale), Menu.Height), Margin = Padding.Empty };
                Menu.Items.Add(Connect);
                var control = new UserControl { AutoScaleMode = AutoScaleMode.None, Size = new Size((int)(241 * scale), Menu.Height),
                    MinimumSize = new Size((int)(200 * scale), (int)(47 * scale)) };
                control.Controls.Add(new ComboBox { Name = "Serial", Location = Point.Empty, Width = (int)(121 * scale), Text = "AUTO" });
                control.Controls.Add(new ComboBox { Name = "Baud", Location = new Point((int)(127 * scale), 0), Width = (int)(111 * scale), Text = "115200" });
                Connection = new ToolStripControlHost(control) { Name = "Connection", Alignment = ToolStripItemAlignment.Right, Margin = Padding.Empty };
                Menu.Items.Add(Connection);
                Original = new ToolStripButton { Name = "MenuArduPilot", Alignment = ToolStripItemAlignment.Right,
                    AutoSize = false, Size = new Size(255, 40), Margin = Padding.Empty };
                Menu.Items.Add(Original);
                Brand = preset == null
                    ? BrandLogoLinks.Configure(Menu, Original, Opened.Add, Connection, Connect)
                    : BrandLogoLinks.ConfigureUserBrand(Menu, Original, Opened.Add,
                        preset, () => dataDirectory, Connection, Connect);
                Form.Show();
                Menu.PerformLayout();
                Application.DoEvents();
                SaveScreenshot("initial-" + scale + "-" + width + "-" + connected);
            }

            public void SaveScreenshot(string name, Control surface = null)
            {
                var directory = Environment.GetEnvironmentVariable("BRAND_LOGO_SCREENSHOTS");
                if (string.IsNullOrEmpty(directory)) return;
                System.IO.Directory.CreateDirectory(directory);
                surface = surface ?? Menu;
                using (var frame = new Bitmap(surface.Width, surface.Height))
                {
                    surface.DrawToBitmap(frame, surface.ClientRectangle);
                    frame.Save(System.IO.Path.Combine(directory, name + ".png"));
                }
            }

            public void Dispose()
            {
                Form.Close();
                Form.Dispose();
            }
        }
    }
}
