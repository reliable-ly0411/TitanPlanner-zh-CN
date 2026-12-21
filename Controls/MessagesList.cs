using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MissionPlanner.Utilities;
using static MAVLink;
using DisplayKey = MissionPlanner.MessageDisplayContext.DisplayKey;

namespace MissionPlanner.Controls
{
    public class MessagesList : UserControl
    {
        private Panel containerPanel;
        private VScrollBar scrollBar;
        private ContextMenuStrip contextMenu;
        private readonly ToolTip messageTooltip = new ToolTip();
        private List<(DateTime time, string message, byte severity)> messages = new List<(DateTime, string, byte)>();
        private static string MessageReferenceHint =>
            UiText.Translate("If the firmware version or message source cannot be verified, the list keeps the original English text.") + "\r\n" +
            UiText.Translate("Offline templates are for reference only and have not been matched to the current device.");
        private const int SingleLineHeight = 26;
        private const int RowPadding = 4;
        private const int MessageTextLeft = 130;
        private int itemHeight = SingleLineHeight;
        private bool autoScroll = true;
        private Font displayFont;
        private Font badgeFont;
        private readonly StringFormat centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        private readonly StringFormat messageFormat = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        private int selectedIndex = -1;
        private int hoverIndex = -1;

        // What the source list held at the last update. It is capped at 1000 messages, dropping the oldest, so once
        // full its count stops changing: comparing only the count froze the view on long flights (issue #23).
        private List<(DateTime time, string message, byte severity)> sourceIdentity;
        internal Func<List<(DateTime time, string message, byte severity)>,
            (DateTime time, string message, byte severity), string> DisplaySuffix;
        private List<(DateTime time, string message, byte severity)> sourceSnapshot;
        private readonly HashSet<DisplayKey> seenRows = new HashSet<DisplayKey>();
        private readonly HashSet<DisplayKey> ambiguousRows = new HashSet<DisplayKey>();

        /// <summary>The newest message when the list was cleared; only messages after it are shown.</summary>
        private (DateTime time, string message, byte severity)? clearedThrough;

        /// <summary>The messages the list is showing, oldest first.</summary>
        public IReadOnlyList<(DateTime time, string message, byte severity)> Shown => messages;

        public MessagesList()
        {
            InitializeComponent();
            displayFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            badgeFont = new Font(displayFont.FontFamily, displayFont.Size * 0.8f, FontStyle.Bold);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                displayFont?.Dispose();
                badgeFont?.Dispose();
                messageTooltip.Dispose();
                centerFormat.Dispose();
                messageFormat.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.containerPanel = new DoubleBufferedPanel();
            this.scrollBar = new VScrollBar();
            this.contextMenu = new ContextMenuStrip();
            this.SuspendLayout();

            // Context menu for copy
            var copyItem = new ToolStripMenuItem(UiText.Translate("Copy Message"));
            copyItem.Click += CopyItem_Click;
            this.contextMenu.Opening += (sender, e) => copyItem.Enabled = selectedIndex >= 0 && selectedIndex < messages.Count;
            var copyAllItem = new ToolStripMenuItem(UiText.Translate("Copy All Messages"));
            copyAllItem.Click += CopyAllItem_Click;
            var clearItem = new ToolStripMenuItem(UiText.Translate("Clear Messages"));
            clearItem.Click += (sender, e) => ClearMessages();
            this.contextMenu.Items.Add(copyItem);
            this.contextMenu.Items.Add(copyAllItem);
            this.contextMenu.Items.Add(new ToolStripSeparator());
            this.contextMenu.Items.Add(clearItem);
            if (System.Globalization.CultureInfo.CurrentUICulture.Name == "zh-CN")
            {
                var reference = contextMenu.Items.Add(UiText.Translate("Look up offline message translations…"),
                    null, (s, e) => ShowMessageReference());
                reference.ToolTipText = MessageReferenceHint;
            }

            // scrollBar - add first so it docks on right
            this.scrollBar.Dock = DockStyle.Right;
            this.scrollBar.Name = "scrollBar";
            this.scrollBar.Scroll += ScrollBar_Scroll;

            // containerPanel
            this.containerPanel.Dock = DockStyle.Fill;
            this.containerPanel.Name = "containerPanel";
            this.containerPanel.Paint += ContainerPanel_Paint;
            this.containerPanel.SizeChanged += ContainerPanel_SizeChanged;
            this.containerPanel.MouseWheel += ContainerPanel_MouseWheel;
            this.containerPanel.MouseDown += ContainerPanel_MouseDown;
            this.containerPanel.MouseEnter += ContainerPanel_MouseEnter;
            this.containerPanel.MouseMove += ContainerPanel_MouseMove;
            this.containerPanel.MouseLeave += ContainerPanel_MouseLeave;
            this.containerPanel.ContextMenuStrip = this.contextMenu;

            // MessagesList - add scrollbar first, then panel
            this.Controls.Add(this.scrollBar);
            this.Controls.Add(this.containerPanel);
            this.Name = "MessagesList";
            this.Size = new Size(400, 300);
            this.ResumeLayout(false);

            ApplyTheme();
        }

        public void ApplyTheme()
        {
            try
            {
                this.BackColor = ThemeManager.BGColor;
                this.containerPanel.BackColor = ThemeManager.BGColor;
                this.scrollBar.BackColor = ThemeManager.ControlBGColor;
            }
            catch
            {
                // Fallback colors if theme not initialized
                this.BackColor = Color.FromArgb(30, 30, 30);
                this.containerPanel.BackColor = Color.FromArgb(30, 30, 30);
            }
            containerPanel.Invalidate();
        }

        private void ContainerPanel_MouseEnter(object sender, EventArgs e)
        {
            // Focus the panel to receive mouse wheel events
            if (!containerPanel.Focused)
                containerPanel.Focus();
        }

        private void ContainerPanel_MouseLeave(object sender, EventArgs e)
        {
            SetHoverIndex(-1);
        }

        private void ContainerPanel_MouseMove(object sender, MouseEventArgs e)
        {
            int scrollOffset = scrollBar.Enabled ? scrollBar.Value : 0;
            int newHoverIndex = scrollOffset + (e.Y / itemHeight);

            if (newHoverIndex >= messages.Count)
                newHoverIndex = -1;

            SetHoverIndex(newHoverIndex);
        }

        private void SetHoverIndex(int index)
        {
            if (hoverIndex == index)
                return;

            hoverIndex = index;
            UpdateMessageTooltip();
            containerPanel.Invalidate();
        }

        private void UpdateMessageTooltip()
        {
            string detail = string.Empty;
            if (hoverIndex >= 0 && hoverIndex < messages.Count)
            {
                var row = messages[hoverIndex];
                string suffix = DisplayTranslation(row);
                if (!string.IsNullOrEmpty(suffix))
                    detail = row.message + Environment.NewLine + suffix;
            }

            if (messageTooltip.GetToolTip(containerPanel) != detail)
                messageTooltip.SetToolTip(containerPanel, detail);
        }

        private void ContainerPanel_MouseDown(object sender, MouseEventArgs e)
        {
            containerPanel.Focus();

            int scrollOffset = scrollBar.Enabled ? scrollBar.Value : 0;
            int clickedIndex = scrollOffset + (e.Y / itemHeight);

            int nextSelection = e.Y >= 0 && clickedIndex < messages.Count ? clickedIndex : -1;
            if (nextSelection != selectedIndex)
            {
                selectedIndex = nextSelection;
                containerPanel.Invalidate();
            }
        }

        private string RawCopyText((DateTime time, string message, byte severity) msg)
            => $"[{msg.time:HH:mm:ss}] [{GetSeverityText(msg.severity)}] {msg.message}";

        private string DisplayTranslation((DateTime time, string message, byte severity) row)
            => sourceIdentity == null || ambiguousRows.Contains(new DisplayKey(row))
                ? null : DisplaySuffix?.Invoke(sourceIdentity, row);

        private (string firstLine, string secondLine) RowDisplayText(
            (DateTime time, string message, byte severity) row, Graphics graphics, float availableWidth)
        {
            string translation = DisplayTranslation(row);
            if (string.IsNullOrEmpty(translation))
                return (row.message, null);

            // PX4 terminates some messages with a tab. Avoid expanding it before the annotation.
            string original = row.message.TrimEnd('\t');
            string bilingual = original + "  " + translation;
            bool fits = original.IndexOf('\n') < 0 && original.IndexOf('\r') < 0 &&
                        graphics.MeasureString(bilingual, displayFont, PointF.Empty, messageFormat).Width <= availableWidth;
            return fits ? (bilingual, null) : (original, translation);
        }

        private int MessageTextWidth => Math.Max(0, containerPanel.ClientSize.Width - MessageTextLeft - RowPadding);

        private void UpdateRowHeight()
        {
            itemHeight = SingleLineHeight;
            if (DisplaySuffix == null || displayFont == null || messages.Count == 0)
                return;

            using (var graphics = containerPanel.CreateGraphics())
            {
                int width = MessageTextWidth;
                if (messages.Exists(row => RowDisplayText(row, graphics, width).secondLine != null))
                    itemHeight = Math.Max(SingleLineHeight, displayFont.Height * 2 + 6);
            }
        }

        private static string LocalizedDiagnosticBadge(byte severity, string original)
        {
            if (!string.Equals(System.Globalization.CultureInfo.CurrentUICulture.Name, "zh-CN",
                    StringComparison.Ordinal))
                return original;

            string key;
            switch ((MAV_SEVERITY)severity)
            {
                case MAV_SEVERITY.EMERGENCY: key = "Emergency"; break;
                case MAV_SEVERITY.ALERT: key = "Alert"; break;
                case MAV_SEVERITY.CRITICAL: key = "Critical"; break;
                case MAV_SEVERITY.ERROR: key = "Error"; break;
                case MAV_SEVERITY.WARNING: key = "Warning"; break;
                case MAV_SEVERITY.NOTICE: key = "Notice"; break;
                case MAV_SEVERITY.INFO: key = "Info"; break;
                case MAV_SEVERITY.DEBUG: key = "Debug"; break;
                default: return original;
            }

            var translated = UiText.Translate(key);
            return string.Equals(translated, key, StringComparison.Ordinal) ? original : translated;
        }

        private void ShowMessageReference()
        {
            // A manual lookup has no receiver, cannot prove a firmware identity and never queues speech.
            using (var data = typeof(MessagesList).Assembly.GetManifestResourceStream("MissionPlanner.MessageReference.xml"))
            using (var dialog = new Form { Text = UiText.Translate("Offline message translations"),
                Width = 820, Height = 600,
                StartPosition = FormStartPosition.CenterParent, MinimizeBox = false })
            {
                var entries = System.Xml.Linq.XElement.Load(data).Elements("message").ToArray();
                var hint = new Label { Dock = DockStyle.Top,
                    Text = UiText.Translate("Search by firmware, original English text, or Chinese translation.") +
                        "\r\n" + MessageReferenceHint };
                void FitHint()
                {
                    hint.Height = hint.GetPreferredSize(new Size(Math.Max(1, dialog.ClientSize.Width), 0)).Height;
                }
                dialog.ClientSizeChanged += (s, e) => FitHint();
                hint.FontChanged += (s, e) => FitHint();
                var search = new TextBox { Dock = DockStyle.Top,
                    AccessibleName = UiText.Translate("Search offline messages"), TabIndex = 0 };
                var results = new ListBox { Dock = DockStyle.Fill, HorizontalScrollbar = true, TabIndex = 1,
                    DisplayMember = "Title" };
                var detail = new RichTextBox { Dock = DockStyle.Bottom, Height = 195, TabIndex = 2,
                    ReadOnly = true, DetectUrls = false };
                var items = entries.Select(x => new {
                    Title = (string)x.Attribute("family") + " · " + (string)x.Element("en"),
                    Detail = string.Join("\r\n\r\n", (string)x.Element("en"), (string)x.Element("zh"),
                        (string)x.Attribute("family") + " · " + (string)x.Attribute("severity"),
                        (string)x.Element("source"))
                }).ToArray();
                var filtered = items;
                void RefreshResults()
                {
                    var term = search.Text.Trim();
                    filtered = items.Where(x => x.Detail.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
                    results.DataSource = filtered;
                    if (filtered.Length == 0)
                        detail.Text = UiText.Translate("No matching message templates.");
                }
                results.SelectedIndexChanged += (s, e) => {
                    if (results.SelectedIndex >= 0 && results.SelectedIndex < filtered.Length)
                        detail.Text = filtered[results.SelectedIndex].Detail;
                };
                search.TextChanged += (s, e) => RefreshResults();
                dialog.Controls.AddRange(new Control[] { results, detail, search, hint });
                FitHint();
                RefreshResults();
                dialog.ShowDialog(FindForm());
            }
        }

        private void CopyItem_Click(object sender, EventArgs e)
        {
            if (selectedIndex >= 0 && selectedIndex < messages.Count)
            {
                var msg = messages[selectedIndex];
                string text = RawCopyText(msg);
                try
                {
                    Clipboard.SetText(text);
                }
                catch { }
            }
        }

        private void CopyAllItem_Click(object sender, EventArgs e)
        {
            if (messages.Count == 0)
                return;

            var sb = new System.Text.StringBuilder();
            foreach (var msg in messages)
            {
                sb.AppendLine(RawCopyText(msg));
            }
            try
            {
                Clipboard.SetText(sb.ToString());
            }
            catch { }
        }

        private void ContainerPanel_MouseWheel(object sender, MouseEventArgs e)
        {
            if (!scrollBar.Enabled)
                return;

            int delta = e.Delta > 0 ? -3 : 3;
            int newValue = scrollBar.Value + delta;
            newValue = Math.Max(scrollBar.Minimum, Math.Min(scrollBar.Maximum - scrollBar.LargeChange + 1, newValue));

            if (newValue != scrollBar.Value)
            {
                scrollBar.Value = newValue;
                SetHoverIndex(-1);
                autoScroll = (scrollBar.Value >= scrollBar.Maximum - scrollBar.LargeChange);
                containerPanel.Invalidate();
            }
        }

        private void ScrollBar_Scroll(object sender, ScrollEventArgs e)
        {
            SetHoverIndex(-1);
            autoScroll = (scrollBar.Value >= scrollBar.Maximum - scrollBar.LargeChange);
            containerPanel.Invalidate();
        }

        /// <summary>
        /// Hides the messages shown so far; newer ones keep appearing. The vehicle's own list is left alone, since
        /// other parts of the app (the HUD's PreArm text) read it.
        /// </summary>
        public void ClearMessages()
        {
            if (sourceSnapshot != null && sourceSnapshot.Count > 0)
                clearedThrough = sourceSnapshot[sourceSnapshot.Count - 1];

            messages = new List<(DateTime, string, byte)>();
            selectedIndex = -1;
            SetHoverIndex(-1);
            autoScroll = true;
            UpdateRowHeight();
            UpdateScrollBar();
            containerPanel.Invalidate();
        }

        private static bool SameRowIdentity((DateTime time, string message, byte severity) a,
            (DateTime time, string message, byte severity) b)
        {
            return new DisplayKey(a).Equals(new DisplayKey(b));
        }

        // Only viewport anchors may survive a rebuild of the same source. Prefer the original
        // object when present so an identical, newly appended message remains visible.
        private static int FindAnchor(List<(DateTime time, string message, byte severity)> rows,
            (DateTime time, string message, byte severity) anchor, bool fromEnd)
        {
            int fallback = -1;
            for (int offset = 0; offset < rows.Count; offset++)
            {
                int i = fromEnd ? rows.Count - 1 - offset : offset;
                var row = rows[i];
                if (SameRowIdentity(row, anchor)) return i;
                if (fallback < 0 && row.Equals(anchor)) fallback = i;
            }
            return fallback;
        }

        // Playback can replace any row while retaining the list, count and tail.
        // Compare references under the source lock without allocating a fresh copy on idle ticks.
        private bool MatchesSnapshot(List<(DateTime time, string message, byte severity)> source)
        {
            if (sourceSnapshot == null || source.Count != sourceSnapshot.Count) return false;
            for (int i = source.Count - 1; i >= 0; i--)
                if (!SameRowIdentity(source[i], sourceSnapshot[i])) return false;
            return true;
        }

        public void UpdateMessages(List<(DateTime time, string message, byte severity)> newMessages)
        {
            if (newMessages == null)
                return;

            // The MAVLink thread adds to (and trims) the list under the same lock.
            List<(DateTime time, string message, byte severity)> snapshot;
            bool sameSource;
            lock (newMessages)
            {
                sameSource = ReferenceEquals(newMessages, sourceIdentity);
                if (sameSource && MatchesSnapshot(newMessages))
                {
                    if (DisplaySuffix != null) containerPanel.Invalidate();
                    return;
                }

                if (!sameSource)
                {
                    clearedThrough = null;
                    selectedIndex = -1;
                }
                sourceIdentity = newMessages;
                snapshot = new List<(DateTime, string, byte)>(newMessages);
                sourceSnapshot = snapshot;
            }

            // Even a row without a translation can duplicate a verified row. Detect this
            // once per changed snapshot, not by searching the list on every paint.
            seenRows.Clear();
            ambiguousRows.Clear();
            foreach (var item in snapshot)
            {
                var key = new DisplayKey(item);
                if (!seenRows.Add(key)) ambiguousRows.Add(key);
            }

            if (clearedThrough.HasValue)
            {
                int boundary = FindAnchor(snapshot, clearedThrough.Value, fromEnd: true);
                if (boundary >= 0)
                {
                    clearedThrough = snapshot[boundary];
                    snapshot = snapshot.GetRange(boundary + 1, snapshot.Count - boundary - 1);
                }
                else
                {
                    // Once trimmed away, the marker must not hide a later matching row.
                    clearedThrough = null;
                }
            }

            // The 1000-row cap removes rows from the front. Keep the same reading position
            // even if playback recreated the surviving strings.
            int dropped = sameSource && messages.Count > 0 && snapshot.Count > 0
                ? Math.Max(0, FindAnchor(messages, snapshot[0], fromEnd: false))
                : 0;

            // Do not leave Copy pointing at a replacement in the old selection's slot.
            int next = selectedIndex - dropped;
            selectedIndex = next >= 0 && next < snapshot.Count && SameRowIdentity(messages[selectedIndex], snapshot[next])
                ? next : -1;
            messages = snapshot;
            SetHoverIndex(-1);

            int topIndex = TopIndex;
            UpdateRowHeight();
            UpdateScrollBar();

            RestoreScrollPosition(topIndex - dropped);
            containerPanel.Invalidate();
        }

        /// <summary>
        /// Index of the first visible message, like ListBox.TopIndex. Setting it scrolls there; at the bottom the list
        /// follows new messages again.
        /// </summary>
        public int TopIndex
        {
            get { return scrollBar.Enabled ? scrollBar.Value : 0; }
            set
            {
                if (!scrollBar.Enabled)
                    return;

                int maxScroll = Math.Max(0, scrollBar.Maximum - scrollBar.LargeChange + 1);
                scrollBar.Value = Math.Max(scrollBar.Minimum, Math.Min(maxScroll, value));
                SetHoverIndex(-1);
                autoScroll = scrollBar.Value >= scrollBar.Maximum - scrollBar.LargeChange;
                containerPanel.Invalidate();
            }
        }

        private void UpdateScrollBar()
        {
            int visibleItems = Math.Max(1, containerPanel.Height / itemHeight);

            if (messages.Count <= visibleItems)
            {
                scrollBar.Enabled = false;
                scrollBar.Value = 0;
                scrollBar.Maximum = 0;
            }
            else
            {
                scrollBar.Enabled = true;
                scrollBar.Minimum = 0;
                scrollBar.Maximum = messages.Count - 1;
                scrollBar.LargeChange = Math.Max(1, visibleItems);
                scrollBar.SmallChange = 1;
            }
        }

        private void RestoreScrollPosition(int topIndex)
        {
            if (!scrollBar.Enabled)
                return;

            int maxScroll = Math.Max(0, scrollBar.Maximum - scrollBar.LargeChange + 1);
            scrollBar.Value = autoScroll ? maxScroll : Math.Max(scrollBar.Minimum, Math.Min(topIndex, maxScroll));
        }

        private void ContainerPanel_SizeChanged(object sender, EventArgs e)
        {
            int topIndex = TopIndex;
            SetHoverIndex(-1);
            UpdateRowHeight();
            UpdateScrollBar();
            RestoreScrollPosition(topIndex);
            containerPanel.Invalidate();
        }

        private void ContainerPanel_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(containerPanel.BackColor);
            if (hoverIndex >= 0) UpdateMessageTooltip();

            if (messages.Count == 0)
            {
                // Draw placeholder text using theme color
                Color placeholderColor;
                try { placeholderColor = ThemeManager.TextColor; }
                catch { placeholderColor = Color.Gray; }

                using (var brush = new SolidBrush(Color.FromArgb(128, placeholderColor)))
                {
                    g.DrawString(UiText.Translate("No messages"), displayFont, brush, containerPanel.ClientRectangle, centerFormat);
                }
                return;
            }

            int visibleItems = (containerPanel.Height / itemHeight) + 2;
            int scrollOffset = scrollBar.Enabled ? scrollBar.Value : 0;

            // Draw messages from oldest (top) to newest (bottom)
            int y = 0;
            for (int i = 0; i < visibleItems && scrollOffset + i < messages.Count; i++)
            {
                int msgIndex = scrollOffset + i;
                if (msgIndex >= messages.Count)
                    break;

                var msg = messages[msgIndex];
                bool isSelected = (msgIndex == selectedIndex);
                bool isHovered = (msgIndex == hoverIndex);
                DrawMessageRow(g, msg, y, msgIndex, isSelected, isHovered);
                y += itemHeight;

                if (y > containerPanel.Height)
                    break;
            }
        }

        private void DrawMessageRow(Graphics g, (DateTime time, string message, byte severity) msg, int y, int index, bool isSelected, bool isHovered)
        {
            Color bgColor = GetSeverityBackgroundColor(msg.severity);
            Color textColor = GetSeverityTextColor(msg.severity);
            string severityText = GetSeverityText(msg.severity);

            // Get theme colors for separator and timestamp
            Color separatorColor, timestampColor;
            try
            {
                separatorColor = ThemeManager.ControlBGColor;
                timestampColor = ThemeManager.TextColor;
            }
            catch
            {
                separatorColor = Color.FromArgb(50, 50, 50);
                timestampColor = Color.FromArgb(160, 160, 160);
            }

            // Adjust background for selection/hover
            if (isSelected)
            {
                try { bgColor = Color.FromArgb(80, ThemeManager.BannerColor2); }
                catch { bgColor = Color.FromArgb(60, 80, 100); }
            }
            else if (isHovered)
            {
                bgColor = Color.FromArgb(
                    Math.Min(255, bgColor.R + 15),
                    Math.Min(255, bgColor.G + 15),
                    Math.Min(255, bgColor.B + 15));
            }

            // Draw background
            using (var brush = new SolidBrush(bgColor))
            {
                g.FillRectangle(brush, 0, y, containerPanel.Width, itemHeight - 1);
            }

            // Draw separator line
            using (var pen = new Pen(Color.FromArgb(60, separatorColor)))
            {
                g.DrawLine(pen, 0, y + itemHeight - 1, containerPanel.Width, y + itemHeight - 1);
            }

            float messageWidth = MessageTextWidth;
            var body = RowDisplayText(msg, g, messageWidth);
            int firstLineHeight = body.secondLine == null ? itemHeight : displayFont.Height + 4;
            int textY = y + (firstLineHeight - displayFont.Height) / 2;

            // Draw timestamp
            string timeStr = msg.time.ToString("HH:mm:ss");
            using (var brush = new SolidBrush(Color.FromArgb(160, timestampColor)))
            {
                g.DrawString(timeStr, displayFont, brush, RowPadding, textY);
            }

            // Draw severity badge
            int severityX = 70;
            Color badgeColor = GetSeverityBadgeColor(msg.severity);
            using (var brush = new SolidBrush(badgeColor))
            {
                var badgeRect = new Rectangle(severityX, y + 4, 50, firstLineHeight - 8);
                g.FillRectangle(brush, badgeRect);
            }
            using (var brush = new SolidBrush(Color.White))
            {
                var badgeRect = new RectangleF(severityX, y, 50, firstLineHeight);
                g.DrawString(LocalizedDiagnosticBadge(msg.severity, severityText), badgeFont, brush, badgeRect, centerFormat);
            }

            // Draw message
            using (var brush = new SolidBrush(textColor))
            {
                if (messageWidth > 0)
                {
                    var messageRect = new RectangleF(MessageTextLeft, textY, messageWidth, displayFont.Height);
                    g.DrawString(body.firstLine, displayFont, brush, messageRect, messageFormat);
                }
                if (body.secondLine != null)
                {
                    var annotationRect = new RectangleF(RowPadding, y + firstLineHeight,
                        Math.Max(0, containerPanel.ClientSize.Width - 2 * RowPadding), displayFont.Height);
                    g.DrawString(body.secondLine, displayFont, brush, annotationRect, messageFormat);
                }
            }
        }

        private Color GetSeverityBackgroundColor(byte severity)
        {
            switch ((MAV_SEVERITY)severity)
            {
                case MAV_SEVERITY.EMERGENCY:
                case MAV_SEVERITY.ALERT:
                case MAV_SEVERITY.CRITICAL:
                    return Color.FromArgb(60, 20, 20);
                case MAV_SEVERITY.ERROR:
                    return Color.FromArgb(50, 25, 25);
                case MAV_SEVERITY.WARNING:
                    return Color.FromArgb(50, 45, 20);
                case MAV_SEVERITY.NOTICE:
                    return Color.FromArgb(30, 40, 50);
                case MAV_SEVERITY.INFO:
                    return Color.FromArgb(35, 35, 35);
                case MAV_SEVERITY.DEBUG:
                    return Color.FromArgb(30, 30, 40);
                default:
                    return Color.FromArgb(35, 35, 35);
            }
        }

        private Color GetSeverityTextColor(byte severity)
        {
            switch ((MAV_SEVERITY)severity)
            {
                case MAV_SEVERITY.EMERGENCY:
                case MAV_SEVERITY.ALERT:
                case MAV_SEVERITY.CRITICAL:
                    return Color.FromArgb(255, 120, 120);
                case MAV_SEVERITY.ERROR:
                    return Color.FromArgb(255, 150, 150);
                case MAV_SEVERITY.WARNING:
                    return Color.FromArgb(255, 230, 130);
                case MAV_SEVERITY.NOTICE:
                    return Color.FromArgb(130, 200, 255);
                case MAV_SEVERITY.INFO:
                    return Color.FromArgb(230, 230, 230);
                case MAV_SEVERITY.DEBUG:
                    return Color.FromArgb(170, 170, 200);
                default:
                    return Color.FromArgb(230, 230, 230);
            }
        }

        private Color GetSeverityBadgeColor(byte severity)
        {
            switch ((MAV_SEVERITY)severity)
            {
                case MAV_SEVERITY.EMERGENCY:
                    return Color.FromArgb(180, 0, 0);
                case MAV_SEVERITY.ALERT:
                    return Color.FromArgb(200, 50, 0);
                case MAV_SEVERITY.CRITICAL:
                    return Color.FromArgb(180, 30, 30);
                case MAV_SEVERITY.ERROR:
                    return Color.FromArgb(160, 50, 50);
                case MAV_SEVERITY.WARNING:
                    return Color.FromArgb(180, 140, 0);
                case MAV_SEVERITY.NOTICE:
                    return Color.FromArgb(0, 100, 150);
                case MAV_SEVERITY.INFO:
                    return Color.FromArgb(70, 70, 70);
                case MAV_SEVERITY.DEBUG:
                    return Color.FromArgb(80, 80, 100);
                default:
                    return Color.FromArgb(70, 70, 70);
            }
        }

        private string GetSeverityText(byte severity)
        {
            switch ((MAV_SEVERITY)severity)
            {
                case MAV_SEVERITY.EMERGENCY:
                    return "EMERG";
                case MAV_SEVERITY.ALERT:
                    return "ALERT";
                case MAV_SEVERITY.CRITICAL:
                    return "CRIT";
                case MAV_SEVERITY.ERROR:
                    return "ERROR";
                case MAV_SEVERITY.WARNING:
                    return "WARN";
                case MAV_SEVERITY.NOTICE:
                    return "NOTICE";
                case MAV_SEVERITY.INFO:
                    return "INFO";
                case MAV_SEVERITY.DEBUG:
                    return "DEBUG";
                default:
                    return "INFO";
            }
        }

        // Double buffered panel to prevent flickering
        private class DoubleBufferedPanel : Panel
        {
            public DoubleBufferedPanel()
            {
                this.DoubleBuffered = true;
                this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
                this.UpdateStyles();
            }
        }
    }
}
