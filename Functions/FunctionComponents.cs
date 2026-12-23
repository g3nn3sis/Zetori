// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Cheats;
using Zetori.Player.Movement;
using Zetori.UI.Tips;
using Zetori.UI.Toasts.Spatial;

namespace Zetori.Functions
{
    internal static class FunctionComponents
    {
        private static readonly Dictionary<Type, FunctionReach> Reaches = new Dictionary<Type, FunctionReach>
        {
            [typeof(GorillaController)] = FunctionReach.Desktop,
            [typeof(CheatAlerts)] = FunctionReach.Headset,
            [typeof(HeadsetToasts)] = FunctionReach.Headset,
            [typeof(HeadsetTip)] = FunctionReach.Headset
        };

        internal static bool Wanted(Type component) => !Reaches.TryGetValue(component, out FunctionReach reach) || FunctionLoader.Runs(reach);
    }
}
