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
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefTeamsSection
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

        internal static void Draw(IControlSurface surface)
        {
            Match? match = AutoRefController.Current;
            if (AutoRefController.TeamsLocked && match != null) DrawLineup(surface, match);
            else DrawPreview(surface, AutoRefController.Preview);
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(surface);
                return;
            }
            DrawSource(surface);
            DrawPicks(surface);
            surface.Button("Reset Teams", () => surface.Confirm("Reset Teams", "Every pick and sit out is cleared, and the team source decides all teams again. This can't be undone.", AutoRefController.ResetTeams), !AutoRefController.TeamsLocked && AutoRefController.Pins.Count > 0);
            surface.Hint(ResetTeamsHint);
            DrawNames(surface);
            DrawRunsFirst(surface);
        }

        private static void DrawSimple(IControlSurface surface)
        {
            bool locked = AutoRefController.TeamsLocked;
            DrawSimpleSource(surface, !locked);
            DrawSimpleSize(surface, !locked);
            DrawSimpleFirst(surface);
            DrawTossNow(surface);
            DrawSimplePicks(surface, locked);
            surface.Button("Reset Teams", () => surface.Confirm("Reset Teams", "Every pick and sit out is cleared, and the team source decides all teams again. This can't be undone.", AutoRefController.ResetTeams), !locked && AutoRefController.Pins.Count > 0);
            surface.Hint(ResetTeamsHint);
            if (surface.Fold("More Team Settings"))
                surface.Indented(() =>
                {
                    DrawSourceSettings(surface);
                    DrawNames(surface);
                });
        }

        private static void DrawSimpleSource(IControlSurface surface, bool interactable)
        {
            TeamSource current = CasterConfig.AutoRefTeamSource.Value;
            TeamSource chosen = PresetControls.Draw(surface, "Pick Teams", teamSources, current, interactable);
            surface.Hint(CasterConfig.AutoRefTeamSource);
            if (chosen != current) CasterConfig.AutoRefTeamSource.Value = chosen;
        }

        private static void DrawSimpleSize(IControlSurface surface, bool interactable)
        {
            var current = (A: CasterConfig.AutoRefTeamAPlayers.Value, B: CasterConfig.AutoRefTeamBPlayers.Value, Even: CasterConfig.AutoRefEvenTeams.Value);
            var chosen = PresetControls.Draw(surface, "Team Size", teamSizes, current, interactable);
            surface.Hint("How many players each team needs before the match can start.");
            if (chosen == current) return;
            CasterConfig.AutoRefTeamAPlayers.Value = chosen.A;
            CasterConfig.AutoRefTeamBPlayers.Value = chosen.B;
            CasterConfig.AutoRefEvenTeams.Value = chosen.Even;
        }

        private static void DrawSimpleFirst(IControlSurface surface)
        {
            firstChoices[0] = AutoRefControls.SideTitle(TeamSide.A);
            firstChoices[1] = AutoRefControls.SideTitle(TeamSide.B);
            int current = CasterConfig.AutoRefCoinToss.Value ? CoinTossChoice : AutoRefController.FirstRunner == TeamSide.A ? 0 : 1;
            int chosen = surface.Choice("Who Runs First", current, firstChoices, !AutoRefController.IsRunning);
            surface.Hint("Which team runs first, or let a coin toss decide once the teams are set.");
            if (chosen == current) return;
            CasterConfig.AutoRefCoinToss.Value = chosen == CoinTossChoice;
            if (chosen != CoinTossChoice) AutoRefController.FirstRunner = chosen == 0 ? TeamSide.A : TeamSide.B;
        }

        private static void DrawTossNow(IControlSurface surface)
        {
            surface.Button("Coin Toss Now", AutoRefController.TossCoin, !AutoRefController.IsRunning);
            surface.Hint("Pick at random which team runs first.");
        }

        private static void DrawSimplePicks(IControlSurface surface, bool locked)
        {
            IReadOnlyList<Contestant> players = AutoRefController.Players;
            if (players.Count == 0)
            {
                surface.Label(NoPlayers);
                return;
            }
            pickChoices[1] = AutoRefControls.SideTitle(TeamSide.A);
            pickChoices[2] = AutoRefControls.SideTitle(TeamSide.B);
            foreach (Contestant player in players)
            {
                int current = AutoRefController.Pins.TryGetValue(player.Key, out TeamPin pin) ? ChoiceOf(pin) : AutomaticChoice;
                int chosen = surface.Choice(player.Name, current, pickChoices, !locked);
                surface.Hint("Leave on Auto, or put this player on a team yourself.");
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

        private static void DrawPreview(IControlSurface surface, TeamDetection teams)
        {
            DrawTeam(surface, TeamSide.A, teams.ColorA, teams.A);
            DrawTeam(surface, TeamSide.B, teams.ColorB, teams.B);
            if (teams.Unassigned.Count > 0) surface.Label($"Spectating: {AutoRefControls.Names(teams.Unassigned)}");
            if (!teams.Ready) surface.Label(teams.Problem);
        }

        private static void DrawTeam(IControlSurface surface, TeamSide side, RefColor color, IReadOnlyList<Contestant> players)
        {
            if (players.Count == 0) return;
            surface.Label($"{AutoRefControls.SideTitle(side)}: {AutoRefControls.Names(players)}");
            surface.ColorSwatch(new Color(color.R, color.G, color.B));
        }

        private static void DrawLineup(IControlSurface surface, Match match)
        {
            surface.Label(TeamsLocked);
            DrawLineupSide(surface, match, TeamSide.A);
            DrawLineupSide(surface, match, TeamSide.B);
        }

        private static void DrawLineupSide(IControlSurface surface, Match match, TeamSide side)
        {
            IEnumerable<string> names = match.Roster
                .Where(player => match.SideOf(player.Key) == side)
                .Select(player => match.IsBenched(player.Key) ? $"{player.Name} (sitting out)" : player.Name);
            surface.Label($"{AutoRefControls.TeamTitle(match, side)}: {string.Join(AutoRefControls.NameSeparator, names)}");
        }

        private static void DrawSource(IControlSurface surface)
        {
            AutoRefControls.Choice(surface, "Team Source", CasterConfig.AutoRefTeamSource, EnumNames.All<TeamSource>());
            DrawSourceSettings(surface);
        }

        private static void DrawSourceSettings(IControlSurface surface)
        {
            CasterConfig.AutoRefEvenTeams.Value = surface.Toggle("Even Teams", CasterConfig.AutoRefEvenTeams.Value);
            surface.Hint(CasterConfig.AutoRefEvenTeams);
            SettingSliders.Whole(surface, "Team A Players", CasterConfig.AutoRefTeamAPlayers);
            SettingSliders.Whole(surface, "Team B Players", CasterConfig.AutoRefTeamBPlayers);
            switch (CasterConfig.AutoRefTeamSource.Value)
            {
                case TeamSource.Colour:
                    RangeSlider.Draw(surface, "Color Tolerance", CasterConfig.AutoRefColorTolerance, "F2", string.Empty);
                    break;
                case TeamSource.Conditions:
                    DrawConditions(surface, TeamSide.A);
                    DrawConditions(surface, TeamSide.B);
                    break;
            }
        }

        private static void DrawConditions(IControlSurface surface, TeamSide side)
        {
            string team = AutoRefControls.ConfiguredTitle(side);
            surface.Label($"{team} gets players who match any of these:");
            bool changed = AutoRefControls.EditList(surface, AutoRefConfig.Conditions(side),
                (condition, remove) => ConditionEditor.Draw(surface, condition, PlayerProperties.ForTeams, remove, RemoveConditionHint),
                $"Add {team} Condition", AddConditionHint, PlayerCondition.For(PlayerProperty.Name), out List<PlayerCondition> edited);
            if (changed) AutoRefConfig.SetConditions(side, edited);
        }

        private static void DrawPicks(IControlSurface surface)
        {
            IReadOnlyList<Contestant> players = AutoRefController.Players;
            if (players.Count == 0)
            {
                surface.Label(NoPlayers);
                return;
            }
            bool locked = AutoRefController.TeamsLocked;
            pickScroll = surface.ScrollArea(pickScroll, PickListHeight, players.Count * PickRows, () =>
            {
                foreach (Contestant player in players) DrawPick(surface, player, locked);
            });
        }

        private static void DrawPick(IControlSurface surface, Contestant player, bool locked)
        {
            TeamPin? pin = AutoRefController.Pins.TryGetValue(player.Key, out TeamPin picked) ? picked : (TeamPin?)null;
            surface.Label($"{player.Name}: {PickStatus(player, pin)}");
            using (surface.Row())
            {
                PickButton(surface, player, TeamPin.A, AutoRefControls.SideTitle(TeamSide.A), pin, locked, PickHint);
                PickButton(surface, player, TeamPin.B, AutoRefControls.SideTitle(TeamSide.B), pin, locked, PickHint);
                PickButton(surface, player, TeamPin.Out, SitOut, pin, locked, SitOutHint);
                OptionButton.Draw(surface, Auto, pin == null, () => AutoRefController.Pin(player.Key, null), !locked);
                surface.Hint(AutoHint);
            }
        }

        private static void PickButton(IControlSurface surface, Contestant player, TeamPin target, string label, TeamPin? pin, bool locked, string hint)
        {
            OptionButton.Draw(surface, label, pin == target, () => AutoRefController.Pin(player.Key, target), !locked);
            surface.Hint(hint);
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

        private static void DrawNames(IControlSurface surface)
        {
            DrawName(surface, TeamSide.A);
            DrawName(surface, TeamSide.B);
        }

        private static void DrawName(IControlSurface surface, TeamSide side)
        {
            if (AutoRefController.TeamsLocked) return;
            var entry = AutoRefConfig.NameEntry(side);
            surface.Label($"{AutoRefControls.PlainTitle(side)} name");
            entry.Value = surface.TextField(entry.Value, TeamNameLength);
            surface.Hint(entry);
        }

        private static void DrawRunsFirst(IControlSurface surface)
        {
            bool teamAFirst = surface.Toggle("Runs First", AutoRefController.FirstRunner == TeamSide.A, AutoRefControls.SideTitle(TeamSide.A), AutoRefControls.SideTitle(TeamSide.B), !AutoRefController.IsRunning);
            AutoRefController.FirstRunner = teamAFirst ? TeamSide.A : TeamSide.B;
            surface.Hint("Which team runs in the first half of round one.");
            surface.Button("Coin Toss", AutoRefController.TossCoin, !AutoRefController.IsRunning);
            surface.Hint("Pick at random which team runs first.");
            CasterConfig.AutoRefCoinToss.Value = surface.Toggle("Toss When Teams Are Set", CasterConfig.AutoRefCoinToss.Value);
            surface.Hint(CasterConfig.AutoRefCoinToss);
        }
    }
}
