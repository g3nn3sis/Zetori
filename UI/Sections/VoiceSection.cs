// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Mic;
using Zetori.Mic.TextToSpeech;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal static class VoiceSection
    {
        private const string DraftHint = "The line to speak to the room. Type it here, or press Talk and fix what it heard.";
        private const string SayHint = "Speak the line through your mic.";
        private const string TalkHint = "Mute your voice to the room and record up to 20 seconds. Press Stop to turn it into text; nothing is said until you press Say.";
        private const string StopHint = "Stop recording, or stop speaking.";

        internal static void Draw(IControlSurface surface)
        {
            Dictation line = TypedSpeech.Line;
            bool listening = line.IsListening;
            bool transcribing = line.IsTranscribing;
            string heard = line.Status;
            string status = heard.Length > 0 ? heard : TypedSpeech.Status;
            string notice = listening ? string.Empty : MicOutput.Notice;
            if (transcribing) surface.FinishTyping();
            line.Draft = surface.TextField(line.Draft, Dictation.MaxDraftLength);
            surface.Hint(DraftHint);
            using (surface.Row())
            {
                surface.Button("Say", () => Say(surface), !listening && !RefereeVoice.HasPriority && !string.IsNullOrWhiteSpace(line.Draft));
                surface.Hint(SayHint);
                surface.Button("Talk", TypedSpeech.Talk, line.CanListen);
                surface.Hint(TalkHint);
                surface.Button("Stop", TypedSpeech.Stop, listening || TypedSpeech.IsBusy);
                surface.Hint(StopHint);
            }
            CasterConfig.SpeechLoop.Value = surface.Toggle("Loop", CasterConfig.SpeechLoop.Value);
            surface.Hint(CasterConfig.SpeechLoop);
            if (status.Length > 0) surface.Label(status);
            if (notice.Length > 0) surface.Label(notice);
            DrawVoice(surface);
        }

        internal static void DrawSettings(IControlSurface surface)
        {
            CasterConfig.SpeechLoop.Value = surface.Toggle("Loop", CasterConfig.SpeechLoop.Value);
            surface.Hint(CasterConfig.SpeechLoop);
            DrawVoice(surface);
        }

        private static void DrawVoice(IControlSurface surface)
        {
            VoiceControls.Draw(surface, CasterConfig.SpeechVoice, CasterConfig.SpeechRate, CasterConfig.SpeechPitch, CasterConfig.SpeechEffect, CasterConfig.SpeechVolume);
            CasterConfig.SpeechHearMyself.Value = surface.Toggle("Hear Myself", CasterConfig.SpeechHearMyself.Value);
            surface.Hint(CasterConfig.SpeechHearMyself);
        }

        private static void Say(IControlSurface surface)
        {
            surface.FinishTyping();
            TypedSpeech.Say();
        }
    }
}
