using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SuiGuang
{
    internal sealed class PetWindow : Form
    {
        private const int EdgeMargin = 104;
        private const int EdgeDockOffset = 80;
        private const int BottomDockOffset = 2;
        private const int EdgeSnapZone = 48;
        private const int BottomSnapZone = 42;
        private const int TopSnapOffset = 272;
        private const int TopDockOffset = HangingSwing.AnchorDrop;
        private const int TopSnapZone = 36;
        private const int SwingPadding = 162;
        private const float SideDockDrop = 8f;

        private static readonly float[] Sizes = { .75f, 1f, 1.30f };
        private static readonly string[] PatLines = {
            "嘿嘿，再摸摸头！",
            "今天也闪闪发光！",
            "你一来，我就满电啦！",
            "给你一片幸运叶！",
            "唔……暖呼呼的好舒服呀～",
            "头发会被摸乱的……不过可以再摸一下！",
            "被你摸摸头，心情一下子就放晴啦！",
            "呼噜呼噜……穗光充电完成！",
            "好软的手心，像晒了太阳一样暖～",
            "嘿嘿，头顶的呆毛也在开心地晃哦！",
            "再多夸夸穗光嘛，我会更努力陪你的！",
            "收到一份今日份的温柔！",
            "哎呀，叶子发夹差点被你蹭歪啦～",
            "感觉整个人都要飘起来了呢！",
            "只要你在，每天都是好天气！",
            "唔嘿嘿，好痒呀……但是好喜欢！",
            "把好运气悄悄分你一半！",
            "被这样摸着头，烦恼一下就飞走啦～"
        };
        private static readonly string[] TreatLines = {
            "唔，是柠檬味的！",
            "甜甜的，分你一颗！",
            "糖果也会闪闪发光！",
            "哇——正好是我最喜欢的草莓牛奶味！",
            "咔嚓咔嚓，是会冒气泡的汽水糖！",
            "接住啦！一颗不落全进兜里！",
            "含在嘴里凉丝丝的，像夏天的风～",
            "是蜂蜜柚子味！今天的幸福值爆表啦！",
            "好漂亮的水果糖，舍不得马上咬碎呢～",
            "藏进小口袋里，待会儿再慢慢品尝！",
            "唔姆唔姆……甜到眼睛都要眯起来啦！",
            "谢谢你的投喂！穗光元气值 +100！",
            "这颗糖亮晶晶的，好像星星掉下来一样！",
            "酸酸甜甜的青苹果味，精神一下就来啦！",
            "吃颗糖补充能量，继续一起加油吧！",
            "哇，包装纸也好可爱，我要好好收起来！",
            "甜滋滋的味道，感觉今天会有好事发生！",
            "嘿嘿，你果然最懂穗光喜欢吃什么啦～"
        };
        private static readonly string[] CandyRefusalLines = {
            "糖吃多了对牙齿不好呀～",
            "今天已经吃够五颗啦，明天再吃吧！",
            "唔，要乖乖克制一下，不能再贪吃糖果啦～",
            "再吃下去会蛀牙的，剩下的留给明天好不好？"
        };
        private static readonly string[] QuietShushLines = {
            "嘘——现在是安静时间哦……",
            "嘘~ 小声一点，我在看书呢。",
            "嘘……陪你安安静静待一会儿。",
            "嘘~ 先别出声，这一页正精彩呢……",
            "嘘——安静模式中，不要打扰我啦。",
            "嘘~ 等退出安静模式再陪你玩哦。",
            "嘘……轻轻的，别把书页惊醒啦。",
            "嘘~ 安静一会儿会更舒服哦。"
        };
        private static readonly string[] FocusAngryLines = {
            "专注一点啦！",
            "哼！现在是专注时间，不许分心！",
            "别摸鱼啦，快把手头的事做完！",
            "盯——快把注意力收回去！",
            "我都还在认真学习呢，你也要专心一点！",
            "现在不能玩哦，等专注结束再找我嘛！",
            "哼，又想偷懒啦？快继续专注！",
            "专注专注！坚持完这一段就休息啦！"
        };
        private static readonly string[] DockLines = {
            "靠在屏幕边休息一下~", "贴好啦，我在这儿陪你！", "这里视野刚刚好！"
        };
        private static readonly string[] BegFoodLines = {
            "肚子咕噜噜叫啦……给我一点吃的嘛～",
            "好饿好饿，右键打开食品栏喂我好不好？",
            "穗光电量告急！急需美食充能……",
            "唔……走不动路了，想吃热乎乎的肉夹馍和包子～",
            "盯——有没有甜甜的糖葫芦呀？",
            "肚子空空的，快投喂一点小点心嘛！",
            "呜呜，饿得头顶呆毛都要垂下来啦……",
            "先喂饱穗光，我马上就恢复元气陪你玩！",
            "好想吃拉面或者大包子呀，拜托拜托～",
            "咕噜……这是肚子在向你发出求助信号哦！"
        };
        private static readonly string[] SwingHungryLines = {
            "肚子咕噜噜的，现在没力气荡秋千啦……",
            "揉揉肚子……太饿了，不肯荡秋千，先喂我吃东西嘛～",
            "唔，饿着肚子荡秋千会头晕的，右键喂我吧！",
            "想吃饱了再荡高高……现在只想安静坐着。",
            "肚子空空的荡不动呀，快打开食品栏给我加餐～",
            "揉揉小肚子……没有美食补充能量就不荡啦！"
        };
        private static readonly Pose[] IdleActions = { Pose.LookAround, Pose.Stretch, Pose.Yawn };
        private static readonly Reaction[] ClickActions = {
            new Reaction(Pose.Cheer, "穗光能量，满格！", 1.45),
            new Reaction(Pose.Pout, "哼，给我一颗糖就好啦！", 1.5),
            new Reaction(Pose.Wave, "嗨！我在这儿。", 1.45),
            new Reaction(Pose.Shy, "嘿嘿，有点害羞……", 1.45)
        };

        private struct Reaction
        {
            internal readonly Pose Action;
            internal readonly string Line;
            internal readonly double Duration;
            internal readonly int Variant;

            internal Reaction(Pose action, string line, double duration, int variant = 0)
            {
                Action = action;
                Line = line;
                Duration = duration;
                Variant = variant;
            }
        }

        private readonly PetPreferences settings;
        private readonly SatietySystem satiety;
        private readonly PetArt art = new PetArt();
        private readonly Icon icon = PetArt.LoadIcon();
        private readonly NotifyIcon tray;
        private readonly PetMenu menu;
        private readonly Timer frameTimer = new Timer { Interval = 16 };
        private readonly Timer focusTicker = new Timer { Interval = 250 };
        private readonly Timer reminderTicker = new Timer { Interval = 200 };
        private readonly FocusTimer focus = new FocusTimer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Random random = new Random();
        private readonly DragSpring dragSpring = new DragSpring();
        private readonly SwingMotion swingMotion = new SwingMotion();
        private readonly IconBites iconBites = new IconBites();
        private readonly NightSleep nightSleep = new NightSleep();
        private readonly PetMenuItem visibility, roamItem, edgeSnapItem, topMostItem;
        private readonly PetMenuItem quietItem, focusMenu, focus25, focus50, focus60, focusCustom, focusPause, focusEnd;
        private readonly PetMenuItem reminderItem;
        private readonly PetMenuItem pantryItem, patItem, treatItem, sizeMenu, homeItem, putDownIconItem;
        private readonly PetMenuItem[] sizeItems = new PetMenuItem[3];

        private LayeredSurface surface;
        private Point position, pointerStart, dragStart, latestDragPointer, landingFrom, landingTo, lastCursor;
        private PointF gripOffset;
        private float scale = 1f, landingGap, dockWeight, quietWeight, studyWeight, lookX, lookY, focusProgress;
        private bool pointerHeld, dragging, ambient, resourcesDisposed;
        private bool bitePointer, sleepPointer, restrictedTapMoved, preparingToSleep;
        private volatile bool monitorChanged;
        private volatile bool desktopLocked;
        private bool reminderEditing, focusEditing, pantryEditing, reminderPreparing;
        private double pressedAt, poseStart, poseEnd, speechStart, speechEnd, nextWalk, nextIdleAction;
        private double lastDragSample, lastFrameTime, lastSatietyTime, lastCursorMovedAt, walkX, walkDuration;
        private double dockClock, quietStarted, seatTime, companionNodAt = double.NegativeInfinity;
        private double readingAge, nextPageAt = 4.3, pageTurnAt = double.NegativeInfinity;
        private double studyTime, modeGuardStart = double.NegativeInfinity, modeGuardEnd;
        private double swingRubStart = double.NegativeInfinity, swingRubEnd;
        private int walkOrigin, walkTarget, dockLineIndex;
        private int lastPatLine = -1, lastTreatLine = -1, lastRefusalLine = -1, lastShushLine = -1, lastAngryLine = -1;
        private int lastPatVariant = -1, lastTreatVariant = -1, activeVariant, modeGuardKind;
        private int lastBegVariant = -1, lastBegLine = -1, lastSwingRubLine = -1, lastFoodLine = -1;
        private int activeFoodIndex;
        private Pose pose;
        private Reaction pendingReaction;
        private Task<DroppedItem> iconRequest;
        private Task<DeletionResult> deletionRequest;
        private DroppedItem heldItem;
        private bool discardIconRequest;
        private EdgeDock dock, dragOriginDock, visualDock;
        private string speech, focusStatus, pendingFocusReminder;
        private ReminderOverlay reminderOverlay;
        private ReminderEntry announcedReminder;

        private bool Still { get { return settings.Quiet || seatTime > 0 || focus.Phase != FocusPhase.Off; } }
        private bool SleepLocked { get { return preparingToSleep || nightSleep.Amount > 0; } }
        private bool InFocusMode { get { return focus.Phase == FocusPhase.Focus; } }
        private bool IsGuardedMode { get { return InFocusMode || settings.Quiet; } }

        internal PetWindow(bool temporary)
        {
            if (!temporary) FoodCatalog.LoadCustomFoods();
            settings = new PetPreferences(temporary);
            satiety = new SatietySystem(settings.Satiety);
            dock = settings.EdgeSnap ? settings.Dock : EdgeDock.None;
            visualDock = dock;
            dockWeight = dock != EdgeDock.None ? 1f : 0f;
            quietWeight = settings.Quiet ? 1f : 0f;
            if (dock == EdgeDock.Top && satiety.IsHungry) swingMotion.SettleQuietly();

            Text = Program.WindowTitle;
            Icon = icon;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = settings.TopMost;
            AllowDrop = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Opaque, true);

            menu = new PetMenu(icon);
            menu.AddSection("互动");
            pantryItem = Item("食品栏…", MenuGlyph.Pantry, OpenPantry);
            patItem = Item("摸摸头", MenuGlyph.Pat, Pat);
            treatItem = Item("给颗糖", MenuGlyph.Candy, Treat);
            putDownIconItem = Item("放下图标", MenuGlyph.PutDown, PutDownIcon);
            menu.Items.Add(putDownIconItem);
            menu.Items.Add(pantryItem);
            menu.Items.Add(patItem);
            menu.Items.Add(treatItem);

            menu.AddSection("陪伴");
            focusMenu = new PetMenuItem("专注计时", MenuGlyph.Focus) { DropDown = menu.Submenu() };
            focus25 = Item("专注 25 分钟", MenuGlyph.Focus, delegate { StartFocus(25); });
            focus50 = Item("专注 50 分钟", MenuGlyph.Focus, delegate { StartFocus(50); });
            focus60 = Item("专注 1 小时", MenuGlyph.Focus, delegate { StartFocus(60); });
            focusCustom = Item("自定义时长…", MenuGlyph.CustomTime, EditCustomFocus);
            focusPause = Item("暂停计时", MenuGlyph.Pause, ToggleFocusPause);
            focusEnd = Item("结束计时", MenuGlyph.Stop, EndFocus);
            focusMenu.DropDownItems.AddRange(new ToolStripItem[] {
                focus25, focus50, focus60, focusCustom, new ToolStripSeparator(), focusPause, focusEnd
            });
            focusMenu.DropDownOpening += delegate { RefreshFocusMenu(); };
            menu.Items.Add(focusMenu);
            reminderItem = Item("提醒…", MenuGlyph.Bell, EditReminder);
            menu.Items.Add(reminderItem);
            quietItem = Item("安静模式", MenuGlyph.Book, ToggleQuiet, MenuMark.Switch);
            menu.Items.Add(quietItem);

            menu.AddSection("桌面");
            PetMenuItem desktop = new PetMenuItem("桌面设置", MenuGlyph.Controls) { DropDown = menu.Submenu() };
            sizeMenu = new PetMenuItem("大小", MenuGlyph.Resize) { DropDown = menu.Submenu() };
            string[] sizeNames = { "小", "标准", "大" };
            for (int i = 0; i < sizeItems.Length; i++)
            {
                int selected = i;
                sizeItems[i] = Item(sizeNames[i], MenuGlyph.None, delegate { SetSize(selected); }, MenuMark.Choice);
                sizeMenu.DropDownItems.Add(sizeItems[i]);
            }
            roamItem = Item("自动散步", MenuGlyph.Walk, ToggleWalk, MenuMark.Switch);
            edgeSnapItem = Item("边缘吸附", MenuGlyph.Dock, ToggleEdgeSnap, MenuMark.Switch);
            topMostItem = Item("保持置顶", MenuGlyph.Pin, ToggleTopMost, MenuMark.Switch);
            desktop.DropDownItems.AddRange(new ToolStripItem[] { sizeMenu, roamItem, edgeSnapItem, topMostItem });
            menu.Items.Add(desktop);
            homeItem = Item("回到屏幕右下角", MenuGlyph.Home, ResetPosition);
            menu.Items.Add(homeItem);
            menu.Items.Add(new ToolStripSeparator());
            visibility = Item("暂时隐藏", MenuGlyph.Hide, ToggleVisibility);
            menu.Items.Add(visibility);
            menu.Items.Add(Item("退出穗光", MenuGlyph.Exit, Close));
            menu.Opening += delegate
            {
                double openNow = clock.Elapsed.TotalSeconds;
                AdvanceSatiety(openNow);
                if (pose == Pose.Walking) StopWalking();
                CancelAmbient();
                ScheduleIdleBehavior(openNow);
                RefreshMenu();
            };
            menu.Closed += delegate { ScheduleIdleBehavior(clock.Elapsed.TotalSeconds); };

            tray = new NotifyIcon { Text = "穗光 · 桌面宠物", Icon = icon, ContextMenuStrip = menu, Visible = true };
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) RestorePet(); };

            RefreshMenu();
            if (settings.Position.HasValue)
            {
                position = settings.Position.Value;
                UpdatePlacement(true);
            }
            else
            {
                SetHome();
            }
            Bounds = new Rectangle(SurfaceLocation(), SurfaceDimensions());
            if (!Still && !NightSleep.IsNight(DateTime.Now))
                Say(satiety.IsHungry ? "唔……肚子好饿呀，右键打开食品栏喂喂我嘛～" : "今天也一起加油呀！", 4.3);
            double now = clock.Elapsed.TotalSeconds;
            lastFrameTime = now;
            lastSatietyTime = now;
            quietStarted = now;
            ScheduleWalk(now);
            ScheduleIdleBehavior(now);
            frameTimer.Tick += OnFrame;
            focusTicker.Tick += delegate { UpdateFocus(DateTime.UtcNow); };
            reminderTicker.Tick += OnReminderTick;
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= Native.Layered | Native.NoActivate | Native.ToolWindow;
                return parameters;
            }
        }

        protected override void WndProc(ref Message message)
        {
            switch (message.Msg)
            {
                case 0x0021: // WM_MOUSEACTIVATE
                    message.Result = new IntPtr(3); // MA_NOACTIVATE
                    return;
                case 0x02e0: // WM_DPICHANGED
                    monitorChanged = true;
                    message.Result = IntPtr.Zero;
                    return;
                case Native.ShowPetMessage:
                    RestorePet();
                    message.Result = IntPtr.Zero;
                    return;
            }
            base.WndProc(ref message);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            DrawFrame(clock.Elapsed.TotalSeconds);
            frameTimer.Start();
            reminderTicker.Enabled = settings.Reminder != null;
        }

        protected override void OnPaint(PaintEventArgs e) { }
        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnDragEnter(DragEventArgs e) { SetDropEffect(e); }
        protected override void OnDragOver(DragEventArgs e) { SetDropEffect(e); }

        private void SetDropEffect(DragEventArgs e)
        {
            e.Effect = CanReceiveIcon(e) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private bool CanReceiveIcon(DragEventArgs e)
        {
            if (resourcesDisposed || reminderOverlay != null || SleepLocked || IsGuardedMode || dragging || pointerHeld || heldItem != null || iconRequest != null ||
                deletionRequest != null || menu.Visible ||
                surface == null || !IconDrop.Accepts(e))
                return false;
            Point at = PointToClient(new Point(e.X, e.Y));
            Bitmap bitmap = surface.Bitmap;
            return at.X >= 0 && at.Y >= 0 && at.X < bitmap.Width && at.Y < bitmap.Height &&
                bitmap.GetPixel(at.X, at.Y).A >= 75;
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            e.Effect = DragDropEffects.None;
            if (!CanReceiveIcon(e)) return;
            string path = IconDrop.ReadPath(e);
            if (path == null) return;
            discardIconRequest = false;
            iconRequest = Task.Factory.StartNew(() => DroppedItem.Load(path), TaskCreationOptions.DenyChildAttach);
            e.Effect = DragDropEffects.Copy;
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
        }

        private void FinishIconDrop()
        {
            if (iconRequest == null || !iconRequest.IsCompleted) return;
            Task<DroppedItem> completed = iconRequest;
            iconRequest = null;
            if (completed.IsFaulted)
            {
                GC.KeepAlive(completed.Exception);
                if (!discardIconRequest) Say("无法读取这个项目", 3);
                return;
            }
            if (completed.IsCanceled) return;
            DroppedItem item = completed.Result;
            if (discardIconRequest || pointerHeld || dragging)
            {
                if (item != null) item.Dispose();
                return;
            }
            if (item == null)
            {
                Say("无法读取这个项目", 3);
                return;
            }
            heldItem = item;
            RequestReaction(new Reaction(Pose.HugIcon, null, double.PositiveInfinity));
            if (menu.Visible) RefreshMenu();
        }

        private void ClearHeldItem()
        {
            if (heldItem == null) return;
            heldItem.Dispose();
            heldItem = null;
            iconBites.Reset();
        }

        private void PutDownIcon()
        {
            if (heldItem == null) return;
            ClearHeldItem();
            if (pendingReaction.Action == Pose.HugIcon) pendingReaction = new Reaction();
            if (pose == Pose.HugIcon) Animate(Pose.Idle, 0);
            RefreshMenu();
            ScheduleWalk(clock.Elapsed.TotalSeconds);
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || pointerHeld || reminderOverlay != null) return;
            if (iconRequest != null) discardIconRequest = true;
            pointerHeld = true;
            dragging = false;
            sleepPointer = SleepLocked;
            bitePointer = heldItem != null;
            restrictedTapMoved = false;
            pressedAt = clock.Elapsed.TotalSeconds;
            pointerStart = Cursor.Position;
            dragStart = position;
            dragOriginDock = dock;
            if (!sleepPointer)
            {
                StopWalking();
                CancelAmbient();
            }
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) ReleasePointer(clock.Elapsed.TotalSeconds);
            if (e.Button == MouseButtons.Right && !pointerHeld && !SleepLocked && reminderOverlay == null)
            {
                StopWalking();
                menu.Show(Cursor.Position);
            }
        }

        private void ReleasePointer(double now)
        {
            if (!pointerHeld) return;
            Point pointer = Cursor.Position;
            TrackPointer(pointer);
            pointerHeld = false;
            Capture = false;
            if (sleepPointer)
            {
                if (!restrictedTapMoved && now - pressedAt <= .85) WakeFromTap(now);
                return;
            }
            if (bitePointer)
            {
                if (!restrictedTapMoved && now - pressedAt <= .85 && heldItem != null) iconBites.Queue();
                return;
            }
            ScheduleWalk(now);
            ScheduleIdleBehavior(now);
            if (dragging)
            {
                LandAtCurrentPosition();
                return;
            }
            if (now - pressedAt <= .85) ReactToTap();
        }

        private void TrackPointer(Point pointer)
        {
            double now = clock.Elapsed.TotalSeconds;
            int dx = pointer.X - pointerStart.X;
            int dy = pointer.Y - pointerStart.Y;
            bool moved = Math.Abs(dx) > 4 * scale || Math.Abs(dy) > 4 * scale;
            if (bitePointer || sleepPointer)
            {
                restrictedTapMoved |= moved;
                return;
            }
            if (!dragging && moved)
            {
                dragging = true;
                dock = EdgeDock.None;
                pendingReaction = new Reaction();
                gripOffset = new PointF((pointerStart.X - dragStart.X) / scale, (pointerStart.Y - dragStart.Y) / scale);
                latestDragPointer = pointerStart;
                dragSpring.Reset();
                lastDragSample = Math.Max(pressedAt, now - .032);
                speech = null;
                pose = Pose.Idle;
                poseStart = now;
            }
            if (!dragging) return;
            double elapsed = now - lastDragSample;
            if (elapsed >= .006)
            {
                dragSpring.Step((pointer.X - latestDragPointer.X) / scale, (pointer.Y - latestDragPointer.Y) / scale, elapsed, true);
                lastDragSample = now;
                latestDragPointer = pointer;
            }
            Point target = new Point(pointer.X - ScalePixels(gripOffset.X), pointer.Y - ScalePixels(gripOffset.Y));
            if (target == position) return;
            position = target;
            UpdatePlacement(false);
            position = new Point(pointer.X - ScalePixels(gripOffset.X), pointer.Y - ScalePixels(gripOffset.Y));
        }

        private void LandAtCurrentPosition()
        {
            lastDragSample = clock.Elapsed.TotalSeconds;
            dragging = false;
            landingFrom = position;
            UpdatePlacement(false);

            Rectangle area = Native.WorkArea(position);
            dock = settings.EdgeSnap ? PickDockEdge(area, position, scale) : EdgeDock.None;
            settings.Dock = dock;
            position.Y += ScalePixels(DockMotion.IsSide(dock) ? SideDockDrop : LandingMotion.DropDistance);
            UpdatePlacement(true);

            landingTo = position;
            landingGap = (landingTo.Y - landingFrom.Y) / scale;
            position = landingFrom;
            settings.Save(landingTo);
            if (dock == EdgeDock.Top)
            {
                if (satiety.IsHungry) swingMotion.SettleQuietly();
                else swingMotion.SeedFromDrag(dragSpring.Angle);
            }
            swingRubEnd = 0;
            Animate(Pose.Land, LandingMotion.Duration);

            if (dock != EdgeDock.None && dock != EdgeDock.Top && dock != dragOriginDock && !Still)
            {
                Say(DockLines[dockLineIndex], 2.7);
                dockLineIndex = (dockLineIndex + 1) % DockLines.Length;
            }
        }

        internal static EdgeDock PickDockEdge(Rectangle area, Point anchor, float scale)
        {
            float left = Math.Max(0, (anchor.X - area.Left) / scale - EdgeDockOffset) / EdgeSnapZone;
            float right = Math.Max(0, (area.Right - anchor.X) / scale - EdgeDockOffset) / EdgeSnapZone;
            float top = Math.Max(0, (anchor.Y - area.Top) / scale - TopSnapOffset + 18) / TopSnapZone;
            float bottom = Math.Max(0, (area.Bottom - anchor.Y) / scale - BottomDockOffset - LandingMotion.DropDistance) / BottomSnapZone;
            float side = Math.Min(left, right);
            float vertical = Math.Min(top, bottom);
            if (side > 1 && vertical > 1) return EdgeDock.None;
            if (side <= vertical) return left <= right ? EdgeDock.Left : EdgeDock.Right;
            return top <= bottom ? EdgeDock.Top : EdgeDock.Bottom;
        }

        private void OnFrame(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            AdvanceSatiety(now);
            if (reminderOverlay != null)
            {
                lastFrameTime = now;
                AdvanceReminder(now);
                if (reminderOverlay != null) return;
            }
            if (!Visible) return;
            double dt = Math.Max(0, Math.Min(.10, now - lastFrameTime));
            lastFrameTime = now;
            FinishDeletion();
            FinishIconDrop();

            if (monitorChanged)
            {
                monitorChanged = false;
                if (pose == Pose.Walking) StopWalking();
                UpdatePlacement(!dragging);
            }
            if (pointerHeld)
            {
                if (Native.IsPrimaryButtonHeld()) TrackPointer(Cursor.Position);
                else ReleasePointer(now);
            }
            if (speech != null && now >= speechEnd) speech = null;
            if (modeGuardKind != 0 && now >= modeGuardEnd) modeGuardKind = 0;
            if (dock != EdgeDock.Top || dragging || !satiety.IsHungry) swingRubEnd = 0;
            if (pose == Pose.Land)
            {
                dragSpring.Advance(0, now - lastDragSample, false);
                lastDragSample = now;
                if (!pointerHeld)
                {
                    double age = now - poseStart;
                    LandingSample landing = LandingAt(age);
                    float eased = ChibiMotion.Ease(age / .22);
                    position = new Point(landingFrom.X + (int)Math.Round((landingTo.X - landingFrom.X) * eased),
                        landingTo.Y + ScalePixels(landing.OffsetY));
                }
            }
            if (pose != Pose.Walking && now >= poseEnd)
            {
                pose = Pose.Idle;
                ambient = false;
            }

            bool wasSleeping = SleepLocked;
            bool night = UpdateSleepRequest(DateTime.Now, now);
            reminderPreparing = settings.Reminder != null && ReadyForReminder(DateTime.UtcNow, now);
            if (reminderPreparing)
            {
                if (pose == Pose.Walking) StopWalking();
                CancelAmbient();
            }
            quietWeight = MoveWeight(quietWeight, settings.Quiet, dt * 2.3);
            bool canDock = !reminderPreparing && !SleepLocked && pendingReaction.Action == Pose.Idle && !dragging &&
                dock != EdgeDock.None && (pose == Pose.Idle || pose == Pose.Land);
            if (dockWeight <= 0 && canDock && visualDock != dock)
            {
                visualDock = dock;
                dockClock = 0;
            }
            dockWeight = MoveWeight(dockWeight, canDock && visualDock == dock, dt * (dragging ? 5.7 : 2.8));
            float dockTempo = 1 - .42f * quietWeight;
            dockClock += dt * dockTempo;
            if (dock == EdgeDock.Top || (visualDock == EdgeDock.Top && dockWeight > 0))
                swingMotion.Advance(dt, dockTempo, satiety.IsHungry);
            else
                swingMotion.Reset();
            UpdateCompanion(now, dt);
            nightSleep.Advance(preparingToSleep && seatTime <= 0 && dockWeight <= 0, dt);
            if (wasSleeping != SleepLocked)
            {
                if (!SleepLocked)
                {
                    ScheduleWalk(now);
                    ScheduleIdleBehavior(now);
                }
                if (menu.Visible) RefreshMenu();
            }
            PlayPendingReaction();
            UpdateHeldIcon(now, dt);

            if (reminderPreparing && dockWeight <= 0 && seatTime <= 0 && BeginReminder()) return;
            if (!night && !SleepLocked && !reminderPreparing && !reminderEditing && !focusEditing && !pantryEditing)
            {
                UpdateIdleBehavior(now);
                UpdateWalking(now);
            }
            UpdateCursorGaze(now, dt);
            DrawFrame(now);
        }

        private void UpdateCursorGaze(double now, double dt)
        {
            float targetX = 0f, targetY = 0f;
            if (!SleepLocked && !dragging && !menu.Visible && reminderOverlay == null)
            {
                Point cursor = Cursor.Position;
                if (cursor != lastCursor)
                {
                    lastCursor = cursor;
                    lastCursorMovedAt = now;
                }
                double idleCursor = now - lastCursorMovedAt;
                float freshness = 1f - ChibiMotion.Ease((idleCursor - 3.2) / 1.4);
                if (freshness > .01f)
                {
                    float faceX = position.X;
                    float faceY = position.Y - (dock == EdgeDock.Top ? 130f : 172f) * scale;
                    float dx = (cursor.X - faceX) / Math.Max(.5f, scale);
                    float dy = (cursor.Y - faceY) / Math.Max(.5f, scale);
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float reach = 1f - ChibiMotion.Ease((dist - 290f) / 190f);
                    if (reach > .01f)
                    {
                        float strength = freshness * reach;
                        targetX = Math.Max(-1f, Math.Min(1f, dx / 135f)) * strength;
                        targetY = Math.Max(-1f, Math.Min(1f, dy / 135f)) * strength;
                    }
                }
            }
            float follow = (float)(1 - Math.Exp(-dt * 8.5));
            lookX += (targetX - lookX) * follow;
            lookY += (targetY - lookY) * follow;
            if (Math.Abs(lookX) < .002f) lookX = 0f;
            if (Math.Abs(lookY) < .002f) lookY = 0f;
        }

        private bool UpdateSleepRequest(DateTime localTime, double now)
        {
            bool night = NightSleep.IsNight(localTime);
            if (night)
            {
                CancelAmbient();
                if (pose == Pose.Walking) StopWalking();
            }
            preparingToSleep = night && nightSleep.ReadyToSleep(now) && pose == Pose.Idle && !dragging &&
                heldItem == null && iconRequest == null && deletionRequest == null && !reminderEditing && !focusEditing && !pantryEditing &&
                focus.Phase == FocusPhase.Off && pendingReaction.Action == Pose.Idle &&
                (SleepLocked || (!pointerHeld && !menu.Visible));
            return night;
        }

        private void UpdateHeldIcon(double now, double dt)
        {
            if (heldItem == null || pose != Pose.HugIcon || now - poseStart < .40 || !iconBites.Advance(dt)) return;
            DroppedItem eaten = heldItem;
            heldItem = null;
            iconBites.Reset();
            GainSatiety(SatietySystem.FileEatGain);
            deletionRequest = Task.Factory.StartNew(() =>
            {
                using (eaten) return eaten.DeletePermanently();
            }, TaskCreationOptions.DenyChildAttach);
            Animate(Pose.SnackJoy, ChibiMotion.SnackJoyDuration);
            ScheduleWalk(poseEnd);
            ScheduleIdleBehavior(poseEnd);
            if (menu.Visible) RefreshMenu();
        }

        private void FinishDeletion()
        {
            if (deletionRequest == null || !deletionRequest.IsCompleted) return;
            Task<DeletionResult> completed = deletionRequest;
            deletionRequest = null;
            if (completed.IsFaulted) GC.KeepAlive(completed.Exception);
            DeletionResult result = completed.Status == TaskStatus.RanToCompletion ? completed.Result : DeletionResult.Failed;
            if (result == DeletionResult.Deleted) Say("已永久删除", 2.6);
            else if (result == DeletionResult.Changed) Say("原项目已移动或更换", 3.2);
            else Say("删除未完成，请检查原位置", 3.5);
        }

        internal void WaitForDeletion()
        {
            if (deletionRequest == null) return;
            try { deletionRequest.Wait(); }
            catch (AggregateException) { }
        }

        private void UpdateCompanion(double now, double dt)
        {
            bool studying = focus.Phase == FocusPhase.Focus;
            if (seatTime <= 0) studyWeight = studying ? 1f : 0f;
            // Finish putting the current furniture away before starting the other seated activity.
            bool canSit = !reminderPreparing && !SleepLocked && pendingReaction.Action == Pose.Idle &&
                (studying || settings.Quiet) && (studyWeight > 0) == studying &&
                !dragging && dock == EdgeDock.None && dockWeight <= 0 && pose == Pose.Idle;
            if (canSit) seatTime = Math.Min(StoolRest.Transition, seatTime + dt);
            else seatTime = Math.Max(0, seatTime - dt *
                (dragging || pose != Pose.Idle ? 5 : pendingReaction.Action != Pose.Idle ? 2.2 : 1.3));
            if (canSit && seatTime >= StoolRest.Transition && !pointerHeld && !menu.Visible)
            {
                if (studying)
                {
                    if (!focus.Paused) studyTime += dt;
                }
                else
                {
                    readingAge += dt;
                    if (readingAge >= nextPageAt) TurnPage(now);
                }
            }
        }

        private static float MoveWeight(float current, bool active, double step)
        {
            return active ? Math.Min(1f, current + (float)step) : Math.Max(0f, current - (float)step);
        }

        private void DrawFrame(double now)
        {
            Size dimensions = SurfaceDimensions();
            if (surface == null || surface.Bitmap.Size != dimensions)
            {
                if (surface != null) surface.Dispose();
                surface = new LayeredSurface(dimensions.Width, dimensions.Height);
            }
            Point surfaceLoc = SurfaceLocation();
            int pad = SwingPaddingPixels();
            int artLeft = surfaceLoc.X + pad;
            Rectangle area = Native.WorkArea(position);
            float visibleLeft = Math.Max(4f, (area.Left - artLeft) / scale + 6f);
            float visibleRight = Math.Min(PetArt.Width - 4f, (area.Right - artLeft) / scale - 6f);

            PointF grip = new PointF(Math.Max(-108, Math.Min(108, gripOffset.X)), Math.Max(-249, Math.Min(0, gripOffset.Y)));
            float dragRange = 1 - .45f * ChibiMotion.Ease((grip.Y + 165) / 165);
            bool clipToArea = !dragging && (dock != EdgeDock.None || dockWeight > 0);
            RectangleF dockClip = RectangleF.FromLTRB((area.Left - artLeft) / scale, (area.Top - surfaceLoc.Y) / scale,
                (area.Right - artLeft) / scale, (area.Bottom - surfaceLoc.Y) / scale);
            if (!clipToArea)
            {
                float nominalEdgeX = PetArt.AnchorX - EdgeDockOffset;
                dockClip = RectangleF.FromLTRB(nominalEdgeX, PetArt.AnchorY - TopDockOffset,
                    PetArt.Width - nominalEdgeX, PetArt.AnchorY + BottomDockOffset);
            }
            PetFrame frame = new PetFrame {
                Pose = dragging ? Pose.Dragged : pose,
                Dock = visualDock,
                DockWeight = dockWeight,
                DockTime = dockClock,
                SwingPhase = swingMotion.Phase,
                SwingBoost = (float)swingMotion.Boost,
                SwingCalm = 1f - swingMotion.Activity,
                SwingRubTime = now < swingRubEnd ? now - swingRubStart : double.NegativeInfinity,
                Hungry = satiety.IsHungry,
                EatingFood = FoodCatalog.GetByIndex(activeFoodIndex).Kind,
                EatingFoodIndex = activeFoodIndex,
                DockClip = dockClip,
                ClipToDockArea = clipToArea,
                VisibleLeft = visibleLeft,
                VisibleRight = visibleRight,
                Time = now,
                PoseTime = now - poseStart,
                QuietWeight = quietWeight,
                QuietTime = now - quietStarted,
                CompanionTapTime = now - companionNodAt,
                SeatTime = seatTime,
                StudyWeight = studyWeight,
                StudyTime = studyTime,
                PageTurnTime = now - pageTurnAt,
                SleepAmount = nightSleep.Amount,
                BedPose = nightSleep.Pose,
                SleepTime = nightSleep.Time,
                ModeGuardKind = modeGuardKind,
                ModeGuardTime = modeGuardKind != 0 ? now - modeGuardStart : double.NegativeInfinity,
                ActionVariant = activeVariant,
                Speech = SleepLocked || now < speechStart ? null : speech,
                SpeechAge = now - speechStart,
                SpeechDuration = speechEnd - speechStart,
                Status = focusStatus,
                FocusProgress = focusProgress,
                FocusPaused = focus.Paused,
                FocusBreak = focus.Phase == FocusPhase.Break,
                Still = Still,
                LookX = lookX,
                LookY = lookY,
                DragLean = dragSpring.Angle * dragRange,
                DragHair = dragSpring.Hair,
                DragLegs = dragSpring.Legs,
                DragTuck = dragSpring.Tuck,
                Grip = grip
            };
            if (heldItem != null)
            {
                frame.Speech = "吃完将永久删除";
                frame.SpeechAge = 0;
                frame.SpeechDuration = 0;
                if (pose == Pose.HugIcon)
                {
                    frame.HeldIcon = heldItem.Icon;
                    frame.IconBite = iconBites.Frame;
                }
            }
            if (pose == Pose.Land) frame.Landing = LandingAt(frame.PoseTime);
            if (pose == Pose.Walking)
            {
                frame.Facing = Math.Sign(walkTarget - walkOrigin);
                frame.WalkStrength = ChibiMotion.Envelope(frame.PoseTime, walkDuration, .22, .26);
                frame.StepPhase = (float)(WalkGait.NeutralPhase + Math.Abs(walkX - walkOrigin) / scale * Math.PI / WalkGait.StepLength);
                frame.WalkOffset = (float)((walkX - position.X) / scale);
            }
            using (Graphics graphics = Graphics.FromImage(surface.Bitmap))
            {
                graphics.TranslateTransform(pad, 0);
                art.Draw(graphics, scale, frame);
            }
            surface.Present(Handle, surfaceLoc);
        }

        private LandingSample LandingAt(double age)
        {
            return dock == EdgeDock.Top ? LandingMotion.TowardSwing(age, landingGap) : LandingMotion.At(age, landingGap);
        }

        private Point SurfaceLocation()
        {
            return new Point(position.X - ScalePixels(PetArt.AnchorX) - SwingPaddingPixels(),
                position.Y - ScalePixels(PetArt.AnchorY));
        }

        private Size SurfaceDimensions()
        {
            return new Size(ScalePixels(PetArt.Width) + 2 * SwingPaddingPixels(),
                ScalePixels(IsHanging ? PetArt.HangingHeight : PetArt.Height));
        }

        private bool IsHanging { get { return dock == EdgeDock.Top || visualDock == EdgeDock.Top && dockWeight > 0; } }

        private int SwingPaddingPixels() { return IsHanging ? ScalePixels(SwingPadding) : 0; }

        private int ScalePixels(float value) { return (int)Math.Round(value * scale); }

        private void UpdatePlacement(bool clamp)
        {
            Rectangle area = Native.WorkArea(position);
            scale = Sizes[settings.Size] * Native.DpiScale(position);
            scale = Math.Min(scale, Math.Min(area.Width / (float)PetArt.Width, area.Height / (float)PetArt.Height));
            if (clamp)
            {
                int top = area.Top + ScalePixels(dock == EdgeDock.Top ? TopDockOffset : PetArt.AnchorY - 8);
                int bottom = area.Bottom - ScalePixels(BottomDockOffset);
                if (dock == EdgeDock.Left)
                {
                    position.X = area.Left + ScalePixels(EdgeDockOffset);
                }
                else if (dock == EdgeDock.Right)
                {
                    position.X = area.Right - ScalePixels(EdgeDockOffset);
                }
                else
                {
                    int horizontal = dock == EdgeDock.Top
                        ? Math.Min(area.Width / 2, ScalePixels(HangingSwing.SideClearance))
                        : ScalePixels(EdgeMargin);
                    position.X = Clip(position.X, area.Left + horizontal, area.Right - horizontal);
                }
                position.Y = dock == EdgeDock.Top ? top : dock == EdgeDock.Bottom ? bottom : Clip(position.Y, top, bottom);
            }
        }

        private static int Clip(int value, int minimum, int maximum)
        {
            return Math.Min(Math.Max(value, minimum), maximum);
        }

        private void SetHome()
        {
            dock = EdgeDock.None;
            settings.Dock = EdgeDock.None;
            position = Cursor.Position;
            Rectangle area = Native.WorkArea(position);
            UpdatePlacement(false);
            position = new Point(area.Right - ScalePixels(EdgeMargin + 16), area.Bottom - ScalePixels(BottomDockOffset));
            UpdatePlacement(true);
        }

        private void ResetPosition()
        {
            StopWalking();
            SetHome();
            settings.Save(position);
            RestorePet();
            if (!settings.Quiet) Say("我回到自己的小角落啦！", 3.1);
        }

        private void OnDisplayChanged(object sender, EventArgs e) { monitorChanged = true; }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) desktopLocked = true;
            else if (e.Reason == SessionSwitchReason.SessionUnlock) desktopLocked = false;
        }

        private void ScheduleWalk(double now) { nextWalk = now + random.Next(6, 15); }

        private void StopWalking()
        {
            if (pose == Pose.Walking) pose = Pose.Idle;
            ScheduleWalk(clock.Elapsed.TotalSeconds);
        }

        private void UpdateWalking(double now)
        {
            if (pointerHeld || menu.Visible || heldItem != null || !settings.Roam || Still || dock != EdgeDock.None || satiety.IsHungry) return;

            if (pose == Pose.Walking)
            {
                double progress = Math.Min(1, (now - poseStart) / walkDuration);
                double ramp = walkTarget < walkOrigin ? .22 : .18;
                walkX = walkOrigin + (walkTarget - walkOrigin) * WalkTravel(progress, ramp);
                position.X = (int)Math.Round(walkX);
                if (progress >= 1) StopWalking();
            }
            else if (pose == Pose.Idle && speech == null && now >= nextWalk)
            {
                Rectangle area = Native.WorkArea(position);
                int margin = ScalePixels(EdgeMargin);
                int direction = random.Next(2) == 0 ? -1 : 1;
                int roomLeft = position.X - (area.Left + margin);
                int roomRight = area.Right - margin - position.X;
                int room = direction < 0 ? roomLeft : roomRight;
                if (room < ScalePixels(2 * WalkGait.StepLength))
                {
                    direction = -direction;
                    room = direction < 0 ? roomLeft : roomRight;
                }
                int steps = Math.Min(random.Next(3, 8), (int)(room / (scale * WalkGait.StepLength)));
                if (steps < 2)
                {
                    ScheduleWalk(now);
                    return;
                }
                walkOrigin = position.X;
                walkX = walkOrigin;
                walkTarget = walkOrigin + direction * ScalePixels(steps * WalkGait.StepLength);
                walkDuration = Math.Abs(walkTarget - walkOrigin) / (WalkGait.TravelSpeed * scale) + .28;
                pose = Pose.Walking;
                poseStart = now;
            }
        }

        private static double WalkTravel(double progress, double ramp)
        {
            if (progress > 1 - ramp) return 1 - WalkTravel(1 - progress, ramp);
            if (progress >= ramp) return (progress - ramp / 2) / (1 - ramp);
            double p = Math.Max(0, progress / ramp);
            return ramp * p * p * p * (1 - p * .5) / (1 - ramp);
        }

        private void ScheduleIdleBehavior(double now)
        {
            nextIdleAction = now + (satiety.IsHungry ? random.Next(7, 13) : random.Next(12, 21));
        }

        private void UpdateIdleBehavior(double now)
        {
            if (Still || dock != EdgeDock.None || pointerHeld || menu.Visible || pose != Pose.Idle ||
                pendingReaction.Action != Pose.Idle || speech != null || now < nextIdleAction)
                return;
            if (satiety.IsHungry)
            {
                Animate(Pose.HungryIdle, ChibiMotion.HungryIdleDuration);
                ambient = true;
                ScheduleIdleBehavior(now + ChibiMotion.HungryIdleDuration);
                return;
            }
            Pose action = IdleActions[random.Next(IdleActions.Length)];
            double duration = action == Pose.LookAround ? 2.1 : (action == Pose.Stretch ? 1.9 : 1.85);
            Animate(action, duration);
            ambient = true;
            ScheduleIdleBehavior(now + duration);
        }

        private void CancelAmbient()
        {
            if (!ambient) return;
            ambient = false;
            pose = Pose.Idle;
        }

        private void SetSize(int size)
        {
            StopWalking();
            settings.Size = size;
            UpdatePlacement(true);
            settings.Save(position);
        }

        private void ToggleTopMost()
        {
            settings.TopMost = !settings.TopMost;
            TopMost = settings.TopMost;
            settings.Save(position);
        }

        private void ToggleWalk()
        {
            settings.Roam = !settings.Roam;
            StopWalking();
            if (settings.Roam) nextWalk = clock.Elapsed.TotalSeconds + 2.8;
            settings.Save(position);
        }

        private void ToggleEdgeSnap()
        {
            settings.EdgeSnap = !settings.EdgeSnap;
            if (!settings.EdgeSnap && dock != EdgeDock.None)
            {
                dock = EdgeDock.None;
                settings.Dock = EdgeDock.None;
                UpdatePlacement(true);
                ScheduleWalk(clock.Elapsed.TotalSeconds);
            }
            settings.Save(position);
        }

        private void ToggleQuiet()
        {
            settings.Quiet = !settings.Quiet;
            modeGuardKind = 0;
            pendingReaction = new Reaction();
            if (settings.Quiet)
            {
                speech = null;
                quietStarted = clock.Elapsed.TotalSeconds;
                readingAge = 0;
                nextPageAt = 4.3;
                pageTurnAt = double.NegativeInfinity;
            }
            CancelAmbient();
            StopWalking();
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            settings.Save(position);
        }

        private void EditCustomFocus()
        {
            if (focusEditing || focus.Phase != FocusPhase.Off || reminderOverlay != null || SleepLocked) return;
            StopWalking();
            CancelAmbient();
            menu.Close();
            focusEditing = true;
            try
            {
                using (FocusDialog dialog = new FocusDialog(settings.CustomFocusMinutes, icon))
                {
                    if (dialog.ShowDialog(Visible ? (IWin32Window)this : null) == DialogResult.OK)
                    {
                        settings.SetCustomFocusMinutes(dialog.Minutes);
                        StartFocus(dialog.Minutes);
                    }
                }
            }
            finally
            {
                focusEditing = false;
                ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            }
        }

        private void StartFocus(int minutes)
        {
            DateTime now = DateTime.UtcNow;
            focus.Start(minutes, now);
            studyTime = 0;
            modeGuardKind = 0;
            pendingReaction = new Reaction();
            pageTurnAt = double.NegativeInfinity;
            pendingFocusReminder = null;
            StopWalking();
            CancelAmbient();
            pose = Pose.Idle;
            if (Visible && !settings.Quiet)
            {
                string startLine = minutes >= 60
                    ? "好呀，接下来专注 " + FocusTimer.FormatDuration(minutes) + "，我一直陪着你！"
                    : "我陪你专心 " + minutes + " 分钟。";
                Say(startLine, 3.1);
            }
            UpdateFocus(now);
        }

        private void ToggleFocusPause()
        {
            DateTime now = DateTime.UtcNow;
            FocusPhase phase = focus.Phase;
            UpdateFocus(now);
            if (phase != focus.Phase) return;
            focus.TogglePause(now);
            speech = null;
            UpdateFocus(now);
        }

        private void EndFocus()
        {
            focus.Stop();
            focusProgress = 0f;
            modeGuardKind = 0;
            pendingFocusReminder = null;
            speech = null;
            StopWalking();
            UpdateFocus(DateTime.UtcNow);
        }

        private void UpdateFocus(DateTime now)
        {
            FocusPhase completed = focus.Advance(now);
            if (completed != FocusPhase.Off)
            {
                modeGuardKind = 0;
                string line = completed == FocusPhase.Focus ? "专注完成，休息 5 分钟吧！" : "休息时间结束啦！";
                StopWalking();
                if (Visible) Say(line, 7);
                else
                {
                    pendingFocusReminder = line;
                    if (tray.Visible) tray.ShowBalloonTip(6500, "穗光 · 专注计时", line, ToolTipIcon.Info);
                }
            }

            focusTicker.Enabled = focus.Phase != FocusPhase.Off && !focus.Paused;
            string previousStatus = focusStatus;
            focusStatus = null;
            focusProgress = 0f;
            if (focus.Phase != FocusPhase.Off)
            {
                string label = focus.Paused ? "暂停" : (focus.Phase == FocusPhase.Focus ? "专注" : "休息");
                int seconds = (int)Math.Ceiling(focus.Remaining(now).TotalSeconds);
                focusProgress = focus.Progress(now);
                if (seconds >= 3600)
                {
                    int hours = seconds / 3600;
                    int mins = (seconds % 3600) / 60;
                    int secs = seconds % 60;
                    focusStatus = String.Format("{0} {1}:{2:00}:{3:00}", label, hours, mins, secs);
                }
                else
                {
                    focusStatus = String.Format("{0} {1:00}:{2:00}", label, seconds / 60, seconds % 60);
                }
            }
            string tooltip = focusStatus == null ? Program.WindowTitle : Program.WindowTitle + "\n" + focusStatus;
            if (tray.Text != tooltip) tray.Text = tooltip;
            if (menu.Visible && previousStatus != focusStatus) RefreshMenu();
        }

        private void ToggleVisibility()
        {
            if (reminderOverlay != null)
            {
                if (!reminderOverlay.ShownSign) AnnounceInTray(reminderOverlay.Entry);
                FinishReminder(true);
            }
            if (Visible)
            {
                StopWalking();
                CancelAmbient();
                if (heldItem == null) pendingReaction = new Reaction();
                discardIconRequest = true;
                settings.Save(position);
                Hide();
                frameTimer.Stop();
            }
            else RestorePet();
        }

        private void RestorePet()
        {
            if (Visible || IsDisposed || reminderOverlay != null) return;
            AdvanceSatiety(clock.Elapsed.TotalSeconds);
            UpdatePlacement(true);
            speech = null;
            if (pendingFocusReminder != null)
            {
                Say(pendingFocusReminder, 5);
                pendingFocusReminder = null;
            }
            else if (!Still && heldItem == null && !NightSleep.IsNight(DateTime.Now) && !SleepLocked)
                Say(satiety.IsHungry ? "肚子饿啦，快右键打开食品栏喂我吧～" : "穗光在这儿！", 3.0);
            ScheduleWalk(clock.Elapsed.TotalSeconds);
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            Show();
            DrawFrame(clock.Elapsed.TotalSeconds);
            frameTimer.Start();
        }

        private void Say(string line, double seconds, double delay = 0)
        {
            speech = line;
            speechStart = clock.Elapsed.TotalSeconds + delay;
            speechEnd = speechStart + seconds;
        }

        private void RequestReaction(Reaction reaction)
        {
            if (reminderOverlay != null || SleepLocked || (heldItem != null && reaction.Action != Pose.HugIcon)) return;
            RestorePet();
            StopWalking();
            CancelAmbient();
            pendingReaction = reaction;
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            PlayPendingReaction();
        }

        private void PlayPendingReaction()
        {
            if (SleepLocked || pendingReaction.Action == Pose.Idle || dockWeight > 0 || seatTime > 0 ||
                pose == Pose.Land || pointerHeld || dragging || menu.Visible)
                return;
            Reaction reaction = pendingReaction;
            pendingReaction = new Reaction();
            if (reaction.Action == Pose.Treat) reaction = ResolveCandy(DateTime.Now);
            if (reaction.Action == Pose.EatFood) activeFoodIndex = reaction.Variant;
            activeVariant = reaction.Variant;
            Animate(reaction.Action, reaction.Duration);
            if (reaction.Line == null || settings.Quiet) speech = null;
            else Say(reaction.Line, reaction.Action == Pose.EatFood ? Math.Max(3.25, reaction.Duration + .4) : 3.25,
                reaction.Action == Pose.CandyRefusal ? RefusalMotion.ReplyAt : 0);
            ScheduleIdleBehavior(clock.Elapsed.TotalSeconds + reaction.Duration);
        }

        private void Animate(Pose reaction, double duration)
        {
            pose = reaction;
            poseStart = clock.Elapsed.TotalSeconds;
            poseEnd = poseStart + duration;
            ambient = false;
        }

        private int PickNextIndex(int count, ref int lastIndex)
        {
            if (count <= 1) { lastIndex = 0; return 0; }
            int next = random.Next(count - 1);
            if (next >= lastIndex && lastIndex >= 0) next++;
            lastIndex = next;
            return next;
        }

        private void TriggerModeGuardReaction()
        {
            if (reminderOverlay != null || SleepLocked) return;
            RestorePet();
            StopWalking();
            CancelAmbient();
            double now = clock.Elapsed.TotalSeconds;
            if (InFocusMode)
            {
                modeGuardKind = 2;
                modeGuardStart = now;
                modeGuardEnd = now + ChibiMotion.FocusAngryDuration;
                string line = FocusAngryLines[PickNextIndex(FocusAngryLines.Length, ref lastAngryLine)];
                Say(line, 2.75);
            }
            else
            {
                modeGuardKind = 1;
                modeGuardStart = now;
                modeGuardEnd = now + ChibiMotion.QuietShushDuration;
                string line = QuietShushLines[PickNextIndex(QuietShushLines.Length, ref lastShushLine)];
                Say(line, 2.55);
            }
            ScheduleIdleBehavior(now + 2.4);
        }

        private void Pat()
        {
            if (IsGuardedMode)
            {
                TriggerModeGuardReaction();
                return;
            }
            int variant = PickNextIndex(4, ref lastPatVariant);
            string line = PatLines[PickNextIndex(PatLines.Length, ref lastPatLine)];
            RequestReaction(new Reaction(Pose.Pat, line, ChibiMotion.PatDuration(variant), variant));
        }

        private void ReactToTap()
        {
            double now = clock.Elapsed.TotalSeconds;
            bool night = NightSleep.IsNight(DateTime.Now);
            bool waking = SleepLocked || (night && nightSleep.ReadyToSleep(now) &&
                pose == Pose.Idle && focus.Phase == FocusPhase.Off);
            if (night || waking) WakeFromTap(now);
            if (waking) return;
            if (IsGuardedMode)
            {
                TriggerModeGuardReaction();
                return;
            }
            if (dock == EdgeDock.Top && (pose == Pose.Idle || pose == Pose.Land))
            {
                if (satiety.IsHungry)
                {
                    swingRubStart = now;
                    swingRubEnd = now + ChibiMotion.SwingRubDuration;
                    string rubLine = SwingHungryLines[PickNextIndex(SwingHungryLines.Length, ref lastSwingRubLine)];
                    Say(rubLine, 2.85);
                    return;
                }
                swingMotion.Push();
                return;
            }
            if (satiety.IsHungry)
            {
                int variant = PickNextIndex(3, ref lastBegVariant);
                string line = BegFoodLines[PickNextIndex(BegFoodLines.Length, ref lastBegLine)];
                RequestReaction(new Reaction(Pose.BegFood, line, ChibiMotion.BegFoodDuration(variant), variant));
                return;
            }
            RequestReaction(ClickActions[random.Next(ClickActions.Length)]);
        }

        private void WakeFromTap(double now)
        {
            nightSleep.Wake(now);
            preparingToSleep = false;
        }

        private void TurnPage(double now)
        {
            pageTurnAt = now;
            companionNodAt = now;
            nextPageAt = readingAge + random.Next(9, 15);
        }

        private void Treat()
        {
            if (IsGuardedMode)
            {
                TriggerModeGuardReaction();
                return;
            }
            RequestReaction(new Reaction(Pose.Treat, null, ChibiMotion.TreatClassicDuration));
        }

        private Reaction ResolveCandy(DateTime localTime)
        {
            if (!settings.TryEatCandy(localTime))
            {
                string refusal = CandyRefusalLines[PickNextIndex(CandyRefusalLines.Length, ref lastRefusalLine)];
                return new Reaction(Pose.CandyRefusal, refusal, RefusalMotion.Duration);
            }
            GainSatiety(SatietySystem.CandyEatGain);
            int variant = PickNextIndex(4, ref lastTreatVariant);
            string line = TreatLines[PickNextIndex(TreatLines.Length, ref lastTreatLine)];
            return new Reaction(Pose.Treat, line, ChibiMotion.TreatDuration(variant), variant);
        }

        private void OpenPantry()
        {
            if (pantryEditing || reminderOverlay != null || SleepLocked || heldItem != null) return;
            AdvanceSatiety(clock.Elapsed.TotalSeconds);
            StopWalking();
            CancelAmbient();
            menu.Close();
            pantryEditing = true;
            FoodItem chosen = null;
            try
            {
                using (FoodPantryDialog dialog = new FoodPantryDialog(satiety.Value, settings, icon))
                {
                    if (dialog.ShowDialog(Visible ? (IWin32Window)this : null) == DialogResult.OK)
                        chosen = dialog.SelectedFoodItem;
                }
            }
            finally
            {
                pantryEditing = false;
                ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            }
            if (chosen != null) FeedFood(chosen);
        }

        private void FeedFood(FoodItem food)
        {
            if (food == null || !settings.TryConsumeFood(food)) return;
            GainSatiety(food.SatietyGain);
            string line = food.EatLines[PickNextIndex(food.EatLines.Length, ref lastFoodLine)];
            RequestReaction(new Reaction(Pose.EatFood, line, food.EatDuration, food.Index));
        }

        private void AdvanceSatiety(double now)
        {
            double elapsed = now - lastSatietyTime;
            if (elapsed <= 0) return;
            lastSatietyTime = now;
            bool wasHungry = satiety.IsHungry;
            if (satiety.Advance(elapsed))
            {
                settings.SaveSatiety(satiety.Value);
                if (!wasHungry && satiety.IsHungry)
                {
                    if (pose == Pose.Walking) StopWalking();
                    if (ambient && pose != Pose.HungryIdle) CancelAmbient();
                    ScheduleIdleBehavior(now);
                }
                if (menu.Visible) RefreshMenu();
            }
        }

        private void GainSatiety(int amount)
        {
            bool wasHungry = satiety.IsHungry;
            satiety.Feed(amount);
            settings.SaveSatiety(satiety.Value);
            if (wasHungry && !satiety.IsHungry)
            {
                swingRubEnd = 0;
                double now = clock.Elapsed.TotalSeconds;
                ScheduleWalk(now);
                ScheduleIdleBehavior(now);
            }
            if (menu.Visible) RefreshMenu();
        }

        private int TotalFoodStock()
        {
            int total = 0;
            for (int i = 0; i < FoodCatalog.All.Length; i++)
                total += settings.FoodCount(FoodCatalog.All[i]);
            return total;
        }

        private void EditReminder()
        {
            if (reminderEditing || reminderOverlay != null || SleepLocked) return;
            if (IsGuardedMode)
            {
                menu.Close();
                TriggerModeGuardReaction();
                return;
            }
            StopWalking();
            CancelAmbient();
            menu.Close();
            reminderEditing = true;
            try
            {
                using (ReminderDialog dialog = new ReminderDialog(settings.Reminder, icon))
                {
                    DialogResult result = dialog.ShowDialog(Visible ? (IWin32Window)this : null);
                    if (result == DialogResult.OK) SetReminder(dialog.Result);
                    else if (result == DialogResult.Abort) SetReminder(null);
                }
            }
            finally
            {
                reminderEditing = false;
                ScheduleIdleBehavior(clock.Elapsed.TotalSeconds);
            }
        }

        private void SetReminder(ReminderEntry entry)
        {
            settings.SetReminder(entry);
            announcedReminder = null;
            reminderTicker.Enabled = entry != null;
        }

        private bool ReadyForReminder(DateTime utcNow, double now)
        {
            ReminderEntry entry = settings.Reminder;
            if (entry == null || entry.DueUtc > utcNow || reminderOverlay != null || desktopLocked ||
                IsGuardedMode || reminderEditing || focusEditing || pantryEditing || menu.Visible || pointerHeld || dragging ||
                heldItem != null || iconRequest != null || deletionRequest != null || pendingReaction.Action != Pose.Idle)
                return false;
            bool sleeping = Visible ? SleepLocked : NightSleep.IsNight(DateTime.Now) &&
                (SleepLocked || (nightSleep.ReadyToSleep(now) && focus.Phase == FocusPhase.Off));
            return !sleeping && (pose == Pose.Idle || pose == Pose.Walking || ambient);
        }

        private void OnReminderTick(object sender, EventArgs e)
        {
            ReminderEntry entry = settings.Reminder;
            DateTime utcNow = DateTime.UtcNow;
            if (entry == null || entry.DueUtc > utcNow || reminderOverlay != null ||
                desktopLocked || reminderEditing || focusEditing || pantryEditing)
                return;
            if (menu.Visible)
            {
                reminderItem.SetDetail("待举牌");
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            if (!Visible)
            {
                FinishDeletion();
                FinishIconDrop();
                if (pose != Pose.Walking && now >= poseEnd) pose = Pose.Idle;
                if (monitorChanged)
                {
                    monitorChanged = false;
                    UpdatePlacement(true);
                }
            }
            if (ReadyForReminder(utcNow, now))
            {
                if (!Visible) BeginReminder();
            }
            else
            {
                bool firstAnnounce = announcedReminder != entry;
                AnnounceInTray(entry);
                if (firstAnnounce && IsGuardedMode && Visible && !SleepLocked)
                    TriggerModeGuardReaction();
            }
        }

        private void AnnounceInTray(ReminderEntry entry)
        {
            if (announcedReminder == entry || !tray.Visible) return;
            announcedReminder = entry;
            tray.ShowBalloonTip(6500, "穗光 · 提醒", entry.Text, ToolTipIcon.Info);
        }

        private bool BeginReminder()
        {
            ReminderEntry entry = settings.Reminder;
            Rectangle display = Screen.FromPoint(position).Bounds;
            ReminderScene scene = new ReminderScene(display, position, scale, entry.Text);
            try
            {
                reminderOverlay = new ReminderOverlay(entry, scene);
                reminderOverlay.Present(clock.Elapsed.TotalSeconds);
                if (Visible && surface != null)
                {
                    using (Graphics graphics = Graphics.FromImage(surface.Bitmap)) graphics.Clear(Color.Transparent);
                    surface.Present(Handle, SurfaceLocation());
                }
                frameTimer.Start();
                return true;
            }
            catch (ExternalException)
            {
                AnnounceInTray(entry);
                if (reminderOverlay != null) FinishReminder(true);
                else SetReminder(null);
                return false;
            }
        }

        private void AdvanceReminder(double now)
        {
            if (monitorChanged || desktopLocked)
            {
                FinishReminder(false);
                return;
            }
            try
            {
                if (!reminderOverlay.Present(now)) FinishReminder(reminderOverlay.ShownSign);
            }
            catch (ExternalException)
            {
                if (!reminderOverlay.ShownSign) AnnounceInTray(reminderOverlay.Entry);
                FinishReminder(true);
            }
        }

        private void FinishReminder(bool delivered)
        {
            ReminderOverlay completed = reminderOverlay;
            reminderOverlay = null;
            reminderPreparing = false;
            completed.Dispose();
            if (delivered && settings.Reminder == completed.Entry) SetReminder(null);
            if (!Visible) frameTimer.Stop();
            double now = clock.Elapsed.TotalSeconds;
            ScheduleWalk(now);
            ScheduleIdleBehavior(now);
        }

        private static PetMenuItem Item(string name, MenuGlyph glyph, Action action, MenuMark mark = MenuMark.None)
        {
            PetMenuItem item = new PetMenuItem(name, glyph, mark);
            item.Click += delegate { action(); };
            return item;
        }

        private void RefreshMenu()
        {
            RefreshFocusMenu();
            menu.SetStatus(MenuStatus());
            menu.SetSatiety(satiety.Value);
            bool canInteract = heldItem == null && !SleepLocked && reminderOverlay == null;
            putDownIconItem.Visible = heldItem != null;
            putDownIconItem.ToolTipText = heldItem == null ? null : heldItem.Name;
            pantryItem.Enabled = canInteract && !pantryEditing;
            pantryItem.SetDetail(satiety.IsHungry ? "肚子饿啦" : String.Format("存粮 {0}", TotalFoodStock()));
            patItem.Enabled = treatItem.Enabled = focusMenu.Enabled = quietItem.Enabled = canInteract;
            treatItem.SetDetail(String.Format("今日 {0}/{1}", settings.CandyForToday(DateTime.Now), PetPreferences.CandyLimit));
            sizeMenu.Enabled = edgeSnapItem.Enabled = topMostItem.Enabled = homeItem.Enabled = canInteract;
            focusMenu.SetDetail(focusStatus);
            reminderItem.Enabled = !SleepLocked && reminderOverlay == null && !reminderEditing;
            ReminderEntry reminder = settings.Reminder;
            DateTime now = DateTime.Now;
            if (reminder == null) reminderItem.SetDetail(null);
            else
            {
                DateTime due = reminder.DueUtc.ToLocalTime();
                reminderItem.SetDetail(due <= now ? "待举牌" :
                    due.ToString(due.Date == now.Date ? "HH:mm:ss" : "M月d日 HH:mm"));
            }
            quietItem.Checked = settings.Quiet;
            for (int i = 0; i < sizeItems.Length; i++) sizeItems[i].Checked = settings.Size == i;
            sizeMenu.SetDetail(sizeItems[settings.Size].Text);
            topMostItem.Checked = settings.TopMost;
            edgeSnapItem.Checked = settings.EdgeSnap;
            roamItem.Checked = settings.Roam;
            roamItem.Enabled = canInteract && !Still;
            roamItem.SetDetail(!settings.Roam ? null : Still ? "已暂停" : satiety.IsHungry ? "饿肚子暂停" : dock != EdgeDock.None ? "贴边暂停" : null);
            visibility.Text = Visible ? "暂时隐藏" : "显示穗光";
            visibility.Glyph = Visible ? MenuGlyph.Hide : MenuGlyph.Show;
        }

        private string MenuStatus()
        {
            if (!Visible) return "已隐藏";
            if (SleepLocked) return "休息中";
            if (heldItem != null) return "抱着图标";
            if (focus.Paused) return "计时已暂停";
            if (focus.Phase == FocusPhase.Focus) return "正在专注";
            if (focus.Phase == FocusPhase.Break) return "专注间休息";
            if (settings.Quiet) return "安静看书";
            return satiety.IsHungry ? "饥肠辘辘" : "陪伴中";
        }

        private void RefreshFocusMenu()
        {
            bool active = focus.Phase != FocusPhase.Off;
            focus25.Enabled = focus50.Enabled = focus60.Enabled = focusCustom.Enabled = !active && !focusEditing;
            focusCustom.SetDetail(FocusTimer.FormatDuration(settings.CustomFocusMinutes));
            focusPause.Enabled = focusEnd.Enabled = active;
            focusPause.Text = focus.Paused ? "继续计时" : "暂停计时";
            focusPause.Glyph = focus.Paused ? MenuGlyph.Play : MenuGlyph.Pause;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel) return;
            if (reminderOverlay != null) FinishReminder(reminderOverlay.ShownSign);
            frameTimer.Stop();
            focusTicker.Stop();
            reminderTicker.Stop();
            AdvanceSatiety(clock.Elapsed.TotalSeconds);
            settings.Dock = dock;
            settings.SaveSatiety(satiety.Value);
            settings.Save(position);
            tray.Visible = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !resourcesDisposed)
            {
                resourcesDisposed = true;
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                SystemEvents.SessionSwitch -= OnSessionSwitch;
                frameTimer.Dispose();
                focusTicker.Dispose();
                reminderTicker.Dispose();
                if (reminderOverlay != null) reminderOverlay.Dispose();
                if (tray != null) tray.Dispose();
                if (menu != null) menu.Dispose();
                if (surface != null) surface.Dispose();
                ClearHeldItem();
                if (iconRequest != null)
                {
                    iconRequest.ContinueWith(task =>
                    {
                        if (task.Status == TaskStatus.RanToCompletion && task.Result != null) task.Result.Dispose();
                        else if (task.IsFaulted) GC.KeepAlive(task.Exception);
                    }, TaskScheduler.Default);
                    iconRequest = null;
                }
                art.Dispose();
                icon.Dispose();
            }
            base.Dispose(disposing);
        }

    }
}
