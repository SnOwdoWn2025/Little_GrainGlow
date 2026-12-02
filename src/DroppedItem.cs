using Microsoft.Win32.SafeHandles;
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using FILETIME = System.Runtime.InteropServices.ComTypes.FILETIME;

namespace SuiGuang
{
    internal enum DeletionResult { Deleted, Changed, Failed }

    internal sealed class DroppedItem : IDisposable
    {
        private const uint ReadAttributes = 0x80, DeleteAccess = 0x10000;
        private const uint OpenExisting = 3;
        private const uint OpenReparsePoint = 0x00200000, BackupSemantics = 0x02000000;
        private const int FileDisposition = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct FileRecord
        {
            internal FileAttributes Attributes;
            internal FILETIME Created, Accessed, Modified;
            internal uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;

            internal bool SameItem(FileRecord other)
            {
                const FileAttributes kind = FileAttributes.Directory | FileAttributes.ReparsePoint;
                return Volume == other.Volume && IndexHigh == other.IndexHigh && IndexLow == other.IndexLow &&
                    Created.dwHighDateTime == other.Created.dwHighDateTime && Created.dwLowDateTime == other.Created.dwLowDateTime &&
                    (Attributes & kind) == (other.Attributes & kind);
            }
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(string name, uint access, FileShare share,
            IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileRecord record);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetFileInformationByHandle(SafeFileHandle file, int infoClass, ref byte delete, uint size);

        private readonly string path;
        private readonly SafeFileHandle original;
        private readonly FileRecord identity;
        internal readonly Bitmap Icon;
        internal readonly string Name;

        private DroppedItem(string path, SafeFileHandle original, FileRecord identity, Bitmap icon)
        {
            this.path = path;
            this.original = original;
            this.identity = identity;
            Icon = icon;
            Name = Path.GetFileName(path);
        }

        internal static DroppedItem Load(string droppedPath)
        {
            string full;
            try
            {
                full = Path.GetFullPath(droppedPath).TrimEnd('\\', '/');
                string root = Path.GetPathRoot(full);
                if (String.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal) ||
                    String.Equals(full, root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase) ||
                    full.IndexOf(':', 2) >= 0)
                    return null;
                DriveType drive = new DriveInfo(root).DriveType;
                if (drive != DriveType.Fixed && drive != DriveType.Removable && drive != DriveType.Ram)
                    return null;
            }
            catch (ArgumentException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (NotSupportedException) { return null; }

            SafeFileHandle handle = Open(full, ReadAttributes, FileShare.ReadWrite | FileShare.Delete);
            try
            {
                FileRecord record;
                if (handle.IsInvalid || !GetFileInformationByHandle(handle, out record)) return null;
                Bitmap icon = IconDrop.LoadIcon(full);
                DroppedItem item = new DroppedItem(full, handle, record, icon);
                handle = null;
                return item;
            }
            finally
            {
                if (handle != null) handle.Dispose();
            }
        }

        internal DeletionResult DeletePermanently()
        {
            try
            {
                using (SafeFileHandle target = Open(path, ReadAttributes | DeleteAccess, FileShare.ReadWrite))
                {
                    if (target.IsInvalid)
                    {
                        int error = Marshal.GetLastWin32Error();
                        return error == 2 || error == 3 ? DeletionResult.Changed : DeletionResult.Failed;
                    }

                    FileRecord record;
                    if (!GetFileInformationByHandle(target, out record)) return DeletionResult.Failed;
                    if (!identity.SameItem(record)) return DeletionResult.Changed;
                    return DeleteItem(path, target, record) ? DeletionResult.Deleted : DeletionResult.Failed;
                }
            }
            catch (IOException) { return DeletionResult.Failed; }
            catch (UnauthorizedAccessException) { return DeletionResult.Failed; }
            catch (System.Security.SecurityException) { return DeletionResult.Failed; }
        }

        private static bool DeleteItem(string path, SafeFileHandle target, FileRecord record)
        {
            const FileAttributes directoryKind = FileAttributes.Directory | FileAttributes.ReparsePoint;
            if ((record.Attributes & directoryKind) == FileAttributes.Directory)
            {
                foreach (string entry in Directory.GetFileSystemEntries(path))
                {
                    using (SafeFileHandle child = Open(entry, ReadAttributes | DeleteAccess, FileShare.ReadWrite))
                    {
                        FileRecord info;
                        if (child.IsInvalid || !GetFileInformationByHandle(child, out info) || !DeleteItem(entry, child, info))
                            return false;
                    }
                }
            }

            // Commit the exact file or link opened above. A reparse point is never traversed.
            byte delete = 1;
            return SetFileInformationByHandle(target, FileDisposition, ref delete, 1);
        }

        private static SafeFileHandle Open(string path, uint access, FileShare share)
        {
            return CreateFile(path, access, share, IntPtr.Zero, OpenExisting, OpenReparsePoint | BackupSemantics, IntPtr.Zero);
        }

        public void Dispose()
        {
            Icon.Dispose();
            original.Dispose();
        }
    }
}
