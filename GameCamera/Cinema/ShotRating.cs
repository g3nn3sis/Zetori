// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Cinema
{
    internal static class ShotRating
    {
        internal const int Columns = 7;
        internal const int Rows = 3;
        internal const float Sky = float.PositiveInfinity;
        private const float Closest = 2.2f;
        private const float MostSky = 0.55f;
        private const float BestSky = 0.22f;
        private const float ShallowView = 3f;
        private const float DeepView = 36f;
        private const float WidestVariety = 8f;
        private const float CloseBy = 7f;
        private const float MostCloseBy = 4f;
        private const float MostCrowding = 0.7f;
        private const float DepthWeight = 0.2f;
        private const float VarietyWeight = 0.15f;
        private const float SkyWeight = 0.15f;
        private const float FloorWeight = 0.15f;
        private const float DetailWeight = 0.35f;
        private const float EdgeRatio = 1.45f;
        private const float RichDetail = 0.5f;
        private const float SteepFloor = 0.5f;

        private static readonly float[] solid = new float[Columns * Rows];

        internal static float Of(IReadOnlyList<float> depths, out float middle)
        {
            middle = 0f;
            int count = 0, near = 0;
            for (int i = 0; i < depths.Count; i++)
            {
                if (float.IsPositiveInfinity(depths[i]))
                {
                    if (i >= Columns * (Rows - 1)) return 0f;
                    continue;
                }
                if (depths[i] < Closest) return 0f;
                if (depths[i] < CloseBy && i < Columns * (Rows - 1)) near++;
                solid[count++] = depths[i];
            }
            float sky = 1f - count / (float)depths.Count;
            if (sky > MostSky) return 0f;
            Array.Sort(solid, 0, count);
            middle = solid[count / 2];
            float depth = Share(middle / ShallowView, DeepView / ShallowView);
            float variety = Share(solid[(int)(count * 0.85f)] / solid[(int)(count * 0.15f)], WidestVariety);
            float air = Math.Max(0f, 1f - Math.Abs(sky - BestSky) / BestSky);
            float crowding = Math.Min(MostCrowding, near / MostCloseBy);
            return (depth * DepthWeight + variety * VarietyWeight + air * SkyWeight + Floor(depths) * FloorWeight + Detail(depths) * DetailWeight) * (1f - crowding);
        }

        private static float Detail(IReadOnlyList<float> depths)
        {
            int edges = 0, pairs = 0;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns - 1; column++)
                {
                    float first = Math.Min(depths[row * Columns + column], DeepView * 2f), second = Math.Min(depths[row * Columns + column + 1], DeepView * 2f);
                    pairs++;
                    if (Math.Max(first, second) > Math.Min(first, second) * EdgeRatio) edges++;
                }
            return Math.Min(1f, edges / (pairs * RichDetail));
        }

        internal static float Loosely(IReadOnlyList<float> depths, out float middle)
        {
            middle = 0f;
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < depths.Count; i++)
            {
                if (float.IsPositiveInfinity(depths[i])) continue;
                sum += Math.Min(depths[i], DeepView);
                count++;
            }
            if (count == 0) return 0f;
            middle = sum / count;
            return Share(middle, DeepView) * Math.Min(1f, count / (depths.Count * (1f - MostSky)));
        }

        private static float Floor(IReadOnlyList<float> depths)
        {
            int receding = 0;
            for (int column = 0; column < Columns; column++)
                if (depths[column + Columns * (Rows - 1)] < depths[column + Columns * (Rows - 2)] * SteepFloor) receding++;
            return receding / (float)Columns;
        }

        private static float Share(float ratio, float most) => Math.Max(0f, Math.Min(1f, (float)(Math.Log(Math.Max(ratio, 1f)) / Math.Log(most))));
    }
}
