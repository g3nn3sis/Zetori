// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.AutoRef;
using Zetori.Functions;

namespace Zetori.UI
{
    internal static class PanelVisibility
    {
        private static readonly bool[] hidden = OpeningState();

        internal static bool IsShown(PanelId id)
        {
            if (!Offered(id)) return false;
            if (PanelCatalog.IsAutoRefPart(id)) return AutoRefController.Enabled;
            return (int)id >= hidden.Length || !hidden[(int)id];
        }

        internal static bool InMode(PanelId id) => CasterConfig.AdvancedMode.Value || !PanelCatalog.AdvancedOnly(id);

        internal static bool Listed(PanelId id) => Offered(id) && !PanelCatalog.IsAutoRefPart(id);

        internal static bool Closable(PanelId id) => Listed(id) && id != PanelId.Main && id != PanelId.Wardrobe;

        internal static void Show(PanelId id) => SetHidden(id, false);

        internal static void Hide(PanelId id) => SetHidden(id, true);

        private static bool Offered(PanelId id) => FunctionLoader.Shows(id) && InMode(id);

        private static void SetHidden(PanelId id, bool value)
        {
            if (PanelCatalog.IsAutoRefPart(id))
            {
                if (value) AutoRefController.Disable();
                else AutoRefController.Enable();
                return;
            }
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
