using System;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;

// Exercise the real renderer continuously, including the end of each bite/slurp.
// Sparse screenshots missed the nearly-degenerate noodle Bezier regression.
internal static class FoodRenderProbe
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static int Main(string[] args)
    {
        try
        {
            Assembly application = Assembly.LoadFrom(args[0]);
            Type artType = application.GetType("SuiGuang.PetArt");
            Type frameType = application.GetType("SuiGuang.PetFrame");
            object art = Activator.CreateInstance(artType, true);
            object frame = Activator.CreateInstance(frameType, true);
            frameType.GetField("Pose", Flags).SetValue(frame, Enum.Parse(application.GetType("SuiGuang.Pose"), "EatFood"));
            MethodInfo draw = artType.GetMethod("Draw", Flags);
            Array foods = (Array)application.GetType("SuiGuang.FoodCatalog").GetField("BuiltIn", Flags).GetValue(null);
            int rendered = 0;
            using ((IDisposable)art)
            using (Bitmap bitmap = new Bitmap(320, 423))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                foreach (object food in foods)
                {
                    Type foodType = food.GetType();
                    string id = (string)foodType.GetField("Id", Flags).GetValue(food);
                    double duration = (double)foodType.GetField("EatDuration", Flags).GetValue(food);
                    object kind = foodType.GetProperty("Kind", Flags).GetValue(food, null);
                    frameType.GetField("EatingFood", Flags).SetValue(frame, kind);
                    Stopwatch elapsed = Stopwatch.StartNew();
                    for (int i = 0; i <= 180; i++)
                    {
                        double age = duration * i / 180.0;
                        Render(draw, art, graphics, frameType, frame, age, age);
                        rendered++;
                    }
                    if (id == "noodles")
                    {
                        // Exact runtime failure found during the initial continuous benchmark.
                        Render(draw, art, graphics, frameType, frame, .4 + 98 / 90.0, 98 / 60.0);
                        rendered++;
                    }
                    Console.WriteLine(id + ": complete sequence passed (" + elapsed.ElapsedMilliseconds + " ms).");
                }
            }
            Console.WriteLine(rendered + " food frames rendered successfully.");
            return 0;
        }
        catch (Exception error)
        {
            Exception cause = error.InnerException ?? error;
            Console.Error.WriteLine(cause.GetType().Name + ": " + cause.Message + "\n" + cause.StackTrace);
            return 1;
        }
    }

    private static void Render(MethodInfo draw, object art, Graphics graphics, Type frameType, object frame, double age, double time)
    {
        frameType.GetField("PoseTime", Flags).SetValue(frame, age);
        frameType.GetField("Time", Flags).SetValue(frame, time);
        draw.Invoke(art, new object[] { graphics, 1f, frame });
    }
}
