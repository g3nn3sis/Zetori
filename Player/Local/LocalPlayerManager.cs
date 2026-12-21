// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player.Lobbies;
using Zetori.UI.Toasts;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;

namespace Zetori.Player.Local
{
    internal sealed class LocalPlayerManager : ObjectComponent
    {
        internal const int MaxNameLength = 12;
        private const int UncappedFrameRate = -1;
        private const string PublicJoinTriggerName = "JoinPublicRoom - Forest, Tree Exit";

        private static readonly HashSet<object> openMicHolders = new HashSet<object>();

        private int gameVSyncCount;
        private int gameFrameRate;
        private bool afkKickPending = true;

        internal static float Red { get => CasterConfig.PlayerRed.Value; set => CasterConfig.PlayerRed.Value = value; }
        internal static float Green { get => CasterConfig.PlayerGreen.Value; set => CasterConfig.PlayerGreen.Value = value; }
        internal static float Blue { get => CasterConfig.PlayerBlue.Value; set => CasterConfig.PlayerBlue.Value = value; }
        internal static bool microphoneStatus { get => CasterConfig.Microphone.Value; set => CasterConfig.Microphone.Value = value; }
        internal static bool ForceOpenMic => openMicHolders.Count > 0;
        internal static bool UserOpensMic => microphoneStatus || CasterConfig.KeyHeld(CasterConfig.PushToTalkKey);

        internal static void HoldOpenMic(object owner, bool hold)
        {
            if (hold) openMicHolders.Add(owner);
            else openMicHolders.Remove(owner);
        }

        internal void Start()
        {
            gameVSyncCount = QualitySettings.vSyncCount;
            ApplyVSync();
            WatchSetting(CasterConfig.DisableVSync, ApplyVSync);
            gameFrameRate = Application.targetFrameRate;
            WatchSetting(CasterConfig.UncapFps, RestoreFrameRate);
            WatchSetting(CasterConfig.DisableAfkKick, () => afkKickPending = true);
        }

        internal void Update()
        {
            if (afkKickPending) ApplyAfkKick();
            EnforceUncappedFrameRate();
            ApplyMicrophoneMode();
        }

        private void ApplyVSync() => QualitySettings.vSyncCount = CasterConfig.DisableVSync.Value ? 0 : gameVSyncCount;

        private static void EnforceUncappedFrameRate()
        {
            if (CasterConfig.UncapFps.Value && Application.targetFrameRate != UncappedFrameRate) Application.targetFrameRate = UncappedFrameRate;
        }

        private void RestoreFrameRate()
        {
            if (!CasterConfig.UncapFps.Value) Application.targetFrameRate = gameFrameRate;
        }

        private void ApplyAfkKick()
        {
            PhotonNetworkController? controller = PhotonNetworkController.Instance;
            if (controller == null) return;
            controller.disableAFKKick = CasterConfig.DisableAfkKick.Value;
            afkKickPending = false;
        }

        internal static void ApplyMicrophoneMode()
        {
            GorillaComputer? computer = GorillaComputer.instance;
            if (computer == null || !computer.isActiveAndEnabled) return;
            bool openMic = ForceOpenMic || UserOpensMic;
            string pttType = openMic ? "OPEN MIC" : "PUSH TO TALK";
            if (computer.pttType != pttType) computer.pttType = pttType;
        }

        internal static string NormalizeName(string name)
        {
            var builder = new System.Text.StringBuilder(MaxNameLength);
            foreach (char c in name.ToUpperInvariant())
            {
                if (builder.Length == MaxNameLength) break;
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) builder.Append(c);
            }
            return builder.ToString();
        }

        internal static void AttemptRoomJoin(string roomToJoin, JoinType joinType)
        {
            if (PublicLobbies.Busy) return;
            string room = NormalizeName(roomToJoin);
            if (room.Length == 0) return;
            string origin = LiveRoom.Name;
            NameScreening.RoomCodes.Submit(room, () =>
            {
                if (!PublicLobbies.Busy && LiveRoom.Name == origin) JoinScreenedRoom(room, joinType);
            });
        }

        private static void JoinScreenedRoom(string room, JoinType joinType)
        {
            try { PhotonNetworkController.Instance.AttemptToJoinSpecificRoomAsync(room, joinType, delegate { }); }
            catch (Exception e) { Log.Exception(e, $"Joining room {room} failed"); }
        }

        internal static void AttemptPublicRoomJoin(JoinType joinType, bool filterSubscribed = false)
        {
            try
            {
                GorillaNetworkJoinTrigger? trigger = FindJoinTrigger();
                if (trigger == null)
                {
                    Log.Warning("No public room join trigger is loaded on this map.");
                    return;
                }
                PhotonNetworkController.Instance.AttemptToJoinPublicRoom(trigger, joinType, filterSubscribed: filterSubscribed);
            }
            catch (Exception e) { Log.Exception(e, "Joining a public room failed"); }
        }

        private static GorillaNetworkJoinTrigger? FindJoinTrigger()
        {
            GameObject? forest = GameObject.Find(PublicJoinTriggerName);
            GorillaNetworkJoinTrigger? trigger = forest != null ? forest.GetComponent<GorillaNetworkJoinTrigger>() : null;
            if (trigger != null) return trigger;
            GorillaNetworkJoinTrigger[] loaded = UnityEngine.Object.FindObjectsByType<GorillaNetworkJoinTrigger>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            return loaded.Length > 0 ? loaded[0] : null;
        }

        internal static void LeaveRoom()
        {
            try { NetworkSystem.Instance.ReturnToSinglePlayer(); }
            catch (Exception e) { Log.Exception(e, "Leaving the room failed"); }
        }

        internal static void ChangeName(string requestedName)
        {
            string name = NormalizeName(requestedName);
            if (name.Length == 0 || GorillaComputer.instance == null) return;
            if (PhotonNetwork.LocalPlayer != null && PhotonNetwork.LocalPlayer.NickName == name) return;
            if (!CustomNamesAllowed)
            {
                Toast.Show(ToastTopic.Room, "Custom names are turned off in the game.", ToastKind.Warning);
                return;
            }
            NameScreening.PlayerNames.Submit(name, () => ApplyScreenedName(name));
        }

        private static bool CustomNamesAllowed =>
            GorillaComputer.instance.NametagsEnabled && KIDManager.HasPermissionToUseFeature(EKIDFeatures.Custom_Nametags);

        private static void ApplyScreenedName(string name)
        {
            try
            {
                GorillaComputer.instance.currentName = name;
                GorillaComputer.instance.savedName = name;
                NetworkSystem.Instance.SetMyNickName(name);
                GorillaComputer.instance.SetLocalNameTagText(name);
                PlayerPrefs.SetString("playerName", name);
                PlayerPrefs.Save();
                if (NetworkSystem.Instance.InRoom) SendAppearance(GorillaTagger.Instance.offlineVRRig.playerColor);
                Log.Info($"Changed name to {name}.");
            }
            catch (Exception e) { Log.Exception(e, "Changing the name failed"); }
        }

        internal static void ChangeColor()
        {
            if (GorillaTagger.Instance == null) return;
            try
            {
                PlayerPrefs.SetFloat("redValue", Red);
                PlayerPrefs.SetFloat("greenValue", Green);
                PlayerPrefs.SetFloat("blueValue", Blue);
                PlayerPrefs.Save();
                GorillaTagger.Instance.UpdateColor(Red, Green, Blue);
                if (GorillaComputer.instance != null) GorillaComputer.instance.UpdateColor(Red, Green, Blue);
                if (NetworkSystem.Instance.InRoom) SendAppearance(new Color(Red, Green, Blue));
                Log.Info($"Changed color to {Red:F2}, {Green:F2}, {Blue:F2}.");
            }
            catch (Exception e) { Log.Exception(e, "Changing the color failed"); }
        }

        private static void SendAppearance(Color color) =>
            GorillaTagger.Instance.myVRRig.SendRPC("RPC_InitializeNoobMaterial", RpcTarget.All, new object[] { color.r, color.g, color.b });
    }
}
