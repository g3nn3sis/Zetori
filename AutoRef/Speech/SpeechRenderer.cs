// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Zetori.AutoRef.Rules;
using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal sealed class SpeechRenderer
    {
        private const int RenderTimeoutMs = 15000;
        private const string RenderLogKey = "speech-render";

        internal Task<RenderedLine?> Render(string text, VoiceStyle style) => Task.Run(() => RenderNow(text, style));

        private static RenderedLine? RenderNow(string text, VoiceStyle style)
        {
            string name = Guid.NewGuid().ToString("N");
            string textPath = SpeechWorkspace.PathFor(name + ".txt");
            string wavPath = SpeechWorkspace.PathFor(name + ".wav");
            try
            {
                SpeechWorkspace.Prepare();
                File.WriteAllText(textPath, text, new UTF8Encoding(false));
                SpeechWorkspace.Run(SpeechScript.Build(textPath, wavPath, style), RenderTimeoutMs);
                return Decode(File.ReadAllBytes(wavPath), style.Effect);
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(RenderLogKey, e, "Rendering speech with the Windows voice failed");
                return null;
            }
            finally
            {
                SpeechWorkspace.Delete(textPath);
                SpeechWorkspace.Delete(wavPath);
            }
        }

        private static RenderedLine Decode(byte[] wav, VoiceEffect effect)
        {
            if (!WavPcm.TryDecode(wav, out float[] samples, out int sampleRate, out int channels)) throw new InvalidDataException("The Windows voice did not produce a 16-bit PCM WAV.");
            if (samples.Length < channels) throw new InvalidDataException("The Windows voice produced no audio.");
            VoiceLoudness.Boost(samples);
            VoiceEffects.Apply(samples, sampleRate, effect);
            return new RenderedLine(samples, sampleRate, channels);
        }
    }
}
