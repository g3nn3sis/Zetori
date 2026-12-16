// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.SoundPacks;

namespace Zetori.UI.Panels
{
    internal static class SoundPacksPanel
    {
        private static IPanelSurface? drawing;
        private static int preview;

        internal static void Draw(IPanelSurface panel)
        {
            if (!panel.Fold("Sound Packs")) return;
            drawing = panel;
            try { panel.Indented(DrawSettings); }
            finally { drawing = null; }
        }

        private static void DrawSettings()
        {
            IPanelSurface panel = drawing!;
            int current = SoundPackPlayer.Selection;
            int selected = panel.Choice("Local sound pack", current, SoundPackPlayer.Names);
            panel.Hint(CasterConfig.SoundPack);
            if (selected >= 0 && selected != current)
            {
                CasterConfig.SoundPack.Value = selected == 0 ? string.Empty : SoundPackPlayer.Names[selected];
                preview = 0;
            }
            panel.Label(SoundPackPlayer.Status);
            using (panel.Row())
            {
                panel.Button("Open Folder", OpenFolder);
                panel.Hint("Add a folder per pack under Zetori\\SoundPacks. Try Tap.wav, Tag.ogg or Interface.mp3.");
                panel.Button("Reload Packs", SoundPackPlayer.Reload);
                panel.Hint("Find new packs and reload local files from the selected pack.");
            }
            if (SoundPackPlayer.PreviewNames.Length == 0) return;
            preview = panel.Choice("Effect", Math.Min(preview, SoundPackPlayer.PreviewNames.Length - 1), SoundPackPlayer.PreviewNames);
            panel.Hint("Pick a sound from this pack to preview locally.");
            using (panel.Row())
            {
                panel.Button("Preview", Preview);
                panel.Hint("Play the selected effect only on this PC.");
                panel.Button("Stop Preview", SoundPackPlayer.StopPreview, SoundPackPlayer.Previewing);
                panel.Hint("Stop the local preview.");
            }
        }

        private static void Preview() => SoundPackPlayer.Preview(preview);

        private static void OpenFolder()
        {
            try { Application.OpenURL(new Uri(DataFolders.SoundPacks).AbsoluteUri); }
            catch (Exception e) { Log.Exception(e, "Opening the sound pack folder failed"); }
        }
    }
}
