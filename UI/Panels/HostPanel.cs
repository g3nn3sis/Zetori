// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.UI.Panels.Controls;
using Zetori.Player;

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
            var room = LiveRoom.Current;
            if (room == null) return Offline;
            string kind = room.IsVisible ? "Public" : "Private";
            return PhotonNetwork.IsMasterClient ? $"{kind}, you host" : $"{kind} room";
        }

        private static string RoomStatus()
        {
            var room = LiveRoom.Current;
            if (room == null) return $"{Offline}. Host tools are for rooms you host.";
            string kind = room.IsVisible ? "Public room" : "Private room";
            string host = PhotonNetwork.IsMasterClient ? "you are the host" : $"{(PhotonNetwork.MasterClient is { } master ? PlayerNames.Show(master.NickName) : "someone else")} is the host";
            return $"{kind}, {host}. The scoreboard shows on your stream; taking control of tags needs a private infection room you host.";
        }

        private static void DrawMatch(IPanelSurface panel)
        {
            ScoreboardControls.DrawToggle(panel);
            panel.Label($"{CasterConfig.ScoreboardTeamAName.Value} {CasterConfig.ScoreboardTeamAScore.Value} : {CasterConfig.ScoreboardTeamBScore.Value} {CasterConfig.ScoreboardTeamBName.Value}");
            using (panel.Row())
            {
                panel.Button("A -", () => Scoreboard.AddScore(Scoreboard.Team.A, -1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamAScore);
                panel.Button("A +", () => Scoreboard.AddScore(Scoreboard.Team.A, 1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamAScore);
                panel.Button("B -", () => Scoreboard.AddScore(Scoreboard.Team.B, -1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamBScore);
                panel.Button("B +", () => Scoreboard.AddScore(Scoreboard.Team.B, 1), !Scoreboard.Driven);
                panel.Hint(CasterConfig.ScoreboardTeamBScore);
            }
            ScoreboardControls.DrawTimer(panel);
        }
    }
}
