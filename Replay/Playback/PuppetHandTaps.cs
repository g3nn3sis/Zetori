// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Replay.Playback
{
    internal sealed class PuppetHandTaps
    {
        private const float MaxCatchUp = 0.5f;

        private readonly IReadOnlyList<HandTap> taps;
        private readonly AudioSource left;
        private readonly AudioSource right;
        private readonly Action<HandTap> pressed;
        private int next;

        internal PuppetHandTaps(IReadOnlyList<HandTap> taps, AudioSource left, AudioSource right, Action<HandTap> pressed)
        {
            this.taps = taps;
            this.left = left;
            this.right = right;
            this.pressed = pressed;
        }

        internal IEnumerable<AudioSource> Sources => new[] { left, right };

        internal void Place(Vector3 leftHand, Vector3 rightHand)
        {
            left.transform.localPosition = leftHand;
            right.transform.localPosition = rightHand;
        }

        internal void Advance(float from, float to, bool plays, bool audible)
        {
            if (!plays || to < from || to - from > MaxCatchUp)
            {
                next = FirstAfter(to);
                return;
            }
            while (next < taps.Count && taps[next].Time <= to)
            {
                HandTap tap = taps[next++];
                if (tap.Time <= from) continue;
                pressed(tap);
                if (audible) Play(tap);
            }
        }

        private void Play(HandTap tap)
        {
            AudioClip? clip = HandTapSounds.Resolve(tap);
            if (clip == null) return;
            AudioSource source = tap.IsLeftHand ? left : right;
            source.volume = tap.Volume;
            source.PlayOneShot(clip);
        }

        private int FirstAfter(float time)
        {
            int low = 0, high = taps.Count;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (taps[mid].Time <= time) low = mid + 1;
                else high = mid;
            }
            return low;
        }
    }
}
