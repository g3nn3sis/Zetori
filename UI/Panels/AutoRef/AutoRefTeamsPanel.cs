// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Rules.Colors;
using Zetori.AutoRef.Rules.Conditions;
using Zetori.AutoRef.Rules.Teams;
using Zetori.Base.Config;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefTeamsPanel
    {
        private const int TeamNameLength = 24;
        private const int PickRows = 2;
        private const float PickListHeight = 240f;
        private const string TeamsLocked = "Teams are locked until the match ends. Changes here apply to the next match.";
        private const string NoPlayers = "No players in the room yet.";
        private const string SitOut = "Sit Out";
        private const string Auto = "Auto";
        private const string PickHint = "Put this player on this team whatever the team source says.";
        private const string SitOutHint = "Keep this player out of the match as a spectator.";
        private const string AutoHint = "Let the team source decide this player's team again.";
        private const string ResetTeamsHint = "Clear every pick and sit out, so the team source decides every player's team again.";
        private const string RemoveConditionHint = "Remove this condition.";
        private const string AddConditionHint = "Add a condition. A player who matches any of a team's conditions joins it.";

        private static Vector2 pickScroll;

        internal static void Draw(IPanelSurface panel)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.TeamsLocked && match != null) DrawLineup(panel, match);
            else DrawPreview(panel, AutoRefController.Preview);
            DrawSource(panel);
            DrawPicks(panel);
            panel.Button("Reset Teams", () => panel.Confirm("Reset Teams", "Every pick and sit out is cleared, and the team source decides all teams again. This can't be undone.", AutoRefController.ResetTeams), !AutoRefController.TeamsLocked && AutoRefController.Pins.Count > 0);
            panel.Hint(ResetTeamsHint);
            DrawNames(panel);
            DrawRunsFirst(panel);
        }

        private static void DrawPreview(IPanelSurface panel, TeamDetection teams)
        {
            DrawTeam(panel, TeamSide.A, teams.ColorA, teams.A);
            DrawTeam(panel, TeamSide.B, teams.ColorB, teams.B);
            if (teams.Unassigned.Count > 0) panel.Label($"Spectating: {AutoRefControls.Names(teams.Unassigned)}");
            if (!teams.Ready) panel.Label(teams.Problem);
        }

        private static void DrawTeam(IPanelSurface panel, TeamSide side, RefColor color, IReadOnlyList<Contestant> players)
        {
            if (players.Count == 0) return;
            panel.Label($"{AutoRefControls.SideTitle(side)}: {AutoRefControls.Names(players)}");
            panel.ColorSwatch(new Color(color.R, color.G, color.B));
        }

        private static void DrawLineup(IPanelSurface panel, Match match)
        {
            panel.Label(TeamsLocked);
            DrawLineupSide(panel, match, TeamSide.A);
            DrawLineupSide(panel, match, TeamSide.B);
        }

        private static void DrawLineupSide(IPanelSurface panel, Match match, TeamSide side)
        {
            IEnumerable<string> names = match.Roster
                .Where(player => match.SideOf(player.Key) == side)
                .Select(player => match.IsBenched(player.Key) ? $"{player.Name} (sitting out)" : player.Name);
            panel.Label($"{AutoRefControls.TeamTitle(match, side)}: {string.Join(AutoRefControls.NameSeparator, names)}");
        }

        private static void DrawSource(IPanelSurface panel)
        {
            AutoRefControls.Choice(panel, "Team Source", CasterConfig.AutoRefTeamSource, EnumNames.All<TeamSource>());
            CasterConfig.AutoRefEvenTeams.Value = panel.Toggle("Even Teams", CasterConfig.AutoRefEvenTeams.Value);
            panel.Hint(CasterConfig.AutoRefEvenTeams);
            SettingSliders.Whole(panel, "Team A Players", CasterConfig.AutoRefTeamAPlayers);
            SettingSliders.Whole(panel, "Team B Players", CasterConfig.AutoRefTeamBPlayers);
            switch (CasterConfig.AutoRefTeamSource.Value)
            {
                case TeamSource.Colour:
                    RangeSlider.Draw(panel, "Color Tolerance", CasterConfig.AutoRefColorTolerance, "F2", string.Empty);
                    break;
                case TeamSource.Conditions:
                    DrawConditions(panel, TeamSide.A);
                    DrawConditions(panel, TeamSide.B);
                    break;
            }
        }

        private static void DrawConditions(IPanelSurface panel, TeamSide side)
        {
            string team = AutoRefControls.ConfiguredTitle(side);
            panel.Label($"{team} gets players who match any of these:");
            bool changed = AutoRefControls.EditList(panel, AutoRefConfig.Conditions(side),
                (condition, remove) => ConditionEditor.Draw(panel, condition, PlayerProperties.ForTeams, remove, RemoveConditionHint),
                $"Add {team} Condition", AddConditionHint, PlayerCondition.For(PlayerProperty.Name), out List<PlayerCondition> edited);
            if (changed) AutoRefConfig.SetConditions(side, edited);
        }

        private static void DrawPicks(IPanelSurface panel)
        {
            IReadOnlyList<Contestant> players = AutoRefController.Players;
            if (players.Count == 0)
            {
                panel.Label(NoPlayers);
                return;
            }
            bool locked = AutoRefController.TeamsLocked;
            pickScroll = panel.ScrollArea(pickScroll, PickListHeight, players.Count * PickRows, () =>
            {
                foreach (Contestant player in players) DrawPick(panel, player, locked);
            });
        }

        private static void DrawPick(IPanelSurface panel, Contestant player, bool locked)
        {
            TeamPin? pin = AutoRefController.Pins.TryGetValue(player.Key, out TeamPin picked) ? picked : (TeamPin?)null;
            panel.Label($"{player.Name}: {PickStatus(player, pin)}");
            using (panel.Row())
            {
                PickButton(panel, player, TeamPin.A, AutoRefControls.SideTitle(TeamSide.A), pin, locked, PickHint);
                PickButton(panel, player, TeamPin.B, AutoRefControls.SideTitle(TeamSide.B), pin, locked, PickHint);
                PickButton(panel, player, TeamPin.Out, SitOut, pin, locked, SitOutHint);
                panel.Button(Auto, () => AutoRefController.Pin(player.Key, null), !locked && pin != null);
                panel.Hint(AutoHint);
            }
        }

        private static void PickButton(IPanelSurface panel, Contestant player, TeamPin target, string label, TeamPin? pin, bool locked, string hint)
        {
            panel.Button(label, () => AutoRefController.Pin(player.Key, target), !locked && pin != target);
            panel.Hint(hint);
        }

        private static string PickStatus(Contestant player, TeamPin? pin) => pin switch
        {
            TeamPin.A => $"picked for {AutoRefControls.SideTitle(TeamSide.A)}",
            TeamPin.B => $"picked for {AutoRefControls.SideTitle(TeamSide.B)}",
            TeamPin.Out => "sitting out",
            _ => AutoStatus(player)
        };

        private static string AutoStatus(Contestant player)
        {
            TeamDetection teams = AutoRefController.Preview;
            if (teams.A.Contains(player)) return $"{AutoRefControls.SideTitle(TeamSide.A)} by {SourceName}";
            if (teams.B.Contains(player)) return $"{AutoRefControls.SideTitle(TeamSide.B)} by {SourceName}";
            return "no team";
        }

        private static string SourceName => CasterConfig.AutoRefTeamSource.Value switch
        {
            TeamSource.Colour => "colour",
            TeamSource.Conditions => "conditions",
            _ => "pick"
        };

        private static void DrawNames(IPanelSurface panel)
        {
            DrawName(panel, TeamSide.A);
            DrawName(panel, TeamSide.B);
        }

        private static void DrawName(IPanelSurface panel, TeamSide side)
        {
            if (AutoRefController.TeamsLocked) return;
            var entry = AutoRefConfig.NameEntry(side);
            panel.Label($"{AutoRefControls.PlainTitle(side)} name");
            entry.Value = panel.TextField(entry.Value, TeamNameLength);
            panel.Hint(entry);
        }

        private static void DrawRunsFirst(IPanelSurface panel)
        {
            bool teamAFirst = panel.Toggle("Runs First", AutoRefController.FirstRunner == TeamSide.A, AutoRefControls.SideTitle(TeamSide.A), AutoRefControls.SideTitle(TeamSide.B), !AutoRefController.IsRunning);
            AutoRefController.FirstRunner = teamAFirst ? TeamSide.A : TeamSide.B;
            panel.Hint("Which team runs in the first half of round one.");
            panel.Button("Coin Toss", AutoRefController.TossCoin, !AutoRefController.IsRunning);
            panel.Hint("Pick at random which team runs first.");
            CasterConfig.AutoRefCoinToss.Value = panel.Toggle("Toss When Teams Are Set", CasterConfig.AutoRefCoinToss.Value);
            panel.Hint(CasterConfig.AutoRefCoinToss);
        }
    }
}
