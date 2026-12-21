using System;
using System.Drawing;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.Controls
{
    internal static class ComboBoxCaptions
    {
        internal static void LocalizePortList(ComboBox combo)
        {
            if (System.Globalization.CultureInfo.CurrentUICulture.Name == "zh-CN")
                Attach(combo, PortCaption);
        }

        private static string PortCaption(string value)
        {
            switch (value)
            {
                case "TCP Host - 14551":
                case "UDP Host - 14551":
                case "UDP Host":
                case "TCP Client":
                case "UDP Client":
                    return UiText.Translate(value);
                default:
                    return value;
            }
        }

        // Paint bilingual labels without changing Text/SelectedValue used by event handlers.
        internal static void Attach(ComboBox combo, Func<string, string> caption, int padding = 6)
        {
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = Math.Max(combo.ItemHeight, combo.Font.Height + padding);
            combo.DrawItem += (sender, e) =>
            {
                e.DrawBackground();
                if (e.Index >= 0 && e.Index < combo.Items.Count)
                {
                    var raw = combo.GetItemText(combo.Items[e.Index]);
                    var label = caption(raw);
                    TextRenderer.DrawText(e.Graphics, label, combo.Font, e.Bounds, e.ForeColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                e.DrawFocusRectangle();
            };
            combo.DropDown += (sender, e) =>
            {
                var width = combo.Width;
                foreach (var item in combo.Items)
                {
                    var raw = combo.GetItemText(item);
                    var label = caption(raw);
                    width = Math.Max(width, TextRenderer.MeasureText(label, combo.Font).Width + 30);
                }
                combo.DropDownWidth = Math.Min(width, Screen.FromControl(combo).WorkingArea.Width);
            };
        }
    }
}
