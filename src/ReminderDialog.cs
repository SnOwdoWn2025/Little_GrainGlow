using System;
using System.Drawing;
using System.Windows.Forms;

namespace SuiGuang
{
    internal sealed class ReminderDialog : Form
    {
        private static readonly double[] SecondsPerUnit = { 1, 60, 3600, 86400 };
        private static readonly int[] PresetMinutes = { 5, 15, 30, 60, 120 };
        private static readonly string[] PresetLabels = { "5分钟", "15分钟", "30分钟", "1小时", "2小时" };

        private readonly TextBox note;
        private readonly Label charCount, previewLabel, feedback, exactDayHint;
        private readonly RoundedCard noteCard, timeCard;
        private readonly NumericUpDown amount;
        private readonly ComboBox unit;
        private readonly DateTimePicker clockPicker;
        private readonly Panel countdownPanel, exactTimePanel;
        private readonly PillButton countdownTab, exactTimeTab;
        private readonly PillButton[] presetChips = new PillButton[PresetMinutes.Length];
        private readonly Font dialogFont = new Font("Microsoft YaHei UI", 9.5f);
        private readonly Font sectionFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8.5f);
        private readonly Font previewFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        private readonly Font buttonFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Timer previewTicker = new Timer { Interval = 1000 };
        private bool useExactTime;
        private bool syncingPresets;

        internal ReminderEntry Result { get; private set; }

        internal ReminderDialog(ReminderEntry current, Icon icon)
        {
            SuspendLayout();
            Text = "穗光 · 提醒设置";
            Icon = icon;
            ClientSize = new Size(476, 466);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            Font = dialogFont;
            if (!SystemInformation.HighContrast)
            {
                BackColor = DialogPalette.Canvas;
                ForeColor = DialogPalette.Ink;
            }

            DialogBanner banner = new DialogBanner(
                icon,
                current == null ? "设置提醒" : "修改提醒",
                "到点时穗光会举着小木牌跳出来提醒你~",
                current == null ? "举牌提醒" : "倒计时中",
                current == null ? DialogPalette.AccentSoft : DialogPalette.WarmBg,
                current == null ? DialogPalette.Accent : DialogPalette.WarmText)
            {
                Location = new Point(0, 0),
                Size = new Size(476, 78)
            };

            // Card 1: Reminder note input
            noteCard = new RoundedCard { Location = new Point(18, 92), Size = new Size(440, 128) };
            Label noteTitle = new Label {
                Text = "提醒内容", Font = sectionFont, AutoSize = true,
                Location = new Point(14, 12), BackColor = Color.Transparent
            };
            charCount = new Label {
                Text = "0 / " + ReminderEntry.TextLimit, Font = smallFont,
                Location = new Point(340, 13), Size = new Size(86, 18),
                TextAlign = ContentAlignment.MiddleRight, BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.GrayText : DialogPalette.Muted
            };
            Panel noteFrame = new Panel {
                Location = new Point(14, 37), Size = new Size(412, 76),
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(248, 250, 253),
                Padding = new Padding(8, 7, 8, 7)
            };
            note = new TextBox {
                Dock = DockStyle.Fill, Multiline = true, BorderStyle = BorderStyle.None,
                BackColor = noteFrame.BackColor,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Ink,
                MaxLength = ReminderEntry.TextLimit, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true,
                Text = current == null ? String.Empty : current.Text,
                AccessibleName = "提醒内容"
            };
            note.GotFocus += delegate { noteCard.Highlighted = true; };
            note.LostFocus += delegate { noteCard.Highlighted = false; };
            note.KeyDown += OnNoteKeyDown;
            noteFrame.Controls.Add(note);
            noteCard.Controls.AddRange(new Control[] { noteTitle, charCount, noteFrame });

            // Card 2: Time selector (countdown presets + custom OR exact time)
            timeCard = new RoundedCard { Location = new Point(18, 232), Size = new Size(440, 158) };
            Label timeTitle = new Label {
                Text = "提醒时间", Font = sectionFont, AutoSize = true,
                Location = new Point(14, 14), BackColor = Color.Transparent
            };
            countdownTab = new PillButton("倒计时", ButtonTone.Chip) {
                Font = smallFont, Location = new Point(282, 10), Size = new Size(68, 26), Active = true
            };
            exactTimeTab = new PillButton("指定时间", ButtonTone.Chip) {
                Font = smallFont, Location = new Point(354, 10), Size = new Size(72, 26), Active = false
            };
            countdownTab.Click += delegate { SetTimeMode(false); };
            exactTimeTab.Click += delegate { SetTimeMode(true); };

            countdownPanel = new Panel {
                Location = new Point(14, 42), Size = new Size(412, 72),
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : DialogPalette.Card
            };
            for (int i = 0; i < PresetMinutes.Length; i++)
            {
                int mins = PresetMinutes[i];
                PillButton chip = new PillButton(PresetLabels[i], ButtonTone.Chip) {
                    Font = smallFont,
                    Location = new Point(i * 83, 0),
                    Size = new Size(77, 27)
                };
                chip.Click += delegate { ApplyPreset(mins); };
                presetChips[i] = chip;
                countdownPanel.Controls.Add(chip);
            }
            Label delayLabel = new Label {
                Text = "自定义：", AutoSize = true, Location = new Point(0, 42),
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Muted
            };
            amount = new NumericUpDown {
                Minimum = 1, Maximum = 999, Value = 10,
                Location = new Point(62, 38), Size = new Size(88, 27), AccessibleName = "时长"
            };
            unit = new ComboBox {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(158, 38), Size = new Size(92, 27), AccessibleName = "时间单位"
            };
            unit.Items.AddRange(new object[] { "秒", "分钟", "小时", "天" });
            unit.SelectedIndex = 1;
            amount.ValueChanged += delegate { OnCountdownEdited(); };
            unit.SelectedIndexChanged += delegate { OnCountdownEdited(); };
            countdownPanel.Controls.AddRange(new Control[] { delayLabel, amount, unit });

            exactTimePanel = new Panel {
                Location = new Point(14, 42), Size = new Size(412, 72), Visible = false,
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : DialogPalette.Card
            };
            Label exactLabel = new Label {
                Text = "选择提醒时刻：", AutoSize = true, Location = new Point(0, 22),
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Muted
            };
            clockPicker = new DateTimePicker {
                Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true,
                Location = new Point(108, 18), Size = new Size(96, 28),
                Value = DateTime.Now.AddMinutes(15), AccessibleName = "指定提醒时刻"
            };
            exactDayHint = new Label {
                AutoSize = true, Location = new Point(214, 22), Font = smallFont,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.GrayText : DialogPalette.Accent
            };
            clockPicker.ValueChanged += delegate { UpdatePreview(); };
            exactTimePanel.Controls.AddRange(new Control[] { exactLabel, clockPicker, exactDayHint });

            Panel previewBar = new Panel {
                Location = new Point(14, 118), Size = new Size(412, 28),
                BackColor = SystemInformation.HighContrast ? SystemColors.Control : DialogPalette.Card
            };
            previewBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                if (SystemInformation.HighContrast) return;
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                DialogPalette.DrawRoundedRect(pe.Graphics, new RectangleF(.5f, .5f, previewBar.Width - 1.5f, previewBar.Height - 1.5f),
                    8f, DialogPalette.PreviewBg, DialogPalette.PreviewBorder, 1f);
            };
            previewLabel = new Label {
                Dock = DockStyle.Fill, Font = previewFont, TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Accent
            };
            previewBar.Controls.Add(previewLabel);
            timeCard.Controls.AddRange(new Control[] { timeTitle, countdownTab, exactTimeTab, countdownPanel, exactTimePanel, previewBar });

            feedback = new Label {
                Location = new Point(20, 396), Size = new Size(436, 20), Font = smallFont,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.DangerText
            };

            PillButton submit = new PillButton(current == null ? "开始倒计时" : "保存提醒", ButtonTone.Primary) {
                Font = buttonFont, Location = new Point(334, 420), Size = new Size(124, 34)
            };
            submit.Click += delegate { Confirm(); };
            PillButton close = new PillButton("关闭", ButtonTone.Secondary) {
                DialogResult = DialogResult.Cancel, Font = dialogFont,
                Location = new Point(244, 420), Size = new Size(80, 34)
            };
            Controls.AddRange(new Control[] { banner, noteCard, timeCard, feedback, submit, close });
            if (current != null)
            {
                PillButton abort = new PillButton("取消这条提醒", ButtonTone.Danger) {
                    DialogResult = DialogResult.Abort, Font = dialogFont,
                    Location = new Point(18, 420), Size = new Size(122, 34)
                };
                Controls.Add(abort);
                SetRemaining(current.DueUtc - DateTime.UtcNow);
                DateTime localDue = current.DueUtc.ToLocalTime();
                if (localDue > DateTime.Now) clockPicker.Value = localDue;
            }
            else
            {
                ApplyPreset(15);
            }

            AcceptButton = submit;
            CancelButton = close;
            ActiveControl = note;
            Shown += delegate { note.SelectionStart = note.Text.Length; note.SelectionLength = 0; };
            note.TextChanged += delegate { feedback.Text = String.Empty; UpdateCharCount(); };
            previewTicker.Tick += delegate { UpdatePreview(); };
            previewTicker.Start();
            UpdateCharCount();
            UpdatePreview();
            ResumeLayout(true);
        }

        private void OnNoteKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Confirm();
            }
        }

        private void SetTimeMode(bool exact)
        {
            useExactTime = exact;
            countdownTab.Active = !exact;
            exactTimeTab.Active = exact;
            countdownPanel.Visible = !exact;
            exactTimePanel.Visible = exact;
            if (exact)
            {
                DateTime target = ComputeDueLocal();
                clockPicker.Value = DateTime.Today.AddHours(target.Hour).AddMinutes(target.Minute);
            }
            UpdatePreview();
        }

        private void ApplyPreset(int minutes)
        {
            syncingPresets = true;
            try
            {
                if (minutes >= 60 && minutes % 60 == 0)
                {
                    unit.SelectedIndex = 2;
                    amount.Value = minutes / 60;
                }
                else
                {
                    unit.SelectedIndex = 1;
                    amount.Value = minutes;
                }
            }
            finally { syncingPresets = false; }
            SyncPresetHighlight();
            UpdatePreview();
        }

        private void OnCountdownEdited()
        {
            if (syncingPresets) return;
            SyncPresetHighlight();
            UpdatePreview();
        }

        private void SyncPresetHighlight()
        {
            double secs = (double)amount.Value * SecondsPerUnit[unit.SelectedIndex];
            for (int i = 0; i < PresetMinutes.Length; i++)
                presetChips[i].Active = Math.Abs(secs - PresetMinutes[i] * 60.0) < .5;
        }

        private void UpdateCharCount()
        {
            int len = note.Text.Length;
            charCount.Text = len + " / " + ReminderEntry.TextLimit;
            if (!SystemInformation.HighContrast)
                charCount.ForeColor = len >= ReminderEntry.TextLimit - 15 ? DialogPalette.WarmText : DialogPalette.Muted;
        }

        private DateTime ComputeDueLocal()
        {
            DateTime now = DateTime.Now;
            if (useExactTime)
            {
                DateTime chosen = now.Date.AddHours(clockPicker.Value.Hour).AddMinutes(clockPicker.Value.Minute);
                if (chosen <= now.AddSeconds(5)) chosen = chosen.AddDays(1);
                return chosen;
            }
            return now.AddSeconds((double)amount.Value * SecondsPerUnit[unit.SelectedIndex]);
        }

        private void UpdatePreview()
        {
            DateTime now = DateTime.Now;
            DateTime due = ComputeDueLocal();
            string dayTag = due.Date == now.Date ? "今天" : due.Date == now.Date.AddDays(1) ? "明天" : due.ToString("M月d日");
            if (useExactTime)
            {
                TimeSpan diff = due - now;
                int totalMins = Math.Max(1, (int)Math.Ceiling(diff.TotalMinutes));
                exactDayHint.Text = String.Format("（{0} · 约 {1} 后）", dayTag, FocusTimer.FormatDuration(totalMins));
            }
            previewLabel.Text = String.Format("预计将于 {0} {1:HH:mm:ss} 举牌提醒", dayTag, due);
        }

        private void SetRemaining(TimeSpan remaining)
        {
            syncingPresets = true;
            try
            {
                double seconds = Math.Max(1, Math.Ceiling(remaining.TotalSeconds));
                int which = 0;
                while (which < SecondsPerUnit.Length - 1 &&
                    (seconds > 999 * SecondsPerUnit[which] || seconds % SecondsPerUnit[which + 1] == 0))
                    which++;
                unit.SelectedIndex = which;
                amount.Value = (decimal)Math.Min(999, Math.Ceiling(seconds / SecondsPerUnit[which]));
            }
            finally { syncingPresets = false; }
            SyncPresetHighlight();
        }

        private void Confirm()
        {
            string contents = note.Text.Trim();
            if (contents.Length == 0)
            {
                feedback.Text = "先写下要提醒的内容，穗光才好帮你写在小木牌上哦~";
                note.Focus();
                return;
            }
            DateTime dueUtc = ComputeDueLocal().ToUniversalTime();
            Result = new ReminderEntry(contents, dueUtc);
            DialogResult = DialogResult.OK;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                previewTicker.Dispose();
                dialogFont.Dispose();
                sectionFont.Dispose();
                smallFont.Dispose();
                previewFont.Dispose();
                buttonFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
