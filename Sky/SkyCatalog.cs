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
                SunLongitude = 0.463f, SunHeight = 2.5f, SunColor = new Color(1f, 0.74f, 0.52f), SunLight = 0.9f, SunGlow = 0.5f,
                Haze = new Color(0.86f, 0.66f, 0.58f), HazeAmount = 0.3f
            },
            new SkyEntry(Day, "noon.jpg", SkyMoment.Day, "Deep blue with towering white clouds.")
            {
                SunLongitude = 0.537f, SunHeight = 40.6f, SunColor = new Color(1f, 0.95f, 0.84f), SunLight = 1f, SunGlow = 0.35f,
                Haze = new Color(0.62f, 0.78f, 0.92f), HazeAmount = 0.28f
            },
            new SkyEntry(Evening, "sunset.jpg", SkyMoment.Evening, "Burning orange clouds under a violet sky.")
            {
                SunLongitude = 0.538f, SunHeight = 2.8f, SunColor = new Color(1f, 0.55f, 0.26f), SunLight = 1f, SunGlow = 0.45f,
                Haze = new Color(0.78f, 0.42f, 0.3f), HazeAmount = 0.32f
            },
            new SkyEntry(Night, "aurora.jpg", SkyMoment.Night, "Green and violet curtains of light dancing over snowy peaks.")
            {
                SunLongitude = 0.7726f, SunHeight = 50.2f, SunColor = new Color(0.55f, 0.85f, 1f), SunLight = 0.5f, Stars = 1f, Drift = 0.7f, Shimmer = 0.6f,
                Haze = new Color(0.05f, 0.2f, 0.24f), HazeAmount = 0.35f
            },
            new SkyEntry("Cloud Kingdom", "kingdom.jpg", SkyMoment.Day, "Golden towers of cloud rising from a pale pink sea.")
            {
                SunLongitude = 0.537f, SunHeight = 54.8f, SunColor = new Color(1f, 0.9f, 0.72f), SunLight = 1f, SunGlow = 0.6f,
                Haze = new Color(0.86f, 0.84f, 0.9f), HazeAmount = 0.25f
            },
            new SkyEntry("Thunderhead", "storm.jpg", SkyMoment.Evening, "Dark storm towers lit from inside by lightning.")
            {
                SunHeight = 60f, SunColor = new Color(0.7f, 0.8f, 1f), SunLight = 0.2f, Drift = 1.8f,
                Haze = new Color(0.3f, 0.32f, 0.36f), HazeAmount = 0.45f
            },
            new SkyEntry("Galaxy Jungle", "galaxy.jpg", SkyMoment.Night, "The Milky Way from one side of the sky to the other.")
            {
                SunLongitude = 0.42f, SunHeight = 65f, SunColor = new Color(0.65f, 0.75f, 1f), SunLight = 0.35f, Stars = 1f, Drift = 0f,
                Haze = new Color(0.03f, 0.05f, 0.1f), HazeAmount = 0.3f
            },
            new SkyEntry("Nebula Drift", "nebula.jpg", SkyMoment.Night, "Glowing clouds of gas in deep space.")
            {
                SunLongitude = 0.62f, SunHeight = 62f, SunColor = new Color(1f, 0.6f, 0.85f), SunLight = 0.45f, Stars = 1f, Drift = 0.5f, Shimmer = 0.15f,
                Haze = new Color(0.14f, 0.06f, 0.2f), HazeAmount = 0.2f
            },
            new SkyEntry("Ringed Giant", "giant.jpg", SkyMoment.Evening, "A vast ringed planet hanging over the trees.")
            {
                SunLongitude = 0.637f, SunHeight = 3f, SunColor = new Color(1f, 0.8f, 0.62f), SunLight = 0.6f, Drift = 0f,
                Haze = new Color(0.34f, 0.26f, 0.36f), HazeAmount = 0.3f
            },
            new SkyEntry("Lava Sky", "lava.jpg", SkyMoment.Evening, "Ash clouds burning red from below.")
            {
                SunLongitude = 0.837f, SunHeight = 4.3f, SunColor = new Color(1f, 0.38f, 0.14f), SunLight = 0.8f, Drift = 1.4f, Shimmer = 0.2f,
                Haze = new Color(0.55f, 0.16f, 0.06f), HazeAmount = 0.4f
            },
            new SkyEntry("Neon Horizon", "neon.jpg", SkyMoment.Night, "A striped retro sun over a violet night.")
            {
                SunLongitude = 0.537f, SunHeight = 8f, SunColor = new Color(1f, 0.36f, 0.72f), SunLight = 0.8f, SunGlow = 0.3f, Stars = 0.7f, Drift = 0.3f,
                Haze = new Color(0.4f, 0.1f, 0.42f), HazeAmount = 0.3f
            },
            new SkyEntry("Cotton Candy", "candy.jpg", SkyMoment.Morning, "Pastel clouds in pink, mint and lavender.")
            {
                SunLongitude = 0.813f, SunHeight = 40.6f, SunColor = new Color(1f, 0.86f, 0.86f), SunLight = 0.9f, SunGlow = 0.4f,
                Haze = new Color(0.92f, 0.76f, 0.86f), HazeAmount = 0.25f
            }
        };

        internal static IReadOnlyList<SkyEntry> All => all;
    }
}
