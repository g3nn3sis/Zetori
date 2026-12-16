// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Zetori.Base;
using Zetori.Shared;

namespace Zetori.Player.Inspection
{
    internal sealed class PlayerPalette
    {
        private const int Maximum = 12;
        private readonly string path;
        private List<string> colours = new List<string>();
        private bool readable;

        internal IReadOnlyList<string> Colours => colours;

        internal string Status { get; private set; } = string.Empty;

        internal bool Full => colours.Count >= Maximum;

        internal PlayerPalette(string path)
        {
            this.path = path;
            Load();
        }

        internal bool Contains(string hex)
        {
            foreach (string saved in colours)
                if (string.Equals(saved, hex, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal bool Save(string hex)
        {
            if (!readable && !Load()) return false;
            if (!Valid(hex) || Full || Contains(hex)) return false;
            var updated = new List<string>(colours) { hex.ToUpperInvariant() };
            return Write(updated);
        }

        internal void Remove(string hex)
        {
            if (!readable || !Contains(hex)) return;
            var updated = new List<string>(colours);
            updated.Remove(hex.ToUpperInvariant());
            Write(updated);
        }

        private static bool Valid(string hex) => hex.Length == 6 &&
            int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);

        private bool Load()
        {
            try
            {
                var loaded = new List<string>();
                foreach (string line in File.ReadLines(path))
                {
                    string hex = line.Trim().ToUpperInvariant();
                    if (Valid(hex) && !loaded.Contains(hex)) loaded.Add(hex);
                    if (loaded.Count >= Maximum) break;
                }
                colours = loaded;
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
            {
                colours.Clear();
            }
            catch (Exception error)
            {
                Status = "Could not read saved colours.";
                Log.ExceptionOnce("player-colours-read", error, Status);
                return false;
            }
            Status = string.Empty;
            readable = true;
            return true;
        }

        private bool Write(List<string> updated)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                AtomicFile.WriteAllLines(path, updated);
                colours = updated;
                Status = string.Empty;
                return true;
            }
            catch (Exception error)
            {
                Status = "Could not update saved colours.";
                Log.ExceptionOnce("player-colours-write", error, Status);
                return false;
            }
        }
    }
}
