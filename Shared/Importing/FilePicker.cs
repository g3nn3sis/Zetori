// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.InteropServices;

namespace Zetori.Shared.Importing
{
    internal static class FilePicker
    {
        private const int PathCapacity = 4096;
        private const int NoChangeDirectory = 0x00000008;
        private const int PathMustExist = 0x00000800;
        private const int FileMustExist = 0x00001000;
        private const int ExplorerStyle = 0x00080000;
        private const int ApartmentThreaded = 0x2;
        private const string DownloadsFolderName = "Downloads";

        private static readonly Guid DownloadsFolder = new Guid("374DE290-123F-4565-9164-39C4925E467B");

        internal static IntPtr ActiveWindow() => GetActiveWindow();

        internal static string? Pick(IntPtr owner, string title, string description, IReadOnlyList<string> extensions)
        {
            int com = CoInitializeEx(IntPtr.Zero, ApartmentThreaded);
            IntPtr file = Marshal.AllocHGlobal(PathCapacity * sizeof(char));
            try
            {
                Marshal.WriteInt16(file, 0);
                OpenFileName dialog = Describe(owner, file, title, description, extensions);
                if (GetOpenFileName(ref dialog)) return Marshal.PtrToStringUni(file);
                int error = CommDlgExtendedError();
                if (error != 0) throw new InvalidOperationException($"The file picker failed with error 0x{error:X}.");
                return null;
            }
            finally
            {
                Marshal.FreeHGlobal(file);
                if (com >= 0) CoUninitialize();
            }
        }

        private static OpenFileName Describe(IntPtr owner, IntPtr file, string title, string description, IReadOnlyList<string> extensions)
        {
            string pattern = string.Join(";", extensions.Select(extension => "*" + extension));
            return new OpenFileName
            {
                StructSize = Marshal.SizeOf(typeof(OpenFileName)),
                Owner = owner,
                Instance = IntPtr.Zero,
                Filter = $"{description} ({pattern})\0{pattern}\0\0",
                CustomFilter = IntPtr.Zero,
                MaxCustomFilter = 0,
                FilterIndex = 1,
                File = file,
                MaxFile = PathCapacity,
                FileTitle = IntPtr.Zero,
                MaxFileTitle = 0,
                InitialDirectory = DownloadsPath(),
                Title = title,
                Flags = ExplorerStyle | FileMustExist | PathMustExist | NoChangeDirectory,
                FileOffset = 0,
                FileExtension = 0,
                DefaultExtension = extensions[0].TrimStart('.'),
                CustomData = IntPtr.Zero,
                Hook = IntPtr.Zero,
                TemplateName = null,
                ReservedPointer = IntPtr.Zero,
                ReservedNumber = 0,
                FlagsEx = 0
            };
        }

        private static string DownloadsPath()
        {
            IntPtr path = IntPtr.Zero;
            try
            {
                if (SHGetKnownFolderPath(DownloadsFolder, 0, IntPtr.Zero, out path) == 0) return Marshal.PtrToStringUni(path);
            }
            finally
            {
                Marshal.FreeCoTaskMem(path);
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), DownloadsFolderName);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            internal int StructSize;
            internal IntPtr Owner;
            internal IntPtr Instance;
            internal string Filter;
            internal IntPtr CustomFilter;
            internal int MaxCustomFilter;
            internal int FilterIndex;
            internal IntPtr File;
            internal int MaxFile;
            internal IntPtr FileTitle;
            internal int MaxFileTitle;
            internal string InitialDirectory;
            internal string Title;
            internal int Flags;
            internal short FileOffset;
            internal short FileExtension;
            internal string DefaultExtension;
            internal IntPtr CustomData;
            internal IntPtr Hook;
            internal string? TemplateName;
            internal IntPtr ReservedPointer;
            internal int ReservedNumber;
            internal int FlagsEx;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW", SetLastError = true)]
        private static extern bool GetOpenFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll")]
        private static extern int CommDlgExtendedError();

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("shell32.dll")]
        private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid folder, uint flags, IntPtr token, out IntPtr path);

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr reserved, int apartment);

        [DllImport("ole32.dll")]
        private static extern void CoUninitialize();
    }
}
