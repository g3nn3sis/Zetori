// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using Zetori.Base;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeOutfits
    {
        internal static int Number => CosmeticsController.SelectedOutfit + 1;

        internal static bool CanSwitch => !WardrobeInventory.Busy && Ready(CosmeticsController.instance) && CosmeticsController.CanScrollOutfits();

        internal static bool Switch(bool forward)
        {
            if (!CanSwitch) return false;
            try
            {
                CosmeticsController.instance.PressWardrobeScrollOutfit(forward);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception(e, "Switching wardrobe outfits failed");
                return false;
            }
        }

        private static bool Ready(CosmeticsController controller) =>
            controller != null && controller.currentWornSet?.items != null && controller.tryOnSet?.items != null && VRRig.LocalRig != null && NetworkedPlayerManager.LocalRig != null;
    }
}
