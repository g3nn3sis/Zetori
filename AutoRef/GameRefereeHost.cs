// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaExtensions;
using GorillaNetworking;
using UnityEngine;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Teams;
using Zetori.AutoRef.Rules.Zones;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Cheats.Signals;
using Zetori.History;
using Zetori.Hud.Overlays;
using Zetori.Player;
using Zetori.Replay;
using Zetori.TagManager;

namespace Zetori.AutoRef
{
    internal sealed class GameRefereeHost : IRefereeHost
    {
        private const string FallbackName = "Player";
        private const string InReplay = "Unavailable in replay.";
        private const string NotInRoom = "Join a room to referee a match.";
        private const string NotInfection = "Only works in an infection tag room.";
        private const string NotInForest = "AutoRef only works in Forest.";
        private const string EmptyCosmetic = "null";
        private const string NoCosmetic = "NOTHING";
        private const float TagRollback = 0.2f;
        private const float SmallestScale = 0.01f;

        internal static bool InForest
        {
            get
            {
                ZoneManagement? zones = ZoneManagement.instance;
                return zones != null && zones.activeZones != null && zones.activeZones.Contains(GTZone.forest);
            }
        }

        public float Now => Time.unscaledTime;

        public string Room => PlayerHistory.CurrentRoom;

        public string? Blocker
        {
            get
            {
                if (ReplaySession.IsReplaying) return InReplay;
                if (PlayerHistory.CurrentRoom.Length == 0) return NotInRoom;
                if (!TagManagerControl.InInfectionRoom) return NotInfection;
                if (!InForest) return NotInForest;
                return null;
            }
        }

        public bool IsMaster => TagManagerControl.CanControl;

        public bool InPrivateRoom
        {
            get
            {
                NetworkSystem? network = NetworkSystem.Instance;
                return network != null && network.InRoom && network.SessionIsPrivate;
            }
        }

        public int VoiceRate => CasterConfig.AutoRefVoiceRate.Value;

        public bool CoinToss => CasterConfig.AutoRefCoinToss.Value;

        public TeamSide TossCoin() => UnityEngine.Random.value < 0.5f ? TeamSide.A : TeamSide.B;

        public MatchSettings Settings() => AutoRefConfig.MatchSettings;

        public TeamRules TeamRules => AutoRefConfig.TeamRules;

        public IReadOnlyList<Contestant> Contestants()
        {
            var contestants = new List<Contestant>();
            foreach (var (rig, player) in RemotePlayers())
            {
                Color color = rig.playerColor;
                contestants.Add(new Contestant(PlayerKey.Of(player), NameOf(player), new RefColor(color.r, color.g, color.b), TraitsOf(rig)));
            }
            return contestants;
        }

        public FieldSnapshot Snapshot(float now)
        {
            var present = new Dictionary<string, PlayerSnapshot>(StringComparer.Ordinal);
            foreach (var (rig, player) in RemotePlayers())
            {
                string key = PlayerKey.Of(player);
                var body = Point(rig.transform.position);
                bool inTaggerZone = ForestZones.InTaggerZone(body, HandPoint(rig.leftHand, body), HandPoint(rig.rightHand, body));
                bool inRunnerZone = ForestZones.InRunnerZone(body);
                present[key] = new PlayerSnapshot(key, inTaggerZone, inRunnerZone, TagManagerControl.IsTagged(rig), NameOf(player));
            }
            return new FieldSnapshot(now, TagManagerControl.CanControl, RefereeVoice.Speaking, present);
        }

        public void PrepareLine(string line) => RefereeVoice.Prepare(line);

        public void ClearVoice() => RefereeVoice.Clear();

        public void ClearTeamNames()
        {
            CasterConfig.AutoRefTeamAName.Value = string.Empty;
            CasterConfig.AutoRefTeamBName.Value = string.Empty;
        }

        public void ClearScoreboard() => Scoreboard.Clear();

        public void Engage(string nameA, string nameB, int scoreA, int scoreB, Func<TagAttempt, bool> allowsTag)
        {
            RefereeVoice.HoldMicrophone(true);
            Scoreboard.SetNames(nameA.ToUpperInvariant(), nameB.ToUpperInvariant());
            Scoreboard.SetScores(scoreA, scoreB);
            TagManagerControl.Referee = (tagged, tagger) => allowsTag(Attempt(tagged, tagger));
        }

        public void Release()
        {
            TagManagerControl.Referee = null;
            Scoreboard.Release();
            RefereeVoice.Unpin();
            RefereeVoice.HoldMicrophone(false);
        }

        public void Report(Exception error, string context) => Log.Exception(error, context);

        public void ReportOnce(string key, Exception error, string context) => Log.ExceptionOnce(key, error, context);

        private static TagAttempt Attempt(NetPlayer tagged, NetPlayer tagger) =>
            new TagAttempt(PlayerKey.Of(tagged), PlayerKey.Of(tagger), Time.unscaledTime, DistanceBetween(RigOf(tagger), RigOf(tagged)));

        private static float? DistanceBetween(VRRig? tagger, VRRig? tagged)
        {
            if (tagger == null || tagged == null) return null;
            Vector3 taggerAt = tagger.syncPos;
            float direct = Vector3.Distance(taggerAt, tagged.transform.position);
            GorillaMath.LineSegClosestPoints(taggerAt, -tagger.LatestVelocity() * TagRollback, tagged.syncPos, -tagged.LatestVelocity() * TagRollback, out Vector3 nearTagger, out Vector3 nearTagged);
            return Mathf.Min(direct, Vector3.Distance(nearTagger, nearTagged)) / Mathf.Max(SmallestScale, tagger.scaleFactor);
        }

        private static PlayerTraits TraitsOf(VRRig rig)
        {
            string platform = Platform.Name(NetworkedPlayerManager.GetPlatform(rig));
            int signals = CheatSignals.For(rig)?.Count ?? 0;
            return new PlayerTraits(platform.Length > 0 ? platform : PlayerTraits.UnknownPlatform, Worn(rig), ZetoriUsers.IsUser(rig), signals);
        }

        private static IReadOnlyList<string> Worn(VRRig rig)
        {
            var worn = new List<string>();
            CosmeticsController.CosmeticItem[]? items = rig.cosmeticSet?.items;
            if (items == null) return worn;
            foreach (CosmeticsController.CosmeticItem item in items)
            {
                AddCosmetic(worn, item.displayName);
                AddCosmetic(worn, item.overrideDisplayName);
                AddCosmetic(worn, item.itemName);
            }
            return worn;
        }

        private static void AddCosmetic(List<string> worn, string? name)
        {
            if (string.IsNullOrEmpty(name) || name == EmptyCosmetic || name == NoCosmetic || worn.Contains(name!)) return;
            worn.Add(name!);
        }

        private static VRRig? RigOf(NetPlayer player)
        {
            foreach (VRRig? rig in VRRigCache.ActiveRigs)
                if (rig != null && !rig.isOfflineVRRig && rig.Creator != null && rig.Creator.ActorNumber == player.ActorNumber) return rig;
            return null;
        }

        private static (float X, float Y, float Z) Point(Vector3 position) => (position.x, position.y, position.z);

        private static (float X, float Y, float Z) HandPoint(VRMap? hand, (float X, float Y, float Z) body) =>
            hand != null && hand.rigTarget != null ? Point(hand.rigTarget.position) : body;

        private static IEnumerable<(VRRig Rig, NetPlayer Player)> RemotePlayers()
        {
            foreach (VRRig? rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isOfflineVRRig) continue;
                NetPlayer? player = rig.Creator;
                if (player == null || player.IsLocal || !player.InRoom) continue;
                yield return (rig, player);
            }
        }

        private static string NameOf(NetPlayer player) => string.IsNullOrEmpty(player.NickName) ? FallbackName : player.NickName;
    }
}
