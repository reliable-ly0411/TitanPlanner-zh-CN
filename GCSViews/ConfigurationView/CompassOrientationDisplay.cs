using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    // Only the three legacy orientation lists. Leave their bilingual data and search text intact.
    internal sealed class CompassOrientationDisplay
    {
        private readonly ComboBox combo;
        private readonly Control external;
        private readonly Button info = new Button { Text = "?", TabStop = false, CausesValidation = false };
        private readonly ToolTip tip = new ToolTip();
        private string shown;

        internal static void Attach(ComboBox combo, Control external)
        {
            if (CultureInfo.CurrentUICulture.Name == "zh-CN")
                new CompassOrientationDisplay(combo, external);
        }

        private CompassOrientationDisplay(ComboBox combo, Control external)
        {
            this.combo = combo;
            this.external = external;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = combo.Font.Height + 2;
            combo.DrawItem += Draw;
            combo.FontChanged += (s, e) =>
            {
                combo.ItemHeight = combo.Font.Height + 2;
                Refresh(s, e);
            };
            combo.SelectedIndexChanged += Refresh;
            combo.SizeChanged += Refresh;
            combo.LocationChanged += Refresh;
            combo.VisibleChanged += Refresh;
            external.SizeChanged += Refresh;
            external.LocationChanged += Refresh;
            combo.MouseEnter += ShowCurrent;
            combo.GotFocus += ShowCurrent;
            combo.MouseLeave += (s, e) => { if (!combo.DroppedDown) Hide(); };
            combo.LostFocus += (s, e) => Hide();
            combo.DropDown += (s, e) => Hide();
            combo.DropDownClosed += (s, e) => { Hide(); ShowCurrent(s, e); };
            combo.Disposed += (s, e) => tip.Dispose();

            info.Name = combo.Name + "Info";
            info.Click += (s, e) => { Hide(); ShowCurrent(s, e); };
            combo.Parent.Controls.Add(info);
            Refresh(null, EventArgs.Empty);
        }

        // Recognize only reviewed ID + exact raw name pairs, including when metadata changes.
        internal static string Primary(KeyValuePair<int, string> item, int width, Font font)
        {
            var full = item.Value;
            if (CultureInfo.CurrentUICulture.Name != "zh-CN" || string.IsNullOrEmpty(full) ||
                TextRenderer.MeasureText(full, font).Width <= width)
                return full;

            int start = full.LastIndexOf('（');
            if (start <= 0 || !full.EndsWith("）", StringComparison.Ordinal) || start + 2 >= full.Length)
                return full;

            var raw = full.Substring(start + 1, full.Length - start - 2);
            var key = "Compass orientation " + item.Key.ToString(CultureInfo.InvariantCulture) + ": " + raw;
            var caption = UiText.Translate(key);
            return caption != key && caption == full.Substring(0, start) ? raw : full;
        }

        private bool Compact(int index)
        {
            if (index < 0 || index >= combo.Items.Count)
                return false;
            var item = (KeyValuePair<int, string>)combo.Items[index];
            int width = combo.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6;
            return Primary(item, width, combo.Font) != item.Value;
        }

        private void Refresh(object sender, EventArgs e)
        {
            // Use the gap to the right of the external checkbox, above the closed field.
            int side = Math.Min(combo.Right - external.Right - 2, combo.Top - external.Top);
            info.Visible = combo.Visible && side > 0 && Compact(combo.SelectedIndex);
            if (info.Visible)
            {
                info.AccessibleName = combo.Parent.Text + " " + combo.GetItemText(combo.SelectedItem);
                info.SetBounds(combo.Right - side, combo.Top - side - 2, side, side);
            }
            if (!combo.DroppedDown)
            {
                Hide();
                if (combo.Focused)
                    ShowCurrent(sender, e);
            }
        }

        private void Draw(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index >= 0 && e.Index < combo.Items.Count)
            {
                var item = (KeyValuePair<int, string>)combo.Items[e.Index];
                string text = Primary(item, e.Bounds.Width, combo.Font);
                TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, e.ForeColor,
                    TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.EndEllipsis);
                // The native popup highlight may differ from SelectedIndex until committed.
                if (combo.DroppedDown && (e.State & (DrawItemState.ComboBoxEdit | DrawItemState.Selected))
                    == DrawItemState.Selected)
                {
                    if (text != item.Value || Compact(e.Index))
                        Show(item.Value);
                    else
                        Hide();
                }
            }
            e.DrawFocusRectangle();
        }

        private void ShowCurrent(object sender, EventArgs e)
        {
            if (combo.Visible && !combo.DroppedDown && Compact(combo.SelectedIndex))
                Show(combo.GetItemText(combo.SelectedItem));
        }

        private void Show(string text)
        {
            if (shown == text)
                return;
            shown = text;
            tip.Show(text, combo, 0, combo.DroppedDown ? 0 : combo.Height + 2, 10000);
        }

        private void Hide()
        {
            if (shown != null)
                tip.Hide(combo);
            shown = null;
        }
    }
}
