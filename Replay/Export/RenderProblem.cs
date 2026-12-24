// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderProblem
    {
        internal RenderProblem(RenderProblemKind kind, string message)
        {
            Kind = kind;
            Message = message;
        }

        internal RenderProblemKind Kind { get; }
        internal string Message { get; }
        internal bool NeedsConfirmation => Kind == RenderProblemKind.OutputExists;

        public override string ToString() => $"{Kind}: {Message}";
    }
}
