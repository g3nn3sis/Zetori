// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class ExportProposal
    {
        internal ExportProposal(string unavailable)
        {
            Unavailable = unavailable;
        }

        internal ExportProposal(RenderJob job, string camera, IReadOnlyList<RenderProblem> problems, string target, bool claimed)
        {
            Job = job;
            Camera = camera;
            Problems = problems;
            Target = target;
            Claimed = claimed;
            Summary = ExportSummary.Lines(job, camera, RenderEstimate.For(job));
        }

        internal RenderJob? Job { get; }
        internal string Camera { get; } = string.Empty;
        internal string Unavailable { get; } = string.Empty;
        internal string Target { get; } = string.Empty;
        internal bool Claimed { get; }
        internal IReadOnlyList<RenderProblem> Problems { get; } = Array.Empty<RenderProblem>();
        internal IReadOnlyList<string> Summary { get; } = Array.Empty<string>();
        internal bool Ready => Job != null && !Claimed && Problems.All(problem => problem.NeedsConfirmation);
        internal RenderProblem? Replacing => Problems.FirstOrDefault(problem => problem.NeedsConfirmation);
    }
}
