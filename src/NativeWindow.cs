using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SuiGuang
{
    internal static class Native
    {
        internal const int Layered = 0x00080000;
        internal const int Transparent = 0x00000020;
        internal const int NoActivate = 0x08000000;
        internal const int ToolWindow = 0x00000080;
        internal const int ShowPetMessage = 0x8001;

        [StructLayout(LayoutKind.Sequential)]
        internal struct PointValue
        {
            internal int X, Y;
            internal PointValue(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Dimensions
        {
            internal int Width, Height;
            internal Dimensions(int width, int height) { Width = width; Height = height; }
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct BitmapHeader
        {
            internal uint Size;
            internal int Width, Height;
            internal ushort Planes, Bits;
            internal uint Compression, ImageSize;
            internal int PixelsPerMeterX, PixelsPerMeterY;
            internal uint ColorsUsed, ColorsImportant;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct Blend
        {
            internal byte Operation, Flags, Opacity, AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            internal int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            internal uint Size;
            internal Rect Bounds, Work;
            internal uint Flags;
        }

        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc,
            ref PointValue position, ref Dimensions size, IntPtr sourceDc, ref PointValue origin,
            uint colorKey, ref Blend blend, uint flags);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header,
            uint usage, out IntPtr pixels, IntPtr section, uint offset);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr SelectObject(IntPtr dc, IntPtr entry);

        [DllImport("gdi32.dll")]
        internal static extern bool DeleteObject(IntPtr entry);

        [DllImport("gdi32.dll")]
        internal static extern bool DeleteDC(IntPtr dc);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(PointValue point, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern IntPtr FindWindow(string className, string windowName);

        [DllImport("user32.dll")]
        internal static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);

        internal static bool IsPrimaryButtonHeld()
        {
            // Global button state also works when the nonactivating pet loses mouse capture.
            int primaryButton = System.Windows.Forms.SystemInformation.MouseButtonsSwapped ? 2 : 1;
            return GetAsyncKeyState(primaryButton) < 0;
        }

        internal static Rectangle WorkArea(Point point)
        {
            IntPtr monitor = MonitorFromPoint(new PointValue(point.X, point.Y), 2);
            MonitorInfo info = new MonitorInfo();
            info.Size = (uint)Marshal.SizeOf(typeof(MonitorInfo));
            if (GetMonitorInfo(monitor, ref info))
                return Rectangle.FromLTRB(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
            return System.Windows.Forms.Screen.FromPoint(point).WorkingArea;
        }

        internal static float DpiScale(Point point)
        {
            IntPtr monitor = MonitorFromPoint(new PointValue(point.X, point.Y), 2);
            uint x, y;
            try
            {
                if (GetDpiForMonitor(monitor, 0, out x, out y) == 0 && x > 0)
                    return x / 96f;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return 1f;
        }
    }

    internal sealed class LayeredSurface : IDisposable
    {
        private IntPtr dc, dib, previous;
        internal Bitmap Bitmap { get; private set; }

        internal LayeredSurface(int width, int height)
        {
            try
            {
                dc = Native.CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero) throw new Win32Exception();

                Native.BitmapHeader header = new Native.BitmapHeader();
                header.Size = (uint)Marshal.SizeOf(typeof(Native.BitmapHeader));
                header.Width = width;
                header.Height = -height;
                header.Planes = 1;
                header.Bits = 32;

                IntPtr pixels;
                dib = Native.CreateDIBSection(dc, ref header, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero || pixels == IntPtr.Zero) throw new Win32Exception();
                previous = Native.SelectObject(dc, dib);
                if (previous == IntPtr.Zero || previous == new IntPtr(-1)) throw new Win32Exception();

                // GDI+ draws premultiplied BGRA directly into the top-down DIB.
                Bitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, pixels);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Present(IntPtr window, Point position)
        {
            Native.PointValue target = new Native.PointValue(position.X, position.Y);
            Native.PointValue origin = new Native.PointValue(0, 0);
            Native.Dimensions size = new Native.Dimensions(Bitmap.Width, Bitmap.Height);
            Native.Blend blend = new Native.Blend { Opacity = 255, AlphaFormat = 1 };
            if (!Native.UpdateLayeredWindow(window, IntPtr.Zero, ref target, ref size, dc, ref origin, 0, ref blend, 2))
                throw new Win32Exception();
        }

        public void Dispose()
        {
            if (Bitmap != null) { Bitmap.Dispose(); Bitmap = null; }
            if (previous != IntPtr.Zero && previous != new IntPtr(-1)) Native.SelectObject(dc, previous);
            if (dib != IntPtr.Zero) Native.DeleteObject(dib);
            if (dc != IntPtr.Zero) Native.DeleteDC(dc);
            dc = dib = previous = IntPtr.Zero;
        }
    }
}
