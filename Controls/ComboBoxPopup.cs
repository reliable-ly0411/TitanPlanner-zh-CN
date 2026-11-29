#if !LIB
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MissionPlanner.Controls
{
    internal static class ComboBoxPopup
    {
        internal static void FitInWorkingArea(ComboBox combo, bool preferAbove = false, int bottomMargin = 0)
        {
            var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };
            NativeRect rectangle;
            if (!GetComboBoxInfo(combo.Handle, ref info) || !GetWindowRect(info.List, out rectangle)) return;

            var area = Screen.FromControl(combo).WorkingArea;
            int width = Math.Min(rectangle.Right - rectangle.Left, area.Width);
            int bottom = area.Bottom - bottomMargin;
            int height = Math.Min(rectangle.Bottom - rectangle.Top, bottom - area.Top);
            int x = Math.Max(area.Left, Math.Min(rectangle.Left, area.Right - width));
            int y = Math.Max(area.Top, Math.Min(rectangle.Top, bottom - height));
            if (preferAbove && rectangle.Bottom > bottom)
            {
                int above = combo.RectangleToScreen(combo.ClientRectangle).Top - height;
                if (above >= area.Top)
                    y = above;
            }

            SetWindowPos(info.List, IntPtr.Zero, x, y, width, height, 0x0014); // NOZORDER | NOACTIVATE
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { internal int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            internal int Size;
            internal NativeRect Item, Button;
            internal int ButtonState;
            internal IntPtr Combo, Edit, List;
        }
        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr combo, ref ComboBoxInfo info);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out NativeRect rectangle);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}
#endif
