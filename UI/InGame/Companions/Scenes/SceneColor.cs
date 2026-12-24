// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal readonly struct SceneColor
    {
        internal static readonly SceneColor White = new SceneColor(1f, 1f, 1f);
        internal static readonly SceneColor Black = new SceneColor(0f, 0f, 0f);

        internal readonly float R;
        internal readonly float G;
        internal readonly float B;

        internal SceneColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        internal SceneColor Toward(SceneColor other, float amount)
        {
            float t = amount < 0f ? 0f : amount > 1f ? 1f : amount;
            return new SceneColor(R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t);
        }

        internal SceneColor Times(float amount) => new SceneColor(Limited(R * amount), Limited(G * amount), Limited(B * amount));

        internal SceneColor Lit(SceneColor light) => new SceneColor(Limited(R * light.R), Limited(G * light.G), Limited(B * light.B));

        private static float Limited(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
