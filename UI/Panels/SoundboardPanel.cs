// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class SoundboardPanel
    {
        private const string AddHint = "Pick a WAV, MP3 or OGG file, from Downloads by default, and copy it into the Zetori Soundboard folder.";
        private const string PlayHint = "Play this sound to the room through your mic.";
        private const string DeleteHint = "Delete this sound from the Soundboard folder.";
        private const string StopHint = "Stop the sound.";
        private const string NoSounds = "No sounds yet. Add one, or put WAV, MP3 or OGG files in Zetori\\Soundboard.";

        private Vector2 scroll;

        internal void Draw(IPanelSurface panel)
        {
            string status = SoundboardPlayer.Status;
            string notice = MicOutput.Notice;
            if (ImportControls.Draw(panel, SoundLibrary.Importer, "Add Sound", AddHint)) SoundLibrary.Refresh();
            DrawSounds(panel);
            panel.Button("Stop", SoundboardPlayer.Stop, SoundboardPlayer.IsBusy);
            panel.Hint(StopHint);
            CasterConfig.SoundboardLoop.Value = panel.Toggle("Loop", CasterConfig.SoundboardLoop.Value);
            panel.Hint(CasterConfig.SoundboardLoop);
            if (status.Length > 0) panel.Label(status);
            if (notice.Length > 0) panel.Label(notice);
            RangeSlider.Draw(panel, "Volume", CasterConfig.SoundboardVolume, "P0", string.Empty);
            CasterConfig.SoundboardHearMyself.Value = panel.Toggle("Hear Myself", CasterConfig.SoundboardHearMyself.Value);
            panel.Hint(CasterConfig.SoundboardHearMyself);
        }

        internal static void DrawSettings(IPanelSurface panel)
        {
            CasterConfig.SoundboardLoop.Value = panel.Toggle("Loop", CasterConfig.SoundboardLoop.Value);
            panel.Hint(CasterConfig.SoundboardLoop);
            RangeSlider.Draw(panel, "Volume", CasterConfig.SoundboardVolume, "P0", string.Empty);
            CasterConfig.SoundboardHearMyself.Value = panel.Toggle("Hear Myself", CasterConfig.SoundboardHearMyself.Value);
            panel.Hint(CasterConfig.SoundboardHearMyself);
        }

        private void DrawSounds(IPanelSurface panel)
        {
            string[] files = SoundLibrary.Files;
            if (files.Length == 0)
            {
                panel.Label(NoSounds);
                return;
            }
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, files.Length, () =>
            {
                foreach (string file in files)
                {
                    using (panel.Row())
                    {
                        panel.Button(SoundLibrary.NameOf(file), () => SoundboardPlayer.Play(file), !RefereeVoice.HasPriority);
                        panel.Hint(PlayHint);
                        panel.Button("x", () => panel.Confirm("Delete Sound", $"The sound \"{SoundLibrary.NameOf(file)}\" is deleted from your Soundboard folder for good. This can't be undone.", () => SoundLibrary.Delete(file)));
                        panel.Hint(DeleteHint);
                    }
                }
            });
        }
    }
}
