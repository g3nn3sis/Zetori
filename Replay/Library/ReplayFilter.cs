// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    [Flags]
    internal enum ReplayFilter
    {
        None = 0,
        Favourites = 1,
        WithVoice = 2,
        WithCameraPath = 4,
        WithHighlights = 8
    }
}
