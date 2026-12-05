// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal static class PanelVisibility
    {
        private static readonly bool[] hidden = OpeningState();

        internal static bool IsShown(PanelId id) => (int)id >= hidden.Length || !hidden[(int)id];

        internal static void Show(PanelId id) => SetHidden(id, false);

        internal static void Hide(PanelId id) => SetHidden(id, true);

        private static void SetHidden(PanelId id, bool value)
        {
            if ((int)id < hidden.Length) hidden[(int)id] = value;
        }

        private static bool[] OpeningState()
        {
            var opening = new bool[(int)PanelId.Count];
            for (int i = 0; i < opening.Length; i++) opening[i] = PanelCatalog.OpensHidden((PanelId)i);
            return opening;
        }
    }
}
