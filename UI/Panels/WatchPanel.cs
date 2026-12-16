// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Mic.Soundboard;
using Zetori.Music;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class WatchPanel
    {
        private static string[]? lastLibrary;
        private static string[] sounds = Array.Empty<string>();

        internal static void Draw(IPanelSurface panel)
        {
            CasterConfig.WristWatch.Value = panel.Toggle("VR Watch", CasterConfig.WristWatch.Value);
            panel.Hint(CasterConfig.WristWatch);
            if (panel.Fold("Watch style"))
            {
                CasterConfig.WatchRightHand.Value = panel.Toggle("Wrist", CasterConfig.WatchRightHand.Value, "Right", "Left");
                panel.Hint(CasterConfig.WatchRightHand);
                CasterConfig.WatchDigital.Value = panel.Toggle("Face", CasterConfig.WatchDigital.Value, "Digital", "Dial");
                panel.Hint(CasterConfig.WatchDigital);
                CasterConfig.WatchSportCase.Value = panel.Toggle("Case", CasterConfig.WatchSportCase.Value, "Sport", "Classic");
                panel.Hint(CasterConfig.WatchSportCase);
                CasterConfig.WatchLightStrap.Value = panel.Toggle("Strap", CasterConfig.WatchLightStrap.Value, "Light", "Dark");
                panel.Hint(CasterConfig.WatchLightStrap);
                RangeSlider.Draw(panel, "Watch size", CasterConfig.WatchSize, "F2", "x");
            }
            if (panel.Fold("Soundboard favourites")) DrawSounds(panel);
            CasterConfig.MusicEnabled.Value = panel.Toggle("Windows Media", CasterConfig.MusicEnabled.Value);
            panel.Hint(CasterConfig.MusicEnabled);
            if (!CasterConfig.MusicEnabled.Value) return;
            panel.Label(WindowsMusic.Title);
            if (WindowsMusic.Artist.Length > 0) panel.Label(WindowsMusic.Artist);
            MediaState state = WindowsMusic.Current;
            if (state.HasDuration)
            {
                panel.ProgressBar(state.Progress);
                panel.Label(WindowsMusic.Timeline);
            }
            if (WindowsMusic.Notice.Length > 0) panel.Label(WindowsMusic.Notice);
            if (!state.Active) return;
            using (panel.Row())
            {
                panel.Button("Prev", WindowsMusic.Previous, WindowsMusic.Ready && state.Previous);
                panel.Hint("Previous track in the current Windows media app.");
                panel.Button(state.Playing ? "Pause" : "Play", WindowsMusic.Toggle, WindowsMusic.Ready && state.PlayCommand != null);
                panel.Hint("Play or pause the current Windows media session.");
                panel.Button("Next", WindowsMusic.Next, WindowsMusic.Ready && state.Next);
                panel.Hint("Next track in the current Windows media app.");
            }
            int current = WindowsMusic.MixerIndex;
            int selected = panel.Choice("Volume app", current, state.Outputs);
            panel.Hint("Select the app to adjust on your default Windows output if automatic matching fails. Resets when the media app changes.");
            if (current != selected) WindowsMusic.SelectMixer(selected);
            using (panel.Row())
            {
                panel.Button("-", WindowsMusic.Softer, WindowsMusic.Ready && state.Volume > 0);
                panel.Hint("Lower the media app's volume by 5% in the Windows mixer.");
                panel.Label(WindowsMusic.Volume);
                panel.Button("+", WindowsMusic.Louder, WindowsMusic.Ready && state.Volume is >= 0 and < 100);
                panel.Hint("Raise the media app's volume by 5% in the Windows mixer.");
            }
        }

        private static void DrawSounds(IPanelSurface panel)
        {
            string[] library = SoundLibrary.Files;
            if (lastLibrary != library)
            {
                lastLibrary = library;
                sounds = new string[library.Length + 1];
                sounds[0] = "Empty";
                library.CopyTo(sounds, 1);
            }
            if (library.Length == 0) panel.Label("Add files in Soundboard first.");
            SelectSound(panel, "Sound 1", CasterConfig.WatchSound1);
            SelectSound(panel, "Sound 2", CasterConfig.WatchSound2);
            SelectSound(panel, "Sound 3", CasterConfig.WatchSound3);
        }

        private static void SelectSound(IPanelSurface panel, string label, ConfigEntry<string> setting)
        {
            int index = setting.Value.Length == 0 ? 0 : Array.IndexOf(sounds, setting.Value);
            int choice = panel.Choice(label, index, sounds);
            panel.Hint(setting);
            if (choice != index && choice >= 0 && choice < sounds.Length) setting.Value = choice == 0 ? string.Empty : sounds[choice];
        }
    }
}
