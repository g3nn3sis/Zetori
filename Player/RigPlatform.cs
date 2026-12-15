// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using HarmonyLib;
using System.Reflection;
using UnityEngine;
using Zetori.Base;

namespace Zetori.Player
{
    internal static class RigPlatform
    {
        private static readonly FieldInfo? OwnedCosmeticsField = AccessTools.Field(typeof(VRRig), "_playerOwnedCosmetics");
        private static readonly MemberInfo? CosmeticsReadyMember =
            (MemberInfo?)typeof(VRRig).GetField("initializedCosmetics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? typeof(VRRig).GetProperty("InitializedCosmetics", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private const float CosmeticsLoadGrace = 5f;
        private const float PlatformRetryInterval = 1f;

        private readonly struct Reading
        {
            internal readonly int PlatformId;
            internal readonly float FirstSeen;
            internal readonly float RetryAt;

            internal Reading(int value, float firstSeen, float retryAt)
            {
                PlatformId = value;
                FirstSeen = firstSeen;
                RetryAt = retryAt;
            }

            internal bool Confirmed => float.IsPositiveInfinity(RetryAt);
        }

        private static readonly PlayerCache<Reading> readings = new PlayerCache<Reading>();

        internal static bool TryGetConfirmed(VRRig rig, out int platform)
        {
            platform = Platform.Unknown;
            if (rig == null || rig.Creator == null) return false;
            NetPlayer player = rig.Creator;
            if (readings.Get(player.UserId, player.ActorNumber, LiveRoom.Current) is not Reading reading || !reading.Confirmed) return false;
            platform = reading.PlatformId;
            return true;
        }

        internal static int Resolve(VRRig rig)
        {
            if (rig == null || rig.Creator == null) return Platform.Unknown;
            NetPlayer player = rig.Creator;
            var room = LiveRoom.Current;
            Reading? cached = readings.Get(player.UserId, player.ActorNumber, room);
            float now = Time.unscaledTime;
            if (cached is Reading previous && now < previous.RetryAt) return previous.PlatformId;

            int platform = ReadPlatform(rig, out string source);
            float firstSeen = cached?.FirstSeen ?? now;
            bool confirmed = platform != Platform.Unknown;
            if (confirmed)
                Log.Info($"Platform for {player.NickName}: {Platform.Name(platform)} (from {source}).");
            else if (CosmeticsInitialized(rig) || now - firstSeen >= CosmeticsLoadGrace)
                platform = Platform.Meta;
            var reading = new Reading(platform, firstSeen, confirmed ? float.PositiveInfinity : now + PlatformRetryInterval);
            readings.Set(player.UserId, player.ActorNumber, room, reading);
            return platform;
        }

        private static int ReadPlatform(VRRig rig, out string source)
        {
            if (rig.Creator.IsLocal && Application.platform != RuntimePlatform.Android)
            {
                source = "local PC build";
                return Platform.Steam;
            }
            source = "cosmetics";
            Photon.Realtime.Player? player = LiveRoom.FindPlayer(rig.Creator.ActorNumber);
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
    }
}
