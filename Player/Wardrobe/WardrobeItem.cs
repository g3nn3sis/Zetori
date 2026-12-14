// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using static GorillaNetworking.CosmeticsController;

namespace Zetori.Player.Wardrobe
{
    internal sealed class WardrobeItem
    {
        private readonly string resource;
        private Sprite? loadedIcon;
        private bool requested;

        internal string Id { get; }
        internal string Name { get; }
        internal string Category { get; }
        internal bool Sided { get; }
        internal Sprite? NativeIcon { get; }

        internal Sprite? Icon
        {
            get
            {
                if (NativeIcon != null) return NativeIcon;
                if (requested || string.IsNullOrEmpty(resource)) return loadedIcon;
                requested = true;
                try { loadedIcon = Resources.Load<Sprite>(resource); }
                catch (Exception e) { Log.ExceptionOnce("wardrobe-resource", e, "Loading a wardrobe icon failed"); }
                return loadedIcon;
            }
        }

        internal bool Equipped { get; private set; }
        internal bool EquippedLeft { get; private set; }
        internal bool EquippedRight { get; private set; }

        internal WardrobeItem(in CosmeticItem item, string name, Sprite? icon)
        {
            Id = item.itemName;
            Name = name;
            NativeIcon = icon;
            resource = item.itemPictureResourceString;
            Sided = item.isHoldable || item.itemCategory == CosmeticCategory.Paw;
            Category = item.itemCategory switch
            {
                CosmeticCategory.Hat => "Hats",
                CosmeticCategory.Hoverboard => "Hoverboards",
                CosmeticCategory.Paw => item.isThrowable ? "Throwables" : "Hands",
                CosmeticCategory.TagEffect => "Tag effects",
                CosmeticCategory.FacialHair => "Facial hair",
                _ => item.itemCategory.ToString()
            };
        }

        internal bool UpdateWorn(CosmeticItem[] worn)
        {
            bool equipped = false;
            bool left = false;
            bool right = false;
            for (int i = 0; i < worn.Length; i++)
            {
                if (worn[i].itemName != Id) continue;
                equipped = true;
                var slot = (CosmeticSlots)i;
                left |= slot == CosmeticSlots.ArmRight || slot == CosmeticSlots.BackLeft || slot == CosmeticSlots.HandLeft;
                right |= slot == CosmeticSlots.ArmLeft || slot == CosmeticSlots.BackRight || slot == CosmeticSlots.HandRight;
            }
            if (Equipped == equipped && EquippedLeft == left && EquippedRight == right) return false;
            Equipped = equipped;
            EquippedLeft = left;
            EquippedRight = right;
            return true;
        }
    }
}
