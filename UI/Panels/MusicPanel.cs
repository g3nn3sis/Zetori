// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Music;

namespace Zetori.UI.Panels
{
    internal static class MusicPanel
    {
        internal static void Draw(IPanelSurface panel)
        {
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
    }
}
