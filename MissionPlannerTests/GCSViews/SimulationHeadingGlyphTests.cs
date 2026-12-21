using System;
using System.Drawing;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.GCSViews;

namespace MissionPlannerTests.GCSViews
{
    [TestClass]
    public class SimulationHeadingGlyphTests
    {
        private static readonly Rectangle Viewport = new Rectangle(0, 0, 240, 120);
        private static readonly Rectangle Pin = new Rectangle(80, 44, 32, 32);

        // Exercise the internal drawing helper without constructing the page or a map.
        private static readonly MethodInfo Outline = typeof(SITL).Assembly
            .GetType("MissionPlanner.GCSViews.SimulationHeadingGlyph", true)
            .GetMethod("Outline", BindingFlags.Static | BindingFlags.NonPublic);

        private static PointF[] Points(Rectangle pin, string text, float bearing = 0, float scale = 1)
        {
            return (PointF[])Outline.Invoke(null, new object[] { Viewport, pin, text, bearing, scale });
        }

        [TestMethod]
        public void DisplayedDegreesRotateClockwiseRelativeToMap()
        {
            foreach (float scale in new[] { 1f, 1.25f })
            foreach (float bearing in new[] { 0f, 90f, 359.5f })
            for (int degrees = 0; degrees <= 360; degrees++)
            {
                var points = Points(Pin, degrees.ToString(), bearing, scale);
                var tip = points[0];
                double dx = tip.X - (points[3].X + points[4].X) / 2;
                double dy = tip.Y - (points[3].Y + points[4].Y) / 2;
                double actual = Math.Atan2(dx, -dy) * 180 / Math.PI;
                Assert.AreEqual(0d, Math.IEEERemainder(actual - degrees + bearing, 360), 0.001);
                foreach (var p in points)
                    Assert.IsTrue(p.X + scale < Pin.Left);
            }
            CollectionAssert.AreEqual(Points(Pin, "0"), Points(Pin, "360"));
        }

        [TestMethod]
        public void EdgePlacementClearsPinAndShadow()
        {
            foreach (int y in new[] { -8, 100 })
            {
                var pin = new Rectangle(0, y, 32, 32);
                var points = Points(pin, "45", 0, 1.25f);
                Assert.AreEqual(7, points.Length);
                foreach (var p in points)
                {
                    Assert.IsTrue(p.X > pin.Left + 59);
                    Assert.IsTrue(p.Y > 1.25f && p.Y < Viewport.Bottom - 1.25f);
                }
            }
        }

        [TestMethod]
        public void UnavailableTextOrPinDoesNotLeaveAnArrow()
        {
            foreach (var text in new[] { "", "-", "-1", "361", "abc" })
                Assert.AreEqual(0, Points(Pin, text).Length);
            Assert.AreEqual(0, Points(Rectangle.Empty, "90").Length);
            Assert.AreEqual(0, Points(new Rectangle(240, 44, 32, 32), "90").Length);
        }
    }
}
