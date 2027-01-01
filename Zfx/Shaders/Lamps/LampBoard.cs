// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Lamps
{
    internal sealed class LampBoard
    {
        private const float Dimmest = 0.01f;

        private readonly float[] scores;

        internal LampBoard(int most)
        {
            scores = new float[most];
            Places = new Vector4[most];
            Colors = new Vector4[most];
        }

        internal Vector4[] Places { get; }

        internal Vector4[] Colors { get; }

        internal int Count { get; private set; }

        internal void Clear() => Count = 0;

        internal void Offer(in Lamp lamp, Vector3 viewer)
        {
            float power = Mathf.Max(lamp.Color.x, Mathf.Max(lamp.Color.y, lamp.Color.z));
            if (power < Dimmest || lamp.Range <= 0f) return;
            float away = Mathf.Max(0f, Vector3.Distance(viewer, lamp.Position) - lamp.Range);
            float score = power * lamp.Range / (1f + away * away);
            int slot = Count < scores.Length ? Count++ : Weakest(score);
            if (slot < 0) return;
            scores[slot] = score;
            Places[slot] = new Vector4(lamp.Position.x, lamp.Position.y, lamp.Position.z, lamp.Range);
            Colors[slot] = new Vector4(lamp.Color.x, lamp.Color.y, lamp.Color.z, lamp.Size);
        }

        internal void Scale(float strength)
        {
            for (int i = 0; i < Count; i++)
            {
                Vector4 color = Colors[i];
                Colors[i] = new Vector4(color.x * strength, color.y * strength, color.z * strength, color.w);
            }
        }

        private int Weakest(float score)
        {
            int weakest = 0;
            for (int i = 1; i < scores.Length; i++)
                if (scores[i] < scores[weakest]) weakest = i;
            return scores[weakest] < score ? weakest : -1;
        }
    }
}
