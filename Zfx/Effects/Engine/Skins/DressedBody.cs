// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Skins
{
    internal sealed class DressedBody : IDisposable
    {
        private const float SpreadSeconds = 0.7f;
        private const float PatternPerBody = 4.4f;

        private static readonly int Spread = Shader.PropertyToID("_SkinSpread");
        private static readonly int Span = Shader.PropertyToID("_SkinSpan");
        private static readonly int Seed = Shader.PropertyToID("_SkinSeed");
        private static readonly int Tint = Shader.PropertyToID("_EffectTint");
        private static readonly int Glow = Shader.PropertyToID("_EffectGlow");
        private static readonly string[] Keywords = { "SKIN_MOLTEN", "SKIN_MOLTEN", "SKIN_STONE", "SKIN_ICE" };

        private float spread;
        private TaggedSkin skin;

        internal DressedBody(Renderer body, Shader shader)
        {
            Body = body;
            Material = new Material(shader) { name = "Zetori Tagged Skin", hideFlags = HideFlags.HideAndDontSave };
            Material.SetFloat(Span, PatternPerBody);
            Material.SetFloat(Seed, EffectDice.Between(0f, 20f));
        }

        internal Renderer Body { get; }

        internal Material Material { get; }

        internal TaggedSkin Wanted { get; set; }

        internal bool IsBare => spread <= 0f;

        internal bool IsGone => Body == null;

        internal bool IsShownTo(Camera camera) => !IsBare && !IsGone && Body.enabled && !Body.forceRenderingOff && Body.isVisible && (camera.cullingMask & 1 << Body.gameObject.layer) != 0;

        internal void Step(float deltaTime, in EffectTuning tuning)
        {
            if (Wanted != TaggedSkin.None && Wanted != skin) Change(Wanted);
            spread = Mathf.MoveTowards(spread, Wanted != TaggedSkin.None ? 1f : 0f, deltaTime / SpreadSeconds);
            Material.SetFloat(Spread, spread);
            Material.SetFloat(Glow, tuning.Brightness);
            Material.SetColor(Tint, tuning.Color is (float red, float green, float blue) ? new Color(red, green, blue, 1f) : new Color(1f, 1f, 1f, 0f));
        }

        public void Dispose() => UnityEngine.Object.Destroy(Material);

        private void Change(TaggedSkin next)
        {
            Material.DisableKeyword(Keywords[(int)skin]);
            skin = next;
            spread = 0f;
            Material.EnableKeyword(Keywords[(int)skin]);
        }
    }
}
