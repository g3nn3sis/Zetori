// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Sky.Live
{
    internal static class SunTurn
    {
        internal const float Sunrise = 0f;
        internal const float Noon = 0.25f;
        internal const float Sunset = 0.5f;

        private static readonly float[] slots = { 0f, 1f, 3f, 5f, 7f, 8f, 9f };
        private static readonly float[] turns = { -0.2f, 0.004f, 0.12f, 0.25f, 0.445f, 0.487f, 0.535f };
        private static readonly float[] slopes = Slopes();

        private const float SlotsPerDay = 10f;

        internal static float At(float slot, int slotCount)
        {
            float position = Wrap(slot * SlotsPerDay / Math.Max(1, slotCount), SlotsPerDay);
            int first = slots.Length - 1;
            while (first > 0 && slots[first] > position) first--;
            float span = SpanAfter(first);
            float progress = (position - slots[first]) / span;
            float square = progress * progress;
            float cube = square * progress;
            float turn = (2f * cube - 3f * square + 1f) * turns[first]
                + (cube - 2f * square + progress) * span * slopes[first]
                + (3f * square - 2f * cube) * (turns[first] + RiseAfter(first))
                + (cube - square) * span * slopes[(first + 1) % slots.Length];
            return Wrap(turn, 1f);
        }

        internal static float AtHour(float hour) => Wrap((hour - 6f) / 24f, 1f);

        internal static float HourOf(float turn) => Wrap(turn * 24f + 6f, 24f);

        internal static float SlotAt(float turn, int slotCount)
        {
            float low = 0f;
            float high = slotCount;
            float start = At(0f, slotCount);
            float wanted = Wrap(turn - start, 1f);
            for (int i = 0; i < 24; i++)
            {
                float middle = 0.5f * (low + high);
                if (Wrap(At(middle, slotCount) - start, 1f) < wanted) low = middle;
                else high = middle;
            }
            return low;
        }

        internal static float Difference(float from, float to) => Wrap(to - from + 0.5f, 1f) - 0.5f;

        internal static float Wrap(float value, float length) => value - (float)Math.Floor(value / length) * length;

        private static float SpanAfter(int index) => index + 1 < slots.Length ? slots[index + 1] - slots[index] : SlotsPerDay + slots[0] - slots[index];

        private static float RiseAfter(int index) => index + 1 < turns.Length ? turns[index + 1] - turns[index] : 1f + turns[0] - turns[index];

        private static float[] Slopes()
        {
            var result = new float[slots.Length];
            for (int i = 0; i < slots.Length; i++)
            {
                int before = (i + slots.Length - 1) % slots.Length;
                float left = RiseAfter(before) / SpanAfter(before);
                float right = RiseAfter(i) / SpanAfter(i);
                result[i] = 2f * left * right / (left + right);
            }
            return result;
        }
    }
}
