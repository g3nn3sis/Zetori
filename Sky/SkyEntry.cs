// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Sky
{
    internal sealed class SkyEntry
    {
        private const float LowestLight = 16f;

        internal SkyEntry(string name, string source, SkyMoment moment, string description)
        {
            Name = name;
            Source = source;
            Moment = moment;
            Description = description;
        }

        internal string Name { get; }

        internal string Source { get; }

        internal SkyMoment Moment { get; }

        internal string Description { get; }

        internal bool Embedded { get; set; } = true;

        internal float SunLongitude { get; set; } = 0.5f;

        internal float SunHeight { get; set; } = 40f;

        internal Color SunColor { get; set; } = Color.white;

        internal float SunLight { get; set; } = 1f;

        internal float SunGlow { get; set; }

        internal float Stars { get; set; }

        internal float Drift { get; set; } = 1f;

        internal float Shimmer { get; set; }

        internal Color Haze { get; set; } = new Color(0.6f, 0.7f, 0.8f);

        internal float HazeAmount { get; set; } = 0.25f;

        internal bool Matches(SkyEntry other) => Name == other.Name && Source == other.Source;

        internal Vector3 SunDirection(float rotation) => Toward(rotation, SunHeight);

        internal Vector3 LightDirection(float rotation) => Toward(rotation, Mathf.Max(SunHeight, LowestLight));

        private Vector3 Toward(float rotation, float degrees)
        {
            float longitude = (SunLongitude - 0.5f - rotation) * 2f * Mathf.PI;
            float height = degrees * Mathf.Deg2Rad;
            float flat = Mathf.Cos(height);
            return new Vector3(Mathf.Sin(longitude) * flat, Mathf.Sin(height), Mathf.Cos(longitude) * flat);
        }
    }
}
