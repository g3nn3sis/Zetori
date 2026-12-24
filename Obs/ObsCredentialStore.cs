// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Zetori.Shared;

namespace Zetori.Obs
{
    internal sealed class ObsCredentialStore
    {
        private const int MaximumFileBytes = 64 * 1024;

        private static readonly byte[] entropy = Encoding.UTF8.GetBytes("Zetori.Obs.Password");

        private readonly string path;

        internal ObsCredentialStore(string path) => this.path = path;

        internal void Save(string password)
        {
            if (password.Length == 0)
            {
                Clear();
                return;
            }
            byte[] plain = Encoding.UTF8.GetBytes(password);
            try
            {
                byte[] protectedData = ObsDataProtection.Protect(plain, entropy);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
                AtomicFile.Write(path, file => file.Write(protectedData, 0, protectedData.Length));
            }
            finally { Array.Clear(plain, 0, plain.Length); }
        }

        internal bool TryLoad(out string password)
        {
            password = string.Empty;
            byte[] protectedData;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > MaximumFileBytes) return false;
                protectedData = File.ReadAllBytes(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
            byte[]? plain = ObsDataProtection.Unprotect(protectedData, entropy);
            if (plain == null) return false;
            try
            {
                password = Encoding.UTF8.GetString(plain);
                return password.Length > 0;
            }
            finally { Array.Clear(plain, 0, plain.Length); }
        }

        internal void Clear()
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
