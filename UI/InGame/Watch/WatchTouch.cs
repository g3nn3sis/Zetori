// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.InGame.Watch
{
    internal sealed class WatchTouch
    {
        internal const float ColumnStep = 0.045f;
        internal const float FirstRow = -0.010f;
        internal const float LastRow = -0.043f;
        internal const float Width = 0.041f;
        internal const float Height = 0.030f;
        internal const int None = -1;
        private const float Contact = 0.017f;
        private const float Release = 0.032f;
        private bool armed;
        private float readyAt;

        internal static float X(int index) => (index % 3 - 1) * ColumnStep;

        internal static float Y(int index) => index < 3 ? FirstRow : LastRow;

        internal void Reset(float now)
        {
            armed = false;
            readyAt = now + 0.2f;
        }

        internal int Press(float x, float y, float z, float now)
        {
            if (z < -Release && now >= readyAt) armed = true;
            if (!armed || z < -Contact) return None;
            armed = false;
            if (z > Contact) return None;
            for (int i = 0; i < 6; i++)
            {
                if (Math.Abs(x - X(i)) <= Width / 2 && Math.Abs(y - Y(i)) <= Height / 2)
                {
                    readyAt = now + 0.14f;
                    return i;
                }
            }
            return None;
        }
    }
}
