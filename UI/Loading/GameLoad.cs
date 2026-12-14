// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal static class GameLoad
    {
        private static readonly (string Label, Func<bool> Reached)[] stages =
        {
            ("Loading Gorilla Tag", () => GorillaTagger.hasInstance),
            ("Loading cosmetics", () => CosmeticsV2Spawner_Dirty.isPrepared),
            ("Signing in", () => NetworkSystem.Instance != null && NetworkSystem.Instance.netState >= NetSystemState.Idle)
        };

        internal static float Fraction => (float)stages.Count(stage => stage.Reached()) / stages.Length;

        internal static string Status => stages.FirstOrDefault(stage => !stage.Reached()).Label ?? "Ready";
    }
}
