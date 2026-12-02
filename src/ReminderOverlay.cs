using System;
using System.Drawing;
using System.Windows.Forms;

namespace SuiGuang
{
    internal sealed class ReminderOverlay : Form
    {
        private readonly ReminderScene scene;
        private readonly ReminderArt art;
        private double starts = Double.NaN;
        private double lastPeekFrame = Double.NegativeInfinity;
        private LayeredSurface surface;

        internal readonly ReminderEntry Entry;
        internal bool ShownSign { get; private set; }

        internal ReminderOverlay(ReminderEntry entry, ReminderScene scene)
        {
            Entry = entry;
            this.scene = scene;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            SetStyle(ControlStyles.Opaque, true);
            art = new ReminderArt(entry.Text);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= Native.Layered | Native.NoActivate | Native.ToolWindow | Native.Transparent;
                return parameters;
            }
        }

        protected override void OnPaint(PaintEventArgs e) { }
        protected override void OnPaintBackground(PaintEventArgs e) { }

        internal bool Present(double now)
        {
            if (Double.IsNaN(starts)) starts = now;
            ReminderFrame frame = scene.At(now - starts);
            if (frame.Part == ReminderPart.Finished) return false;
            if (frame.Part == ReminderPart.Offscreen)
            {
                if (Visible) Hide();
                lastPeekFrame = Double.NegativeInfinity;
                return true;
            }
            if (frame.Part == ReminderPart.Peek && Visible && now - lastPeekFrame < .016) return true;
            lastPeekFrame = frame.Part == ReminderPart.Peek ? now : Double.NegativeInfinity;
            if (surface == null || surface.Bitmap.Size != frame.Bounds.Size)
            {
                LayeredSurface next = new LayeredSurface(frame.Bounds.Width, frame.Bounds.Height);
                if (surface != null) surface.Dispose();
                surface = next;
            }
            scene.Draw(surface.Bitmap, frame, art);
            if (!Visible) Bounds = frame.Bounds;
            surface.Present(Handle, frame.Bounds.Location);
            if (!Visible) Show();
            if (now - starts >= scene.SignAt && frame.Part == ReminderPart.Peek) ShownSign = true;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (surface != null) { surface.Dispose(); surface = null; }
                if (art != null) art.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
