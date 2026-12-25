// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Shared;
using Zetori.TagManager;

namespace Zetori.UI.Panels
{
    internal static class VrCameraPanel
    {
        private const float MinimumFieldOfView = 10f;
        private const float MaximumFieldOfView = 130f;

        internal static void Draw(IPanelSurface panel)
        {
            bool streaming = CameraManager.mode == CameraMode.Camera;
            if (panel.Toggle("Stream From Camera", streaming) != streaming) CameraManager.mode = streaming ? CameraMode.Default : CameraMode.Camera;
            panel.Hint("Show the VR camera tablet's view as the spectator camera.");
            panel.Label($"Shot: {DisplayNames.Humanize(CasterConfig.VrMode.Value.ToString())}");
            using (panel.Row())
            {
                ShotButton(panel, "First", VrCameraMode.FirstPerson);
                ShotButton(panel, "Third", VrCameraMode.ThirdPerson);
            }
            using (panel.Row())
            {
                ShotButton(panel, "Follow", VrCameraMode.Follower);
                ShotButton(panel, "Hand", VrCameraMode.Handheld);
            }
            if (CasterConfig.AdvancedMode.Value) DrawTuning(panel);
            CameraManager.fieldOfView = panel.Slider("Field Of View", CameraManager.fieldOfView, MinimumFieldOfView, MaximumFieldOfView, "F0", "°");
            panel.Hint(CasterConfig.FieldOfView);
            panel.Label("With Stream From Camera on, double press right primary to bring out the camera tablet.");
            DrawFilming(panel);
            if (panel.Fold("Spots")) panel.Indented(() => DrawSpots(panel));
        }

        private static void DrawTuning(IPanelSurface panel)
        {
            CasterConfig.VrFirstPersonCosmetics.Value = panel.Toggle("First Person Cosmetics", CasterConfig.VrFirstPersonCosmetics.Value);
            panel.Hint(CasterConfig.VrFirstPersonCosmetics);
            CasterConfig.VrRollLock.Value = panel.Toggle("Roll Lock", CasterConfig.VrRollLock.Value);
            panel.Hint(CasterConfig.VrRollLock);
            CasterConfig.VrSmoothing.Value = panel.Toggle("Smooth Camera", CasterConfig.VrSmoothing.Value);
            panel.Hint(CasterConfig.VrSmoothing);
        }

        private static void DrawFilming(IPanelSurface panel)
        {
            VRRig? subject = VrCameraDirector.Subject;
            panel.Label($"Filming: {(subject != null ? TagManagerControl.NameOf(subject.Creator) : "Nobody")}");
            using (panel.Row())
            {
                panel.Button("Film Me", FilmLocal, !VrCameraDirector.IsFilming(NetworkedPlayerManager.LocalRig));
                panel.Hint("Point the tablet camera at yourself.");
                panel.Button("Stop Filming", VrCameraDirector.StopFilming, subject != null);
                panel.Hint("Stop pointing the tablet camera at a player.");
            }
            panel.Label("A Hand shot tablet you let go of turns to keep the filmed player in frame. Film other players from their player page.");
        }

        private static void DrawSpots(IPanelSurface panel)
        {
            panel.Button("Save Spot", SaveSpot, VrCameraDirector.TabletPose.HasValue);
            panel.Hint("Save the tablet's position and angle. You can also grip a side bar and tap SAVE SPOT on the tablet with your free hand.");
            IReadOnlyList<(string Name, Pose Pose)> spots = CameraSpots.All;
            if (spots.Count == 0)
            {
                panel.Label("Grip a side bar, aim the tablet and tap SAVE SPOT on it. Tap a saved spot here to bring the tablet back there.");
                return;
            }
            for (int i = 0; i < spots.Count; i++)
            {
                int index = i;
                (string name, Pose pose) = spots[i];
                using (panel.Row())
                {
                    panel.Button(name, () => VrCameraDirector.PlaceTablet(pose));
                    panel.Hint("Put the tablet back at this spot.");
                    panel.Button("x", () => panel.Confirm("Remove Spot", $"{name} is removed from your saved camera spots. This can't be undone.", () => CameraSpots.Remove(index)));
                    panel.Hint("Remove this saved spot.");
                }
            }
        }

        private static void FilmLocal()
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) VrCameraDirector.Film(local);
        }

        private static void SaveSpot()
        {
            if (VrCameraDirector.TabletPose is Pose pose) CameraSpots.Add(pose);
        }

        internal static string Summary()
        {
            string shot = DisplayNames.Humanize(CasterConfig.VrMode.Value.ToString());
            return CameraManager.mode == CameraMode.Camera ? $"Live: {shot}" : shot;
        }

        private static void ShotButton(IPanelSurface panel, string label, VrCameraMode mode)
        {
            panel.Button(label, () => CasterConfig.VrMode.Value = mode, CasterConfig.VrMode.Value != mode);
            panel.Hint(CasterConfig.VrMode);
        }
    }
}
