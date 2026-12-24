// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Transitions
{
    internal sealed class TransitionStage : IDisposable
    {
        private const float CutDistance = 60f;
        private const float CloseEnough = 0.01f;

        private readonly TransitionBlend blend = new TransitionBlend();
        private readonly ShotSmoother smoother = new ShotSmoother();
        private readonly ClearanceSmoother clearance = new ClearanceSmoother();
        private readonly FadeCurtain curtain = new FadeCurtain();
        private CameraShot shown;
        private CameraShot posed;
        private TransitionKey key;
        private bool running;

        private static TransitionSettings Settings => CasterConfig.Transitions;

        internal static bool Wanted => Settings.Enabled.Value || Settings.AvoidWalls.Value;

        internal bool Changes(TransitionKey next) => running && Settings.Enabled.Value && !next.Equals(key);

        internal void Reset()
        {
            blend.Cancel();
            smoother.Reset();
            clearance.Reset();
            curtain.Show(0f);
            running = false;
        }

        internal void Restore(CameraWrapper camera)
        {
            if (running) camera.SetPose(posed.Position.ToVector3(), posed.Rotation.ToQuaternion());
        }

        internal void Apply(CameraWrapper camera, TransitionKey next, Vector3? pivot, float deltaTime)
        {
            var target = new CameraShot(
                camera.Transform.position.ToFloat3(), camera.Transform.rotation.ToFloatQuaternion(), camera.Camera.fieldOfView);
            CameraShot output = Settings.Enabled.Value ? Blended(target, next, deltaTime) : Unblended(target);
            key = next;
            posed = target;
            if (Settings.AvoidWalls.Value && pivot is { } centre) output = InFrontOfWalls(output, centre.ToFloat3(), deltaTime);
            else clearance.Reset();
            shown = output;
            running = true;
            camera.SetPose(output.Position.ToVector3(), output.Rotation.ToQuaternion());
            camera.Camera.fieldOfView = output.FieldOfView;
        }

        public void Dispose() => curtain.Dispose();

        private CameraShot Unblended(CameraShot target)
        {
            blend.Cancel();
            smoother.Reset();
            curtain.Show(0f);
            return target;
        }

        private CameraShot Blended(CameraShot target, TransitionKey next, float deltaTime)
        {
            if (running && !next.Equals(key)) Begin(target);
            CameraShot output = blend.Advance(target, deltaTime);
            curtain.Show(blend.FadeOpacity);
            return smoother.Step(
                output, Settings.PositionSmoothing.Value, Settings.RotationSmoothing.Value, Settings.ZoomSmoothing.Value, deltaTime);
        }

        private void Begin(CameraShot target)
        {
            bool tooFar = Float3.Distance(shown.Position, target.Position) > CutDistance;
            TransitionStyle style = tooFar && Settings.Style.Value != TransitionStyle.Fade ? TransitionStyle.Cut : Settings.Style.Value;
            blend.Begin(shown, style, Settings.Duration.Value);
            if (style == TransitionStyle.Cut || tooFar) smoother.Reset();
        }

        private CameraShot InFrontOfWalls(CameraShot shot, Float3 pivot, float deltaTime)
        {
            Float3 arm = shot.Position - pivot;
            float length = arm.Length;
            if (length < CloseEnough) return shot;
            Float3 direction = arm * (1f / length);
            bool blocked = Physics.SphereCast(
                pivot.ToVector3(), Settings.WallDistance.Value, direction.ToVector3(), out RaycastHit hit, length,
                GTPlayer.LocomotionEnabledLayers, QueryTriggerInteraction.Ignore);
            float allowed = clearance.Step(length, blocked ? hit.distance : null, 0f, Settings.ReturnTime.Value, deltaTime);
            return new CameraShot(pivot + direction * allowed, shot.Rotation, shot.FieldOfView);
        }
    }
}
