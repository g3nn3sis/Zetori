// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Hud.Layout;
using Zetori.Hud.Overlays;
using Zetori.Player;
using Zetori.Player.Movement;
using Zetori.UI.Sections.Controls;
using UnityEngine;

namespace Zetori.UI.Sections
{
    internal static class ViewSections
    {
        private static readonly PresetList<float> miniMapSizes = new PresetList<float>(("Small", 260f), ("Medium", 380f), ("Large", 520f));

        internal static void DrawCamera(IControlSurface surface)
        {
            surface.Label($"Mode: {(CameraManager.mode == CameraMode.Camera ? "VR Camera" : CameraManager.mode.ToString())}");
            using (surface.Row())
            {
                surface.Button("Default", () => CameraManager.mode = CameraMode.Default, CameraManager.mode != CameraMode.Default);
                surface.Hint("Show your own first person view.");
                surface.Button("Spectator", () => CameraManager.mode = CameraMode.Spectator, CameraManager.mode != CameraMode.Spectator);
                surface.Hint("Follow the selected player. Number keys and the bracket keys pick who.");
            }
            using (surface.Row())
            {
                if (!VrCameraRig.HeadsetActive)
                {
                    surface.Button("Freecam", () => CameraManager.mode = CameraMode.Freecam, CameraManager.mode != CameraMode.Freecam);
                    surface.Hint("Fly the camera on its own: hold right mouse to look around and use the fly keys.");
                }
                surface.Button("Web", () => CameraManager.mode = CameraMode.Web, CameraManager.mode != CameraMode.Web);
                surface.Hint("Watch from the camera web's fixed spots, set up on the Camera page of the app.");
            }
            if (VrCameraRig.HeadsetActive)
            {
                surface.Button("Camera Tablet", () => CameraManager.mode = CameraMode.Camera, CameraManager.mode != CameraMode.Camera);
                surface.Hint("Show the in-game VR camera tablet's view.");
            }
            DrawCameraSettings(surface);
        }

        private static void DrawCameraSettings(IControlSurface surface)
        {
            DrawView(surface);
            DrawSpectator(surface);
        }

        internal static void DrawView(IControlSurface surface)
        {
            DrawLens(surface);
            TransitionControls.Draw(surface);
        }

        internal static void DrawSpectator(IControlSurface surface)
        {
            if (surface.Fold("Follow")) surface.Indented(() => DrawFollow(surface));
            if (surface.Fold("Orbit")) surface.Indented(() => DrawOrbit(surface));
            if (surface.Fold("Smoothing")) surface.Indented(() => DrawSmoothing(surface));
        }

        private static void DrawLens(IControlSurface surface)
        {
            CameraManager.fieldOfView = surface.Slider("Field Of View", CameraManager.fieldOfView, 10f, 130f, "F0", "°");
            surface.Hint(CasterConfig.FieldOfView);
            using (surface.Row())
            {
                surface.Button("FOV 60", () => CameraManager.fieldOfView = 60f);
                surface.Hint(CasterConfig.FieldOfView);
                surface.Button("FOV 90", () => CameraManager.fieldOfView = 90f);
                surface.Hint(CasterConfig.FieldOfView);
                surface.Button("FOV 110", () => CameraManager.fieldOfView = 110f);
                surface.Hint(CasterConfig.FieldOfView);
            }
            CameraManager.nearClipPlane = surface.Slider("Near Clip", CameraManager.nearClipPlane, 0.01f, 0.99f);
            surface.Hint(CasterConfig.NearClipPlane);
            NetworkedPlayerManager.BodyLerping = surface.Slider("Rig Interpolation", NetworkedPlayerManager.BodyLerping, 0.1f, 2.5f, "F2", "x");
            surface.Hint(CasterConfig.BodyLerping);
        }

        private static void DrawFollow(IControlSurface surface)
        {
            CasterConfig.HeadDistance.Value = surface.Slider("Head Distance", CasterConfig.HeadDistance.Value, 0f, 0.99f);
            surface.Hint(CasterConfig.HeadDistance);
            using (surface.Row())
            {
                surface.Button("First Person", () => CasterConfig.HeadDistance.Value = 0f);
                surface.Hint("Put the camera in the spectated player's head.");
                surface.Button("Orbit", () => CasterConfig.HeadDistance.Value = Mathf.Max(0.5f, CasterConfig.HeadDistance.Value));
                surface.Hint("Pull the camera back to orbit the spectated player.");
            }
        }

        private static readonly (OrbitPart Part, string Label)[] OrbitParts =
        {
            (OrbitPart.Body, "Body"),
            (OrbitPart.Head, "Head")
        };

        private static void DrawOrbit(IControlSurface surface)
        {
            using (surface.Row())
            {
                foreach ((OrbitPart part, string label) in OrbitParts)
                {
                    OptionButton.Draw(surface, label, CasterConfig.OrbitFollows.Value == part, () => CasterConfig.OrbitFollows.Value = part);
                    surface.Hint(CasterConfig.OrbitFollows);
                }
            }
            CasterConfig.OrbitSpeed.Value = surface.Slider("Orbit Speed", CasterConfig.OrbitSpeed.Value, 10f, 600f, "F0", "°/s");
            surface.Hint(CasterConfig.OrbitSpeed);
            surface.Button("Reset Orbit", SpectatorCamera.ResetOrbit);
            surface.Hint(CasterConfig.OrbitResetKey);
            TransitionControls.DrawWalls(surface);
        }

        private static void DrawSmoothing(IControlSurface surface)
        {
            CasterConfig.PositionSmoothing.Value = surface.Slider("Position Smoothing", CasterConfig.PositionSmoothing.Value, 0f, CasterConfig.MaximumPositionSmoothing);
            surface.Hint(CasterConfig.PositionSmoothing);
            CasterConfig.RotationSmoothing.Value = surface.Slider("Rotation Smoothing", CasterConfig.RotationSmoothing.Value, 0f, CasterConfig.MaximumRotationSmoothing);
            surface.Hint(CasterConfig.RotationSmoothing);
        }

        internal static void DrawPreview(IControlSurface surface)
        {
            DrawVrPreview(surface);
            DrawVrTabletButton(surface);
        }

        internal static void DrawFlight(IControlSurface surface)
        {
            if (CameraManager.mode == CameraMode.Freecam) surface.Label("WASD is off in Freecam mode");
            else if (CameraManager.mode == CameraMode.Web && WebCamera.Editing) surface.Label("WASD is off while editing a camera web");
            else
            {
                GorillaController.wasd = surface.Toggle("WASD", GorillaController.wasd);
                surface.Hint(CasterConfig.Wasd);
            }
            GorillaController.mouseClick = surface.Toggle("Mouse Click", GorillaController.mouseClick);
            surface.Hint(CasterConfig.MouseClick);
            DrawFlightSpeeds(surface);
        }

        internal static void DrawFreecamFlight(IControlSurface surface)
        {
            if (CameraManager.ActiveMode != CameraMode.Freecam) surface.Label("Camera is not in Freecam mode");
            CasterConfig.FreecamMovementSpeed.Value = surface.Slider("Movement Speed", CasterConfig.FreecamMovementSpeed.Value, 1f, 50f, "F1", " m/s");
            surface.Hint(CasterConfig.FreecamMovementSpeed);
            CasterConfig.FreecamRotationSensitivity.Value = surface.Slider("Rotation Sensitivity", CasterConfig.FreecamRotationSensitivity.Value, 0.05f, 2f);
            surface.Hint(CasterConfig.FreecamRotationSensitivity);
            surface.Button("Teleport Here", TeleportToFreecam, CanTeleportToFreecam);
            surface.Hint("Move your own player to where the freecam is.");
        }

        private static bool CanTeleportToFreecam => CameraManager.ActiveMode == CameraMode.Freecam && FreecamCamera.Active && RigTeleport.Allowed;

        private static void TeleportToFreecam() => RigTeleport.HeadTo(FreecamCamera.Position, FreecamCamera.Rotation);

        internal static void DrawMiniMap(IControlSurface surface)
        {
            MiniMap.enabled = surface.Toggle("MiniMap", MiniMap.enabled);
            surface.Hint(CasterConfig.MiniMapEnabled);
            MiniMap.draggable = surface.Toggle("Draggable", MiniMap.draggable);
            surface.Hint(CasterConfig.MiniMapDraggable);
            PositionPicker.Draw(surface, HudSlot.MiniMap);
            bool advanced = CasterConfig.AdvancedMode.Value;
            if (advanced)
            {
                MiniMap.miniMapSize = Mathf.Round(surface.Slider("Size", MiniMap.miniMapSize, 100f, 520f, "F0", " px"));
                surface.Hint(CasterConfig.MiniMapSize);
            }
            else PresetControls.DrawSetting(surface, "Size", miniMapSizes, CasterConfig.MiniMapSize);
            MiniMap.cameraHeight = surface.Slider("Camera Height", MiniMap.cameraHeight, 1f, 50f, "F0", " m");
            surface.Hint(CasterConfig.MiniMapHeight);
            surface.Button("Reset Position", MiniMap.ResetPosition);
            surface.Hint("Put the minimap back in its corner.");
            if (advanced) HudEditButton.Draw(surface);
            else SimpleOverlayControls.DrawMove(surface);
        }

        private static void DrawVrTabletButton(IControlSurface surface)
        {
            if (VrCameraRig.HeadsetActive) return;
            surface.Button("VR Tablet", VrPreview.TogglePanel);
            surface.Hint(CasterConfig.VrPreviewPanelKey);
        }

        private static void DrawVrPreview(IControlSurface surface)
        {
            if (VrCameraRig.HeadsetActive)
            {
                surface.Label("Take the headset off to use this.");
                return;
            }
            if (surface.Toggle("VR Preview", VrPreview.Active) != VrPreview.Active) VrPreview.Toggle();
            surface.Hint(CasterConfig.VrPreviewKey);
            surface.Button("Camera Tablet", VrPreview.ToggleCamera);
            surface.Hint(CasterConfig.VrPreviewCameraKey);
            surface.Label("Click to press. Drag a side handle to move a tablet and scroll to bring it nearer or further. Hold right mouse with WASD on to look around and fly.");
        }

        private static void DrawFlightSpeeds(IControlSurface surface)
        {
            GorillaController.MovementSpeed = surface.Slider("Movement Speed", GorillaController.MovementSpeed, 5f, 35f, "F1", " m/s");
            surface.Hint(CasterConfig.MovementSpeed);
            GorillaController.MouseSensitivity = surface.Slider("Mouse Sensitivity", GorillaController.MouseSensitivity, 0.05f, 2f);
            surface.Hint(CasterConfig.MouseSpeed);
        }
    }
}
