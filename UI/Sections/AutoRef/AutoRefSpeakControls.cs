// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Speech;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefSpeakControls
    {
        private const string Title = "Speak as Ref";
        private const string DraftHint = "The line AutoRef will say to the room. Type it here, or press Talk and fix what it heard.";
        private const string SayHint = "Say the line in AutoRef's voice, ahead of other queued lines.";
        private const string TalkHint = "Mute your voice to the room and record up to 20 seconds. Press Stop to turn it into text; nothing is said until you press Say.";

        internal static void Draw(IControlSurface surface)
        {
            if (surface.Fold(Title)) surface.Indented(() => DrawControls(surface));
        }

        private static void DrawControls(IControlSurface surface)
        {
            bool enabled = AutoRefController.Enabled;
            Dictation line = RefereeDictation.Line;
            bool listening = line.IsListening;
            bool transcribing = line.IsTranscribing;
            string status = line.Status;
            if (transcribing) surface.FinishTyping();
            line.Draft = surface.TextField(line.Draft, Dictation.MaxDraftLength);
            surface.Hint(DraftHint);
            using (surface.Row())
            {
                surface.Button("Say", () => Say(surface), enabled && !string.IsNullOrWhiteSpace(line.Draft));
                surface.Hint(SayHint);
                surface.Button(listening ? "Stop" : "Talk", line.Toggle, enabled && (listening || line.CanListen));
                surface.Hint(TalkHint);
            }
            if (status.Length > 0) surface.Label(status);
        }

        private static void Say(IControlSurface surface)
        {
            surface.FinishTyping();
            RefereeDictation.Say();
        }
    }
}
