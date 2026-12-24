// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal enum RenderProblemKind
    {
        MissingReplay,
        NoRange,
        EmptyRange,
        RangeOutsideReplay,
        MissingPlayer,
        MissingPath,
        MissingWeb,
        EmptyFileName,
        IllegalFileName,
        ReservedFileName,
        InvalidDirectory,
        PathTooLong,
        OutputExists,
        TooSmall,
        TooLarge,
        OddDimensions,
        ExceedsTextureSize,
        UnsupportedFrameRate,
        EncoderUnavailable,
        InsufficientDiskSpace
    }
}
