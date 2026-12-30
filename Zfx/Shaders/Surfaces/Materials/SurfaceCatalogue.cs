// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class SurfaceCatalogue
    {
        private const float Tolerance = 2f;
        private const int FewestParts = 4;

        private readonly List<SurfaceEntry> entries = new List<SurfaceEntry>();

        internal IReadOnlyList<SurfaceEntry> Entries => entries;

        internal static SurfaceCatalogue Parse(string text)
        {
            var catalogue = new SurfaceCatalogue();
            foreach (string line in text.Split('\n'))
                if (TryRead(line.TrimEnd('\r'), out SurfaceEntry? entry)) catalogue.entries.Add(entry!);
            return catalogue;
        }

        internal SurfaceEntry? Match(SlicePrint print)
        {
            SurfaceEntry? closest = null;
            float least = Tolerance;
            bool ambiguous = false;
            foreach (SurfaceEntry entry in entries)
            {
                float difference = entry.Print.Difference(print);
                if (difference > Tolerance) continue;
                ambiguous |= closest != null && closest.Kind != entry.Kind;
                if (closest != null && difference >= least) continue;
                closest = entry;
                least = difference;
            }
            return ambiguous ? null : closest;
        }

        private static bool TryRead(string line, out SurfaceEntry? entry)
        {
            entry = null;
            string[] parts = line.Split('\t');
            if (parts.Length < FewestParts || !Enum.TryParse(parts[1], out SurfaceKind kind)) return false;
            if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float repeat)) return false;
            try
            {
                byte[]? mask = parts.Length > FewestParts ? Convert.FromBase64String(parts[FewestParts]) : null;
                if (mask != null && mask.Length != SurfaceEntry.MaskSide * SurfaceEntry.MaskSide) return false;
                entry = new SurfaceEntry(parts[0], kind, repeat, SlicePrint.Parse(parts[3]), mask);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
