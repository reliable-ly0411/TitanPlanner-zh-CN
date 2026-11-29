#if !LIB
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    /// <summary>Windows touch input for explicitly selected inert backgrounds in one scroll viewport.</summary>
    internal sealed class SidebarTouchScroll
    {
        private const int PointerUpdate = 0x0245, PointerDown = 0x0246, PointerUp = 0x0247,
            PointerCaptureChanged = 0x024C;
        private const int Primary = 0x2000, InContact = 0x0004, Canceled = 0x8000;
        private const uint Touch = 2;

        private readonly ScrollableControl viewport;
        private readonly PanGesture pan = new PanGesture();
        private readonly bool horizontal;
        private SurfaceWindow owningSurface;
        private uint pointer;

        private SidebarTouchScroll(ScrollableControl viewport, bool horizontal)
        {
            this.viewport = viewport;
            this.horizontal = horizontal;
            // A tab switch stops this gesture. Keep owning its input sequence until up/capture loss,
            // so a drag cannot turn into a promoted mouse click after the switch.
            viewport.VisibleChanged += (sender, args) => { if (!viewport.Visible) pan.Cancel(); };
        }

        public static SidebarTouchScroll Attach(ScrollableControl viewport, params Control[] safeBackgrounds) =>
            Attach(viewport, false, safeBackgrounds);

        public static void AttachBothAxes(ScrollableControl viewport, params Control[] safeBackgrounds) =>
            Attach(viewport, true, safeBackgrounds);

        private static SidebarTouchScroll Attach(ScrollableControl viewport, bool horizontal, Control[] safeBackgrounds)
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                return null;
            var controller = new SidebarTouchScroll(viewport, horizontal);
            foreach (var background in safeBackgrounds)
                controller.AddBackground(background);
            return controller;
        }

        public void AddBackground(Control background) => new SurfaceWindow(this, background);

        private bool HandlePointer(SurfaceWindow source, int message, IntPtr wParam, IntPtr lParam)
        {
            int flags = (int)(wParam.ToInt64() >> 16);
            uint id = (uint)(wParam.ToInt64() & 0xffff);
            long coords = lParam.ToInt64();
            var point = new Point(unchecked((short)coords), unchecked((short)(coords >> 16)));

            if (message == PointerDown)
            {
                if (owningSurface != null)
                {
                    if (pointer == id && source == owningSurface) return true;
                    if (IsTouch(id)) pan.Cancel();
                    return false;
                }

                if ((flags & (Primary | InContact)) != (Primary | InContact)
                    || !CanScroll(viewport, horizontal)
                    || !source.IsEmptyClientPoint(point)
                    || WindowFromPoint(new NativePoint { X = point.X, Y = point.Y }) != source.Handle
                    || !IsTouch(id))
                    return false;

                owningSurface = source;
                pointer = id;
                pan.Begin(point, Math.Max(6, SystemInformation.DragSize.Height),
                    horizontal && HasOverflow(viewport.HorizontalScroll));
                return true;
            }

            if (source != owningSurface || id != pointer) return false;
            if (message == PointerUp || message == PointerCaptureChanged)
            {
                End(source);
                return true;
            }

            if ((flags & (InContact | Canceled)) != InContact || !CanScroll(viewport, horizontal))
                pan.Cancel();
            Point delta = pan.Update(point);
            if (!delta.IsEmpty) ScrollViewport(viewport, delta);
            return true;
        }

        private void End(SurfaceWindow source)
        {
            if (owningSurface != source) return;
            owningSurface = null;
            pan.Cancel();
        }

        internal static bool CanScroll(ScrollableControl viewport, bool horizontal = false) =>
            viewport.Visible && viewport.Enabled && viewport.AutoScroll &&
            (HasOverflow(viewport.VerticalScroll) || horizontal && HasOverflow(viewport.HorizontalScroll));

        private static bool HasOverflow(ScrollProperties bar) =>
            bar.Visible && bar.Maximum >= bar.LargeChange;

        internal static void ScrollViewport(ScrollableControl viewport, Point delta)
        {
            if (!CanScroll(viewport, delta.X != 0)) return;
            Point before = viewport.AutoScrollPosition;
            var after = new Point(
                ScrollOffset(viewport.HorizontalScroll, -before.X, delta.X),
                ScrollOffset(viewport.VerticalScroll, -before.Y, delta.Y));
            if (after.X != -before.X || after.Y != -before.Y)
                viewport.AutoScrollPosition = after;
        }

        private static int ScrollOffset(ScrollProperties bar, int current, int delta)
        {
            if (delta == 0 || !HasOverflow(bar)) return current;
            return Math.Max(0, Math.Min(bar.Maximum - bar.LargeChange + 1, current + delta));
        }

        internal static bool IsEmptyClientPoint(Control surface, Point client)
        {
            // Include disabled children when testing the background; they are not safe targets either.
            return surface.ClientRectangle.Contains(client) &&
                   surface.GetChildAtPoint(client, GetChildAtPointSkip.Invisible) == null;
        }

        internal sealed class PanGesture
        {
            private Point previous;
            private int threshold;
            private bool active, allowHorizontal;
            private bool? horizontal;

            public void Begin(Point point, int dragThreshold, bool allowHorizontal = false)
            {
                previous = point;
                threshold = Math.Max(1, dragThreshold);
                this.allowHorizontal = allowHorizontal;
                active = true;
                horizontal = null;
            }

            public Point Update(Point point)
            {
                if (!active) return Point.Empty;

                int dx = previous.X - point.X;
                int dy = previous.Y - point.Y;
                if (!horizontal.HasValue)
                {
                    int x = Math.Abs(dx);
                    int y = Math.Abs(dy);
                    if (Math.Max(x, y) < threshold) return Point.Empty;
                    horizontal = x >= y;
                    if (horizontal.Value && !allowHorizontal)
                    {
                        Cancel();
                        return Point.Empty;
                    }
                }

                previous = point;
                return horizontal.Value ? new Point(dx, 0) : new Point(0, dy);
            }

            public void Cancel() => active = false;
        }

        private sealed class SurfaceWindow : NativeWindow
        {
            private readonly SidebarTouchScroll owner;
            private readonly Control surface;

            public SurfaceWindow(SidebarTouchScroll owner, Control surface)
            {
                this.owner = owner;
                this.surface = surface;
                surface.HandleCreated += Attach;
                surface.HandleDestroyed += Detach;
                surface.Disposed += Dispose;
                if (surface.IsHandleCreated) Attach(null, EventArgs.Empty);
            }

            private void Attach(object sender, EventArgs args) => AssignHandle(surface.Handle);

            private void Detach(object sender, EventArgs args)
            {
                owner.End(this);
                if (Handle != IntPtr.Zero) ReleaseHandle();
            }

            private void Dispose(object sender, EventArgs args)
            {
                Detach(sender, args);
                surface.HandleCreated -= Attach;
                surface.HandleDestroyed -= Detach;
                surface.Disposed -= Dispose;
            }

            public bool IsEmptyClientPoint(Point screen) =>
                SidebarTouchScroll.IsEmptyClientPoint(surface, surface.PointToClient(screen));

            protected override void WndProc(ref Message message)
            {
                int id = message.Msg;
                if ((id == PointerDown || id == PointerUpdate || id == PointerUp || id == PointerCaptureChanged)
                    && owner.HandlePointer(this, id, message.WParam, message.LParam))
                {
                    // A touch starting on a safe, empty background has no click action. Consume its
                    // full sequence so default promotion cannot click a control under the release.
                    message.Result = IntPtr.Zero;
                    return;
                }
                base.WndProc(ref message);
            }
        }

        private static bool IsTouch(uint id)
        {
            try { return GetPointerType(id, out uint type) && type == Touch; }
            catch (EntryPointNotFoundException) { return false; } // Windows versions before pointer messages
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint { public int X, Y; }

        [DllImport("user32.dll")]
        private static extern bool GetPointerType(uint pointerId, out uint pointerType);

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(NativePoint point);
    }
}
#endif
