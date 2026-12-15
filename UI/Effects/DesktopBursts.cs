// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Effects
{
    internal sealed class DesktopBursts : IDisposable
    {
        private const int Capacity = 4;
        private const int Diameter = 64;
        private readonly TouchBurst[] bursts = new TouchBurst[Capacity];
        private readonly Vector2[] positions = new Vector2[Capacity];
        private readonly Color[] colors = new Color[Capacity];
        private int next;
        private Texture2D? ring;

        internal void Start(Vector2 point, Color accent, bool strong)
        {
            positions[next] = point;
            colors[next] = Color.Lerp(accent, Color.white, strong ? 0.42f : 0.24f);
            bursts[next].Start(Time.unscaledTime, strong);
            next = (next + 1) % Capacity;
        }

        internal void Draw(PanelSkin skin)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < Capacity; i++)
            {
                TouchBurst burst = bursts[i];
                if (!burst.Active(now)) continue;
                float energy = burst.Energy(now);
                float radius = burst.Radius(now) * (burst.Strong ? 24f : 17f);
                Vector2 center = positions[i];
                Color color = colors[i];
                ring ??= Textures.CreateRing(Diameter, 3, Diameter / 2);
                Color previous = PanelSkin.Tint(PanelSkin.WithAlpha(color, energy * 0.82f));
                GUI.DrawTexture(Square(center, radius), ring);
                GUI.color = previous;
                for (int j = 0; j < TouchBurst.SparkCount; j++)
                {
                    var direction = new Vector2(TouchBurst.X(j), TouchBurst.Y(j));
                    float distance = radius * ((j & 1) == 0 ? 1.35f : 1.12f);
                    float size = (burst.Strong ? 2.2f : 1.65f) * energy;
                    skin.DrawDisc(Square(center + direction * distance, size), PanelSkin.WithAlpha(color, energy));
                }
            }
        }

        private static Rect Square(Vector2 center, float radius) => new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f);

        public void Dispose()
        {
            if (ring != null) UnityEngine.Object.Destroy(ring);
            ring = null;
        }
    }
}
