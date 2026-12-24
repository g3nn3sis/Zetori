// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Player.Inspection;
using Zetori.Player.Local;
using Zetori.Player.Wardrobe;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class YouView : ICompanionView
    {
        private const string FallbackTitle = "You";
        private const string Earlier = "<";
        private const string Later = ">";
        private const float ArrowWeight = 1f;
        private const float OutfitWeight = 3f;
        private const string OutfitHint = "Wear another of your saved outfits. Each one keeps its own cosmetics and colour.";
        private const string MicrophoneHint = "All Chat keeps your mic open. Push To Talk only opens it while you hold the talk button on your controller.";
        private const string ColorHint = "Your gorilla's colour, in the same 0 to 9 steps as the game's computer. It is sent once you stop changing it.";

        private static readonly Color RedTint = new Color(0.92f, 0.24f, 0.24f);
        private static readonly Color GreenTint = new Color(0.25f, 0.8f, 0.35f);
        private static readonly Color BlueTint = new Color(0.28f, 0.5f, 1f);
        private static readonly string[] RedLabels = Labels("R");
        private static readonly string[] GreenLabels = Labels("G");
        private static readonly string[] BlueLabels = Labels("B");

        private readonly ColorDial dial = new ColorDial(PreviewColor, SendColor);
        private readonly Action previousOutfit;
        private readonly Action nextOutfit;
        private string outfit = string.Empty;
        private int shownOutfit = -1;

        internal YouView()
        {
            previousOutfit = () => SwitchOutfit(false);
            nextOutfit = () => SwitchOutfit(true);
        }

        public float Height => 0.196f;

        internal void Tick(float now) => dial.Tick(now);

        internal void Flush() => dial.Flush();

        public void Draw(InGameSurface surface)
        {
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            if (rig == null) return;
            Color color = rig.playerColor;
            dial.Read(color.r, color.g, color.b);
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(TitleOf(rig), InGameDetails.Legible(color));
            surface.EnterRegion(InGameRegion.Body);
            DrawOutfit(surface);
            LocalPlayerManager.microphoneStatus = surface.Toggle("Mic", LocalPlayerManager.microphoneStatus, "All Chat", "Push To Talk");
            surface.Hint(MicrophoneHint);
            DrawChannel(surface, 0, RedLabels, RedTint);
            DrawChannel(surface, 1, GreenLabels, GreenTint);
            DrawChannel(surface, 2, BlueLabels, BlueTint);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => dial.Flush();

        private static string TitleOf(VRRig rig) =>
            string.IsNullOrEmpty(rig.playerNameVisible) ? FallbackTitle : DisplayFormat.NoParse(rig.playerNameVisible);

        private void DrawOutfit(InGameSurface surface)
        {
            if (shownOutfit != WardrobeOutfits.Number)
            {
                shownOutfit = WardrobeOutfits.Number;
                outfit = $"Outfit {shownOutfit}";
            }
            bool ready = WardrobeOutfits.CanSwitch;
            using (surface.Row())
            {
                surface.Weighted(ArrowWeight);
                surface.Button(Earlier, previousOutfit, ready);
                surface.Hint(OutfitHint);
                surface.Weighted(OutfitWeight);
                surface.Title(outfit, Color.white);
                surface.Weighted(ArrowWeight);
                surface.Button(Later, nextOutfit, ready);
                surface.Hint(OutfitHint);
            }
        }

        private void DrawChannel(InGameSurface surface, int channel, string[] labels, Color tint)
        {
            dial.Turn(channel, surface.Channel(labels[dial[channel]], dial[channel], ColorDial.Steps, tint), Time.unscaledTime);
            surface.Hint(ColorHint);
        }

        private void SwitchOutfit(bool forward)
        {
            dial.Flush();
            WardrobeOutfits.Switch(forward);
        }

        private static void PreviewColor(float red, float green, float blue)
        {
            GorillaTagger? tagger = GorillaTagger.Instance;
            if (tagger != null) tagger.UpdateColor(red, green, blue);
        }

        private static void SendColor(float red, float green, float blue) => PlayerAppearance.Apply(new Color(red, green, blue));

        private static string[] Labels(string channel) => Enumerable.Range(0, ColorDial.Steps + 1).Select(digit => $"{channel}  {digit}").ToArray();
    }
}
