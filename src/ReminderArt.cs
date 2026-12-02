using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace SuiGuang
{
    internal sealed class ReminderArt : IDisposable
    {
        private const int PaperWidth = 336, PaperHeight = 164;
        private static readonly Rectangle HandleArt = Rectangle.FromLTRB(829, 446, 888, 906);
        private readonly ReminderPortrait portrait;
        private readonly ReminderJumpArt jump;
        private readonly ReminderRaster paper;
        private readonly ReminderRaster handle;
        private readonly float paperSize;
        private int[] canvas;

        internal ReminderArt(string text)
        {
            paperSize = 1 + .22f * ChibiMotion.Ease((text.Length - 28) / 84.0);
            try
            {
                using (Bitmap body = LoadArt("illust-reminder-peek.png"))
                using (Bitmap smile = LoadArt("illust-reminder-smile.png"))
                    portrait = new ReminderPortrait(body, smile);
                using (Bitmap idle = LoadArt("illust-idle.png"))
                using (Bitmap poses = LoadArt("illust-reminder-jump.png"))
                    jump = new ReminderJumpArt(idle, poses);
                using (Bitmap sheet = LoadArt("reminder-sign.png"))
                {
                    using (Bitmap stick = sheet.Clone(HandleArt, PixelFormat.Format32bppPArgb))
                        handle = new ReminderRaster(stick);
                    using (Bitmap board = MakePaper(sheet, text))
                        paper = new ReminderRaster(board);
                }
            }
            catch { Dispose(); throw; }
        }

        private static Bitmap LoadArt(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SuiGuang." + name))
            {
                if (stream == null) throw new InvalidDataException("缺少穗光的提醒绘图 " + name);
                using (Bitmap source = new Bitmap(stream))
                    return source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb);
            }
        }

        internal void Draw(Bitmap bitmap, double age, double retreatAt)
        {
            Size screen = bitmap.Size;
            int count = screen.Width * screen.Height;
            if (canvas == null || canvas.Length != count) canvas = new int[count];
            else Array.Clear(canvas, 0, count);
            float width = screen.Width, height = screen.Height;
            Size body = portrait.ArtworkSize;
            float figureScale = Math.Min(width * .94f / body.Width, height * .965f / body.Height);
            float paperScale = Math.Min(width * .291f, height * .477f) * paperSize / PaperWidth;
            float artHeight = body.Height * figureScale;
            float left = (width - body.Width * figureScale) / 2 - width * .059f;
            float entry = ChibiMotion.Ease(age / .72);
            float retreat = ChibiMotion.Ease((age - retreatAt) / ReminderScene.RetreatDuration);
            float reveal = entry * (1 - retreat);
            ReminderPerformance pose = ReminderPerformance.At(age, retreatAt, reveal, retreat);
            portrait.Render(pose);
            float settle = ChibiMotion.Envelope(age - .59, .43, .16, .27);
            float top = height + 5 * figureScale - artHeight + (1 - reveal) * (artHeight + 39 * figureScale)
                - 9 * figureScale * settle;
            float restGrip = left + ReminderPortrait.Grip.X * figureScale;
            float cardLeft = Math.Max(0, Math.Min(restGrip - 66 * paperScale,
                width - (PaperWidth + 52) * paperScale));
            PointF hand = portrait.HandPosition;
            PointF grip = new PointF(left + hand.X * figureScale, top + hand.Y * figureScale);
            portrait.Draw(canvas, screen, left, top, figureScale, false);
            DrawSign(screen, grip, pose.SignAngle + .24f * pose.ArmAngle,
                (cardLeft - restGrip) / paperScale, paperScale);
            portrait.Draw(canvas, screen, left, top, figureScale, true);
            ReminderRaster.Transfer(bitmap, canvas, true);
        }

        internal void DrawSmall(Graphics graphics, ReminderFrame frame, float scale, Rectangle clip)
        {
            jump.Draw(graphics, frame, scale, clip);
        }

        private void DrawSign(Size screen, PointF grip, float angle, float paperLeft, float scale)
        {
            double radians = angle * Math.PI / 180;
            float cosine = (float)Math.Cos(radians), sine = (float)Math.Sin(radians);
            const float handleHeight = 154;
            float handleWidth = handleHeight * handle.Width / handle.Height;
            handle.PaintTurned(canvas, screen, grip, new RectangleF(-handleWidth * .5f, -88, handleWidth, handleHeight),
                scale, cosine, sine);
            paper.PaintTurned(canvas, screen, grip, new RectangleF(paperLeft, -231, PaperWidth, PaperHeight),
                scale, cosine, sine);
        }

        private static Bitmap MakePaper(Bitmap sheet, string note)
        {
            const int pixelsPerUnit = 3;
            Bitmap result = new Bitmap(PaperWidth * pixelsPerUnit, PaperHeight * pixelsPerUnit, PixelFormat.Format32bppPArgb);
            try
            {
                using (Graphics graphics = Graphics.FromImage(result))
                using (Brush letters = new SolidBrush(Color.FromArgb(250, 49, 59, 83)))
                using (StringFormat flow = (StringFormat)StringFormat.GenericTypographic.Clone())
                {
                    graphics.ScaleTransform(pixelsPerUnit, pixelsPerUnit);
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    DrawPaperBase(graphics, sheet);
                    string contents = Regex.Replace(note, @"\s+", " ").Trim();
                    RectangleF panel = new RectangleF(40, 30, PaperWidth - 64, PaperHeight - 45);
                    flow.FormatFlags |= StringFormatFlags.NoWrap;
                    for (int size = 31; size >= 8; size--)
                    {
                        using (Font font = new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
                        {
                            List<string> lines = WrapPaper(graphics, font, flow, contents, panel.Width);
                            float lineHeight = font.GetHeight(graphics);
                            if (lines.Count * lineHeight > panel.Height && size > 8) continue;
                            float y = panel.Top + (panel.Height - lines.Count * lineHeight) / 2;
                            foreach (string line in lines)
                            {
                                float lineWidth = graphics.MeasureString(line, font, PointF.Empty, flow).Width;
                                graphics.DrawString(line, font, letters,
                                    new PointF(panel.Left + (panel.Width - lineWidth) / 2, y), flow);
                                y += lineHeight;
                            }
                            break;
                        }
                    }
                }
                return result;
            }
            catch { result.Dispose(); throw; }
        }

        private static void DrawPaperBase(Graphics graphics, Bitmap sheet)
        {
            const int left = 78, right = 1614, height = 425;
            const int leftJoin = 356, rightJoin = 1340;
            const int topOfBoard = 39;
            float scale = PaperHeight / (float)height;
            float leftCap = (leftJoin - left) * scale, rightCap = (right - rightJoin) * scale;
            float rightAt = PaperWidth - rightCap;
            float boardTop = topOfBoard * scale, boardHeight = PaperHeight - boardTop;

            // Take width from the blank middle and keep the painted ties and curled corners in proportion.
            graphics.DrawImage(sheet, new RectangleF(leftCap - .7f, boardTop, rightAt - leftCap + 1.4f, boardHeight),
                RectangleF.FromLTRB(leftJoin, topOfBoard, rightJoin, height), GraphicsUnit.Pixel);
            graphics.DrawImage(sheet, new RectangleF(0, 0, leftCap, PaperHeight),
                RectangleF.FromLTRB(left, 0, leftJoin, height), GraphicsUnit.Pixel);
            graphics.DrawImage(sheet, new RectangleF(rightAt, boardTop, rightCap, boardHeight),
                RectangleF.FromLTRB(rightJoin, topOfBoard, right, height), GraphicsUnit.Pixel);
        }

        private static List<string> WrapPaper(Graphics graphics, Font font, StringFormat flow, string text, float width)
        {
            List<string> tokens = new List<string>();
            TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text);
            while (enumerator.MoveNext()) tokens.Add(enumerator.GetTextElement());
            if (tokens.Count == 0) return new List<string>();

            // Build greedy wrap first to determine the minimum number of lines needed.
            List<string> greedy = WrapGreedy(graphics, font, flow, tokens, width);
            if (greedy.Count <= 1 || greedy.Count > 4) return greedy;

            // Balance lines for 2-4 line signs so we never leave lonely orphan endings like "哦！".
            float totalWidth = graphics.MeasureString(text, font, PointF.Empty, flow).Width;
            float targetWidth = Math.Min(width, (totalWidth / greedy.Count) * 1.14f);
            List<string> balanced = WrapBalanced(graphics, font, flow, tokens, width, targetWidth, greedy.Count);
            return balanced != null ? balanced : greedy;
        }

        private static List<string> WrapGreedy(Graphics graphics, Font font, StringFormat flow, List<string> tokens, float width)
        {
            List<string> lines = new List<string>();
            string current = String.Empty;
            for (int i = 0; i < tokens.Count; i++)
            {
                string next = tokens[i];
                string joined = current + next;
                if (current.Length > 0 && graphics.MeasureString(joined, font, PointF.Empty, flow).Width > width)
                {
                    if (IsClosingPunctuation(next) && current.Length > 1)
                    {
                        // Pull previous character onto the next line rather than starting a line with punctuation.
                        int prevStart = LastElementStart(current);
                        if (prevStart > 0)
                        {
                            lines.Add(current.Substring(0, prevStart).TrimEnd());
                            current = current.Substring(prevStart) + next;
                            continue;
                        }
                    }
                    int space = current.LastIndexOf(' ');
                    if (space >= current.Length / 2)
                    {
                        lines.Add(current.Substring(0, space));
                        current = current.Substring(space + 1) + next;
                    }
                    else
                    {
                        lines.Add(current.TrimEnd());
                        current = next.TrimStart();
                    }
                }
                else current = joined;
            }
            if (current.Length > 0) lines.Add(current.TrimEnd());
            return lines;
        }

        private static List<string> WrapBalanced(Graphics graphics, Font font, StringFormat flow,
            List<string> tokens, float maxWidth, float targetWidth, int maxLines)
        {
            List<string> lines = new List<string>();
            int index = 0;
            while (index < tokens.Count && lines.Count < maxLines)
            {
                int linesLeft = maxLines - lines.Count;
                if (linesLeft == 1)
                {
                    string rest = JoinTokens(tokens, index, tokens.Count).Trim();
                    if (graphics.MeasureString(rest, font, PointF.Empty, flow).Width <= maxWidth)
                    {
                        lines.Add(rest);
                        return lines;
                    }
                    return null;
                }

                // Scan candidate break points for this line and pick the cleanest balanced break.
                int bestEnd = -1;
                double bestScore = Double.MaxValue;
                string candidate = String.Empty;
                for (int end = index + 1; end <= tokens.Count; end++)
                {
                    candidate += tokens[end - 1];
                    string trimmed = candidate.Trim();
                    float w = graphics.MeasureString(trimmed, font, PointF.Empty, flow).Width;
                    if (w > maxWidth) break;
                    if (end < tokens.Count && IsClosingPunctuation(tokens[end])) continue;

                    double diff = Math.Abs(w - targetWidth);
                    // Prefer breaking naturally right after punctuation or a space.
                    string last = tokens[end - 1];
                    if (IsClosingPunctuation(last) || last == " ") diff *= .35;
                    if (diff < bestScore)
                    {
                        bestScore = diff;
                        bestEnd = end;
                    }
                }
                if (bestEnd <= index) return null;
                lines.Add(JoinTokens(tokens, index, bestEnd).Trim());
                index = bestEnd;
                while (index < tokens.Count && tokens[index] == " ") index++;
            }
            return index >= tokens.Count ? lines : null;
        }

        private static string JoinTokens(List<string> tokens, int start, int end)
        {
            string result = String.Empty;
            for (int i = start; i < end; i++) result += tokens[i];
            return result;
        }

        private static int LastElementStart(string text)
        {
            int[] indices = StringInfo.ParseCombiningCharacters(text);
            return indices.Length > 1 ? indices[indices.Length - 1] : 0;
        }

        private static bool IsClosingPunctuation(string element)
        {
            return element.Length == 1 && "，。！？、；：）】》」』”’.,!?;:)".IndexOf(element[0]) >= 0;
        }

        public void Dispose()
        {
            if (jump != null) jump.Dispose();
        }
    }
}
