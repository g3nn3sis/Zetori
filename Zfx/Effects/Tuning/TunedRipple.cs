// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedRipple : TunedEffect
    {
        private readonly SpriteRenderer sprite;
        private readonly EffectVisibility visibility;
        private readonly RippleFollower follower;
        private readonly EffectScene scene;
        private readonly TunedValue<Color> color = new TunedValue<Color>(SameShade);
        private readonly TunedValue<Vector3> scale = new TunedValue<Vector3>((a, b) => a == b);

        internal TunedRipple(SpriteRenderer sprite, EffectScene scene) : base(sprite, EffectGroup.Water, false)
        {
            this.scene = scene;
            follower = new RippleFollower(sprite);
            this.sprite = sprite;
            visibility = new EffectVisibility(sprite);
        }

        internal override void OnAppeared() => scene.Wake(follower);

        protected override void Adjust(in EffectTuning tuning)
        {
            bool realistic = tuning.Realistic && EffectMaterials.Available;
            if (realistic) scene.Follow(follower);
            else scene.Release(follower);
            visibility.Show(tuning.Shown && !realistic);
            Transform place = sprite.transform;
            Vector3 size = scale.Original(place.localScale) * tuning.Size;
            if (scale.NeedsWrite(place.localScale, size))
            {
                place.localScale = size;
                scale.Keep(place.localScale);
            }
            Color shade = color.Original(sprite.color);
            if (tuning.Recolors) shade = EffectColors.Tint(shade, EffectColors.Of(tuning));
            shade = EffectColors.Brighten(shade, tuning.Brightness);
            shade.a = sprite.color.a;
            if (!color.NeedsWrite(sprite.color, shade)) return;
            sprite.color = shade;
            color.Keep(sprite.color);
        }

        private static bool SameShade(Color a, Color b) => a.r == b.r && a.g == b.g && a.b == b.b;
    }
}
