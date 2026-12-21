using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using MissionPlanner.Utilities;

namespace MissionPlanner.GCSViews.ConfigurationView
{
    public partial class ConfigRawParams
    {
        private sealed class DescriptionSession
        {
            internal object Vehicle;
            internal object Request;
            internal (string Firmware, string Banner, Version Version, string Build, string Culture, string Px4Key, bool PrimaryVersionMessage) Identity;
            internal bool Chinese;
            internal ParameterDescriptionContext Context;
            internal ParameterDescriptionSnapshot Snapshot;
            internal Px4ParameterDescriptionCatalog.Release Px4;
            internal readonly ConcurrentDictionary<string, ParameterDescriptionText> Text = new ConcurrentDictionary<string, ParameterDescriptionText>(StringComparer.Ordinal);
        }

        private volatile DescriptionSession _descriptionSession;
        private static bool UseEnhancedParameterDescriptions =>
            string.Equals(CultureInfo.CurrentUICulture.Name, "zh-CN", StringComparison.Ordinal);
        private static readonly Lazy<ParameterDescriptionCatalog> DescriptionCatalog = new Lazy<ParameterDescriptionCatalog>(() =>
            new ParameterDescriptionCatalog(ReadDescriptionResource("ParameterDescriptions.zh-CN.xml")));
        private static readonly Lazy<Px4ParameterDescriptionCatalog> Px4DescriptionCatalog =
            new Lazy<Px4ParameterDescriptionCatalog>(Px4ParameterDescriptionCatalog.LoadBundled);
        private static readonly Lazy<ParameterDescriptionStore> DescriptionStore = new Lazy<ParameterDescriptionStore>(() =>
            new ParameterDescriptionStore(Path.Combine(Settings.GetUserDataDirectory(), "ParameterDescriptions"),
                ReadDescriptionResource("ParameterDescriptions.official.xml"), fetch: null, utcNow: null,
                simulatorBundle: ReadDescriptionResource("ParameterDescriptions.simulator.xml")));

        private static byte[] ReadDescriptionResource(string name)
        {
            using (var input = typeof(ParameterDescriptionCatalog).Assembly.GetManifestResourceStream("MissionPlanner.Utilities." + name))
            using (var output = new MemoryStream())
            {
                if (input == null) throw new InvalidDataException("Missing parameter description resource: " + name);
                input.CopyTo(output);
                return output.ToArray();
            }
        }

        private void InitializeParameterDescriptions()
        {
#if !LIB
            HandleCreated += (sender, e) =>
            {
                if (UseEnhancedParameterDescriptions) ScheduleVisibleMetadataLoad();
            };
            HandleDestroyed += (sender, e) => _descriptionSession = null;
            if (!UseEnhancedParameterDescriptions) return;
            Desc.HeaderText += "（双击或 F1 展开）";
            Desc.ToolTipText = "右键单击此列标题可查阅离线参数文档";
            var references = new ContextMenuStrip();
            references.Items.Add("查询离线参数文档…", null, (s, e) => ShowOfflineParameterReferences());
            Desc.HeaderCell.ContextMenuStrip = references;
            Disposed += (s, e) => references.Dispose();
            Params.CellDoubleClick += (sender, e) =>
            {
                if (CanShowParameterDescriptionDetails(e.RowIndex, e.ColumnIndex))
                    ShowParameterDescriptionDetails(e.RowIndex);
            };
            Params.KeyDown += (sender, e) =>
            {
                var cell = Params.CurrentCell;
                if (e.KeyData != Keys.F1 || cell == null || Params.IsCurrentCellInEditMode ||
                    !CanShowParameterDescriptionDetails(cell.RowIndex, cell.ColumnIndex))
                    return;

                e.SuppressKeyPress = true;
                ShowParameterDescriptionDetails(cell.RowIndex);
            };
#endif
        }

#if !LIB
        private bool CanShowParameterDescriptionDetails(int rowIndex, int columnIndex)
        {
            return UseEnhancedParameterDescriptions && rowIndex >= 0 && rowIndex < Params.Rows.Count &&
                rowIndex != Params.NewRowIndex && (columnIndex == Desc.Index || columnIndex == Options.Index);
        }

        private void ShowOfflineParameterReferences(string key = null, Form owner = null)
        {
            // Keep reference-only rows out of the live grid, filtering, export and write paths.
            var session = _descriptionSession;
            var package = key != null && session?.Px4 != null && IsCurrentDescriptionSession(session)
                ? session.Px4 : null;
            var entries = key == null ? OfflineParameterReference.Load() : OfflineParameterReference.ForKey(key, package);
            using (var dialog = new Form { Text = "离线参数文档", Width = 820, Height = 600,
                StartPosition = FormStartPosition.CenterParent })
            {
                var hint = new Label { AutoSize = true, Dock = DockStyle.Top,
                    Text = key == null ? "仅供查阅，未与当前设备匹配。按参数名、机型、版本或说明搜索"
                        : entries.FirstOrDefault()?.SamePx4Package == true
                            ? key + " 的同版板包文档排在前面，仅供查阅，未核实设备参数含义"
                            : key + " 的同名文档，未与当前设备匹配。可按机型、版本或说明筛选" };
                var query = new TextBox { Dock = DockStyle.Top, TabIndex = 0 };
                var list = new ListBox { Dock = DockStyle.Top, Height = 160, HorizontalScrollbar = true, TabIndex = 1 };
                var detail = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, DetectUrls = false, TabIndex = 2 };
                dialog.Controls.AddRange(new Control[] { detail, list, query, hint });
                list.SelectedIndexChanged += (s, e) =>
                    detail.Text = (list.SelectedItem as OfflineParameterReference)?.Details ?? "";
                void FilterReferences()
                {
                    var term = query.Text;
                    list.BeginUpdate();
                    try
                    {
                        list.Items.Clear();
                        list.Items.AddRange(entries.Where(item => item.Matches(term)).ToArray());
                        if (list.Items.Count > 0) list.SelectedIndex = 0;
                        else detail.Text = "未找到匹配的离线文档。";
                    }
                    finally { list.EndUpdate(); }
                }
                query.TextChanged += (s, e) => FilterReferences();
                FilterReferences();
                if (owner == null) owner = FindForm();
                ConstrainParameterDescriptionDetails(dialog, Screen.FromControl(owner ?? (Control)this).WorkingArea);
                dialog.ShowDialog(owner);
            }
        }

        private void ShowParameterDescriptionDetails(int rowIndex)
        {
            var owner = FindForm();
            using (var details = CreateParameterDescriptionDetails(Params.Rows[rowIndex]))
            {
                ConstrainParameterDescriptionDetails(details, Screen.FromControl(owner ?? (Control)this).WorkingArea);
                details.ShowDialog(owner);
            }
        }

        private static void ConstrainParameterDescriptionDetails(Form details, Rectangle workingArea)
        {
            var size = details.Size;
            if (workingArea.Width <= 0 || workingArea.Height <= 0 ||
                (size.Width <= workingArea.Width && size.Height <= workingArea.Height))
                return;

            // Screen.WorkingArea and top-level Form.Bounds both use screen coordinates.
            // Only constrained windows need explicit placement; keep CenterParent otherwise.
            int width = Math.Min(size.Width, workingArea.Width);
            int height = Math.Min(size.Height, workingArea.Height);
            details.StartPosition = FormStartPosition.Manual;
            details.Bounds = new Rectangle(
                workingArea.Left + (workingArea.Width - width) / 2,
                workingArea.Top + (workingArea.Height - height) / 2, width, height);
        }

        private Form CreateParameterDescriptionDetails(DataGridViewRow row)
        {
            var details = new Form { Text = row.Cells[Command.Index].Value?.ToString(), Width = 860, Height = 640, StartPosition = FormStartPosition.CenterParent };
            var text = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true, WordWrap = true, Font = Params.Font,
                Text = FormatParameterDetailsText(row.Cells[Command.Index].ToolTipText,
                    Units.HeaderText, row.Cells[Units.Index].Value?.ToString(),
                    Options.HeaderText, row.Cells[Options.Index].Value?.ToString())
            };
            details.Controls.Add(text);
            var key = row.Cells[Command.Index].Value as string;
            if (UseEnhancedParameterDescriptions && OfflineParameterReference.HasKey(key))
            {
                var documents = new Button { Dock = DockStyle.Bottom, AutoSize = true,
                    Text = "查阅同名离线文档（未匹配当前设备）" };
                documents.Click += (s, e) => ShowOfflineParameterReferences(key, details);
                details.Controls.Add(documents);
            }
            return details;
        }

        private static string FormatParameterDetailsText(string description,
            string unitsHeader, string units, string optionsHeader, string options)
        {
            var sections = new List<string>();
            if (!string.IsNullOrWhiteSpace(description))
                sections.Add(description);
            if (!string.IsNullOrWhiteSpace(units))
                sections.Add(unitsHeader + "\n" + units);
            if (!string.IsNullOrWhiteSpace(options))
                sections.Add(optionsHeader + "\n" + options);
            return string.Join("\n\n", sections);
        }
#endif

        private void PrepareParameterDescriptions()
        {
            if (!UseEnhancedParameterDescriptions)
            {
                if (_descriptionSession != null)
                {
                    _descriptionSession = null;
                    ResetParameterDescriptionRows();
                }
                return;
            }
            if (!IsHandleCreated) return;
            var vehicle = MainV2.comPort.MAV;
            var identity = ReadDescriptionIdentity(vehicle, out var build, out var px4);
            if (_descriptionSession != null && ReferenceEquals(_descriptionSession.Vehicle, vehicle)
                && _descriptionSession.Identity.Equals(identity)) return;

            var session = new DescriptionSession
            {
                Vehicle = vehicle, Request = new object(), Identity = identity, Chinese = true, Px4 = px4
            };
            _descriptionSession = session;
            ResetParameterDescriptionRows();
            if (identity.Firmware == "PX4") return;

            Task.Run(async () =>
            {
                try
                {
                    if (!ReferenceEquals(_descriptionSession?.Request, session.Request)) return;
                    var store = DescriptionStore.Value;
                    var context = store.IdentifyFirmware(identity.Firmware, identity.Banner, identity.Version, build,
                        identity.PrimaryVersionMessage);
                    if (context == null) return;

                    try
                    {
                        // Show the embedded description before waiting for the versioned cache or network.
                        PostDescriptionSnapshot(session, context, store.Bundled(context));
                    }
                    catch (Exception ex) { log.Error("Bundled parameter descriptions", ex); }

                    if (!ReferenceEquals(_descriptionSession?.Request, session.Request)) return;
                    var snapshot = await store.LoadAsync(context).ConfigureAwait(false);
                    PostDescriptionSnapshot(session, context, snapshot);
                }
                catch (Exception ex) { log.Error("Versioned parameter descriptions", ex); }
            });
        }

        private void PostDescriptionSnapshot(DescriptionSession request, ParameterDescriptionContext context,
            ParameterDescriptionSnapshot snapshot)
        {
            if (snapshot == null || IsDisposed || !ReferenceEquals(_descriptionSession?.Request, request.Request)) return;

            // Warm the shared catalogue here so a first search does not parse it on the UI thread.
            if (snapshot.MatchesFirmware)
                _ = DescriptionCatalog.Value;

            if (!IsHandleCreated) return;
            BeginInvoke((Action)(() =>
            {
                var current = _descriptionSession;
                if (IsDisposed || !ReferenceEquals(current?.Request, request.Request)
                    || !IsCurrentDescriptionSession(current)) return;

                _descriptionSession = new DescriptionSession
                {
                    Vehicle = request.Vehicle, Request = request.Request, Identity = request.Identity,
                    Chinese = request.Chinese, Context = context, Snapshot = snapshot
                };
                _metadataLoaded.Clear();
                filterList(txt_search.Text);
                ScheduleVisibleMetadataLoad();
            }));
        }

        private void ResetParameterDescriptionRows()
        {
            // A same-size list from a different vehicle, version or language must not reuse old translated rows.
            startup = true;
            _metadataLoaded.Clear();
            foreach (DataGridViewRow row in Params.Rows)
            {
                row.Cells[Desc.Index].Value = null;
                row.Cells[Options.Index].Value = null;
                row.Cells[Units.Index].Value = null;
                row.Cells[Desc.Index].ToolTipText = "";
                row.Cells[Command.Index].ToolTipText = "";
                row.Cells[Value.Index].ToolTipText = "";
                row.Cells[Options.Index].ToolTipText = "";
            }
        }

        private bool IsCurrentDescriptionSession(DescriptionSession session)
        {
            if (!UseEnhancedParameterDescriptions || session == null || !ReferenceEquals(_descriptionSession, session) || !ReferenceEquals(MainV2.comPort.MAV, session.Vehicle)) return false;
            return session.Identity.Equals(ReadDescriptionIdentity(MainV2.comPort.MAV, out _, out _));
        }

        private static (string Firmware, string Banner, Version Version, string Build, string Culture, string Px4Key, bool PrimaryVersionMessage)
            ReadDescriptionIdentity(MAVState vehicle, out byte[] build, out Px4ParameterDescriptionCatalog.Release px4)
        {
            var firmware = vehicle.cs.firmware.ToString();
            var banner = vehicle.VersionString;
            var version = vehicle.cs.version;
            build = null;
            px4 = null;
            var packet = vehicle.getPacketLast((uint)MAVLink.MAVLINK_MSG_ID.AUTOPILOT_VERSION);
            var primaryVersionMessage = packet != null && packet.compid == (byte)MAVLink.MAV_COMPONENT.MAV_COMP_ID_AUTOPILOT1
                && packet.sysid == vehicle.sysid;
            if (packet != null)
            {
                var reported = packet.ToStructure<MAVLink.mavlink_autopilot_version_t>();
                var number = reported.flight_sw_version;
                version = new Version((int)(number >> 24), (int)((number >> 16) & 255),
                    (int)((number >> 8) & 255), (int)(number & 255));
                build = reported.flight_custom_version;
                if (firmware == "PX4" && primaryVersionMessage)
                {
                    // Use the component manifest already received for this vehicle. Parameter help is passive.
                    var metadata = vehicle.getPacketLast((uint)MAVLink.MAVLINK_MSG_ID.COMPONENT_METADATA)
                        ?? vehicle.getPacketLast((uint)MAVLink.MAVLINK_MSG_ID.COMPONENT_INFORMATION);
                    if (metadata == null)
                    {
                        px4 = Px4DescriptionCatalog.Value.IdentifyLegacy(number, build, reported.vendor_id,
                            reported.product_id, reported.board_version);
                    }
                    else if (metadata.compid == packet.compid && metadata.sysid == packet.sysid)
                    {
                        byte[] uri;
                        uint crc;
                        if (metadata.msgid == (uint)MAVLink.MAVLINK_MSG_ID.COMPONENT_METADATA)
                        {
                            var component = metadata.ToStructure<MAVLink.mavlink_component_metadata_t>();
                            uri = component.uri;
                            crc = component.file_crc;
                        }
                        else
                        {
                            var component = metadata.ToStructure<MAVLink.mavlink_component_information_t>();
                            uri = component.general_metadata_uri;
                            crc = component.general_metadata_file_crc;
                        }
                        if (uri != null)
                            px4 = Px4DescriptionCatalog.Value.Identify(number, build, reported.vendor_id,
                                reported.product_id, reported.board_version,
                                Encoding.ASCII.GetString(uri).TrimEnd('\0'), crc);
                    }
                }
            }
            return (firmware, banner, version, build == null ? null : Convert.ToBase64String(build),
                CultureInfo.CurrentUICulture.Name, px4?.Key, primaryVersionMessage);
        }

        private ParameterDescriptionText ExactDescription(string name, DescriptionSession session)
        {
            if (!UseEnhancedParameterDescriptions || session == null || !session.Chinese ||
                (session.Snapshot?.MatchesFirmware != true && session.Px4 == null)) return null;
            ParameterDescriptionText value;
            if (session.Text.TryGetValue(name, out value)) return value;
            value = session.Px4 != null ? session.Px4.Present(name, session.Chinese)
                : DescriptionCatalog.Value.Present(session.Snapshot, name, session.Chinese);
            if (value != null) session.Text.TryAdd(name, value);
            return value;
        }

        private static string Px4DocumentReference(string name, DescriptionSession session)
        {
            if (!UseEnhancedParameterDescriptions || session == null || !session.Chinese ||
                session.Identity.Firmware != "PX4" || session.Px4 != null ||
                !(session.Vehicle is MAVState vehicle)) return null;
            var parameter = vehicle.param?[name];
            if (parameter == null || parameter.Name != name) return null;
            return ParameterMetaDataRepositoryPX4.ReferenceDescription(name, parameter.TypeAP);
        }

        private ParameterDescriptionText ReadParameterDescription(string name, string firmware, DescriptionSession session)
        {
            var exact = ExactDescription(name, session);
            if (exact != null) return exact;
            // A document reference is never an exact firmware match.
            var reference = firmware == "PX4" ? Px4DocumentReference(name, session) : null;
            var desc = reference ?? ParameterMetaDataRepository.GetParameterMetaData(name, ParameterMetaDataConstants.Description, firmware);
            var range = ParameterMetaDataRepository.GetParameterMetaData(name, ParameterMetaDataConstants.Range, firmware);
            var options = ParameterMetaDataRepository.GetParameterMetaData(name, ParameterMetaDataConstants.Values, firmware);
            return new ParameterDescriptionText(desc,
                ParameterMetaDataRepository.GetParameterMetaData(name, ParameterMetaDataConstants.Units, firmware),
                (range + "\n" + options.Replace(",", "\n")).Trim(),
                reference != null ? "PX4 资料参考，参数值、单位和选项沿用原始数据。" :
                session != null && session.Chinese ? "已有英文元数据；未核实此条目与固件版本的对应关系。" : "Existing English metadata; release match not verified for this entry.");
        }

        private void ApplyParameterDescriptionToRow(DataGridViewRow row, ParameterDescriptionText text)
        {
            row.Cells[Command.Index].ToolTipText = text.Description + "\n\n" + text.Source;
            row.Cells[Value.Index].ToolTipText = row.Cells[Command.Index].ToolTipText;
            row.Cells[Units.Index].Value = text.Units;
            row.Cells[Options.Index].Value = text.Options;
            row.Cells[Options.Index].ToolTipText = text.Options;
            row.Cells[Desc.Index].Value = text.Description;
            row.Cells[Desc.Index].ToolTipText = row.Cells[Command.Index].ToolTipText;
        }

        private bool MatchesParameterDescription(string name, Regex filter)
        {
            var session = _descriptionSession;
            var text = ExactDescription(name, session);
            if (text != null) return filter.IsMatch(text.SearchText);
            var reference = Px4DocumentReference(name, session);
            return reference != null && filter.IsMatch(reference);
        }

        private static void ConfigureCompactParameterOptions(ComboBox combo, List<KeyValuePair<int, string>> original)
        {
            // The bilingual values have already passed the release/record checks. Match their raw
            // counterpart by exact numeric key and prefix, never by parsing a user-facing label.
            var raw = new Dictionary<int, string>();
            foreach (var option in original)
                if (!raw.ContainsKey(option.Key)) raw.Add(option.Key, option.Value);
            if (!combo.Items.Cast<object>().OfType<KeyValuePair<int, string>>()
                .Any(option => AuditedParameterOptionRaw(raw, option) != null)) return;

            const TextFormatFlags measureFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var tooltip = new ToolTip();
            string CompactOption(object item, Graphics graphics)
            {
                if (!(item is KeyValuePair<int, string> option)) return null;
                var source = AuditedParameterOptionRaw(raw, option);
                if (source == null) return null;
                var available = Math.Max(0, combo.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
                var preferred = TextRenderer.MeasureText(graphics, option.Value, combo.Font,
                    new Size(int.MaxValue, int.MaxValue), measureFlags).Width;
                return preferred > available ? source : null;
            }
            void UpdateHint()
            {
                string hint = null;
                if (combo.SelectedItem != null && !combo.DroppedDown)
                    using (var graphics = combo.CreateGraphics())
                        if (CompactOption(combo.SelectedItem, graphics) != null)
                            hint = combo.GetItemText(combo.SelectedItem);
                tooltip.SetToolTip(combo, hint);
                combo.AccessibleDescription = hint;
                combo.Invalidate();
            }

            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.DrawItem += (sender, args) =>
            {
                args.DrawBackground();
                if (args.Index >= 0 && args.Index < combo.Items.Count)
                {
                    var item = combo.Items[args.Index];
                    string label = !combo.DroppedDown && (args.State & DrawItemState.ComboBoxEdit) != 0
                        ? CompactOption(item, args.Graphics) : null;
                    TextRenderer.DrawText(args.Graphics, label ?? combo.GetItemText(item), combo.Font,
                        args.Bounds, args.ForeColor,
                        measureFlags | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
                }
                args.DrawFocusRectangle();
            };
            combo.MouseEnter += (sender, args) => UpdateHint();
            combo.SelectedIndexChanged += (sender, args) => UpdateHint();
            combo.SizeChanged += (sender, args) => UpdateHint();
            combo.FontChanged += (sender, args) => UpdateHint();
            combo.DropDown += (sender, args) => { tooltip.SetToolTip(combo, null); combo.AccessibleDescription = null; combo.Invalidate(); };
            combo.DropDownClosed += (sender, args) => UpdateHint();
            combo.Disposed += (sender, args) => tooltip.Dispose();
            UpdateHint();
        }

        private static string AuditedParameterOptionRaw(Dictionary<int, string> original, KeyValuePair<int, string> option)
        {
            if (!original.TryGetValue(option.Key, out var source) || string.IsNullOrWhiteSpace(source) || option.Value == null)
                return null;
            var prefix = source + " / ";
            if (!option.Value.StartsWith(prefix, StringComparison.Ordinal)) return null;
            string translation = option.Value.Substring(prefix.Length);
            return string.IsNullOrWhiteSpace(translation) || translation == "[中文待复核]" ? null : source;
        }

        private Func<KeyValuePair<int, string>, string> ParameterBitmaskLabel(string name)
        {
            var session = _descriptionSession;
            var snapshot = session?.Snapshot;
            if (snapshot == null || !snapshot.HasReleaseProvenance || !snapshot.MatchesReportedBuild ||
                string.IsNullOrEmpty(session.Context.ReportedGitSha) || !IsCurrentDescriptionSession(session))
                return null;

            var record = snapshot.Find(name);
            if (record == null || record.Ambiguous) return null;

            return option =>
            {
                var code = option.Key.ToString(CultureInfo.InvariantCulture);
                if (!record.Bits.Any(bit => bit.Code == code && bit.English == option.Value))
                    return option.Value;

                var chinese = DescriptionCatalog.Value.Chinese(session.Context, name, "Bitmask", code,
                    option.Value, out _, record.Fingerprint);
                return chinese == null ? option.Value : option.Value + " / " + chinese;
            };
        }

        private List<KeyValuePair<int, string>> BilingualParameterOptions(string name, List<KeyValuePair<int, string>> original)
        {
            if (!UseEnhancedParameterDescriptions) return original;
            var session = _descriptionSession;
            var record = session?.Snapshot?.Find(name);
            if (session == null || !session.Chinese || record == null || record.Ambiguous || !session.Snapshot.MatchesFirmware) return original;
            return original.Select(option =>
            {
                var code = option.Key.ToString(CultureInfo.InvariantCulture);
                // The original numeric keys and selection/write path stay intact. Do not translate a stale editor label.
                var source = record.Values.FirstOrDefault(v => v.Code == code && v.English == option.Value);
                return new KeyValuePair<int, string>(option.Key, source == null ? option.Value
                    : DescriptionCatalog.Value.ChoiceLabel(session.Context, name, "Value", code, source.English, true, record.Fingerprint));
            }).ToList();
        }
    }
}
