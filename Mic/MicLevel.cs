// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Mic.Ducking;

namespace Zetori.Mic
{
    internal static class MicLevel
    {
        private const float FrameMemory = 0.06f;

        private static float peak;
        private static float heardAt;

        internal static float Read()
        {
            if (CasterConfig.Ducking.Enabled.Value) return Ducker.Level;
            float heard = MicOutput.TakeInputPeak();
            if (heard > 0f)
            {
                peak = heard;
                heardAt = Time.unscaledTime;
            }
            return Time.unscaledTime - heardAt < FrameMemory ? peak : 0f;
        }
    }
}
