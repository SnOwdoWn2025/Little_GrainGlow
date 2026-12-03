using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace SuiGuang
{
    internal static class Program
    {
        internal const string WindowTitle = "穗光 · 桌面宠物";

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 2 && args[0] == "--render-samples")
                {
                    RenderSamples(args[1]);
                    return 0;
                }
                if (args.Length == 2 && args[0] == "--render-food-samples")
                {
                    RenderFoodSamples(args[1]);
                    return 0;
                }

                bool first;
                using (Mutex instance = new Mutex(true, @"Local\SuiGuangDesktopPet.718B9A91", out first))
                {
                    if (!first)
                    {
                        for (int attempt = 0; attempt < 10; attempt++)
                        {
                            IntPtr pet = Native.FindWindow(null, WindowTitle);
                            if (pet != IntPtr.Zero && Native.PostMessage(pet, Native.ShowPetMessage, IntPtr.Zero, IntPtr.Zero))
                                return 0;
                            Thread.Sleep(80);
                        }
                        return 0;
                    }

                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    using (PetWindow pet = new PetWindow(args.Length == 1 && args[0] == "--temporary"))
                    {
                        Application.Run(pet);
                        pet.WaitForDeletion();
                    }
                    instance.ReleaseMutex();
                }
                return 0;
            }
            catch (Exception error)
            {
                if (args.Length != 0) return 1;
                MessageBox.Show("穗光遇到了一点问题。\n\n" + error.Message, WindowTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static void RenderSamples(string directory)
        {
            Directory.CreateDirectory(directory);
            using (PetArt art = new PetArt())
            using (Icon icon = PetArt.LoadIcon())
            {
                SaveSample(directory, art, "idle", new PetFrame { Time = 1.1 });
                SaveSample(directory, art, "blink", new PetFrame { Time = 2.835 });
                SaveSample(directory, art, "walk-left-step", new PetFrame { Pose = Pose.Walking, PoseTime = .61, Facing = -1, WalkStrength = 1, StepPhase = (float)Math.PI });
                SaveSample(directory, art, "walk-right-step", new PetFrame { Pose = Pose.Walking, PoseTime = .86, Facing = 1, WalkStrength = 1, StepPhase = (float)(2 * Math.PI) });
                SaveSample(directory, art, "walk-intermediate", new PetFrame { Pose = Pose.Walking, PoseTime = .56, Facing = 1, WalkStrength = 1, StepPhase = 1.65f });
                SaveSample(directory, art, "lifted", new PetFrame { Pose = Pose.Dragged, PoseTime = .27, Grip = new PointF(17, -223), DragLean = 14, DragHair = -7, DragLegs = -5, DragTuck = 1 });
                SaveSample(directory, art, "lifted-alt", new PetFrame { Pose = Pose.Dragged, PoseTime = .57, Grip = new PointF(17, -223), DragLean = -12, DragHair = 7, DragLegs = 5, DragTuck = 1 });
                SaveSample(directory, art, "landing", new PetFrame { Pose = Pose.Land, PoseTime = .16, DragLean = 7, Grip = new PointF(17, -223), DragHair = -1, DragTuck = .46f,
                    Landing = LandingMotion.At(.16, LandingMotion.DropDistance) });
                SaveSample(directory, art, "landing-impact", new PetFrame { Pose = Pose.Land, PoseTime = .257, Landing = LandingMotion.At(.257, LandingMotion.DropDistance) });
                SaveSample(directory, art, "happy", new PetFrame { Pose = Pose.Cheer, PoseTime = .52 });
                SaveSample(directory, art, "angry", new PetFrame { Pose = Pose.Pout, PoseTime = .28 });
                SaveSample(directory, art, "treat", new PetFrame { Pose = Pose.Treat, PoseTime = .46, Speech = "甜甜的，分你一颗！" });
                SaveSample(directory, art, "pat-shy", new PetFrame { Pose = Pose.Pat, ActionVariant = 1, PoseTime = .62, Speech = "头发会被摸乱的……不过可以再摸一下！" });
                SaveSample(directory, art, "pat-joy", new PetFrame { Pose = Pose.Pat, ActionVariant = 2, PoseTime = .66, Speech = "呼噜呼噜……穗光充电完成！" });
                SaveSample(directory, art, "pat-cozy", new PetFrame { Pose = Pose.Pat, ActionVariant = 3, PoseTime = .72, Speech = "好软的手心，像晒了太阳一样暖～" });
                SaveSample(directory, art, "treat-catch", new PetFrame { Pose = Pose.Treat, ActionVariant = 1, PoseTime = .64, Speech = "接住啦！一颗不落全进兜里！" });
                SaveSample(directory, art, "treat-munch", new PetFrame { Pose = Pose.Treat, ActionVariant = 2, PoseTime = .82, Speech = "唔姆唔姆……甜到眼睛都要眯起来啦！" });
                SaveSample(directory, art, "treat-star", new PetFrame { Pose = Pose.Treat, ActionVariant = 3, PoseTime = .92, Speech = "这颗糖亮晶晶的，好像星星掉下来一样！" });
                SaveSample(directory, art, "yawn", new PetFrame { Pose = Pose.Yawn, PoseTime = .81 });
                SaveSample(directory, art, "wave", new PetFrame { Pose = Pose.Wave, PoseTime = .68 });
                SaveSample(directory, art, "shy", new PetFrame { Pose = Pose.Shy, PoseTime = .67 });
                SaveSample(directory, art, "look", new PetFrame { Pose = Pose.LookAround, PoseTime = .51 });
                SaveSample(directory, art, "stretch", new PetFrame { Pose = Pose.Stretch, PoseTime = .90 });
                SaveSample(directory, art, "focus", new PetFrame { Still = true, Status = "专注 24:59", FocusProgress = .35f,
                    SeatTime = StoolRest.Transition, StudyWeight = 1, StudyTime = .4 });
                SaveSample(directory, art, "focus-blink", new PetFrame { Time = 2.835, Still = true, Status = "专注 24:58", FocusProgress = .35f,
                    SeatTime = StoolRest.Transition, StudyWeight = 1, StudyTime = .4 });
                SaveSample(directory, art, "focus-12h", new PetFrame { Still = true, Status = "专注 11:59:58", FocusProgress = .15f,
                    SeatTime = StoolRest.Transition, StudyWeight = 1, StudyTime = .55 });
                SaveSample(directory, art, "focus-angry", new PetFrame { Still = true, Status = "专注 24:10", FocusProgress = .35f,
                    SeatTime = StoolRest.Transition, StudyWeight = 1, StudyTime = .4, ModeGuardKind = 2, ModeGuardTime = .55,
                    Speech = "专注一点啦！" });
                SaveSample(directory, art, "focus-writing", new PetFrame { Still = true, Status = "专注 24:55", FocusProgress = .42f,
                    SeatTime = StoolRest.Transition, StudyWeight = 1, StudyTime = .73 });
                SaveSample(directory, art, "focus-furniture", new PetFrame { Still = true, Status = "专注 24:59",
                    SeatTime = .58, StudyWeight = 1 });
                SaveSample(directory, art, "focus-break", new PetFrame { Still = true, Status = "休息 04:58", FocusBreak = true, FocusProgress = .12f });
                SaveSample(directory, art, "quiet", new PetFrame { Still = true, QuietWeight = 1, QuietTime = 2.2, SeatTime = StoolRest.Transition });
                SaveSample(directory, art, "quiet-blink", new PetFrame { Time = 2.835, Still = true, QuietWeight = 1, QuietTime = 2.435, SeatTime = StoolRest.Transition });
                SaveSample(directory, art, "quiet-shush", new PetFrame { Still = true, QuietWeight = 1, QuietTime = 2.2,
                    SeatTime = StoolRest.Transition, ModeGuardKind = 1, ModeGuardTime = .65, Speech = "嘘——现在是安静时间哦……" });
                SaveSample(directory, art, "quiet-page", new PetFrame { Still = true, QuietWeight = 1, QuietTime = 6,
                    SeatTime = StoolRest.Transition, CompanionTapTime = .4, PageTurnTime = .32 });
                SaveSample(directory, art, "quiet-stool", new PetFrame { Still = true, QuietWeight = 1, QuietTime = .46, SeatTime = .46 });
                SaveSample(directory, art, "quiet-sitting-down", new PetFrame { Still = true, QuietWeight = 1, QuietTime = 1.1, SeatTime = 1.1 });
                SaveSample(directory, art, "dock-left", DockFrame(EdgeDock.Left, RectangleF.FromLTRB(80, -300, 800, 800)));
                SaveSample(directory, art, "dock-right", DockFrame(EdgeDock.Right, RectangleF.FromLTRB(-500, -300, 240, 800)));
                SaveSample(directory, art, "dock-top", DockFrame(EdgeDock.Top,
                    RectangleF.FromLTRB(-300, PetArt.AnchorY - HangingSwing.AnchorDrop, 800, 1000)));
                PetFrame swingRub = DockFrame(EdgeDock.Top,
                    RectangleF.FromLTRB(-300, PetArt.AnchorY - HangingSwing.AnchorDrop, 800, 1000));
                swingRub.Hungry = true;
                swingRub.SwingCalm = 1f;
                swingRub.SwingRubTime = .72;
                swingRub.Speech = "揉揉肚子……太饿了，不肯荡秋千，先喂我吃东西嘛～";
                SaveSample(directory, art, "swing-hungry-rub", swingRub);
                SaveSample(directory, art, "dock-bottom", DockFrame(EdgeDock.Bottom, RectangleF.FromLTRB(-300, -500, 800, 400)));
                SaveSample(directory, art, "hungry-idle", new PetFrame { Pose = Pose.HungryIdle, PoseTime = .65, Hungry = true });
                SaveSample(directory, art, "beg-food-0", new PetFrame { Pose = Pose.BegFood, ActionVariant = 0, PoseTime = .68, Hungry = true, Speech = "肚子咕噜噜叫啦……给我一点吃的嘛～" });
                SaveSample(directory, art, "beg-food-1", new PetFrame { Pose = Pose.BegFood, ActionVariant = 1, PoseTime = .58, Hungry = true, Speech = "盯——有没有甜甜的糖葫芦呀？" });
                SaveSample(directory, art, "beg-food-2", new PetFrame { Pose = Pose.BegFood, ActionVariant = 2, PoseTime = .72, Hungry = true, Speech = "穗光电量告急！急需美食充能……" });
                SaveSample(directory, art, "eat-tanghulu", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Tanghulu, PoseTime = 1.10, Speech = "咔嚓！冰糖壳脆脆的，山楂酸酸甜甜好开胃！" });
                SaveSample(directory, art, "eat-roujiamo", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Roujiamo, PoseTime = 1.25, Speech = "哇——外酥里嫩，肉汁好香呀！" });
                SaveSample(directory, art, "eat-baozi", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Baozi, PoseTime = 1.18, Speech = "呼——呼——刚出笼的包子好烫，吹吹再吃！" });
                SaveSample(directory, art, "eat-dorayaki", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Dorayaki, PoseTime = 1.05, Speech = "蜂蜜饼皮松松软软，红豆沙甜到心坎里啦！" });
                SaveSample(directory, art, "eat-onigiri", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Onigiri, PoseTime = 1.05, Speech = "咔哧！海苔脆脆的，米饭香甜有嚼劲！" });
                SaveSample(directory, art, "eat-cake", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.StrawberryCake, PoseTime = 1.72, Speech = "奶油像云朵一样软绵绵……最后一口大草莓太幸福啦！" });
                SaveSample(directory, art, "eat-noodles", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.Noodles, PoseTime = 1.15, Speech = "吸溜——面条好劲道，连汤一起喝光最满足！" });
                SaveSample(directory, art, "eat-milktea", new PetFrame { Pose = Pose.EatFood, EatingFood = FoodKind.MilkTea, PoseTime = 1.20, Speech = "咕噜咕噜……黑糖珍珠顺着吸管爬上来啦！" });
                using (Bitmap folder = IconDrop.LoadIcon(Environment.GetFolderPath(Environment.SpecialFolder.Windows)))
                    SaveSample(directory, art, "hug-icon", new PetFrame { Pose = Pose.HugIcon, PoseTime = .91, HeldIcon = folder });
            }
        }

        private static PetFrame DockFrame(EdgeDock edge, RectangleF clip)
        {
            return new PetFrame { Dock = edge, DockWeight = 1, DockTime = 1.1,
                SwingPhase = 1.1 * SwingMotion.RestSpeed, DockClip = clip, ClipToDockArea = true };
        }

        // A full sequence, rather than one flattering frame, makes mouth/prop drift visible.
        // Built-ins only: this diagnostic never loads external foods or writes pet preferences.
        private static void RenderFoodSamples(string directory)
        {
            Directory.CreateDirectory(directory);
            double[] phases = { .04, .12, .18, .24, .30, .36, .44, .52, .60, .68, .76, .86 };
            using (PetArt art = new PetArt())
            using (Font label = new Font("Microsoft YaHei UI", 10f))
            {
                foreach (FoodItem food in FoodCatalog.BuiltIn)
                {
                    using (Bitmap sheet = new Bitmap(4 * 240, 3 * 282, PixelFormat.Format32bppPArgb))
                    using (Graphics grid = Graphics.FromImage(sheet))
                    {
                        grid.Clear(Color.FromArgb(246, 248, 251));
                        for (int i = 0; i < phases.Length; i++)
                        {
                            double age = food.EatDuration * phases[i];
                            PetFrame frame = new PetFrame { Pose = Pose.EatFood, EatingFood = food.Kind,
                                PoseTime = age, Time = age };
                            SaveSample(directory, art, food.Id + "-" + i.ToString("00"), frame);
                            using (Bitmap sample = new Bitmap(PetArt.Width, PetArt.Height, PixelFormat.Format32bppPArgb))
                            {
                                using (Graphics g = Graphics.FromImage(sample)) art.Draw(g, 1f, frame);
                                int x = (i % 4) * 240, y = (i / 4) * 282;
                                grid.DrawString(food.Name + "  " + phases[i].ToString("P0"), label, Brushes.DimGray, x + 8, y + 6);
                                grid.DrawImage(sample, new Rectangle(x, y + 24, 240, 258), new Rectangle(40, 135, 240, 258), GraphicsUnit.Pixel);
                            }
                        }
                        sheet.Save(Path.Combine(directory, food.Id + "-sequence.png"), ImageFormat.Png);
                    }
                }
            }
        }

        private static void SaveSample(string directory, PetArt art, string name, PetFrame frame)
        {
            int height = frame.Dock == EdgeDock.Top ? PetArt.HangingHeight : PetArt.Height;
            using (Bitmap sample = new Bitmap(PetArt.Width, height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(sample)) art.Draw(graphics, 1, frame);
                bool hasCharacter = sample.GetPixel(PetArt.AnchorX, 236).A >= 220 ||
                    sample.GetPixel(PetArt.AnchorX, 275).A >= 220;
                if (frame.Dock == EdgeDock.Top)
                {
                    ChibiMotion motion = ChibiMotion.At(frame);
                    DockMotion dock = DockMotion.At(frame, ref motion);
                    PointF left = HangingSwing.HandAt(dock, false), right = HangingSwing.HandAt(dock, true);
                    int edgeY = (int)Math.Ceiling(frame.DockClip.Top);
                    Color leftHand = sample.GetPixel((int)Math.Round(left.X), (int)Math.Round(left.Y));
                    Color rightHand = sample.GetPixel((int)Math.Round(right.X), (int)Math.Round(right.Y));
                    hasCharacter = hasCharacter && leftHand.A >= 175 && rightHand.A >= 175 &&
                        sample.GetPixel(PetArt.AnchorX - 44, edgeY).A >= 175 &&
                        sample.GetPixel(PetArt.AnchorX + 43, edgeY).A >= 175;
                }
                if (frame.Dock == EdgeDock.Bottom)
                    hasCharacter = sample.GetPixel(PetArt.AnchorX, 366).A >= 220;
                if (DockMotion.IsSide(frame.Dock))
                    hasCharacter = sample.GetPixel(frame.Dock == EdgeDock.Left ? 112 : 208, 214).A >= 220;
                if (sample.GetPixel(5, 5).A != 0 || !hasCharacter)
                    throw new InvalidOperationException("桌宠预览透明度异常。");
                sample.Save(Path.Combine(directory, name + ".png"), ImageFormat.Png);
            }
        }
    }
}
