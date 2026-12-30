// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.UI.Desktop.Workspace.Popups;
using Zetori.UI.Panels;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class SoundPage : AppPage
    {
        private const float ComposerHeight = 42, PadHeight = 66, NarrowestPad = 150, Gap = 9;
        private readonly AppForm voice, board;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal SoundPage(AppContext context) : base(context)
        {
            voice = context.Make("Voice", VoicePanel.DrawSettings);
            board = context.Make("Soundboard", SoundboardPanel.DrawSettings);
            left = () => DrawSettings("Soundboard Levels", board, context.Reset(PanelId.Soundboard)!);
            right = () => DrawSettings("Speaking Voice", voice, context.Reset(PanelId.Voice)!);
        }

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (SoundboardPlayer.IsBusy) actions.Add(new AppAction("Stop Sound", SoundboardPlayer.Stop));
            actions.Add(new AppAction("Add Sound", SoundLibrary.Importer.Pick, enabled: !SoundLibrary.Importer.IsRunning));
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            this.canvas = canvas;
            if (Event.current.type == EventType.Layout && SoundLibrary.Importer.Poll()) SoundLibrary.Refresh();
            DrawComposer();
            if (MicOutput.Notice.Length > 0) canvas.Note(MicOutput.Notice);
            DrawPads();
            canvas.Space(6);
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
            line.Draft = canvas.Window.Field(area, line.Draft, Dictation.MaxDraftLength, "Type here and press Enter to speak through your mic", out bool entered);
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
            Event e = Event.current;
            bool playing = SoundboardPlayer.IsBusy && (SoundboardPlayer.Playing == name || SoundboardPlayer.Playing == file);
            if (e.type == EventType.MouseDown && e.button == 1 && canvas.Window.Over(area))
            {
                e.Use();
                canvas.Window.OpenMenu(new List<MenuEntry> { new MenuEntry("Delete...", () => AskDelete(file, name)) });
            }
            if (canvas.Window.Pressed(area))
            {
                if (playing) SoundboardPlayer.Stop();
                else if (!RefereeVoice.HasPriority) SoundboardPlayer.Play(file);
            }
            if (!canvas.Painting) return;
            if (playing) canvas.Window.Painter.DrawChosen(area, 1);
            else canvas.Window.Painter.DrawControl(area, false, 0.16f * canvas.Window.Lit(area));
            Color ink = playing ? canvas.Window.Painter.Contrast(canvas.Theme.Accent) : canvas.Theme.Text;
            canvas.Window.Fitted(new Rect(area.x + 12, area.y + 8, area.width - 14, 22), name);
            canvas.Text(new Rect(area.x + 12, area.yMax - 25, area.width - 14, 18), playing ? "Playing, click to stop" : "Right-click to delete", opacity: playing ? 0.9f : canvas.Window.Over(area) ? 0.6f : 0, growth: -2, ink: ink);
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
