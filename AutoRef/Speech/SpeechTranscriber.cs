// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal static class SpeechTranscriber
    {
        private const int RecognitionTimeoutMs = 45000;
        private const float UnchangedVolume = 1f;
        private const string TranscribeLogKey = "autoref-dictation-transcribe";
        private const string RecognizerLogKey = "autoref-dictation-recognizer";

        internal static Task<(bool HasRecognizer, string Text)?> Transcribe(float[] samples, int sampleRate, int channels) =>
            Task.Run(() => TranscribeNow(samples, sampleRate, channels));

        private static (bool HasRecognizer, string Text)? TranscribeNow(float[] samples, int sampleRate, int channels)
        {
            string name = Guid.NewGuid().ToString("N");
            string wavPath = SpeechWorkspace.PathFor(name + ".wav");
            string textPath = SpeechWorkspace.PathFor(name + ".txt");
            try
            {
                float[] speech = VoiceResampler.ToMono(samples, sampleRate, channels, UnchangedVolume);
                SpeechWorkspace.Prepare();
                File.WriteAllBytes(wavPath, WavPcm.Encode(speech, VoiceResampler.OutputRate));
                int exitCode = SpeechWorkspace.Run(RecognitionScript.Build(wavPath, textPath), RecognitionTimeoutMs, RecognitionScript.NoRecognizerExitCode);
                if (exitCode == RecognitionScript.NoRecognizerExitCode)
                {
                    Log.WarningOnce(RecognizerLogKey, "AutoRef found no English Windows speech recognizer.");
                    return (false, string.Empty);
                }
                return (true, File.ReadAllText(textPath, Encoding.UTF8).Trim());
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(TranscribeLogKey, e, "Turning speech into text for AutoRef failed");
                return null;
            }
            finally
            {
                SpeechWorkspace.Delete(wavPath);
                SpeechWorkspace.Delete(textPath);
            }
        }
    }
}
