using GMap.NET;
using GMap.NET.WindowsForms;
using MissionPlanner.Controls;
using MissionPlanner.Maps;
using MissionPlanner.Utilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using log4net;
using MissionPlanner.ArduPilot;

namespace MissionPlanner.GCSViews
{
    [KeyboardShortcutScope("SIMULATION screen", 4)]
    public partial class SITL : MyUserControl, IActivate
    {
        internal static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);

        // Default Apollo XI Field location (always available), where the DATA map starts too
        public static readonly SITLLocation ApolloXIFieldLocation = new SITLLocation("Apollo XI Field", 34.174424, -118.480992, 324);
        private const string SelectedLocationKey = "sitl_explicit_location_v1";
        // Retain the persisted id across the upstream rename.
        private const string ApolloXIFieldId = "builtin:woodley";

#if !LIB
        private enum LocationCategory { All, Competition, CampusSports, OriginalAndCustom }

        private sealed class PresetLocation : SITLLocation
        {
            internal string Id { get; }
            internal LocationCategory Category { get; }
            internal int LatestCompetitionYear { get; }

            internal PresetLocation(string id, LocationCategory category, string name, double lat, double lng,
                int heading, int latestCompetitionYear = 0)
                : base(name, lat, lng, heading)
            {
                Id = "builtin:" + id;
                Category = category;
                LatestCompetitionYear = latestCompetitionYear;
            }
        }

        // See docs/sitl-location-presets.zh-CN.md for sources and geometry.
        private static readonly PresetLocation[] ChinaPresets =
        {
            new PresetLocation("cn-changsha-kaihui", LocationCategory.Competition,
                "2023 CADC 全国总决赛 · 长沙开慧通用机场", 28.59165, 113.18732, 157, latestCompetitionYear: 2023),
            new PresetLocation("cn-dingzhou-shuaicun", LocationCategory.Competition,
                "2023–2024 CUADC 全国总决赛 · 定州帅村通用机场", 38.55810, 115.14039, 51, latestCompetitionYear: 2024),
            new PresetLocation("cn-bazhong-wugujie-venue-a", LocationCategory.Competition,
                "2024 CADC 全国总决赛 · 巴中五谷街 A 场", 31.85788, 106.89635, 355, latestCompetitionYear: 2024),
            new PresetLocation("cn-deqing-moganshan", LocationCategory.Competition,
                "2025 CUADC 全国总决赛 · 德清莫干山通用机场", 30.50440, 120.10740, 258, latestCompetitionYear: 2025),
            new PresetLocation("cn-hefei-luogang-dream-lawn", LocationCategory.Competition,
                "2026 CADC 全国总决赛 · 合肥骆岗公园梦想大草坪", 31.77315, 117.30799, 315, latestCompetitionYear: 2026),
            new PresetLocation("cn-zigong-fengming", LocationCategory.Competition,
                "2026 CUADC 全国总决赛 · 自贡凤鸣通用机场", 29.37590, 104.62511, 31, latestCompetitionYear: 2026),
            new PresetLocation("cn-hengyang-dapu", LocationCategory.Competition,
                "2024 CADC 湖南站 · 衡阳大浦通用机场", 27.01817, 112.76603, 359, latestCompetitionYear: 2024),
            new PresetLocation("cn-nanjing-dajiaochang-runway-park", LocationCategory.Competition,
                "2026 CUADC 东部赛区 · 南京大校场跑道公园", 31.99643, 118.81250, 60, latestCompetitionYear: 2026),
            new PresetLocation("cn-buaa-shahe-stadium", LocationCategory.CampusSports,
                "北京航空航天大学 · 沙河校区体育场", 40.15106, 116.26993, 355),
            new PresetLocation("cn-nuaa-tianmuhu-west-track", LocationCategory.CampusSports,
                "南京航空航天大学 · 天目湖校区西田径场", 31.37453, 119.47493, 0),
            new PresetLocation("cn-buaa-hangzhou-stadium", LocationCategory.CampusSports,
                "北京航空航天大学 · 杭州国际校园体育场", 30.35945, 119.97030, 0),
            new PresetLocation("cn-buaa-xueyuanlu-stadium", LocationCategory.CampusSports,
                "北京航空航天大学 · 学院路校区体育场", 39.97888, 116.33979, 356),
            new PresetLocation("cn-cafuc-guanghan-east-track", LocationCategory.CampusSports,
                "中国民用航空飞行学院 · 广汉校区东区运动场", 30.95580, 104.30826, 1),
            new PresetLocation("cn-cafuc-guanghan-west-track", LocationCategory.CampusSports,
                "中国民用航空飞行学院 · 广汉校区西区运动场", 30.95332, 104.30244, 0),
            new PresetLocation("cn-cafuc-tianfu-east-track", LocationCategory.CampusSports,
                "中国民用航空飞行学院 · 天府校区东侧运动场", 30.29370, 104.37867, 44),
            new PresetLocation("cn-cafuc-tianfu-south-track", LocationCategory.CampusSports,
                "中国民用航空飞行学院 · 天府校区南侧运动场", 30.28722, 104.37606, 0),
            new PresetLocation("cn-cafuc-tianfu-west-track", LocationCategory.CampusSports,
                "中国民用航空飞行学院 · 天府校区西侧运动场", 30.29229, 104.36964, 0),
            new PresetLocation("cn-cap-longquanyi-track", LocationCategory.CampusSports,
                "成都航空职业技术大学 · 龙泉驿校区运动场", 30.53130, 104.23471, 357),
            new PresetLocation("cn-cap-xindu-track", LocationCategory.CampusSports,
                "成都航空职业技术大学 · 新都校区运动场", 30.71948, 104.24811, 345),
            new PresetLocation("cn-cauc-dongli-north-track", LocationCategory.CampusSports,
                "中国民航大学 · 东丽校区北区田径场", 39.11171, 117.34544, 299),
            new PresetLocation("cn-cauc-dongli-south-east-track", LocationCategory.CampusSports,
                "中国民航大学 · 东丽校区南区东田径场", 39.10389, 117.35087, 359),
            new PresetLocation("cn-cauc-dongli-south-west-track", LocationCategory.CampusSports,
                "中国民航大学 · 东丽校区南区西田径场", 39.10385, 117.34931, 359),
            new PresetLocation("cn-cauc-ninghe-track", LocationCategory.CampusSports,
                "中国民航大学 · 宁河校区田径场", 39.25735, 117.44931, 357),
            new PresetLocation("cn-nchu-qianhu-track", LocationCategory.CampusSports,
                "南昌航空大学 · 前湖校区田径场", 28.65745, 115.82634, 359),
            new PresetLocation("cn-nchu-shanghailu-track", LocationCategory.CampusSports,
                "南昌航空大学 · 上海路校区田径场", 28.66015, 115.93694, 357),
            new PresetLocation("cn-nuaa-jiangjunlu-east-track", LocationCategory.CampusSports,
                "南京航空航天大学 · 将军路校区东田径场", 31.93862, 118.78984, 350),
            new PresetLocation("cn-nuaa-jiangjunlu-huiyuan-pitch", LocationCategory.CampusSports,
                "南京航空航天大学 · 将军路校区慧园足球场", 31.94132, 118.78614, 346),
            new PresetLocation("cn-nuaa-jiangjunlu-west-track", LocationCategory.CampusSports,
                "南京航空航天大学 · 将军路校区西田径场", 31.94104, 118.78195, 347),
            new PresetLocation("cn-nuaa-minggugong-track", LocationCategory.CampusSports,
                "南京航空航天大学 · 明故宫校区田径场", 32.03468, 118.81377, 277),
            new PresetLocation("cn-nuaa-tianmuhu-east-track", LocationCategory.CampusSports,
                "南京航空航天大学 · 天目湖校区东田径场", 31.37164, 119.48394, 0),
            new PresetLocation("cn-nwpu-changan-xingtianyuan-track", LocationCategory.CampusSports,
                "西北工业大学 · 长安校区星天苑田径场", 34.03383, 108.75664, 0),
            new PresetLocation("cn-nwpu-changan-yuntianyuan-track", LocationCategory.CampusSports,
                "西北工业大学 · 长安校区云天苑田径场", 34.03814, 108.76436, 0),
            new PresetLocation("cn-nwpu-taicang-stadium", LocationCategory.CampusSports,
                "西北工业大学 · 太仓智汇港体育场", 31.48983, 121.16085, 57),
            new PresetLocation("cn-nwpu-youyi-track", LocationCategory.CampusSports,
                "西北工业大学 · 友谊校区田径场", 34.24800, 108.91417, 0),
            new PresetLocation("cn-sau-south-pitch", LocationCategory.CampusSports,
                "沈阳航空航天大学 · 南区足球场", 41.92092, 123.40056, 1),
            new PresetLocation("cn-sau-stadium", LocationCategory.CampusSports,
                "沈阳航空航天大学 · 体育场", 41.92632, 123.40193, 1),
            new PresetLocation("cn-xaau-lianhu-track", LocationCategory.CampusSports,
                "西安航空学院 · 莲湖校区田径场", 34.26450, 108.88925, 0),
            new PresetLocation("cn-xaau-yanliang-track", LocationCategory.CampusSports,
                "西安航空学院 · 阎良校区田径场", 34.62994, 109.20871, 355)
        };

        private ComboBox locationCategory;
        private ToolTip locationNameTip;
        private SITLLocation filteredSelection;
#endif

        private static readonly CultureInfo SimulationChineseCulture = CultureInfo.GetCultureInfo("zh-CN");

        private static bool UsesEnhancedChinese =>
            string.Equals(CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.OrdinalIgnoreCase);

        private static bool UsesBilingualSimulationModelList => UsesEnhancedChinese ||
            string.Equals(CultureInfo.CurrentUICulture.Name, "zh-Hans", StringComparison.OrdinalIgnoreCase);

        // List of saved locations
        private List<SITLLocation> _savedLocations = new List<SITLLocation>();

        //https://regex101.com/r/cH3kV3/2
        //https://regex101.com/r/cH3kV3/3
        Regex default_params_regex = new Regex(@"""([^""]+)""\s*:\s*\{\s*[^\{}]+""default_params_filename""\s*:\s*\[*""([^""]+)""\s*[^\}]*\}");

        Uri sitlmasterurl = new Uri("https://firmware.ardupilot.org/Tools/MissionPlanner/sitl/");
        Uri sitlbetaurl = new Uri("https://firmware.ardupilot.org/Tools/MissionPlanner/sitl/Beta/");

        Uri sitlcopterstableurl = new Uri("https://firmware.ardupilot.org/Tools/MissionPlanner/sitl/CopterStable/");
        Uri sitlplanestableurl = new Uri("https://firmware.ardupilot.org/Tools/MissionPlanner/sitl/PlaneStable/");
        Uri sitlroverstableurl = new Uri("https://firmware.ardupilot.org/Tools/MissionPlanner/sitl/RoverStable/");

        string sitldirectory = Settings.GetUserDataDirectory() + "sitl" +
                               Path.DirectorySeparatorChar;

        public static string BundledPath = "";

        GMapOverlay markeroverlay;

        GMapMarkerWP homemarker;
        bool isDragging = false;
        PointLatLng MouseDownStart;

        internal static UdpClient SITLSEND;

        internal static List<System.Diagnostics.Process> simulator = new List<Process>();

        /*
    { "quadplane",          QuadPlane::create },
    { "xplane",             XPlane::create },
    { "firefly",            QuadPlane::create },
    { "+",                  MultiCopter::create },
    { "quad",               MultiCopter::create },
    { "copter",             MultiCopter::create },
    { "x",                  MultiCopter::create },
    { "hexa",               MultiCopter::create },
    { "octa",               MultiCopter::create },
    { "tri",                MultiCopter::create },
    { "y6",                 MultiCopter::create },
    { "heli",               Helicopter::create },
    { "heli-dual",          Helicopter::create },
    { "heli-compound",      Helicopter::create },
    { "singlecopter",       SingleCopter::create },
    { "coaxcopter",         SingleCopter::create },
    { "rover",              SimRover::create },
    { "crrcsim",            CRRCSim::create },
    { "jsbsim",             JSBSim::create },
    { "flightaxis",         FlightAxis::create },
    { "gazebo",             Gazebo::create },
    { "last_letter",        last_letter::create },
    { "tracker",            Tracker::create },
    { "balloon",            Balloon::create },
    { "plane",              Plane::create },
    { "calibration",        Calibration::create },
             */

        ///tmp/.build/ArduCopter.elf -M+ -O-34.98106,117.85201,40,0
        ///tmp/.build/APMrover2.elf -Mrover -O-34.98106,117.85201,40,0
        ///tmp/.build/ArduPlane.elf -Mjsbsim -O-34.98106,117.85201,40,0 --autotest-dir ./
        ///tmp/.build/ArduCopter.elf -Mheli -O-34.98106,117.85201,40,0
        ~SITL()
        {
            try
            {
                simulator.ForEach(a=>
                {
                    try
                    {
                        a.Kill();
                    }catch { }
                });
            }
            catch
            {
            }
        }

        public SITL()
        {
            InitializeComponent();
#if !LIB
            myGMAP1.Paint += DrawHomeHeading;
            NUM_heading.TextChanged += (sender, args) =>
            {
                if (homemarker != null)
                    myGMAP1.Invalidate();
            };
            var planeChain = AddPlaneSwarmChainButton();
            if (UsesEnhancedChinese)
                ConfigureLocationCatalog();
            if (UsesBilingualSimulationModelList)
                ConfigureSimulationModelList();
            ConfigureResponsiveLayout(planeChain);
#else
            AddPlaneSwarmChainButton();
            LayOutBoxes();
#endif

            if (!Directory.Exists(sitldirectory))
                Directory.CreateDirectory(sitldirectory);

            // Populate the version selection box
            var versionSelect = new Dictionary<string, APFirmware.RELEASE_TYPES?>()
            {
                { UiText.Translate("Latest (Dev)"), APFirmware.RELEASE_TYPES.DEV },
                { UiText.Translate("Beta"), APFirmware.RELEASE_TYPES.BETA },
                { UiText.Translate("Stable"), APFirmware.RELEASE_TYPES.OFFICIAL },
                { UiText.Translate("Skip Download"), null }
            };
            cmb_version.DataSource = new BindingSource(versionSelect, null);
            cmb_version.DisplayMember = "Key";
            cmb_version.ValueMember = "Value";
            cmb_version.SelectedIndex = Settings.Instance.GetInt32("sitl_download_version");

            // Load saved locations and populate dropdown
            LoadSavedLocations();
            PopulateLocationDropdown();
            cmb_location.SelectionChangeCommitted += LocationSelectionCommitted;
        }


        private static string BilingualSimulationText(string original, string translated)
        {
            return string.IsNullOrEmpty(translated) || original == translated ? original : original + "（" + translated + "）";
        }

#if !LIB
        private void DrawHomeHeading(object sender, PaintEventArgs e)
        {
            if (homemarker == null || !homemarker.IsVisible || homemarker.Overlay?.IsVisibile != true ||
                !myGMAP1.MarkersEnabled)
                return;

            // Reading NumericUpDown.Value during paint can validate a pending edit. Only mirror the text.
            SimulationHeadingGlyph.Draw(e.Graphics, myGMAP1.ClientRectangle, homemarker.LocalAreaInControlSpace,
                NUM_heading.Text, myGMAP1.Bearing);
        }

        private void ConfigureSimulationModelList()
        {
            var resources = new System.ComponentModel.ComponentResourceManager(typeof(SITL));
            var captions = new string[cmb_model.Items.Count];
            for (int i = 0; i < captions.Length; i++)
            {
                string key = "cmb_model.Items" + (i == 0 ? "" : i.ToString(CultureInfo.InvariantCulture));
                string model = resources.GetString(key, CultureInfo.InvariantCulture);
                cmb_model.Items[i] = model;
                captions[i] = string.IsNullOrEmpty(model) ? model :
                    BilingualSimulationText(model, resources.GetString(key, SimulationChineseCulture));
            }
            cmb_model.DrawMode = DrawMode.OwnerDrawFixed;
            void SetModelDropDownWidth()
            {
                int width = captions.Max(caption => TextRenderer.MeasureText(caption, cmb_model.Font).Width);
                cmb_model.DropDownWidth = Math.Max(cmb_model.Width, width + SystemInformation.VerticalScrollBarWidth + 8);
            }
            SetModelDropDownWidth();
            cmb_model.FontChanged += (_, __) => SetModelDropDownWidth();
            cmb_model.DrawItem += (_, e) =>
            {
                if (e.Index < 0)
                    return;
                e.DrawBackground();
                string text = (e.State & DrawItemState.ComboBoxEdit) != 0
                    ? (string)cmb_model.Items[e.Index] : captions[e.Index];
                TextRenderer.DrawText(e.Graphics, text, e.Font, e.Bounds, e.ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                e.DrawFocusRectangle();
            };
        }

        private void ConfigureLocationCatalog()
        {
            var label = new Label
            {
                AutoSize = true,
                Text = UiText.Translate("Location category")
            };
            locationCategory = new ComboBox
            {
                Name = "locationCategory",
                AccessibleName = label.Text,
                DropDownStyle = ComboBoxStyle.DropDownList,
                TabIndex = cmb_location.TabIndex
            };
            cmb_location.TabIndex++;
            locationCategory.Items.AddRange(new object[]
            {
                UiText.Translate("All locations"),
                UiText.Translate("CADC/CUADC venues"),
                UiText.Translate("Campus sports fields"),
                UiText.Translate("Original and custom locations")
            });
            locationCategory.SelectedIndex = 0;
            int top = findLoc.Bottom + Math.Max(4, Font.Height / 3);
            locationCategory.SetBounds(cmb_location.Left, top, cmb_location.Width, cmb_location.Height);
            label.SetBounds(label_location.Left, top + (locationCategory.Height - label.PreferredHeight) / 2, 0, 0);
            groupBox3.Controls.Add(label);
            groupBox3.Controls.Add(locationCategory);
            locationCategory.SelectedIndexChanged += (_, __) =>
                PopulateLocationDropdown(cmb_location.SelectedItem as SITLLocation);

            if (components == null)
                components = new System.ComponentModel.Container();
            locationNameTip = new ToolTip(components);
            locationCategory.DropDown += (_, __) => SizeLocationList(locationCategory);
            cmb_location.DropDown += (_, __) =>
            {
                var selected = cmb_location.SelectedItem as SITLLocation;
                if (filteredSelection != null && !ReferenceEquals(selected, filteredSelection))
                    PopulateLocationDropdown(selected);
                SizeLocationList(cmb_location);
            };
        }

        private static void SizeLocationList(ComboBox list)
        {
            int textWidth = list.Items.Cast<object>()
                .Max(item => TextRenderer.MeasureText(list.GetItemText(item), list.Font).Width);
            list.DropDownWidth = Math.Max(list.Width, textWidth + SystemInformation.VerticalScrollBarWidth + 8);
        }

        // Resource anchors were designed at 1853 px: anchoring the 382 px
        // location group to both sides makes its width collapse on small windows.
        private void ConfigureResponsiveLayout(MyButton planeChain)
        {
            var host = new Panel { Name = "sitlLayoutRoot", Dock = DockStyle.Fill, AutoScroll = true };
            var advanced = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoSize = true };
            var vehicles = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };
            int gap = Math.Max(6, Font.Height / 2);
            int optionsWidth = Math.Max(groupBox3.Width, groupBox3.Controls.Cast<Control>().Max(c => c.Right) + gap * 2);
            int optionsHeight = Math.Max(groupBox3.Height, groupBox3.Controls.Cast<Control>().Max(c => c.Bottom) + gap * 2);
            Action<Control, Control> addField = (label, input) =>
            {
                var field = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    WrapContents = false, Margin = new Padding(gap) };
                label.Anchor = AnchorStyles.None;
                input.Anchor = AnchorStyles.None;
                field.Controls.Add(label);
                field.Controls.Add(input);
                advanced.Controls.Add(field);
            };
            addField(label9, cmb_version);
            addField(label2, num_simspeed);
            addField(label7, cmb_model);
            addField(label8, txt_cmdline);
            int commandWidth = txt_cmdline.Width;
            chk_wipe.Anchor = AnchorStyles.None;
            chk_wipe.Margin = new Padding(gap);
            advanced.Controls.Add(chk_wipe);
            advanced.SetFlowBreak(chk_wipe, true);
            var swarm = new FlowLayoutPanel
            {
                Name = "sitlSwarmRow", WrapContents = true, Margin = Padding.Empty
            };
            var swarmButtons = new[] { but_swarmseq, but_swarmlink, but_swarmplane, but_swarmrover, planeChain };
            var itemMargin = new Padding(gap / 2, gap, gap / 2, gap);
            foreach (var button in swarmButtons)
            {
                button.AutoSize = false;
                button.Anchor = AnchorStyles.None;
                button.Margin = itemMargin;
                swarm.Controls.Add(button);
            }
            advanced.Controls.Add(swarm);
            groupBox4.Controls.Add(advanced);

            var quadPlaneImage = new PictureBoxMouseOver
            {
                Name = "pictureBoxQuadPlane", Size = pictureBoxplane.Size, SizeMode = pictureBoxplane.SizeMode,
                TabStop = false, ImageNormal = pictureBoxplane.ImageNormal, ImageOver = pictureBoxplane.ImageOver
            };
            quadPlaneImage.selected = false;
            quadPlaneImage.Paint += PaintQuadPlaneBadge;
            quadPlaneImage.Click += quadPlaneCard_Click;
            var quadPlaneCaption = new Label { Name = "quadPlaneCard", AutoSize = true };
            new System.ComponentModel.ComponentResourceManager(typeof(SITL)).ApplyResources(quadPlaneCaption, quadPlaneCaption.Name);
            var pictures = new[] { pictureBoxplane, pictureBoxrover, pictureBoxquad, pictureBoxheli, quadPlaneImage };
            var captions = new[] { label6, label5, label4, label3, quadPlaneCaption };
            var actions = new EventHandler[] { pictureBoxplane_Click, pictureBoxrover_Click, pictureBoxquad_Click,
                pictureBoxheli_Click, quadPlaneCard_Click };
            int imageHeight = pictures.Max(picture => picture.Height);
            Action<bool> leaveCards = forward =>
                (forward ? groupBox3 : groupBox4).SelectNextControl(null, forward, true, true, false);
            var cards = new VehicleCard[pictures.Length];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = new VehicleCard(pictures[i], captions[i], actions[i], leaveCards, imageHeight, gap)
                {
                    TabIndex = i, Dock = DockStyle.Fill, Margin = itemMargin
                };
            panel1.Controls.Clear();
            groupBox2.Controls.Remove(panel1);
            groupBox2.Controls.Add(vehicles);
            foreach (Control group in new Control[] { groupBox1, groupBox3, groupBox4, groupBox2 })
            {
                group.Dock = DockStyle.None;
                group.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                host.Controls.Add(group);
            }
            Controls.Add(host);
            bool arranging = false;
            host.Layout += delegate
            {
                if (arranging) return;
                arranging = true;
                try
                {
                    int width = Math.Max(optionsWidth, host.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - gap * 2);
                    bool beside = width >= optionsWidth + 500 + gap;
                    groupBox4.Width = beside ? width - optionsWidth - gap : width;
                    int advancedWidth = groupBox4.DisplayRectangle.Width;
                    var advancedSize = new System.Drawing.Size(advancedWidth, 0);
                    // Keep Wipe beside the command line. Wrap both together if the input would get too short.
                    int fixedWidth = advanced.Controls.Cast<Control>().Where(c => c != swarm)
                        .Sum(c => c.PreferredSize.Width + c.Margin.Horizontal) - txt_cmdline.Width;
                    int available = advancedWidth - fixedWidth;
                    bool wrapCommand = available < cmb_model.Width;
                    advanced.SetFlowBreak(cmb_model.Parent, wrapCommand);
                    txt_cmdline.Width = wrapCommand ? commandWidth : Math.Min(commandWidth, available);

                    // Size the buttons for the current language instead of the English designer widths.
                    var textWidths = swarmButtons.Select(b => TextRenderer.MeasureText(b.Text, b.Font).Width).ToArray();
                    int padding = (advancedWidth - textWidths.Sum()) / swarmButtons.Length - itemMargin.Horizontal;
                    int buttonColumns = FitColumns(advancedWidth, textWidths.Max() + gap + itemMargin.Horizontal, swarmButtons.Length);
                    for (int i = 0; i < swarmButtons.Length; i++)
                        swarmButtons[i].Width = padding >= gap
                            ? textWidths[i] + padding
                            : advancedWidth / buttonColumns - itemMargin.Horizontal;
                    swarm.Size = new System.Drawing.Size(advancedWidth, swarm.GetPreferredSize(advancedSize).Height);
                    int advancedHeight = advanced.GetPreferredSize(advancedSize).Height
                        + groupBox4.Height - groupBox4.DisplayRectangle.Height;
                    groupBox2.Width = width;
                    int cardWidth = cards.Max(card => card.ContentWidth) + itemMargin.Horizontal;
                    int columns = FitColumns(groupBox2.DisplayRectangle.Width, cardWidth, cards.Length);
                    int rowCount = (cards.Length + columns - 1) / columns;
                    if (vehicles.ColumnCount != columns)
                    {
                        vehicles.SuspendLayout();
                        vehicles.Controls.Clear();
                        vehicles.ColumnStyles.Clear();
                        vehicles.RowStyles.Clear();
                        vehicles.ColumnCount = columns;
                        vehicles.RowCount = rowCount;
                        for (int column = 0; column < columns; column++)
                            vehicles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
                        for (int row = 0; row < rowCount; row++)
                            vehicles.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / rowCount));
                        for (int i = 0; i < cards.Length; i++)
                            vehicles.Controls.Add(cards[i], i % columns, i / columns);
                        vehicles.ResumeLayout();
                    }
                    int vehicleHeight = rowCount * (cards.Max(card => card.ContentHeight) + gap * 2)
                        + groupBox2.Height - groupBox2.DisplayRectangle.Height;

                    // After wrapping, give spare height to the map. Keep the existing minimum on scrollable pages.
                    int settingsHeight = beside ? Math.Max(optionsHeight, advancedHeight)
                        : optionsHeight + gap + advancedHeight;
                    int reservedHeight = settingsHeight + vehicleHeight + gap * 4;
                    int minimumMapHeight = Math.Max(Font.Height * 10, host.ClientSize.Height / 2);
                    int mapHeight = Math.Max(minimumMapHeight, host.ClientSize.Height - reservedHeight);
                    // Drop the old vertical offset before positioning a page that now fits.
                    if (mapHeight + reservedHeight <= host.ClientSize.Height && host.AutoScrollPosition.Y < 0)
                        host.AutoScrollPosition = new System.Drawing.Point(-host.AutoScrollPosition.X, 0);
                    int x = gap + host.AutoScrollPosition.X;
                    int y = gap + host.AutoScrollPosition.Y;
                    groupBox1.SetBounds(x, y, width, mapHeight);
                    y += mapHeight + gap;
                    groupBox3.SetBounds(x, y, optionsWidth, optionsHeight);
                    groupBox4.SetBounds(beside ? x + optionsWidth + gap : x,
                        beside ? y : y + optionsHeight + gap, groupBox4.Width, advancedHeight);
                    y = Math.Max(groupBox3.Bottom, groupBox4.Bottom) + gap;
                    groupBox2.SetBounds(x, y, width, vehicleHeight);
                    host.AutoScrollMinSize = new System.Drawing.Size(optionsWidth + gap * 2,
                        groupBox2.Bottom - host.AutoScrollPosition.Y + gap);
                }
                finally { arranging = false; }
            };
            host.PerformLayout();
        }

        private static int FitColumns(int width, int itemWidth, int count)
        {
            int columns = Math.Max(1, Math.Min(count, width / itemWidth));
            // Balance the rows when all five items cannot fit (3 + 2 instead of 4 + 1).
            int rows = (count + columns - 1) / columns;
            return (count + rows - 1) / rows;
        }

        private sealed class VehicleCard : Panel
        {
            private readonly PictureBoxMouseOver picture;
            private readonly Label caption;
            private readonly Action<bool> leaveCards;
            private readonly int imageHeight;
            private readonly int gap;
            private Keys activationKeyDown;

            public VehicleCard(PictureBoxMouseOver picture, Label caption, EventHandler activate, Action<bool> leaveCards, int imageHeight, int gap)
            {
                this.picture = picture;
                this.caption = caption;
                this.leaveCards = leaveCards;
                this.imageHeight = imageHeight;
                this.gap = gap;
                SetStyle(ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
                TabStop = true;
                BackColor = System.Drawing.Color.Transparent;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = caption.Text;
                caption.TextChanged += (_, __) => AccessibleName = caption.Text;
                picture.Anchor = caption.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                Controls.Add(picture);
                Controls.Add(caption);
                Click += activate;
                caption.Click += activate;
                MouseDown += FocusCard;
                caption.MouseDown += FocusCard;
                // The original picture already has its launch event from the designer.
                picture.MouseDown += FocusCard;
            }

            public int ContentWidth => Math.Max(picture.Width, caption.PreferredWidth);
            public int ContentHeight => imageHeight + caption.PreferredHeight + gap * 3;

            private void FocusCard(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                    Focus();
            }

            protected override void OnLayout(LayoutEventArgs e)
            {
                base.OnLayout(e);
                if (picture == null)
                    return;
                picture.Location = new System.Drawing.Point((ClientSize.Width - picture.Width) / 2,
                    gap + (imageHeight - picture.Height) / 2);
                caption.Location = new System.Drawing.Point((ClientSize.Width - caption.Width) / 2,
                    imageHeight + gap * 2);
            }

            private static bool IsTabNavigation(Keys keyData)
            {
                return keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab);
            }

            private static bool IsActivationKey(Keys keyData)
            {
                return keyData == Keys.Enter || keyData == Keys.Space;
            }

            protected override bool IsInputKey(Keys keyData)
            {
                return IsActivationKey(keyData) || IsTabNavigation(keyData) || base.IsInputKey(keyData);
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (IsActivationKey(e.KeyData))
                {
                    activationKeyDown = e.KeyCode;
                    e.Handled = true;
                }
                else if (IsTabNavigation(e.KeyData))
                {
                    e.SuppressKeyPress = true;
                    bool forward = e.KeyData == Keys.Tab;
                    var table = Parent;
                    bool adjacent = table != null && (forward ? TabIndex < table.Controls.Count - 1 : TabIndex > 0);
                    if (!adjacent || !table.SelectNextControl(this, forward, true, false, false))
                        leaveCards(forward);
                }
                base.OnKeyDown(e);
            }

            protected override void OnKeyUp(KeyEventArgs e)
            {
                if (activationKeyDown != Keys.None && e.KeyCode == activationKeyDown)
                {
                    activationKeyDown = Keys.None;
                    if (Focused && IsActivationKey(e.KeyData))
                    {
                        e.Handled = true;
                        OnClick(EventArgs.Empty);
                    }
                }
                base.OnKeyUp(e);
            }

            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);
                Invalidate();
            }

            protected override void OnLostFocus(EventArgs e)
            {
                activationKeyDown = Keys.None;
                base.OnLostFocus(e);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if (Focused && ShowFocusCues)
                {
                    var bounds = System.Drawing.Rectangle.Union(picture.Bounds, caption.Bounds);
                    bounds.Inflate(gap / 2, gap / 2);
                    ControlPaint.DrawFocusRectangle(e.Graphics, bounds);
                }
            }
        }

        private static void PaintQuadPlaneBadge(object sender, PaintEventArgs e)
        {
            var picture = (PictureBox)sender;
            const string text = "4+1";
            const int margin = 2;
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            var size = TextRenderer.MeasureText(e.Graphics, text, picture.Font, System.Drawing.Size.Empty, flags);
            int width = size.Width + 2 * margin;
            var bounds = new System.Drawing.Rectangle(picture.ClientSize.Width - width - margin, margin, width, size.Height);
            e.Graphics.FillRectangle(System.Drawing.SystemBrushes.Highlight, bounds);
            TextRenderer.DrawText(e.Graphics, text, picture.Font, bounds, System.Drawing.SystemColors.HighlightText,
                flags | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
#endif

#if LIB
        /// <summary>
        /// The boxes in a table: the map takes the height, Options keeps its width beside Advanced, and the firmware runs
        /// along the bottom, each with a gap around it. Anchored to both sides as the designer has them, Options and
        /// Advanced each lost all of what the screen was narrower than the designer's, so Options could shrink to
        /// nothing, and on a wider screen grew into Advanced.
        /// </summary>
        private void LayOutBoxes()
        {
            const int gap = 6;
            SuspendLayout();

            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(gap),
                Margin = new Padding(0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, groupBox3.Width + gap * 2));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(groupBox3.Height, groupBox4.Height) + gap * 2));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, groupBox2.Height + gap * 2));

            foreach (var box in new[] {groupBox1, groupBox2, groupBox3, groupBox4})
            {
                Controls.Remove(box);
                box.Dock = DockStyle.Fill;
                box.Margin = new Padding(gap);
            }

            table.Controls.Add(groupBox1, 0, 0);
            table.SetColumnSpan(groupBox1, 2);
            table.Controls.Add(groupBox3, 0, 1);
            table.Controls.Add(groupBox4, 1, 1);
            table.Controls.Add(groupBox2, 0, 2);
            table.SetColumnSpan(groupBox2, 2);
            Controls.Add(table);

            ResumeLayout(true);
        }

#endif

        /// <summary>
        /// Loads saved locations from Settings
        /// </summary>
        private void LoadSavedLocations()
        {
            _savedLocations.Clear();
            string json = Settings.Instance.GetString("sitl_saved_locations", "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    var locations = JsonConvert.DeserializeObject<List<SITLLocation>>(json);
                    if (locations != null)
                        _savedLocations = locations;
                }
                catch (Exception ex)
                {
                    log.Error("Failed to load saved SITL locations", ex);
                }
            }
        }

        /// <summary>
        /// Saves locations to Settings
        /// </summary>
        private void SaveLocations()
        {
            try
            {
                string json = JsonConvert.SerializeObject(_savedLocations);
                Settings.Instance["sitl_saved_locations"] = json;
            }
            catch (Exception ex)
            {
                log.Error("Failed to save SITL locations", ex);
            }
        }

        private static string LocationId(SITLLocation location)
        {
#if !LIB
            if (location is PresetLocation preset)
                return preset.Id;
#endif
            return ReferenceEquals(location, ApolloXIFieldLocation) ? ApolloXIFieldId : "custom:" + location.Name;
        }

        private static bool IsValidCoordinates(double lat, double lng) =>
            lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180;

        private void PopulateLocationDropdown(SITLLocation selected = null)
        {
            var locations = new List<SITLLocation> { ApolloXIFieldLocation };
            locations.AddRange(_savedLocations.Where(location =>
                location != null && !string.IsNullOrWhiteSpace(location.Name) &&
                !location.Name.Equals(ApolloXIFieldLocation.Name, StringComparison.OrdinalIgnoreCase) &&
                IsValidCoordinates(location.Lat, location.Lng) &&
                location.Heading >= NUM_heading.Minimum && location.Heading <= NUM_heading.Maximum));

#if !LIB
            filteredSelection = null;
            if (locationCategory != null)
            {
                var category = (LocationCategory)locationCategory.SelectedIndex;
                locations.InsertRange(1, ChinaPresets.OrderByDescending(preset => preset.LatestCompetitionYear));
                if (category != LocationCategory.All)
                {
                    locations.RemoveAll(location => GetLocationCategory(location) != category);
                    // Browsing another category must leave the active origin selected.
                    if (selected != null && !locations.Contains(selected))
                    {
                        locations.Insert(0, selected);
                        filteredSelection = selected;
                    }
                }
            }
#endif
            cmb_location.Items.Clear();
            cmb_location.Items.Add(UsesEnhancedChinese
                ? "请选择仿真地点"
                : UiText.Translate("Please set a valid home location on the map first."));
            foreach (var location in locations)
                cmb_location.Items.Add(location);
            cmb_location.SelectedIndex = selected != null && cmb_location.Items.Contains(selected)
                ? cmb_location.Items.IndexOf(selected)
                : 0;
            UpdateRemoveButtonState();
        }

#if !LIB
        private static LocationCategory GetLocationCategory(SITLLocation location) =>
            location is PresetLocation preset ? preset.Category : LocationCategory.OriginalAndCustom;
#endif

        private void cmb_location_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateRemoveButtonState();
#if !LIB
            locationNameTip?.SetToolTip(cmb_location, cmb_location.SelectedItem is SITLLocation location ? location.Name : null);
#endif
        }

        private void LocationSelectionCommitted(object sender, EventArgs e)
        {
            CancelLocationSearch();
            if (cmb_location.SelectedItem is SITLLocation location)
            {
                SetNamedHome(location);
            }
            else
            {
                ClearHome();
                Settings.Instance[SelectedLocationKey] = "";
            }
        }

        private void SetNamedHome(SITLLocation location, bool persist = true)
        {
            NUM_heading.Value = location.Heading;
            SetHome(new PointLatLng(location.Lat, location.Lng), true);
            if (persist)
                Settings.Instance[SelectedLocationKey] = LocationId(location);
        }

        private void SetManualHome(PointLatLng position, bool zoom)
        {
            CancelLocationSearch();
            SetHome(position, zoom);
            cmb_location.SelectedIndex = 0;
            Settings.Instance[SelectedLocationKey] = "";
        }

        private void SetHome(PointLatLng position, bool zoom)
        {
            EnsureHomeOverlay();
            if (homemarker == null)
            {
                homemarker = new GMapMarkerWP(position, "H");
                markeroverlay.Markers.Add(homemarker);
            }
            else
            {
                homemarker.Position = position;
            }
            if (zoom)
            {
                myGMAP1.Position = position;
                myGMAP1.Zoom = 17;
            }
            myGMAP1.Invalidate();
        }

        private void ClearHome()
        {
            if (homemarker != null)
                markeroverlay.Markers.Remove(homemarker);
            homemarker = null;
            myGMAP1.Invalidate();
        }

        private void EnsureHomeOverlay()
        {
            if (markeroverlay == null)
            {
                markeroverlay = new GMapOverlay("markers");
                myGMAP1.Overlays.Add(markeroverlay);
            }
        }

        private bool TryGetLaunchHome(out PointLatLng position, out int heading)
        {
            heading = (int)NUM_heading.Value;
            position = homemarker == null ? default(PointLatLng) : homemarker.Position;
            if (homemarker != null)
                return true;
            CustomMessageBox.Show(Strings.Invalid_home_location);
            return false;
        }

        /// <summary>
        /// Checks if a point is visible on the map
        /// </summary>
        private bool IsPointOnScreen(PointLatLng point)
        {
            var localPoint = myGMAP1.FromLatLngToLocal(point);
            return localPoint.X >= 0 && localPoint.X <= myGMAP1.Width &&
                   localPoint.Y >= 0 && localPoint.Y <= myGMAP1.Height;
        }

        /// <summary>
        /// Event handler for Add Location button - saves current marker position as custom location
        /// </summary>
        private void addCustomLoc_Click(object sender, EventArgs e)
        {
            // An unset home is not implicitly the map center.
            PointLatLng currentPos;
            if (homemarker == null)
            {
                CustomMessageBox.Show(UiText.Translate("Please set a valid home location on the map first."), UiText.Translate("Invalid Location"));
                return;
            }

            currentPos = homemarker.Position;
            if (!IsPointOnScreen(currentPos))
            {
                if (CustomMessageBox.Show(UiText.Translate("Place home at map center?"), UiText.Translate("Home Off Screen"), MessageBoxButtons.YesNo) == (int)DialogResult.Yes)
                {
                    currentPos = myGMAP1.Position;
                }
                else
                {
                    return;
                }
            }

            if (!IsValidCoordinates(currentPos.Lat, currentPos.Lng))
            {
                CustomMessageBox.Show(UiText.Translate("Please set a valid home location on the map first."), UiText.Translate("Invalid Location"));
                return;
            }

            // Ask for location name
            string locationName = "";
            if (InputBox.Show(UiText.Translate("Save Location"), UiText.Translate("Enter a name for this location:"), ref locationName) != DialogResult.OK)
                return;

            if (string.IsNullOrWhiteSpace(locationName))
            {
                CustomMessageBox.Show(UiText.Translate("Location name cannot be empty."), UiText.Translate("Invalid Name"));
                return;
            }

            // Don't allow overwriting Apollo XI Field
            if (locationName.Equals(ApolloXIFieldLocation.Name, StringComparison.OrdinalIgnoreCase))
            {
                CustomMessageBox.Show(UiText.Translate("Cannot overwrite the default Apollo XI Field location."), UiText.Translate("Invalid Name"));
                return;
            }

            // Ask for heading
            int heading = (int)NUM_heading.Value;
            if (InputBox.Show(UiText.Translate("Heading"), UiText.Translate("Enter the heading (0-360):"), ref heading) != DialogResult.OK)
                return;

            heading = Math.Max(0, Math.Min(360, heading));

            // Remove existing location with same name (if any)
            _savedLocations.RemoveAll(l => l != null && string.Equals(l.Name, locationName, StringComparison.OrdinalIgnoreCase));

            // Create and save the new location
            var newLocation = new SITLLocation(locationName, currentPos.Lat, currentPos.Lng, heading);
            _savedLocations.Add(newLocation);
            SaveLocations();

#if !LIB
            if (locationCategory != null)
                locationCategory.SelectedIndex = (int)LocationCategory.OriginalAndCustom;
#endif
            PopulateLocationDropdown(newLocation);
            SetNamedHome(newLocation);

            CustomMessageBox.Show(UiText.Format($"Location '{locationName}' saved successfully."), UiText.Translate("Location Saved"));

            // Update remove button state
            UpdateRemoveButtonState();
        }

        /// <summary>
        /// Event handler for Remove Location button - removes the selected custom location
        /// </summary>
        private void removeCustomLoc_Click(object sender, EventArgs e)
        {
            if (cmb_location.SelectedItem is SITLLocation location && _savedLocations.Contains(location))
            {
                if (CustomMessageBox.Show(UiText.Format($"Remove location '{location.Name}'?"), UiText.Translate("Confirm Remove"), MessageBoxButtons.YesNo) != (int)DialogResult.Yes)
                    return;

                _savedLocations.Remove(location);
                SaveLocations();
                Settings.Instance[SelectedLocationKey] = "";
                ClearHome();
                PopulateLocationDropdown();
            }
        }

        private void UpdateRemoveButtonState()
        {
            removeCustomLoc.Enabled = cmb_location.SelectedItem is SITLLocation location &&
                                      _savedLocations.Contains(location);
        }

        private CancellationTokenSource locationSearchRequest;
        private string locationSearchIdleText;

        // A single number can be a postal code. Require a coordinate separator, pair, or direction.
        private static readonly Regex CoordinateSearch = new Regex(
            @"\A(?=[\s\S]*(?:[,，;；°'′""″:]|\d\s*[NSEW](?![a-z0-9+-])|\d\s+[+\-−]?[\d.]))" +
            @"(?=[\s\S]*(?:\d|NaN|Infinity|∞))" +
            @"(?:[\d\s+.,，;；\-−°'′""″:∞]|E(?=[+-]?\d)|[NSEW](?![a-z])|NaN|Infinity)+\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static bool TryParseSearchCoordinates(string text, out PointLatLng point)
        {
            point = default(PointLatLng);
            var parts = text.Split(',');
            const NumberStyles decimalDegrees = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
            if (parts.Length != 2 ||
                !double.TryParse(parts[0].Trim(), decimalDegrees, CultureInfo.InvariantCulture, out var latitude) ||
                !double.TryParse(parts[1].Trim(), decimalDegrees, CultureInfo.InvariantCulture, out var longitude) ||
                !(latitude >= -90 && latitude <= 90 && longitude >= -180 && longitude <= 180))
                return false;

            point = new PointLatLng(latitude, longitude);
            return true;
        }

        private void RestoreLocationSearchButton()
        {
            if (locationSearchIdleText == null)
                return;

            findLoc.Text = locationSearchIdleText;
            locationSearchIdleText = null;
        }

        private void CancelLocationSearch()
        {
            locationSearchRequest?.Cancel();
            RestoreLocationSearchButton();
        }

        private async void findLoc_Click(object sender, EventArgs e)
        {
            // Invalidate the previous request before the modal dialog pumps UI events.
            CancelLocationSearch();
            using (var request = new CancellationTokenSource())
            {
                locationSearchRequest = request;
                try
                {
                    string title = UiText.Translate("Find Location");
                    string place = "";
                    // Share the coordinate hint with both Simplified Chinese options.
                    var promptCulture = CultureInfo.CurrentUICulture;
                    if (promptCulture.Name == "zh-Hans")
                        promptCulture = CultureInfo.GetCultureInfo("zh-CN");
                    var resources = new ComponentResourceManager(typeof(SITL));
                    var prompt = resources.GetString("findLocPrompt.Text", promptCulture);
                    if (InputBox.Show(title, prompt, ref place) != DialogResult.OK ||
                        string.IsNullOrWhiteSpace(place) || request.IsCancellationRequested)
                        return;

                    if (CoordinateSearch.IsMatch(place))
                    {
                        if (TryParseSearchCoordinates(place, out var coordinates))
                            SetManualHome(coordinates, true);
                        else
                            CustomMessageBox.Show(UiText.Translate("Enter decimal degrees as latitude, longitude with a comma. Latitude must be from -90 to 90 and longitude from -180 to 180."), title);
                        return;
                    }

                    locationSearchIdleText = findLoc.Text;
                    findLoc.Text = UiText.Translate("Searching...");
                    await SearchLocation(place, title, request.Token);
                }
                finally
                {
                    if (ReferenceEquals(locationSearchRequest, request))
                        locationSearchRequest = null;
                }
            }
        }

        private async Task SearchLocation(string place, string title, CancellationToken cancellationToken)
        {
            PointLatLng? point = null;
            var status = GeoCoderStatusCode.Unknow;
            try
            {
                (point, status) = await Task.Run(() =>
                {
                    var result = GMap.NET.MapProviders.GMapProviders.OpenStreetMap.GetPoint(place, out var resultStatus, cancellationToken);
                    return (result, resultStatus);
                }, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                log.Error(ex);
            }

            if (IsDisposed || Disposing || cancellationToken.IsCancellationRequested)
                return;

            RestoreLocationSearchButton();
            if (status == GeoCoderStatusCode.G_GEO_SUCCESS && point.HasValue)
                SetManualHome(point.Value, true);
            else if (status == GeoCoderStatusCode.G_GEO_UNKNOWN_ADDRESS || status == GeoCoderStatusCode.G_GEO_SUCCESS)
                CustomMessageBox.Show(UiText.Translate("No matching location was found."), title);
            else
                CustomMessageBox.Show(UiText.Translate("The location search service could not complete the request."), title);
        }

        public void Activate()
        {
            myGMAP1.MapProvider = GCSViews.FlightData.mymap.MapProvider;
            myGMAP1.MaxZoom = 22;
            myGMAP1.DisableFocusOnMouseEnter = true;
            EnsureHomeOverlay();

            // Keep a map-click/search home when revisiting the SITL tab.
            if (homemarker == null)
            {
                var savedId = Settings.Instance.GetString(SelectedLocationKey, null);
                var namedItems = cmb_location.Items.OfType<SITLLocation>();
                SITLLocation selected;
                if (savedId == null)
                {
                    // The old name setting conflates automatic and explicit Woodley selection.
                    var legacy = Settings.Instance.GetString("sitl_last_location", "");
                    var matches = namedItems.Where(item => _savedLocations.Contains(item) && item.Name == legacy).ToArray();
                    selected = matches.Length == 1 ? matches[0] : null;
                }
                else
                {
                    var matches = namedItems.Where(item => LocationId(item) == savedId).ToArray();
                    selected = matches.Length == 1 ? matches[0] : null;
                }

                if (selected != null)
                {
                    cmb_location.SelectedItem = selected;
                    SetNamedHome(selected, false);
                }
                else
                {
                    myGMAP1.Position = GCSViews.FlightData.mymap.Position;
                    myGMAP1.Zoom = GCSViews.FlightData.mymap.Zoom;
                }
            }
            UpdateRemoveButtonState();

            Utilities.ThemeManager.ApplyThemeTo(this);

            MissionPlanner.Utilities.Tracking.AddPage(this.GetType().ToString(), this.Text);
        }

        private async void pictureBoxplane_Click(object sender, EventArgs e)
        {

            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            try
            {
                var exepath = CheckandGetSITLImage("ArduPlane.elf");
                if (exepath == null) return;
                StartSITL(exepath, "plane",
                    BuildHomeLocation(position, heading, await HomeAltitudeAsync(position)), "",
                    (int) num_simspeed.Value);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to download and start sitl\n") + ex.ToString());
            }
        }

        private async void quadPlaneCard_Click(object sender, EventArgs e)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            try
            {
                int speed = (int) num_simspeed.Value;
                bool allowDownload = cmb_version.SelectedValue is APFirmware.RELEASE_TYPES;
                var exepath = CheckandGetSITLImage("ArduPlane.elf", out var channel, requireSelectedVersion: true);
                if (exepath == null)
                    return;
                if (!File.Exists(exepath))
                {
                    CustomMessageBox.Show(Strings.Failed_to_download_the_SITL_image, Strings.ERROR);
                    return;
                }

                var defaults = await GetQuadPlaneDefaults(exepath, allowDownload);
                StartSITL(exepath, "quadplane",
                    BuildHomeLocation(position, heading, await HomeAltitudeAsync(position)), "",
                    speed, requiredDefaults: defaults, quadPlaneChannel: channel);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to download and start sitl\n") + ex.Message, Strings.ERROR);
            }
        }

        private static readonly Regex ArduPlaneRevision = new Regex(
            @"ArduPlane V[0-9]+\.[0-9]+\.[0-9]+[-A-Za-z0-9.]* \(([0-9a-fA-F]{7,40})\)");

        internal static string ReadQuadPlaneRevision(string executable)
        {
            // Official SITL executables include the ArduPlane startup banner and its Git revision.
            using (var reader = new StreamReader(executable, System.Text.Encoding.ASCII, false))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    Match match = ArduPlaneRevision.Match(line);
                    if (match.Success)
                        return match.Groups[1].Value.ToLowerInvariant();
                }
            }
            return null;
        }

        private async Task<string> GetQuadPlaneDefaults(string executable, bool allowDownload)
        {
            string revision = ReadQuadPlaneRevision(executable);
            if (revision == null)
                throw new InvalidDataException(UiText.Translate("Could not identify the ArduPlane SITL revision."));

            string directory = Path.Combine(sitldirectory, "quadplane-defaults", revision);
            string defaults = Path.Combine(directory, "quadplane.parm");
            if (File.Exists(defaults) && new FileInfo(defaults).Length > 0)
                return defaults;

            if (allowDownload)
            {
                Directory.CreateDirectory(directory);
                string url = "https://raw.githubusercontent.com/ArduPilot/ardupilot/" + revision +
                    "/Tools/autotest/default_params/quadplane.parm";
                if (await Download.getFilefromNetAsync(url, defaults).ConfigureAwait(false) &&
                    File.Exists(defaults) && new FileInfo(defaults).Length > 0)
                    return defaults;
            }

            throw new InvalidDataException(UiText.Translate("The matching QuadPlane defaults are unavailable.") +
                " (" + revision + ")");
        }

        private async void pictureBoxrover_Click(object sender, EventArgs e)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            try
            {
                var exepath = CheckandGetSITLImage("ArduRover.elf");
                if (exepath == null) return;
                StartSITL(exepath, "rover",
                    BuildHomeLocation(position, heading, await HomeAltitudeAsync(position)), "",
                    (int) num_simspeed.Value);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to download and start sitl\n") + ex.ToString());
            }
        }

        private async void pictureBoxquad_Click(object sender, EventArgs e)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            try
            {
                var exepath = CheckandGetSITLImage("ArduCopter.elf");
                if (exepath == null) return;
                StartSITL(exepath, "+",
                    BuildHomeLocation(position, heading, await HomeAltitudeAsync(position)), "",
                    (int) num_simspeed.Value, isCopter: true);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to download and start sitl\n") + ex.ToString());
            }
        }

        private async void pictureBoxheli_Click(object sender, EventArgs e)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            try
            {
                var exepath = CheckandGetSITLImage("ArduHeli.elf");
                if (exepath == null) return;
                StartSITL(exepath, "heli",
                    BuildHomeLocation(position, heading, await HomeAltitudeAsync(position)), "",
                    (int) num_simspeed.Value);
            }
            catch (Exception ex)
            {
                CustomMessageBox.Show(UiText.Translate("Failed to download and start sitl\n") + ex.ToString());
            }
        }

        string BuildHomeLocation(PointLatLng homelocation, int heading, double altitude)
        {
            return String.Format("{0},{1},{2},{3}", homelocation.Lat.ToString(CultureInfo.InvariantCulture), homelocation.Lng.ToString(CultureInfo.InvariantCulture),
                altitude.ToString("0.##", CultureInfo.InvariantCulture), heading.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Home altitude when there is no elevation data for the home point.</summary>
        const double FallbackHomeAltitude = 10;

        /// <summary>
        /// Ground height (MSL) at the home point for SITL's --home. The simulated vehicle starts on the ground at this
        /// altitude and terrain readings such as terr_curalt compare it with SRTM, so a fixed altitude put home far above
        /// or below the real ground (issue #28). A cell that is still downloading gets a few seconds; with no elevation
        /// data for the point at all (e.g. air-gapped) home falls back to <see cref="FallbackHomeAltitude"/>.
        /// </summary>
        static async Task<double> HomeAltitudeAsync(PointLatLng home)
        {
            var deadline = DateTime.Now.AddSeconds(10);
            while (true)
            {
                // GeoTIFF/DTED/SRTM; loading a cell from disk takes a moment, so off the UI thread.
                var alt = await Task.Run(() => srtm.getAltitude(home.Lat, home.Lng)).ConfigureAwait(true);
                if (alt.currenttype == srtm.tiletype.valid || alt.currenttype == srtm.tiletype.ocean)
                    return alt.alt;

                short[,] cell;
                if (srtm.GetCell(home.Lat, home.Lng, out cell) != srtm.CellStatus.Pending || DateTime.Now > deadline)
                    return FallbackHomeAltitude;

                await Task.Delay(250).ConfigureAwait(true);
            }
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int chmod(string pathname, int mode);

        // user permissions
        const int S_IRUSR = 0x100;
        const int S_IWUSR = 0x80;
        const int S_IXUSR = 0x40;

        // group permission
        const int S_IRGRP = 0x20;
        const int S_IWGRP = 0x10;
        const int S_IXGRP = 0x8;

        // other permissions
        const int S_IROTH = 0x4;
        const int S_IWOTH = 0x2;
        const int S_IXOTH = 0x1;

        /// <summary>
        /// Try BundlePath first, then arm manifest, then cygwin on server. The cygwin build and its libraries come in
        /// a window showing the download's progress (DownloadDialog); null when that is canceled or fails.
        /// </summary>
        /// <param name="filename"></param>
        /// <returns></returns>
        private string CheckandGetSITLImage(string filename)
            => CheckandGetSITLImage(filename, out _);

        private string CheckandGetSITLImage(string filename, out string channel, bool requireSelectedVersion = false)
        {
            channel = null;
            // Snapshot the choice before the progress dialog processes UI events.
            Settings.Instance["sitl_download_version"] = cmb_version.SelectedIndex.ToString();
            var release = cmb_version.SelectedValue as APFirmware.RELEASE_TYPES?;

            if (BundledPath != "")
            {
                // An installed bundle has no official source channel. For the
                // fixed 4+1 card it remains available in Skip Download mode.
                if (requireSelectedVersion && release.HasValue)
                    return "";

                filename = filename.Replace(".elf", "");
                var file = filename;
                if (requireSelectedVersion && File.Exists(Path.Combine(BundledPath, file)))
                    return Path.Combine(BundledPath, file);
                if (!File.Exists(BundledPath + System.IO.Path.DirectorySeparatorChar + file))
                {
                    string[] checks = new string[] { "{0}", "{0}.exe", "lib{0}.so", "{0}.so", "{0}.elf" };

                    foreach (var template in checks)
                    {
                        file = String.Format(template, filename);
                        log.Info("try path " + BundledPath + System.IO.Path.DirectorySeparatorChar + file);
                        if (File.Exists(BundledPath + System.IO.Path.DirectorySeparatorChar + file))
                        {
                            return BundledPath + System.IO.Path.DirectorySeparatorChar + file;
                        }
                        file = file.ToLower();
                        log.Info("try path " + BundledPath + System.IO.Path.DirectorySeparatorChar + file);
                        if (File.Exists(BundledPath + System.IO.Path.DirectorySeparatorChar + file))
                        {
                            return BundledPath + System.IO.Path.DirectorySeparatorChar + file;
                        }
                    }
                }

                return "";
            }

            var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            string platform = isWindows ? "windows" : GetLinuxSITLPlatform();
            string imageName = Path.GetFileNameWithoutExtension(filename) + (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "" : ".exe");
            string lastChannelSetting = "sitl_cached_" + platform + "_" + imageName;
            if (!release.HasValue)
            {
                // Preserve offline use of a previously downloaded image. Older
                // installs and manual binaries still have the original location.
                if (platform != null && Enum.TryParse(Settings.Instance[lastChannelSetting], out APFirmware.RELEASE_TYPES cached) &&
                    SITLChannelName(cached) != null)
                {
                    var source = isWindows ? GetWindowsSITLSource(filename, cached) : null;
                    if (!isWindows || source != null)
                    {
                        var path = Path.Combine(SITLDownloadDirectory(sitldirectory, platform, cached, source), imageName);
                        if (CanUseSITLSkipCache(path, filename, platform, SITLChannelName(cached), source))
                        {
                            channel = SITLChannelName(cached);
                            return path;
                        }
                    }
                }

                return Path.Combine(sitldirectory, imageName);
            }

            var selectedChannel = SITLChannelName(release.Value);
            if (platform == null || selectedChannel == null)
                return "";

            var windowsSource = isWindows ? GetWindowsSITLSource(filename, release.Value) : null;
            if (isWindows && windowsSource == null)
                return "";

            var directory = SITLDownloadDirectory(sitldirectory, platform, release.Value, windowsSource);
            string image = Path.Combine(directory, imageName);
            Directory.CreateDirectory(directory);

            if (isWindows)
            {
                // Existing sessions must not hold files open during a refresh.
                try
                {
                    simulator.ForEach(process =>
                    {
                        try { process.Kill(); }
                        catch { }
                    });
                }
                catch { }

                image = DownloadWindowsSITLImage(windowsSource, filename, image);
            }
            else
            {
                string cacheKey = LinuxSITLCacheKey(platform, selectedChannel, imageName);
                APFirmware.GetList();
                if (APFirmware.Manifest?.Firmware == null)
                {
                    if (!Download.HasVerifiedSITLFile(image, cacheKey))
                        return "";
                }
                else
                {
                    var firmware = APFirmware.GetOptions(new DeviceInfo { board = "", hardwareid = "" },
                        release, LinuxSITLVehicleType(filename)).FirstOrDefault(item => item.Platform == platform &&
                            string.Equals(item.Format, "ELF", StringComparison.OrdinalIgnoreCase));
                    // A reachable manifest without this build is a definitive miss.
                    if (firmware == null || !Download.GetVerifiedSITLFileAsync(firmware.Url, image, cacheKey,
                            CancellationToken.None, TimeSpan.FromSeconds(30)).GetAwaiter().GetResult())
                        return "";
                }
                try
                {
                    int mode = S_IRUSR | S_IXUSR | S_IWUSR | S_IRGRP | S_IXGRP | S_IROTH | S_IXOTH;
                    chmod(image, mode);
                }
                catch (Exception ex)
                {
                    log.Error(ex);
                }
            }

            if (!string.IsNullOrEmpty(image))
            {
                Settings.Instance[lastChannelSetting] = release.Value.ToString();
                channel = selectedChannel;
            }

            return image;
        }

        internal static string SITLChannelName(APFirmware.RELEASE_TYPES release)
        {
            switch (release)
            {
                case APFirmware.RELEASE_TYPES.DEV: return "dev";
                case APFirmware.RELEASE_TYPES.BETA: return "beta";
                case APFirmware.RELEASE_TYPES.OFFICIAL: return "stable";
                default: return null;
            }
        }

        private Uri GetWindowsSITLSource(string filename, APFirmware.RELEASE_TYPES release)
        {
            if (release == APFirmware.RELEASE_TYPES.DEV) return sitlmasterurl;
            if (release == APFirmware.RELEASE_TYPES.BETA) return sitlbetaurl;
            if (release != APFirmware.RELEASE_TYPES.OFFICIAL) return null;

            switch (Path.GetFileNameWithoutExtension(filename).ToLowerInvariant())
            {
                case "arducopter":
                case "arduheli": return sitlcopterstableurl;
                case "ardurover": return sitlroverstableurl;
                case "arduplane": return sitlplanestableurl;
                default: return null;
            }
        }

        internal static string SITLDownloadDirectory(string root, string platform, APFirmware.RELEASE_TYPES release,
            Uri windowsSource = null)
        {
            var directory = Path.Combine(root, "download-cache", platform, SITLChannelName(release));
            // The Windows stable families come from separate build directories, including their DLLs.
            return windowsSource != null && release == APFirmware.RELEASE_TYPES.OFFICIAL
                ? Path.Combine(directory, windowsSource.Segments.Last().TrimEnd('/')) : directory;
        }

        private static string GetLinuxSITLPlatform()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux)) return null;
            switch (RuntimeInformation.OSArchitecture)
            {
                case Architecture.X64: return "SITL_x86_64_linux_gnu";
                case Architecture.Arm:
                case Architecture.Arm64: return "SITL_arm_linux_gnueabihf";
                default: return null;
            }
        }

        private static APFirmware.MAV_TYPE LinuxSITLVehicleType(string filename)
        {
            switch (Path.GetFileNameWithoutExtension(filename).ToLowerInvariant())
            {
                case "arduplane": return APFirmware.MAV_TYPE.FIXED_WING;
                case "ardurover": return APFirmware.MAV_TYPE.GROUND_ROVER;
                case "arduheli": return APFirmware.MAV_TYPE.HELICOPTER;
                default: return APFirmware.MAV_TYPE.Copter;
            }
        }

        private static readonly string[] WindowsSITLRuntimeFiles =
        {
            "cygatomic-1.dll",
            "cyggcc_s-1.dll",
            "cyggcc_s-seh-1.dll",
            "cyggomp-1.dll",
            "cygiconv-2.dll",
            "cygintl-8.dll",
            "cygquadmath-0.dll",
            "cygssp-0.dll",
            "cygstdc++-6.dll",
            "cygwin1.dll"
        };

        private static string LinuxSITLCacheKey(string platform, string channel, string imageName)
            => platform + "/" + channel + "/" + imageName;

        private static bool CanUseSITLSkipCache(string path, string filename, string platform, string channel, Uri source)
        {
            if (!File.Exists(path))
                return false;

            // Explicit Skip still supports legacy files. A managed receipt must match its cache.
            if (!Download.SITLFileHasReceipt(path))
                return true;

            if (source == null)
                return Download.HasVerifiedSITLFile(path, LinuxSITLCacheKey(platform, channel, Path.GetFileName(path)));

            var directory = Path.GetDirectoryName(path);
            return Download.HasVerifiedSITLFile(path, filename, new Uri(source, filename)) &&
                   WindowsSITLRuntimeFiles.All(name =>
                       Download.HasVerifiedSITLFile(Path.Combine(directory, name), name, new Uri(source, name)));
        }

        private string DownloadWindowsSITLImage(Uri baseUri, string filename, string image)
        {
            var download = new VerifiedSitlDownload(baseUri, filename, image);
            using (var dialog = new DownloadDialog("SITL", download))
                dialog.ShowDialog(FindForm());

            // A failure remains visible in the dialog. Neither failure nor cancel starts the simulator.
            return download.State == FileSetDownload.Stage.Done ? image : null;
        }

        // Use the upstream progress window, but only reuse a file if its source and verified receipt
        // match the selected channel. A generic offline fallback to an arbitrary local file is unsafe here.
        private sealed class VerifiedSitlDownload : IDownloadProgress
        {
            private readonly Uri source;
            private readonly string filename, image;
            private long done, currentDone, currentSize;
            private volatile int filesDone;
            private volatile string current;
            private volatile FileSetDownload.Stage state = FileSetDownload.Stage.Checking;

            internal VerifiedSitlDownload(Uri source, string filename, string image)
            {
                this.source = source;
                this.filename = filename;
                this.image = image;
            }

            public FileSetDownload.Stage State => state;
            public string CheckingLine => UiText.Translate("Downloading sitl software");
            public string Error { get; private set; }
            public string Current => current;
            public long CurrentDone => Interlocked.Read(ref currentDone);
            public long CurrentSize => Interlocked.Read(ref currentSize);
            public long Done => Interlocked.Read(ref done);
            public int FilesDone => filesDone;
            public int FilesToGet => WindowsSITLRuntimeFiles.Length + 1;

            // The verified GET can reuse a cached file without transferring its body. No aggregate
            // length is known up front, so count the files and the fraction of the one being fetched.
            public long Total => state == FileSetDownload.Stage.Done ? Done : 0;
            public int Percent
            {
                get
                {
                    if (state == FileSetDownload.Stage.Checking)
                        return -1;
                    if (state == FileSetDownload.Stage.Done)
                        return 100;
                    long size = CurrentSize;
                    int part = size > 0 ? FileSetDownload.PercentOf(CurrentDone, size) : 0;
                    return Math.Min(99, (FilesDone * 100 + part) / FilesToGet);
                }
            }

            public Task RunAsync(CancellationToken cancel)
            {
                // Keep disk verification and cache publication off the UI thread as well as network I/O.
                return Task.Run(async () =>
                {
                    try
                    {
                        var directory = Path.GetDirectoryName(image);
                        foreach (var name in new[] { filename }.Concat(WindowsSITLRuntimeFiles))
                        {
                            cancel.ThrowIfCancellationRequested();
                            var path = Path.Combine(directory, name);
                            if (name == filename)
                                path = image; // the Windows .elf is installed as an .exe

                            current = name;
                            state = FileSetDownload.Stage.Downloading;
                            long before = Done;
                            bool ok = await Download.GetVerifiedSITLFileAsync(new Uri(source, name), path, name,
                                cancel, progress: (received, size) =>
                                {
                                    Interlocked.Exchange(ref currentSize, size ?? 0);
                                    Interlocked.Exchange(ref currentDone, received);
                                    Interlocked.Exchange(ref done, before + received);
                                }).ConfigureAwait(false);
                            cancel.ThrowIfCancellationRequested();
                            if (!ok)
                            {
                                Error = Strings.Failed_to_download_the_SITL_image + " " + name;
                                state = FileSetDownload.Stage.Failed;
                                return;
                            }

                            Interlocked.Exchange(ref currentDone, 0);
                            Interlocked.Exchange(ref currentSize, 0);
                            filesDone++;
                        }

                        current = null;
                        state = FileSetDownload.Stage.Done;
                    }
                    catch (OperationCanceledException) when (cancel.IsCancellationRequested)
                    {
                        state = FileSetDownload.Stage.Canceled;
                    }
                    catch (Exception ex)
                    {
                        log.Error(ex);
                        Error = ex.Message;
                        state = FileSetDownload.Stage.Failed;
                    }
                });
            }
        }

        private async Task<string> GetLegacyDefaultConfig(string model)
        {
            if (await Download.getFilefromNetAsync(
                    "https://raw.githubusercontent.com/ArduPilot/ardupilot/master/Tools/autotest/sim_vehicle.py",
                    sitldirectory + "sim_vehicle.py").ConfigureAwait(false) || File.Exists(sitldirectory + "sim_vehicle.py"))
            {
                var matches = default_params_regex.Matches(File.ReadAllText(sitldirectory + "sim_vehicle.py"));

                foreach (Match match in matches)
                {
                    if (match.Groups[1].Value.ToLower().Equals(model))
                    {
                        if (await Download.getFilefromNetAsync(
                                "https://raw.githubusercontent.com/ArduPilot/ardupilot/master/Tools/autotest/" +
                                match.Groups[2].Value.ToString(),
                                sitldirectory + match.Groups[2].Value.ToString()).ConfigureAwait(false) || File.Exists(sitldirectory + match.Groups[2].Value.ToString()))
                            return sitldirectory + match.Groups[2].Value.ToString();
                    }
                }
            }

            return "";
        }

        // The menu uses a lower-case x; the ArduCopter catalog key is case-sensitive.
        // Do not normalize the simulator token or the per-model state directory.
        internal static string SitlCopterCatalogKey(string model, bool isCopter)
        {
            return isCopter && model == "x" ? "X" : model;
        }

        private async Task<string> ReadFreshCopterXDefault(string file)
        {
            // A never-used path avoids the downloader's Last-Modified/length cache shortcut.
            var staged = Path.Combine(sitldirectory, Guid.NewGuid().ToString("N") + ".parm");
            try
            {
                if (!await Download.getFilefromNetAsync(
                        "https://raw.githubusercontent.com/ArduPilot/ardupilot/master/Tools/autotest/" + file,
                        staged).ConfigureAwait(false) || !File.Exists(staged))
                    throw new InvalidDataException(UiText.Format($"Copter X: unable to download required SITL defaults {file}. Check the connection and try again."));

                var data = File.ReadAllText(staged);
                if (string.IsNullOrWhiteSpace(data))
                    throw new InvalidDataException(UiText.Format($"Copter X: downloaded SITL defaults are empty: {file}. Check the connection and try again."));
                return data;
            }
            finally
            {
                try { File.Delete(staged); File.Delete(staged + ".new"); }
                catch (IOException ex) { log.Error(ex); }
                catch (UnauthorizedAccessException ex) { log.Error(ex); }
            }
        }

        private async Task<string> BuildCopterXDefaults(JToken files)
        {
            var list = files as JArray ?? new JArray(files);
            if (list.Count == 0)
                throw new InvalidDataException(UiText.Translate("Copter X: the SITL catalog has an empty defaults list."));

            var data = new System.Text.StringBuilder();
            foreach (var token in list)
            {
                if (token.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)token))
                    throw new InvalidDataException(UiText.Translate("Copter X: the SITL catalog contains an invalid defaults entry."));
                data.AppendLine();
                data.Append(await ReadFreshCopterXDefault((string)token).ConfigureAwait(false));
            }

            var temp = Path.GetTempFileName();
            File.WriteAllText(temp, data.ToString());
            return temp;
        }

        private async Task<string> GetDefaultConfig(string model, bool isCopter = false)
        {
            var catalogKey = SitlCopterCatalogKey(model, isCopter);
            var preferCopterCatalog = catalogKey != model;
            if (!preferCopterCatalog)
            {
                var legacyConfig = await GetLegacyDefaultConfig(model).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(legacyConfig))
                    return legacyConfig;
            }

            if (await Download.getFilefromNetAsync(
                    "https://firmware.ardupilot.org/Tools/MissionPlanner/vehicleinfo.py",
                    sitldirectory + "vehicleinfo.py").ConfigureAwait(false) || File.Exists(sitldirectory + "vehicleinfo.py"))
            {
                try
                {
                    cleanupJson(sitldirectory + "vehicleinfo.py");

                    using (Newtonsoft.Json.JsonTextReader reader =
                        new JsonTextReader(File.OpenText(sitldirectory + "vehicleinfo.py")))
                    {
                        JsonSerializer serializer = new JsonSerializer();
                        var obj = (JObject) serializer.Deserialize(reader);

                        if (obj == null)
                            return preferCopterCatalog ? await GetLegacyDefaultConfig(model).ConfigureAwait(false) : "";

                        foreach (var fwtype in obj)
                        {
                            var frames = fwtype.Value["frames"];

                            if (frames == null || (preferCopterCatalog && fwtype.Key != "ArduCopter"))
                                continue;

                            var config = frames[catalogKey];

                            if (config == null)
                                continue;

                            var configs = config["default_params_filename"];

                            if (preferCopterCatalog)
                            {
                                if (configs == null)
                                    throw new InvalidDataException(UiText.Translate("Copter X: the SITL catalog is missing its defaults list."));
                                return await BuildCopterXDefaults(configs).ConfigureAwait(false);
                            }

                            if (configs is JValue)
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(sitldirectory + configs.ToString()));

                                if (await Download.getFilefromNetAsync(
                                        "https://raw.githubusercontent.com/ArduPilot/ardupilot/master/Tools/autotest/" +
                                        configs.ToString(),
                                        sitldirectory + configs.ToString()).ConfigureAwait(false) ||
                                    File.Exists(sitldirectory + configs.ToString()))
                                {
                                    return sitldirectory + configs.ToString();
                                }
                            }

                            string data = "";

                            foreach (var config1 in configs)
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(sitldirectory + config1.ToString()));

                                if (await Download.getFilefromNetAsync(
                                        "https://raw.githubusercontent.com/ArduPilot/ardupilot/master/Tools/autotest/" +
                                        config1.ToString(),
                                        sitldirectory + config1.ToString()).ConfigureAwait(false) ||
                                    File.Exists(sitldirectory + config1.ToString()))
                                {
                                    data += "\r\n" + File.ReadAllText(sitldirectory + config1.ToString());
                                }
                            }

                            var temp = Path.GetTempFileName();
                            File.WriteAllText(temp, data);
                            return temp;
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (preferCopterCatalog && ex is InvalidDataException)
                        throw;
                    log.Error(ex);
                    Console.WriteLine(ex.ToString());
                }
            }
            return preferCopterCatalog ? await GetLegacyDefaultConfig(model).ConfigureAwait(false) : "";
        }

        void cleanupJson(string filename)
        {
            var content = File.ReadAllText(filename);

            var match = BraceMatch(content, '{', '}');

            match = Regex.Replace(match, @"#.*", "");

            match = Regex.Replace(match, @"True", "\"True\"");
            match = Regex.Replace(match, @"False", "\"False\"");

            // ensure any handles are closed
            GC.Collect();

            File.WriteAllText(filename, match);
        }

        static string BraceMatch(string text, char braces, char bracee)
        {
            int level = 0;
            int start = 0;
            int end = 0;

            int index = -1;

            foreach (char c in text)
            {
                index++;
                if (c == braces)
                {
                    if (level == 0)
                        start = index;
                    // opening brace detected
                    level++;
                }

                if (c == bracee)
                {
                    level--;
                    end = index;

                    if (level == 0)
                        return text.Substring(start, end - start + 1);
                }
            }

            return "";
        }

        internal static string BuildSITLArguments(string model, string home, int speedup, string extraargs,
            string commandLine, bool wipe, string defaults, bool fixedModel)
        {
            string vehicle = String.Format("-M{0} -O{1} -s{2}", model, home, speedup);
            string config = string.IsNullOrEmpty(defaults) ? "" : @" --defaults """ + defaults + @"""";
            string options = " " + commandLine + " " + (wipe ? " --wipe " : "");
            return fixedModel
                ? "--serial0 tcp:0 " + extraargs + options + vehicle + config
                : vehicle + " --serial0 tcp:0 " + extraargs + config + options;
        }

        internal static string SITLModelStateDirectory(string root, string model, string channel)
        {
            var directory = Path.Combine(root, model);
            // Leave manual/local runs and all other models at their original paths.
            return string.IsNullOrEmpty(channel) ? directory : Path.Combine(directory, channel);
        }

        private async void StartSITL(string exepath, string model, string homelocation, string extraargs = "", int speedup = 1,
            bool isCopter = false, string requiredDefaults = null, string quadPlaneChannel = null)
        {

            //If we got null, it means that the verison selection box was canceled.
            if (exepath == null) return;

            if (String.IsNullOrEmpty(homelocation))
            {
                CustomMessageBox.Show(Strings.Invalid_home_location, Strings.ERROR);
                return;
            }

            if (!File.Exists(exepath))
            {
                CustomMessageBox.Show(Strings.Failed_to_download_the_SITL_image, Strings.ERROR);
                return;
            }

            // kill old session
            try
            {
                simulator.ForEach(a =>
                {
                    try
                    {
                        a.Kill();
                    }
                    catch { }
                });
            }
            catch
            {
            }

            // The QuadPlane card supplies its own model and versioned defaults.
            if (requiredDefaults == null && cmb_model.Text != "")
                model = cmb_model.Text;

            string config;
            try
            {
                config = requiredDefaults ?? await GetDefaultConfig(model, isCopter);
            }
            catch (InvalidDataException ex)
            {
                if (!isCopter || model != "x")
                    throw;
                CustomMessageBox.Show(ex.Message, Strings.ERROR);
                return;
            }

            string arguments = BuildSITLArguments(model, homelocation, speedup, extraargs,
                txt_cmdline.Text, chk_wipe.Checked, config, requiredDefaults != null);

            string simdir = SITLModelStateDirectory(sitldirectory, model, quadPlaneChannel) + Path.DirectorySeparatorChar;

            Directory.CreateDirectory(simdir);

            string path = Environment.GetEnvironmentVariable("PATH");

            Environment.SetEnvironmentVariable("PATH", sitldirectory + ";" + simdir + ";" + path, EnvironmentVariableTarget.Process);

            Environment.SetEnvironmentVariable("HOME", simdir, EnvironmentVariableTarget.Process);

            ProcessStartInfo exestart = new ProcessStartInfo();
            exestart.FileName = exepath;
            exestart.Arguments = arguments;
            exestart.WorkingDirectory = simdir;
            exestart.WindowStyle = ProcessWindowStyle.Minimized;
            Console.WriteLine("sitl: {0} {1} {2}", exestart.WorkingDirectory, exestart.FileName,
                exestart.Arguments);
            if (RuntimeInformation.OSArchitecture == Architecture.X64 ||
                RuntimeInformation.OSArchitecture == Architecture.X86)
            {
                exestart.UseShellExecute = true;

                try
                {
                    simulator.Add(System.Diagnostics.Process.Start(exestart));
                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show(UiText.Translate("Failed to start the simulator\n") + ex.ToString(), Strings.ERROR);
                    return;
                }
            }
            else
            {

                exestart.UseShellExecute = false;
                exestart.RedirectStandardOutput = true;
                exestart.RedirectStandardError = true;

                try
                {
                    var proc = System.Diagnostics.Process.Start(exestart);
                    simulator.Add(proc);

                    proc.ErrorDataReceived += (sender, args) => { Console.WriteLine("SITL ERR: " + args.Data); };

                    proc.OutputDataReceived += (sender, args) => { Console.WriteLine("SITL: " + args.Data); };

                    proc.Exited += (sender, args) => { Console.WriteLine("SITL EXIT!"); };

                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();

                }
                catch (Exception ex)
                {
                    CustomMessageBox.Show(UiText.Translate("Failed to start the simulator\n") + ex.ToString(), Strings.ERROR);
                    return;
                }
            }

            await Task.Delay(2000);

            MainV2.instance.InvokeIfRequired(() =>
            {
                MainV2.View.ShowScreen(MainV2.View.screens[0].Name);
            });

            var client = new Comms.TcpSerial();

            try
            {
                client.client = new TcpClient("127.0.0.1", 5760);

                MainV2.comPort.BaseStream = client;

                SITLSEND = new UdpClient("127.0.0.1", 5501);

                await Task.Delay(200);

                MainV2.instance.doConnect(MainV2.comPort, "preset", "5760");
            }
            catch
            {
                CustomMessageBox.Show(Strings.Failed_to_connect_to_SITL_instance, Strings.ERROR);
                return;
            }
        }

        static internal void rcinput()
        {
            try
            {
                byte[] rcreceiver = new byte[2 * 8];
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech1), 0, rcreceiver, 0, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech2), 0, rcreceiver, 2, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech3), 0, rcreceiver, 4, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech4), 0, rcreceiver, 6, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech5), 0, rcreceiver, 8, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech6), 0, rcreceiver, 10, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech7), 0, rcreceiver, 12, 2);
                Array.ConstrainedCopy(BitConverter.GetBytes((ushort)MainV2.comPort.MAV.cs.rcoverridech8), 0, rcreceiver, 14, 2);

                SITLSEND.Send(rcreceiver, rcreceiver.Length);
            }
            catch
            {
            }
        }

        private void myGMAP1_OnMarkerEnter(GMapMarker item)
        {
        }

        private void myGMAP1_OnMarkerLeave(GMapMarker item)
        {
        }

        private void myGMAP1_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;

                // Dragging the map
                PointLatLng point = myGMAP1.FromLocalToLatLng(e.X, e.Y);
                double latdif = MouseDownStart.Lat - point.Lat;
                double lngdif = MouseDownStart.Lng - point.Lng;
                try
                {
                    myGMAP1.Position = new PointLatLng(myGMAP1.Position.Lat + latdif, myGMAP1.Position.Lng + lngdif);
                }
                catch { }
            }
        }

        private void myGMAP1_MouseUp(object sender, MouseEventArgs e)
        {
            // Only set marker on click (not drag)
            if (!isDragging && e.Button == MouseButtons.Left)
            {
                SetManualHome(myGMAP1.FromLocalToLatLng(e.X, e.Y), false);
            }
            isDragging = false;
        }

        private void myGMAP1_MouseDown(object sender, MouseEventArgs e)
        {
            MouseDownStart = myGMAP1.FromLocalToLatLng(e.X, e.Y);
            isDragging = false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // the shortcuts are the [KeyboardShortcut] methods below
            if (KeyboardShortcuts.Handle(this, ref msg, keyData))
                return true;

            return base.ProcessCmdKey(ref msg, keyData);
        }

        [KeyboardShortcut(Keys.Control | Keys.S, "Start a swarm of simulated vehicles, each following the one before")]
        private void ShortcutSwarmChain()
        {
            StartSwarmChain();
        }

        [KeyboardShortcut(Keys.Control | Keys.D, "Start a swarm of separate simulated copters")]
        private void ShortcutSwarmSeparate()
        {
            _ = StartSwarmSeperate(Firmwares.ArduCopter2);
        }

        public async Task StartSwarmSeperate(Firmwares firmware)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            var max = 10;

            if (InputBox.Show(UiText.Translate("how many?"), UiText.Translate("how many?"), ref max) != DialogResult.OK)
                return;

            // kill old session
            try
            {
                simulator.ForEach(a =>
                {
                    try
                    {
                        a.Kill();
                    }
                    catch { }
                });
            }
            catch
            {
            }
            string exepath;
            string model = "";
            if (firmware == Firmwares.ArduPlane)
            {
                exepath = CheckandGetSITLImage("ArduPlane.elf");
                model = "plane";
            } else
            if (firmware == Firmwares.ArduRover)
            {
                exepath = CheckandGetSITLImage("ArduRover.elf");
                model = "rover";
            }
            else // (firmware == Firmwares.ArduCopter2)
            {
                exepath = CheckandGetSITLImage("ArduCopter.elf");
                model = "+";
            }

            if (exepath == null)
                return;
            if (!File.Exists(exepath))
            {
                CustomMessageBox.Show(Strings.Failed_to_download_the_SITL_image, Strings.ERROR);
                return;
            }

            var config = await GetDefaultConfig(model);

            max--;

            for (int a = (int)max; a >= 0; a--)
            {
                var extra = " ";

                if (!string.IsNullOrEmpty(config))
                    extra += @" --defaults """ + config + @",identity.parm"" ";
                else
                    extra += @" --defaults ""identity.parm"" ";

                var home = new PointLatLngAlt(position).newpos(heading, a * 4);

                if (max == a)
                {
                    extra += String.Format(
			" -M{4} -s1 --home {3} --instance {0} --serial0 tcp:0 {1} ",
                        a, "", a + 1, BuildHomeLocation(home, heading, await HomeAltitudeAsync(home)), model);
                }
                else
                {
                    extra += String.Format(
			" -M{4} -s1 --home {3} --instance {0} --serial0 tcp:0 {1} ",
			a, "" /*"--serial2 tcpclient:127.0.0.1:" + (5770 + 10 * a)*/, a + 1,
                        BuildHomeLocation(home, heading, await HomeAltitudeAsync(home)), model);
                }

                string simdir = sitldirectory + model + (a + 1) + Path.DirectorySeparatorChar;

                Directory.CreateDirectory(simdir);

                File.WriteAllText(simdir + "identity.parm", String.Format(@"SERIAL0_PROTOCOL=2
SERIAL1_PROTOCOL=2
SYSID_THISMAV={0}
MAV_SYSID={0}
SIM_TERRAIN=0
TERRAIN_ENABLE=0
SCHED_LOOP_RATE=50
SIM_RATE_HZ=400
SIM_DRIFT_SPEED=0
SIM_DRIFT_TIME=0
", a + 1));

                string path = Environment.GetEnvironmentVariable("PATH");

                Environment.SetEnvironmentVariable("PATH", sitldirectory + ";" + simdir + ";" + path,
                    EnvironmentVariableTarget.Process);

                Environment.SetEnvironmentVariable("HOME", simdir, EnvironmentVariableTarget.Process);

                ProcessStartInfo exestart = new ProcessStartInfo();
                exestart.FileName = exepath;
                exestart.Arguments = extra;
                exestart.WorkingDirectory = simdir;
                exestart.WindowStyle = ProcessWindowStyle.Minimized;
                exestart.UseShellExecute = true;

                log.InfoFormat("sitl: {0} {1} {2}", exestart.WorkingDirectory, exestart.FileName,
                                       exestart.Arguments);

                simulator.Add(System.Diagnostics.Process.Start(exestart));

                await Task.Delay(100);
            }

            await Task.Delay(2000);

            MainV2.View.ShowScreen(MainV2.View.screens[0].Name);

            try
            {
                Parallel.For(0, max + 1, (a) =>
                //for (int a = (int)max; a >= 0; a--)
                {
                    var mav = new MAVLinkInterface();

                    var client = new Comms.TcpSerial();
                    try
                    {

                        client.client = new TcpClient("127.0.0.1", 5760 + (10 * (a)));
                    }
                    catch (Exception ex)
                    {
                        return;
                    }

                    mav.BaseStream = client;

                    //SITLSEND = new UdpClient("127.0.0.1", 5501);

                    Thread.Sleep(200);

                    this.BeginInvokeIfRequired(() =>
                    {
                        MainV2.instance.doConnect(mav, "preset", "5760", false);

                        lock (this)
                            MainV2.Comports.Add(mav);

                        try
                        {
                            _ = mav.getParamListMavftpAsync(mav.sysidcurrent, (byte)mav.compidcurrent);
                        }
                        catch
                        {
                        }
                    });
                }
                );

                return;
            }
            catch (Exception ex)
            {
                log.Error(ex);
                CustomMessageBox.Show(Strings.Failed_to_connect_to_SITL_instance +
                                      ex.InnerException?.Message, Strings.ERROR);
                return;
            }
        }

        /// <summary>
        /// Starts a swarm on one link: each vehicle passes the next one's MAVLink on, so they all arrive on the first
        /// one's port and are told apart by system id.
        /// </summary>
        public async void StartSwarmChain(Firmwares firmware = Firmwares.ArduCopter2)
        {
            if (!TryGetLaunchHome(out var position, out var heading))
                return;

            var max = 10;

            if (InputBox.Show(UiText.Translate("how many?"), UiText.Translate("how many?"), ref max) != DialogResult.OK)
                return;

            // kill old session
            try
            {
                simulator.ForEach(a =>
                {
                    try
                    {
                        a.Kill();
                    }
                    catch { }
                });
            }
            catch
            {
            }

            var exepath = CheckandGetSITLImage(firmware == Firmwares.ArduPlane ? "ArduPlane.elf" : "ArduCopter.elf");
            var model = firmware == Firmwares.ArduPlane ? "plane" : "+";

            if (exepath == null)
                return;
            if (!File.Exists(exepath))
            {
                CustomMessageBox.Show(Strings.Failed_to_download_the_SITL_image, Strings.ERROR);
                return;
            }

            var config= await GetDefaultConfig(model);
            max--;

            for (int a = (int)max; a >= 0; a--)
            {
                var extra = " ";

                if (!string.IsNullOrEmpty(config))
                    extra += @" --defaults """ + config + @",identity.parm"" ";
                else
                    extra += @" --defaults ""identity.parm"" ";

                var home = new PointLatLngAlt(position).newpos(heading, a * 4);

                if (max == a)
                {
                    extra += String.Format(
			" -M{4} -s1 --home {3} --instance {0} --serial0 tcp:0 {1} ",
                        a, "", a + 1, BuildHomeLocation(home, heading, await HomeAltitudeAsync(home)), model);
                }
                else
                {
                    extra += String.Format(
			" -M{4} -s1 --home {3} --instance {0} --serial0 tcp:0 {1} ",
			a, "--serial2 tcpclient:127.0.0.1:" + (5772 + 10 * a), a + 1,
                        BuildHomeLocation(home, heading, await HomeAltitudeAsync(home)), model);
                }

                string simdir = sitldirectory + model + (a + 1) + Path.DirectorySeparatorChar;

                Directory.CreateDirectory(simdir);

                File.WriteAllText(simdir + "identity.parm", String.Format(@"SERIAL0_PROTOCOL=2
SERIAL1_PROTOCOL=2
SYSID_THISMAV={0}
MAV_SYSID={0}
SIM_TERRAIN=0
TERRAIN_ENABLE=0
SCHED_LOOP_RATE=50
SIM_RATE_HZ=400
SIM_DRIFT_SPEED=0
SIM_DRIFT_TIME=0
", a + 1));

                string path = Environment.GetEnvironmentVariable("PATH");

                Environment.SetEnvironmentVariable("PATH", sitldirectory + ";" + simdir + ";" + path,
                    EnvironmentVariableTarget.Process);

                Environment.SetEnvironmentVariable("HOME", simdir, EnvironmentVariableTarget.Process);

                ProcessStartInfo exestart = new ProcessStartInfo();
                exestart.FileName = exepath;
                exestart.Arguments = extra;
                exestart.WorkingDirectory = simdir;
                exestart.WindowStyle = ProcessWindowStyle.Minimized;
                exestart.UseShellExecute = true;

                File.AppendAllText(Settings.GetUserDataDirectory() + "sitl.bat",
                    "mkdir " + (a + 1) + "\ncd " + (a + 1) + "\n" + @"""" + exepath + @"""" + " " + extra + " &\n");

                File.AppendAllText(Settings.GetUserDataDirectory() + "sitl1.sh",
                    "mkdir " + (a + 1) + "\ncd " + (a + 1) + "\n" + @"""../" +
                    Path.GetFileName(exepath).Replace("C:", "/mnt/c").Replace("\\", "/").Replace(".exe", ".elf") + @"""" + " " +
                    extra.Replace("C:", "/mnt/c").Replace("\\", "/") + " &\nsleep .3\ncd ..\n");

                log.InfoFormat("sitl: {0} {1} {2}", exestart.WorkingDirectory, exestart.FileName, exestart.Arguments);

                simulator.Add(System.Diagnostics.Process.Start(exestart));
            }

            System.Threading.Thread.Sleep(2000);

            MainV2.View.ShowScreen(MainV2.View.screens[0].Name);

            try
            {
                var client = new Comms.TcpSerial();

                client.client = new TcpClient("127.0.0.1", 5760);

                MainV2.comPort.BaseStream = client;

                SITLSEND = new UdpClient("127.0.0.1", 5501);

                Thread.Sleep(200);

                this.BeginInvokeIfRequired(() =>
                {
                    MainV2.instance.doConnect(MainV2.comPort, "preset", "5760", false);
                    try
                    {
                        // this downloads the vehicle selected; the loader does the others on the link
                        var port = MainV2.comPort;
                        var first = port.MAV;
                        VehicleParamLoader.Instance.ExternalStarted(port, first);
                        _ = port.getParamListMavftpAsync(first.sysid, first.compid)
                            .ContinueWith(t => VehicleParamLoader.Instance.ExternalFinished(port, first));
                        VehicleParamLoader.Instance.PortReady(port);
                    }
                    catch
                    {
                    }
                });

                return;
            }
            catch
            {
                CustomMessageBox.Show(Strings.Failed_to_connect_to_SITL_instance, Strings.ERROR);
                return;
            }
        }

        private void but_swarmseq_Click(object sender, EventArgs e)
        {
             StartSwarmChain();
        }

        // beside the designer's swarm buttons
        private MyButton AddPlaneSwarmChainButton()
        {
            var button = new MyButton
            {
                Name = "but_swarmplaneseq",
                Text = UiText.Translate("Plane Swarm - Single link"),
                Location = new System.Drawing.Point(but_swarmrover.Right + 6, but_swarmrover.Top),
                Size = new System.Drawing.Size(165, but_swarmrover.Height),
                Anchor = but_swarmrover.Anchor,
                Font = but_swarmrover.Font,
                TabIndex = but_swarmrover.TabIndex + 1
            };
            button.Click += (s, e) => StartSwarmChain(Firmwares.ArduPlane);
#if LIB
            but_swarmrover.Parent.Controls.Add(button);
#endif
            return button;
        }

        private void but_swarmlink_Click(object sender, EventArgs e)
        {
            _ = StartSwarmSeperate(Firmwares.ArduCopter2);
        }

        private void but_swarmplane_Click(object sender, EventArgs e)
        {
            _ = StartSwarmSeperate(Firmwares.ArduPlane);
        }

        private void but_swarmrover_Click(object sender, EventArgs e)
        {
            _ = StartSwarmSeperate(Firmwares.ArduRover);
        }
    }

    /// <summary>
    /// Represents a saved SITL simulation location
    /// </summary>
    public class SITLLocation
    {
        public string Name { get; set; }
        public double Lat { get; set; }
        public double Lng { get; set; }
        public int Heading { get; set; }

        public SITLLocation() { }

        public SITLLocation(string name, double lat, double lng, int heading)
        {
            Name = name;
            Lat = lat;
            Lng = lng;
            Heading = heading;
        }

        public override string ToString() => Name;
    }
}
