// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Pun;
using Zetori.Base.Config;
using Zetori.Hud.Overlays;
using Zetori.UI.Icons;
using Zetori.UI.InGame;
using Zetori.UI.Sections.Controls;
using Zetori.Player;

namespace Zetori.UI.Sections
{
    internal sealed class HostSection
    {
        private const string Offline = "Not in a room";

        private readonly TagManagerSection tagManager = new TagManagerSection();

        internal void Draw(IControlSurface surface)
        {
            surface.Label(RoomStatus());
            DrawMatch(surface);
            tagManager.Draw(surface);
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

        private static void DrawScore(InGameSurface surface)
        {
            using (surface.Row())
            {
                surface.Stat(CasterConfig.ScoreboardTeamAScore.Value.ToString(), CasterConfig.ScoreboardTeamAName.Value, (int)IconGlyph.Flag);
                surface.Stat(CasterConfig.ScoreboardTeamBScore.Value.ToString(), CasterConfig.ScoreboardTeamBName.Value, (int)IconGlyph.Trophy);
            }
        }

        private static void DrawMatch(IControlSurface surface)
        {
            ScoreboardControls.DrawToggle(surface);
            if (surface is InGameSurface headset) DrawScore(headset);
            else surface.Label($"{CasterConfig.ScoreboardTeamAName.Value} {CasterConfig.ScoreboardTeamAScore.Value} : {CasterConfig.ScoreboardTeamBScore.Value} {CasterConfig.ScoreboardTeamBName.Value}");
            using (surface.Row())
            {
                surface.Button("A -", () => Scoreboard.AddScore(Scoreboard.Team.A, -1), !Scoreboard.Driven);
                surface.Hint(CasterConfig.ScoreboardTeamAScore);
                surface.Button("A +", () => Scoreboard.AddScore(Scoreboard.Team.A, 1), !Scoreboard.Driven);
                surface.Hint(CasterConfig.ScoreboardTeamAScore);
                surface.Button("B -", () => Scoreboard.AddScore(Scoreboard.Team.B, -1), !Scoreboard.Driven);
                surface.Hint(CasterConfig.ScoreboardTeamBScore);
                surface.Button("B +", () => Scoreboard.AddScore(Scoreboard.Team.B, 1), !Scoreboard.Driven);
                surface.Hint(CasterConfig.ScoreboardTeamBScore);
            }
            ScoreboardControls.DrawTimer(surface);
        }
    }
}
