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

        public string Message { get; }

        public ToastKind Kind { get; }

        public float Duration { get; private set; }

        public float Remaining { get; internal set; }

        public float Age { get; internal set; }

        public float LeaveAge { get; internal set; }

        public float Lift { get; internal set; }

        public bool Leaving { get; internal set; }

        public bool Hovered { get; internal set; }

        internal void Restart(float duration)
        {
            Duration = duration;
            Remaining = duration;
            Leaving = false;
            LeaveAge = 0f;
        }
    }
}
