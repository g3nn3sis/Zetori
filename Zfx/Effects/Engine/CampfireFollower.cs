// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Fire;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class CampfireFollower : Follower
    {
        private const float Reach = 70f;

        private static readonly List<CampfireFollower> Burning = new List<CampfireFollower>();

        private readonly Campfire fire;
        private readonly CampfireShape shape;
        private readonly FireSeat seat = new FireSeat(true);

        internal CampfireFollower(Campfire fire) : base(fire, StandIn.Flames, EffectGroup.Fire)
        {
            this.fire = fire;
            shape = new CampfireShape(fire);
        }

        internal override void OnWake()
        {
            if (shape.IsDrawn && !Burning.Contains(this)) Burning.Add(this);
        }

        internal override void OnStop()
        {
            Burning.Remove(this);
            seat.Dispose();
        }

        internal override void Step(EffectScene scene, float deltaTime)
        {
            if (shape.IsDrawn && !IsPartOfAnother() && TryCue(scene, Group, shape.Seat, Vector3.up, Reach, shape.Height, Color.white, out EffectCue cue)) seat.Burn(scene, cue, fire.wasActive, deltaTime);
            else seat.Hide();
        }

        private bool IsPartOfAnother()
        {
            Vector3 own = shape.Seat;
            float height = shape.Height;
            foreach (CampfireFollower other in Burning)
            {
                if (other == this) return false;
                if (other.IsActive && other.shape.IsDrawn && FireSize.IsSameFire(Vector3.Distance(other.shape.Seat, own), height)) return true;
            }
            return false;
        }
    }
}
