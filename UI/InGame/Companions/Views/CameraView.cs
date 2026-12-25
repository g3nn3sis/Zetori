// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Feed;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Replay;
using Zetori.UI.Icons;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class CameraView : ICompanionView
    {
        private const string LiveTitle = "Live Now";
        private const string WindowTitle = "Game Window";
        private const string ReplayTitle = "Replay Shot";
        private const string StreamHint = "Show the camera tablet's view on your game window, so viewers see it.";
        private const string ShotHint = "Pick how the camera tablet films you.";
        private const string FilmHint = "Keep the tablet pointed at yourself. Film others from their player page.";
        private const string SaveHint = "Save where the tablet is now. Bring the tablet out first.";
        private const string SpotHint = "Move the tablet back to this spot.";
        private const string Waiting = "Turn on Stream to see your shot";
        private const int ShownSpots = 2;
        private const float PictureHeight = CompanionHeight.Chrome + CompanionHeight.Photo;
        private const float ControlsHeight = InGameMetrics.ButtonHeight * 2f + InGameMetrics.ActionHeight + InGameMetrics.RowGap * 3f;

        private readonly CameraFeed feed;
        private readonly Action film;
        private readonly Action saveSpot;
        private readonly List<(string Name, Action Go)> spots = new List<(string Name, Action Go)>(ShownSpots);
        private readonly (VrCameraMode Mode, string Name, IconGlyph Icon, Action Use)[] shots;
        private IReadOnlyList<(string Name, Pose Pose)>? readFrom;
        private int readCount = -1;

        internal CameraView(CameraFeed feed)
        {
            this.feed = feed;
            film = ToggleFilming;
            saveSpot = SaveSpot;
            shots = new[]
            {
                Shot(VrCameraMode.FirstPerson, "First", IconGlyph.Person),
                Shot(VrCameraMode.ThirdPerson, "Third", IconGlyph.People),
                Shot(VrCameraMode.Follower, "Follow", IconGlyph.Route),
                Shot(VrCameraMode.Handheld, "Hand", IconGlyph.Camcorder)
            };
        }

        private static bool Streaming => CameraManager.mode == CameraMode.Camera;

        public float Height => ReplaySession.IsReplaying ? PictureHeight : PictureHeight + ControlsHeight;

        public void Draw(InGameSurface surface)
        {
            bool replaying = ReplaySession.IsReplaying;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(replaying ? ReplayTitle : Streaming ? LiveTitle : WindowTitle, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo(feed.Show, CameraFeed.Aspect, Waiting);
            if (replaying) return;
            bool stream = surface.Toggle("Stream", Streaming);
            surface.Hint(StreamHint);
            if (stream != Streaming) CameraManager.mode = stream ? CameraMode.Camera : CameraMode.Default;
            DrawShots(surface);
            DrawSpots(surface);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
        }

        private void DrawShots(InGameSurface surface)
        {
            using (surface.Row())
            {
                foreach ((VrCameraMode mode, string name, IconGlyph icon, Action use) in shots)
                {
                    surface.Action(name, (int)icon, use, Streaming && CasterConfig.VrMode.Value == mode, Streaming);
                    surface.Hint(ShotHint);
                }
            }
        }

        private void DrawSpots(InGameSurface surface)
        {
            ReadSpots();
            using (surface.Row())
            {
                surface.Button(VrCameraDirector.IsFilming(NetworkedPlayerManager.LocalRig) ? "Stop" : "Me", film);
                surface.Hint(FilmHint);
                surface.Button("Save", saveSpot, VrCameraDirector.TabletPose.HasValue);
                surface.Hint(SaveHint);
                foreach ((string name, Action go) in spots)
                {
                    surface.Button(name, go, Streaming);
                    surface.Hint(SpotHint);
                }
            }
        }

        private void ReadSpots()
        {
            IReadOnlyList<(string Name, Pose Pose)> all = CameraSpots.All;
            if (ReferenceEquals(all, readFrom) && all.Count == readCount) return;
            readFrom = all;
            readCount = all.Count;
            spots.Clear();
            for (int i = Mathf.Max(0, all.Count - ShownSpots); i < all.Count; i++)
            {
                Pose pose = all[i].Pose;
                spots.Add((all[i].Name, () => VrCameraDirector.PlaceTablet(pose)));
            }
        }

        private static (VrCameraMode Mode, string Name, IconGlyph Icon, Action Use) Shot(VrCameraMode mode, string name, IconGlyph icon) =>
            (mode, name, icon, () => CasterConfig.VrMode.Value = mode);

        private static void ToggleFilming()
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local == null) return;
            if (VrCameraDirector.IsFilming(local)) VrCameraDirector.StopFilming();
            else VrCameraDirector.Film(local);
        }

        private static void SaveSpot()
        {
            if (VrCameraDirector.TabletPose is Pose pose) CameraSpots.Add(pose);
        }
    }
}
