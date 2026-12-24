// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal static class ExportRanges
    {
        internal static IReadOnlyList<RenderRange> For(
            ExportRangeMode mode, double duration, RenderRange marked, IReadOnlyList<RenderRange> highlights, RenderRange custom) => mode switch
        {
            ExportRangeMode.Marked => new[] { Within(marked, duration) },
            ExportRangeMode.Highlights => highlights.Select(highlight => Within(highlight, duration)).ToArray(),
            ExportRangeMode.Custom => new[] { Within(custom, duration) },
            _ => new[] { new RenderRange(0.0, duration) }
        };

        private static RenderRange Within(RenderRange range, double duration) =>
            new RenderRange(Math.Max(0.0, Math.Min(duration, range.Start)), Math.Max(0.0, Math.Min(duration, range.End)));
    }
}
