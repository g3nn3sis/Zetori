// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Toasts
{
    internal sealed class ToastEntry
    {
        internal ToastEntry(string message, ToastKind kind, float duration)
        {
            Message = message;
            Kind = kind;
            Duration = duration;
            Remaining = duration;
        }

        internal string Message { get; }

        internal ToastKind Kind { get; }

        internal float Duration { get; }

        internal float Remaining { get; set; }

        internal float Age { get; set; }

        internal float LeaveAge { get; set; }

        internal float Lift { get; set; }

        internal bool Leaving { get; set; }

        internal bool Hovered { get; set; }

        internal void Restart()
        {
            Remaining = Duration;
            Leaving = false;
            LeaveAge = 0f;
        }
    }
}
