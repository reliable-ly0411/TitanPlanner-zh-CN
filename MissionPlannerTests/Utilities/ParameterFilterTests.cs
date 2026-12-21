using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MissionPlanner.GCSViews.ConfigurationView;
using MissionPlanner.Utilities;

namespace MissionPlannerTests.Utilities
{
    [TestClass]
    public class ParameterFilterTests
    {
        [TestMethod]
        public void Px4DocumentReferencesRequireExactMetadataAndKeepShortNamesSeparate()
        {
            var find = typeof(ParameterMetaDataRepositoryPX4).GetMethod("FindReference",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(find);
            const string row = "<parameter default='1000.0' name='RC1_MIN' type='FLOAT'>" +
                "<short_desc>RC Channel 1 Minimum</short_desc><long_desc>Minimum value for RC channel 1</long_desc>" +
                "<min>800.0</min><max>1500.0</max><unit>us</unit></parameter>";
            string Lookup(string record, string group = "Radio Calibration", string name = "RC1_MIN",
                MAVLink.MAV_PARAM_TYPE type = MAVLink.MAV_PARAM_TYPE.REAL32)
            {
                var source = System.Xml.Linq.XDocument.Parse("<parameters><group name='" + group + "'>" +
                    record + "</group></parameters>");
                return (string)find.Invoke(null, new object[] {source, name, type});
            }
            var text = Lookup(row);
            StringAssert.StartsWith(text, "Minimum value for RC channel 1\n\n");
            StringAssert.Contains(text, "未核实当前固件");
            StringAssert.Contains(text, "遥控通道 1 的最小值");
            Assert.IsNull(Lookup(row + row));
            Assert.IsNull(Lookup(row + row.Replace("RC1_MIN", "rc1_min")));
            Assert.IsNull(Lookup(row, "Other"));
            Assert.IsNull(Lookup(row, name: "rc1_min"));
            Assert.IsNull(Lookup(row, type: MAVLink.MAV_PARAM_TYPE.INT32));
            Assert.IsNull(Lookup(row.Replace("Minimum value", "Maximum value")));
            Assert.IsNull(Lookup(row.Replace(">us<", ">ms<")));
            Assert.IsNull(Lookup(row.Replace("800.0", "800.1")));
            Assert.IsNull(Lookup(row.Replace("</parameter>", "<values><value code='0'>Off</value></values></parameter>")));
            const string shortRow = "<parameter default='0' name='CAL_ACC0_ID' type='INT32'>" +
                "<short_desc>ID of the Accelerometer that the calibration is for</short_desc></parameter>";
            var title = Lookup(shortRow, "Sensor Calibration", "CAL_ACC0_ID", MAVLink.MAV_PARAM_TYPE.INT32);
            StringAssert.Contains(title, "短名称参考");
            StringAssert.Contains(title, "加速度计");
            Assert.IsNull(Lookup(shortRow.Replace("</parameter>", "<long_desc>Added</long_desc></parameter>"),
                "Sensor Calibration", "CAL_ACC0_ID", MAVLink.MAV_PARAM_TYPE.INT32));
        }

        [TestMethod]
        public void Px4ReferenceTitlesRequireTheObservedTypeAndRespectLocalMetadata()
        {
            var find = typeof(ParameterMetaDataRepositoryPX4).GetMethod("FindReference",
                BindingFlags.NonPublic | BindingFlags.Static);
            string Title(string key, MAVLink.MAV_PARAM_TYPE type, string rows = "")
            {
                var doc = System.Xml.Linq.XDocument.Parse("<parameters><group>" + rows + "</group></parameters>");
                return (string)find.Invoke(null, new object[] { doc, key, type });
            }
            const MAVLink.MAV_PARAM_TYPE real = MAVLink.MAV_PARAM_TYPE.REAL32;
            const MAVLink.MAV_PARAM_TYPE integer = MAVLink.MAV_PARAM_TYPE.INT32;
            StringAssert.Contains(Title("ASPD_SCALE", real), "指示空速");
            StringAssert.Contains(Title("CP_GO_NO_DATA", integer), "无传感器数据");
            StringAssert.Contains(Title("CP_GO_NO_DATA", real), "无传感器数据");
            StringAssert.Contains(Title("SYS_ZY_UART_EN", integer), "键名释义");
            Assert.IsNull(Title("ASPD_SCALE", integer));
            Assert.IsNull(Title("aspd_scale", real));
            Assert.IsNull(Title("ASPD_SCALE", real, "<parameter name='ASPD_SCALE'/>"));
            Assert.IsNull(Title("ASPD_SCALE", real, "<parameter name='aspd_scale'/><parameter name='ASPD_SCALE'/>"));
            Assert.IsNull(Title("GF_MAX_HOR_DIST", real, "<parameter name='GF_MAX_HOR_DIST' type='FLOAT'/>"));
            Assert.IsNull(Title("UNLISTED", real));
        }

        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private static T Field<T>(object view, string name)
        {
            return (T)view.GetType().GetField(name, Private).GetValue(view);
        }

        private static void Search(ConfigRawParams view, string query, params string[] expected)
        {
            typeof(ConfigRawParams).GetMethod("filterList", Private).Invoke(view, new object[] { query });
            var actual = Field<DataGridView>(view, "Params").Rows.Cast<DataGridViewRow>()
                .Where(row => row.Visible).Select(row => (string)row.Cells["Command"].Value).ToArray();
            CollectionAssert.AreEqual(expected, actual, query);
        }

        private static void OnSta(Action<ConfigRawParams, DataGridView> check)
        {
            Exception failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                    using (var view = new ConfigRawParams())
                    {
                        var grid = Field<DataGridView>(view, "Params");
                        // No activation or connection. Isolate filtering from value editors and writes.
                        foreach (var entry in new[] { "RowEnter", "CellValueChanged" })
                        {
                            var info = typeof(DataGridView).GetEvent(entry);
                            info.RemoveEventHandler(grid, Delegate.CreateDelegate(info.EventHandlerType, view,
                                typeof(ConfigRawParams).GetMethod("Params_" + entry, Private)));
                        }
                        foreach (var name in new[] { "chk_modified", "chk_none_default" })
                            Field<CheckBox>(view, name).CheckedChanged -= (EventHandler)Delegate.CreateDelegate(
                                typeof(EventHandler), view, typeof(ConfigRawParams).GetMethod("chk_filter_CheckedChanged", Private));
                        grid.Rows.Clear();
                        Add(grid, "TEST", "1", "1", "m", null, null);
                        Add(grid, "TEST_A", "2", "1", "m", "7: Enabled", "First line\nsecond line");
                        Add(grid, "TESTER", "9", "0", "s", "Off", "item [literal]");
                        Add(grid, "OTHER", "2", "2", "deg", null, null);
                        Add(grid, "UNSEEN", "0", "0", null, null, null);
                        Add(grid, "TEST_B", "3", "3", "ms", null, "first line");
                        check(view, grid);
                    }
                }
                catch (Exception e) { failure = e; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(TimeSpan.FromSeconds(20)), "Small parameter filter fixture did not finish.");
            if (failure != null) throw new Exception("Parameter filter fixture failed", failure);
        }

        private static void Add(DataGridView grid, string name, string value, string defaultValue,
            string units, string options, string description)
        {
            int index = grid.Rows.Add();
            var row = grid.Rows[index];
            row.Cells["Command"].Value = name;
            row.Cells["Value"].Value = value;
            row.Cells["Default_value"].Value = defaultValue;
            row.Cells["Units"].Value = units;
            row.Cells["Options"].Value = options;
            row.Cells["Desc"].Value = description;
            row.Cells["Fav"].Value = false;
        }

        [TestMethod]
        public void OfflineRowIndexKeepsKeyOrderAndFirstExactMatch()
        {
            var parameters = new MAVLink.MAVLinkParamList();
            var first = new MAVLink.MAVLinkParam("TEST", 1, MAVLink.MAV_PARAM_TYPE.REAL32, 2);
            var lower = new MAVLink.MAVLinkParam("test", 3, MAVLink.MAV_PARAM_TYPE.REAL32);
            parameters.AddRange(new[]
            {
                first, lower,
                new MAVLink.MAVLinkParam("TEST", 4, MAVLink.MAV_PARAM_TYPE.REAL32, 5),
                new MAVLink.MAVLinkParam("", 6, MAVLink.MAV_PARAM_TYPE.REAL32),
                new MAVLink.MAVLinkParam(null, 7, MAVLink.MAV_PARAM_TYPE.REAL32)
            });

            var names = new List<string>();
            var method = typeof(ConfigRawParams).GetMethod("IndexOfflineRows", BindingFlags.Static | BindingFlags.NonPublic);
            var index = (Dictionary<string, MAVLink.MAVLinkParam>)method.Invoke(null, new object[] { parameters, names });

            CollectionAssert.AreEqual(parameters.Keys.ToArray(), names.ToArray());
            Assert.AreEqual(2, index.Count);
            Assert.AreSame(first, index["TEST"]);
            Assert.AreSame(lower, index["test"]);
        }

        [TestMethod]
        [DoNotParallelize]
        public void ParameterTreeDeduplicatesExactNamesAndKeepsNaturalOrder()
        {
            OnSta((view, grid) =>
            {
                grid.Rows.Clear();
                foreach (var name in new[] { "TEST_10", "Alpha", "TEST_2", "alpha", "TEST_10", "TEST_2_X", "TEST_2_Y" })
                    Add(grid, name, "1", "1", null, null, null);

                // The unmounted STA fixture needs a native tree for TopNode, just as on the visible page.
                var tree = Field<TreeView>(view, "treeView1");
                Assert.IsTrue(tree.Handle != IntPtr.Zero, "TreeView needs a window handle.");
                typeof(ConfigRawParams).GetMethod("BuildTree", Private).Invoke(view, null);
                Assert.IsTrue(tree.Nodes[0].IsExpanded, "The parameter root should be expanded.");
                var nodes = tree.Nodes[0].Nodes;
                CollectionAssert.AreEquivalent(new[] { "Alpha", "alpha", "TEST" },
                    nodes.Cast<TreeNode>().Select(node => node.Text).ToArray());
                // TEST_2 is both a complete key and the prefix of two other keys.
                var children = nodes[2].Nodes;
                CollectionAssert.AreEqual(new[] { "TEST_2", "TEST_2", "TEST_10" },
                    children.Cast<TreeNode>().Select(node => node.Text).ToArray());
                Assert.IsTrue(children[0].Nodes.Count == 0, "The exact key must remain a leaf.");
                CollectionAssert.AreEqual(new[] { "TEST_2_X", "TEST_2_Y" },
                    children[1].Nodes.Cast<TreeNode>().Select(node => node.Text).ToArray());
            });
        }

        [TestMethod]
        [DoNotParallelize]
        public void UncheckingLastParameterFavoriteRemovesStoredList()
        {
            OnSta((view, grid) =>
            {
                var startup = typeof(ConfigRawParams).GetField("startup", BindingFlags.Static | BindingFlags.NonPublic);
                var previousStartup = startup.GetValue(null);
                var settings = Settings.Instance;
                var previousConfig = Settings.config;
                try
                {
                    Settings.config = new System.Collections.Generic.Dictionary<string, string>();
                    startup.SetValue(null, false);
                    var click = typeof(ConfigRawParams).GetMethod("Params_CellContentClick", Private);
                    Action<string, bool> favorite = (name, selected) =>
                    {
                        // The handler sorts the grid, so resolve the current row on every click.
                        var row = grid.Rows.Cast<DataGridViewRow>().Single(r => name.Equals(r.Cells["Command"].Value));
                        row.Cells["Fav"].Value = selected;
                        click.Invoke(view, new object[] { grid, new DataGridViewCellEventArgs(grid.Columns["Fav"].Index, row.Index) });
                    };

                    favorite("TEST_A", true);
                    favorite("TEST_B", true);
                    favorite("TEST_A", false);
                    CollectionAssert.AreEqual(new[] { "TEST_B" }, settings.GetList("fav_params").ToArray());
                    favorite("TEST_B", false);
                    Assert.IsFalse(Settings.config.ContainsKey("fav_params"));
                    Assert.IsFalse(settings.GetList("fav_params").Any());
                    Assert.AreEqual("2", grid.Rows.Cast<DataGridViewRow>().Single(r =>
                        "TEST_A".Equals(r.Cells["Command"].Value)).Cells["Value"].Value);
                    Assert.AreEqual("3", grid.Rows.Cast<DataGridViewRow>().Single(r =>
                        "TEST_B".Equals(r.Cells["Command"].Value)).Cells["Value"].Value);
                }
                finally
                {
                    Settings.config = previousConfig;
                    startup.SetValue(null, previousStartup);
                }
            });
        }

        [TestMethod]
        public void ParameterFiltersPreserveRegexPrefixAndOverrideOrder()
        {
            OnSta((view, grid) =>
            {
                var originals = grid.Rows.Cast<DataGridViewRow>().Select(row => row.Cells.Cast<DataGridViewCell>()
                    .Select(cell => cell.Value).ToArray()).ToArray();
                Search(view, "^TEST_", "TEST_A", "TEST_B");
                Search(view, "[", "TEST_A", "TEST_B"); // Existing one-character rule in stock locales.
                Search(view, "[literal", "TESTER"); // Invalid regex is literal text.
                Search(view, "first.*second", "TEST_A");
                Search(view, "En*ed", "TEST_A");
                Search(view, "^deg$", "OTHER");
                typeof(ConfigRawParams).GetField("filterPrefix", Private).SetValue(view, "TEST_");
                Search(view, "", "TEST", "TEST_A", "TEST_B");
                Field<Hashtable>(view, "_changes")["OTHER"] = "2";
                Field<CheckBox>(view, "chk_modified").Checked = true;
                Search(view, "no-match", "OTHER");
                Field<CheckBox>(view, "chk_none_default").Checked = true;
                Search(view, "no-match", "TEST_A", "TESTER");
                for (int i = 0; i < grid.Rows.Count; i++)
                    CollectionAssert.AreEqual(originals[i], grid.Rows[i].Cells.Cast<DataGridViewCell>()
                        .Select(cell => cell.Value).ToArray(), "Original cell data " + i);
            });
        }

        [TestMethod]
        public void RepeatingACellMatchDoesNotHideAndReshowTheMatchingRow()
        {
            OnSta((view, grid) =>
            {
                Search(view, "first.*second", "TEST_A");
                int visibleChanges = 0;
                grid.RowStateChanged += (s, e) =>
                {
                    if ((e.StateChanged & DataGridViewElementStates.Visible) != 0) visibleChanges++;
                };
                Search(view, "first.*second", "TEST_A");
                Assert.AreEqual(0, visibleChanges, "A completed matching row must stay visible during repeat filtering.");
                Search(view, "", "TEST", "TEST_A", "TESTER", "OTHER", "UNSEEN", "TEST_B");
            });
        }

        [TestMethod]
        public void BatchedVisibilityKeepsAllRowsSortSelectionAndCellData()
        {
            OnSta((view, grid) =>
            {
                grid.Sort(grid.Columns["Command"], System.ComponentModel.ListSortDirection.Descending);
                var rows = grid.Rows.Cast<DataGridViewRow>().ToArray();
                foreach (var row in rows) row.Height = 36;
                var original = rows.Select(row => row.Cells.Cast<DataGridViewCell>().Select(cell => cell.Value).ToArray()).ToArray();
                var current = rows.Single(row => (string)row.Cells["Command"].Value == "TEST_A").Cells["Value"];
                var selected = rows.Single(row => (string)row.Cells["Command"].Value == "TEST_B").Cells["Value"];
                grid.CurrentCell = current;
                grid.ClearSelection();
                current.Selected = true;
                selected.Selected = true;
                Field<Hashtable>(view, "_changes")["OTHER"] = "2";
                int valuesChanged = 0;
                grid.CellValueChanged += (sender, e) => valuesChanged++;
                Search(view, "^TEST_", "TEST_B", "TEST_A");
                Assert.AreEqual(0, valuesChanged, "Filtering must not edit raw values.");
                Assert.AreEqual(6, grid.Rows.Count, "Export still sees every original row.");
                Assert.IsTrue(ReferenceEquals(current, grid.CurrentCell), "Matching current cell retained.");
                Assert.IsTrue(current.Selected && selected.Selected, "Matching selected cells retained.");
                Assert.IsTrue(ReferenceEquals(grid.Columns["Command"], grid.SortedColumn), "Sorted column retained.");
                Assert.AreEqual(SortOrder.Descending, grid.SortOrder);
                Assert.AreEqual(SortOrder.Descending, grid.Columns["Command"].HeaderCell.SortGlyphDirection);
                Assert.AreEqual(1, Field<Hashtable>(view, "_changes").Count);
                Search(view, "", rows.Select(row => (string)row.Cells["Command"].Value).ToArray());
                for (int i = 0; i < rows.Length; i++)
                {
                    Assert.IsTrue(ReferenceEquals(rows[i], grid.Rows[i]), "Original row identity/order " + i);
                    Assert.AreEqual(36, grid.Rows[i].Height);
                    CollectionAssert.AreEqual(original[i], grid.Rows[i].Cells.Cast<DataGridViewCell>().Select(cell => cell.Value).ToArray());
                }
                Assert.AreEqual(0, valuesChanged);
            });
        }

        [TestMethod]
        public void ClearingOrOverridingSearchDoesNotPopulateDescriptionCache()
        {
            OnSta((view, grid) =>
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                var catalog = new Px4ParameterDescriptionCatalog(Encoding.UTF8.GetBytes(
                    "<catalog><release versionCode='1' git='abcdef0123' vendorId='2' productId='3' boardVersion='4' generalCrc='5'>" +
                    "<param name='TEST_A'><english>Temperature</english><chinese>温度</chinese></param></release></catalog>"));
                var release = catalog.Identify(1, new byte[] { 0, 0, 0, 35, 1, 239, 205, 171 },
                    2, 3, 4, "mftp://etc/extras/component_general.json.xz", 5);
                Assert.IsNotNull(release);
                var sessionType = typeof(ConfigRawParams).GetNestedType("DescriptionSession", BindingFlags.NonPublic);
                var session = Activator.CreateInstance(sessionType, true);
                sessionType.GetField("Chinese", Private).SetValue(session, true);
                sessionType.GetField("Px4", Private).SetValue(session, release);
                typeof(ConfigRawParams).GetField("_descriptionSession", Private).SetValue(view, session);
                var texts = (ConcurrentDictionary<string, ParameterDescriptionText>)sessionType.GetField("Text", Private).GetValue(session);

                Search(view, "", "TEST", "TEST_A", "TESTER", "OTHER", "UNSEEN", "TEST_B");
                typeof(ConfigRawParams).GetField("filterPrefix", Private).SetValue(view, "TEST_");
                Search(view, "", "TEST", "TEST_A", "TEST_B");
                Field<Hashtable>(view, "_changes")["OTHER"] = "2";
                Field<CheckBox>(view, "chk_modified").Checked = true;
                Search(view, "温度", "OTHER");
                Field<CheckBox>(view, "chk_none_default").Checked = true;
                Search(view, "温度", "TEST_A", "TESTER");
                Assert.AreEqual(0, texts.Count);

                Field<CheckBox>(view, "chk_none_default").Checked = false;
                Field<CheckBox>(view, "chk_modified").Checked = false;
                Search(view, "温度", "TEST_A");
                Assert.IsTrue(texts.ContainsKey("TEST_A"));
            });
        }

        [TestMethod]
        public void UnpopulatedRowsUseOnlyTheCurrentQualifiedDescriptionSession()
        {
            OnSta((view, grid) =>
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
                var context = ParameterDescriptionContext.TryCreate("ArduCopter2", "ArduCopter V4.7.3 (d9c5097c)", new Version(4, 7, 3, 255));
                Func<string, ParameterDescriptionSnapshot> snapshot = sha => ParameterDescriptionSnapshot.Parse(
                    Encoding.UTF8.GetBytes("<paramfile><firmware git_tag='Copter-4.7.3' git_sha='" + sha +
                        "'/><vehicles><parameters name='ArduCopter'/></vehicles></paramfile>"), context);
                var sessionType = typeof(ConfigRawParams).GetNestedType("DescriptionSession", BindingFlags.NonPublic);
                var session = Activator.CreateInstance(sessionType, true);
                sessionType.GetField("Chinese", Private).SetValue(session, true);
                sessionType.GetField("Snapshot", Private).SetValue(session, snapshot("d9c5097c"));
                var texts = (ConcurrentDictionary<string, ParameterDescriptionText>)sessionType.GetField("Text", Private).GetValue(session);
                foreach (DataGridViewRow row in grid.Rows)
                {
                    string key = (string)row.Cells["Command"].Value;
                    texts[key] = new ParameterDescriptionText(key == "UNSEEN" ? "English source / 惯性传感器" : "", "", "", "synthetic qualified session");
                }
                typeof(ConfigRawParams).GetField("_descriptionSession", Private).SetValue(view, session);
                Assert.IsNull(grid.Rows[4].Cells["Desc"].Value);
                Search(view, "惯", "UNSEEN");
                sessionType.GetField("Snapshot", Private).SetValue(session, snapshot("deadbeef"));
                Search(view, "惯");
                Search(view, "UNSEEN", "UNSEEN");
                sessionType.GetField("Snapshot", Private).SetValue(session, snapshot("d9c5097c"));
                Search(view, "惯", "UNSEEN");
                Assert.IsNull(grid.Rows[4].Cells["Desc"].Value);
            });
        }
    }
}
