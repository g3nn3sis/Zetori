// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player;

namespace Zetori.Cheats.Signals
{
    internal sealed class CheatSignals : ObjectComponent
    {
        private const float SampleInterval = 0.05f;
        private const float MaximumStep = 0.25f;
        private const float ProfileInterval = 2f;
        private const float TrafficInterval = 1f;
        private const float MaximumTrafficWindow = 2f;
        private const float TrafficJoinGrace = 10f;
        private const float SpamRatio = 4f;
        private const float SpamTicks = 5f;
        private const float MasterAllowance = 2f;
        private const float MinimumScale = 0.01f;
        private const float DuplicateTagWindow = 0.5f;
        private const float TagLookback = 1f;
        private const float TagSkew = 0.25f;
        private const int MinimumTimingPeers = 2;
        private const string GameModeKey = "gameMode";
        private const string ModdedMarker = "MODDED";
        private const string NotMasterClaim = "when they weren't the master client";
        private const string OwnershipBurst = "too many rpc calls! SetOwnershipFromMasterClient";
        private const SystemProperties IgnoredQuestOverrides = SystemProperties.RefreshRate;

        private static readonly HashSet<string> GameKeys = new HashSet<string>(StringComparer.Ordinal)
        {
            "didTutorial", "platform", "mothershipId", "gtfcExpirationTime", "giftDeploy", "isRedTeam", ZetoriUsers.PropertyKey
        };

        private static readonly Dictionary<string, string> ReadableReasons = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["invlProj"] = "invalid projectile",
            ["NmError"] = "name error"
        };

        private static readonly (string Prefix, string Replacement)[] ReadablePrefixes =
        {
            ("inappropriate tag data being sent ", "bad data: "),
            ("too many rpc calls! ", "RPC spam: ")
        };

        private static readonly Dictionary<int, SignalRecord> records = new Dictionary<int, SignalRecord>();
        private static readonly Dictionary<int, RigTrail> trails = new Dictionary<int, RigTrail>();
        private static readonly Dictionary<int, int> counts = new Dictionary<int, int>();
        private static readonly Dictionary<int, float> rates = new Dictionary<int, float>();
        private static readonly Dictionary<int, float> offsets = new Dictionary<int, float>();
        private static readonly List<float> others = new List<float>();

        private static string room = string.Empty;
        private static float roomJoined;
        private static (int Tagged, int Tagging, float Time) lastTag = (-1, -1, float.NegativeInfinity);
        private static long syncs;

        private float nextSample;
        private float lastSample;
        private float nextProfile;
        private float nextTraffic;
        private float lastTraffic;

        internal static bool ModdedLobby =>
            PhotonNetwork.CurrentRoom != null
            && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(GameModeKey, out object mode)
            && mode is string name
            && name.IndexOf(ModdedMarker, StringComparison.OrdinalIgnoreCase) >= 0;

        internal static SignalRecord? For(VRRig rig) =>
            rig.isOfflineVRRig || rig.Creator == null ? null : records.TryGetValue(rig.Creator.ActorNumber, out SignalRecord record) ? record : null;

        internal static void ObserveTag(NetPlayer tagged, NetPlayer tagging)
        {
            float now = Time.unscaledTime;
            if (lastTag.Tagged == tagged.ActorNumber && lastTag.Tagging == tagging.ActorNumber && now - lastTag.Time < DuplicateTagWindow) return;
            lastTag = (tagged.ActorNumber, tagging.ActorNumber, now);
            if (!TryRig(tagging, out VRRig tagger) || !TryRig(tagged, out VRRig target) || tagger.isOfflineVRRig) return;
            RecordOf(tagging.ActorNumber).ObserveTag(TagDistance(tagger, target, now) / Mathf.Max(ScaleOf(tagger), ScaleOf(target)));
        }

        internal static void ObserveSync(VRRig rig, bool flaggedTeleport, double serverTime)
        {
            if (!LiveRoom.IsRemote(rig)) return;
            RecordOf(rig.Creator.ActorNumber).Timing.ObserveSync(Time.unscaledTime, serverTime, PhotonNetwork.Time, rig.syncPos, ScaleOf(rig), ++syncs, flaggedTeleport);
        }

        internal static void ObserveRawStats(VRRig rig, RawStats stats)
        {
            if (!CasterConfig.CheatAlertLogRawStats.Value || !LiveRoom.IsRemote(rig)) return;
            if (!RecordOf(rig.Creator.ActorNumber).StatsWatch.IsNew(Time.unscaledTime, stats)) return;
            string platform = RigPlatform.TryGetConfirmed(rig, out int confirmed) ? Platform.Name(confirmed) : "platform unknown";
            string flagged = stats.NamedFlags == 0 ? "none" : ((SystemProperties)stats.NamedFlags).ToString();
            Log.Info($"Raw stats from {PlayerNames.Of(rig)} ({platform}): {stats}, flagged: {flagged}.");
        }

        internal static void ObserveMasterClaim(int actor) => RemoteRecord(actor)?.MasterTakeovers.Add(Time.unscaledTime, 1f);

        internal static void ObserveTampering(int actor) => RemoteRecord(actor)?.Tampering.Add(Time.unscaledTime, 1f);

        internal static void ObserveReport(string? userId, string? reason)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(reason) || PhotonNetwork.CurrentRoom == null) return;
            foreach (Photon.Realtime.Player player in PhotonNetwork.CurrentRoom.Players.Values)
            {
                if (player.IsLocal || player.UserId != userId) continue;
                if (IsExpectedReport(player, reason!)) return;
                RecordOf(player.ActorNumber).ObserveReport(ReadableReason(reason!));
                return;
            }
        }

        private static bool IsExpectedReport(Photon.Realtime.Player player, string reason) =>
            reason == OwnershipBurst || (player.IsMasterClient && reason.EndsWith(NotMasterClaim, StringComparison.Ordinal));

        protected override void Awake()
        {
            base.Awake();
            WatchSetting(CasterConfig.CheatAlertLogRawStats, RestartRawStatsLog);
            try { NetworkTraffic.Listen(); }
            catch (Exception e) { Log.Exception(e, "Listening for players' network messages failed; the network spam signal is off."); }
            try { PropertyChanges.Listen(); }
            catch (Exception e) { Log.Exception(e, "Listening for room property changes failed; the master and property signals are off."); }
        }

        protected override void OnDestroy()
        {
            NetworkTraffic.Stop();
            PropertyChanges.Stop();
            base.OnDestroy();
        }

        internal void Update()
        {
            float now = Time.unscaledTime;
            try
            {
                if (!TrackRoom()) return;
                if (now >= nextTraffic)
                {
                    float window = now - lastTraffic;
                    lastTraffic = now;
                    nextTraffic = now + TrafficInterval;
                    ReadTraffic(now, window);
                    ReadTiming(now);
                }
                if (now >= nextSample)
                {
                    float elapsed = lastSample > 0f ? Mathf.Min(now - lastSample, MaximumStep) : SampleInterval;
                    lastSample = now;
                    nextSample = now + SampleInterval;
                    Sample(elapsed);
                }
                if (now >= nextProfile)
                {
                    nextProfile = now + ProfileInterval;
                    ReadProfiles();
                }
            }
            catch (Exception e) { Log.ExceptionOnce("cheat-signals", e, "Watching players for cheat signals failed"); }
        }

        private static void RestartRawStatsLog()
        {
            foreach (SignalRecord record in records.Values) record.StatsWatch.Reset();
            Log.Info($"Raw stats logging {(CasterConfig.CheatAlertLogRawStats.Value ? "on" : "off")}.");
        }

        private static bool TrackRoom()
        {
            string current = LiveRoom.Name;
            if (current != room)
            {
                room = current;
                roomJoined = Time.unscaledTime;
                records.Clear();
                trails.Clear();
                NetworkTraffic.TakeCounts(counts);
            }
            return current.Length > 0;
        }

        private static void Sample(float deltaTime)
        {
            float now = Time.unscaledTime;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.Creator == null) continue;
                Track(rig, now);
                if (LiveRoom.IsRemote(rig)) RecordOf(rig.Creator.ActorNumber).Watch(deltaTime);
            }
        }

        private static void ReadTraffic(float now, float window)
        {
            NetworkTraffic.TakeCounts(counts);
            if (window <= 0f || window > MaximumTrafficWindow || now - roomJoined < TrafficJoinGrace) return;
            rates.Clear();
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (!LiveRoom.IsRemote(rig) || !(For(rig) is SignalRecord record) || now - record.Created < TrafficJoinGrace) continue;
                int actor = rig.Creator.ActorNumber;
                rates[actor] = Mathf.RoundToInt((counts.TryGetValue(actor, out int count) ? count : 0) / window);
            }
            float tick = PhotonNetwork.SerializationRate;
            int master = PhotonNetwork.CurrentRoom?.MasterClientId ?? -1;
            foreach (KeyValuePair<int, float> entry in rates)
            {
                float spamRate = Mathf.Max(SpamRatio * (MedianWithout(rates, entry.Key) ?? tick), SpamTicks * tick);
                records[entry.Key].ObserveTraffic(Mathf.RoundToInt(entry.Value), entry.Key == master ? spamRate * MasterAllowance : spamRate);
            }
        }

        private static void ReadTiming(float now)
        {
            if (now - roomJoined < TrafficJoinGrace) return;
            offsets.Clear();
            foreach (KeyValuePair<int, SignalRecord> entry in records)
                if (entry.Value.Timing.Fresh(now)) offsets[entry.Key] = entry.Value.Timing.Offset;
            if (offsets.Count <= MinimumTimingPeers) return;
            foreach (KeyValuePair<int, float> entry in offsets)
                if (MedianWithout(offsets, entry.Key) is float roomOffset) records[entry.Key].Timing.ObserveRoomOffset(now, roomOffset);
        }

        private static float? MedianWithout(Dictionary<int, float> values, int actor)
        {
            others.Clear();
            foreach (KeyValuePair<int, float> entry in values)
                if (entry.Key != actor) others.Add(entry.Value);
            if (others.Count == 0) return null;
            others.Sort();
            int middle = others.Count / 2;
            return others.Count % 2 == 1 ? others[middle] : (others[middle - 1] + others[middle]) * 0.5f;
        }

        private static void ReadProfiles()
        {
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (!LiveRoom.IsRemote(rig)) continue;
                SignalRecord record = RecordOf(rig.Creator.ActorNumber);
                record.ObserveProfile(ModKeys(rig.Creator.ActorNumber), QuestOverrides(rig));
            }
        }

        private static SignalRecord RecordOf(int actor)
        {
            if (records.TryGetValue(actor, out SignalRecord record)) return record;
            record = new SignalRecord(Time.unscaledTime);
            records[actor] = record;
            return record;
        }

        private static SignalRecord? RemoteRecord(int actor)
        {
            if (actor <= 0 || room.Length == 0) return null;
            Photon.Realtime.Player? player = PhotonNetwork.CurrentRoom?.GetPlayer(actor);
            return player == null || player.IsLocal ? null : RecordOf(actor);
        }

        private static bool TryRig(NetPlayer player, out VRRig rig)
        {
            foreach (VRRig candidate in VRRigCache.ActiveRigs)
            {
                if (candidate == null || candidate.Creator == null || candidate.Creator.ActorNumber != player.ActorNumber) continue;
                rig = candidate;
                return true;
            }
            rig = null!;
            return false;
        }

        private static float ScaleOf(VRRig rig) => Mathf.Max(MinimumScale, rig.scaleFactor);

        private static float TagDistance(VRRig tagger, VRRig target, float now) =>
            Track(tagger, now).ClosestHandTo(Track(target, now), now - TagLookback, TagSkew);

        private static RigTrail Track(VRRig rig, float now)
        {
            int actor = rig.Creator.ActorNumber;
            if (!trails.TryGetValue(actor, out RigTrail trail))
            {
                trail = new RigTrail();
                trails[actor] = trail;
            }
            Vector3 body = rig.transform.position;
            trail.Add(now, body, PositionOf(rig.head, body), PositionOf(rig.leftHand, body), PositionOf(rig.rightHand, body));
            return trail;
        }

        private static Vector3 PositionOf(VRMap? map, Vector3 fallback) =>
            map != null && map.rigTarget != null ? map.rigTarget.position : fallback;

        private static string[] ModKeys(int actor)
        {
            Photon.Realtime.Player? player = PhotonNetwork.CurrentRoom?.GetPlayer(actor);
            if (player == null) return Array.Empty<string>();
            return player.CustomProperties.Keys
                .Select(key => key?.ToString() ?? string.Empty)
                .Where(key => key.Length > 0 && !GameKeys.Contains(key))
                .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static SystemProperties QuestOverrides(VRRig rig)
        {
            RigContainer? container = rig.GetComponent<RigContainer>();
            return container != null ? container.PlayerStats.SystemPropertiesFlags & ~IgnoredQuestOverrides : 0;
        }

        private static string ReadableReason(string reason)
        {
            string readable = reason.Trim();
            if (ReadableReasons.TryGetValue(readable, out string named)) readable = named;
            foreach ((string prefix, string replacement) in ReadablePrefixes)
                if (readable.StartsWith(prefix, StringComparison.Ordinal)) readable = replacement + readable.Substring(prefix.Length);
            return readable.Length > 0 ? char.ToUpperInvariant(readable[0]) + readable.Substring(1) : readable;
        }
    }
}
