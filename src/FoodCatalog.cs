using System;
using System.Collections.Generic;
using System.Drawing;

namespace SuiGuang
{
    internal enum FoodKind
    {
        Tanghulu = 0,
        Roujiamo = 1,
        Baozi = 2,
        Dorayaki = 3,
        Onigiri = 4,
        StrawberryCake = 5,
        Noodles = 6,
        MilkTea = 7
    }

    /// <summary>Five universal eating pose categories for built-in and custom user foods.</summary>
    internal enum FoodEatStyle
    {
        Handheld = 0, // 手捧啃咬类 (肉夹馍、包子、铜锣烧、饭团等)
        Skewer = 1,   // 单手签串类 (冰糖葫芦、烤串、丸子签等)
        Utensil = 2,  // 盘叉甜品类 (蛋糕、布丁、甜品碟等)
        Bowl = 3,     // 端碗筷子类 (拉面、盖饭、汤面等)
        Drink = 4     // 吸管饮品类 (珍珠奶茶、果茶、咖啡等)
    }

    internal enum FoodMotionProfile
    {
        Crunch = 0,
        BigBite = 1,
        BlowBite = 2,
        SoftMunch = 3,
        PepBite = 4,
        ForkScoop = 5,
        SlurpSip = 6,
        StrawSip = 7
    }

    internal enum FoodParticleStyle
    {
        Stars = 0,
        SavoryAura = 1,
        WarmSteamy = 2,
        SweetHearts = 3,
        MintLeaves = 4,
        BerryCelebration = 5,
        NoodleNotes = 6,
        BobaBubbles = 7
    }

    internal sealed class FoodItem
    {
        internal int Index;
        internal readonly FoodKind? BuiltInKind;
        internal readonly bool IsCustom;
        internal readonly string Id;
        internal readonly string Name;
        internal readonly string Category;
        internal readonly string Description;
        internal readonly int SatietyGain;
        internal readonly int InitialStock;
        internal readonly double EatDuration;
        internal readonly Color Accent;
        internal readonly Color Tint;
        internal readonly string[] EatLines;
        internal readonly FoodEatStyle EatStyle;
        internal readonly FoodMotionProfile MotionProfile;
        internal readonly FoodParticleStyle ParticleStyle;
        internal readonly bool HappyFinale;

        // Optional custom asset overrides (null for built-in vector/embedded assets)
        internal readonly string CustomIconPath;
        internal readonly string CustomPropPath;
        internal readonly bool DrawProp;
        internal readonly float PropAnchorX;
        internal readonly float PropAnchorY;
        internal readonly float PropScale;
        internal readonly string CustomPosePath;
        internal readonly string CustomFinalePath;

        internal FoodKind Kind { get { return BuiltInKind.HasValue ? BuiltInKind.Value : FoodKind.Baozi; } }

        internal FoodItem(FoodKind kind, string id, string name, string category, string description,
            int satietyGain, int initialStock, double eatDuration, Color accent, Color tint,
            FoodEatStyle eatStyle, FoodMotionProfile motionProfile, FoodParticleStyle particleStyle,
            bool happyFinale, string[] eatLines)
        {
            Index = (int)kind;
            BuiltInKind = kind;
            IsCustom = false;
            Id = id;
            Name = name;
            Category = category;
            Description = description;
            SatietyGain = satietyGain;
            InitialStock = initialStock;
            EatDuration = eatDuration;
            Accent = accent;
            Tint = tint;
            EatStyle = eatStyle;
            MotionProfile = motionProfile;
            ParticleStyle = particleStyle;
            HappyFinale = happyFinale;
            EatLines = eatLines;
            DrawProp = true;
            PropScale = 1f;
            DefaultPropAnchor(eatStyle, out PropAnchorX, out PropAnchorY);
        }

        internal FoodItem(string id, string name, string category, string description,
            int satietyGain, int initialStock, double eatDuration, Color accent, Color tint,
            FoodEatStyle eatStyle, FoodMotionProfile motionProfile, FoodParticleStyle particleStyle,
            bool happyFinale, string[] eatLines, string customIconPath, string customPropPath,
            bool drawProp, float? propAnchorX, float? propAnchorY, float propScale,
            string customPosePath, string customFinalePath)
        {
            BuiltInKind = null;
            IsCustom = true;
            Id = id;
            Name = name;
            Category = category;
            Description = description;
            SatietyGain = satietyGain;
            InitialStock = initialStock;
            EatDuration = eatDuration;
            Accent = accent;
            Tint = tint;
            EatStyle = eatStyle;
            MotionProfile = motionProfile;
            ParticleStyle = particleStyle;
            HappyFinale = happyFinale;
            EatLines = eatLines;
            CustomIconPath = customIconPath;
            CustomPropPath = customPropPath;
            DrawProp = drawProp;
            float defX, defY;
            DefaultPropAnchor(eatStyle, out defX, out defY);
            PropAnchorX = propAnchorX.HasValue ? propAnchorX.Value : defX;
            PropAnchorY = propAnchorY.HasValue ? propAnchorY.Value : defY;
            PropScale = propScale > .1f ? propScale : 1f;
            CustomPosePath = customPosePath;
            CustomFinalePath = customFinalePath;
        }

        internal static void DefaultPropAnchor(FoodEatStyle style, out float x, out float y)
        {
            switch (style)
            {
                case FoodEatStyle.Skewer:
                    x = -17f; y = -155f;
                    break;
                case FoodEatStyle.Utensil:
                    x = 11f; y = -126f;
                    break;
                case FoodEatStyle.Bowl:
                    x = 8f; y = -128f;
                    break;
                case FoodEatStyle.Drink:
                    x = -1f; y = -134f;
                    break;
                default: // Handheld
                    x = 4.5f; y = -134f;
                    break;
            }
        }
    }

    internal static class FoodCatalog
    {
        internal static readonly FoodItem[] BuiltIn = {
            new FoodItem(
                FoodKind.Tanghulu, "tanghulu", "冰糖葫芦", "街头小吃",
                "脆糖壳裹酸甜山楂，咔嚓脆响！",
                14, 10, 2.65,
                Color.FromArgb(204, 58, 72), Color.FromArgb(255, 236, 238),
                FoodEatStyle.Skewer, FoodMotionProfile.Crunch, FoodParticleStyle.Stars, false,
                new[] {
                    "咔嚓！冰糖壳脆脆的，山楂酸酸甜甜好开胃！",
                    "一颗、两颗……一口气把整串糖葫芦吃光光！",
                    "唔！酸得眼睛都眯起来了，但是超级好吃！",
                    "红彤彤的冰糖葫芦，拿在手里就像小灯笼一样～"
                }),
            new FoodItem(
                FoodKind.Roujiamo, "roujiamo", "腊汁肉夹馍", "热乎主食",
                "酥脆虎皮馍夹喷香卤肉，超顶饱！",
                32, 10, 2.75,
                Color.FromArgb(180, 106, 36), Color.FromArgb(255, 243, 224),
                FoodEatStyle.Handheld, FoodMotionProfile.BigBite, FoodParticleStyle.SavoryAura, false,
                new[] {
                    "哇——外酥里嫩，肉汁好香呀！",
                    "大口啃肉夹馍最幸福了，瞬间满血复活！",
                    "唔姆唔姆……饼皮酥得掉渣，卤肉太香啦！",
                    "肚子一下就暖和起来了，超级顶饱！"
                }),
            new FoodItem(
                FoodKind.Baozi, "baozi", "鲜肉大包子", "热乎主食",
                "热气白胖蒸包，吹凉咬鲜香肉馅！",
                22, 10, 2.85,
                Color.FromArgb(196, 126, 52), Color.FromArgb(255, 246, 229),
                FoodEatStyle.Handheld, FoodMotionProfile.BlowBite, FoodParticleStyle.WarmSteamy, false,
                new[] {
                    "呼——呼——刚出笼的包子好烫，吹吹再吃！",
                    "软乎乎的白面皮，咬开全是鲜嫩多汁的肉馅！",
                    "热腾腾的大包子下肚，浑身都暖洋洋的～",
                    "唔姆！这个褶子捏得好漂亮，香味直往鼻子里钻！"
                }),
            new FoodItem(
                FoodKind.Dorayaki, "dorayaki", "红豆铜锣烧", "香甜点心",
                "松软蜂蜜饼皮夹绵密红豆沙！",
                18, 10, 2.45,
                Color.FromArgb(164, 86, 48), Color.FromArgb(254, 241, 228),
                FoodEatStyle.Handheld, FoodMotionProfile.SoftMunch, FoodParticleStyle.SweetHearts, false,
                new[] {
                    "蜂蜜饼皮松松软软，红豆沙甜到心坎里啦！",
                    "一口下去满满的红豆香，穗光最喜欢点心时间！",
                    "暖呼呼的铜锣烧，配上一阵微风刚刚好～",
                    "唔嘿嘿，脸颊都要被红豆沙甜化啦！"
                }),
            new FoodItem(
                FoodKind.Onigiri, "onigiri", "海苔饭团", "元气轻食",
                "雪白米饭裹脆海苔，元气满满！",
                20, 10, 2.45,
                Color.FromArgb(58, 134, 96), Color.FromArgb(232, 247, 238),
                FoodEatStyle.Handheld, FoodMotionProfile.PepBite, FoodParticleStyle.MintLeaves, true,
                new[] {
                    "咔哧！海苔脆脆的，米饭香甜有嚼劲！",
                    "三角形的饭团胖乎乎的，一口接一口停不下来！",
                    "吃饱饭团就又有力气陪你工作学习啦！",
                    "唔姆，嘴角好像沾了一颗小白米粒～"
                }),
            new FoodItem(
                FoodKind.StrawberryCake, "cake", "草莓奶油蛋糕", "精致甜品",
                "绵密奶油配大草莓，甜蜜压轴！",
                16, 10, 2.75,
                Color.FromArgb(212, 74, 114), Color.FromArgb(255, 237, 244),
                FoodEatStyle.Utensil, FoodMotionProfile.ForkScoop, FoodParticleStyle.BerryCelebration, true,
                new[] {
                    "奶油像云朵一样软绵绵……最后一口大草莓太幸福啦！",
                    "叮咚！专属甜品时间，把顶部的大草莓珍藏到压轴！",
                    "酸甜草莓配鲜奶油，心情瞬间变成粉红色！",
                    "小银叉挖一勺，感觉整个人都在冒幸福泡泡～"
                }),
            new FoodItem(
                FoodKind.Noodles, "noodles", "热气小碗拉面", "热乎主食",
                "劲道拉面配溏心蛋高汤，超治愈！",
                36, 10, 2.95,
                Color.FromArgb(196, 112, 34), Color.FromArgb(255, 244, 222),
                FoodEatStyle.Bowl, FoodMotionProfile.SlurpSip, FoodParticleStyle.NoodleNotes, false,
                new[] {
                    "吸溜——面条好劲道，连汤一起喝光最满足！",
                    "咕嘟咕嘟喝一口热汤，胃里暖烘烘的超舒服！",
                    "溏心蛋和鸣门卷都在碗里，今天是大餐级别呢！",
                    "热气腾腾的拉面吃下去，饱食度蹭蹭往上涨！"
                }),
            new FoodItem(
                FoodKind.MilkTea, "milktea", "黑糖珍珠奶茶", "人气饮品",
                "浓醇黑糖配Q弹珍珠，咕噜畅饮！",
                15, 10, 2.75,
                Color.FromArgb(148, 92, 54), Color.FromArgb(250, 240, 228),
                FoodEatStyle.Drink, FoodMotionProfile.StrawSip, FoodParticleStyle.BobaBubbles, false,
                new[] {
                    "咕噜咕噜……黑糖珍珠顺着吸管爬上来啦！",
                    "Q 弹软糯的珍珠嚼起来好解压，奶香超浓郁！",
                    "喝一口冰凉顺滑的珍珠奶茶，元气值飙升！",
                    "吸管里的珍珠一颗都不放过，超好喝！"
                })
        };

        private static FoodItem[] items = BuiltIn;

        internal static FoodItem[] All { get { return items; } }

        internal static void LoadCustomFoods()
        {
            List<FoodItem> combined = new List<FoodItem>(BuiltIn);
            HashSet<string> usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < BuiltIn.Length; i++)
            {
                BuiltIn[i].Index = i;
                usedIds.Add(BuiltIn[i].Id);
            }
            if (!BuildFeatures.CustomFoodsEnabled)
            {
                items = BuiltIn;
                return;
            }
            List<FoodItem> customs = CustomFoodLoader.LoadAll(usedIds);
            for (int i = 0; i < customs.Count; i++)
            {
                customs[i].Index = combined.Count;
                combined.Add(customs[i]);
            }
            items = combined.ToArray();
        }

        internal static FoodItem Get(FoodKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < BuiltIn.Length ? BuiltIn[index] : BuiltIn[0];
        }

        internal static FoodItem GetByIndex(int index)
        {
            return index >= 0 && index < items.Length ? items[index] : items[0];
        }

        internal static FoodItem FindById(string id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < items.Length; i++)
                if (String.Equals(items[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return items[i];
            return null;
        }

        internal static string StyleLabel(FoodEatStyle style)
        {
            switch (style)
            {
                case FoodEatStyle.Skewer: return "单手签串";
                case FoodEatStyle.Utensil: return "盘叉甜品";
                case FoodEatStyle.Bowl: return "端碗筷子";
                case FoodEatStyle.Drink: return "吸管饮品";
                default: return "手捧啃咬";
            }
        }
    }
}
