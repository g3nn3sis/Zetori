// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Vr.Preview
{
    internal sealed class PreviewHand : IDisposable
    {
        private const float ReachPerNotch = 0.08f;
        private const float NearestReach = 0.25f;
        private const float FarthestReach = 6f;

        private static readonly Vector3 Away = new Vector3(0f, -10000f, 0f);

        private readonly List<PreviewTarget> targets = new List<PreviewTarget>();
        private readonly GameObject handObject;
        private readonly GameObject restingObject;
        private float reach;
        private bool wasPressed;
        private bool engaged;

        internal PreviewHand()
        {
            handObject = Create("_Zetori VR Preview Hand");
            restingObject = Create("_Zetori VR Preview Resting Hand");
        }

        internal Transform Pointing => handObject.transform;

        internal Transform Resting => restingObject.transform;

        internal bool Gripping { get; private set; }

        internal bool OnTarget { get; private set; }

        internal void Offer(PreviewTarget target) => targets.Add(target);

        internal void Step(Ray ray, Quaternion facing, bool pressed, float notches)
        {
            bool started = pressed && !wasPressed;
            wasPressed = pressed;
            Gripping &= pressed;
            if (Gripping) Carry(ray, facing, notches);
            else Point(ray, facing, pressed, started);
            targets.Clear();
        }

        internal void Rest()
        {
            targets.Clear();
            wasPressed = true;
            engaged = false;
            Gripping = false;
            OnTarget = false;
            Pointing.position = Away;
        }

        private void Carry(Ray ray, Quaternion facing, float notches)
        {
            reach = Mathf.Clamp(reach * (1f + notches * ReachPerNotch), NearestReach, FarthestReach);
            Pointing.SetPositionAndRotation(ray.GetPoint(reach), facing);
        }

        private void Point(Ray ray, Quaternion facing, bool pressed, bool started)
        {
            OnTarget = TryFindNearest(ray, out PreviewTarget target, out float distance);
            if (started) engaged = OnTarget;
            engaged &= pressed;
            if (!OnTarget)
            {
                Pointing.position = Away;
                return;
            }
            if (started && target.IsHandle)
            {
                Gripping = true;
                reach = distance;
                Carry(ray, facing, 0f);
                return;
            }
            Pointing.SetPositionAndRotation(target.FingerAt(ray.GetPoint(distance), engaged && !target.IsHandle), facing);
        }

        private bool TryFindNearest(Ray ray, out PreviewTarget nearest, out float distance)
        {
            nearest = default;
            distance = float.PositiveInfinity;
            foreach (PreviewTarget target in targets)
            {
                if (!target.TryHit(ray, out float candidate) || candidate >= distance) continue;
                nearest = target;
                distance = candidate;
            }
            return !float.IsPositiveInfinity(distance);
        }

        private static GameObject Create(string name)
        {
            var created = new GameObject(name);
            UnityEngine.Object.DontDestroyOnLoad(created);
            created.transform.position = Away;
            return created;
        }

        public void Dispose()
        {
            if (handObject != null) UnityEngine.Object.Destroy(handObject);
            if (restingObject != null) UnityEngine.Object.Destroy(restingObject);
        }
    }
}
