// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Inspection;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGameCosmeticInspector
    {
        private const string Title = "Cosmetic inspector";

        private readonly InGameSurface surface;
        private readonly PlayerAppearance appearance = new PlayerAppearance();
        private readonly Action content;
        private readonly Action cosmetics;
        private readonly Action applyColour;
        private VRRig? player;
        private string colourLabel = string.Empty;
        private string applyLabel = string.Empty;
        private Vector2 scroll;

        internal InGameCosmeticInspector(InGameSurface surface)
        {
            this.surface = surface;
            content = DrawContent;
            cosmetics = DrawCosmetics;
            applyColour = () => PlayerAppearance.Apply(appearance.Colour);
        }

        internal void Draw(VRRig rig)
        {
            if (!surface.Fold(Title)) return;
            player = rig;
            surface.Indented(content);
        }

        private void DrawContent()
        {
            if (appearance.Read(player!))
            {
                colourLabel = $"Code {InGameDetails.ColorCode(appearance.Colour)}   #{appearance.Hex}";
                applyLabel = "Apply #" + appearance.Hex;
                scroll = Vector2.zero;
            }
            surface.Label(colourLabel);
            surface.ColorSwatch(appearance.Colour);
            surface.Button(applyLabel, applyColour, GorillaTagger.Instance != null);
            surface.Hint("Change your gorilla's colour to the one shown. Everyone in the room sees it.");
            scroll = surface.ScrollArea(scroll, Panel.ListHeight, appearance.Cosmetics.Count, cosmetics);
        }

        private void DrawCosmetics()
        {
            for (int i = 0; i < appearance.Cosmetics.Count; i++) surface.Label(appearance.Cosmetics[i]);
        }
    }
}
