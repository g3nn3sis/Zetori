// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Previews
{
    internal static class LookSubjects
    {
        private static readonly Dictionary<object, (LookSubject Subject, Thumbnail Photo)> known = new Dictionary<object, (LookSubject Subject, Thumbnail Photo)>();

        internal static LookSubject Of(ZfxPreset preset) => Known(preset).Subject;

        internal static LookSubject Of(SkyEntry sky) => Known(sky).Subject;

        internal static LookSubject Of(SkyMoment moment) => Known(moment).Subject;

        internal static Thumbnail PhotoOf(object subject) => Known(subject).Photo;

        private static (LookSubject Subject, Thumbnail Photo) Known(object key)
        {
            if (known.TryGetValue(key, out (LookSubject Subject, Thumbnail Photo) found)) return found;
            LookSubject subject = key switch
            {
                ZfxPreset preset => LookSubject.Of(preset),
                SkyEntry sky => LookSubject.Of(sky),
                SkyMoment moment => LookSubject.Of(moment),
                _ => LookSubject.Here
            };
            found = (subject, LookStudio.Photo(subject));
            known[key] = found;
            return found;
        }
    }
}
