// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.GameCamera.Modes;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared;
using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Bookmarks
{
    internal static class SavedPositions
    {
        private static BookmarkList? list;

        internal static BookmarkList List => list ??= Load();

        internal static void Add(string name)
        {
            CameraWrapper? output = CameraManager.camera;
            if (output == null || !output.IsAlive) return;
            var view = new CameraShot(output.Transform.position.ToFloat3(), output.Transform.rotation.ToFloatQuaternion(), CameraManager.ShotFieldOfView);
            if (List.Add(name, view) != null) Save();
        }

        internal static void Remove(CameraBookmark bookmark)
        {
            if (List.Remove(bookmark)) Save();
        }

        internal static void GoTo(CameraBookmark bookmark)
        {
            FreecamCamera.MoveTo(bookmark.Shot.Position.ToVector3(), bookmark.Shot.Rotation.ToQuaternion());
            CameraManager.fieldOfView = bookmark.Shot.FieldOfView;
            if (ReplaySession.Player is ReplayPlayer replay) replay.Camera = CameraMode.Freecam;
            else CameraManager.mode = CameraMode.Freecam;
        }

        private static BookmarkList Load()
        {
            try
            {
                return File.Exists(DataFolders.CameraPositions) ? BookmarkList.Parse(File.ReadAllLines(DataFolders.CameraPositions)) : new BookmarkList();
            }
            catch (Exception e)
            {
                Log.Exception(e, "Loading the saved camera positions failed");
                return new BookmarkList();
            }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(DataFolders.Root);
                AtomicFile.WriteAllLines(DataFolders.CameraPositions, List.ToLines());
            }
            catch (Exception e) { Log.Exception(e, "Saving the camera positions failed"); }
        }
    }
}
