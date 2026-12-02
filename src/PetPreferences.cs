using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;

namespace SuiGuang
{
    internal sealed class PetPreferences
    {
        internal const int CandyLimit = 5;
        internal Point? Position;
        internal int Size = 1;
        internal bool Roam = true;
        internal bool Quiet;
        internal bool TopMost = true;
        internal bool EdgeSnap = true;
        internal EdgeDock Dock = EdgeDock.None;
        internal int CustomFocusMinutes = 60;
        internal int Satiety = SatietySystem.DefaultSatiety;
        internal ReminderEntry Reminder { get; private set; }

        private readonly string path;
        private readonly string candyPath;
        private readonly string reminderPath;
        private readonly string focusPath;
        private readonly string satietyPath;
        private readonly string pantryPath;
        private readonly Dictionary<string, int> foodCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private DateTime candyDate;
        private int candyCount;

        internal PetPreferences(bool temporary)
            : this(temporary ? null : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
        {
        }

        internal PetPreferences(string localData)
        {
            for (int i = 0; i < FoodCatalog.All.Length; i++)
                foodCounts[FoodCatalog.All[i].Id] = FoodCatalog.All[i].InitialStock;
            if (String.IsNullOrEmpty(localData)) return;
            string folder = Path.Combine(localData, "SuiGuangDesktopPet");
            path = Path.Combine(folder, "settings.v4");
            candyPath = Path.Combine(folder, "candy.v1");
            reminderPath = Path.Combine(folder, "reminder.v1");
            focusPath = Path.Combine(folder, "focus.v1");
            satietyPath = Path.Combine(folder, "satiety.v1");
            pantryPath = Path.Combine(folder, "pantry.v1");
            ReadCandy();
            ReadReminder();
            ReadCustomFocus();
            ReadSatiety();
            ReadPantry();

            try
            {
                string source = path;
                int version = 4;
                if (!File.Exists(source))
                {
                    source = Path.Combine(folder, "settings.v3");
                    version = 3;
                }
                if (!File.Exists(source))
                {
                    source = Path.Combine(folder, "settings.v2");
                    version = 2;
                }
                if (!File.Exists(source))
                {
                    source = Path.Combine(folder, "settings.v1");
                    version = 1;
                }
                if (!File.Exists(source)) return;

                string[] fields = File.ReadAllText(source).Trim().Split(',');
                int x, y, size;
                bool roam, topMost, quiet, edgeSnap;
                if (version == 4 && fields.Length != 8) return;
                if (version == 3 && fields.Length != 6) return;
                if (version <= 2 && fields.Length != 6 && fields.Length != 7) return;

                if (Int32.TryParse(fields[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) &&
                    Int32.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
                    Position = new Point(x, y);
                if (Int32.TryParse(fields[2], out size) && size >= 0 && size <= 2) Size = size;
                int behavior = version <= 2 ? 4 : 3;
                if (Boolean.TryParse(fields[behavior], out roam)) Roam = roam;
                if (Boolean.TryParse(fields[behavior + 1], out topMost)) TopMost = topMost;
                if (fields.Length > behavior + 2 && Boolean.TryParse(fields[behavior + 2], out quiet)) Quiet = quiet;
                if (version == 4)
                {
                    if (Boolean.TryParse(fields[6], out edgeSnap)) EdgeSnap = edgeSnap;
                    int dockValue;
                    if (Int32.TryParse(fields[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out dockValue) &&
                        dockValue >= (int)EdgeDock.None && dockValue <= (int)EdgeDock.Bottom)
                        Dock = (EdgeDock)dockValue;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal void Save(Point position)
        {
            string contents = String.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7}\n",
                position.X, position.Y, Size, Roam, TopMost, Quiet, EdgeSnap, (int)Dock);
            SaveAtomic(path, contents);
        }

        internal int CandyForToday(DateTime localTime)
        {
            return candyDate == localTime.Date ? candyCount : 0;
        }

        internal void SetReminder(ReminderEntry reminder)
        {
            Reminder = reminder;
            SaveAtomic(reminderPath, reminder == null ? String.Empty : reminder.StoredForm());
        }

        internal void SetCustomFocusMinutes(int minutes)
        {
            CustomFocusMinutes = Math.Max(FocusTimer.MinFocusMinutes, Math.Min(FocusTimer.MaxFocusMinutes, minutes));
            SaveAtomic(focusPath, CustomFocusMinutes.ToString(CultureInfo.InvariantCulture) + "\n");
        }

        private void ReadCustomFocus()
        {
            try
            {
                if (!File.Exists(focusPath)) return;
                int minutes;
                if (Int32.TryParse(File.ReadAllText(focusPath).Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out minutes) &&
                    minutes >= FocusTimer.MinFocusMinutes && minutes <= FocusTimer.MaxFocusMinutes)
                    CustomFocusMinutes = minutes;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal void SaveSatiety(int value)
        {
            Satiety = SatietySystem.Clamp(value);
            SaveAtomic(satietyPath, Satiety.ToString(CultureInfo.InvariantCulture) + "\n");
        }

        private void ReadSatiety()
        {
            try
            {
                if (!File.Exists(satietyPath)) return;
                int value;
                if (Int32.TryParse(File.ReadAllText(satietyPath).Trim(), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out value))
                    Satiety = SatietySystem.Clamp(value);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal int FoodCount(FoodKind kind)
        {
            return FoodCount(FoodCatalog.Get(kind));
        }

        internal int FoodCount(FoodItem item)
        {
            if (item == null) return 0;
            int count;
            return foodCounts.TryGetValue(item.Id, out count) ? count : item.InitialStock;
        }

        internal bool TryConsumeFood(FoodKind kind)
        {
            return TryConsumeFood(FoodCatalog.Get(kind));
        }

        internal bool TryConsumeFood(FoodItem item)
        {
            if (item == null) return false;
            int current = FoodCount(item);
            if (current <= 0) return false;
            foodCounts[item.Id] = current - 1;
            SavePantry();
            return true;
        }

        private void SavePantry()
        {
            string contents = String.Empty;
            foreach (KeyValuePair<string, int> kv in foodCounts)
                contents += kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture) + "\n";
            SaveAtomic(pantryPath, contents);
        }

        private void ReadPantry()
        {
            try
            {
                if (!File.Exists(pantryPath)) return;
                string[] lines = File.ReadAllLines(pantryPath);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string id = line.Substring(0, eq).Trim();
                    int count;
                    if (!String.IsNullOrEmpty(id) && Int32.TryParse(line.Substring(eq + 1).Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out count) && count >= 0)
                        foodCounts[id] = Math.Min(999, count);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private void ReadReminder()
        {
            try
            {
                if (File.Exists(reminderPath)) Reminder = ReminderEntry.Read(File.ReadAllText(reminderPath));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal bool TryEatCandy(DateTime localTime)
        {
            int count = CandyForToday(localTime);
            if (count >= CandyLimit) return false;
            candyDate = localTime.Date;
            candyCount = count + 1;
            SaveAtomic(candyPath, String.Format(CultureInfo.InvariantCulture, "{0:yyyyMMdd},{1}\n",
                candyDate, candyCount));
            return true;
        }

        private void ReadCandy()
        {
            try
            {
                if (!File.Exists(candyPath)) return;
                string[] fields = File.ReadAllText(candyPath).Trim().Split(',');
                DateTime date;
                int count;
                if (fields.Length != 2 ||
                    !DateTime.TryParseExact(fields[0], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) ||
                    !Int32.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out count))
                    return;
                candyDate = date;
                candyCount = Math.Min(CandyLimit, count);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static void SaveAtomic(string target, string contents)
        {
            if (target == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                string staging = target + ".tmp";
                File.WriteAllText(staging, contents);
                if (File.Exists(target)) File.Replace(staging, target, null);
                else File.Move(staging, target);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
