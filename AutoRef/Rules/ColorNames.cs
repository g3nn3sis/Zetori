// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;
using System.Linq;

namespace Zetori.AutoRef.Rules
{
    internal static class ColorNames
    {
        private static readonly KeyValuePair<string, RefColor>[] Palette =
        {
            new KeyValuePair<string, RefColor>("white", new RefColor(1f, 1f, 1f)),
            new KeyValuePair<string, RefColor>("black", new RefColor(0f, 0f, 0f)),
            new KeyValuePair<string, RefColor>("grey", new RefColor(0.5f, 0.5f, 0.5f)),
            new KeyValuePair<string, RefColor>("red", new RefColor(1f, 0f, 0f)),
            new KeyValuePair<string, RefColor>("orange", new RefColor(1f, 0.5f, 0f)),
            new KeyValuePair<string, RefColor>("yellow", new RefColor(1f, 1f, 0f)),
            new KeyValuePair<string, RefColor>("green", new RefColor(0f, 0.8f, 0f)),
            new KeyValuePair<string, RefColor>("cyan", new RefColor(0f, 1f, 1f)),
            new KeyValuePair<string, RefColor>("blue", new RefColor(0f, 0f, 1f)),
            new KeyValuePair<string, RefColor>("purple", new RefColor(0.6f, 0f, 0.8f)),
            new KeyValuePair<string, RefColor>("pink", new RefColor(1f, 0.4f, 0.7f)),
            new KeyValuePair<string, RefColor>("brown", new RefColor(0.5f, 0.25f, 0.1f))
        };

        public static IReadOnlyList<string> All { get; } = Palette.Select(entry => entry.Key).ToArray();

        public static string Of(RefColor color)
        {
            var best = Palette[0];
            var bestDistance = float.MaxValue;
            foreach (var entry in Palette)
            {
                var distance = entry.Value.DistanceTo(color);
                if (distance < bestDistance)
                {
                    best = entry;
                    bestDistance = distance;
                }
            }

            return best.Key;
        }
    }
}
