// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Zfx.Shaders;
using Zetori.Zfx.Shaders.Cover;
using Zetori.Zfx.Shaders.Grading;
using Zetori.Zfx.Shaders.Looks;
using Zetori.Zfx.Shaders.Rendering;

namespace Zetori.Previews
{
    internal sealed class LookShoot : IDisposable
    {
        private const int ExposuresPerPhoto = 9;
        private const int NearResolution = 2048;
        private const int FarResolution = 1024;
        private const float EndlessSkyShare = 0.6f;

        private enum Stage
        {
            Preparing,
            NearShadows,
            FarShadows,
            Exposing
        }

        private static readonly ZfxControl[] LensOnly = { ZfxControl.Vignette, ZfxControl.ColorFringe, ZfxControl.MotionBlur, ZfxControl.FocusBlur };

        private readonly StudioCamera camera;
        private readonly StudioSky sky = new StudioSky();
        private readonly StudioLightmaps lightmaps = new StudioLightmaps();
        private readonly GradeTexture grade = new GradeTexture();
        private readonly CoverLayer near = new CoverLayer("Zetori Studio Cover", CoverSpan.Near, 0f, 0f);
        private readonly CoverLayer far = new CoverLayer("Zetori Studio Far Cover", CoverSpan.FarSun, 0f, 0f);
        private readonly CoverSubjects coverSubjects = new CoverSubjects();
        private readonly ZfxLook chosen = new ZfxLook();
        private readonly ZfxLook look = new ZfxLook();
        private readonly ZfxLook graded = new ZfxLook();
        private Stage stage;
        private int exposures;

        internal LookShoot(StudioCamera camera) => this.camera = camera;

        internal LookSubject? Subject { get; private set; }

        internal bool Failed => sky.Failed;

        internal bool Finished => stage == Stage.Exposing && exposures >= ExposuresPerPhoto;

        private static ZfxSettings Settings => CasterConfig.Zfx;

        internal void Begin(LookSubject subject)
        {
            Subject = subject;
            stage = Stage.Preparing;
            exposures = 0;
            camera.Forget();
            lightmaps.Choose(sky.Choose(subject));
            ReadLook(subject);
        }

        internal bool Step()
        {
            if (Subject is not { } subject) return false;
            if (subject.Live) ReadLook(subject);
            grade.Tick(look);
            if (stage == Stage.Preparing)
            {
                if (!grade.Settled || !sky.Ready || !lightmaps.Ready) return false;
                stage = sky.Changes && look.Uses(ZfxControl.WorldShadows) ? Stage.NearShadows : Stage.Exposing;
            }
            return Expose(subject);
        }

        private bool Expose(LookSubject subject)
        {
            try
            {
                sky.Use();
                lightmaps.Use();
                if (!ZfxController.TryDescribe(sky.Lighting, out ZfxEnvironment surroundings)) return false;
                if (stage != Stage.Exposing) return CastShadows(surroundings);
                if (sky.Changes) UseOwnShadows(ref surroundings);
                if (surroundings.SkyDistance <= 0f) surroundings.SkyDistance = camera.FarClip * EndlessSkyShare;
                camera.Configure(look, surroundings, grade.Texture, subject.Preset != null || Settings.Enabled.Value);
                camera.Render();
                exposures++;
                return true;
            }
            finally
            {
                lightmaps.PutBack();
                sky.PutBack();
            }
        }

        private bool CastShadows(in ZfxEnvironment surroundings)
        {
            CoverLayer layer = stage == Stage.NearShadows ? near : far;
            layer.Forget();
            layer.Redraw(camera.Position, surroundings.LightDirection, stage == Stage.NearShadows ? NearResolution : FarResolution, camera.Layers, coverSubjects, 1f);
            stage++;
            return false;
        }

        private void UseOwnShadows(ref ZfxEnvironment surroundings)
        {
            surroundings.SunCover = near.Texture;
            surroundings.SunCoverMatrix = near.WorldToMap;
            surroundings.FarSunCover = far.Texture;
            surroundings.FarSunMatrix = far.WorldToMap;
        }

        private void ReadLook(LookSubject subject)
        {
            if (subject.Preset is { } preset) chosen.CopyFrom(preset.Look);
            else Settings.Read(chosen);
            look.Blend(ZfxLook.Plain, chosen, Settings.Strength.Value);
            foreach (ZfxControl control in LensOnly) look[control] = 0f;
            if (look.Matches(graded)) return;
            graded.CopyFrom(look);
            grade.Invalidate();
        }

        internal void Rest()
        {
            Subject = null;
            lightmaps.Release();
        }

        public void Dispose()
        {
            Rest();
            sky.Dispose();
            near.Dispose();
            far.Dispose();
            grade.Dispose();
        }
    }
}
