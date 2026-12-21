// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using UnityEngine;
using Zetori.Base;
using static GorillaNetworking.CosmeticsController;

namespace Zetori.Player.Wardrobe
{
    internal static class WardrobeInventory
    {
        private const float PollInterval = 0.4f;
        private const float RetryInterval = 0.1f;
        private const float LoadTimeout = 5f;
        private const string Waiting = "Waiting for your wardrobe...";
        private static readonly List<WardrobeItem> items = new List<WardrobeItem>();
        private static readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        private static CosmeticsController? owner;
        private static WardrobeItem? pending;
        private static bool pendingLeft;
        private static float deadline;
        private static float nextPoll;

        internal static IReadOnlyList<WardrobeItem> Items => items;
        internal static string Status { get; private set; } = Waiting;
        internal static int Revision { get; private set; }
        internal static bool Busy => pending != null;
        internal static bool CanSwitchOutfit => owner != null && !Busy && CosmeticsController.CanScrollOutfits();
        internal static int OutfitNumber => SelectedOutfit + 1;
        internal static bool CanClear => owner != null && !Busy && AnyEquipped();

        internal static void Refresh()
        {
            float now = Time.unscaledTime;
            if (now < nextPoll) return;
            nextPoll = now + (Busy ? RetryInterval : PollInterval);
            try
            {
                CosmeticsController controller = CosmeticsController.instance;
                if (!Ready(controller))
                {
                    Clear(Waiting);
                    return;
                }
                if (owner != controller)
                {
                    Clear(string.Empty);
                    owner = controller;
                }
                Sync(controller);
                if (pending != null) TryApply(controller, pending, pendingLeft);
            }
            catch (Exception e)
            {
                Clear("Wardrobe unavailable.");
                Log.ExceptionOnce("wardrobe-load", e, "Reading the wardrobe failed");
            }
        }

        internal static void CancelPending()
        {
            nextPoll = 0f;
            pending = null;
            Status = string.Empty;
        }

        internal static void Toggle(WardrobeItem item, bool leftHand)
        {
            if (Busy || owner == null || owner != CosmeticsController.instance) return;
            try
            {
                if (!Ready(owner)) return;
                deadline = Time.unscaledTime + LoadTimeout;
                TryApply(owner, item, leftHand);
            }
            catch (Exception e)
            {
                CancelPending();
                Status = "Could not change this item.";
                Log.Exception(e, "Changing a wardrobe item failed");
            }
        }

        internal static void SwitchOutfit(bool forward)
        {
            if (!CanSwitchOutfit || owner == null || owner != CosmeticsController.instance) return;
            try
            {
                if (!Ready(owner)) return;
                owner.PressWardrobeScrollOutfit(forward);
                Status = string.Empty;
                Sync(owner);
            }
            catch (Exception e)
            {
                Status = "Could not switch outfits.";
                Log.Exception(e, "Switching wardrobe outfits failed");
            }
        }

        internal static void ClearOutfit()
        {
            if (!CanClear || owner == null || owner != CosmeticsController.instance) return;
            try
            {
                if (!Ready(owner)) return;
                owner.currentWornSet.ClearSet(owner.nullItem);
                owner.tryOnSet.ClearSet(owner.nullItem);
                owner.SaveCurrentItemPreferences();
                owner.UpdateShoppingCart();
                owner.UpdateWornCosmetics(true);
                owner.UpdateWardrobeModelsAndButtons();
                owner.OnCosmeticsUpdated?.Invoke();
                Status = string.Empty;
                Sync(owner);
            }
            catch (Exception e)
            {
                Status = "Could not remove your cosmetics.";
                Log.Exception(e, "Removing all wardrobe cosmetics failed");
            }
        }

        private static bool AnyEquipped()
        {
            foreach (WardrobeItem item in items)
                if (item.Equipped) return true;
            return false;
        }

        private static bool Ready(CosmeticsController controller) =>
            controller != null && controller.allCosmeticsDict is { Count: > 0 } && controller.unlockedCosmetics != null &&
            controller.currentWornSet?.items != null && controller.tryOnSet?.items != null &&
            VRRig.LocalRig != null && VRRig.LocalRig.cosmeticsObjectRegistry != null && NetworkedPlayerManager.LocalRig != null;

        private static void Clear(string message)
        {
            if (items.Count > 0 || Status != message) Revision++;
            items.Clear();
            seen.Clear();
            owner = null;
            pending = null;
            Status = message;
        }

        private static bool Wearable(in CosmeticItem item) =>
            !item.isNullItem && !string.IsNullOrEmpty(item.itemName) && item.itemName != "NOTHING" &&
            item.itemCategory is >= CosmeticCategory.Hat and <= CosmeticCategory.Hoverboard;

        private static void Sync(CosmeticsController controller)
        {
            int count = 0;
            bool changed = false;
            seen.Clear();
            foreach (CosmeticItem owned in controller.unlockedCosmetics)
            {
                if (!Wearable(owned) || !seen.Add(owned.itemName)) continue;
                if (!controller.allCosmeticsDict.TryGetValue(owned.itemName, out CosmeticItem cosmetic) || !Wearable(cosmetic)) continue;
                string name = controller.GetItemDisplayName(cosmetic);
                if (string.IsNullOrWhiteSpace(name)) name = owned.itemName;
                Sprite? icon = cosmetic.itemPicture != null ? cosmetic.itemPicture : owned.itemPicture;
                if (icon == null && controller.TryGetCosmeticInfoV2(owned.itemName, out var info)) icon = info.icon;
                if (count == items.Count || items[count].Id != owned.itemName || items[count].Name != name || items[count].NativeIcon != icon)
                {
                    var replacement = new WardrobeItem(cosmetic, name, icon);
                    if (count == items.Count) items.Add(replacement);
                    else items[count] = replacement;
                    changed = true;
                }
                changed |= items[count++].UpdateWorn(controller.currentWornSet.items);
            }
            if (count < items.Count)
            {
                items.RemoveRange(count, items.Count - count);
                changed = true;
            }
            if (changed) Revision++;
        }

        private static void TryApply(CosmeticsController controller, WardrobeItem item, bool leftHand)
        {
            if (!items.Exists(owned => owned.Id == item.Id) || !controller.IsOwnedByPlayFabID(item.Id) ||
                !controller.allCosmeticsDict.TryGetValue(item.Id, out CosmeticItem cosmetic) || !Wearable(cosmetic))
            {
                CancelPending();
                Status = "This item is no longer available.";
                return;
            }
            if (Time.unscaledTime >= deadline)
            {
                CancelPending();
                Status = "Item still loading. Try again.";
                return;
            }
            if (!controller.IsReadyForLocalTryOn(item.Id))
            {
                pending = item;
                pendingLeft = leftHand;
                Status = "Loading item...";
                nextPoll = Time.unscaledTime + RetryInterval;
                return;
            }
            CancelPending();
            controller.PressWardrobeItemButton(cosmetic, leftHand, false);
            Sync(controller);
        }
    }
}
