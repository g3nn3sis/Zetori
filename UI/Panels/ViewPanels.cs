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
using Zetori.UI.Panels.Controls;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal static class ViewPanels
    {
        private static readonly SavedPositionControls savedPositions = new SavedPositionControls();

        private static readonly PresetList<float> miniMapSizes = new PresetList<float>(("Small", 260f), ("Medium", 380f), ("Large", 520f));

        internal static void DrawCamera(IPanelSurface panel)
        {
            panel.Label($"Mode: {(CameraManager.mode == CameraMode.Camera ? "VR Camera" : CameraManager.mode.ToString())}");
            using (panel.Row())
            {
                panel.Button("Default", () => CameraManager.mode = CameraMode.Default, CameraManager.mode != CameraMode.Default);
                panel.Hint("Show your own first person view.");
                panel.Button("Spectator", () => CameraManager.mode = CameraMode.Spectator, CameraManager.mode != CameraMode.Spectator);
                panel.Hint("Follow the selected player. Number keys and the bracket keys pick who.");
            }
            using (panel.Row())
            {
                if (!VrCameraRig.HeadsetActive)
                {
                    panel.Button("Freecam", () => CameraManager.mode = CameraMode.Freecam, CameraManager.mode != CameraMode.Freecam);
                    panel.Hint("Fly the camera on its own: hold right mouse to look around and use the fly keys.");
                }
                panel.Button("Web", () => CameraManager.mode = CameraMode.Web, CameraManager.mode != CameraMode.Web);
                panel.Hint("Watch from the camera web's fixed spots, set up in the Camera Web panel.");
            }
            if (VrCameraRig.HeadsetActive)
            {
                panel.Button("Camera Tablet", () => CameraManager.mode = CameraMode.Camera, CameraManager.mode != CameraMode.Camera);
                panel.Hint("Show the in-game VR camera tablet's view.");
            }
            DrawCameraSettings(panel);
        }

        private static void DrawCameraSettings(IPanelSurface panel)
        {
            DrawView(panel);
            DrawSpectator(panel);
        }

        internal static void DrawView(IPanelSurface panel)
        {
            DrawLens(panel);
            TransitionControls.Draw(panel);
        }

        internal static void DrawSpectator(IPanelSurface panel)
        {
            if (panel.Fold("Follow")) panel.Indented(() => DrawFollow(panel));
            if (panel.Fold("Orbit")) panel.Indented(() => DrawOrbit(panel));
            if (panel.Fold("Smoothing")) panel.Indented(() => DrawSmoothing(panel));
        }

        internal static void DrawAngle(IPanelSurface panel)
        {
            if (CameraManager.ActiveMode == CameraMode.Spectator)
            {
                bool orbiting = CasterConfig.HeadDistance.Value > 0;
                using (panel.Row())
                {
                    OptionButton.Draw(panel, "First Person", !orbiting, () => CasterConfig.HeadDistance.Value = 0f);
                    panel.Hint("Put the camera in the spectated player's head.");
                    OptionButton.Draw(panel, "Orbit", orbiting, () => CasterConfig.HeadDistance.Value = Mathf.Max(0.5f, CasterConfig.HeadDistance.Value));
                    panel.Hint("Pull the camera back to orbit the spectated player.");
                }
                CasterConfig.HeadDistance.Value = panel.Slider("Head Distance", CasterConfig.HeadDistance.Value, 0f, 0.99f);
                panel.Hint(CasterConfig.HeadDistance);
            }
            else if (CameraManager.ActiveMode == CameraMode.Freecam)
            {
                CasterConfig.FreecamMovementSpeed.Value = panel.Slider("Movement Speed", CasterConfig.FreecamMovementSpeed.Value, 1f, 50f, "F1", " m/s");
                panel.Hint(CasterConfig.FreecamMovementSpeed);
            }
            CameraManager.fieldOfView = panel.Slider("Field Of View", CameraManager.fieldOfView, 10f, 130f, "F0", "°");
            panel.Hint(CasterConfig.FieldOfView);
            SetupPanels.DrawListener(panel);
        }

        private static void DrawLens(IPanelSurface panel)
        {
            CameraManager.fieldOfView = panel.Slider("Field Of View", CameraManager.fieldOfView, 10f, 130f, "F0", "°");
            panel.Hint(CasterConfig.FieldOfView);
            using (panel.Row())
            {
                panel.Button("FOV 60", () => CameraManager.fieldOfView = 60f);
                panel.Hint(CasterConfig.FieldOfView);
                panel.Button("FOV 90", () => CameraManager.fieldOfView = 90f);
                panel.Hint(CasterConfig.FieldOfView);
                panel.Button("FOV 110", () => CameraManager.fieldOfView = 110f);
                panel.Hint(CasterConfig.FieldOfView);
            }
            CameraManager.nearClipPlane = panel.Slider("Near Clip", CameraManager.nearClipPlane, 0.01f, 0.99f);
            panel.Hint(CasterConfig.NearClipPlane);
            NetworkedPlayerManager.BodyLerping = panel.Slider("Rig Interpolation", NetworkedPlayerManager.BodyLerping, 0.1f, 2.5f, "F2", "x");
            panel.Hint(CasterConfig.BodyLerping);
        }

        private static void DrawFollow(IPanelSurface panel)
        {
            CasterConfig.HeadDistance.Value = panel.Slider("Head Distance", CasterConfig.HeadDistance.Value, 0f, 0.99f);
            panel.Hint(CasterConfig.HeadDistance);
            using (panel.Row())
            {
                panel.Button("First Person", () => CasterConfig.HeadDistance.Value = 0f);
                panel.Hint("Put the camera in the spectated player's head.");
                panel.Button("Orbit", () => CasterConfig.HeadDistance.Value = Mathf.Max(0.5f, CasterConfig.HeadDistance.Value));
                panel.Hint("Pull the camera back to orbit the spectated player.");
            }
        }

        private static readonly (OrbitPart Part, string Label)[] OrbitParts =
        {
            (OrbitPart.Body, "Body"),
            (OrbitPart.Head, "Head")
        };

        private static void DrawOrbit(IPanelSurface panel)
        {
            using (panel.Row())
            {
                foreach ((OrbitPart part, string label) in OrbitParts)
                {
                    OptionButton.Draw(panel, label, CasterConfig.OrbitFollows.Value == part, () => CasterConfig.OrbitFollows.Value = part);
                    panel.Hint(CasterConfig.OrbitFollows);
                }
            }
            CasterConfig.OrbitSpeed.Value = panel.Slider("Orbit Speed", CasterConfig.OrbitSpeed.Value, 10f, 600f, "F0", "°/s");
            panel.Hint(CasterConfig.OrbitSpeed);
            panel.Button("Reset Orbit", SpectatorCamera.ResetOrbit);
            panel.Hint(CasterConfig.OrbitResetKey);
            TransitionControls.DrawWalls(panel);
        }

        private static void DrawSmoothing(IPanelSurface panel)
        {
            CasterConfig.PositionSmoothing.Value = panel.Slider("Position Smoothing", CasterConfig.PositionSmoothing.Value, 0f, CasterConfig.MaximumPositionSmoothing);
            panel.Hint(CasterConfig.PositionSmoothing);
            CasterConfig.RotationSmoothing.Value = panel.Slider("Rotation Smoothing", CasterConfig.RotationSmoothing.Value, 0f, CasterConfig.MaximumRotationSmoothing);
            panel.Hint(CasterConfig.RotationSmoothing);
        }

        internal static void DrawWasd(IPanelSurface panel)
        {
            DrawFlight(panel);
            DrawVrTabletButton(panel);
            if (panel.Fold("VR Preview")) panel.Indented(() => DrawVrPreview(panel));
        }

        internal static void DrawPreview(IPanelSurface panel)
        {
            DrawVrPreview(panel);
            DrawVrTabletButton(panel);
        }

        internal static void DrawFlight(IPanelSurface panel)
        {
            if (CameraManager.mode == CameraMode.Freecam) panel.Label("WASD is off in Freecam mode");
            else if (CameraManager.mode == CameraMode.Web && WebCamera.Editing) panel.Label("WASD is off while editing a camera web");
            else
            {
                GorillaController.wasd = panel.Toggle("WASD", GorillaController.wasd);
                panel.Hint(CasterConfig.Wasd);
            }
            GorillaController.mouseClick = panel.Toggle("Mouse Click", GorillaController.mouseClick);
            panel.Hint(CasterConfig.MouseClick);
            DrawFlightSpeeds(panel);
        }

        internal static void DrawFreecam(IPanelSurface panel)
        {
            DrawFreecamFlight(panel);
            savedPositions.Draw(panel);
        }

        internal static void DrawFreecamFlight(IPanelSurface panel)
        {
            if (CameraManager.ActiveMode != CameraMode.Freecam) panel.Label("Camera is not in Freecam mode");
            CasterConfig.FreecamMovementSpeed.Value = panel.Slider("Movement Speed", CasterConfig.FreecamMovementSpeed.Value, 1f, 50f, "F1", " m/s");
            panel.Hint(CasterConfig.FreecamMovementSpeed);
            CasterConfig.FreecamRotationSensitivity.Value = panel.Slider("Rotation Sensitivity", CasterConfig.FreecamRotationSensitivity.Value, 0.05f, 2f);
            panel.Hint(CasterConfig.FreecamRotationSensitivity);
            panel.Button("Teleport Here", TeleportToFreecam, CanTeleportToFreecam);
            panel.Hint("Move your own player to where the freecam is.");
        }

        private static bool CanTeleportToFreecam => CameraManager.ActiveMode == CameraMode.Freecam && FreecamCamera.Active && RigTeleport.Allowed;

        private static void TeleportToFreecam() => RigTeleport.HeadTo(FreecamCamera.Position, FreecamCamera.Rotation);

        internal static void DrawMiniMap(IPanelSurface panel)
        {
            MiniMap.enabled = panel.Toggle("MiniMap", MiniMap.enabled);
            panel.Hint(CasterConfig.MiniMapEnabled);
            MiniMap.draggable = panel.Toggle("Draggable", MiniMap.draggable);
            panel.Hint(CasterConfig.MiniMapDraggable);
            PositionPicker.Draw(panel, HudSlot.MiniMap);
            bool advanced = CasterConfig.AdvancedMode.Value;
            if (advanced)
            {
                MiniMap.miniMapSize = Mathf.Round(panel.Slider("Size", MiniMap.miniMapSize, 100f, 520f, "F0", " px"));
                panel.Hint(CasterConfig.MiniMapSize);
            }
            else PresetControls.DrawSetting(panel, "Size", miniMapSizes, CasterConfig.MiniMapSize);
            MiniMap.cameraHeight = panel.Slider("Camera Height", MiniMap.cameraHeight, 1f, 50f, "F0", " m");
            panel.Hint(CasterConfig.MiniMapHeight);
            panel.Button("Reset Position", MiniMap.ResetPosition);
            panel.Hint("Put the minimap back in its corner.");
            if (advanced) HudEditButton.Draw(panel);
            else SimpleOverlayControls.DrawMove(panel);
        }

        private static void DrawVrTabletButton(IPanelSurface panel)
        {
            if (VrCameraRig.HeadsetActive) return;
            panel.Button("VR Tablet", VrPreview.TogglePanel);
            panel.Hint(CasterConfig.VrPreviewPanelKey);
        }

        private static void DrawVrPreview(IPanelSurface panel)
        {
            if (VrCameraRig.HeadsetActive)
            {
                panel.Label("Take the headset off to use this.");
                return;
            }
            if (panel.Toggle("VR Preview", VrPreview.Active) != VrPreview.Active) VrPreview.Toggle();
            panel.Hint(CasterConfig.VrPreviewKey);
            panel.Button("Camera Tablet", VrPreview.ToggleCamera);
            panel.Hint(CasterConfig.VrPreviewCameraKey);
            panel.Label("Click to press. Drag a side handle to move a tablet and scroll to bring it nearer or further. Hold right mouse with WASD on to look around and fly.");
        }

        private static void DrawFlightSpeeds(IPanelSurface panel)
        {
            GorillaController.MovementSpeed = panel.Slider("Movement Speed", GorillaController.MovementSpeed, 5f, 35f, "F1", " m/s");
            panel.Hint(CasterConfig.MovementSpeed);
            GorillaController.MouseSensitivity = panel.Slider("Mouse Sensitivity", GorillaController.MouseSensitivity, 0.05f, 2f);
            panel.Hint(CasterConfig.MouseSpeed);
        }
    }
}
