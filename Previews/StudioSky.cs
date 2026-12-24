// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Sky;
using Zetori.Sky.Live;
using Zetori.Sky.Live.Rendering;
using Zetori.Sky.Rendering;
using Zetori.World;

namespace Zetori.Previews
{
    internal sealed class StudioSky : IDisposable
    {
        private const int CloudSize = 768;
        private const float DegreesPerTurn = 360f;
        private const float DefaultSlot = 5f;
        private const int DefaultSlots = 10;

        private readonly SkySurfaces surfaces = new SkySurfaces();
        private readonly SkyMapBaker baker = new SkyMapBaker();
        private readonly LiveSky live = new LiveSky(CloudSize);
        private SkyTexture? panorama;
        private Texture? map;
        private SkyScene? scene;
        private bool borrowed;

        private static SkySettings Settings => CasterConfig.Sky;

        private static float Rotation => Settings.Rotation.Value / DegreesPerTurn;

        internal bool Changes => scene != null || panorama != null;

        internal bool Failed => panorama is { Failed: true };

        internal bool Ready => panorama == null || panorama.Ready;

        internal SkyLighting? Lighting => scene != null ? live.Lighting : panorama != null && map != null ? PanoramaSky.LightOf(panorama.Entry, map, Rotation, Settings.Brightness.Value) : null;

        internal float? Choose(LookSubject subject)
        {
            scene = null;
            map = null;
            if (panorama != null && (subject.Sky == null || !panorama.Entry.Matches(subject.Sky))) DropPanorama();
            if (subject.Sky is { } entry)
            {
                panorama ??= new SkyTexture(entry);
                return Settings.MatchLight.Value ? TimeManager.SlotOf(entry.Moment) : null;
            }
            if (subject.Moment is { } moment) return ChooseMoment(moment);
            if (subject.Preset is not { } preset || SceneOf(preset) is not { Mode: SkyMode.DayAndNight } wanted) return null;
            scene = wanted;
            live.Restart();
            return Settings.MatchLight.Value && wanted.HoldTime ? SunTurn.SlotAt(TurnOf(wanted), Slots) : null;
        }

        private float ChooseMoment(SkyMoment moment)
        {
            float slot = TimeManager.SlotOf(moment);
            SkyScene now = Settings.Read();
            if (now.Mode != SkyMode.DayAndNight) return slot;
            scene = now.HeldAt(SunTurn.HourOf(SunTurn.At(slot, Slots)));
            live.Restart();
            return slot;
        }

        internal void Use()
        {
            if (!Changes) return;
            borrowed = !SkyController.PaintsSky;
            if (borrowed) surfaces.Borrow();
            Shader.DisableKeyword(SkyUniforms.StereoKeyword);
            if (scene is { } shown)
            {
                live.Paint(shown, Settings.Rotation.Value, TurnOf(shown), SkyController.Night, false, 1f, 0f);
                return;
            }
            Texture picture = panorama!.Texture!;
            SkyScene look = Settings.Read();
            Shader.SetGlobalVector(LiveSkyIds.Blend, Vector4.zero);
            PanoramaSky.Share(panorama.Entry, picture, panorama.Entry, picture, 0f, Rotation, look);
            map ??= baker.BakePanorama(picture, picture, 0f, new Vector4(1f, 1f, 1f, look.Saturation));
        }

        internal void PutBack()
        {
            if (!Changes) return;
            if (borrowed) surfaces.GiveBack();
            borrowed = false;
            SkyController.Repaint();
        }

        private static int Slots => TimeManager.TryReadDay(out _, out int count, out _) ? count : DefaultSlots;

        private static float TurnOf(SkyScene shown)
        {
            if (shown.HoldTime) return SunTurn.AtHour(shown.Hour);
            return TimeManager.TryReadDay(out float slot, out int count, out _) ? SunTurn.At(slot, count) : SunTurn.At(DefaultSlot, DefaultSlots);
        }

        private static SkyScene? SceneOf(Zfx.Shaders.Looks.ZfxPreset preset)
        {
            if (preset.Sky is { } own) return own;
            return Settings.OwnSky.Value.Length > 0 && SkyScene.TryParse(Settings.OwnSky.Value, out SkyScene before) ? before : null;
        }

        private void DropPanorama()
        {
            panorama?.Dispose();
            panorama = null;
        }

        public void Dispose()
        {
            DropPanorama();
            live.Dispose();
            baker.Dispose();
            surfaces.Dispose();
        }
    }
}
