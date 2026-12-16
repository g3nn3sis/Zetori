// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using UnityEngine;
using Zetori.Base;
using Zetori.Player.Local;
using static GorillaNetworking.CosmeticsController;

namespace Zetori.Player.Inspection
{
    internal sealed class PlayerAppearance
    {
        private const float RefreshInterval = 0.5f;
        private readonly List<string> cosmetics = new List<string>();
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        private VRRig? target;
        private int actorNumber;
        private float nextRefresh;

        internal IReadOnlyList<string> Cosmetics => cosmetics;

        internal Color Colour { get; private set; }

        internal string Hex { get; private set; } = string.Empty;

        internal bool Read(VRRig rig)
        {
            bool changed = target != rig || actorNumber != rig.Creator.ActorNumber;
            if (!changed && Time.unscaledTime < nextRefresh) return false;
            target = rig;
            actorNumber = rig.Creator.ActorNumber;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            try { ReadCosmetics(rig); }
            catch (Exception error)
            {
                cosmetics.Clear();
                cosmetics.Add("Cosmetics unavailable.");
                Log.ExceptionOnce("inspect-cosmetics", error, "Reading worn cosmetics failed");
            }
            Color colour = rig.playerColor;
            colour = new Color(Channel(colour.r), Channel(colour.g), Channel(colour.b));
            if (!changed && Colour == colour) return false;
            Colour = colour;
            Hex = ColorUtility.ToHtmlStringRGB(colour);
            return true;
        }

        private static float Channel(float value) => float.IsNaN(value) ? 0f : Mathf.Clamp01(value);

        internal static void Apply(Color colour)
        {
            if (GorillaTagger.Instance == null) return;
            LocalPlayerManager.Red = colour.r;
            LocalPlayerManager.Green = colour.g;
            LocalPlayerManager.Blue = colour.b;
            LocalPlayerManager.ChangeColor();
        }

        private void ReadCosmetics(VRRig rig)
        {
            cosmetics.Clear();
            seen.Clear();
            CosmeticItem[]? worn = rig.mergedSet?.items ?? rig.cosmeticSet?.items;
            if (worn == null)
            {
                cosmetics.Add("Waiting for cosmetics...");
                return;
            }
            CosmeticsController? controller = CosmeticsController.instance;
            bool loaded = controller != null && controller.v2_isCosmeticPlayFabCatalogDataLoaded;
            foreach (CosmeticItem item in worn)
            {
                string id = item.itemName;
                if (item.isNullItem || string.IsNullOrEmpty(id) || id == "NOTHING" || id == "null" || !seen.Add(id)) continue;
                string name = controller != null ? controller.GetItemDisplayName(item) : item.displayName;
                if (string.IsNullOrWhiteSpace(name)) name = id;
                string ownership = !loaded ? "Checking..." : controller!.IsOwnedByPlayFabID(id) ? "Owned" : "Not owned";
                cosmetics.Add($"{name}   ·   {ownership}");
            }
            if (cosmetics.Count == 0) cosmetics.Add("No visible cosmetics.");
        }
    }
}
