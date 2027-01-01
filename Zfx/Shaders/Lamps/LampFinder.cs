// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Effects.Engine.Glows;

namespace Zetori.Zfx.Shaders.Lamps
{
    internal sealed class LampFinder
    {
        private const int MostLamps = 24;
        private const float SceneInterval = 60f;
        private const float SettleSeconds = 2f;
        private const float FireRange = 9f;
        private const float FireSize = 0.6f;
        private const float SameFire = 1.2f;
        private const float FireHeight = 0.5f;
        private const float LavaRange = 4.5f;
        private const float LavaSize = 0.55f;
        private const float LavaHeight = 0.15f;
        private const float LightStrength = 0.35f;
        private const float LongestRange = 14f;

        private static readonly Vector3 FireColor = new Vector3(3.4f, 1.5f, 0.42f);
        private static readonly Vector3 LavaColor = new Vector3(1.15f, 0.34f, 0.06f);

        private readonly LampBoard board = new LampBoard(MostLamps);
        private readonly GlowScanner glows = new GlowScanner();
        private Campfire[] fires = Array.Empty<Campfire>();
        private Light[] lights = Array.Empty<Light>();
        private float nextScan;

        internal LampBoard Board => board;

        internal void Forget() => nextScan = Time.unscaledTime + SettleSeconds;

        internal void Find(Vector3 viewer, float strength, float colorKept)
        {
            if (glows.Busy) glows.Continue();
            else if (Time.unscaledTime >= nextScan) Scan();
            board.Clear();
            foreach (Campfire fire in fires) OfferFire(fire, viewer);
            foreach (Light light in lights) OfferLight(light, viewer, colorKept);
            OfferPlayers(viewer);
            if (EffectController.Glows is { } effects) OfferEffects(effects, viewer);
            glows.Offer(board, viewer, colorKept);
            board.Scale(strength);
        }

        internal static Vector3 Softened(Vector3 color, float kept)
        {
            (float red, float green, float blue) = LampTint.Soften((color.x, color.y, color.z), kept);
            return new Vector3(red, green, blue);
        }

        private void Scan()
        {
            nextScan = Time.unscaledTime + SceneInterval;
            fires = UnityEngine.Object.FindObjectsByType<Campfire>(FindObjectsSortMode.None);
            lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            glows.Begin();
        }

        private void OfferEffects(EffectGlows effects, Vector3 viewer)
        {
            for (int i = 0; i < effects.Count; i++)
            {
                EffectGlow glow = effects[i];
                board.Offer(new Lamp(glow.Place, glow.Range, glow.Color, glow.Size), viewer);
            }
        }

        private void OfferFire(Campfire fire, Vector3 viewer)
        {
            if (fire == null || !fire.isActiveAndEnabled || !fire.wasActive || fire.baseFire == null || !EffectController.TuningOf(EffectGroup.Fire).Shown) return;
            Vector3 place = fire.baseFire.position;
            if (EffectController.Glows is { } effects && effects.ShinesNear(place, SameFire)) return;
            board.Offer(new Lamp(place + Vector3.up * FireHeight, FireRange, EffectLight.OfFire(FireColor) * Flicker(place), FireSize), viewer);
        }

        private void OfferLight(Light light, Vector3 viewer, float colorKept)
        {
            if (light == null || !light.isActiveAndEnabled || light.type is not (LightType.Point or LightType.Spot) || light.intensity <= 0f || IsBaked(light)) return;
            Color color = light.color.linear * Mathf.Min(light.intensity * LightStrength, 4f);
            board.Offer(new Lamp(light.transform.position, Mathf.Clamp(light.range, 1f, LongestRange), Softened(new Vector3(color.r, color.g, color.b), colorKept), 0.1f), viewer);
        }

        private void OfferPlayers(Vector3 viewer)
        {
            if (ReplaySession.Player is { } replay) OfferRecorded(replay, viewer);
            else OfferLive(viewer);
        }

        private void OfferRecorded(ReplayPlayer replay, Vector3 viewer)
        {
            for (int i = 0; i < replay.Puppets.Count; i++)
            {
                ReplayPuppet puppet = replay.Puppets[i];
                if (puppet.Visible && puppet.Current.Tag == ReplayTagState.Lava) OfferLava(puppet.Body.position, viewer);
            }
        }

        private void OfferLive(Vector3 viewer)
        {
            IReadOnlyList<VRRig> rigs = VRRigCache.ActiveRigs;
            for (int i = 0; i < rigs.Count; i++)
            {
                VRRig rig = rigs[i];
                if (rig != null && rig.isActiveAndEnabled && RigTagState.IsLava(rig)) OfferLava(rig.transform.position, viewer);
            }
        }

        private void OfferLava(Vector3 player, Vector3 viewer) =>
            board.Offer(new Lamp(player + Vector3.up * LavaHeight, LavaRange, EffectLight.OfTaggedPlayer(LavaColor), LavaSize), viewer);

        private static bool IsBaked(Light light) => light.bakingOutput.isBaked && light.bakingOutput.lightmapBakeType == LightmapBakeType.Baked;

        private static float Flicker(Vector3 place) => 0.82f + 0.36f * Mathf.PerlinNoise(Time.time * 3.1f, place.x + place.z);
    }
}
