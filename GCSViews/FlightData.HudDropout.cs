#if !LIB
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MissionPlanner.Controls;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews
{
    public partial class FlightData
    {
        private void OpenDesktopHudDropout()
        {
            var parent = hud1.Parent;
            if (parent == null || parent.IsDisposed)
                return;

            var originalBounds = hud1.Bounds;
            var originalDock = hud1.Dock;
            var originalAnchor = hud1.Anchor;
            int originalIndex = parent.Controls.GetChildIndex(hud1);
            bool fromLeft = parent == SubMainLeft.Panel1;
            bool wasCollapsed = SubMainLeft.Panel1Collapsed;
            var window = new HudDropoutWindow(hud1)
            {
                Text = UiText.Translate("HUD Dropout"),
                ClientSize = originalBounds.Size
            };

            void RestoreHud()
            {
                huddropout = false;
                if (IsDisposed || Disposing || parent.IsDisposed || parent.Disposing)
                    return;

                parent.SuspendLayout();
                try
                {
                    window.Controls.Remove(hud1);
                    if (fromLeft)
                        SubMainLeft.Panel1Collapsed = wasCollapsed;
                    hud1.Bounds = originalBounds;
                    parent.Controls.Add(hud1);
                    parent.Controls.SetChildIndex(hud1, originalIndex);
                    hud1.Anchor = originalAnchor;
                    hud1.Dock = originalDock;
                }
                finally
                {
                    parent.ResumeLayout(true);
                }

                if (parent == MainH.Panel2)
                    CenterHudInPanel(MainH.Panel2);
                else if (fromLeft && !wasCollapsed && !hud1.Freeform)
                    QueueCompactHudBounds();
                hud1.doResize();
            }

            window.FormClosed += (sender, args) =>
            {
                try { window.SaveStartupLocation(); }
                finally { RestoreHud(); }
            };

            huddropout = true;
            try
            {
                hud1.Dock = DockStyle.None;
                hud1.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                window.Controls.Add(hud1);
                if (fromLeft)
                {
                    SubMainLeft.Panel1Collapsed = true;
                    RestoreCompactHudPadding();
                }

                window.RestoreStartupLocation();
                window.Show();
            }
            catch
            {
                RestoreHud();
                window.Dispose();
                throw;
            }
        }

        private sealed class HudDropoutWindow : Form
        {
            private const int WmSizing = 0x0214;
            private const int SizeBottomRight = 8;
            private readonly HUD hud;

            [StructLayout(LayoutKind.Sequential)]
            private struct SizingRect
            {
                public int Left, Top, Right, Bottom;
            }

            internal HudDropoutWindow(HUD hud)
            {
                this.hud = hud;
                FormBorderStyle = FormBorderStyle.Sizable;
                BackColor = Color.Black;
                MinimumSize = SizeFromClientSize(new Size(160, 90));
            }

            private int RatioWidth => hud.SixteenXNine ? 16 : 4;
            private int RatioHeight => hud.SixteenXNine ? 9 : 3;

            protected override void OnShown(EventArgs e)
            {
                base.OnShown(e);
                FitHudToClient();
            }

            protected override void OnClientSizeChanged(EventArgs e)
            {
                base.OnClientSizeChanged(e);
                FitHudToClient();
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                e.Graphics.Clear(Color.Black);
            }

            internal void FitHudToClient()
            {
                if (hud == null || hud.Parent != this || WindowState == FormWindowState.Minimized)
                    return;

                if (hud.Freeform)
                {
                    if (ClientSize.Width > 0 && ClientSize.Height > 0)
                        hud.Bounds = FreeformHudBounds(ClientSize);
                    return;
                }

                int units = Math.Min(ClientSize.Width / RatioWidth, ClientSize.Height / RatioHeight);
                if (units == 0)
                    return;

                int width = units * RatioWidth;
                int height = units * RatioHeight;
                var bounds = new Rectangle((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2,
                    width, height);
                if (hud.Bounds == bounds)
                    return;

                hud.Bounds = bounds;
                hud.Invalidate();
            }

            protected override void WndProc(ref Message message)
            {
                // Only the bottom-right grip locks the outer shape. Side drags are native
                // and unconstrained; the HUD fits the changed client rectangle independently.
                if (message.Msg == WmSizing && message.WParam.ToInt32() == SizeBottomRight &&
                    message.LParam != IntPtr.Zero && hud != null && !hud.Freeform && WindowState == FormWindowState.Normal)
                {
                    var rect = Marshal.PtrToStructure<SizingRect>(message.LParam);
                    int chromeWidth = Width - ClientSize.Width;
                    int chromeHeight = Height - ClientSize.Height;
                    int proposedWidth = Math.Max(1, rect.Right - rect.Left - chromeWidth);
                    int proposedHeight = Math.Max(1, rect.Bottom - rect.Top - chromeHeight);
                    int width = RatioWidth, height = RatioHeight;
                    int minUnits = Math.Max(1, Math.Max(
                        (int)Math.Ceiling((MinimumSize.Width - chromeWidth) / (double)width),
                        (int)Math.Ceiling((MinimumSize.Height - chromeHeight) / (double)height)));
                    // Choose the point on the aspect line closest to the proposed corner.
                    int units = Math.Max(minUnits, (int)Math.Round(
                        (proposedWidth * (double)width + proposedHeight * (double)height) /
                        (width * width + height * height)));
                    rect.Right = rect.Left + units * width + chromeWidth;
                    rect.Bottom = rect.Top + units * height + chromeHeight;
                    Marshal.StructureToPtr(rect, message.LParam, false);
                    message.Result = new IntPtr(1);
                    return;
                }

                base.WndProc(ref message);
            }
        }
    }
}
#endif
