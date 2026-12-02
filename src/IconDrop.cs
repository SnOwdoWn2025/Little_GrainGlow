using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SuiGuang
{
    internal static class IconDrop
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ShellFileInfo
        {
            internal IntPtr IconHandle;
            internal int IconIndex;
            internal uint Attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            internal string DisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            internal string TypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref ShellFileInfo info, uint bytes, uint flags);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr reserved, uint model);

        [DllImport("ole32.dll")]
        private static extern void CoUninitialize();

        internal static bool Accepts(DragEventArgs e)
        {
            try
            {
                return (e.AllowedEffect & DragDropEffects.Copy) != 0 && e.Data != null &&
                    e.Data.GetDataPresent(DataFormats.FileDrop, false);
            }
            catch (ExternalException) { return false; }
        }

        internal static string ReadPath(DragEventArgs e)
        {
            if (!Accepts(e)) return null;
            try
            {
                string[] items = e.Data.GetData(DataFormats.FileDrop, false) as string[];
                if (items == null || items.Length != 1 || String.IsNullOrWhiteSpace(items[0])) return null;
                string path = items[0];
                return path.Length >= 3 && Char.IsLetter(path[0]) && path[1] == ':' &&
                    (path[2] == '\\' || path[2] == '/') ? path : null;
            }
            catch (ExternalException) { return null; }
        }

        internal static Bitmap LoadIcon(string path)
        {
            // Only the Explorer icon is read. A network location uses a local generic icon.
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return SystemIcons.Application.ToBitmap();
            int initialized = CoInitializeEx(IntPtr.Zero, 0);
            ShellFileInfo info = new ShellFileInfo();
            try
            {
                const uint getIcon = 0x100;
                if (SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(typeof(ShellFileInfo)), getIcon) != IntPtr.Zero &&
                    info.IconHandle != IntPtr.Zero)
                {
                    using (Icon icon = Icon.FromHandle(info.IconHandle))
                        return icon.ToBitmap();
                }
                return SystemIcons.Application.ToBitmap();
            }
            finally
            {
                if (info.IconHandle != IntPtr.Zero) DestroyIcon(info.IconHandle);
                if (initialized >= 0) CoUninitialize();
            }
        }
    }
}
