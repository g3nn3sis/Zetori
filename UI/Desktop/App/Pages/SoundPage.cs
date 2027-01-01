// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.UI.Icons;
using Zetori.UI.Sections;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SoundPage : AppPage
    {
        private const float ComposerHeight = 36, PadHeight = 58, RemoveRoom = 30, NarrowestPad = 138, Gap = 9;
        private readonly RoomMix mix = new RoomMix();
        private readonly AppForm voice, board, ducking;
        private readonly MicStrip mic = new MicStrip();
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal SoundPage(AppContext context) : base(context)
        {
            voice = context.Make("Speaking Voice", VoiceSection.DrawSettings, AppView.Sound, SectionId.Voice);
            board = context.Make("Soundboard", SoundboardSection.DrawSettings, AppView.Sound, SectionId.Soundboard);
            ducking = context.Make("Ducking", context.Content.Mixer.DrawDuckingControls, AppView.Sound);
            left = () =>
            {
                canvas.Heading("Your Mic");
                mic.Draw(canvas);
                DrawComposer();
                if (MicOutput.Notice.Length > 0) canvas.Note(MicOutput.Notice);
                DrawPads();
            };
            right = () =>
            {
                mix.Draw(canvas, context.Roster.All);
                DrawSettings("Soundboard Levels", board, context.Reset(SectionId.Soundboard)!);
                DrawSettings("While You Speak", ducking, context.Reset(SectionId.Mixer)!);
                DrawSettings("Speaking Voice", voice, context.Reset(SectionId.Voice)!);
            };
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            actions.Add(new AppAction("Add Sound", SoundLibrary.Importer.Pick, enabled: !SoundLibrary.Importer.IsRunning));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (Event.current.type == EventType.Layout && SoundLibrary.Importer.Poll()) SoundLibrary.Refresh();
            canvas.Split(0.5f, left, right);
        }

        private void DrawComposer()
        {
            canvas.Heading("Say Something");
            Dictation line = TypedSpeech.Line;
            if (line.IsTranscribing) canvas.Window.FinishTyping();
            Rect area = canvas.Take(ComposerHeight + 4);
            area.height = ComposerHeight;
            bool ready = !line.IsListening && !RefereeVoice.HasPriority && !string.IsNullOrWhiteSpace(line.Draft);
            bool speak = canvas.ButtonFromRight(ref area, "Speak", true, ready);
            if (line.IsListening || TypedSpeech.IsBusy)
            {
                if (canvas.ButtonFromRight(ref area, "Stop")) TypedSpeech.Stop();
            }
            else if (canvas.ButtonFromRight(ref area, "Dictate", enabled: line.CanListen)) TypedSpeech.Talk();
            line.Draft = canvas.Window.Field(area, line.Draft, Dictation.MaxDraftLength, "Type here and press Enter", out bool entered);
            if (ready && (speak || entered))
            {
                canvas.Window.FinishTyping();
                TypedSpeech.Say();
            }
            string status = line.Status.Length > 0 ? line.Status : TypedSpeech.Status;
            if (status.Length > 0) canvas.Note(status);
        }

        private void DrawPads()
        {
            canvas.Heading("Soundboard");
            string[] files = SoundLibrary.Files;
            if (SoundLibrary.Importer.Status is { } importing) canvas.Note(importing);
            if (files.Length == 0)
            {
                canvas.Note("No sounds yet. Add a WAV, MP3 or OGG file and it becomes a pad you can hit during a match.");
                return;
            }
            if (SoundboardPlayer.Status.Length > 0) canvas.Note(SoundboardPlayer.Status);
            int columns = Mathf.Max(2, Mathf.FloorToInt((canvas.Width + Gap) / (NarrowestPad + Gap)));
            canvas.Grid(files.Length, columns, PadHeight, Gap, (index, area) => DrawPad(files[index], area));
        }

        private void DrawPad(string file, Rect area)
        {
            string name = SoundLibrary.NameOf(file);
            bool playing = SoundboardPlayer.IsBusy && (SoundboardPlayer.Playing == name || SoundboardPlayer.Playing == file);
            if (canvas.Window.Pressed(new Rect(area.x, area.y, area.width - RemoveRoom, area.height)))
            {
                if (playing) SoundboardPlayer.Stop();
                else if (!RefereeVoice.HasPriority) SoundboardPlayer.Play(file);
            }
            float amount = canvas.Window.Eased(playing);
            if (canvas.Painting)
            {
                canvas.Window.Painter.DrawControl(area, false, 0.16f * canvas.Window.Lit(area));
                canvas.Window.Painter.DrawChosen(area, amount);
                Color ink = Color.Lerp(canvas.Theme.Text, canvas.Window.Painter.Contrast(canvas.Theme.Accent), amount);
                canvas.Icon(new Rect(area.x + 13, area.center.y - 7, 14, 14), IconLibrary.Graphic(playing ? IconGlyph.Stop : IconGlyph.Play), ink);
                canvas.Text(new Rect(area.x + 36, area.y, area.width - 36 - RemoveRoom, area.height), canvas.Window.ShortenedRow(name, area.width - 38 - RemoveRoom), ink: ink);
                if (canvas.Window.Over(area)) canvas.Window.Tip = playing ? $"Stop {name}" : $"Play {name}";
            }
            if (canvas.Window.QuietButton(new Rect(area.xMax - RemoveRoom, area.y, RemoveRoom, area.height), "x")) AskDelete(file, name);
        }

        private void AskDelete(string file, string name) => canvas.Confirm("Delete Sound",
            $"The sound \"{name}\" is deleted from your Soundboard folder for good. This can't be undone.", () => SoundLibrary.Delete(file));

        private void DrawSettings(string title, AppForm form, ResetButton reset)
        {
            if (canvas.Heading(title, reset.Changed ? "Reset" : null)) Context.Ask(reset.Question);
            canvas.Form(form);
        }
    }
}
