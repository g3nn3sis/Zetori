// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export
{
    internal sealed class ExportDraft
    {
        internal const int WatchedPlayer = -1;

        internal ExportCameraChoice Camera { get; set; }
        internal int ActorId { get; set; } = WatchedPlayer;
        internal float Distance { get; set; } = 1.2f;
        internal float Yaw { get; set; }
        internal float Pitch { get; set; } = 10f;
        internal CameraShot? Freecam { get; set; }
        internal string WebName { get; set; } = string.Empty;
        internal string PathName { get; set; } = string.Empty;
        internal ExportRangeMode Range { get; set; }
        internal float CustomStart { get; set; }
        internal float CustomEnd { get; set; } = 10f;
        internal string FileName { get; set; } = string.Empty;
        internal string ReplaceTarget { get; set; } = string.Empty;
    }
}
