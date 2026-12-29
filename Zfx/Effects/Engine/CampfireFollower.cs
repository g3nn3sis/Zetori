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
        private const float LeastHeight = 0.35f;
        private const float MostHeight = 1.6f;
        private const float RestShare = 0.12f;
        private const float HeightShare = 1.7f;
        private const float TwinShare = 0.6f;

        private static readonly List<CampfireFollower> Seated = new List<CampfireFollower>();

        private readonly Campfire fire;
        private readonly FireSeat burning = new FireSeat(true);
        private Vector3 seat;
        private float height;
        private CampfireFollower? elder;

        internal CampfireFollower(Campfire fire) : base(fire, StandIn.Flames, EffectGroup.Fire) => this.fire = fire;

        internal override void OnWake() => Measure();

        internal override void OnStop() => burning.Dispose();

        internal override void Step(EffectScene scene, float deltaTime)
        {
            if (height <= 0f || elder is { IsActive: true, Followed: true })
            {
                burning.Hide();
                return;
            }
            if (TryCue(scene, Group, Seat, Vector3.up, Reach, height * fire.transform.lossyScale.y, Color.white, out EffectCue cue)) burning.Burn(scene, cue, fire.wasActive, deltaTime);
            else burning.Hide();
        }

        private Vector3 Seat => fire.transform.TransformPoint(seat);

        private void Measure()
        {
            if (height > 0f) return;
            var bounds = new Bounds();
            bool any = false;
            foreach (Transform flame in new[] { fire.baseFire, fire.middleFire, fire.topFire })
            {
                if (flame == null || !flame.TryGetComponent(out Renderer renderer)) continue;
                if (any) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                any = true;
            }
            if (!any) return;
            float tall = Mathf.Max(1e-3f, fire.transform.lossyScale.y);
            height = Mathf.Clamp(Mathf.Max(bounds.size.y, Mathf.Max(bounds.size.x, bounds.size.z)) * HeightShare, LeastHeight * tall, MostHeight * tall) / tall;
            seat = fire.transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * RestShare, bounds.center.z));
            FindElder(tall);
        }

        private void Share(Vector3 twin) => seat = fire.transform.InverseTransformPoint((Seat + twin) * 0.5f);

        private void FindElder(float tall)
        {
            Seated.RemoveAll(other => !other.IsThere || !other.Followed || other.fire == fire);
            Vector3 own = Seat;
            elder = Seated.Find(other => Vector3.Distance(other.Seat, own) < height * tall * TwinShare);
            if (elder == null) Seated.Add(this);
            else elder.Share(own);
        }
    }
}
