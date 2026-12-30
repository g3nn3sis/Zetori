// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Mic;
using Zetori.Mic.TextToSpeech;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal static class VoicePanel
    {
        private const string DraftHint = "The line to speak to the room. Type it here, or press Talk and fix what it heard.";
        private const string SayHint = "Speak the line through your mic.";
        private const string TalkHint = "Mute your voice to the room and record up to 20 seconds. Press Stop to turn it into text; nothing is said until you press Say.";
        private const string StopHint = "Stop recording, or stop speaking.";

        internal static void Draw(IPanelSurface panel)
        {
            Dictation line = TypedSpeech.Line;
            bool listening = line.IsListening;
            bool transcribing = line.IsTranscribing;
            string heard = line.Status;
            string status = heard.Length > 0 ? heard : TypedSpeech.Status;
            string notice = listening ? string.Empty : MicOutput.Notice;
            if (transcribing) panel.FinishTyping();
            line.Draft = panel.TextField(line.Draft, Dictation.MaxDraftLength);
            panel.Hint(DraftHint);
            using (panel.Row())
            {
                panel.Button("Say", () => Say(panel), !listening && !RefereeVoice.HasPriority && !string.IsNullOrWhiteSpace(line.Draft));
                panel.Hint(SayHint);
                panel.Button("Talk", TypedSpeech.Talk, line.CanListen);
                panel.Hint(TalkHint);
                panel.Button("Stop", TypedSpeech.Stop, listening || TypedSpeech.IsBusy);
                panel.Hint(StopHint);
            }
            CasterConfig.SpeechLoop.Value = panel.Toggle("Loop", CasterConfig.SpeechLoop.Value);
            panel.Hint(CasterConfig.SpeechLoop);
            if (status.Length > 0) panel.Label(status);
            if (notice.Length > 0) panel.Label(notice);
            DrawVoice(panel);
        }

        internal static void DrawSettings(IPanelSurface panel)
        {
            CasterConfig.SpeechLoop.Value = panel.Toggle("Loop", CasterConfig.SpeechLoop.Value);
            panel.Hint(CasterConfig.SpeechLoop);
            DrawVoice(panel);
        }

        private static void DrawVoice(IPanelSurface panel)
        {
            VoiceControls.Draw(panel, CasterConfig.SpeechVoice, CasterConfig.SpeechRate, CasterConfig.SpeechPitch, CasterConfig.SpeechEffect, CasterConfig.SpeechVolume);
            CasterConfig.SpeechHearMyself.Value = panel.Toggle("Hear Myself", CasterConfig.SpeechHearMyself.Value);
            panel.Hint(CasterConfig.SpeechHearMyself);
        }

        private static void Say(IPanelSurface panel)
        {
            panel.FinishTyping();
            TypedSpeech.Say();
        }
    }
}
