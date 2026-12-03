using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace SuiGuang
{
    /// <summary>
    /// Loads user-defined custom foods (*.json) and custom eating pose PNGs from:
    /// 1) &lt;ExeDir&gt;\custom_foods\  (portable pack next to executable)
    /// 2) %LOCALAPPDATA%\SuiGuangDesktopPet\custom_foods\  (persistent user folder)
    /// </summary>
    internal static class CustomFoodLoader
    {
        private static readonly string[] StyleAssetNames = {
            "eat-handheld", "eat-skewer", "eat-utensil", "eat-bowl", "eat-drink"
        };
        // Poses are loaded once at startup. Cache missing paths too so rendering
        // never polls the filesystem; changes take effect after restarting.
        private static readonly Dictionary<FoodEatStyle, string> GlobalPosePaths = new Dictionary<FoodEatStyle, string>();

        internal static string PortableDir
        {
            get
            {
                try { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_foods"); }
                catch { return null; }
            }
        }

        internal static string UserDataDir
        {
            get
            {
                try
                {
                    string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    return String.IsNullOrEmpty(appData) ? null : Path.Combine(Path.Combine(appData, "SuiGuangDesktopPet"), "custom_foods");
                }
                catch { return null; }
            }
        }

        internal static string GlobalPoseOverridePath(FoodEatStyle style)
        {
            if (!BuildFeatures.CustomFoodsEnabled) return null;
            int idx = (int)style;
            if (idx < 0 || idx >= StyleAssetNames.Length) return null;
            string cached;
            if (GlobalPosePaths.TryGetValue(style, out cached)) return cached;
            string file = StyleAssetNames[idx] + ".png";
            string[] roots = { PortableDir, UserDataDir };
            for (int i = 0; i < roots.Length; i++)
            {
                if (String.IsNullOrEmpty(roots[i])) continue;
                string candidate = Path.Combine(Path.Combine(roots[i], "poses"), file);
                if (File.Exists(candidate))
                {
                    GlobalPosePaths[style] = candidate;
                    return candidate;
                }
            }
            GlobalPosePaths[style] = null;
            return null;
        }

        internal static List<FoodItem> LoadAll(HashSet<string> usedIds)
        {
            List<FoodItem> results = new List<FoodItem>();
            if (!BuildFeatures.CustomFoodsEnabled) return results;
            string[] roots = { PortableDir, UserDataDir };
            for (int r = 0; r < roots.Length; r++)
            {
                string dir = roots[r];
                if (String.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;
                try
                {
                    string[] files = Directory.GetFiles(dir, "*.json", SearchOption.TopDirectoryOnly);
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < files.Length; i++)
                        ParseFile(files[i], dir, usedIds, results);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return results;
        }

        internal static string EnsureUserFolder()
        {
            if (!BuildFeatures.CustomFoodsEnabled) return null;
            string dir = UserDataDir ?? PortableDir;
            if (String.IsNullOrEmpty(dir)) return null;
            try
            {
                Directory.CreateDirectory(dir);
                Directory.CreateDirectory(Path.Combine(dir, "poses"));
                string readme = Path.Combine(dir, "README_自定义食物规范.txt");
                if (!File.Exists(readme))
                {
                    File.WriteAllText(readme,
                        "=== 小小穗光 · 自定义食物与动作规范 ===\r\n" +
                        "1. 在本目录放置任意 *.json 文件即可添加自定义食物（支持单个对象或 {\"foods\": [...]} 数组），重启程序后自动加载。\r\n" +
                        "2. eatStyle 支持 5 套通用进食动作分类：\r\n" +
                        "   - handheld : 手捧啃咬类（肉夹馍、包子、饭团、汉堡、三明治等）\r\n" +
                        "   - skewer   : 单手签串类（冰糖葫芦、烤串、章鱼小丸子签等）\r\n" +
                        "   - utensil  : 盘叉甜品类（蛋糕、布丁、冰淇淋杯等）\r\n" +
                        "   - bowl     : 端碗筷子类（拉面、盖饭、汤圆、水饺等）\r\n" +
                        "   - drink    : 吸管饮品类（奶茶、果汁、咖啡、汽水等）\r\n" +
                        "3. 若想为某种食物提供专属进食姿势立绘，可填写 poseSprite（340x400 透明 PNG，脚底对齐 y=381）；\r\n" +
                        "   若立绘本身已画出食物，将 drawProp 设为 false 即可。\r\n" +
                        "4. 在 poses\\ 子目录放置 eat-handheld.png / eat-skewer.png / eat-utensil.png / eat-bowl.png / eat-drink.png 可全局替换对应分类的通用动作立绘。\r\n" +
                        "5. 完整字段说明与示例请参考源码包中的《自定义食物与动作规范.md》。\r\n",
                        Encoding.UTF8);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return dir;
        }

        private static void ParseFile(string filePath, string baseDir, HashSet<string> usedIds, List<FoodItem> output)
        {
            try
            {
                string raw = File.ReadAllText(filePath, Encoding.UTF8);
                object parsed = MiniJson.Parse(raw);
                List<object> entries = new List<object>();
                Dictionary<string, object> rootObj = parsed as Dictionary<string, object>;
                if (rootObj != null)
                {
                    object listObj;
                    if (rootObj.TryGetValue("foods", out listObj) && listObj is List<object>)
                        entries.AddRange((List<object>)listObj);
                    else
                        entries.Add(rootObj);
                }
                else if (parsed is List<object>)
                {
                    entries.AddRange((List<object>)parsed);
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    Dictionary<string, object> dict = entries[i] as Dictionary<string, object>;
                    if (dict == null) continue;
                    FoodItem item = BuildFoodItem(dict, baseDir, usedIds);
                    if (item != null)
                    {
                        usedIds.Add(item.Id);
                        output.Add(item);
                    }
                }
            }
            catch { }
        }

        private static FoodItem BuildFoodItem(Dictionary<string, object> d, string baseDir, HashSet<string> usedIds)
        {
            string id = ReadString(d, "id", null);
            string name = ReadString(d, "name", null);
            if (String.IsNullOrEmpty(id) || String.IsNullOrEmpty(name)) return null;
            id = SanitizeId(id);
            if (String.IsNullOrEmpty(id) || usedIds.Contains(id)) return null;

            FoodEatStyle style = ParseEatStyle(ReadString(d, "eatStyle", "handheld"));
            FoodMotionProfile motion = ParseMotionProfile(ReadString(d, "motionProfile", null), style);
            FoodParticleStyle particles = ParseParticleStyle(ReadString(d, "particles", null), style);

            string category = ReadString(d, "category", "自定义美食");
            string desc = ReadString(d, "description", "专属自定义美食，快喂给穗光尝尝！");
            int gain = Math.Max(1, Math.Min(100, ReadInt(d, "satietyGain", 18)));
            int stock = Math.Max(1, Math.Min(999, ReadInt(d, "initialStock", 10)));
            double dur = Math.Max(1.2, Math.Min(6.0, ReadDouble(d, "eatDuration", 2.60)));
            Color accent = ParseColor(ReadString(d, "accentColor", null), DefaultAccent(style));
            Color tint = ParseColor(ReadString(d, "tintColor", null), SoftTint(accent));
            bool happyFinale = ReadBool(d, "happyFinale", style == FoodEatStyle.Utensil);
            bool drawProp = ReadBool(d, "drawProp", true);
            float? anchorX = ReadNullableFloat(d, "propAnchorX");
            float? anchorY = ReadNullableFloat(d, "propAnchorY");
            float propScale = ReadFloat(d, "propScale", 1f);

            string iconPath = ResolveAsset(baseDir, ReadString(d, "icon", null));
            string propPath = ResolveAsset(baseDir, ReadString(d, "prop", null));
            string posePath = ResolveAsset(baseDir, ReadString(d, "poseSprite", null));
            string finalePath = ResolveAsset(baseDir, ReadString(d, "finaleSprite", null));
            if (iconPath == null && propPath != null) iconPath = propPath;
            if (propPath == null && iconPath != null) propPath = iconPath;

            string[] lines = ReadStringArray(d, "eatLines");
            if (lines == null || lines.Length == 0)
            {
                lines = new[] {
                    String.Format("哇——{0}超级好吃呀！", name),
                    String.Format("唔姆唔姆，最喜欢你投喂的{0}啦～", name)
                };
            }

            return new FoodItem(id, name, category, desc, gain, stock, dur, accent, tint,
                style, motion, particles, happyFinale, lines,
                iconPath, propPath, drawProp, anchorX, anchorY, propScale, posePath, finalePath);
        }

        private static string SanitizeId(string raw)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    sb.Append(c);
            }
            return sb.ToString().ToLowerInvariant();
        }

        private static string ResolveAsset(string baseDir, string relative)
        {
            if (String.IsNullOrEmpty(relative)) return null;
            try
            {
                string full = Path.IsPathRooted(relative) ? relative : Path.Combine(baseDir, relative);
                return File.Exists(full) ? full : null;
            }
            catch { return null; }
        }

        private static FoodEatStyle ParseEatStyle(string value)
        {
            if (String.IsNullOrEmpty(value)) return FoodEatStyle.Handheld;
            switch (value.Trim().ToLowerInvariant())
            {
                case "skewer": case "stick": return FoodEatStyle.Skewer;
                case "utensil": case "fork": case "spoon": case "cake": case "dessert": return FoodEatStyle.Utensil;
                case "bowl": case "noodles": case "rice": case "chopsticks": return FoodEatStyle.Bowl;
                case "drink": case "cup": case "straw": case "beverage": return FoodEatStyle.Drink;
                default: return FoodEatStyle.Handheld;
            }
        }

        private static FoodMotionProfile ParseMotionProfile(string value, FoodEatStyle style)
        {
            if (!String.IsNullOrEmpty(value))
            {
                switch (value.Trim().ToLowerInvariant())
                {
                    case "crunch": return FoodMotionProfile.Crunch;
                    case "big_bite": case "bigbite": case "bite": return FoodMotionProfile.BigBite;
                    case "blow_bite": case "blowbite": case "blow": return FoodMotionProfile.BlowBite;
                    case "soft_munch": case "softmunch": case "munch": return FoodMotionProfile.SoftMunch;
                    case "pep_bite": case "pepbite": return FoodMotionProfile.PepBite;
                    case "fork_scoop": case "forkscoop": case "scoop": return FoodMotionProfile.ForkScoop;
                    case "slurp_sip": case "slurpsip": case "slurp": return FoodMotionProfile.SlurpSip;
                    case "straw_sip": case "strawsip": case "sip": return FoodMotionProfile.StrawSip;
                }
            }
            switch (style)
            {
                case FoodEatStyle.Skewer: return FoodMotionProfile.Crunch;
                case FoodEatStyle.Utensil: return FoodMotionProfile.ForkScoop;
                case FoodEatStyle.Bowl: return FoodMotionProfile.SlurpSip;
                case FoodEatStyle.Drink: return FoodMotionProfile.StrawSip;
                default: return FoodMotionProfile.SoftMunch;
            }
        }

        private static FoodParticleStyle ParseParticleStyle(string value, FoodEatStyle style)
        {
            if (!String.IsNullOrEmpty(value))
            {
                switch (value.Trim().ToLowerInvariant())
                {
                    case "stars": return FoodParticleStyle.Stars;
                    case "savory": case "aura": return FoodParticleStyle.SavoryAura;
                    case "warm": case "steam": return FoodParticleStyle.WarmSteamy;
                    case "hearts": return FoodParticleStyle.SweetHearts;
                    case "leaves": return FoodParticleStyle.MintLeaves;
                    case "berry": case "celebration": return FoodParticleStyle.BerryCelebration;
                    case "notes": return FoodParticleStyle.NoodleNotes;
                    case "bubbles": return FoodParticleStyle.BobaBubbles;
                }
            }
            switch (style)
            {
                case FoodEatStyle.Skewer: return FoodParticleStyle.Stars;
                case FoodEatStyle.Utensil: return FoodParticleStyle.SweetHearts;
                case FoodEatStyle.Bowl: return FoodParticleStyle.NoodleNotes;
                case FoodEatStyle.Drink: return FoodParticleStyle.BobaBubbles;
                default: return FoodParticleStyle.WarmSteamy;
            }
        }

        private static Color DefaultAccent(FoodEatStyle style)
        {
            switch (style)
            {
                case FoodEatStyle.Skewer: return Color.FromArgb(204, 68, 76);
                case FoodEatStyle.Utensil: return Color.FromArgb(208, 78, 120);
                case FoodEatStyle.Bowl: return Color.FromArgb(192, 114, 38);
                case FoodEatStyle.Drink: return Color.FromArgb(124, 96, 178);
                default: return Color.FromArgb(72, 138, 108);
            }
        }

        private static Color SoftTint(Color accent)
        {
            return Color.FromArgb(
                235 + (accent.R * 20 / 255),
                235 + (accent.G * 20 / 255),
                235 + (accent.B * 20 / 255));
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (String.IsNullOrEmpty(hex)) return fallback;
            string s = hex.Trim();
            if (s.StartsWith("#", StringComparison.Ordinal)) s = s.Substring(1);
            if (s.Length != 6) return fallback;
            int rgb;
            if (!Int32.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb)) return fallback;
            return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        private static string ReadString(Dictionary<string, object> d, string key, string fallback)
        {
            object v;
            return d.TryGetValue(key, out v) && v is string ? ((string)v).Trim() : fallback;
        }

        private static int ReadInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is double) return (int)Math.Round((double)v);
            int parsed;
            return Int32.TryParse(v.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private static double ReadDouble(Dictionary<string, object> d, string key, double fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is double) return (double)v;
            double parsed;
            return Double.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        private static float ReadFloat(Dictionary<string, object> d, string key, float fallback)
        {
            return (float)ReadDouble(d, key, fallback);
        }

        private static float? ReadNullableFloat(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return null;
            if (v is double) return (float)(double)v;
            float parsed;
            return Single.TryParse(v.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? (float?)parsed : null;
        }

        private static bool ReadBool(Dictionary<string, object> d, string key, bool fallback)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is bool) return (bool)v;
            bool parsed;
            return Boolean.TryParse(v.ToString(), out parsed) ? parsed : fallback;
        }

        private static string[] ReadStringArray(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v)) return null;
            List<object> list = v as List<object>;
            if (list == null) return null;
            List<string> lines = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                string s = list[i] as string;
                if (!String.IsNullOrEmpty(s)) lines.Add(s.Trim());
            }
            return lines.ToArray();
        }

        /// <summary>Minimal pure C# 5 JSON parser with zero external assembly dependencies.</summary>
        private sealed class MiniJson
        {
            private readonly string text;
            private int pos;

            private MiniJson(string text) { this.text = text; }

            internal static object Parse(string json)
            {
                if (String.IsNullOrEmpty(json)) return null;
                MiniJson p = new MiniJson(json);
                return p.ReadValue();
            }

            private void SkipWs()
            {
                while (pos < text.Length)
                {
                    char c = text[pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF') { pos++; continue; }
                    if (c == '/' && pos + 1 < text.Length && text[pos + 1] == '/')
                    {
                        pos += 2;
                        while (pos < text.Length && text[pos] != '\n') pos++;
                        continue;
                    }
                    break;
                }
            }

            private object ReadValue()
            {
                SkipWs();
                if (pos >= text.Length) return null;
                char c = text[pos];
                if (c == '{') return ReadObject();
                if (c == '[') return ReadArray();
                if (c == '"') return ReadString();
                if (c == 't' && Match("true")) return true;
                if (c == 'f' && Match("false")) return false;
                if (c == 'n' && Match("null")) return null;
                return ReadNumber();
            }

            private Dictionary<string, object> ReadObject()
            {
                Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                pos++; // '{'
                while (pos < text.Length)
                {
                    SkipWs();
                    if (pos < text.Length && text[pos] == '}') { pos++; return dict; }
                    string key = ReadString();
                    SkipWs();
                    if (pos < text.Length && text[pos] == ':') pos++;
                    object val = ReadValue();
                    if (key != null) dict[key] = val;
                    SkipWs();
                    if (pos < text.Length && text[pos] == ',') { pos++; continue; }
                    if (pos < text.Length && text[pos] == '}') { pos++; return dict; }
                    break;
                }
                return dict;
            }

            private List<object> ReadArray()
            {
                List<object> list = new List<object>();
                pos++; // '['
                while (pos < text.Length)
                {
                    SkipWs();
                    if (pos < text.Length && text[pos] == ']') { pos++; return list; }
                    list.Add(ReadValue());
                    SkipWs();
                    if (pos < text.Length && text[pos] == ',') { pos++; continue; }
                    if (pos < text.Length && text[pos] == ']') { pos++; return list; }
                    break;
                }
                return list;
            }

            private string ReadString()
            {
                if (pos >= text.Length || text[pos] != '"') return null;
                pos++;
                StringBuilder sb = new StringBuilder();
                while (pos < text.Length)
                {
                    char c = text[pos++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\' && pos < text.Length)
                    {
                        char esc = text[pos++];
                        if (esc == '"' || esc == '\\' || esc == '/') sb.Append(esc);
                        else if (esc == 'n') sb.Append('\n');
                        else if (esc == 'r') sb.Append('\r');
                        else if (esc == 't') sb.Append('\t');
                        else if (esc == 'u' && pos + 4 <= text.Length)
                        {
                            int code;
                            if (Int32.TryParse(text.Substring(pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                sb.Append((char)code);
                            pos += 4;
                        }
                    }
                    else sb.Append(c);
                }
                return sb.ToString();
            }

            private object ReadNumber()
            {
                int start = pos;
                while (pos < text.Length)
                {
                    char c = text[pos];
                    if ((c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E') pos++;
                    else break;
                }
                double val;
                if (Double.TryParse(text.Substring(start, pos - start), NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                    return val;
                return 0.0;
            }

            private bool Match(string lit)
            {
                if (pos + lit.Length > text.Length) return false;
                for (int i = 0; i < lit.Length; i++)
                    if (text[pos + i] != lit[i]) return false;
                pos += lit.Length;
                return true;
            }
        }
    }
}
