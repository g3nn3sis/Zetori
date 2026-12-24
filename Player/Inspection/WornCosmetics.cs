// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using UnityEngine;
using Zetori.Base;
using Zetori.Player.Wardrobe;
using static GorillaNetworking.CosmeticsController;

namespace Zetori.Player.Inspection
{
    internal sealed class WornCosmetics
    {
        private const float RefreshInterval = 1f;

        internal readonly struct Worn
        {
            internal readonly string Id;
            internal readonly string Name;
            internal readonly bool Owned;
            internal readonly Thumbnail Picture;

            internal Worn(WardrobeItem item, bool owned)
            {
                Id = item.Id;
                Name = item.Name;
                Owned = owned;
                Picture = (out Texture texture, out Rect uv, out float aspect) => WardrobeThumbnail.TryGet(item, out texture, out uv, out aspect);
            }
        }

        private readonly List<Worn> items = new List<Worn>();
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        private VRRig? target;
        private float nextRefresh;

        internal IReadOnlyList<Worn> Items => items;

        internal void Read(VRRig rig)
        {
            WardrobeModelPreview.Trim();
            if (rig == target && Time.unscaledTime < nextRefresh) return;
            if (rig != target) items.Clear();
            target = rig;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            try { Refresh(rig); }
            catch (Exception e)
            {
                items.Clear();
                Log.ExceptionOnce("worn-cosmetics", e, "Reading worn cosmetics failed");
            }
        }

        private void Refresh(VRRig rig)
        {
            CosmeticItem[]? worn = rig.mergedSet?.items ?? rig.cosmeticSet?.items;
            CosmeticsController controller = CosmeticsController.instance;
            if (worn == null || controller == null) return;
            seen.Clear();
            int count = 0;
            foreach (CosmeticItem item in worn)
            {
                string id = item.itemName;
                if (item.isNullItem || string.IsNullOrEmpty(id) || id == "NOTHING" || id == "null" || !seen.Add(id)) continue;
                if (count < items.Count && items[count].Id == id)
                {
                    count++;
                    continue;
                }
                CosmeticItem known = controller.allCosmeticsDict != null && controller.allCosmeticsDict.TryGetValue(id, out CosmeticItem full) ? full : item;
                Worn shown = Describe(controller, known, id);
                if (count < items.Count) items[count] = shown;
                else items.Add(shown);
                count++;
            }
            items.RemoveRange(count, items.Count - count);
        }

        private static Worn Describe(CosmeticsController controller, in CosmeticItem item, string id)
        {
            string name = controller.GetItemDisplayName(item);
            Sprite? icon = item.itemPicture;
            if (icon == null && controller.TryGetCosmeticInfoV2(id, out var info)) icon = info.icon;
            bool owned = controller.v2_isCosmeticPlayFabCatalogDataLoaded && controller.IsOwnedByPlayFabID(id);
            return new Worn(new WardrobeItem(item, string.IsNullOrWhiteSpace(name) ? id : name, icon), owned);
        }

        internal void Forget()
        {
            if (target is null) return;
            target = null;
            items.Clear();
            WardrobeThumbnail.Clear();
        }
    }
}
