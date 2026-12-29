// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class LayerSpec
    {
        internal LayerSpec(EffectGroup group, EffectLook look, EffectShape shape, int most)
        {
            Group = group;
            Look = look;
            Shape = shape;
            Most = most;
        }

        internal EffectGroup Group { get; }

        internal EffectLook Look { get; }

        internal EffectShape Shape { get; }

        internal int Most { get; }

        internal float Fall { get; set; }

        internal float Drag { get; set; }

        internal float Turbulence { get; set; }

        internal float StartSize { get; set; } = 1f;

        internal float EndSize { get; set; } = 1f;

        internal float FadeIn { get; set; }

        internal float FadeOut { get; set; } = 1f;

        internal float Spin { get; set; }

        internal float Stretch { get; set; }

        internal float Softness { get; set; } = 0.1f;

        internal float Glow { get; set; } = 1f;

        internal float Strength { get; set; } = 1f;

        internal float Lift { get; set; }

        internal float Pace { get; set; } = 1f;

        internal float Anchor { get; set; }

        internal EffectSheet Sheet { get; set; }
    }
}
