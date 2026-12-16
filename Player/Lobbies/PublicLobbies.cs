// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaGameModes;
using GorillaNetworking;
using GorillaTagScripts;
using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base;
using Zetori.Replay;
using Zetori.UI.Loading;
using Zetori.UI.Toasts;

namespace Zetori.Player.Lobbies
{
    internal sealed class PublicLobbies : ObjectComponent
    {
        private const string Unavailable = "Public matchmaking is unavailable.";
        private const string MapUnavailable = "No public entrance loaded for this map.";
        private const float MessageSeconds = 6f;
        private static LobbyRequest? request;
        private static Task? leaving;
        private static bool subscribed;
        private static GameModeType requestedMode;
        private static string message = string.Empty;
        private static float messageUntil;

        internal static bool Busy => request != null;

        internal static bool CanHop => LiveRoom.Current is { IsVisible: true } && Blocker == null;

        internal static string Status => Busy || Time.unscaledTime < messageUntil ? message : string.Empty;

        internal static string? Blocker => Busy ? message : JoinBlocker;

        private static string? JoinBlocker
        {
            get
            {
                if (ReplaySession.IsReplaying || ReplaySession.IsLoading) return "Close the replay to join.";
                if (AutoRefController.Enabled) return "Disable AutoRef before switching rooms.";
                if (LiveRoom.Current is { IsVisible: false }) return "Leave the private room first.";
                NetworkSystem? network = NetworkSystem.Instance;
                if (LoadingScreen.Showing || network == null || network.WrongVersion || PhotonNetworkController.Instance == null
                    || !PhotonNetworkController.Instance.isActiveAndEnabled || GorillaComputer.instance == null
                    || GorillaComputer.instance.currentGameMode == null || FriendshipGroupDetection.Instance == null) return Unavailable;
                if (network.groupJoinInProgress || FriendshipGroupDetection.Instance.IsInParty) return "Leave the party to join solo.";
                if (network.netState != (network.InRoom ? NetSystemState.InGame : NetSystemState.Idle)) return "Waiting for the connection.";
                return null;
            }
        }

        internal static bool IsPublicMap(GorillaNetworkJoinTrigger? trigger) =>
            trigger != null && !trigger.isSubsOnly && trigger.zone != GTZone.none && trigger.zone != GTZone.ranked
            && !string.IsNullOrEmpty(trigger.networkZone) && trigger != PhotonNetworkController.Instance?.privateTrigger;

        internal static string? MapBlocker(GorillaNetworkJoinTrigger? trigger)
        {
            if (trigger == null || !IsPublicMap(trigger) || !trigger.isActiveAndEnabled || trigger.myCollider == null
                || trigger.myCollider.myAllowedMapsToJoin == null || !trigger.myCollider.myAllowedMapsToJoin.Contains(trigger.networkZone))
                return MapUnavailable;
            VRRig? rig = VRRig.LocalRig;
            if (rig == null || rig.zoneEntity == null) return Unavailable;
            GroupJoinZoneAB required = trigger.groupJoinRequiredZonesAB;
            if (required == default || required.HasAnyFlag(rig.zoneEntity.GroupZone)) return null;
            GorillaFriendCollider? area = GorillaComputer.instance.friendJoinCollider;
            if (area != null && rig.Creator != null && area.playerIDsCurrentlyTouching.Contains(rig.Creator.UserId)
                && area.myAllowedMapsToJoin != null && area.myAllowedMapsToJoin.Contains(trigger.networkZone)) return null;
            return "Move to this map's entrance to join.";
        }

        internal static void Hop()
        {
            if (!CanHop) return;
            try
            {
                string current = NetworkSystem.Instance.GameModeString;
                GameModeString? mode = GameModeString.FromString(current);
                if (mode == null || !Enum.TryParse(mode.gameType, true, out GameModeType gameType))
                {
                    Finish(Unavailable);
                    return;
                }
                Begin(GorillaComputer.instance.GetJoinTriggerForZone(mode.zone), gameType, current);
            }
            catch (Exception e) { Fail(e); }
        }

        internal static void Join(GorillaNetworkJoinTrigger trigger, GameModeType mode)
        {
            if (Blocker != null) return;
            try { Begin(trigger, mode, null); }
            catch (Exception e) { Fail(e); }
        }

        private static void Begin(GorillaNetworkJoinTrigger? trigger, GameModeType mode, string? current)
        {
            string? problem = MapBlocker(trigger);
            if (problem != null || trigger == null)
            {
                Finish(problem ?? MapUnavailable);
                return;
            }
            string? destination = WithMode(trigger, mode, false);
            if (destination == null)
            {
                Finish("This mode is unavailable on this map.");
                return;
            }
            if (current != null && current != destination)
            {
                Finish("Restore the room's queue and Super setting to hop.");
                return;
            }
            requestedMode = mode;
            subscribed = current != null && LiveRoom.Current?.CustomProperties["fan_club"] as string == "true";
            request = new LobbyRequest(LiveRoom.Name, destination, Time.unscaledTime);
            message = "Joining public lobby...";
            if (LiveRoom.Current != null) leaving = NetworkSystem.Instance.ReturnToSinglePlayer();
        }

        private static string? WithMode(GorillaNetworkJoinTrigger trigger, GameModeType mode, bool join)
        {
            GorillaComputer computer = GorillaComputer.instance;
            string previous = computer.currentGameMode.Value;
            string selected = mode.ToString();
            try
            {
                if (previous != selected) computer.SetGameModeWithoutButton(selected);
                if (LobbySelection.BaseMode(trigger.GetDesiredGameModeType()) != LobbySelection.BaseMode(mode)) return null;
                string destination = trigger.GetFullDesiredGameModeString();
                if (join && request?.Destination == destination)
                {
                    if (subscribed) trigger.SubsPublicJoin();
                    else trigger.OnBoxTriggered();
                }
                return destination;
            }
            finally
            {
                if (previous != selected) computer.SetGameModeWithoutButton(previous);
            }
        }

        internal void Update()
        {
            if (request == null) return;
            try { Tick(request); }
            catch (Exception e) { Fail(e); }
        }

        private static void Tick(LobbyRequest pending)
        {
            if (leaving?.IsFaulted == true) throw leaving.Exception!;
            NetworkSystem? network = NetworkSystem.Instance;
            if (network == null || leaving?.IsCanceled == true)
            {
                Finish(Unavailable);
                return;
            }
            bool connected = network.netState == NetSystemState.InGame && LiveRoom.Current != null;
            bool idle = network.netState == NetSystemState.Idle && leaving?.IsCompleted != false && !network.InRoom;
            switch (pending.Advance(Time.unscaledTime, idle, connected ? LiveRoom.Name : string.Empty, connected ? network.GameModeString : string.Empty))
            {
                case LobbyRequest.Action.Join:
                    JoinWhenReady(pending);
                    break;
                case LobbyRequest.Action.Joined:
                    Finish("Joined public lobby.", true);
                    break;
                case LobbyRequest.Action.SameRoom:
                    Finish("Matchmaking returned the same lobby.");
                    break;
                case LobbyRequest.Action.TimedOut:
                    Finish("Matchmaking timed out. Check your connection.");
                    break;
                case LobbyRequest.Action.OtherRoom:
                    Finish("A different room was joined.");
                    break;
                case LobbyRequest.Action.Failed:
                    Finish("The game didn't accept this join.");
                    break;
            }
        }

        private static void JoinWhenReady(LobbyRequest pending)
        {
            if (JoinBlocker is string blocker)
            {
                Finish(blocker);
                return;
            }
            GorillaNetworkJoinTrigger? trigger = GorillaComputer.instance.GetJoinTriggerFromFullGameModeString(pending.Destination);
            string? problem = MapBlocker(trigger);
            if (trigger == null || problem != null)
            {
                Finish(problem ?? MapUnavailable);
                return;
            }
            if (WithMode(trigger, requestedMode, true) != pending.Destination)
                Finish("Map or mode changed while leaving.");
        }

        private static void Fail(Exception error)
        {
            Log.Exception(error, "Joining a public lobby failed");
            Finish(Unavailable);
        }

        private static void Finish(string text, bool success = false)
        {
            request = null;
            leaving = null;
            message = text;
            messageUntil = Time.unscaledTime + MessageSeconds;
            if (!success) Toast.Show(ToastTopic.Room, text, ToastKind.Warning);
        }

        protected override void OnShutdown()
        {
            request = null;
            leaving = null;
            message = string.Empty;
        }
    }
}
