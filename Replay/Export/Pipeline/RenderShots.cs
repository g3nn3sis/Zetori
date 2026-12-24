// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Webs;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderShots
    {
        private readonly CameraSource source;
        private readonly ReplayPlayer replay;
        private readonly PathEvaluator? path;
        private readonly Vector3[] webNodes;
        private readonly WebTracking web = new WebTracking();
        private readonly List<WebSubject> subjects = new List<WebSubject>();
        private readonly ReplayPuppet? followed;
        private Pose pose = new Pose(Vector3.zero, Quaternion.identity);
        private float fieldOfView;

        internal RenderShots(RenderJob job, ReplayPlayer replay)
        {
            source = job.Camera;
            this.replay = replay;
            fieldOfView = source.FieldOfView;
            if (source.Kind == CameraSourceKind.NamedPath && job.Capture.Path() is { } track) path = new PathEvaluator(track);
            webNodes = job.Capture.WebNodes.Select(node => node.ToVector3()).ToArray();
            if (webNodes.Length > 0) web.Node = Mathf.Clamp(source.Node, 0, webNodes.Length - 1);
            if (source.FollowsActor) followed = replay.Puppets.FirstOrDefault(puppet => puppet.Actor.Id == source.ActorId);
        }

        internal Vector3? Subject { get; private set; }

        internal void Place(Camera camera, float replayTime, float outputTime, float deltaTime, bool cut)
        {
            switch (source.Kind)
            {
                case CameraSourceKind.Freecam:
                    pose = new Pose(source.Shot.Position.ToVector3(), source.Shot.Rotation.ToQuaternion());
                    fieldOfView = source.Shot.FieldOfView;
                    break;
                case CameraSourceKind.CameraWeb:
                    Watch(outputTime, deltaTime, cut);
                    break;
                case CameraSourceKind.NamedPath:
                    Travel(replayTime);
                    break;
                default:
                    Follow(deltaTime, cut);
                    break;
            }
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            camera.fieldOfView = fieldOfView;
        }

        private void Follow(float deltaTime, bool cut)
        {
            if (followed == null || !followed.Visible) return;
            float distance = source.Kind == CameraSourceKind.FirstPerson ? 0f : source.Distance;
            Pose desired = SpectatorCamera.Orbit(followed.Body, followed.Eyes, distance, source.Yaw, source.Pitch);
            pose = distance <= 0f ? desired : SpectatorCamera.Approach(pose, desired, cut, deltaTime);
            Subject = followed.Eyes.position;
        }

        private void Watch(float outputTime, float deltaTime, bool cut)
        {
            if (webNodes.Length == 0) return;
            WebSubjects.Collect(subjects);
            if (cut) web.Restart();
            if (WebCamera.Dynamic) web.FollowAction(webNodes, subjects, outputTime);
            Vector3 node = webNodes[web.Node];
            pose = new Pose(node, web.Watch(node, subjects, pose.rotation, 0, deltaTime));
            Subject = web.Subject != null ? web.Subject.position : (Vector3?)null;
        }

        private void Travel(float replayTime)
        {
            if (path == null || !path.TryEvaluate(replayTime, replay.HeadOf, out CameraShot shot)) return;
            pose = new Pose(shot.Position.ToVector3(), shot.Rotation.ToQuaternion());
            fieldOfView = shot.FieldOfView;
        }
    }
}
