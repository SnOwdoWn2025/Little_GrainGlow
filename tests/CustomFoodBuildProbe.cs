using System;
using System.Collections.Generic;
using System.IO;
using SuiGuang;

internal static class CustomFoodBuildProbe
{
    private const string ProbeId = "build_gate_probe_food";

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static int Main(string[] args)
    {
        bool expectedEnabled = args.Length == 1 && args[0] == "internal";
        Check(BuildFeatures.CustomFoodsEnabled == expectedEnabled, "Incorrect build policy.");

        // The fixture is beside this temporary executable, never in user data.
        string foodDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_foods");
        string poseDir = Path.Combine(foodDir, "poses");
        Directory.CreateDirectory(poseDir);
        File.WriteAllText(Path.Combine(foodDir, "probe.json"),
            "{\"id\":\"" + ProbeId + "\",\"name\":\"Probe\",\"satietyGain\":23,\"initialStock\":7}");
        foreach (FoodEatStyle style in Enum.GetValues(typeof(FoodEatStyle)))
        {
            string[] names = { "handheld", "skewer", "utensil", "bowl", "drink" };
            string posePath = Path.Combine(poseDir, "eat-" + names[(int)style] + ".png");
            // Only path discovery is exercised here, not image decoding.
            File.WriteAllText(posePath, "fixture");
            string discovered = CustomFoodLoader.GlobalPoseOverridePath(style);
            Check(expectedEnabled ? discovered == posePath : discovered == null,
                "Incorrect pose override policy for " + style);
        }

        FoodCatalog.LoadCustomFoods();
        FoodItem probe = FoodCatalog.FindById(ProbeId);
        Check(expectedEnabled ? probe != null : probe == null, "Incorrect catalog visibility.");
        if (expectedEnabled)
            Check(probe.SatietyGain == 23 && probe.InitialStock == 7, "Custom food did not load correctly.");
        else
        {
            Check(FoodCatalog.All.Length == 8, "Public catalog must only contain eight built-in foods.");
            Check(CustomFoodLoader.LoadAll(new HashSet<string>()).Count == 0, "Direct loader bypassed policy.");
            Check(CustomFoodLoader.EnsureUserFolder() == null, "Public build exposed a custom directory.");
        }
        for (int i = 0; i < FoodCatalog.BuiltIn.Length; i++)
        {
            FoodItem item = FoodCatalog.BuiltIn[i];
            Check(item.Index == i && Object.ReferenceEquals(item, FoodCatalog.GetByIndex(i)),
                "Built-in food identity/index changed.");
        }
        FoodCatalog.LoadCustomFoods();
        Check(expectedEnabled ? FoodCatalog.FindById(ProbeId) != null : FoodCatalog.All.Length == 8,
            "Reload violated policy.");
        Console.WriteLine(args[0] + ": custom food policy passed.");
        return 0;
    }
}
