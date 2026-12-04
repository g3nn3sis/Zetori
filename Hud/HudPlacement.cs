// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.Hud
{
    internal sealed class HudPlacement
    {
        internal string Name { get; }
        internal RectTransform Target { get; }
        internal ConfigEntry<float> Scale { get; }
        internal ConfigEntry<float> OffsetX { get; }
        internal ConfigEntry<float> OffsetY { get; }
        internal Vector2 EmptySize { get; }

        internal HudPlacement(string name, RectTransform target, ConfigEntry<float> scale, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY, Vector2 emptySize)
        {
            Name = name;
            Target = target;
            Scale = scale;
            OffsetX = offsetX;
            OffsetY = offsetY;
            EmptySize = emptySize;
        }

        internal void Reset()
        {
            Scale.Value = (float)Scale.DefaultValue;
            OffsetX.Value = (float)OffsetX.DefaultValue;
            OffsetY.Value = (float)OffsetY.DefaultValue;
        }
    }
}
