// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class SoundboardSection
    {
        private const string AddHint = "Pick a WAV, MP3 or OGG file, from Downloads by default, and copy it into the Zetori Soundboard folder.";
        private const string PlayHint = "Play this sound to the room through your mic.";
        private const string DeleteHint = "Delete this sound from the Soundboard folder.";
        private const string StopHint = "Stop the sound.";
        private const string NoSounds = "No sounds yet. Add one, or put WAV, MP3 or OGG files in Zetori\\Soundboard.";

        private Vector2 scroll;

        internal void Draw(IControlSurface surface)
        {
            string status = SoundboardPlayer.Status;
            string notice = MicOutput.Notice;
            if (ImportControls.Draw(surface, SoundLibrary.Importer, "Add Sound", AddHint)) SoundLibrary.Refresh();
            DrawSounds(surface);
            surface.Button("Stop", SoundboardPlayer.Stop, SoundboardPlayer.IsBusy);
            surface.Hint(StopHint);
            CasterConfig.SoundboardLoop.Value = surface.Toggle("Loop", CasterConfig.SoundboardLoop.Value);
            surface.Hint(CasterConfig.SoundboardLoop);
            if (status.Length > 0) surface.Label(status);
            if (notice.Length > 0) surface.Label(notice);
            RangeSlider.Draw(surface, "Volume", CasterConfig.SoundboardVolume, "P0", string.Empty);
            CasterConfig.SoundboardHearMyself.Value = surface.Toggle("Hear Myself", CasterConfig.SoundboardHearMyself.Value);
            surface.Hint(CasterConfig.SoundboardHearMyself);
        }

        internal static void DrawSettings(IControlSurface surface)
        {
            CasterConfig.SoundboardLoop.Value = surface.Toggle("Loop", CasterConfig.SoundboardLoop.Value);
            surface.Hint(CasterConfig.SoundboardLoop);
            RangeSlider.Draw(surface, "Volume", CasterConfig.SoundboardVolume, "P0", string.Empty);
            CasterConfig.SoundboardHearMyself.Value = surface.Toggle("Hear Myself", CasterConfig.SoundboardHearMyself.Value);
            surface.Hint(CasterConfig.SoundboardHearMyself);
        }

        private void DrawSounds(IControlSurface surface)
        {
            string[] files = SoundLibrary.Files;
            if (files.Length == 0)
            {
                surface.Label(NoSounds);
                return;
            }
            scroll = surface.ScrollArea(scroll, DesktopSurface.ListHeight, files.Length, () =>
            {
                foreach (string file in files)
                {
                    using (surface.Row())
                    {
                        surface.Button(SoundLibrary.NameOf(file), () => SoundboardPlayer.Play(file), !RefereeVoice.HasPriority);
                        surface.Hint(PlayHint);
                        surface.Button("x", () => surface.Confirm("Delete Sound", $"The sound \"{SoundLibrary.NameOf(file)}\" is deleted from your Soundboard folder for good. This can't be undone.", () => SoundLibrary.Delete(file)));
                        surface.Hint(DeleteHint);
                    }
                }
            });
        }
    }
}
