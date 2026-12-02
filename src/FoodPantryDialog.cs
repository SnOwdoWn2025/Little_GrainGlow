using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SuiGuang
{
    internal sealed class FoodPantryDialog : Form
    {
        private readonly PetPreferences preferences;
        private readonly int satiety;
        private readonly FoodCard[] cards;
        private readonly PillButton feedButton;
        private readonly Label selectionHint;
        private readonly Font dialogFont = new Font("Microsoft YaHei UI", 9.5f);
        private readonly Font sectionFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8.4f);
        private readonly Font buttonFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
        private FoodItem selectedItem;

        internal FoodItem SelectedFoodItem { get { return selectedItem; } }
        internal FoodKind SelectedFood { get { return selectedItem != null ? selectedItem.Kind : FoodKind.Tanghulu; } }

        internal FoodPantryDialog(int currentSatiety, PetPreferences preferences, Icon icon)
        {
            this.preferences = preferences;
            this.satiety = SatietySystem.Clamp(currentSatiety);

            FoodItem[] all = FoodCatalog.All;
            cards = new FoodCard[all.Length];
            selectedItem = all.Length > 0 ? all[0] : null;
            for (int i = 0; i < all.Length; i++)
            {
                if (preferences.FoodCount(all[i]) > 0)
                {
                    selectedItem = all[i];
                    break;
                }
            }

            SuspendLayout();
            Text = "穗光 · 食品栏与饱食状态";
            Icon = icon;
            ClientSize = new Size(572, 604);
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
                "穗光的食品栏",
                "按 5 大进食动作分类打造专属吃法，也支持放入自定义食物与动作~",
                "获取途径暂未开放",
                DialogPalette.WarmBg,
                DialogPalette.WarmText)
            {
                Location = new Point(0, 0),
                Size = new Size(572, 78)
            };

            SatietyStatusPanel satietyCard = new SatietyStatusPanel(satiety) {
                Location = new Point(18, 90),
                Size = new Size(536, 86)
            };

            bool needScroll = all.Length > 8;
            Panel cardHost = new Panel {
                Location = new Point(18, 186),
                Size = new Size(536, 354),
                AutoScroll = needScroll,
                BackColor = SystemInformation.HighContrast ? SystemColors.Window : DialogPalette.Canvas
            };

            int cardW = needScroll ? 252 : 262;
            int cardH = 80, gapX = 12, gapY = 10;
            for (int i = 0; i < all.Length; i++)
            {
                FoodItem item = all[i];
                int col = i % 2;
                int row = i / 2;
                FoodCard card = new FoodCard(item, preferences.FoodCount(item)) {
                    Location = new Point(col * (cardW + gapX), row * (cardH + gapY)),
                    Size = new Size(cardW, cardH),
                    Selected = selectedItem != null && item.Index == selectedItem.Index
                };
                FoodItem captured = item;
                card.Click += delegate { SelectFood(captured); };
                card.DoubleClick += delegate
                {
                    SelectFood(captured);
                    ConfirmFeed();
                };
                cards[i] = card;
                cardHost.Controls.Add(card);
            }

            selectionHint = new Label {
                Location = new Point(20, 544),
                Size = new Size(532, 18),
                Font = smallFont,
                BackColor = Color.Transparent,
                ForeColor = SystemInformation.HighContrast ? SystemColors.GrayText : DialogPalette.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };

            PillButton customDirBtn = new PillButton("自定义目录…", ButtonTone.Secondary) {
                Font = smallFont,
                Location = new Point(18, 564),
                Size = new Size(104, 30)
            };
            customDirBtn.Click += delegate { OpenCustomFolder(); };

            PillButton closeBtn = new PillButton("关闭", ButtonTone.Secondary) {
                DialogResult = DialogResult.Cancel,
                Font = dialogFont,
                Location = new Point(316, 562),
                Size = new Size(76, 32)
            };
            feedButton = new PillButton("喂给穗光", ButtonTone.Primary) {
                Font = buttonFont,
                Location = new Point(402, 562),
                Size = new Size(152, 32)
            };
            feedButton.Click += delegate { ConfirmFeed(); };

            Controls.AddRange(new Control[] { banner, satietyCard, cardHost, selectionHint, customDirBtn, closeBtn, feedButton });
            AcceptButton = feedButton;
            CancelButton = closeBtn;
            UpdateSelectionUI();
            ResumeLayout(true);
        }

        private void OpenCustomFolder()
        {
            string dir = CustomFoodLoader.EnsureUserFolder();
            if (String.IsNullOrEmpty(dir)) return;
            try { Process.Start("explorer.exe", dir); }
            catch { }
        }

        private void SelectFood(FoodItem item)
        {
            selectedItem = item;
            for (int i = 0; i < cards.Length; i++)
                cards[i].Selected = item != null && cards[i].Item.Index == item.Index;
            UpdateSelectionUI();
        }

        private void UpdateSelectionUI()
        {
            if (selectedItem == null)
            {
                feedButton.Enabled = false;
                feedButton.Text = "暂无食物";
                selectionHint.Text = String.Empty;
                return;
            }
            int stock = preferences.FoodCount(selectedItem);
            string styleTag = !String.IsNullOrEmpty(selectedItem.CustomPosePath)
                ? "自定义专属动作" : FoodCatalog.StyleLabel(selectedItem.EatStyle);
            feedButton.Enabled = stock > 0;
            feedButton.Text = stock > 0
                ? String.Format("喂给穗光 (+{0})", selectedItem.SatietyGain)
                : "该食物已吃完";
            selectionHint.Text = stock > 0
                ? String.Format("已选：{0}（{1} · 剩余 {2} 份 · 双击直接喂食）", selectedItem.Name, styleTag, stock)
                : "当前存粮已消耗完，食物获取途径暂未开放~";
        }

        private void ConfirmFeed()
        {
            if (selectedItem == null || preferences.FoodCount(selectedItem) <= 0) return;
            DialogResult = DialogResult.OK;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                dialogFont.Dispose();
                sectionFont.Dispose();
                smallFont.Dispose();
                buttonFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private sealed class SatietyStatusPanel : Control
        {
            private readonly int value;
            private readonly Font titleFont = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            private readonly Font valueFont = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold);
            private readonly Font chipFont = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold);
            private readonly Font noteFont = new Font("Microsoft YaHei UI", 8.1f);

            internal SatietyStatusPanel(int value)
            {
                this.value = SatietySystem.Clamp(value);
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                if (SystemInformation.HighContrast)
                {
                    g.Clear(SystemColors.Window);
                    TextRenderer.DrawText(g, String.Format("当前饱食度：{0}/100 ({1})", value, SatietySystem.StatusLabel(value)),
                        titleFont, new Rectangle(12, 12, Width - 24, 24), SystemColors.WindowText, TextFormatFlags.Left);
                    return;
                }

                g.Clear(Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : DialogPalette.Canvas);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color accent = SatietySystem.StatusColor(value);
                bool hungry = value < SatietySystem.HungryThreshold;
                RectangleF card = new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f);
                DialogPalette.DrawRoundedRect(g, card, 12f,
                    hungry ? Color.FromArgb(255, 248, 249) : DialogPalette.Card,
                    hungry ? Color.FromArgb(240, 194, 202) : DialogPalette.CardBorder, 1.15f);

                TextRenderer.DrawText(g, "当前饱食度", titleFont, new Rectangle(14, 10, 90, 24),
                    DialogPalette.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                string label = SatietySystem.StatusLabel(value);
                Size ls = TextRenderer.MeasureText(g, label, chipFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                Rectangle pill = new Rectangle(104, 12, ls.Width + 16, 20);
                DialogPalette.DrawRoundedRect(g, pill, 10f, Color.FromArgb(28, accent), Color.FromArgb(72, accent), 1f);
                TextRenderer.DrawText(g, label, chipFont, pill, accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                string numStr = value + " / 100";
                TextRenderer.DrawText(g, numStr, valueFont, new Rectangle(Width - 110, 8, 96, 26),
                    accent, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                int barX = 14, barY = 41, barW = Width - 28, barH = 12;
                RectangleF track = new RectangleF(barX, barY, barW, barH);
                using (GraphicsPath tp = PetMenuTheme.Round(track, barH / 2f))
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(232, 239, 248)))
                    g.FillPath(tb, tp);

                if (value > 0)
                {
                    float fw = Math.Max(barH, barW * (value / 100f));
                    RectangleF fillRect = new RectangleF(barX, barY, Math.Min(barW, fw), barH);
                    Color lighter = Color.FromArgb(Math.Min(255, accent.R + 48), Math.Min(255, accent.G + 46), Math.Min(255, accent.B + 32));
                    using (GraphicsPath fp = PetMenuTheme.Round(fillRect, barH / 2f))
                    using (LinearGradientBrush grad = new LinearGradientBrush(fillRect, lighter, accent, LinearGradientMode.Horizontal))
                        g.FillPath(grad, fp);
                }

                float tickX = barX + barW * (SatietySystem.HungryThreshold / 100f);
                Color tickColor = value >= SatietySystem.HungryThreshold
                    ? Color.FromArgb(195, 255, 255, 255)
                    : Color.FromArgb(155, 214, 112, 122);
                using (Pen tick = new Pen(tickColor, 1.6f))
                    g.DrawLine(tick, tickX, barY + 1, tickX, barY + barH - 1);

                string footer = hungry
                    ? "低于 30 会进入饥肠辘辘状态，不愿走动和荡秋千哦 · 每 6 分钟 -1"
                    : "每 6 分钟自动 -1 · 吃糖 +3 · 吃文件 +5 · 满 100 后仍可继续喂食";
                TextRenderer.DrawText(g, footer, noteFont, new Rectangle(14, 58, Width - 28, 20),
                    hungry ? DialogPalette.DangerText : DialogPalette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    titleFont.Dispose();
                    valueFont.Dispose();
                    chipFont.Dispose();
                    noteFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        private sealed class FoodCard : Control
        {
            internal readonly FoodItem Item;
            private readonly int stock;
            private readonly Font nameFont = new Font("Microsoft YaHei UI", 9.6f, FontStyle.Bold);
            private readonly Font badgeFont = new Font("Microsoft YaHei UI", 8.0f, FontStyle.Bold);
            private readonly Font descFont = new Font("Microsoft YaHei UI", 8.0f);
            private bool selected, hovered;

            internal bool Selected
            {
                get { return selected; }
                set { if (selected != value) { selected = value; Invalidate(); } }
            }

            internal FoodCard(FoodItem item, int stock)
            {
                Item = item;
                this.stock = stock;
                Cursor = stock > 0 ? Cursors.Hand : Cursors.Default;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.StandardDoubleClick, true);
                AccessibleName = item.Name;
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                bool empty = stock <= 0;
                if (SystemInformation.HighContrast)
                {
                    g.Clear(selected ? SystemColors.Highlight : SystemColors.Window);
                    TextRenderer.DrawText(g, String.Format("{0} (+{1}) ×{2}", Item.Name, Item.SatietyGain, stock),
                        nameFont, new Rectangle(8, 8, Width - 16, 24),
                        selected ? SystemColors.HighlightText : SystemColors.WindowText, TextFormatFlags.Left);
                    return;
                }

                g.Clear(Parent != null && Parent.BackColor.A == 255 ? Parent.BackColor : DialogPalette.Canvas);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color bg = empty ? Color.FromArgb(245, 247, 250) :
                    selected ? Color.FromArgb(236, 246, 255) :
                    hovered ? Color.FromArgb(250, 253, 255) : DialogPalette.Card;
                Color border = empty ? Color.FromArgb(222, 228, 236) :
                    selected ? Color.FromArgb(78, 138, 214) :
                    hovered ? Color.FromArgb(168, 200, 236) : DialogPalette.CardBorder;

                RectangleF rect = new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f);
                DialogPalette.DrawRoundedRect(g, rect, 11f, bg, border, selected ? 1.7f : 1f);

                int tileSize = Math.Min(56, Height - 20);
                RectangleF tile = new RectangleF(11, (Height - tileSize) * .5f, tileSize, tileSize);
                DialogPalette.DrawRoundedRect(g, tile, 10f,
                    empty ? Color.FromArgb(236, 239, 244) : Item.Tint,
                    empty ? Color.FromArgb(218, 224, 232) : Color.FromArgb(60, Item.Accent), 1f);
                FoodArt.DrawIcon(g, Item, RectangleF.Inflate(tile, -3, -3), empty ? .42f : 1f);

                int textLeft = (int)tile.Right + 10;
                int rightEdge = Width - 10;

                string gainStr = "+" + Item.SatietyGain + " 饱食";
                Size gs = TextRenderer.MeasureText(g, gainStr, badgeFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int gw = gs.Width + 12;
                Rectangle gainRect = new Rectangle(rightEdge - gw, 10, gw, 19);
                DialogPalette.DrawRoundedRect(g, gainRect, 9f,
                    empty ? Color.FromArgb(235, 239, 244) : Item.Tint,
                    Color.Transparent, 0f);
                TextRenderer.DrawText(g, gainStr, badgeFont, gainRect,
                    empty ? DialogPalette.Hint : Item.Accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, Item.Name, nameFont,
                    new Rectangle(textLeft, 9, Math.Max(40, gainRect.Left - textLeft - 4), 21),
                    empty ? DialogPalette.Hint : DialogPalette.Ink,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                TextRenderer.DrawText(g, Item.Description, descFont,
                    new Rectangle(textLeft, 32, rightEdge - textLeft, 22),
                    empty ? DialogPalette.Hint : DialogPalette.Muted,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string styleLabel = !String.IsNullOrEmpty(Item.CustomPosePath)
                    ? "专属动作" : FoodCatalog.StyleLabel(Item.EatStyle);
                TextRenderer.DrawText(g, styleLabel, descFont,
                    new Rectangle(textLeft, Height - 24, 90, 16),
                    empty ? DialogPalette.Hint : Color.FromArgb(124, 144, 168),
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                string stockStr = empty ? "已吃完" : "剩余 " + stock + " 份";
                TextRenderer.DrawText(g, stockStr, badgeFont,
                    new Rectangle(rightEdge - 86, Height - 24, 86, 16),
                    empty ? DialogPalette.DangerText : (selected ? DialogPalette.Accent : DialogPalette.Muted),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    nameFont.Dispose();
                    badgeFont.Dispose();
                    descFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
