// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Zetori.Obs
{
    internal static class ObsDataProtection
    {
        private const int UiForbidden = 0x1;

        internal static byte[] Protect(byte[] plain, byte[] entropy) =>
            Transform(plain, entropy, true) ?? throw new Win32Exception(Marshal.GetLastWin32Error());

        internal static byte[]? Unprotect(byte[] protectedData, byte[] entropy) => Transform(protectedData, entropy, false);

        private static byte[]? Transform(byte[] input, byte[] entropy, bool protect)
        {
            GCHandle pinnedInput = GCHandle.Alloc(input, GCHandleType.Pinned);
            GCHandle pinnedEntropy = GCHandle.Alloc(entropy, GCHandleType.Pinned);
            Blob output = default;
            try
            {
                var source = new Blob { Length = input.Length, Data = pinnedInput.AddrOfPinnedObject() };
                var salt = new Blob { Length = entropy.Length, Data = pinnedEntropy.AddrOfPinnedObject() };
                bool done = protect
                    ? CryptProtectData(ref source, IntPtr.Zero, ref salt, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output)
                    : CryptUnprotectData(ref source, IntPtr.Zero, ref salt, IntPtr.Zero, IntPtr.Zero, UiForbidden, out output);
                if (!done) return null;
                var result = new byte[output.Length];
                Marshal.Copy(output.Data, result, 0, output.Length);
                return result;
            }
            finally
            {
                if (output.Data != IntPtr.Zero)
                {
                    for (int offset = 0; offset < output.Length; offset++) Marshal.WriteByte(output.Data, offset, 0);
                    LocalFree(output.Data);
                }
                pinnedInput.Free();
                pinnedEntropy.Free();
            }
        }

        [DllImport("crypt32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptProtectData(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved,
            IntPtr prompt, int flags, out Blob output);

        [DllImport("crypt32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description, ref Blob entropy, IntPtr reserved,
            IntPtr prompt, int flags, out Blob output);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        [StructLayout(LayoutKind.Sequential)]
        private struct Blob
        {
            public int Length;
            public IntPtr Data;
        }
    }
}
