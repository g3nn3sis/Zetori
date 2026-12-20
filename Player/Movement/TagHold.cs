// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player.Movement
{
    internal sealed class TagHold
    {
        private const float TeleportSeconds = 1f;
        private const float FrozenSeconds = 1f;
        private const float FlightSeconds = 0.5f;
        private const float TrustedTagDistance = 6f;
        private const float TagReach = 2.2f;
        private const float SyncDelaySeconds = 0.35f;

        internal const float MaxTaggingFlightSpeed = (TrustedTagDistance - TagReach) / SyncDelaySeconds;

        internal static readonly TagHold Local = new TagHold();

        private float heldUntil = float.NegativeInfinity;

        internal bool IsActive(float now) => now < heldUntil;

        internal void Teleported(float now) => HoldUntil(now + TeleportSeconds);

        internal void SentFrozenBody(float now) => HoldUntil(now + FrozenSeconds);

        internal void Flew(float speed, float now)
        {
            if (speed > MaxTaggingFlightSpeed) HoldUntil(now + FlightSeconds);
        }

        private void HoldUntil(float time) => heldUntil = Math.Max(heldUntil, time);
    }
}
