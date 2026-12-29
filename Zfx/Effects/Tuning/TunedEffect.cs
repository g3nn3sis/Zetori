// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal abstract class TunedEffect
    {
        private readonly Component source;
        private bool adjusted;
        private bool asleep;

        protected TunedEffect(Component source, EffectGroup group, bool asleep)
        {
            this.source = source;
            this.asleep = asleep;
            Group = group;
        }

        internal EffectGroup Group { get; set; }

        internal int Version { get; private set; }

        internal bool Alive => source != null;

        internal void Use(in EffectTuning tuning, int version)
        {
            if (!Alive || tuning.IsPlain && !adjusted || IsAsleep()) return;
            Adjust(tuning);
            adjusted = !tuning.IsPlain;
            Version = version;
        }

        internal virtual void OnAppeared()
        {
        }

        protected abstract void Adjust(in EffectTuning tuning);

        private bool IsAsleep()
        {
            if (asleep) asleep = !source.gameObject.activeInHierarchy;
            return asleep;
        }
    }
}
