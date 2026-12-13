// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.AutoRef.Speech;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefSpeakControls
    {
        private const string Title = "Speak as Ref";
        private const string DraftHint = "The line AutoRef will say to the room. Type it here, or press Talk and fix what it heard.";
        private const string SayHint = "Say the line in AutoRef's voice, ahead of other queued lines.";
        private const string TalkHint = "Mute your voice to the room and record up to 20 seconds. Press Stop to turn it into text; nothing is said until you press Say.";

        internal static void Draw(IPanelSurface panel)
        {
            if (panel.Fold(Title)) panel.Indented(() => DrawControls(panel));
        }

        private static void DrawControls(IPanelSurface panel)
        {
            bool enabled = AutoRefController.Enabled;
            Dictation line = RefereeDictation.Line;
            bool listening = line.IsListening;
            bool transcribing = line.IsTranscribing;
            string status = line.Status;
            if (transcribing) panel.FinishTyping();
            line.Draft = panel.TextField(line.Draft, Dictation.MaxDraftLength);
            panel.Hint(DraftHint);
            panel.HorizontalArea(() =>
            {
                panel.Button("Say", () => Say(panel), enabled && !string.IsNullOrWhiteSpace(line.Draft));
                panel.Hint(SayHint);
                panel.Button(listening ? "Stop" : "Talk", line.Toggle, enabled && (listening || line.CanListen));
                panel.Hint(TalkHint);
            });
            if (status.Length > 0) panel.Label(status);
        }

        private static void Say(IPanelSurface panel)
        {
            panel.FinishTyping();
            RefereeDictation.Say();
        }
    }
}
