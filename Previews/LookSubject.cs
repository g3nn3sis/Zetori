// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Previews
{
    internal sealed class LookSubject
    {
        internal static readonly LookSubject Here = new LookSubject("here");

        private LookSubject(string key) => Key = key;

        internal string Key { get; }

        internal ZfxPreset? Preset { get; private set; }

        internal SkyEntry? Sky { get; private set; }

        internal SkyMoment? Moment { get; private set; }

        internal bool ShowsSky => Sky != null || Moment != null;

        internal bool Live => Preset == null && Sky == null && Moment == null;

        internal static LookSubject Of(ZfxPreset preset) => new LookSubject($"look {preset.Name}") { Preset = preset };

        internal static LookSubject Of(SkyEntry sky) => new LookSubject($"sky {sky.Name}") { Sky = sky };

        internal static LookSubject Of(SkyMoment moment) => new LookSubject($"moment {moment}") { Moment = moment };
    }
}
