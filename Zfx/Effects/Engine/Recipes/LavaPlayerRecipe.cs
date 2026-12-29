// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Fire;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class LavaPlayerRecipe : IRecipe, IDisposable
    {
        private const float FlameHeight = 0.86f;
        private const float FlameBase = -0.22f;
        private const float FlameWidth = 0.92f;
        private const float FlameStrength = 0.5f;
        private const float QuickPace = 4f;
        private const float TooClose = 0.7f;
        private const float HazeLife = 1.2f;
        private const float LeanRate = 7f;
        private const float LeanShare = 0.13f;
        private const float MostLean = 0.55f;

        private static readonly Color Lava = new Color(1f, 0.5f, 0.14f);
        private static readonly Color Smoke = new Color(0.2f, 0.17f, 0.16f, 0.3f);
        private static readonly Color Light = new Color(1f, 0.5f, 0.2f);

        private readonly FireLife life = new FireLife(QuickPace);
        private EffectScene? home;
        private FireBody? body;
        private EffectFlow drops;
        private EffectFlow embers;
        private EffectFlow smoke;
        private EffectFlow haze;
        private EffectFlow glow;
        private Vector3 last;
        private Vector3 lean;
        private bool moved;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            Engulf(scene, cue, deltaTime);
            for (int i = haze.Take(1.8f * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedHaze)?.Emit(cue.Place + new Vector3(0f, 0.35f, 0f) * cue.Scale, new Vector3(0f, 0.3f, 0f), 1.05f * cue.Scale, HazeLife, Color.white);
            for (int i = smoke.Take(3f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(cue.Place + new Vector3(0f, 0.45f, 0f) * cue.Scale, new Vector3(0f, 0.4f, 0f), 0.42f * cue.Scale, EffectDice.Between(1.3f, 1.9f), Smoke);
            for (int i = drops.Take(5f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaDrops)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.2f, new Vector2(1f, 1.5f) * EffectDice.Between(0.02f, 0.042f) * cue.Scale, EffectDice.Between(0.7f, 1.1f), Lava);
            for (int i = embers.Take(10f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaEmbers)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, 0.5f, 0f) + EffectDice.Inside() * 0.3f, EffectDice.Between(0.009f, 0.018f) * cue.Scale, EffectDice.Between(0.8f, 2f), Lava);
            if (!scene.CastsLight) return;
            for (int i = glow.Take(7f * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedGlow)?.Emit(cue.Place, Vector3.zero, 3f * cue.Scale, 0.3f, Light * EffectDice.Between(0.6f, 0.75f));
        }

        public void Dispose()
        {
            if (body != null) home?.Remove(body);
            body = null;
            moved = false;
        }

        private void Engulf(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            life.Step(true, deltaTime);
            Follow(cue, deltaTime);
            if (body == null)
            {
                if (FireMaterials.Shared is not { } materials) return;
                home = scene;
                body = scene.AddFire(materials, FlameWidth, false);
            }
            Vector3 viewer = scene.ToLocal(scene.Viewer);
            if (Vector3.Distance(viewer, cue.Place) < TooClose * cue.Scale)
            {
                body.Rest();
                return;
            }
            EffectTuning tuning = scene.TuningOf(EffectGroup.TaggedPlayers);
            Color? tint = tuning.Color is (float red, float green, float blue) ? new Color(red, green, blue) : null;
            var seat = new EffectCue(cue.Place + new Vector3(0f, FlameBase * cue.Scale, 0f), cue.Normal, FlameHeight * cue.Scale, cue.Amount, cue.Color);
            body.Lean = lean;
            body.Show(seat, life, tuning.Brightness * FlameStrength, tuning.Speed, tint, viewer, scene.Detail);
            scene.ReportBody();
        }

        private void Follow(in EffectCue cue, float deltaTime)
        {
            Vector3 step = cue.Place - last;
            last = cue.Place;
            if (!moved || deltaTime <= 0f)
            {
                moved = true;
                return;
            }
            var wanted = Vector3.ClampMagnitude(new Vector3(-step.x, 0f, -step.z) / deltaTime * LeanShare, MostLean);
            lean = Vector3.Lerp(lean, wanted, 1f - Mathf.Exp(-LeanRate * deltaTime));
        }
    }
}
