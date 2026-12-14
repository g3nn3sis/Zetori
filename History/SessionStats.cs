// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.Base;
using Zetori.History.Profile;
using Zetori.Player;
using Zetori.TagManager;

namespace Zetori.History
{
    internal sealed class SessionStats : ObjectComponent
    {
        private const float SpeedWindow = 0.25f;
        private const float TeleportDistance = 5f;
        private const float MaximumPlausibleSpeed = 40f;
        private const float CheckpointSeconds = 60f;

        private static string ProfilePath => Path.Combine(DataFolders.Root, "Profile.bin");
        private static DateTime startedUtc;
        private static float nextCheckpoint = CheckpointSeconds;
        private static Task? saving;
        private static bool loaded;
        private static bool checkpointPending;

        internal static PlayHistory History { get; private set; } = new PlayHistory();
        internal static bool ProfileUnavailable { get; private set; }
        internal static bool ClearFailed { get; private set; }
        internal static SessionRecord Current => new SessionRecord(startedUtc, RoomSeconds, TagsMade, TimesTagged, Distance, LongestRun, TopSpeed);

        private string room = string.Empty;
        private bool? wasTagged;
        private Vector3? lastPosition;
        private bool anyoneWasTagged;
        private static float windowDistance;
        private static float windowTime;

        internal static float RoomSeconds { get; private set; }
        internal static int RoomsJoined { get; private set; }
        internal static int TagsMade { get; private set; }
        internal static int TimesTagged { get; private set; }
        internal static float CurrentRun { get; private set; }
        internal static float LongestRun { get; private set; }
        internal static float Distance { get; private set; }
        internal static float TopSpeed { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            try
            {
                History = PlayHistory.Load(ProfilePath);
                loaded = true;
            }
            catch (Exception e)
            {
                ProfileUnavailable = true;
                Log.Exception(e, "Loading profile failed. The existing file will be preserved");
            }
        }

        protected override void OnApplicationQuit()
        {
            FinishSave();
            Checkpoint();
            FinishSave();
        }

        private static void FinishSave()
        {
            if (saving == null) return;
            try
            {
                saving.GetAwaiter().GetResult();
                ProfileUnavailable = false;
            }
            catch (Exception e)
            {
                ProfileUnavailable = true;
                Log.ExceptionOnce("profile-save", e, "Saving profile failed");
            }
            saving = null;
        }

        private static void Checkpoint()
        {
            if (!loaded) return;
            checkpointPending = saving != null;
            if (checkpointPending) return;
            PlayHistory snapshot = History.WithSession(Current);
            if (snapshot.Recent.Count == 0) return;
            string path = ProfilePath;
            saving = Task.Run(() => snapshot.Save(path));
        }

        internal static void CountTag() => TagsMade++;

        internal static void Reset()
        {
            History = History.WithSession(Current);
            ResetCounters();
            Checkpoint();
        }

        internal static void ClearProfile()
        {
            FinishSave();
            try
            {
                History = PlayHistory.Clear(ProfilePath);
            }
            catch (Exception e)
            {
                ClearFailed = true;
                Log.Exception(e, "Clearing local profile failed");
                return;
            }
            checkpointPending = false;
            ClearFailed = false;
            ProfileUnavailable = false;
            loaded = true;
            ResetCounters();
        }

        private static void ResetCounters()
        {
            RoomSeconds = 0f;
            nextCheckpoint = CheckpointSeconds;
            RoomsJoined = PhotonNetwork.InRoom ? 1 : 0;
            TagsMade = 0;
            TimesTagged = 0;
            CurrentRun = 0f;
            LongestRun = 0f;
            Distance = 0f;
            TopSpeed = 0f;
            PlayerHistory.ResetSession();
            windowDistance = 0f;
            windowTime = 0f;
        }

        internal void Update()
        {
            try
            {
                float deltaTime = Time.unscaledDeltaTime;
                if (saving != null && saving.IsCompleted)
                {
                    FinishSave();
                    if (checkpointPending) Checkpoint();
                }
                if (!TrackRoom(deltaTime)) return;
                TrackMovement(deltaTime);
                TrackTags(deltaTime);
                if (RoomSeconds >= nextCheckpoint)
                {
                    nextCheckpoint = RoomSeconds + CheckpointSeconds;
                    Checkpoint();
                }
            }
            catch (Exception e) { Log.ExceptionOnce("session-stats", e, "Counting session stats failed"); }
        }

        private bool TrackRoom(float deltaTime)
        {
            string current = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : string.Empty;
            if (current != room)
            {
                if (room.Length > 0) Checkpoint();
                room = current;
                if (current.Length > 0) RoomsJoined++;
                CurrentRun = 0f;
                lastPosition = null;
                wasTagged = null;
                anyoneWasTagged = false;
            }
            if (current.Length == 0) return false;
            if (RoomSeconds == 0f) startedUtc = DateTime.UtcNow;
            RoomSeconds += deltaTime;
            return true;
        }

        private void TrackMovement(float deltaTime)
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local == null) return;
            Vector3 position = local.transform.position;
            if (lastPosition is Vector3 previous)
            {
                float moved = Vector3.Distance(previous, position);
                if (moved < TeleportDistance)
                {
                    Distance += moved;
                    windowDistance += moved;
                    windowTime += deltaTime;
                }
            }
            lastPosition = position;
            if (windowTime < SpeedWindow) return;
            float speed = windowDistance / windowTime;
            if (speed <= MaximumPlausibleSpeed) TopSpeed = Mathf.Max(TopSpeed, speed);
            windowDistance = 0f;
            windowTime = 0f;
        }

        private void TrackTags(float deltaTime)
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local == null) return;
            bool tagged = TagManagerControl.IsTagged(local);
            if (tagged && wasTagged == false) BecomeTagged();
            wasTagged = tagged;
            bool anyoneTagged = TagManagerControl.AnyoneTagged;
            if (anyoneTagged && !anyoneWasTagged) CurrentRun = 0f;
            anyoneWasTagged = anyoneTagged;
            if (!tagged && anyoneTagged) Run(deltaTime);
        }

        private static void BecomeTagged()
        {
            TimesTagged++;
            CurrentRun = 0f;
        }

        private static void Run(float deltaTime)
        {
            CurrentRun += deltaTime;
            LongestRun = Mathf.Max(LongestRun, CurrentRun);
        }
    }
}
