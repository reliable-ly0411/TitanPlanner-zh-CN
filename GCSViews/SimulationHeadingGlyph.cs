#if !LIB
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MissionPlanner.GCSViews
{
    internal static class SimulationHeadingGlyph
    {
        internal static void Draw(Graphics graphics, Rectangle viewport, Rectangle icon,
            string displayedHeading, float mapBearing)
        {
            float scale = graphics.DpiX / 96f;
            var points = Outline(viewport, icon, displayedHeading, mapBearing, scale);
            if (points.Length == 0)
                return;

            var state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var edge = new Pen(Color.FromArgb(22, 32, 43), 2 * scale) { LineJoin = LineJoin.Round })
                {
                    graphics.FillPolygon(Brushes.White, points);
                    graphics.DrawPolygon(edge, points);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        internal static PointF[] Outline(Rectangle viewport, Rectangle icon, string displayedHeading,
            float mapBearing, float scale)
        {
            if (icon.Width <= 0 || icon.Height <= 0 || !viewport.IntersectsWith(icon) ||
                !int.TryParse(displayedHeading, out int degrees) || degrees < 0 || degrees > 360)
                return Array.Empty<PointF>();

            // The pin is already in client pixels. Reserve a second pin width for its right-hand shadow.
            float margin = 13 * scale;
            float cx = icon.Left - 18 * scale;
            if (cx - margin < viewport.Left)
                cx = icon.Right + icon.Width + 18 * scale;
            if (cx + margin > viewport.Right || viewport.Height < 2 * margin)
                return Array.Empty<PointF>();

            float cy = Math.Max(viewport.Top + margin,
                Math.Min(viewport.Bottom - margin, icon.Top + icon.Height / 2f));

            // Screen Y increases downwards. The marker layer is drawn after the map rotation is reset.
            double angle = ((degrees - mapBearing) % 360) * Math.PI / 180;
            float sin = (float)Math.Sin(angle);
            float cos = (float)Math.Cos(angle);
            var points = new[]
            {
                new PointF(0, -11), new PointF(8, -1), new PointF(3, -1),
                new PointF(3, 10), new PointF(-3, 10), new PointF(-3, -1), new PointF(-8, -1)
            };
            for (int i = 0; i < points.Length; i++)
            {
                float x = points[i].X, y = points[i].Y;
                points[i] = new PointF(cx + scale * (x * cos - y * sin), cy + scale * (x * sin + y * cos));
            }
            return points;
        }
    }
}
#endif
