// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal sealed class TagAttempt
    {
        public TagAttempt(string taggedKey, string taggerKey, float time, float? distance = null)
        {
            TaggedKey = taggedKey;
            TaggerKey = taggerKey;
            Time = time;
            Distance = distance;
        }

        public string TaggedKey { get; }

        public string TaggerKey { get; }

        public float Time { get; }

        public float? Distance { get; }
    }
}
