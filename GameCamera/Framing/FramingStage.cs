// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;

namespace Zetori.GameCamera.Framing
{
    internal sealed class FramingStage : IDisposable
    {
        private const string HexPrefix = "#";
        private const float MinimumDepth = 0.2f;
        private const float SensorHeight = 24f;

        private readonly FramingView view = new FramingView();
        private readonly SubjectFollow follow = new SubjectFollow();
        private readonly LetterboxAnimation letterbox = new LetterboxAnimation();
        private Camera? lensed;
        private bool wasPhysical;
        private Vector2 sensor;
        private Vector2 shift;
        private Camera.GateFitMode gateFit;

        private static FramingSettings Framing => CasterConfig.Framing;

        private static LetterboxSettings Letterbox => CasterConfig.Letterbox;

        internal static void ReadKeys()
        {
            if (CasterConfig.KeyPressed(Framing.ToggleKey)) Framing.Enabled.Value = !Framing.Enabled.Value;
            if (CasterConfig.KeyPressed(Letterbox.ToggleKey)) Letterbox.Enabled.Value = !Letterbox.Enabled.Value;
            if (!CasterConfig.KeyPressed(Framing.GuideKey)) return;
            bool show = !(Framing.Thirds.Value || Framing.Centre.Value);
            Framing.Thirds.Value = show;
            Framing.Centre.Value = show;
        }

        internal void Apply(CameraWrapper output, Vector3? subject, float deltaTime)
        {
            Camera camera = output.Camera;
            float windowAspect = camera.pixelHeight > 0 ? (float)camera.pixelWidth / camera.pixelHeight : 16f / 9f;
            float duration = Letterbox.Easing.Value == Transitions.TransitionStyle.Cut ? 0f : Letterbox.Duration.Value;
            PictureLayout layout = Compose(camera, windowAspect, subject, deltaTime, duration);
            bool guided = Framing.Thirds.Value || Framing.Centre.Value || Framing.SafeZone.Value != SafeZonePreset.Off;
            if (!Framing.Enabled.Value && letterbox.Hidden && !guided)
            {
                view.Hide();
                return;
            }
            view.Draw(layout.Frame, layout.Darkening, layout.BarShare, layout.BarColor);
            view.DrawGuides(
                layout.Frame, Framing.Thirds.Value, Framing.Centre.Value,
                Framing.SafeZone.Value == SafeZonePreset.Off ? null : Framing.Inset.Within(layout.Frame),
                Parsed(Framing.GuideColor.Value, Color.white, Framing.GuideOpacity.Value));
        }

        internal PictureLayout Compose(Camera camera, float windowAspect, Vector3? subject, float deltaTime, float letterboxDuration)
        {
            letterbox.Step(Letterbox.Enabled.Value, letterboxDuration, deltaTime);
            if (!Framing.Enabled.Value) Release();
            FrameRect frame = Framing.Enabled.Value ? Frame(camera, windowAspect, subject, deltaTime) : FrameRect.Full;
            float frameAspect = windowAspect * frame.Width / frame.Height;
            return new PictureLayout(
                frame, Framing.Enabled.Value ? Framing.Darkening.Value : 0f,
                Letterbox.BarShare(frameAspect) * letterbox.Openness(Letterbox.Easing.Value),
                Parsed(Letterbox.Color.Value, Color.black, Letterbox.Opacity.Value));
        }

        internal void Reset()
        {
            Release();
            follow.Reset();
            view.Hide();
        }

        public void Dispose()
        {
            Release();
            view.Dispose();
        }

        private FrameRect Frame(Camera camera, float windowAspect, Vector3? subject, float deltaTime)
        {
            float fieldOfView = camera.fieldOfView;
            float target = Framing.Ratio(windowAspect);
            FramingMode mode = Framing.Mode.Value;
            float scale = Framing.Scale.Value;
            Vector2 offset = new Vector2(Framing.OffsetX.Value, Framing.OffsetY.Value);
            if (Framing.FollowSubject.Value && subject is { } position)
            {
                Vector3 local = camera.transform.InverseTransformPoint(position);
                if (local.z > MinimumDepth)
                    follow.Step(
                        FramingSolver.OffsetToCentre(fieldOfView, windowAspect, target, mode, scale, local.x / local.z, horizontal: true),
                        FramingSolver.OffsetToCentre(fieldOfView, windowAspect, target, mode, scale, local.y / local.z, horizontal: false),
                        Framing.FollowDamping.Value, deltaTime);
                offset += new Vector2(follow.X, follow.Y);
            }
            else follow.Reset();
            FramingSolution solved = FramingSolver.Solve(fieldOfView, windowAspect, target, mode, scale, offset.x, offset.y);
            Lens(camera, solved.Window);
            return solved.Frame;
        }

        private void Lens(Camera camera, FrameLens lens)
        {
            if (lensed != camera)
            {
                Release();
                lensed = camera;
                wasPhysical = camera.usePhysicalProperties;
                sensor = camera.sensorSize;
                shift = camera.lensShift;
                gateFit = camera.gateFit;
            }
            float fieldOfView = lens.FieldOfView;
            camera.usePhysicalProperties = true;
            camera.gateFit = Camera.GateFitMode.None;
            camera.sensorSize = new Vector2(SensorHeight * lens.Aspect, SensorHeight);
            camera.lensShift = new Vector2(lens.ShiftX, lens.ShiftY);
            camera.fieldOfView = fieldOfView;
        }

        private void Release()
        {
            if (lensed == null)
            {
                lensed = null;
                return;
            }
            float fieldOfView = lensed.fieldOfView;
            lensed.lensShift = shift;
            lensed.sensorSize = sensor;
            lensed.gateFit = gateFit;
            lensed.usePhysicalProperties = wasPhysical;
            lensed.fieldOfView = fieldOfView;
            lensed = null;
        }

        private static Color Parsed(string hex, Color fallback, float opacity)
        {
            Color color = ColorUtility.TryParseHtmlString(HexPrefix + hex, out Color parsed) ? parsed : fallback;
            color.a = opacity;
            return color;
        }
    }
}
