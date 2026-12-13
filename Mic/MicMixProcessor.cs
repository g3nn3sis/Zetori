// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice;

namespace Zetori.Mic
{
    internal sealed class MicMixProcessor : IProcessor<float>, IProcessor<short>
    {
        private readonly MicMix mix;
        private readonly VoiceInfo info;

        private readonly bool liveInput;

        internal MicMixProcessor(MicMix mix, VoiceInfo info, bool liveInput)
        {
            this.mix = mix;
            this.info = info;
            this.liveInput = liveInput;
        }

        public float[] Process(float[] buf)
        {
            mix.Mix(buf, info.Channels, FrameSampleRate(buf.Length), liveInput);
            return buf;
        }

        public short[] Process(short[] buf)
        {
            mix.Mix(buf, info.Channels, FrameSampleRate(buf.Length), liveInput);
            return buf;
        }

        public void Dispose()
        {
        }

        private int FrameSampleRate(int length) => info.FrameSize > 0 ? (int)((long)info.SamplingRate * length / info.FrameSize) : 0;
    }
}
