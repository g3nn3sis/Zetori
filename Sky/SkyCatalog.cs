// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky
{
    internal static class SkyCatalog
    {
        internal const string Morning = "Canopy Dawn";
        internal const string Day = "Banana Noon";
        internal const string Evening = "Ember Sunset";
        internal const string Night = "Midnight Aurora";

        private static readonly SkyEntry[] all =
        {
            new SkyEntry(Morning, "dawn.jpg", SkyMoment.Morning, "A pink and gold sunrise over misty jungle ridges.")
            {
                SunLongitude = 0.5f, SunHeight = 14f, SunColor = new Color(1f, 0.74f, 0.52f), SunLight = 0.9f, SunGlow = 0.5f,
                Haze = new Color(0.86f, 0.66f, 0.58f), HazeAmount = 0.3f
            },
            new SkyEntry(Day, "noon.jpg", SkyMoment.Day, "Deep blue with towering white clouds.")
            {
                SunLongitude = 0.5f, SunHeight = 52f, SunColor = new Color(1f, 0.95f, 0.84f), SunLight = 1f, SunGlow = 0.6f,
                Haze = new Color(0.62f, 0.78f, 0.92f), HazeAmount = 0.28f
            },
            new SkyEntry(Evening, "sunset.jpg", SkyMoment.Evening, "Burning orange clouds under a violet sky.")
            {
                SunLongitude = 0.5f, SunHeight = 10f, SunColor = new Color(1f, 0.55f, 0.26f), SunLight = 1f, SunGlow = 0.7f,
                Haze = new Color(0.78f, 0.42f, 0.3f), HazeAmount = 0.32f
            },
            new SkyEntry(Night, "aurora.jpg", SkyMoment.Night, "Green and violet curtains of light dancing over snowy peaks.")
            {
                SunLongitude = 0.713f, SunHeight = 52f, SunColor = new Color(0.55f, 0.85f, 1f), SunLight = 0.5f, Stars = 1f, Drift = 0.7f, Shimmer = 0.6f,
                Haze = new Color(0.05f, 0.2f, 0.24f), HazeAmount = 0.35f
            }
        };

        internal static IReadOnlyList<SkyEntry> All => all;
    }
}
