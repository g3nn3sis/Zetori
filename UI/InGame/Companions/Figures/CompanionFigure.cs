// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Player.Rig;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.InGame.Interaction;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class CompanionFigure : IDisposable
    {
        private const float UnitsTall = 1.3f;
        private const float FeetBelowBody = 0.62f;
        private const float StandGap = 0.004f;
        private const float StandForward = -0.006f;
        private const float TouchRadius = 0.42f;
        private const float TouchHeight = 1.15f;
        private const float PreviewHalfWidth = 0.38f;
        private const float PreviewLift = 0.6f;
        private const float TurnSmoothTime = 0.6f;
        private const float PopStiffness = 170f;
        private const float PopDamping = 13f;
        private const float LeastPop = 0.02f;
        private const float WaveReach = 0.55f;

        private static readonly Vector3 RaisedUpperArm = new Vector3(0.85f, 0.35f, 0.25f).normalized;

        private readonly Transform stand;
        private readonly RigDouble copy;
        private readonly FigureSpin spin = new FigureSpin();
        private readonly FigureWave wave = new FigureWave();
        private Transform? shown;
        private Spring pop;
        private float facing;
        private float facingSpeed;
        private Vector3? touchedAt;
        private bool touchedLeft;

        internal CompanionFigure(Transform panelRoot, string name)
        {
            stand = new GameObject(name).transform;
            stand.SetParent(panelRoot, false);
            copy = new RigDouble(stand);
            stand.gameObject.SetActive(false);
        }

        private bool Visible => stand.gameObject.activeSelf;

        internal void Greet() => wave.Start();

        internal void Twirl() => spin.Twirl();

        internal void UseArm(Transform? upper, Transform? lower, Transform? hand) => copy.UseArm(upper, lower, hand);

        internal void SetHiddenFromView(bool hidden) => copy.SetHiddenFromView(hidden);

        internal void Show(Transform body, float scale, IReadOnlyList<GameObject>? attachments, FigureMount mount, float openness, float deltaTime)
        {
            float bodyFacing = FacingOf(body);
            if (!Visible || body != shown)
            {
                shown = body;
                facing = bodyFacing;
                facingSpeed = 0f;
                spin.Reset();
                pop.Snap(0f);
                stand.gameObject.SetActive(true);
            }
            facing = Mathf.SmoothDampAngle(facing, bodyFacing, ref facingSpeed, TurnSmoothTime, Mathf.Infinity, deltaTime);
            pop.Step(1f, deltaTime, PopStiffness, PopDamping);
            spin.Step(deltaTime);
            wave.Step(deltaTime);
            float size = mount.Height / UnitsTall * Mathf.Max(LeastPop, pop.Value * openness);
            stand.localPosition = mount.Position + mount.Rotation * new Vector3(0f, StandGap, StandForward);
            stand.localRotation = mount.Rotation * Quaternion.Euler(0f, 180f + spin.Degrees, 0f);
            stand.localScale = Vector3.one * size;
            copy.Root.localPosition = Vector3.up * FeetBelowBody;
            var raisedForearm = new Vector3(0.15f + wave.Swing * WaveReach, 1f, 0.2f);
            copy.Follow(body, scale, facing, attachments, wave.Weight, RaisedUpperArm, raisedForearm);
        }

        internal void Touch(GorillaTagger tagger, HandGrip grip, float deltaTime)
        {
            if (!Visible) return;
            OfferToPreview();
            if (!TryTouch(grip.Left, grip, out Vector3 point) && !TryTouch(grip.Right, grip, out point))
            {
                touchedAt = null;
                return;
            }
            if (touchedAt is { } previous) spin.Drag(point.x - previous.x, TouchRadius, deltaTime);
            else InGameTouch.Pulse(tagger, touchedLeft, InGameTouch.TapStrength, InGameTouch.TapSeconds);
            touchedAt = point;
        }

        private void OfferToPreview()
        {
            float size = stand.lossyScale.x;
            Quaternion facing = stand.rotation * Quaternion.Euler(0f, 180f - spin.Degrees, 0f);
            var halfSize = new Vector2(PreviewHalfWidth, TouchHeight * 0.5f) * size;
            VrPreview.Offer(new PreviewTarget(stand.position + stand.up * halfSize.y, facing, halfSize, PreviewLift * size, 0f, false));
        }

        private bool TryTouch(VrHand hand, HandGrip grip, out Vector3 point)
        {
            Vector3 offset = Quaternion.Euler(0f, 180f + spin.Degrees, 0f) * stand.InverseTransformPoint(hand.Finger.position);
            point = offset;
            if (hand == grip.Holder || offset.y < 0f || offset.y > TouchHeight || offset.x * offset.x + offset.z * offset.z > TouchRadius * TouchRadius) return false;
            touchedLeft = hand.IsLeft;
            return true;
        }

        internal void Hide()
        {
            if (!Visible) return;
            touchedAt = null;
            shown = null;
            wave.Stop();
            copy.Hide();
            stand.gameObject.SetActive(false);
        }

        private static float FacingOf(Transform body)
        {
            Vector3 forward = body.forward;
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        public void Dispose()
        {
            copy.Dispose();
            if (stand != null) UnityEngine.Object.Destroy(stand.gameObject);
        }
    }
}
