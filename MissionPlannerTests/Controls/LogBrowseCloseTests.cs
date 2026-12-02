using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.Log;
using MissionPlanner.Utilities;
using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MissionPlannerTests.Controls
{
    [TestClass]
    public class LogBrowseCloseTests
    {
        private sealed class GridProbe : LogBrowse
        {
            // The normal loader owns progress dialogs on MainV2. Supply a real
            // buffer directly so this test isolates the browser's WinForms lifetime.
            protected override void OnLoad(EventArgs e) { }
        }

        private static FieldInfo BrowserField(string name)
            => typeof(LogBrowse).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        [TestMethod]
        public void ClosingVisibleVirtualTableReleasesFileAndDoesNotRunQueuedPlotUpdate()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT)
                Assert.Inconclusive("Uses the Windows DataGridView virtual-table path");

            string directory = Path.Combine(Path.GetTempPath(), "TP-log-close-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "dataflash-close.log");
            using (var output = new StreamWriter(file, false, Encoding.ASCII))
            {
                output.WriteLine("FMT, 128, 89, FMT, BBnNZ, Type,Length,Name,Format,Columns");
                output.WriteLine("FMT, 25, 15, ATT, Qf, TimeUS,Roll");
                for (int row = 1; row <= 810; row++)
                    output.WriteLine("ATT, " + (row * 100000) + ", 1.25");
            }

            Exception failure = null;
            var sta = new Thread(() =>
            {
                DFLogBuffer buffer = null;
                try
                {
                    using (var owner = new Form())
                    using (var browser = new GridProbe())
                    {
                        buffer = new DFLogBuffer(file);
                        Assert.IsTrue(buffer.Count >= 810);
                        BrowserField("logdata").SetValue(browser, buffer);
                        BrowserField("dflog").SetValue(browser, buffer.dflog);
                        BrowserField("colcount").SetValue(browser, 6);
                        ((SplitContainer)BrowserField("splitContainerButGrid").GetValue(browser)).Panel2Collapsed = true;
                        ((SplitContainer)BrowserField("splitContainerZgMap").GetValue(browser)).Panel2Collapsed = true;
                        var showTable = (CheckBox)BrowserField("chk_datagrid").GetValue(browser);
                        var table = (DataGridView)BrowserField("dataGridView1").GetValue(browser);
                        browser.WindowState = FormWindowState.Maximized;
                        owner.Show();
                        browser.Show(owner);
                        showTable.Checked = true;
                        Application.DoEvents();

                        Assert.IsTrue(table.Visible && table.VirtualMode);
                        Assert.AreEqual(buffer.Count, table.RowCount);
                        Assert.AreEqual("ATT", table[2, table.RowCount - 1].Value?.ToString());

                        FormClosingEventHandler cancel = (sender, e) => e.Cancel = true;
                        browser.FormClosing += cancel;
                        browser.Close();
                        browser.FormClosing -= cancel;
                        Assert.IsFalse(browser.IsDisposed, "Cancel must keep the browser usable");
                        Assert.AreEqual("ATT", table[2, table.RowCount - 1].Value?.ToString());

                        bool plotted = false;
                        Exception postError = null;
                        var post = typeof(LogBrowse).GetMethod("PostLogWindowUpdate",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        browser.FormClosing += (sender, e) =>
                        {
                            // Post from a worker while the UI is still dispatching
                            // the close event; the pending plot must not run later.
                            var worker = new Thread(() =>
                            {
                                try { post.Invoke(browser, new object[] { (Action)(() => plotted = true) }); }
                                catch (Exception ex) { postError = ex; }
                            }) { IsBackground = true };
                            worker.Start();
                            Assert.IsTrue(worker.Join(TimeSpan.FromSeconds(2)), "Background plot blocked on the closing window");
                            Assert.IsNull(postError);
                        };

                        browser.Close();
                        bool ownerResponded = false;
                        owner.BeginInvoke((Action)(() => ownerResponded = true));
                        Application.DoEvents();
                        Assert.IsTrue(browser.IsDisposed && ownerResponded);
                        Assert.IsFalse(plotted, "A queued plot touched the closed browser");
                        using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                        buffer = null;
                    }
                }
                catch (Exception ex) { failure = ex; }
                finally { buffer?.Clear(); }
            }) { IsBackground = true };
            sta.SetApartmentState(ApartmentState.STA);
            sta.Start();
            Assert.IsTrue(sta.Join(TimeSpan.FromSeconds(12)), "The log window did not close or blocked its UI thread");
            try
            {
                if (failure != null)
                    throw new InvalidOperationException("Log browser lifetime probe failed", failure);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }
    }
}
