// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Layout;

namespace Zetori.UI.Sections.Controls
{
    internal static class PositionPicker
    {
        private static readonly Action[] Cycle = BuildActions();

        private const string Help = "Move it to the next free corner. Only one overlay can use a corner.";

        internal static void Draw(IControlSurface surface, HudSlot slot)
        {
            surface.Button($"Position: {HudPositions.Name(HudLayout.PositionOf(slot))}", Cycle[(int)slot]);
            surface.Hint(Help);
        }

        private static Action[] BuildActions()
        {
            var actions = new Action[(int)HudSlot.Count];
            for (int i = 0; i < actions.Length; i++)
            {
                var slot = (HudSlot)i;
                actions[i] = () => HudLayout.Cycle(slot);
            }
            return actions;
        }
    }
}
