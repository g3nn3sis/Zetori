// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.CameraPaths.Editing
{
    internal sealed class TimelineView
    {
        internal const float MinimumSpan = 0.5f;
        private const float RevealMargin = 0.1f;

        private static readonly float[] Steps = { 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2f, 5f, 10f, 15f, 30f, 60f, 120f, 300f, 600f };

        internal float Duration { get; private set; } = 1f;
        internal float Start { get; private set; }
        internal float Span { get; private set; } = 1f;
        internal float End => Start + Span;

        internal void Fit(float duration)
        {
            Duration = Math.Max(MinimumSpan, duration);
            Start = 0f;
            Span = Duration;
        }

        internal float ToPixel(float time, float width) => (time - Start) / Span * width;

        internal float ToTime(float pixel, float width) =>
            width <= 0f ? Start : Math.Max(0f, Math.Min(Duration, Start + pixel / width * Span));

        internal float SecondsFor(float pixels, float width) => width <= 0f ? 0f : pixels / width * Span;

        internal void Zoom(float factor, float anchor)
        {
            if (factor <= 0f) return;
            float share = (anchor - Start) / Span;
            Span = Math.Max(MinimumSpan, Math.Min(Duration, Span / factor));
            MoveTo(anchor - share * Span);
        }

        internal void Pan(float seconds) => MoveTo(Start + seconds);

        internal void Reveal(float time)
        {
            float margin = Span * RevealMargin;
            if (time < Start) MoveTo(time - margin);
            else if (time > End) MoveTo(time - Span + margin);
        }

        internal float TickStep(float width, float minimumPixels)
        {
            float needed = SecondsFor(minimumPixels, width);
            foreach (float step in Steps)
                if (step >= needed) return step;
            return Steps[Steps.Length - 1];
        }

        private void MoveTo(float start) => Start = Math.Max(0f, Math.Min(Duration - Span, start));
    }
}
