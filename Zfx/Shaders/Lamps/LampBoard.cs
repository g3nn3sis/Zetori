// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Lamps
{
    internal sealed class LampBoard
    {
        private const int Most = 24;
        private const float Dimmest = 0.01f;

        private readonly float[] scores = new float[Most];

        internal Vector4[] Places { get; } = new Vector4[Most];

        internal Vector4[] Colors { get; } = new Vector4[Most];

        internal int Count { get; private set; }

        internal void Clear() => Count = 0;

        internal void Offer(in Lamp lamp, Vector3 viewer)
        {
            float power = Mathf.Max(lamp.Color.x, Mathf.Max(lamp.Color.y, lamp.Color.z));
            if (power < Dimmest || lamp.Range <= 0f) return;
            float away = Mathf.Max(0f, Vector3.Distance(viewer, lamp.Position) - lamp.Range);
            float score = power * lamp.Range / (1f + away * away);
            int slot = Count < Most ? Count++ : Weakest(score);
            if (slot < 0) return;
            scores[slot] = score;
            Places[slot] = new Vector4(lamp.Position.x, lamp.Position.y, lamp.Position.z, lamp.Range);
            Colors[slot] = new Vector4(lamp.Color.x, lamp.Color.y, lamp.Color.z, lamp.Size);
        }

        private int Weakest(float score)
        {
            int weakest = 0;
            for (int i = 1; i < Most; i++)
                if (scores[i] < scores[weakest]) weakest = i;
            return scores[weakest] < score ? weakest : -1;
        }
    }
}
