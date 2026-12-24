// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderQueueItem
    {
        internal RenderQueueItem(int id, RenderJob job, RenderItemState state = RenderItemState.Waiting, string error = "")
        {
            Id = id;
            Job = job;
            State = state;
            Error = error;
        }

        internal int Id { get; }
        internal RenderJob Job { get; set; }
        internal RenderItemState State { get; set; }
        internal string Error { get; set; }
        internal bool IsActive => State == RenderItemState.Running || State == RenderItemState.Paused;
    }
}
