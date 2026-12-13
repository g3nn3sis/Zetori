// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.History;
using Zetori.Replay;
using GorillaLocomotion;
using HarmonyLib;
using Photon.Pun;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.Player
{
    internal sealed class NetworkedPlayerManager : ObjectComponent
    {
        private static readonly Key[] OtherPlayerKeys =
        {
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
        };
        private const int ShiftedPlayerOffset = 10;
        internal const int KeyedOtherPlayers = 19;
        private const float PollInterval = 1.5f;

        private static readonly FieldInfo? FpsField = AccessTools.Field(typeof(VRRig), "fps");
        private static readonly AccessTools.FieldRef<VRRig, int>? FpsCounter = FpsField?.FieldType == typeof(int) ? AccessTools.FieldRefAccess<VRRig, int>(FpsField) : null;
        private static readonly FieldInfo? OwnedCosmeticsField = AccessTools.Field(typeof(VRRig), "_playerOwnedCosmetics");
        private static readonly MemberInfo? CosmeticsReadyMember =
            (MemberInfo?)typeof(VRRig).GetField("initializedCosmetics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? typeof(VRRig).GetProperty("InitializedCosmetics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly Dictionary<string, int> knownPlatforms = new Dictionary<string, int>();
        private static readonly Dictionary<string, float> firstSeen = new Dictionary<string, float>();
        private static readonly Dictionary<string, (int Value, float RetryAt)> platformGuesses = new Dictionary<string, (int Value, float RetryAt)>();
        private const string ActorKeyPrefix = "actor:";
        private static string platformRoom = string.Empty;
        private const float CosmeticsLoadGrace = 5f;
        private const float PlatformRetryInterval = 1f;

        internal static VRRig[]? activeRigs;
        internal static VRRig? selectedPlayer;
        internal static int selectedPlayerIndex;
        internal static bool registerNewRigs { get => CasterConfig.RegisterNewRigs.Value; set => CasterConfig.RegisterNewRigs.Value = value; }
        internal static float bodyLerping { get => CasterConfig.BodyLerping.Value; set => CasterConfig.BodyLerping.Value = value; }

        internal void Start()
        {
            InvokeRepeating(nameof(PollNewRigs), 0f, PollInterval);
            VRRigCache.OnActiveRigsChanged += PollNewRigs;
            CasterConfig.BodyLerping.SettingChanged += (_, _) => ApplyBodyLerping();
        }

        protected override void OnDestroy()
        {
            VRRigCache.OnActiveRigsChanged -= PollNewRigs;
            base.OnDestroy();
        }

        internal void LateUpdate()
        {
            if (GTPlayer.Instance == null) return;
            VRRig[]? rigs = activeRigs;
            if (rigs == null || rigs.Length == 0)
            {
                selectedPlayer = null;
                return;
            }
            if (selectedPlayer == null) SwitchPlayerIndex(0);
            else
            {
                int position = Array.IndexOf(rigs, selectedPlayer);
                if (position >= 0) selectedPlayerIndex = position;
                else SwitchPlayerIndex(selectedPlayerIndex);
            }
            if (ReplaySession.IsReplaying) return;

            if (TryReadPlayerKey(out int otherIndex))
            {
                if (otherIndex == LocalPlayerKey) SelectLocalPlayer();
                else SelectOtherPlayer(otherIndex);
                return;
            }
            if (CasterConfig.KeyPressed(CasterConfig.NextPlayerKey))
            {
                SwitchPlayerIndex((selectedPlayerIndex + 1) % rigs.Length);
            }
            else if (CasterConfig.KeyPressed(CasterConfig.PreviousPlayerKey))
            {
                SwitchPlayerIndex((selectedPlayerIndex - 1 + rigs.Length) % rigs.Length);
            }
        }

        internal const int LocalPlayerKey = -1;

        internal static bool TryReadPlayerKey(out int otherIndex)
        {
            otherIndex = LocalPlayerKey;
            bool flying = Mouse.current is Mouse mouse && mouse.rightButton.isPressed;
            bool shifted = !flying && (CasterConfig.KeyHeld(Key.LeftShift) || CasterConfig.KeyHeld(Key.RightShift));
            if (CasterConfig.KeyPressed(Key.Digit0))
            {
                if (shifted) otherIndex = ShiftedPlayerOffset - 1;
                return true;
            }
            for (int i = 0; i < OtherPlayerKeys.Length; i++)
            {
                if (!CasterConfig.KeyPressed(OtherPlayerKeys[i])) continue;
                otherIndex = shifted ? ShiftedPlayerOffset + i : i;
                return true;
            }
            return false;
        }

        private void PollNewRigs()
        {
            if (!registerNewRigs) return;
            try
            {
                activeRigs = VRRigCache.ActiveRigs.Cast<VRRig>().ToArray();
                ApplyBodyLerping();
            }
            catch (Exception e) { Log.ExceptionOnce("poll-rigs", e, "Reading the active rigs failed"); }
        }

        private static void ApplyBodyLerping()
        {
            VRRig? local = LocalRig;
            if (local == null || activeRigs == null) return;
            foreach (VRRig rig in activeRigs)
            {
                if (rig == null || rig == local) continue;
                rig.lerpValueBody = local.lerpValueBody * bodyLerping;
                rig.lerpValueFingers = local.lerpValueFingers * bodyLerping;
            }
        }

        internal static VRRig? LocalRig => GorillaTagger.Instance != null ? GorillaTagger.Instance.offlineVRRig : null;

        private static void SelectLocalPlayer()
        {
            VRRig[]? rigs = activeRigs;
            VRRig? local = LocalRig;
            if (rigs == null || local == null) return;
            int index = Array.IndexOf(rigs, local);
            if (index >= 0) SwitchPlayerIndex(index);
        }

        internal static bool IsOtherPlayer(VRRig? rig) => rig != null && !rig.isOfflineVRRig;

        private static void SelectOtherPlayer(int otherIndex)
        {
            VRRig[]? rigs = activeRigs;
            if (rigs == null) return;
            int seen = 0;
            for (int i = 0; i < rigs.Length; i++)
            {
                if (!IsOtherPlayer(rigs[i])) continue;
                if (seen == otherIndex) { SwitchPlayerIndex(i); return; }
                seen++;
            }
        }

        internal static void Spectate(VRRig rig)
        {
            VRRig[]? rigs = activeRigs;
            if (rigs == null) return;
            int index = Array.IndexOf(rigs, rig);
            if (index >= 0) SwitchPlayerIndex(index);
        }

        private static void SwitchPlayerIndex(int index)
        {
            VRRig[]? rigs = activeRigs;
            if (rigs == null || rigs.Length == 0) return;
            selectedPlayerIndex = Mathf.Clamp(index, 0, rigs.Length - 1);
            VRRig rig = rigs[selectedPlayerIndex];
            if (rig == selectedPlayer) return;
            selectedPlayer = rig;
            if (rig != null) Log.Info($"Spectating {rig.playerNameVisible}.");
        }

        internal static float GetFPS(VRRig rig)
        {
            if (FpsCounter != null) return FpsCounter(rig);
            object? value = FpsField?.GetValue(rig);
            return value is IConvertible convertible ? convertible.ToSingle(CultureInfo.InvariantCulture) : 0f;
        }

        internal static bool TryGetKnownPlatform(VRRig rig, out int platform)
        {
            platform = Platform.Unknown;
            if (rig == null || rig.Creator == null) return false;
            DropActorKeysOnRoomChange();
            return knownPlatforms.TryGetValue(PlatformKey(rig), out platform);
        }

        private static string PlatformKey(VRRig rig)
        {
            string userId = rig.Creator.UserId ?? string.Empty;
            return userId.Length > 0 ? userId : $"{ActorKeyPrefix}{rig.Creator.ActorNumber}";
        }

        internal static int GetPlatform(VRRig rig)
        {
            if (rig == null || rig.Creator == null) return Platform.Unknown;
            DropActorKeysOnRoomChange();
            string key = PlatformKey(rig);
            if (knownPlatforms.TryGetValue(key, out int known)) return known;
            float now = Time.unscaledTime;
            if (platformGuesses.TryGetValue(key, out (int Value, float RetryAt) guess) && now < guess.RetryAt) return guess.Value;

            int platform = ReadPlatform(rig, out string source);
            if (platform == Platform.Unknown)
            {
                int fallback = CosmeticsLoaded(rig, key) ? Platform.Meta : Platform.Unknown;
                platformGuesses[key] = (fallback, now + PlatformRetryInterval);
                return fallback;
            }
            knownPlatforms[key] = platform;
            platformGuesses.Remove(key);
            Log.Info($"Platform for {rig.Creator.NickName}: {Platform.Name(platform)} (from {source}).");
            return platform;
        }

        private static void DropActorKeysOnRoomChange()
        {
            string current = PlayerHistory.CurrentRoom;
            if (current == platformRoom) return;
            platformRoom = current;
            RemoveActorKeys(knownPlatforms);
            RemoveActorKeys(firstSeen);
            RemoveActorKeys(platformGuesses);
        }

        private static void RemoveActorKeys<T>(Dictionary<string, T> cache)
        {
            foreach (string key in cache.Keys.Where(key => key.StartsWith(ActorKeyPrefix, StringComparison.Ordinal)).ToList())
                cache.Remove(key);
        }

        private static int ReadPlatform(VRRig rig, out string source)
        {
            if (rig.Creator.IsLocal && Application.platform != RuntimePlatform.Android)
            {
                source = "local PC build";
                return Platform.Steam;
            }
            source = "cosmetics";
            Photon.Realtime.Player? player = FindPlayer(rig.Creator.ActorNumber);
            if (player != null && player.CustomProperties.TryGetValue("platform", out object platformField))
            {
                string value = platformField?.ToString() ?? string.Empty;
                int declared = Platform.FromProperty(value);
                if (declared != Platform.Unknown)
                {
                    source = $"property '{value.ToLowerInvariant()}'";
                    return declared;
                }
            }
            if (!CosmeticsInitialized(rig)) return Platform.Unknown;
            return Platform.FromOwnedCosmetics(OwnedCosmeticsField?.GetValue(rig) as ICollection<string>);
        }

        private static Photon.Realtime.Player? FindPlayer(int actorNumber)
        {
            foreach (Photon.Realtime.Player candidate in PhotonNetwork.PlayerList)
                if (candidate.ActorNumber == actorNumber) return candidate;
            return null;
        }

        private static bool CosmeticsInitialized(VRRig rig)
        {
            object? ready = CosmeticsReadyMember switch
            {
                FieldInfo field => field.GetValue(rig),
                PropertyInfo property => property.GetValue(rig),
                _ => null
            };
            return ready is bool initialized && initialized;
        }

        private static bool CosmeticsLoaded(VRRig rig, string key)
        {
            if (CosmeticsInitialized(rig)) return true;
            if (!firstSeen.TryGetValue(key, out float seen))
            {
                firstSeen[key] = Time.unscaledTime;
                return false;
            }
            return Time.unscaledTime - seen >= CosmeticsLoadGrace;
        }
    }
}
