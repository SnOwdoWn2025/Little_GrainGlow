using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Reflect over the real executable to cover release policy and embedded artwork.
// Never construct a live PetWindow or read/write the user's PetPreferences.
internal static class PantryUIProbe
{
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private const string FixtureId = "pantry_ui_probe_food";
    private static Assembly application;
    private static Type foodType;
    private static int assertions;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Check(args.Length == 2, "Expected build flavor and application path.");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            application = Assembly.LoadFrom(args[1]);
            foodType = TypeOf("FoodItem");
            bool internalBuild = args[0] == "internal";
            string fixtures = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_foods");
            Directory.CreateDirectory(fixtures);
            File.WriteAllText(Path.Combine(fixtures, "pantry-ui-fixture.json"),
                "{\"id\":\"" + FixtureId + "\",\"name\":\"测试点心\",\"satietyGain\":23,\"initialStock\":7}");
            CallStatic("FoodCatalog", "LoadCustomFoods");
            Array foods = (Array)TypeOf("FoodCatalog").GetProperty("All", Members).GetValue(null, null);
            Check(internalBuild ? foods.Length > 8 : foods.Length == 8, "Unexpected catalog for build flavor.");
            object custom = CallStatic("FoodCatalog", "FindById", FixtureId);
            Check(internalBuild ? custom != null : custom == null, "Custom fixture visibility is incorrect.");

            using (Icon icon = (Icon)CallStatic("PetArt", "LoadIcon"))
            {
                CheckNormalPantry(foods, internalBuild, icon);
                CheckFullSatiety(icon);
                CheckEmptyStock(foods, icon);
                if (internalBuild) CheckCustomSelection(custom, icon);
            }
            Console.WriteLine(args[0] + ": pantry UI passed (" + assertions + " assertions).");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.ToString());
            return 1;
        }
    }

    private static void CheckNormalPantry(Array foods, bool internalBuild, Icon icon)
    {
        object preferences = TemporaryPreferences();
        using (Form pantry = Pantry(85, preferences, icon))
        {
            Control[] cards = Cards(pantry);
            Check(cards.Length == foods.Length, "Pantry is missing food cards.");
            int customButtons = 0;
            foreach (Control control in Descendants(pantry))
                if (control.Text == "自定义目录…") customButtons++;
            Check(customButtons == (internalBuild ? 1 : 0), "Custom directory button violates build policy.");
            Check(Object.ReferenceEquals(Selected(pantry), foods.GetValue(0)), "Default selection is incorrect.");
            Click(cards[1]);
            Check(Object.ReferenceEquals(Selected(pantry), foods.GetValue(1)), "Card click did not select its food.");
            int selectedCount = 0;
            foreach (Control card in cards)
                if ((bool)card.GetType().GetProperty("Selected", Members).GetValue(card, null)) selectedCount++;
            Check(selectedCount == 1, "Exactly one food card should be selected.");
            Control feed = (Control)Field(pantry, "feedButton");
            Check(feed.Enabled, "In-stock food cannot be fed.");
            Check(((Label)Field(pantry, "selectionHint")).Text.Contains("剩余 10 份"), "Selection stock count is missing.");
            Save(pantry, "pantry-stocked.png");
            Click(feed);
            Check(pantry.DialogResult == DialogResult.OK, "Feed button did not confirm selection.");
            Check(Count(preferences, foods.GetValue(1)) == 10, "Selecting food prematurely consumed inventory.");
        }
    }

    private static void CheckFullSatiety(Icon icon)
    {
        object preferences = TemporaryPreferences();
        using (Form pantry = Pantry(100, preferences, icon))
        {
            Control feed = (Control)Field(pantry, "feedButton");
            Check(feed.Enabled, "Full satiety must retain feeding behavior.");
            Save(pantry, "pantry-full-satiety.png");
            Click(feed);
            Check(pantry.DialogResult == DialogResult.OK, "Full satiety rejected food confirmation.");
            object selected = Selected(pantry);
            int before = Count(preferences, selected);
            Check(Consume(preferences, selected), "Confirmed food cannot be consumed.");
            Check(Count(preferences, selected) == before - 1, "Food consumption must subtract one portion.");
            object satiety = Activator.CreateInstance(TypeOf("SatietySystem"), Members, null, new object[] { 100 }, null);
            int gain = (int)foodType.GetField("SatietyGain", Members).GetValue(selected);
            Call(satiety, "Feed", gain);
            Check((int)satiety.GetType().GetProperty("Value", Members).GetValue(satiety, null) == 100,
                "Feeding at full satiety must remain capped at 100.");
        }
    }

    private static void CheckEmptyStock(Array foods, Icon icon)
    {
        object preferences = TemporaryPreferences();
        object first = foods.GetValue(0);
        while (Consume(preferences, first)) { }
        Check(Count(preferences, first) == 0, "Stock should stop at zero.");
        using (Form pantry = Pantry(20, preferences, icon))
        {
            Check(Object.ReferenceEquals(Selected(pantry), foods.GetValue(1)), "Default selection must skip empty food.");
            Click(Cards(pantry)[0]);
            Check(!((Control)Field(pantry, "feedButton")).Enabled, "Empty food feed button must be disabled.");
            Call(pantry, "ConfirmFeed");
            Check(pantry.DialogResult != DialogResult.OK, "Empty food bypassed the confirmation guard.");
            Save(pantry, "pantry-hungry-empty-selection.png");
            Click(Cards(pantry)[1]);
            Check(((Control)Field(pantry, "feedButton")).Enabled, "Selecting stocked food did not enable feeding.");
            typeof(Control).GetMethod("OnDoubleClick", Members).Invoke(Cards(pantry)[1], new object[] { EventArgs.Empty });
            Check(pantry.DialogResult == DialogResult.OK, "Double-click did not confirm the selected food.");
        }
        foreach (object food in foods) while (Consume(preferences, food)) { }
        using (Form pantry = Pantry(20, preferences, icon))
        {
            Check(!((Control)Field(pantry, "feedButton")).Enabled, "Empty pantry must disable feeding.");
            Call(pantry, "ConfirmFeed");
            Check(pantry.DialogResult != DialogResult.OK, "Empty pantry allowed feeding.");
            Save(pantry, "pantry-all-empty.png");
        }
    }

    private static void CheckCustomSelection(object custom, Icon icon)
    {
        object preferences = TemporaryPreferences();
        using (Form pantry = Pantry(45, preferences, icon))
        {
            Control target = null;
            foreach (Control card in Cards(pantry))
                if (Object.ReferenceEquals(card.GetType().GetField("Item", Members).GetValue(card), custom)) target = card;
            Check(target != null, "Internal custom food has no card.");
            ((ScrollableControl)target.Parent).ScrollControlIntoView(target);
            Click(target);
            Check(Object.ReferenceEquals(Selected(pantry), custom), "Custom food cannot be selected.");
            Check(((Label)Field(pantry, "selectionHint")).Text.Contains("剩余 7 份"), "Custom food stock is incorrect.");
            Save(pantry, "pantry-custom-selection.png");
            Click((Control)Field(pantry, "feedButton"));
            Check(pantry.DialogResult == DialogResult.OK, "Internal custom food cannot be confirmed.");
        }
    }

    private static Type TypeOf(string name) { return application.GetType("SuiGuang." + name, true); }
    private static object TemporaryPreferences()
    {
        return Activator.CreateInstance(TypeOf("PetPreferences"), Members, null, new object[] { true }, null);
    }
    private static Form Pantry(int satiety, object preferences, Icon icon)
    {
        Form form = (Form)Activator.CreateInstance(TypeOf("FoodPantryDialog"), Members, null,
            new object[] { satiety, preferences, icon }, null);
        // WinForms omits invisible child controls from DrawToBitmap. Realize the
        // dialog off-screen and fully transparent; it never takes desktop focus.
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.Opacity = 0;
        form.Show();
        Application.DoEvents();
        return form;
    }
    private static object Field(object instance, string name) { return instance.GetType().GetField(name, Members).GetValue(instance); }
    private static object Selected(Form pantry) { return pantry.GetType().GetProperty("SelectedFoodItem", Members).GetValue(pantry, null); }
    private static Control[] Cards(Form pantry)
    {
        Array array = (Array)Field(pantry, "cards");
        Control[] controls = new Control[array.Length];
        for (int i = 0; i < controls.Length; i++) controls[i] = (Control)array.GetValue(i);
        return controls;
    }
    private static object Call(object instance, string name, params object[] args)
    {
        return instance.GetType().GetMethod(name, Members).Invoke(instance, args);
    }
    private static object CallStatic(string type, string name, params object[] args)
    {
        return TypeOf(type).GetMethod(name, Members).Invoke(null, args);
    }
    private static int Count(object preferences, object food)
    {
        return (int)preferences.GetType().GetMethod("FoodCount", Members, null, new Type[] { foodType }, null).Invoke(preferences, new object[] { food });
    }
    private static bool Consume(object preferences, object food)
    {
        return (bool)preferences.GetType().GetMethod("TryConsumeFood", Members, null, new Type[] { foodType }, null).Invoke(preferences, new object[] { food });
    }
    private static void Click(Control control)
    {
        typeof(Control).GetMethod("OnClick", Members).Invoke(control, new object[] { EventArgs.Empty });
    }
    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control descendant in Descendants(child)) yield return descendant;
        }
    }
    private static void Save(Form pantry, string name)
    {
        pantry.PerformLayout();
        using (Bitmap bitmap = new Bitmap(pantry.Width, pantry.Height))
        {
            pantry.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
            HashSet<int> colors = new HashSet<int>();
            for (int y = 60; y < bitmap.Height - 30; y += 13)
                for (int x = 20; x < bitmap.Width - 20; x += 13)
                    colors.Add(bitmap.GetPixel(x, y).ToArgb());
            Check(colors.Count > 20, "Pantry snapshot is blank or missing child controls.");
            bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name), ImageFormat.Png);
        }
    }
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new InvalidOperationException(message);
    }
}
