// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Webs;
using UnityEngine;

namespace Zetori.GameCamera.Modes
{
    internal static class WebCamera
    {
        private static readonly List<WebSubject> subjects = new List<WebSubject>();
        private static readonly WebTracking tracking = new WebTracking();
        private static bool flying;

        internal static bool Editing { get; private set; }
        internal static int ActiveNode => tracking.Node;
        internal static Vector3? SubjectPosition => tracking.Subject != null ? tracking.Subject.position : (Vector3?)null;
        internal static bool Dynamic { get => CasterConfig.WebDynamic.Value; set => CasterConfig.WebDynamic.Value = value; }

        internal static void SetEditing(bool editing)
        {
            Editing = editing;
            if (editing) CameraManager.UseWeb();
        }

        internal static void Exit()
        {
            Editing = false;
            StopFlying();
            tracking.Forget();
        }

        internal static void NextNode() => StepNode(1);

        internal static void PreviousNode() => StepNode(-1);

        internal static void Run(CameraWrapper camera)
        {
            CameraWeb.Sync();
            if (Editing)
            {
                Edit(camera);
                return;
            }
            StopFlying();
            IReadOnlyList<Vector3> nodes = CameraWeb.Nodes;
            if (nodes.Count == 0) return;
            tracking.Node = Mathf.Clamp(tracking.Node, 0, nodes.Count - 1);
            WebSubjects.Collect(subjects);
            if (Dynamic) tracking.FollowAction(nodes, subjects, Time.time);
            else ReadNodeKeys();
            Vector3 node = nodes[tracking.Node];
            camera.SetPose(node, tracking.Watch(node, subjects, camera.Transform.rotation, CameraWeb.Version, Time.deltaTime));
        }

        private static void Edit(CameraWrapper camera)
        {
            if (!flying)
            {
                FreecamCamera.Enter(camera);
                flying = true;
            }
            tracking.Hide();
            FreecamCamera.Run(camera);
            Vector3 position = camera.Transform.position;
            if (CasterConfig.KeyPressed(CasterConfig.WebPlaceNodeKey)) CameraWeb.Add(position);
            if (CasterConfig.KeyPressed(CasterConfig.WebRemoveNodeKey)) CameraWeb.RemoveNearest(position);
        }

        private static void StopFlying()
        {
            if (!flying) return;
            FreecamCamera.Exit();
            flying = false;
        }

        private static void ReadNodeKeys()
        {
            if (CasterConfig.KeyPressed(CasterConfig.WebNextNodeKey)) NextNode();
            if (CasterConfig.KeyPressed(CasterConfig.WebPreviousNodeKey)) PreviousNode();
        }

        private static void StepNode(int direction)
        {
            int count = CameraWeb.Nodes.Count;
            if (count == 0) return;
            tracking.Node = ((Mathf.Min(tracking.Node, count - 1) + direction) % count + count) % count;
        }
    }
}
