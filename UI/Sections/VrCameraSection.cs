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

namespace Zetori.UI.Sections
{
    internal static class VrCameraSection
    {
        private const float MinimumFieldOfView = 10f;
        private const float MaximumFieldOfView = 130f;

        internal static void Draw(IControlSurface surface)
        {
            bool streaming = CameraManager.mode == CameraMode.Camera;
            if (surface.Toggle("Stream From Camera", streaming) != streaming) CameraManager.mode = streaming ? CameraMode.Default : CameraMode.Camera;
            surface.Hint("Show the VR camera tablet's view as the spectator camera.");
            surface.Label($"Shot: {DisplayNames.Humanize(CasterConfig.VrMode.Value.ToString())}");
            using (surface.Row())
            {
                ShotButton(surface, "First", VrCameraMode.FirstPerson);
                ShotButton(surface, "Third", VrCameraMode.ThirdPerson);
            }
            using (surface.Row())
            {
                ShotButton(surface, "Follow", VrCameraMode.Follower);
                ShotButton(surface, "Hand", VrCameraMode.Handheld);
            }
            CasterConfig.VrFirstPersonCosmetics.Value = surface.Toggle("First Person Cosmetics", CasterConfig.VrFirstPersonCosmetics.Value);
            surface.Hint(CasterConfig.VrFirstPersonCosmetics);
            CasterConfig.VrRollLock.Value = surface.Toggle("Roll Lock", CasterConfig.VrRollLock.Value);
            surface.Hint(CasterConfig.VrRollLock);
            CasterConfig.VrSmoothing.Value = surface.Toggle("Smooth Camera", CasterConfig.VrSmoothing.Value);
            surface.Hint(CasterConfig.VrSmoothing);
            CameraManager.fieldOfView = surface.Slider("Field Of View", CameraManager.fieldOfView, MinimumFieldOfView, MaximumFieldOfView, "F0", "°");
            surface.Hint(CasterConfig.FieldOfView);
            surface.Label("With Stream From Camera on, double press right primary to bring out the camera tablet.");
            DrawFilming(surface);
            if (surface.Fold("Spots")) surface.Indented(() => DrawSpots(surface));
        }

        private static void DrawFilming(IControlSurface surface)
        {
            VRRig? subject = VrCameraDirector.Subject;
            surface.Label($"Filming: {(subject != null ? TagManagerControl.NameOf(subject.Creator) : "Nobody")}");
            using (surface.Row())
            {
                surface.Button("Film Me", FilmLocal, !VrCameraDirector.IsFilming(NetworkedPlayerManager.LocalRig));
                surface.Hint("Point the tablet camera at yourself.");
                surface.Button("Stop Filming", VrCameraDirector.StopFilming, subject != null);
                surface.Hint("Stop pointing the tablet camera at a player.");
            }
            surface.Label("A Hand shot tablet you let go of turns to keep the filmed player in frame. Film other players from their player page.");
        }

        private static void DrawSpots(IControlSurface surface)
        {
            surface.Button("Save Spot", SaveSpot, VrCameraDirector.TabletPose.HasValue);
            surface.Hint("Save the tablet's position and angle. You can also grip a side bar and tap SAVE SPOT on the tablet with your free hand.");
            IReadOnlyList<(string Name, Pose Pose)> spots = CameraSpots.All;
            if (spots.Count == 0)
            {
                surface.Label("Grip a side bar, aim the tablet and tap SAVE SPOT on it. Tap a saved spot here to bring the tablet back there.");
                return;
            }
            for (int i = 0; i < spots.Count; i++)
            {
                int index = i;
                (string name, Pose pose) = spots[i];
                using (surface.Row())
                {
                    surface.Button(name, () => VrCameraDirector.PlaceTablet(pose));
                    surface.Hint("Put the tablet back at this spot.");
                    surface.Button("x", () => surface.Confirm("Remove Spot", $"{name} is removed from your saved camera spots. This can't be undone.", () => CameraSpots.Remove(index)));
                    surface.Hint("Remove this saved spot.");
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

        private static void ShotButton(IControlSurface surface, string label, VrCameraMode mode)
        {
            surface.Button(label, () => CasterConfig.VrMode.Value = mode, CasterConfig.VrMode.Value != mode);
            surface.Hint(CasterConfig.VrMode);
        }
    }
}
