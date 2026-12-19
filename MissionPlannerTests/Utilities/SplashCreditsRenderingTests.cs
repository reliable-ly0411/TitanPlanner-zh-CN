using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class SplashCreditsRenderingTests
    {
        [TestMethod]
        public void SplashCreditsStrokeDoesNotPaintABox()
        {
            Exception failure = null;
            var worker = new Thread(() =>
            {
                try
                {
                    VerifyBuiltInArtwork();
                    VerifyAtScale(new Size(660, 400), 96, Color.FromArgb(255, 219, 117), false, new Size(800, 380));
                    VerifyAtScale(new Size(660, 400), 120, Color.FromArgb(79, 38, 64), true, new Size(900, 1600));
                    VerifyAtScale(new Size(620, 430), 144, Color.FromArgb(255, 219, 117), true, new Size(800, 380));
                    VerifyAtScale(new Size(620, 430), 144, Color.FromArgb(79, 38, 64), false, new Size(800, 380));
                    // At 660 pixels wide this artwork is 82 pixels tall. The full height
                    // can hold all three credits even when the lower half alone cannot.
                    VerifyAtScale(new Size(660, 400), 96, Color.FromArgb(255, 219, 117), false, new Size(3840, 480));
                    VerifyAtScale(new Size(660, 400), 120, Color.FromArgb(79, 38, 64), true, new Size(3840, 480));
                    VerifyAtScale(new Size(660, 400), 144, Color.FromArgb(79, 38, 64), true, new Size(3840, 480));
                    VerifyAtScale(new Size(1000, 800), 192, Color.FromArgb(255, 219, 117), false, new Size(3840, 480));
                    // This thin artwork cannot fit the three credits. Its pixels and
                    // accessible credit text must remain intact without a partial overlay.
                    VerifyAtScale(new Size(660, 400), 120, Color.FromArgb(79, 38, 64), true,
                        new Size(3840, 120), expectPaintedCredits: false);
                }
                catch (Exception ex) { failure = ex; }
            });
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            Assert.IsTrue(worker.Join(TimeSpan.FromSeconds(15)), "Screenshot rendering timed out.");
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private sealed class OffscreenSplash : MissionPlanner.Splash
        {
            internal void LoadArtwork() => OnLoad(EventArgs.Empty);
        }

        private static void VerifyBuiltInArtwork()
        {
            var resources = new ComponentResourceManager(typeof(MissionPlanner.Splash));
            using (var image = new Bitmap((Image)resources.GetObject("titanLogo.Image")))
            using (var splash = new OffscreenSplash())
            {
                var picture = LayoutArtwork(splash, image);
                using (var frame = new Bitmap(picture.Width, picture.Height))
                    VerifyNativeFrame(picture, frame, expectPaintedCredits: true, creditsInLowerHalf: true);
            }
        }

        private static void VerifyNativeFrame(PictureBox picture, Bitmap frame, bool expectPaintedCredits,
            bool creditsInLowerHalf = false)
        {
            using (var clean = new Bitmap(picture.Width, picture.Height))
            using (var artworkOnly = new PictureBox { Size = picture.Size, Image = picture.Image,
                SizeMode = PictureBoxSizeMode.StretchImage, BackColor = picture.Parent.BackColor })
            {
                picture.DrawToBitmap(frame, picture.ClientRectangle);
                artworkOnly.DrawToBitmap(clean, artworkOnly.ClientRectangle);
                int midX = frame.Width / 2, midY = frame.Height / 2;
                foreach (var edge in new[] { new Point(0, midY), new Point(frame.Width - 1, midY),
                    new Point(midX, 0), new Point(midX, frame.Height - 1) })
                {
                    Assert.AreEqual(clean.GetPixel(edge.X, edge.Y).ToArgb(), frame.GetPixel(edge.X, edge.Y).ToArgb(),
                        "The fitted artwork edge changed.");
                }

                int fill = 0, stroke = 0, changed = 0;
                for (int y = 0; y < frame.Height; y++)
                for (int x = 0; x < frame.Width; x++)
                {
                    var pixel = frame.GetPixel(x, y);
                    if (pixel.ToArgb() == clean.GetPixel(x, y).ToArgb()) continue;
                    changed++;
                    if (creditsInLowerHalf)
                        Assert.IsTrue(y >= frame.Height / 2, "Credits changed the upper half of the packaged artwork.");
                    if (pixel.R > 200 && pixel.G > 200 && pixel.B > 200) fill++;
                    else if (pixel.R < 34 && pixel.G < 34 && pixel.B < 34) stroke++;
                }
                if (expectPaintedCredits)
                    Assert.IsTrue(fill > 12 && stroke > 12, "The visible splash is missing the outlined credits.");
                else
                    Assert.AreEqual(0, changed, "A partial credit changed the thin artwork.");
            }
        }

        private static PictureBox LayoutArtwork(OffscreenSplash splash, Image artwork)
        {
            var picture = (PictureBox)splash.Controls["titanLogo"];
            picture.Image = artwork;

            var workArea = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size initial = splash.ClientSize;
            splash.LoadArtwork();
            splash.PerformLayout();
            Assert.IsTrue(workArea.Contains(splash.Bounds), "Splash extends outside the monitor work area.");
            Assert.AreEqual(splash.ClientRectangle, picture.Bounds, "Artwork does not fill the splash bounds.");
            Assert.AreEqual(PictureBoxSizeMode.StretchImage, picture.SizeMode, "A second fit can add a letterbox.");

            var limit = new Size(Math.Min(initial.Width, workArea.Width), Math.Min(initial.Height, workArea.Height));
            var fitted = picture.ClientSize;
            Assert.IsTrue(fitted.Width <= limit.Width && fitted.Height <= limit.Height &&
                (fitted.Width == limit.Width || fitted.Height == limit.Height), "Splash does not use the fitting dimension.");
            double idealOtherSide = fitted.Width == limit.Width
                ? fitted.Width * artwork.Height / (double)artwork.Width
                : fitted.Height * artwork.Width / (double)artwork.Height;
            int actualOtherSide = fitted.Width == limit.Width ? fitted.Height : fitted.Width;
            Assert.IsTrue(Math.Abs(actualOtherSide - idealOtherSide) <= 0.5,
                "Artwork does not retain its aspect ratio within pixel rounding.");

            return picture;
        }

        private static void VerifyAtScale(Size canvas, float dpi, Color artwork, bool chinese,
            Size artworkSize, bool expectPaintedCredits = true)
        {
            Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(chinese ? "zh-CN" : "en-US");
            using (var source = new Bitmap(artworkSize.Width, artworkSize.Height, PixelFormat.Format24bppRgb))
            using (var splash = new OffscreenSplash { ClientSize = canvas })
            {
                using (var graphics = Graphics.FromImage(source)) graphics.Clear(artwork);
                var picture = LayoutArtwork(splash, source);
                var fitted = picture.ClientSize;

                // Read the three source lines from the real Paint setup, even when the
                // artwork is too short to paint the credits legibly inside it.
                var lines = picture.AccessibleDescription.Split(new[] { Environment.NewLine }, StringSplitOptions.None);
                Assert.AreEqual(3, lines.Length);
                Assert.IsTrue(lines[0].StartsWith("Mission Planner") && lines[0].EndsWith(" · Michael Oborne"));
                Assert.IsTrue(lines[1].StartsWith("TitanPlanner") && lines[1].EndsWith(" · Mohammad Adib"));
                Assert.IsFalse(lines[1].Contains("Michael Oborne"));
                Assert.IsTrue(lines[2].StartsWith(chinese ? "构建基线 " : "Build baseline ") &&
                    lines[2].EndsWith(chinese ? " · 修改者：lyy0405" : " · Modified by: lyy0405"));

                using (var frame = new Bitmap(fitted.Width, fitted.Height))
                {
                    VerifyNativeFrame(picture, frame, expectPaintedCredits);
                    int colour = artwork.ToArgb();

                    // DrawToBitmap uses the current display DPI. Exercise the production
                    // credit renderer again with the same fitted picture at the requested DPI.
                    frame.SetResolution(dpi, dpi);
                    using (var graphics = Graphics.FromImage(frame))
                    {
                        graphics.Clear(artwork);
                        var draw = typeof(MissionPlanner.Splash).GetMethod("DrawCredits", BindingFlags.Static | BindingFlags.NonPublic);
                        Assert.IsNotNull(draw);
                        object[] arguments = { graphics, picture, lines, null, 0f };
                        var area = (Rectangle)draw.Invoke(null, arguments);
                        var rows = (Rectangle[])arguments[3];

                        if (expectPaintedCredits)
                        {
                            Assert.AreEqual(lines.Length, rows.Length);
                            Assert.IsTrue(area.Width > 0 && area.Height > 0 && picture.ClientRectangle.Contains(area),
                                "Credits extend outside the fitted artwork.");
                            foreach (var row in rows)
                            {
                                Assert.IsTrue(area.Contains(row), "Credit text extends outside its fit rectangle.");
                                int ink = 0;
                                for (int y = row.Top; y < row.Bottom; y++)
                                for (int x = row.Left; x < row.Right; x++)
                                {
                                    Color pixel = frame.GetPixel(x, y);
                                    if (pixel.R > 200 && pixel.G > 200 && pixel.B > 200 && pixel.ToArgb() != colour) ink++;
                                }
                                Assert.IsTrue(ink > 12, "A full credit row is missing its fill.");
                            }
                            Assert.AreEqual(colour, frame.GetPixel(area.Left, area.Top).ToArgb(),
                                "Credits painted a background behind the outline.");
                            Assert.AreEqual(colour, frame.GetPixel(area.Right - 1, area.Bottom - 1).ToArgb(),
                                "Credits painted a background behind the outline.");
                        }
                        else
                        {
                            Assert.AreEqual(Rectangle.Empty, area, "Credits must stay inside the artwork.");
                            Assert.AreEqual(0, rows.Length, "Credits should not paint partial rows.");
                        }

                        VerifyCreditsPixels(frame, area, artwork, expectPaintedCredits);
                    }
                }
            }
        }

        private static void VerifyCreditsPixels(Bitmap bitmap, Rectangle area, Color artwork, bool expectPaintedCredits)
        {
            int pristine = 0, light = 0, dark = 0, outside = 0;
            for (int y = 0; y < bitmap.Height; y++)
            for (int x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                if (color.ToArgb() == artwork.ToArgb()) pristine++;
                else if (!area.Contains(x, y)) outside++;
                else if (color.R > 200 && color.G > 200 && color.B > 200) light++;
                else if (color.R < 34 && color.G < 34 && color.B < 34) dark++;
            }
            Assert.AreEqual(0, outside, "Credits modified pixels outside the artwork overlay area.");
            if (!expectPaintedCredits)
                Assert.AreEqual(bitmap.Width * bitmap.Height, pristine, "Unpainted artwork changed.");
            else
            {
                int areaPixels = area.Width * area.Height;
                int unchangedInside = pristine - (bitmap.Width * bitmap.Height - areaPixels);
                Assert.IsTrue(unchangedInside > areaPixels / 3, "Credits obscured the artwork behind the letters.");
                Assert.IsTrue(light > 12 && dark > 12, "Expected both light glyphs and a dark outline.");
            }
        }
    }
}
