// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Base.Community
{
    internal static class LookBackup
    {
        internal static string? PersonalPath()
        {
            string? root = Environment.GetEnvironmentVariable("OneDriveConsumer");
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) return null;
            return Path.Combine(root!, "ZetoriLook.txt");
        }

        internal static LookCode Read(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length > LookCode.MaximumLength) throw new InvalidDataException();
            using var reader = new BinaryReader(file);
            byte[] bytes = reader.ReadBytes(LookCode.MaximumLength + 1);
            return LookCode.Parse(Encoding.ASCII.GetString(bytes)) ?? throw new InvalidDataException();
        }

        internal static bool Write(string path, string text, bool overwrite)
        {
            LookCode code = LookCode.Parse(text) ?? throw new InvalidDataException();
            if (!overwrite && File.Exists(path)) return false;
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(code.Encode());
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (overwrite && File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                return true;
            }
            finally { File.Delete(temporary); }
        }
    }
}
