// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class TransitionBlend
    {
        private CameraShot origin;
        private TransitionStyle style;
        private float duration;
        private float elapsed;

        internal bool Active { get; private set; }

        internal float FadeOpacity => Active ? TransitionCurve.FadeOpacity(style, Linear) : 0f;

        private float Linear => duration > 0f ? elapsed / duration : 1f;

        internal void Begin(CameraShot from, TransitionStyle chosen, float seconds)
        {
            float covered = FadeOpacity;
            origin = from;
            style = chosen;
            duration = seconds;
            elapsed = chosen == TransitionStyle.Fade ? covered * seconds * 0.5f : 0f;
            Active = chosen != TransitionStyle.Cut && seconds > 0f;
        }

        internal void Cancel() => Active = false;

        internal CameraShot Advance(CameraShot target, float deltaTime)
        {
            if (!Active) return target;
            elapsed += Math.Max(0f, deltaTime);
            if (elapsed < duration) return CameraShot.Lerp(origin, target, TransitionCurve.Progress(style, Linear));
            Active = false;
            return target;
        }
    }
}
