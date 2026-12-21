#if !LIB
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MissionPlanner.Utilities
{
    /// <summary>One layout item with two independently accessible brand links.</summary>
    public static class BrandLogoLinks
    {
        private static readonly object LogoMarker = new object();
        private static event Action RefreshUserBrand;

        public static void NotifyUserBrandChanged() => RefreshUserBrand?.Invoke();

        public const string ArduPilotUrl = "https://ardupilot.org";
        public const string GitHubUrl = "https://github.com/reliable-ly0411";

        public static ToolStripControlHost Configure(ToolStrip menu, ToolStripButton original,
            Action<string> open, params ToolStripItem[] connectionItems)
        {
            return ConfigureCore(menu, original, open, null, null, connectionItems);
        }

        public static ToolStripControlHost ConfigureUserBrand(ToolStrip menu, ToolStripButton original,
            Action<string> open, Func<string> readPreset, Func<string> dataDirectory, params ToolStripItem[] connectionItems)
        {
            return ConfigureCore(menu, original, open, readPreset, dataDirectory, connectionItems);
        }

        private static ToolStripControlHost ConfigureCore(ToolStrip menu, ToolStripButton original,
            Action<string> open, Func<string> readPreset, Func<string> dataDirectory, ToolStripItem[] connectionItems)
        {
            BrandLogoControl links;
            using (var stream = typeof(BrandLogoLinks).Assembly.GetManifestResourceStream(
                "MissionPlanner.Resources.LocalizedBrandLogo.png"))
            using (var source = Image.FromStream(stream))
                links = new BrandLogoControl(new Bitmap(source), open);

            var host = new ToolStripControlHost(links)
            {
                Name = "MenuLocalizedBrand",
                AutoSize = false,
                Alignment = ToolStripItemAlignment.Right,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Overflow = ToolStripItemOverflow.AsNeeded,
                AccessibleName = "ArduPilot / GitHub: reliable-ly0411",
                AccessibleRole = AccessibleRole.Grouping,
                Tag = LogoMarker
            };

            if (readPreset != null)
            {
                Action refresh = () =>
                {
                    int height = menu.DisplayRectangle.Height;
                    var previousSize = links.SizeForToolbar(height);
                    var id = readPreset();
                    links.UpdateBrand(TopBarBrand.FromId(id), string.IsNullOrEmpty(id) ? null : dataDirectory());
                    host.AccessibleName = links.AccessibleName;
                    if (host.Owner == menu && links.SizeForToolbar(height) != previousSize)
                        menu.PerformLayout();
                };
                EventHandler refreshTheme = (sender, args) =>
                {
                    links.RefreshTheme();
                    host.AccessibleName = links.AccessibleName;
                    links.Invalidate(true);
                };
                refresh();
                RefreshUserBrand += refresh;
                menu.BackColorChanged += refreshTheme;
                menu.BackgroundImageChanged += refreshTheme;
                menu.BackgroundImageLayoutChanged += refreshTheme;
                links.ParentChanged += refreshTheme;
                links.SizeChanged += refreshTheme;
                host.Disposed += (sender, args) =>
                {
                    RefreshUserBrand -= refresh;
                    menu.BackColorChanged -= refreshTheme;
                    menu.BackgroundImageChanged -= refreshTheme;
                    menu.BackgroundImageLayoutChanged -= refreshTheme;
                    links.ParentChanged -= refreshTheme;
                    links.SizeChanged -= refreshTheme;
                };
            }

            menu.SuspendLayout();
            try
            {
                // Keep the public designer button as a hidden compatibility entry. Its
                // replacement is a single item: overflow can never split the picture.
                original.Available = false;
                original.Tag = LogoMarker;
                original.Click += (sender, args) => open(ArduPilotUrl);
                // ToolStrip places right-aligned items from the right edge in collection
                // order. Insert after both connection items so they keep their relative
                // order and the brand sits immediately to their left.
                int index = menu.Items.IndexOf(original);
                foreach (var item in connectionItems)
                    index = Math.Max(index, menu.Items.IndexOf(item) + 1);
                menu.Items.Insert(index, host);

                // MenuStrip defaults to CanOverflow=false, which lets left-hand hosted
                // controls overlap right-hand items when their combined widths exceed
                // the window. Keep connection controls on the bar; other items can use
                // the native overflow menu. The logo moves into overflow as a unit.
                menu.CanOverflow = true;
                foreach (var item in connectionItems)
                    item.Overflow = ToolStripItemOverflow.Never;

                LayoutEventHandler updateSize = (sender, args) =>
                {
                    // Use the live toolbar height after layout/DPI changes, never the
                    // designer button's stretched or stale Height. Render the original
                    // full-resolution PNG at paint time rather than scaling old halves.
                    var size = links.SizeForToolbar(menu.DisplayRectangle.Height);
                    if (host.Size != size) host.Size = size;
                    if (links.Size != size) links.Size = size;
                    int gap = Math.Max(1, (int)Math.Round(size.Height * 8.0 / 58));
                    var margin = new Padding(gap, 0, gap, 0);
                    if (host.Margin != margin) host.Margin = margin;
                };
                menu.Layout += updateSize;
                host.Disposed += (sender, args) => menu.Layout -= updateSize;
                updateSize(menu, null);
                PreserveSurface(host);
            }
            finally
            {
                menu.ResumeLayout(true);
            }
            return host;
        }

        /// <summary>Keep navigation selection from giving the logo an opaque background.</summary>
        public static bool PreserveSurface(ToolStripItem item)
        {
            if (!ReferenceEquals(item.Tag, LogoMarker)) return false;
            item.BackColor = Color.Transparent;
            item.BackgroundImage = null;
            var host = item as ToolStripControlHost;
            if (host != null)
            {
                host.Control.BackColor = Color.Transparent;
                host.Control.BackgroundImage = null;
                host.Control.Invalidate(true);
            }
            return true;
        }

        private sealed class BrandLogoControl : UserControl
        {
            private readonly Bitmap source;
            private readonly Bitmap inkSupport;
            private Bitmap lightAsset, darkAsset, neutralAsset;
            private Bitmap bundledLightAsset, bundledDarkAsset;
            private Rectangle originalArtworkBounds;
            private double originalArtworkHeight;
            private TopBarBrand brand = TopBarBrand.Localized;
            private bool separateLinks;
            private readonly Button left;
            private readonly Button right;
            private readonly ToolTip toolTip = new ToolTip();

            public BrandLogoControl(Bitmap source, Action<string> open)
            {
                this.source = source;
                inkSupport = CreateInkSupport(source);
                AutoScaleMode = AutoScaleMode.None;
                BackColor = Color.Transparent;
                Margin = Padding.Empty;
                Padding = Padding.Empty;
                TabStop = false;
                AccessibleName = "ArduPilot / GitHub: reliable-ly0411";
                AccessibleRole = AccessibleRole.Grouping;
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true);
                left = CreateLink("MenuArduPilotLink", "ArduPilot", ArduPilotUrl, 0, open);
                right = CreateLink("MenuLocalizedGitHub", "GitHub: reliable-ly0411", GitHubUrl, 1, open);
                Controls.Add(left);
                Controls.Add(right);
            }

            private Button CreateLink(string name, string text, string url, int tabIndex, Action<string> open)
            {
                var button = new BrandLinkButton
                {
                    Name = name,
                    Text = text,
                    AccessibleName = text,
                    AccessibleDescription = url,
                    AccessibleRole = AccessibleRole.Link,
                    TabIndex = tabIndex,
                    TabStop = true,
                    BackColor = Color.Transparent,
                    Cursor = Cursors.Hand,
                    UseVisualStyleBackColor = false,
                    FlatStyle = FlatStyle.Flat,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty
                };
                button.FlatAppearance.BorderSize = 0;
                button.Click += (sender, args) => open(button.AccessibleDescription);
                // ToolStripControlHost forwards the UserControl's leave event. Relay
                // leaves from the child hit regions too, for the menu's auto-hide mode.
                button.MouseLeave += (sender, args) => OnMouseLeave(args);
                toolTip.SetToolTip(button, text + "\n" + url);
                return button;
            }

            public void UpdateBrand(TopBarBrand preset, string directory)
            {
                DisposeAssets();
                brand = preset;
                lightAsset = brand.TryLoadAsset(directory, false);
                darkAsset = brand.TryLoadAsset(directory, true);
                neutralAsset = brand.TryLoadAsset(directory, null);
                bundledLightAsset = brand.TryLoadBundledAsset(false);
                bundledDarkAsset = brand.TryLoadBundledAsset(true);
                SetOriginalArtworkScale();
                RefreshTheme();
                Invalidate(true);
            }

            private Bitmap SelectArtwork(bool dark)
            {
                return (dark ? darkAsset : lightAsset) ?? neutralAsset ??
                    (dark ? bundledDarkAsset : bundledLightAsset) ?? source;
            }

            public void RefreshTheme()
            {
                if (left == null || IsDisposed) return;
                bool dark = NeedsInkSupport();
                var selected = SelectArtwork(dark);
                bool hasAsset = !ReferenceEquals(selected, source);
                // The bundled PX4 logo identifies the project; only the captions are links.
                bool captions = hasAsset && brand == TopBarBrand.Px4 &&
                    ReferenceEquals(selected, dark ? bundledDarkAsset : bundledLightAsset);
                if (separateLinks != captions)
                {
                    separateLinks = captions;
                    LayoutLinks();
                }
                var url = hasAsset ? brand.Url : ArduPilotUrl;
                var name = hasAsset ? brand.TargetName : "ArduPilot";
                if (url == left.AccessibleDescription && name == left.AccessibleName) return;
                left.Text = left.AccessibleName = name;
                left.AccessibleDescription = url;
                bool hasUrl = !string.IsNullOrEmpty(url);
                left.Enabled = hasUrl;
                AccessibleName = left.AccessibleName + " / " + right.AccessibleName;
                toolTip.SetToolTip(left, hasUrl ? name + "\n" + url : null);
            }

            private void SetOriginalArtworkScale()
            {
                originalArtworkBounds = Rectangle.Empty;
                // Keep the same geometry across both themes and retain the existing
                // sizing whenever the user has provided artwork for this preset.
                if (lightAsset != null || darkAsset != null || neutralAsset != null ||
                    bundledLightAsset == null || bundledDarkAsset == null)
                    return;

                if (ReferenceEquals(brand, TopBarBrand.ArduPilot))
                {
                    originalArtworkBounds = FindVisibleBounds(bundledLightAsset);
                    originalArtworkHeight = 31;
                }
                else if (ReferenceEquals(brand, TopBarBrand.Titan))
                {
                    // Titan Dynamics displays its full PNG in a 200 x 31 image without
                    // further scaling. Allocate only the visible fraction at that size.
                    var lightBounds = FindVisibleBounds(bundledLightAsset);
                    var darkBounds = FindVisibleBounds(bundledDarkAsset);
                    if (lightBounds.IsEmpty || darkBounds.IsEmpty)
                        return;
                    originalArtworkBounds = Rectangle.Union(lightBounds, darkBounds);
                    originalArtworkHeight = 31.0 * originalArtworkBounds.Height / bundledLightAsset.Height;
                }
            }

            private static Rectangle FindVisibleBounds(Bitmap bitmap)
            {
                int left = bitmap.Width, top = bitmap.Height, right = 0, bottom = 0;
                for (int y = 0; y < bitmap.Height; y++)
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).A == 0) continue;
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x + 1);
                    bottom = Math.Max(bottom, y + 1);
                }
                return right > left && bottom > top
                    ? Rectangle.FromLTRB(left, top, right, bottom) : Rectangle.Empty;
            }

            private int ArtworkHeightForToolbar(int height)
            {
                return Math.Max(1, originalArtworkBounds.IsEmpty
                    ? height * 2 / 3 : (int)Math.Round(height * originalArtworkHeight / 58));
            }

            public Size SizeForToolbar(int height)
            {
                height = Math.Max(1, height);
                var artworkSize = originalArtworkBounds.IsEmpty ? source.Size : originalArtworkBounds.Size;
                var width = Math.Max(2, (int)Math.Round(ArtworkHeightForToolbar(height) *
                    (double)artworkSize.Width / artworkSize.Height));
                return new Size(width, height);
            }

            protected override void OnResize(EventArgs e)
            {
                base.OnResize(e);
                if (left == null) return;
                LayoutLinks();
                Invalidate(true);
            }

            private void LayoutLinks()
            {
                int midpoint = Width / 2;
                int top = separateLinks ? Height * 2 / 3 : 0;
                left.Bounds = new Rectangle(0, top, midpoint, Height - top);
                right.Bounds = new Rectangle(midpoint, top, Width - midpoint, Height - top);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                PaintToolbarBackground(e.Graphics);
            }

            private void PaintToolbarBackground(Graphics graphics)
            {
                // Painting a transparent hosted control through ToolStrip.OnPaint also
                // repaints its items. Copy only the toolbar's background, never its text.
                var parent = Parent;
                var backdrop = parent;
                while (backdrop != null && backdrop.BackColor.A != 255) backdrop = backdrop.Parent;
                var color = backdrop == null ? SystemColors.Control : backdrop.BackColor;
                using (var brush = new SolidBrush(color))
                    graphics.FillRectangle(brush, ClientRectangle);
                var background = parent == null ? null : parent.BackgroundImage;
                if (background == null) return;
                var origin = Location;
                if (parent.BackgroundImageLayout == ImageLayout.Tile)
                {
                    using (var brush = new TextureBrush(background, WrapMode.Tile))
                    {
                        brush.TranslateTransform(-origin.X, -origin.Y);
                        graphics.FillRectangle(brush, ClientRectangle);
                    }
                    return;
                }
                var bounds = new Rectangle(Point.Empty, background.Size);
                if (parent.BackgroundImageLayout == ImageLayout.Stretch)
                    bounds.Size = parent.ClientSize;
                else if (parent.BackgroundImageLayout == ImageLayout.Zoom)
                {
                    double scale = Math.Min(parent.ClientSize.Width / (double)background.Width,
                        parent.ClientSize.Height / (double)background.Height);
                    bounds.Size = new Size((int)Math.Round(background.Width * scale),
                        (int)Math.Round(background.Height * scale));
                }
                if (parent.BackgroundImageLayout == ImageLayout.Center || parent.BackgroundImageLayout == ImageLayout.Zoom)
                    bounds.Location = new Point((parent.ClientSize.Width - bounds.Width) / 2,
                        (parent.ClientSize.Height - bounds.Height) / 2);
                bounds.Offset(-origin.X, -origin.Y);
                graphics.DrawImage(background, bounds);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                PaintLogo(e.Graphics);
            }

            private static Bitmap CreateInkSupport(Bitmap image)
            {
                var support = new Bitmap(image.Width, image.Height);
                for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                {
                    var pixel = image.GetPixel(x, y);
                    // A display-only underlay follows the supplied neutral dark ink.
                    // Blue artwork and every original foreground pixel stay untouched.
                    if (pixel.R <= 110 && pixel.G <= 110 && pixel.B <= 110)
                        support.SetPixel(x, y, Color.FromArgb((pixel.A * 217 + 127) / 255, 190, 190, 190));
                }
                return support;
            }

            private bool NeedsInkSupport()
            {
                if (Width < 1 || Height < 1) return false;
                // BackColor alone can be light while the toolbar's tiled image is dark.
                // Sample the backdrop that is actually composited under the black text.
                using (var sample = new Bitmap(1, 1))
                using (var graphics = Graphics.FromImage(sample))
                {
                    graphics.TranslateTransform(-Width * 3 / 4, -Height / 2);
                    PaintToolbarBackground(graphics);
                    var color = sample.GetPixel(0, 0);
                    return (Luminance(color) + 0.05) / (Luminance(Color.FromArgb(42, 42, 42)) + 0.05) < 4.5;
                }
            }

            private static double Luminance(Color color)
            {
                return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
            }

            private static double Linear(byte value)
            {
                double channel = value / 255.0;
                return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
            }

            private void PaintLogo(Graphics graphics)
            {
                bool dark = NeedsInkSupport();
                var selected = SelectArtwork(dark);
                int maxHeight = ArtworkHeightForToolbar(Height);
                var artwork = originalArtworkBounds.IsEmpty
                    ? new Rectangle(Point.Empty, selected.Size) : originalArtworkBounds;
                double ratio = Math.Min(Width / (double)artwork.Width, maxHeight / (double)artwork.Height);
                var imageBounds = new Rectangle(0, 0, Math.Max(1, (int)Math.Round(artwork.Width * ratio)),
                    Math.Max(1, (int)Math.Round(artwork.Height * ratio)));
                int areaHeight = separateLinks ? left.Top : Height;
                imageBounds.Offset((Width - imageBounds.Width) / 2, (areaHeight - imageBounds.Height) / 2);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (!dark && ReferenceEquals(brand, TopBarBrand.Mfe) && ReferenceEquals(selected, bundledLightAsset))
                {
                    // The original 79 x 40 PNG has a white caption in its lower half.
                    // Back only that band so the darker mark above stays against the light toolbar.
                    int captionTop = imageBounds.Top + imageBounds.Height / 2;
                    using (var backing = new SolidBrush(Color.FromArgb(48, 48, 48)))
                        graphics.FillRectangle(backing, imageBounds.Left, captionTop,
                            imageBounds.Width, imageBounds.Bottom - captionTop);
                }
                if (dark && ReferenceEquals(selected, source))
                {
                    const int radius = 1;
                    for (int y = -radius; y <= radius; y++)
                    for (int x = -radius; x <= radius; x++)
                    {
                        if ((x == 0 && y == 0) || x * x + y * y > radius * radius + radius) continue;
                        var offset = imageBounds;
                        offset.Offset(x, y);
                        graphics.DrawImage(inkSupport, offset);
                    }
                }
                // The exact original RGBA image is always the final foreground layer.
                if (originalArtworkBounds.IsEmpty)
                    graphics.DrawImage(selected, imageBounds);
                else
                    graphics.DrawImage(selected, imageBounds, artwork, GraphicsUnit.Pixel);
            }

            public void PaintLinkSurface(Graphics graphics, Button link)
            {
                var state = graphics.Save();
                graphics.TranslateTransform(-link.Left, -link.Top);
                PaintToolbarBackground(graphics);
                if (!separateLinks)
                    PaintLogo(graphics);
                graphics.Restore(state);
                if (separateLinks)
                    TextRenderer.DrawText(graphics, link == left ? "PX4" : "GitHub", Font,
                        link.ClientRectangle, NeedsInkSupport() ? Color.White : Color.Black,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }

            private void DisposeAssets()
            {
                lightAsset?.Dispose();
                darkAsset?.Dispose();
                neutralAsset?.Dispose();
                bundledLightAsset?.Dispose();
                bundledDarkAsset?.Dispose();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    DisposeAssets();
                    toolTip.Dispose();
                    inkSupport.Dispose();
                    source.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        private sealed class BrandLinkButton : Button
        {
            public BrandLinkButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                // The entire surface is painted in OnPaint. ButtonBase is Opaque, so
                // normal WM_PAINT skips this method even when WM_PRINT calls it.
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                // Replace every pixel, including transparent PNG pixels, with the
                // toolbar backdrop plus artwork. Child HWNDs clip the parent's paint;
                // relying on the parent or OnPaintBackground leaves old page pixels.
                ((BrandLogoControl)Parent).PaintLinkSurface(e.Graphics, this);
                if (Focused && ShowFocusCues)
                {
                    // Keep the keyboard cue in the empty bottom padding. A frame
                    // around either hit region draws a vertical line through the
                    // continuous artwork at its midpoint, even after mouse clicks.
                    var cue = new Rectangle(6, Height - (Top > 0 ? 3 : 5), Math.Max(1, Width - 12), 3);
                    ControlPaint.DrawFocusRectangle(e.Graphics, cue);
                }
            }

            protected override bool ProcessDialogKey(Keys keyData)
            {
                if (keyData == Keys.Enter)
                {
                    PerformClick();
                    return true;
                }
                if (keyData == Keys.Left || keyData == Keys.Right)
                    return Parent.SelectNextControl(this, keyData == Keys.Right, true, false, true);
                if (keyData == Keys.Tab && TabIndex == 0)
                    return Parent.SelectNextControl(this, true, true, false, false);
                if (keyData == (Keys.Shift | Keys.Tab) && TabIndex == 1)
                    return Parent.SelectNextControl(this, false, true, false, false);
                return base.ProcessDialogKey(keyData);
            }
        }
    }
}
#endif
