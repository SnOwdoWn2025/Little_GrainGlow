using System.Drawing;
using System.Drawing.Drawing2D;

namespace SuiGuang
{
    internal enum MenuGlyph { None, Pat, Candy, Pantry, PutDown, Focus, CustomTime, Bell, Book, Controls, Resize, Walk,
        Dock, Pin, Home, Hide, Show, Exit, Pause, Play, Stop }

    internal static class MenuIcons
    {
        internal static void Draw(Graphics g, MenuGlyph icon, Color color)
        {
            using (Pen line = new Pen(color, 1.38f) { StartCap = LineCap.Round, EndCap = LineCap.Round,
                LineJoin = LineJoin.Round })
            using (GraphicsPath path = new GraphicsPath())
            {
                switch (icon)
                {
                    case MenuGlyph.Pat:
                        path.AddBezier(9, 14.6f, 4.8f, 11.7f, 2.5f, 9.8f, 2.5f, 7.4f);
                        path.AddBezier(2.5f, 7.4f, 2.4f, 4.5f, 6.3f, 3.3f, 9, 6.1f);
                        path.AddBezier(9, 6.1f, 11.7f, 3.3f, 15.6f, 4.5f, 15.5f, 7.4f);
                        path.AddBezier(15.5f, 7.4f, 15.5f, 9.8f, 13.2f, 11.7f, 9, 14.6f);
                        break;
                    case MenuGlyph.Candy:
                        GraphicsState candy = g.Save();
                        g.TranslateTransform(9, 9);
                        g.RotateTransform(-24);
                        g.DrawEllipse(line, -3.7f, -2.8f, 7.4f, 5.6f);
                        Stroke(g, line, -4, -.8f, -7, -2.5f, -7, 2.5f, -4, .8f);
                        Stroke(g, line, 4, -.8f, 7, -2.5f, 7, 2.5f, 4, .8f);
                        g.Restore(candy);
                        break;
                    case MenuGlyph.Pantry:
                        // Steaming rice/noodle bowl icon
                        g.DrawLine(line, 3.2f, 8.6f, 14.8f, 8.6f);
                        g.DrawArc(line, 3.5f, 4.2f, 11f, 9.6f, 0, 180);
                        g.DrawLine(line, 6.4f, 14.4f, 11.6f, 14.4f);
                        g.DrawBezier(line, 6.5f, 6.4f, 5.8f, 5.1f, 7.2f, 4.4f, 6.5f, 3.2f);
                        g.DrawBezier(line, 9.2f, 6.2f, 8.5f, 4.9f, 9.9f, 4.2f, 9.2f, 2.9f);
                        g.DrawBezier(line, 11.8f, 6.4f, 11.1f, 5.1f, 12.5f, 4.4f, 11.8f, 3.2f);
                        break;
                    case MenuGlyph.PutDown:
                        Stroke(g, line, 3.4f, 11, 3.4f, 14.3f, 14.6f, 14.3f, 14.6f, 11);
                        g.DrawLine(line, 9, 3, 9, 11.5f);
                        Stroke(g, line, 6.5f, 9, 9, 11.5f, 11.5f, 9);
                        break;
                    case MenuGlyph.Focus:
                        g.DrawEllipse(line, 3.5f, 5, 11, 11);
                        g.DrawLine(line, 7.4f, 2.3f, 10.6f, 2.3f);
                        g.DrawLine(line, 9, 2.4f, 9, 4.8f);
                        Stroke(g, line, 9, 7.8f, 9, 10.6f, 11.2f, 11.3f);
                        break;
                    case MenuGlyph.CustomTime:
                        g.DrawArc(line, 3.2f, 3.5f, 11.2f, 11.2f, 100, 260);
                        Stroke(g, line, 8.8f, 6.2f, 8.8f, 9.2f, 11.0f, 10.0f);
                        g.DrawLine(line, 13.4f, 11.5f, 13.4f, 15.9f);
                        g.DrawLine(line, 11.2f, 13.7f, 15.6f, 13.7f);
                        break;
                    case MenuGlyph.Bell:
                        path.AddBezier(4.9f, 7.5f, 4.9f, 2.2f, 13.1f, 2.2f, 13.1f, 7.5f);
                        path.AddBezier(13.1f, 7.5f, 13.1f, 11, 14.8f, 11.7f, 14.8f, 12.6f);
                        path.AddLine(14.8f, 12.6f, 3.2f, 12.6f);
                        path.AddBezier(3.2f, 12.6f, 3.2f, 11.7f, 4.9f, 11, 4.9f, 7.5f);
                        g.DrawArc(line, 7.3f, 13.7f, 3.4f, 2.4f, 15, 150);
                        break;
                    case MenuGlyph.Book:
                        path.AddBezier(2.8f, 4.5f, 5, 3.7f, 7.3f, 3.8f, 9, 5.5f);
                        path.AddBezier(9, 5.5f, 10.7f, 3.8f, 13, 3.7f, 15.2f, 4.5f);
                        path.AddLine(15.2f, 4.5f, 15.2f, 13.3f);
                        path.AddBezier(15.2f, 13.3f, 12.9f, 12.6f, 10.8f, 12.8f, 9, 14.3f);
                        path.AddBezier(9, 14.3f, 7.2f, 12.8f, 5.1f, 12.6f, 2.8f, 13.3f);
                        path.CloseFigure();
                        g.DrawLine(line, 9, 5.8f, 9, 14.3f);
                        break;
                    case MenuGlyph.Controls:
                        g.DrawLine(line, 3, 5, 15, 5);
                        g.DrawLine(line, 3, 9, 15, 9);
                        g.DrawLine(line, 3, 13, 15, 13);
                        using (Pen knob = new Pen(color, 2.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.DrawLine(knob, 7, 4, 7, 6);
                            g.DrawLine(knob, 12, 8, 12, 10);
                            g.DrawLine(knob, 6, 12, 6, 14);
                        }
                        break;
                    case MenuGlyph.Resize:
                        Stroke(g, line, 3.7f, 7.2f, 3.7f, 3.7f, 7.2f, 3.7f);
                        Stroke(g, line, 10.8f, 3.7f, 14.3f, 3.7f, 14.3f, 7.2f);
                        Stroke(g, line, 3.7f, 10.8f, 3.7f, 14.3f, 7.2f, 14.3f);
                        Stroke(g, line, 10.8f, 14.3f, 14.3f, 14.3f, 14.3f, 10.8f);
                        g.DrawRectangle(line, 7, 7, 4, 4);
                        break;
                    case MenuGlyph.Walk:
                        g.DrawEllipse(line, 4.2f, 6.9f, 3.2f, 4.7f);
                        g.DrawEllipse(line, 10.4f, 3.3f, 3.2f, 4.7f);
                        g.DrawLine(line, 5.8f, 13.2f, 6, 15);
                        g.DrawLine(line, 12, 9.7f, 12.2f, 11.2f);
                        break;
                    case MenuGlyph.Dock:
                        Stroke(g, line, 4, 4, 4, 9, 4.7f, 12, 6.5f, 14, 9, 14.7f,
                            11.5f, 14, 13.3f, 12, 14, 9, 14, 4, 11.1f, 4, 11.1f, 9);
                        g.DrawArc(line, 6.9f, 7, 4.2f, 4.8f, 0, 180);
                        Stroke(g, line, 6.9f, 9, 6.9f, 4, 4, 4);
                        break;
                    case MenuGlyph.Pin:
                        Stroke(g, line, 6.2f, 3.4f, 11.8f, 3.4f, 11, 4.3f, 11, 8, 13.1f, 10.1f,
                            13.1f, 11.1f, 4.9f, 11.1f, 4.9f, 10.1f, 7, 8, 7, 4.3f, 6.2f, 3.4f);
                        g.DrawLine(line, 9, 11.1f, 9, 15.7f);
                        break;
                    case MenuGlyph.Home:
                        Stroke(g, line, 2.8f, 8.3f, 9, 3.5f, 15.2f, 8.3f);
                        Stroke(g, line, 4.6f, 7.1f, 4.6f, 14.3f, 13.4f, 14.3f, 13.4f, 7.1f);
                        Stroke(g, line, 7.8f, 14.2f, 7.8f, 10.7f, 10.2f, 10.7f, 10.2f, 14.2f);
                        break;
                    case MenuGlyph.Hide:
                    case MenuGlyph.Show:
                        path.AddBezier(2.8f, 9, 6.6f, 3.7f, 11.4f, 3.7f, 15.2f, 9);
                        path.AddBezier(15.2f, 9, 11.4f, 14.3f, 6.6f, 14.3f, 2.8f, 9);
                        g.DrawEllipse(line, 7.1f, 7.1f, 3.8f, 3.8f);
                        if (icon == MenuGlyph.Hide) g.DrawLine(line, 4.1f, 14.2f, 13.9f, 3.8f);
                        break;
                    case MenuGlyph.Exit:
                        Stroke(g, line, 9.7f, 3.3f, 4.1f, 3.3f, 4.1f, 14.7f, 9.7f, 14.7f);
                        g.DrawLine(line, 7.2f, 9, 14.9f, 9);
                        Stroke(g, line, 12.3f, 6.4f, 14.9f, 9, 12.3f, 11.6f);
                        break;
                    case MenuGlyph.Pause:
                        g.DrawLine(line, 6.6f, 4.7f, 6.6f, 13.3f);
                        g.DrawLine(line, 11.4f, 4.7f, 11.4f, 13.3f);
                        break;
                    case MenuGlyph.Play:
                        Stroke(g, line, 6, 4.5f, 13.5f, 9, 6, 13.5f, 6, 4.5f);
                        break;
                    case MenuGlyph.Stop:
                        g.DrawRectangle(line, 5, 5, 8, 8);
                        break;
                }
                if (path.PointCount > 0) g.DrawPath(line, path);
            }
        }

        private static void Stroke(Graphics g, Pen line, params float[] coordinates)
        {
            PointF[] points = new PointF[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new PointF(coordinates[2 * i], coordinates[2 * i + 1]);
            g.DrawLines(line, points);
        }
    }
}
