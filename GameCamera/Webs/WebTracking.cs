// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using UnityEngine;

namespace Zetori.GameCamera.Webs
{
    internal sealed class WebTracking
    {
        private const float MinimumHold = 2f;
        private const float TrackingSmoothing = 0.85f;
        private const float MinimumLookDistance = 0.01f;

        private int shownNode = CameraWeb.NoNode;
        private int shownVersion = -1;
        private float heldSince;

        internal int Node { get; set; }
        internal Transform? Subject { get; private set; }

        internal void Forget()
        {
            shownNode = CameraWeb.NoNode;
            Subject = null;
        }

        internal void Restart()
        {
            Forget();
            heldSince = float.NegativeInfinity;
        }

        internal void Hide() => shownNode = CameraWeb.NoNode;

        internal void FollowAction(IReadOnlyList<Vector3> nodes, List<WebSubject> subjects, float time)
        {
            int best = WebDirector.ChooseNode(nodes, subjects, Node);
            if (best == Node || time - heldSince < MinimumHold) return;
            Node = best;
            heldSince = time;
        }

        internal Quaternion Watch(Vector3 node, List<WebSubject> subjects, Quaternion current, int version, float deltaTime)
        {
            Subject = WebDirector.ChooseSubject(node, subjects, Subject);
            Quaternion look = Subject != null ? LookFrom(node, Subject.position, current) : current;
            bool cut = shownNode != Node || shownVersion != version;
            shownNode = Node;
            shownVersion = version;
            return Quaternion.Slerp(current, look, cut ? 1f : Smoothing.Step(TrackingSmoothing, deltaTime));
        }

        private static Quaternion LookFrom(Vector3 node, Vector3 target, Quaternion fallback)
        {
            Vector3 direction = target - node;
            return direction.sqrMagnitude < MinimumLookDistance * MinimumLookDistance ? fallback : Quaternion.LookRotation(direction, Vector3.up);
        }
    }
}
