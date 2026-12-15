// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal static class AtomicFile
    {
        internal static void WriteAllText(string path, string text) => Write(path, stream =>
        {
            using var writer = new StreamWriter(stream);
            writer.Write(text);
        });

        internal static void WriteAllLines(string path, IEnumerable<string> lines) => Write(path, stream =>
        {
            using var writer = new StreamWriter(stream);
            foreach (string line in lines) writer.WriteLine(line);
        });

        internal static bool Write(string path, Action<FileStream> write, bool overwrite = true)
        {
            if (!overwrite && File.Exists(path)) return false;
            string temporary = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName() + ".tmp");
            var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (file) write(file);
                if (overwrite && File.Exists(path)) File.Replace(temporary, path, null);
                else
                {
                    try { File.Move(temporary, path); }
                    catch (IOException) when (!overwrite && File.Exists(path)) { return false; }
                }
                return true;
            }
            finally { File.Delete(temporary); }
        }
    }
}
