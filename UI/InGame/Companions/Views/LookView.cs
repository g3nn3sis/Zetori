// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Shared.Dynamics;
using Zetori.Sky;
using Zetori.Sky.Live;
using Zetori.UI.InGame.Companions.Scenes;
using Zetori.World;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class LookView : ICompanionView, IDisposable
    {
        private const float SceneHeight = 0.109f;
        private const float BarRate = 9f;
        private const float NameWeight = 1f;
        private const float BarWeight = 2f;
        private const int DescriptionLines = 4;
        private const float DefaultHour = 14.5f;
        private const string CurrentTitle = "Your Look";
        private const string OffTitle = "ZFX Off";
        private const string CurrentTip = "A sketch of the look you have now. Point at a preset to see it here first.";
        private const string OffTip = "The game as it comes. Turn ZFX Shaders on to use a look.";

        private static readonly (string Name, Func<ZfxLook, float> Of)[] Traits =
        {
            ("Sun", look => (look[ZfxControl.SunLight] + look[ZfxControl.LiveRays]) / 3f),
            ("Mist", look => look[ZfxControl.Fog] * 1.4f + look[ZfxControl.DistanceHaze] * 0.6f),
            ("Shine", look => look[ZfxControl.Reflections] * 0.6f + look[ZfxControl.Puddles] * 0.5f),
            ("Color", look => 0.5f + (look[ZfxControl.Saturation] + look[ZfxControl.Vibrance]) * 0.6f)
        };

        private readonly SceneWindow window = new SceneWindow(SceneHeight);
        private readonly ZfxLook current = new ZfxLook();
        private readonly ZfxLook read = new ZfxLook();
        private readonly float[] bars = new float[Traits.Length];
        private LookScene? scene;
        private ZfxPreset? preset;

        private static ZfxSettings Settings => CasterConfig.Zfx;

        public float Height => 0.33f;

        internal void Use(ZfxPreset? shown) => preset = shown;

        public void Draw(InGameSurface surface)
        {
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(preset?.Name ?? (Settings.Enabled.Value ? CurrentTitle : OffTitle), Color.white);
            surface.EnterRegion(InGameRegion.Body);
            window.Reserve(surface);
            surface.Caption(preset?.Description ?? (Settings.Enabled.Value ? CurrentTip : OffTip), DescriptionLines);
            for (int i = 0; i < Traits.Length; i++)
            {
                using (surface.Row())
                {
                    surface.Weighted(NameWeight);
                    surface.Label(Traits[i].Name);
                    surface.Weighted(BarWeight);
                    surface.ProgressBar(bars[i]);
                }
            }
        }

        public void Present(InGameModel model, float deltaTime)
        {
            SceneCanvas canvas = window.Canvas(model);
            ZfxLook look = preset?.Look ?? ReadCurrent();
            for (int i = 0; i < bars.Length; i++) bars[i] = Easing.Approach(bars[i], Mathf.Clamp01(Traits[i].Of(look)), BarRate, deltaTime);
            if (window.Due(deltaTime, out _))
            {
                scene ??= new LookScene(canvas);
                canvas.Begin();
                scene.Draw(look, preset != null ? preset.Sky ?? SkyScene.At(DefaultHour, 1f) : CurrentSky(), true, Time.unscaledTime);
                canvas.End();
            }
            window.Settle();
        }

        public void Conceal()
        {
            preset = null;
            window.Conceal();
        }

        private ZfxLook ReadCurrent()
        {
            Settings.Read(read);
            current.Blend(ZfxLook.Plain, read, Settings.Enabled.Value ? Settings.Strength.Value : 0f);
            return current;
        }

        internal static SkyScene CurrentSky()
        {
            SkySettings sky = CasterConfig.Sky;
            return SkyScene.At(HourNow(sky), sky.Clouds.Value, sky.Moon.Value, sky.Haze.Value, sky.Stars.Value, sky.Galaxy.Value);
        }

        private static float HourNow(SkySettings sky)
        {
            if (sky.Mode.Value == SkyMode.DayAndNight && sky.HoldTime.Value) return sky.Hour.Value;
            return TimeManager.TryReadDay(out float slot, out int slots, out _) ? SunTurn.HourOf(SunTurn.At(slot, slots)) : DefaultHour;
        }

        public void Dispose() => window.Dispose();
    }
}
