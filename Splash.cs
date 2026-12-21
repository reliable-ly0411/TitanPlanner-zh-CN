using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner
{
    // drawn as designed: MainV2 themes a form whose activation changes (WM_NCACTIVATE), which gave the splash's
    // transparent labels the theme's colors as the main window took over
    [PreventTheming]
    public partial class Splash : Form
    {
        public Splash()
        {
            InitializeComponent();

            string strVersion = File.Exists("version.txt")
                ? File.ReadAllText("version.txt").Trim()
                : Assembly.GetExecutingAssembly().GetName().Version.ToString();

            TXT_version.Text = UiText.Translate("Version: ") + strVersion;

            // Use theme color for bottom line instead of hardcoded green
            label1.ForeColor = ThemeManager.BannerColor2;
            label1.Text = UiText.Translate("by Michael Oborne | Modified by lyy0405");
#if !LIB
            InitializeAppearance(strVersion);
#endif

            Console.WriteLine(strVersion);

            Console.WriteLine("Splash .ctor");
        }

#if !LIB
        // The Mission Planner parent of Titan merge a4a9338c and the exact Titan source integrated here.
        // Update these pins with future source merges, not when a mirror advances.
        internal const string MissionPlannerSource = "261271928a78a9e91395ee9e380151dce4c34e73";
        internal const string TitanPlannerSource = "77adcfd54ff309d42f6acf8c66ccc6d20751811f";

        private void InitializeAppearance(string buildVersion)
        {
            string warning;
            var custom = DesktopAppearance.LoadSelectedStartupImage(out warning);
            if (custom != null)
            {
                titanLogo.Image = custom;
                Disposed += (sender, args) => custom.Dispose();
            }
            Icon = ThemeManager.FormIcon;
            label1.Hide();
            TXT_version.Hide();

            bool enhancedChinese = string.Equals(System.Globalization.CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.Ordinal);
            var lines = CreditLines(buildVersion, enhancedChinese);
            titanLogo.AccessibleDescription = string.Join(Environment.NewLine, lines);
            titanLogo.Paint += (sender, args) =>
            {
                DrawCredits(args.Graphics, titanLogo, lines, out _, out _);
            };
        }

        private static string[] CreditLines(string buildVersion, bool enhancedChinese)
        {
            string mission = MissionPlannerSource.Substring(0, 8);
            string titan = TitanPlannerSource.Substring(0, 8);
            return enhancedChinese
                ? new[] { "Mission Planner 上游基线 " + mission + " · Michael Oborne",
                          "TitanPlanner 上游基线 " + titan + " · Mohammad Adib",
                          "构建基线 " + buildVersion + " · 修改者：lyy0405" }
                : new[] { "Mission Planner upstream " + mission + " · Michael Oborne",
                          "TitanPlanner upstream " + titan + " · Mohammad Adib",
                          "Build baseline " + buildVersion + " · Modified by: lyy0405" };
        }

        protected override void OnLoad(EventArgs e)
        {
            if (titanLogo.Image != null)
            {
                Rectangle workArea = Screen.FromPoint(Cursor.Position).WorkingArea;
                var limit = new Size(Math.Min(ClientSize.Width, workArea.Width),
                    Math.Min(ClientSize.Height, workArea.Height));
                StartPosition = FormStartPosition.Manual;
                ClientSize = FitArtwork(titanLogo.Image.Size, limit);
                Location = new Point(workArea.Left + (workArea.Width - Width) / 2,
                    workArea.Top + (workArea.Height - Height) / 2);
                // The client area already follows the image ratio. Another Zoom pass can
                // leave a strip of background pixels when the dimensions have been rounded.
                titanLogo.SizeMode = PictureBoxSizeMode.StretchImage;
            }

            base.OnLoad(e);
        }

        private static Size FitArtwork(Size image, Size limit)
        {
            double scale = Math.Min(limit.Width / (double)image.Width, limit.Height / (double)image.Height);
            return new Size(Math.Max(1, (int)Math.Round(image.Width * scale)),
                Math.Max(1, (int)Math.Round(image.Height * scale)));
        }

        private static Rectangle DrawCredits(Graphics graphics, PictureBox picture, string[] lines,
            out Rectangle[] rows, out float fontPx)
        {
            rows = new Rectangle[0];
            fontPx = 0;
            if (picture.Image == null) return Rectangle.Empty;
            Rectangle layout = picture.ClientRectangle;
            int pad = Math.Max(5, (int)Math.Round(graphics.DpiY / 16.0));
            int stroke = Math.Max(1, Math.Min(3, (int)Math.Round(graphics.DpiY / 72.0)));
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
                                          TextFormatFlags.WordBreak | TextFormatFlags.PreserveGraphicsClipping;
            FontStyle style = picture.Font.Style | FontStyle.Bold;
            if (!picture.Font.FontFamily.IsStyleAvailable(style)) style = picture.Font.Style;
            float preferred = picture.Font.SizeInPoints;
            // Prefer the lower half of the artwork, then its full height.
            for (int pass = 0; pass < 2; pass++)
            {
                int maxWidth = layout.Width - 2 * pad;
                int maxHeight = pass == 0 ? layout.Height / 2 : layout.Height;
                if (maxWidth <= 0 || maxHeight <= 2 * pad) continue;

                for (float points = preferred; points >= 6; points -= .5f)
                using (var font = new Font(picture.Font.FontFamily, points, style, GraphicsUnit.Point))
                {
                    int width = 0, height = 2 * pad;
                    var heights = new int[lines.Length];
                    for (int i = 0; i < lines.Length; i++)
                    {
                        Size measured = TextRenderer.MeasureText(graphics, lines[i], font,
                            new Size(maxWidth, int.MaxValue), flags);
                        heights[i] = measured.Height;
                        width = Math.Max(width, measured.Width);
                        height += measured.Height;
                    }

                    if (width > maxWidth || height > maxHeight) continue;
                    fontPx = points;
                    var bounds = new Rectangle(layout.Left, layout.Bottom - height, width + 2 * pad, height);
                    rows = new Rectangle[lines.Length];
                    int y = bounds.Top + pad;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        var row = new Rectangle(bounds.Left + pad, y, width, heights[i]);
                        rows[i] = row;
                        y += heights[i];
                        // Draw only glyphs, never a background rectangle. Use the same native text
                        // renderer for the outline and fill so font fallback and wrapping stay aligned.
                        for (int dy = -stroke; dy <= stroke; dy++)
                        for (int dx = -stroke; dx <= stroke; dx++)
                        {
                            if (dx == 0 && dy == 0 || dx * dx + dy * dy > stroke * (stroke + 1)) continue;
                            Rectangle offset = row;
                            offset.Offset(dx, dy);
                            TextRenderer.DrawText(graphics, lines[i], font, offset, Color.FromArgb(20, 20, 20), flags);
                        }
                        TextRenderer.DrawText(graphics, lines[i], font, row, Color.White, flags);
                    }
                    return bounds;
                }
            }
            return Rectangle.Empty;
        }
#endif

        protected override void OnBackgroundImageChanged(EventArgs e)
        {
            // Mono cannot draw part of a 24 bit image, which the transparent labels need,
            // so they show as blank boxes. A 32 bit copy draws everywhere.
            if (BackgroundImage is Bitmap bitmap && bitmap.PixelFormat != PixelFormat.Format32bppArgb)
            {
                BackgroundImage = new Bitmap(bitmap);
                return;
            }

            base.OnBackgroundImageChanged(e);
        }
    }
}