using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MissionPlanner.Controls.Tests
{
    [TestClass]
    public class MessagesListTests
    {
        static readonly DateTime Start = new DateTime(2026, 10, 19, 12, 0, 0);

        static List<(DateTime time, string message, byte severity)> Messages(int from, int count)
        {
            return Enumerable.Range(from, count).Select(i => (Start.AddMilliseconds(i), "msg " + i, (byte)6)).ToList();
        }

        // MAVLinkInterface keeps the newest 1000 messages, so a full list keeps its count as it changes.
        static void AddCapped(List<(DateTime time, string message, byte severity)> source, int i)
        {
            source.Add((Start.AddMilliseconds(i), "msg " + i, 6));
            while (source.Count > 1000)
                source.RemoveAt(0);
        }

        [TestMethod]
        public void OfflineMessageLookupOnlyAppearsInEnhancedChinese()
        {
            var previous = CultureInfo.CurrentUICulture;
            try
            {
                foreach (var language in new[] { "zh-CN", "zh-Hans", "en-US" })
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
                    using (var list = new MessagesList())
                    {
                        var menu = list.Controls["containerPanel"].ContextMenuStrip;
                        var lookup = menu.Items.Cast<ToolStripItem>().SingleOrDefault(item =>
                            item.Text == "查询离线消息译文…" || item.Text == "Look up offline message translations…");
                        if (language != "zh-CN")
                        {
                            Assert.IsNull(lookup, language);
                            continue;
                        }

                        Assert.IsNotNull(lookup);
                        Assert.AreEqual("查询离线消息译文…", lookup.Text);
                        Assert.IsTrue(menu.ShowItemToolTips);
                        Assert.AreEqual("无法核实固件版本或消息来源时，列表保留英文原文。\r\n" +
                            "离线模板仅供参考，未与当前设备匹配。", lookup.ToolTipText);
                    }
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [TestMethod]
        public void SameSizeAndTailStillDetectMiddleReplacementAndRebuiltText()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                var unchanged = list.Shown;
                list.UpdateMessages(source);
                Assert.AreSame(unchanged, list.Shown);
                list.TopIndex = 30;
                var selection = typeof(MessagesList).GetField("selectedIndex", BindingFlags.Instance | BindingFlags.NonPublic);
                selection.SetValue(list, 50);
                var old = source[50];
                var rebuilt = new string(old.message.ToCharArray());
                source[50] = (old.time, rebuilt, old.severity);
                list.UpdateMessages(source);
                Assert.AreSame(rebuilt, list.Shown[50].message);
                Assert.AreEqual(-1, selection.GetValue(list));
                Assert.AreEqual(30, list.TopIndex);
                source[50] = (old.time.AddTicks(1), rebuilt, 4);
                list.UpdateMessages(source);
                Assert.AreEqual(source[50], list.Shown[50]);
                source[50] = (old.time, "replacement", old.severity);
                list.UpdateMessages(source);
                Assert.AreEqual("replacement", list.Shown[50].message);
                Assert.AreEqual("msg 999", list.Shown.Last().message);
            }
        }

        [TestMethod]
        public void RebuiltDisplayUsesCurrentSourceAndKeepsCopyTextRaw()
        {
            using (var list = new MessagesList())
            {
                const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
                var first = Messages(0, 4);
                var next = new List<(DateTime time, string message, byte severity)>(first);
                var suffix = typeof(MessagesList).GetField("DisplaySuffix", members);
                suffix.SetValue(list, new Func<List<(DateTime, string, byte)>, (DateTime, string, byte), string>(
                    (source, row) => ReferenceEquals(source, first) ? "first source" : "second source"));
                var display = typeof(MessagesList).GetMethod("DisplayTranslation", members);
                list.UpdateMessages(first);
                Assert.AreEqual("first source", display.Invoke(list, new object[] { list.Shown[1] }));
                list.ClearMessages();
                list.UpdateMessages(next);
                Assert.AreEqual(4, list.Shown.Count);
                Assert.AreEqual("second source", display.Invoke(list, new object[] { list.Shown[1] }));
                var raw = (string)typeof(MessagesList).GetMethod("RawCopyText", members)
                    .Invoke(list, new object[] { list.Shown[1] });
                Assert.IsTrue(raw.EndsWith("] msg 1", StringComparison.Ordinal));
                Assert.AreSame(first[1].message, list.Shown[1].message);
            }
        }

        [TestMethod]
        public void IndistinguishableRowsNeverBorrowAnAnnotation()
        {
            using (var list = new MessagesList())
            {
                const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
                var rows = Messages(0, 4);
                var original = rows[0];
                rows[1] = original;
                rows[2] = (original.time, new string(original.message.ToCharArray()), original.severity);
                typeof(MessagesList).GetField("DisplaySuffix", members).SetValue(list,
                    new Func<List<(DateTime, string, byte)>, (DateTime, string, byte), string>((s, r) => "annotation"));
                var display = typeof(MessagesList).GetMethod("DisplayTranslation", members);
                list.UpdateMessages(rows);
                Assert.IsNull(display.Invoke(list, new object[] { list.Shown[0] }));
                Assert.IsNull(display.Invoke(list, new object[] { list.Shown[1] }));
                Assert.AreEqual("annotation", display.Invoke(list, new object[] { list.Shown[2] }));
                rows[1] = (original.time.AddTicks(1), original.message, original.severity);
                list.UpdateMessages(rows);
                Assert.AreEqual("annotation", display.Invoke(list, new object[] { list.Shown[0] }));
            }
        }

        // Issue #23: the view stopped updating once the vehicle's message list reached its 1000-message cap.
        [TestMethod]
        public void KeepsUpdatingOnceTheSourceIsFull()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                Assert.AreEqual("msg 999", list.Shown.Last().message);

                AddCapped(source, 1000);
                list.UpdateMessages(source);

                Assert.AreEqual(1000, list.Shown.Count);
                Assert.AreEqual("msg 1000", list.Shown.Last().message);
                Assert.AreEqual("msg 1", list.Shown.First().message);
            }
        }

        [TestMethod]
        public void ScrolledUpTheSameMessagesStayInView()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);

                list.TopIndex = 100;
                var reading = list.Shown[list.TopIndex].message;

                for (int i = 1000; i < 1005; i++)
                    AddCapped(source, i);
                list.UpdateMessages(source);

                Assert.AreEqual(95, list.TopIndex);
                Assert.AreEqual(reading, list.Shown[list.TopIndex].message);
            }
        }

        [TestMethod]
        public void AtTheBottomItFollowsNewMessages()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                int bottom = list.TopIndex;

                AddCapped(source, 1000);
                list.UpdateMessages(source);

                Assert.AreEqual(bottom, list.TopIndex);
                Assert.AreEqual("msg 1000", list.Shown.Last().message);
            }
        }

        [TestMethod]
        public void NarrowTranslatedRowKeepsItsAnnotationAndFullOriginal()
        {
            using (var list = new MessagesList())
            using (var bitmap = new Bitmap(500, 100))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
                const string original = "GNSS data fusion started\t";
                const string translation = "GNSS 数据融合已开始";
                list.Size = new Size(240, 180);
                var row = (time: Start.AddSeconds(2), message: original, severity: (byte)6);
                var source = Messages(0, 25);
                source.Add(row);
                var suffix = typeof(MessagesList).GetField("DisplaySuffix", members);
                suffix.SetValue(list, new Func<List<(DateTime, string, byte)>, (DateTime, string, byte), string>
                    ((rows, message) => message.Item2 == original ? translation : null));
                list.UpdateMessages(source);

                var layout = typeof(MessagesList).GetMethod("RowDisplayText", members);
                Assert.AreEqual((original.TrimEnd('\t'), translation), layout.Invoke(list, new object[] { row, graphics, 84f }));
                Assert.AreEqual((original.TrimEnd('\t') + "  " + translation, (string)null),
                    layout.Invoke(list, new object[] { row, graphics, 500f }));
                Assert.AreEqual(row, list.Shown.Last());
                var height = typeof(MessagesList).GetField("itemHeight", members);
                Assert.IsTrue((int)height.GetValue(list) > 26);

                list.TopIndex = 4;
                list.Width = 650;
                Assert.AreEqual(26, height.GetValue(list));
                Assert.AreEqual(4, list.TopIndex);
                list.Width = 240;
                Assert.IsTrue((int)height.GetValue(list) > 26);
                Assert.AreEqual(4, list.TopIndex);

                typeof(MessagesList).GetMethod("SetHoverIndex", members).Invoke(list, new object[] { source.Count - 1 });
                var tooltip = (ToolTip)typeof(MessagesList).GetField("messageTooltip", members).GetValue(list);
                var panel = (Control)typeof(MessagesList).GetField("containerPanel", members).GetValue(list);
                Assert.AreEqual(original + Environment.NewLine + translation, tooltip.GetToolTip(panel));

                suffix.SetValue(list, null);
                Assert.AreEqual((original, (string)null), layout.Invoke(list, new object[] { row, graphics, 84f }));
            }
        }

        [TestMethod]
        public void ClearHidesWhatWasShownAndKeepsNewMessages()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 5);
                list.UpdateMessages(source);

                list.ClearMessages();
                Assert.AreEqual(0, list.Shown.Count);

                // Nothing new: still clear.
                list.UpdateMessages(source);
                Assert.AreEqual(0, list.Shown.Count);

                source.AddRange(Messages(5, 2));
                list.UpdateMessages(source);
                CollectionAssert.AreEqual(new[] { "msg 5", "msg 6" }, list.Shown.Select(m => m.message).ToArray());
            }
        }

        [TestMethod]
        public void ClearSurvivesRebuiltTailAndAppendOnTheSameList()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 5);
                list.UpdateMessages(source);
                list.ClearMessages();

                var tail = source.Last();
                source[4] = (tail.time, new string(tail.message.ToCharArray()), tail.severity);
                Assert.AreNotSame(tail.message, source[4].message);
                source.AddRange(Messages(5, 1));
                list.UpdateMessages(source);
                Assert.AreEqual(1, list.Shown.Count, "Cleared rows reappeared after rebuilding the tail");
                Assert.AreSame(source[5].message, list.Shown[0].message);
                Assert.AreEqual(6, source.Count);

                // The same values on a new connection have no clear boundary.
                list.UpdateMessages(Messages(0, 6));
                Assert.AreEqual(6, list.Shown.Count);
            }
        }

        [TestMethod]
        public void ClearKeepsANewEqualRowWhenOriginalMarkerStillExists()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 5);
                list.UpdateMessages(source);
                list.ClearMessages();
                source.AddRange(Messages(4, 1));
                list.UpdateMessages(source);
                Assert.AreEqual(1, list.Shown.Count);
                Assert.AreSame(source[5].message, list.Shown[0].message);
            }
        }

        [TestMethod]
        public void ClearBoundaryExpiresWhenTheOriginalValuesDisappear()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1);
                var marker = source[0];
                list.UpdateMessages(source);
                list.ClearMessages();

                source[0] = (marker.time, marker.message, 4);
                source.Add((marker.time.AddTicks(1), marker.message, marker.severity));
                list.UpdateMessages(source);
                Assert.AreEqual(2, list.Shown.Count);

                source.Add(marker);
                list.UpdateMessages(source);
                Assert.AreEqual(3, list.Shown.Count);
            }
        }

        [TestMethod]
        public void ClearedFullListStaysClearAcrossRebuildAndTrimming()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                list.ClearMessages();
                source[999] = Messages(999, 1).Single();
                list.UpdateMessages(source);
                Assert.AreEqual(0, list.Shown.Count);
                AddCapped(source, 1000);
                list.UpdateMessages(source);
                Assert.AreEqual(1, list.Shown.Count);
                Assert.AreEqual("msg 1000", list.Shown.Single().message);
            }
        }

        [TestMethod]
        public void RebuiltFullListKeepsScrolledRowWhenOldestRowsDropOff()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                list.TopIndex = 100;
                var reading = list.Shown[list.TopIndex];
                source.Clear();
                source.AddRange(Messages(5, 1000));
                list.UpdateMessages(source);
                Assert.AreEqual(95, list.TopIndex);
                Assert.AreEqual(reading, list.Shown[list.TopIndex]);
                Assert.AreNotSame(reading.message, list.Shown[list.TopIndex].message);
            }
        }

        [TestMethod]
        public void AfterClearAFreshListIsShownInFull()
        {
            using (var list = new MessagesList())
            {
                list.UpdateMessages(Messages(0, 5));
                list.ClearMessages();

                // A new connection starts a new list without the message the clear was made at.
                list.UpdateMessages(Messages(100, 3));
                Assert.AreEqual(3, list.Shown.Count);
            }
        }

        [TestMethod]
        public void AfterClearTheCapTrimmingItAwayShowsEverything()
        {
            using (var list = new MessagesList())
            {
                var source = Messages(0, 1000);
                list.UpdateMessages(source);
                list.ClearMessages();

                for (int i = 1000; i < 2000; i++)
                    AddCapped(source, i);
                list.UpdateMessages(source);

                Assert.AreEqual(1000, list.Shown.Count);
                Assert.AreEqual("msg 1000", list.Shown.First().message);
            }
        }
    }
}
