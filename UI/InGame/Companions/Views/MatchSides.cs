// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Teams;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.UI.Sections.AutoRef;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class MatchSides
    {
        private const string Runners = "Runners";
        private const string Tagged = "Tagged";

        private static readonly Color RunnerTint = new Color(0.35f, 0.75f, 1f);
        private static readonly Color TaggedTint = new Color(1f, 0.45f, 0.2f);

        private readonly List<VRRig> first = new List<VRRig>();
        private readonly List<VRRig> second = new List<VRRig>();
        private readonly Dictionary<string, VRRig> rigs = new Dictionary<string, VRRig>(StringComparer.Ordinal);

        internal IReadOnlyList<VRRig> First => first;

        internal IReadOnlyList<VRRig> Second => second;

        internal string FirstTitle { get; private set; } = Runners;

        internal string SecondTitle { get; private set; } = Tagged;

        internal Color FirstTint { get; private set; } = RunnerTint;

        internal Color SecondTint { get; private set; } = TaggedTint;

        internal void Read()
        {
            first.Clear();
            second.Clear();
            rigs.Clear();
            foreach (VRRig rig in LiveRoom.PlayersLocalFirst())
                if (PlayerKey.Of(rig) is { } key) rigs[key] = rig;
            if (AutoRefController.Current is { } match) ReadMatch(match);
            else if (AutoRefController.Enabled && AutoRefController.Preview is { Ready: true } teams) ReadTeams(teams);
            else ReadTags();
        }

        private void ReadMatch(Match match)
        {
            foreach (Contestant player in match.Roster)
                if (rigs.TryGetValue(player.Key, out VRRig rig)) (match.SideOf(player.Key) == TeamSide.A ? first : second).Add(rig);
            Name(AutoRefControls.TeamTitle(match, TeamSide.A), TintOf(first, RunnerTint), AutoRefControls.TeamTitle(match, TeamSide.B), TintOf(second, TaggedTint));
        }

        private void ReadTeams(TeamDetection teams)
        {
            Add(teams.A, first);
            Add(teams.B, second);
            Name(TitleOf(TeamSide.A, teams.ColorA), TintOf(teams.ColorA), TitleOf(TeamSide.B, teams.ColorB), TintOf(teams.ColorB));
        }

        private void ReadTags()
        {
            foreach (VRRig rig in rigs.Values) (RigTagState.IsTagged(rig) ? second : first).Add(rig);
            Name(Runners, RunnerTint, Tagged, TaggedTint);
        }

        private void Add(IReadOnlyList<Contestant> players, List<VRRig> side)
        {
            foreach (Contestant player in players)
                if (rigs.TryGetValue(player.Key, out VRRig rig)) side.Add(rig);
        }

        private void Name(string firstTitle, Color firstTint, string secondTitle, Color secondTint)
        {
            FirstTitle = firstTitle;
            FirstTint = firstTint;
            SecondTitle = secondTitle;
            SecondTint = secondTint;
        }

        private static string TitleOf(TeamSide side, RefColor color) =>
            AutoRefControls.Capitalized(TeamPicker.Named(AutoRefConfig.NameEntry(side).Value, color));

        private static Color TintOf(List<VRRig> side, Color fallback) => side.Count > 0 ? side[0].playerColor : fallback;

        private static Color TintOf(RefColor color) => new Color(color.R, color.G, color.B);
    }
}
