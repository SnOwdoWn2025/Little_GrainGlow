using System;
using System.Drawing;
using System.Windows.Forms;

namespace SuiGuang
{
    internal sealed class FocusDialog : Form
    {
        private static readonly int[] PresetMinutes = { 15, 25, 45, 60, 120, 240 };
        private static readonly string[] PresetLabels = { "15分钟", "25分钟", "45分钟", "1小时", "2小时", "4小时" };

        private readonly NumericUpDown hoursBox, minutesBox;
        private readonly Label previewLabel, feedback;
        private readonly PillButton[] presetChips = new PillButton[PresetMinutes.Length];
        private readonly Font dialogFont = new Font("Microsoft YaHei UI", 9.5f);
        private readonly Font sectionFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8.5f);
        private readonly Font previewFont = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
        private readonly Font buttonFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Timer previewTicker = new Timer { Interval = 1000 };
        private bool syncing;

        internal int Minutes { get; private set; }

        internal FocusDialog(int initialMinutes, Icon icon)
        {
            int clamped = Math.Max(FocusTimer.MinFocusMinutes, Math.Min(FocusTimer.MaxFocusMinutes, initialMinutes));
            SuspendLayout();
            Text = "穗光 · 自定义专注时长";
            Icon = icon;
            ClientSize = new Size(462, 344);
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
                "自定义专注时长",
                "专注期间穗光会安静伏案陪你，最长可设 12 小时",
                "最长 12 小时",
                DialogPalette.AccentSoft,
                DialogPalette.Accent)
            {
                Location = new Point(0, 0),
                Size = new Size(462, 78)
            };

            RoundedCard card = new RoundedCard { Location = new Point(18, 92), Size = new Size(426, 178) };
            Label quickTitle = new Label {
                Text = "快捷时长", Font = sectionFont, AutoSize = true,
                Location = new Point(14, 13), BackColor = Color.Transparent
            };

            for (int i = 0; i < PresetMinutes.Length; i++)
            {
                int mins = PresetMinutes[i];
                PillButton chip = new PillButton(PresetLabels[i], ButtonTone.Chip) {
                    Font = smallFont,
                    Location = new Point(14 + i * 67, 40),
                    Size = new Size(63, 27)
                };
                chip.Click += delegate { SetTotalMinutes(mins); };
                presetChips[i] = chip;
                card.Controls.Add(chip);
            }

            Label customTitle = new Label {
                Text = "自由设定", Font = sectionFont, AutoSize = true,
                Location = new Point(14, 83), BackColor = Color.Transparent
            };
            hoursBox = new NumericUpDown {
                Minimum = 0, Maximum = 12,
                Location = new Point(92, 79), Size = new Size(68, 27), AccessibleName = "小时"
            };
            Label hoursLabel = new Label {
                Text = "小时", AutoSize = true, Location = new Point(165, 83),
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Muted
            };
            minutesBox = new NumericUpDown {
                Minimum = 0, Maximum = 59,
                Location = new Point(210, 79), Size = new Size(68, 27), AccessibleName = "分钟"
            };
            Label minutesLabel = new Label {
                Text = "分钟  (1 分钟 ~ 12 小时)", AutoSize = true, Location = new Point(283, 83),
                Font = smallFont, BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.GrayText : DialogPalette.Muted
            };
            hoursBox.ValueChanged += delegate { OnDurationChanged(true); };
            minutesBox.ValueChanged += delegate { OnDurationChanged(false); };

            Panel previewBar = new Panel {
                Location = new Point(14, 126), Size = new Size(398, 36),
                BackColor = SystemInformation.HighContrast ? SystemColors.Control : DialogPalette.Card
            };
            previewBar.Paint += delegate(object s, PaintEventArgs pe)
            {
                if (SystemInformation.HighContrast) return;
                pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                DialogPalette.DrawRoundedRect(pe.Graphics, new RectangleF(.5f, .5f, previewBar.Width - 1.5f, previewBar.Height - 1.5f),
                    9f, DialogPalette.PreviewBg, DialogPalette.PreviewBorder, 1f);
            };
            previewLabel = new Label {
                Dock = DockStyle.Fill, Font = previewFont, TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.Accent
            };
            previewBar.Controls.Add(previewLabel);
            card.Controls.AddRange(new Control[] {
                quickTitle, customTitle, hoursBox, hoursLabel, minutesBox, minutesLabel, previewBar
            });

            feedback = new Label {
                Location = new Point(20, 274), Size = new Size(422, 18), Font = smallFont,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.WindowText : DialogPalette.DangerText
            };

            PillButton start = new PillButton("开始专注", ButtonTone.Primary) {
                Font = buttonFont, Location = new Point(320, 296), Size = new Size(124, 34)
            };
            start.Click += delegate { Confirm(); };
            PillButton cancel = new PillButton("取消", ButtonTone.Secondary) {
                DialogResult = DialogResult.Cancel, Font = dialogFont,
                Location = new Point(230, 296), Size = new Size(80, 34)
            };

            Controls.AddRange(new Control[] { banner, card, feedback, start, cancel });
            AcceptButton = start;
            CancelButton = cancel;
            SetTotalMinutes(clamped);
            previewTicker.Tick += delegate { UpdatePreview(); };
            previewTicker.Start();
            ResumeLayout(true);
        }

        private void SetTotalMinutes(int total)
        {
            total = Math.Max(FocusTimer.MinFocusMinutes, Math.Min(FocusTimer.MaxFocusMinutes, total));
            syncing = true;
            try
            {
                hoursBox.Value = total / 60;
                minutesBox.Value = total % 60;
                minutesBox.Enabled = hoursBox.Value < 12;
            }
            finally { syncing = false; }
            feedback.Text = String.Empty;
            SyncChips();
            UpdatePreview();
        }

        private void OnDurationChanged(bool hoursEdited)
        {
            if (syncing) return;
            syncing = true;
            try
            {
                if (hoursBox.Value >= 12)
                {
                    minutesBox.Value = 0;
                    minutesBox.Enabled = false;
                }
                else
                {
                    minutesBox.Enabled = true;
                    if (hoursBox.Value == 0 && minutesBox.Value == 0)
                        minutesBox.Value = 1;
                }
            }
            finally { syncing = false; }
            feedback.Text = String.Empty;
            SyncChips();
            UpdatePreview();
        }

        private int SelectedMinutes()
        {
            return (int)hoursBox.Value * 60 + (int)minutesBox.Value;
        }

        private void SyncChips()
        {
            int total = SelectedMinutes();
            for (int i = 0; i < PresetMinutes.Length; i++)
                presetChips[i].Active = PresetMinutes[i] == total;
        }

        private void UpdatePreview()
        {
            int total = Math.Max(1, SelectedMinutes());
            DateTime now = DateTime.Now;
            DateTime done = now.AddMinutes(total);
            string dayTag = done.Date == now.Date ? "今天" : "明天";
            previewLabel.Text = String.Format("共 {0} · 预计 {1} {2:HH:mm} 完成，随后休息 5 分钟",
                FocusTimer.FormatDuration(total), dayTag, done);
        }

        private void Confirm()
        {
            int total = SelectedMinutes();
            if (total < FocusTimer.MinFocusMinutes || total > FocusTimer.MaxFocusMinutes)
            {
                feedback.Text = "专注时长需在 1 分钟到 12 小时之间哦~";
                return;
            }
            Minutes = total;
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
