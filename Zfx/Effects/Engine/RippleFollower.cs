// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class RippleFollower : Follower
    {
        private const float Reach = 40f;
        private const float Life = 1.5f;
        private const float LeastWidth = 0.35f;
        private const float MostWidth = 3f;

        private static readonly Color Foam = new Color(0.9f, 0.96f, 1f);

        private readonly SpriteRenderer sprite;
        private bool played;

        internal RippleFollower(SpriteRenderer sprite) : base(sprite, StandIn.Hidden, EffectGroup.Water) => this.sprite = sprite;

        internal override void OnWake() => played = false;

        internal override void Step(EffectScene scene, float deltaTime)
        {
            if (played) return;
            played = true;
            Transform place = sprite.transform;
            float width = sprite.sprite != null ? sprite.sprite.bounds.size.x * place.lossyScale.x : place.lossyScale.x;
            if (!TryCue(scene, Group, place.position, Vector3.up, Reach, Mathf.Clamp(width, LeastWidth, MostWidth), Foam, out EffectCue cue)) return;
            scene.Layer(LayerId.WaterRings)?.Emit(cue.Place + new Vector3(0f, 0.01f, 0f), Vector3.zero, cue.Scale, Life, cue.Color);
        }
    }
}
