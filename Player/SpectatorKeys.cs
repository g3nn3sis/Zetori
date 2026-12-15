// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;
using Zetori.Base.Config;

namespace Zetori.Player
{
    internal static class SpectatorKeys
    {
        private static readonly Key[] OtherPlayerKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };
        private const int ShiftedPlayerOffset = 10;
        internal const int KeyedOtherPlayers = 19;
        internal const int LocalPlayerKey = -1;

        internal static bool TryRead(out int otherIndex)
        {
            otherIndex = LocalPlayerKey;
            bool flying = Mouse.current is Mouse mouse && mouse.rightButton.isPressed;
            bool shifted = !flying && (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift));
            if (CasterConfig.KeyPressed(Key.Digit0))
            {
                if (shifted) otherIndex = ShiftedPlayerOffset - 1;
                return true;
            }
            for (int i = 0; i < OtherPlayerKeys.Length; i++)
            {
                if (!CasterConfig.KeyPressed(OtherPlayerKeys[i])) continue;
                otherIndex = shifted ? ShiftedPlayerOffset + i : i;
                return true;
            }
            return false;
        }
    }
}
