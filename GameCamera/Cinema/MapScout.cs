// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Player;
using Zetori.Player.Movement;
using Zetori.Shared;
using Zetori.UI.Loading;

namespace Zetori.GameCamera.Cinema
{
    internal sealed class MapScout : ObjectComponent
    {
        private const float CheckSeconds = 0.25f;
        private const float RetrySeconds = 2f;
        private const float OutOfRange = 90f;
        private const float HurriedMilliseconds = 2f;
        private const float RelaxedMilliseconds = 0.5f;
        private const int MostMapsKept = 16;
        private const int LeastKept = 2;

        private static MapScout? instance;

        private readonly ShotScout scout = new ShotScout();
        private readonly Dictionary<int, CinemaShot[]> kept = new Dictionary<int, CinemaShot[]>();
        private readonly List<Vector3> starts = new List<Vector3>();
        private readonly CinemaShot[] spare = new CinemaShot[1];
        private Vector3 scoutedFrom;
        private int map;
        private float nextCheck;
        private float retryAt;
        private bool saved = true;

        internal static int Version { get; private set; }

        internal static bool Finished => instance == null || instance.scout.Finished;

        internal static IReadOnlyList<CinemaShot> Shots => instance != null ? instance.Found() : Array.Empty<CinemaShot>();

        internal static bool Stands(in CinemaShot shot) => instance != null && instance.scout.Stands(shot);

        private static bool Wanted => CasterConfig.App.Active && CasterConfig.App.MapCamera.Value && !VrCameraRig.HeadsetActive && !PictureClock.Paced && !LoadingScreen.Showing;

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        internal void Update()
        {
            if (!Wanted || GTPlayer.Instance is not { } player || player.mainCamera == null) return;
            try { Follow(player.mainCamera.transform.position, Time.unscaledTime); }
            catch (Exception e) { Log.ExceptionOnce("map-scout", e, "Looking for camera angles in the map failed"); }
        }

        private void Follow(Vector3 viewer, float now)
        {
            if (now >= nextCheck)
            {
                nextCheck = now + CheckSeconds;
                Check(viewer, now);
            }
            if (!scout.Finished) scout.Step(scout.Shots.Count == 0 ? HurriedMilliseconds : RelaxedMilliseconds);
            else if (!saved) Keep(now);
        }

        private void Check(Vector3 viewer, float now)
        {
            int layers = GTPlayer.LocomotionEnabledLayers, loaded = MapOf(ZoneManagement.instance);
            if (layers == 0) return;
            bool moved = loaded != map, strayed = (viewer - scoutedFrom).sqrMagnitude > OutOfRange * OutOfRange;
            bool barren = scout.Finished && scout.Shots.Count == 0 && now >= retryAt;
            if (!moved && !strayed && !barren) return;
            map = loaded;
            scoutedFrom = viewer;
            Version++;
            saved = false;
            if (moved && kept.TryGetValue(map, out CinemaShot[] known))
            {
                scout.Reuse(known, layers);
                if (scout.Shots.Count >= LeastKept) return;
            }
            GatherStarts(viewer);
            scout.Begin(starts, layers);
        }

        private void GatherStarts(Vector3 viewer)
        {
            starts.Clear();
            starts.Add(viewer);
            foreach (VRRig rig in VRRigCache.ActiveRigs)
                if (rig != null && LiveRoom.IsRemote(rig)) starts.Add(rig.transform.position);
            if (LaunchSpawn.Captured && (LaunchSpawn.Head - viewer).sqrMagnitude < OutOfRange * OutOfRange) starts.Add(LaunchSpawn.Head);
        }

        private void Keep(float now)
        {
            saved = true;
            retryAt = now + RetrySeconds;
            if (scout.Shots.Count < LeastKept) return;
            if (kept.Count >= MostMapsKept) kept.Clear();
            kept[map] = scout.Shots.ToArray();
        }

        private IReadOnlyList<CinemaShot> Found()
        {
            if (scout.Shots.Count > 0) return scout.Shots;
            if (!scout.Finished || scout.Spare is not { } shot) return Array.Empty<CinemaShot>();
            spare[0] = shot;
            return spare;
        }

        private static int MapOf(ZoneManagement? zones)
        {
            int mark = 17 * 31 + SceneManager.loadedSceneCount;
            if (zones == null) return mark;
            foreach (GTZone zone in zones.activeZones) mark = mark * 31 + (int)zone;
            return mark;
        }

        protected override void OnDestroy()
        {
            if (instance == this) instance = null;
            base.OnDestroy();
        }
    }
}
