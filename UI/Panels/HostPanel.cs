// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;

namespace Zetori.UI.Panels
{
    internal sealed class HostPanel
    {
        private const string Offline = "Not in a room";

        private readonly TagManagerPanel tagManager = new TagManagerPanel();

        internal void Draw(IPanelSurface panel)
        {
            panel.Label(RoomStatus());
            DrawMatch(panel);
            tagManager.Draw(panel);
        }

        internal static string Summary()
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null) return Offline;
            string kind = PhotonNetwork.CurrentRoom.IsVisible ? "Public" : "Private";
            return PhotonNetwork.IsMasterClient ? $"{kind}, you host" : $"{kind} room";
        }

        private static string RoomStatus()
        {
            if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null) return $"{Offline}. Host tools are for rooms you host.";
            string kind = PhotonNetwork.CurrentRoom.IsVisible ? "Public room" : "Private room";
            string host = PhotonNetwork.IsMasterClient ? "you are the host" : $"{PhotonNetwork.MasterClient?.NickName ?? "someone else"} is the host";
            return $"{kind}, {host}. The scoreboard shows on your stream; taking control of tags needs an infection room you host.";
        }

        private static void DrawMatch(IPanelSurface panel)
        {
            Scoreboard.enabled = panel.Toggle("Scoreboard", Scoreboard.enabled);
            panel.Hint(CasterConfig.ScoreboardEnabled);
            panel.Label($"{CasterConfig.ScoreboardTeamAName.Value} {CasterConfig.ScoreboardTeamAScore.Value} : {CasterConfig.ScoreboardTeamBScore.Value} {CasterConfig.ScoreboardTeamBName.Value}");
            panel.HorizontalArea(() =>
            {
                panel.Button("A -", () => Scoreboard.AddScore(Scoreboard.Team.A, -1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamAScore);
                panel.Button("A +", () => Scoreboard.AddScore(Scoreboard.Team.A, 1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamAScore);
                panel.Button("B -", () => Scoreboard.AddScore(Scoreboard.Team.B, -1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamBScore);
                panel.Button("B +", () => Scoreboard.AddScore(Scoreboard.Team.B, 1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamBScore);
            });
            panel.Label($"Timer: {Scoreboard.HalfName} {Scoreboard.TimeString}");
            panel.HorizontalArea(() =>
            {
                panel.Button(Scoreboard.Running ? "Pause" : "Start", Scoreboard.ToggleRun, !Scoreboard.Driven);
                panel.Hint("Start or pause the scoreboard timer.");
                panel.Button("Switch Half", Scoreboard.SwitchHalf, !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardHalfKey);
                panel.Button("Reset", Scoreboard.ResetTimer, !Scoreboard.Driven);
                panel.Hint("Reset the scoreboard timer.");
            });
            if (Scoreboard.Driven) panel.Label("AutoRef is running the clock and score.");
        }
    }
}
