// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastQueue
    {
        public const float Height = 30f;
        private const float Gap = 6f;
        private const float SlideInSeconds = 0.18f;
        private const float LeaveSeconds = 0.2f;
        private const float SlideDistance = 48f;
        private const float LiftRate = 14f;

        private readonly List<ToastEntry> entries = new List<ToastEntry>();

        public IReadOnlyList<ToastEntry> Entries => entries;

        public static (float Alpha, float Offset) Motion(ToastEntry entry)
        {
            float appear = Easing.OutCubic(entry.Age / SlideInSeconds);
            float leave = entry.Leaving ? Easing.OutCubic(entry.LeaveAge / LeaveSeconds) : 0f;
            return (appear * (1f - leave), (1f - appear) * SlideDistance + leave * SlideDistance);
        }

        public void Add(string message, ToastKind kind, float seconds = 4f, int limit = 5)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (!(seconds > 0f) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (limit < 1) throw new ArgumentOutOfRangeException(nameof(limit));
            foreach (ToastEntry existing in entries)
            {
                if (existing.Message != message) continue;
                existing.Restart(seconds);
                PushOutOverflow(limit);
                return;
            }
            entries.Add(new ToastEntry(message, kind, seconds));
            PushOutOverflow(limit);
        }

        public void Tick(float deltaTime)
        {
            if (entries.Count == 0 || !(deltaTime > 0f) || float.IsInfinity(deltaTime)) return;
            int slot = 0;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                ToastEntry entry = entries[i];
                entry.Age += deltaTime;
                if (entry.Leaving) entry.LeaveAge += deltaTime;
                else
                {
                    if (!entry.Hovered) entry.Remaining -= deltaTime;
                    if (entry.Remaining <= 0f) entry.Leaving = true;
                }
                if (entry.Leaving) continue;
                entry.Lift = Easing.Approach(entry.Lift, slot * (Height + Gap), LiftRate, deltaTime);
                slot++;
            }
            entries.RemoveAll(entry => entry.Leaving && entry.LeaveAge >= LeaveSeconds);
        }

        private void PushOutOverflow(int limit)
        {
            int visible = 0;
            foreach (ToastEntry entry in entries)
                if (!entry.Leaving) visible++;
            for (int i = 0; i < entries.Count && visible > limit; i++)
            {
                if (entries[i].Leaving) continue;
                entries[i].Leaving = true;
                visible--;
            }
        }
    }
}
