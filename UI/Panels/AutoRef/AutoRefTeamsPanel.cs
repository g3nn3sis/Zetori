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

        private const int AutomaticChoice = 0;
        private const int CoinTossChoice = 2;

        private static readonly PresetList<TeamSource> teamSources = new PresetList<TeamSource>(("By Shirt Colour", TeamSource.Colour), ("By Conditions", TeamSource.Conditions), ("By Hand", TeamSource.Manual));
        private static readonly PresetList<(int A, int B, bool Even)> teamSizes = new PresetList<(int A, int B, bool Even)>(
            ("Any Number", (0, 0, true)), ("1 v 1", (1, 1, true)), ("2 v 2", (2, 2, true)), ("3 v 3", (3, 3, true)), ("4 v 4", (4, 4, true)), ("5 v 5", (5, 5, true)));
        private static readonly string[] pickChoices = { Auto, string.Empty, string.Empty, SitOut };
        private static readonly string[] firstChoices = { string.Empty, string.Empty, "Coin Toss" };

        private static Vector2 pickScroll;

        internal static void Draw(IPanelSurface panel)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.TeamsLocked && match != null) DrawLineup(panel, match);
            else DrawPreview(panel, AutoRefController.Preview);
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(panel);
                return;
            }
            DrawSource(panel);
            DrawPicks(panel);
            panel.Button("Reset Teams", () => panel.Confirm("Reset Teams", "Every pick and sit out is cleared, and the team source decides all teams again. This can't be undone.", AutoRefController.ResetTeams), !AutoRefController.TeamsLocked && AutoRefController.Pins.Count > 0);
            panel.Hint(ResetTeamsHint);
            DrawNames(panel);
            DrawRunsFirst(panel);
        }

        private static void DrawSimple(IPanelSurface panel)
        {
            bool locked = AutoRefController.TeamsLocked;
            DrawSimpleSource(panel, !locked);
            DrawSimpleSize(panel, !locked);
            DrawSimpleFirst(panel);
            DrawTossNow(panel);
            DrawSimplePicks(panel, locked);
            panel.Button("Reset Teams", () => panel.Confirm("Reset Teams", "Every pick and sit out is cleared, and the team source decides all teams again. This can't be undone.", AutoRefController.ResetTeams), !locked && AutoRefController.Pins.Count > 0);
            panel.Hint(ResetTeamsHint);
            if (panel.Fold("More Team Settings"))
                panel.Indented(() =>
                {
                    DrawSourceSettings(panel);
                    DrawNames(panel);
                });
        }

        private static void DrawSimpleSource(IPanelSurface panel, bool interactable)
        {
            TeamSource current = CasterConfig.AutoRefTeamSource.Value;
            TeamSource chosen = PresetControls.Draw(panel, "Pick Teams", teamSources, current, interactable);
            panel.Hint(CasterConfig.AutoRefTeamSource);
            if (chosen != current) CasterConfig.AutoRefTeamSource.Value = chosen;
        }

        private static void DrawSimpleSize(IPanelSurface panel, bool interactable)
        {
            var current = (A: CasterConfig.AutoRefTeamAPlayers.Value, B: CasterConfig.AutoRefTeamBPlayers.Value, Even: CasterConfig.AutoRefEvenTeams.Value);
            var chosen = PresetControls.Draw(panel, "Team Size", teamSizes, current, interactable);
            panel.Hint("How many players each team needs before the match can start.");
            if (chosen == current) return;
            CasterConfig.AutoRefTeamAPlayers.Value = chosen.A;
            CasterConfig.AutoRefTeamBPlayers.Value = chosen.B;
            CasterConfig.AutoRefEvenTeams.Value = chosen.Even;
        }

        private static void DrawSimpleFirst(IPanelSurface panel)
        {
            firstChoices[0] = AutoRefControls.SideTitle(TeamSide.A);
            firstChoices[1] = AutoRefControls.SideTitle(TeamSide.B);
            int current = CasterConfig.AutoRefCoinToss.Value ? CoinTossChoice : AutoRefController.FirstRunner == TeamSide.A ? 0 : 1;
            int chosen = panel.Choice("Who Runs First", current, firstChoices, !AutoRefController.IsRunning);
            panel.Hint("Which team runs first, or let a coin toss decide once the teams are set.");
            if (chosen == current) return;
            CasterConfig.AutoRefCoinToss.Value = chosen == CoinTossChoice;
            if (chosen != CoinTossChoice) AutoRefController.FirstRunner = chosen == 0 ? TeamSide.A : TeamSide.B;
        }

        private static void DrawTossNow(IPanelSurface panel)
        {
            panel.Button("Coin Toss Now", AutoRefController.TossCoin, !AutoRefController.IsRunning);
            panel.Hint("Pick at random which team runs first.");
        }

        private static void DrawSimplePicks(IPanelSurface panel, bool locked)
        {
            IReadOnlyList<Contestant> players = AutoRefController.Players;
            if (players.Count == 0)
            {
                panel.Label(NoPlayers);
                return;
            }
            pickChoices[1] = AutoRefControls.SideTitle(TeamSide.A);
            pickChoices[2] = AutoRefControls.SideTitle(TeamSide.B);
            foreach (Contestant player in players)
            {
                int current = AutoRefController.Pins.TryGetValue(player.Key, out TeamPin pin) ? ChoiceOf(pin) : AutomaticChoice;
                int chosen = panel.Choice(player.Name, current, pickChoices, !locked);
                panel.Hint("Leave on Auto, or put this player on a team yourself.");
                if (chosen != current) AutoRefController.Pin(player.Key, PinOf(chosen));
            }
        }

        private static int ChoiceOf(TeamPin pin) => pin switch
        {
            TeamPin.A => 1,
            TeamPin.B => 2,
            _ => 3
        };

        private static TeamPin? PinOf(int choice) => choice switch
        {
            1 => TeamPin.A,
            2 => TeamPin.B,
            3 => TeamPin.Out,
            _ => null
        };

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
            DrawSourceSettings(panel);
        }

        private static void DrawSourceSettings(IPanelSurface panel)
        {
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
                OptionButton.Draw(panel, Auto, pin == null, () => AutoRefController.Pin(player.Key, null), !locked);
                panel.Hint(AutoHint);
            }
        }

        private static void PickButton(IPanelSurface panel, Contestant player, TeamPin target, string label, TeamPin? pin, bool locked, string hint)
        {
            OptionButton.Draw(panel, label, pin == target, () => AutoRefController.Pin(player.Key, target), !locked);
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
