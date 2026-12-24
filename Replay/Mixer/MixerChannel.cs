// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Mixer
{
    internal sealed class MixerChannel
    {
        internal const float MaximumVolume = 2f;

        private float volume = 1f;

        internal float Volume
        {
            get => volume;
            set => volume = float.IsNaN(value) ? 1f : Math.Max(0f, Math.Min(MaximumVolume, value));
        }

        internal bool Muted { get; set; }

        internal bool Solo { get; set; }

        internal bool IsDefault => Volume == 1f && !Muted && !Solo;

        internal void Reset()
        {
            Volume = 1f;
            Muted = false;
            Solo = false;
        }
    }
}
