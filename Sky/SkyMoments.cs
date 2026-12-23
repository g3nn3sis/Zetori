// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Sky
{
    internal static class SkyMoments
    {
        private const int FirstMorningSlot = 1;
        private const int FirstDaySlot = 3;
        private const int FirstEveningSlot = 7;
        private const int FirstNightSlot = 9;

        internal static SkyMoment At(int timeSlot)
        {
            if (timeSlot < FirstMorningSlot || timeSlot >= FirstNightSlot) return SkyMoment.Night;
            if (timeSlot < FirstDaySlot) return SkyMoment.Morning;
            return timeSlot < FirstEveningSlot ? SkyMoment.Day : SkyMoment.Evening;
        }
    }
}
