// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastEntry
    {
        internal ToastEntry(string message, ToastKind kind, float duration)
        {
            Message = message;
            Content = new GUIContent(message);
            Kind = kind;
            Duration = duration;
            Remaining = duration;
        }

        internal string Message { get; }

        internal GUIContent Content { get; }

        internal ToastKind Kind { get; }

        internal float Duration { get; private set; }

        internal float Remaining { get; set; }

        internal float Age { get; set; }

        internal float LeaveAge { get; set; }

        internal float Lift { get; set; }

        internal bool Leaving { get; set; }

        internal bool Hovered { get; set; }

        internal void Restart(float duration)
        {
            Duration = duration;
            Remaining = duration;
            Leaving = false;
            LeaveAge = 0f;
        }
    }
}
