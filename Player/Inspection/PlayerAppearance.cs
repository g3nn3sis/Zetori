// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Local;

namespace Zetori.Player.Inspection
{
    internal static class PlayerAppearance
    {
        internal static void Apply(Color colour)
        {
            if (GorillaTagger.Instance == null) return;
            LocalPlayerManager.Red = colour.r;
            LocalPlayerManager.Green = colour.g;
            LocalPlayerManager.Blue = colour.b;
            LocalPlayerManager.ChangeColor();
        }
    }
}
