// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal readonly struct EncoderChoice
    {
        internal EncoderChoice(FFmpegEncoder? encoder, bool isAvailable, bool isFallback, string reason)
        {
            Encoder = encoder;
            IsAvailable = isAvailable;
            IsFallback = isFallback;
            Reason = reason;
        }

        internal FFmpegEncoder? Encoder { get; }
        internal bool IsAvailable { get; }
        internal bool IsFallback { get; }
        internal string Reason { get; }
    }
}
