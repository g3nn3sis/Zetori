// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using UnityEngine;
using Zetori.Base;
using Zetori.Player.Inspection;
using Zetori.Replay;
using Zetori.UI.Gradients;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Panels
{
    internal sealed class InspectorPanel
    {
        private const string Inspector = "Cosmetic inspector";
        private const string PointHint = "Line up your right fingertip with a player and press the right trigger.";
        private static readonly ConditionalWeakTable<IPanelSurface, InspectorPanel> inspectors = new ConditionalWeakTable<IPanelSurface, InspectorPanel>();
        private static readonly PlayerPalette Palette = new PlayerPalette(Path.Combine(DataFolders.Root, "PlayerColours.txt"));

        private readonly IPanelSurface panel;
        private readonly InspectorRoster roster = new InspectorRoster();
        private readonly PlayerAppearance appearance = new PlayerAppearance();
        private readonly Action inspect;
        private readonly Action saved;
        private readonly Action cosmetics;
        private readonly Action saveColour;
        private readonly Action applyColour;
        private readonly Action applySaved;
        private readonly Action removeSaved;
        private VRRig? player;
        private string colourLabel = string.Empty;
        private string applyLabel = string.Empty;
        private string savedLabel = string.Empty;
        private string removeLabel = string.Empty;
        private string savedHex = string.Empty;
        private Color savedColour;
        private Vector2 scroll;
        private int selected;

        internal InspectorPanel(IPanelSurface panel)
        {
            this.panel = panel;
            inspect = Inspect;
            saved = Saved;
            cosmetics = DrawCosmetics;
            saveColour = SaveColour;
            applyColour = () => PlayerAppearance.Apply(appearance.Colour);
            applySaved = () => PlayerAppearance.Apply(savedColour);
            removeSaved = () => Palette.Remove(savedHex);
        }

        internal static void Draw(IPanelSurface panel)
        {
            if (ReplaySession.IsReplaying) return;
            InspectorPanel instance = inspectors.GetValue(panel, Create);
            instance.DrawFor(null);
            if (panel.Fold("Saved player colours")) panel.Indented(instance.saved);
        }

        private static InspectorPanel Create(IPanelSurface panel) => new InspectorPanel(panel);

        internal void DrawFor(VRRig? rig)
        {
            if (!panel.Fold(Inspector)) return;
            player = rig;
            try { panel.Indented(inspect); }
            finally { player = null; }
        }

        private void Inspect()
        {
            VRRig? target = player;
            if (target == null)
            {
                bool headset = panel is InGameSurface;
                roster.Refresh(headset);
                if (roster.Names.Count == 0)
                {
                    panel.Label("Join a room to inspect outfits and pick colours.");
                    return;
                }
                if (headset) panel.Label(roster.Missed ? "No player in sight. Aim and try again." : PointHint);
                int choice = panel.Choice("Player", roster.Selected, roster.Names);
                panel.Hint("See a player's colour code, worn cosmetics and which items you own.");
                if (choice != roster.Selected) roster.Select(choice);
                target = roster.Current;
                if (target == null)
                {
                    panel.Label("Player left. Choose another player.");
                    return;
                }
            }
            if (appearance.Read(target))
            {
                colourLabel = Label(appearance.Colour, appearance.Hex);
                applyLabel = "Apply #" + appearance.Hex;
                scroll = Vector2.zero;
            }
            panel.Label(colourLabel);
            panel.ColorSwatch(appearance.Colour);
            bool stored = Palette.Contains(appearance.Hex);
            using (panel.Row())
            {
                panel.Button(stored ? "Saved" : "Save colour", saveColour, !stored && !Palette.Full);
                panel.Hint("Keep this colour in Community under Saved player colours.");
                panel.Button(applyLabel, applyColour, GorillaTagger.Instance != null);
                panel.Hint("Change your gorilla's colour to the one shown. Everyone in the room sees it.");
            }
            if (Palette.Status.Length > 0) panel.Label(Palette.Status);
            else if (!stored && Palette.Full) panel.Label("Remove a saved colour to make space.");
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, appearance.Cosmetics.Count, cosmetics);
        }

        private void DrawCosmetics()
        {
            for (int i = 0; i < appearance.Cosmetics.Count; i++) panel.Label(appearance.Cosmetics[i]);
        }

        private static string Label(Color colour, string hex) => $"Code {InGameDetails.ColorCode(colour)}   #{hex}";

        private void SaveColour()
        {
            if (Palette.Save(appearance.Hex)) selected = Palette.Colours.Count - 1;
        }

        private void Saved()
        {
            if (Palette.Status.Length > 0) panel.Label(Palette.Status);
            if (Palette.Colours.Count == 0)
            {
                panel.Label("Save a colour from the cosmetic inspector.");
                return;
            }
            selected = panel.Choice("Colour", Mathf.Clamp(selected, 0, Palette.Colours.Count - 1), Palette.Colours);
            panel.Hint("Preview a saved colour before applying it.");
            string hex = Palette.Colours[selected];
            if (hex != savedHex)
            {
                if (!PanelGradient.TryParseHex(hex, out savedColour)) return;
                savedLabel = Label(savedColour, hex);
                removeLabel = "Remove #" + hex;
                savedHex = hex;
            }
            panel.Label(savedLabel);
            panel.ColorSwatch(savedColour);
            using (panel.Row())
            {
                panel.Button("Apply saved", applySaved, GorillaTagger.Instance != null);
                panel.Hint("Change your gorilla's colour to this saved colour.");
                panel.Button(removeLabel, removeSaved);
                panel.Hint("Forget this colour on this PC.");
            }
        }
    }
}
