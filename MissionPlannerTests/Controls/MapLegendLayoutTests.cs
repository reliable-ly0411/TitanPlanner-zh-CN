using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Controls;

namespace MissionPlannerTests.Controls
{
    [TestClass]
    public class MapLegendLayoutTests
    {
        [TestMethod]
        public void MapSettingsKeepLegendLabelsAndSelectionInSeparateRows()
        {
            var prior = CultureInfo.CurrentUICulture;
            try
            {
                var add = typeof(Map2DSettingsDialog).GetMethod("AddLegendLine",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(add);
                var titles = new[] { "Current Heading", "Direction to WP", "Target Heading", "Ground Track", "Turn Radius" };
                var translations = new[] { "当前航向", "航点方位", "目标航向", "地面航迹", "转弯半径" };
                var colors = new[] { Color.Red, Color.Orange, Color.Green, Color.Black, Color.HotPink };
                foreach (var locale in new[] { "zh-CN", "zh-Hans", "en-US", "zh-TW" })
                using (var column = new TableLayoutPanel { ColumnCount = 2, AutoSize = true })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                    for (int i = 0; i < titles.Length; i++)
                    {
                        bool shown = (i % 2) == 0;
                        var box = (CheckBox)add.Invoke(null, new object[] { column, titles[i], colors[i], shown });
                        Assert.AreEqual(locale == "zh-CN" ? translations[i] : titles[i], box.Text);
                        Assert.AreEqual(shown, box.Checked);
                        Assert.IsTrue(box.AutoSize);
                        Assert.AreSame(column, box.Parent.Parent);
                        Assert.AreEqual(i, column.GetRow(box.Parent));
                        Assert.AreEqual(2, column.GetColumnSpan(box.Parent));
                    }
                    Assert.AreEqual(titles.Length, column.RowCount);
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = prior;
            }
        }
    }
}
