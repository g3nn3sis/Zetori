// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Sky;
using Zetori.World;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Previews
{
    internal static class ForestPhotos
    {
        private static readonly SkyMoment[] Moments = (SkyMoment[])Enum.GetValues(typeof(SkyMoment));
        private static readonly ForestPhoto[] times = Array.ConvertAll(Moments, moment => new ForestPhoto(PhotoNames.Of(moment), ForestPhoto.GroundFocus));
        private static readonly ForestPhoto[] liveSkies = Array.ConvertAll(Moments, moment => new ForestPhoto(PhotoNames.OfLiveSky(moment), ForestPhoto.SkyFocus));
        private static readonly Dictionary<ZfxPreset, ForestPhoto> looks = new Dictionary<ZfxPreset, ForestPhoto>();
        private static readonly Dictionary<string, ForestPhoto> skies = new Dictionary<string, ForestPhoto>(StringComparer.Ordinal);
        private static readonly ForestPhoto plain = new ForestPhoto(PhotoNames.PlainForest, ForestPhoto.GroundFocus);

        internal static ForestPhoto Looks { get; } = new ForestPhoto(PhotoNames.Looks, ForestPhoto.GroundFocus);

        internal static ForestPhoto Effects { get; } = new ForestPhoto(PhotoNames.Effects, ForestPhoto.GroundFocus);

        internal static ForestPhoto CurrentLook => !CasterConfig.Zfx.Enabled.Value ? plain : ZfxPresets.Find(CasterConfig.Zfx.Preset.Value) is { } preset ? Of(preset) : Looks;

        internal static ForestPhoto CurrentTime => Of(Now);

        internal static ForestPhoto? CurrentSky
        {
            get
            {
                if (CasterConfig.Sky.Mode.Value != SkyMode.Chosen) return liveSkies[(int)Now];
                return SkyLibrary.Find(CasterConfig.Sky.Name.Value) is { } sky ? Of(sky) : null;
            }
        }

        private static SkyMoment Now => TimeManager.TryReadEnvironment(out int slot, out _) ? SkyMoments.At(slot) : SkyMoment.Day;

        internal static ForestPhoto Of(SkyMoment moment) => times[(int)moment];

        internal static ForestPhoto OfLive(SkyMoment moment) => liveSkies[(int)moment];

        internal static ForestPhoto Of(ZfxPreset preset)
        {
            if (!looks.TryGetValue(preset, out ForestPhoto? photo)) looks[preset] = photo = new ForestPhoto(PhotoNames.Of(preset), ForestPhoto.GroundFocus);
            return photo;
        }

        internal static ForestPhoto? Of(SkyEntry sky)
        {
            if (!sky.Embedded) return null;
            if (!skies.TryGetValue(sky.Source, out ForestPhoto? photo)) skies[sky.Source] = photo = new ForestPhoto(PhotoNames.OfSky(sky.Source), ForestPhoto.SkyFocus);
            return photo;
        }
    }
}
