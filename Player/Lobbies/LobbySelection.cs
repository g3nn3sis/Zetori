// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaGameModes;
using GorillaNetworking;
using Zetori.Base;
using Zetori.Shared;

namespace Zetori.Player.Lobbies
{
    internal sealed class LobbySelection
    {
        private readonly List<GorillaNetworkJoinTrigger> maps = new List<GorillaNetworkJoinTrigger>();
        private readonly List<string> mapNames = new List<string>();
        private readonly List<GameModeType> modes = new List<GameModeType>();
        private readonly List<string> modeNames = new List<string>();

        internal IReadOnlyList<string> Maps => mapNames;

        internal IReadOnlyList<string> Modes => modeNames;

        internal int MapIndex { get; private set; }

        internal int ModeIndex { get; set; }

        private GorillaNetworkJoinTrigger? Selected => MapIndex >= 0 && MapIndex < maps.Count ? maps[MapIndex] : null;

        internal string? Blocker => PublicLobbies.Blocker ?? PublicLobbies.MapBlocker(Selected)
            ?? (modes.Count == 0 ? "No public game modes here." : null);

        internal void Refresh()
        {
            GorillaComputer? computer = GorillaComputer.instance;
            if (computer == null || computer.currentGameMode == null || computer.primaryTriggersByZone == null) return;
            try
            {
                int count = 0;
                foreach (GorillaNetworkJoinTrigger trigger in computer.primaryTriggersByZone.Values)
                {
                    if (!PublicLobbies.IsPublicMap(trigger)) continue;
                    if (!maps.Contains(trigger))
                    {
                        Rebuild(computer);
                        return;
                    }
                    count++;
                }
                if (count != maps.Count) Rebuild(computer);
            }
            catch (Exception e)
            {
                maps.Clear();
                mapNames.Clear();
                modes.Clear();
                modeNames.Clear();
                Log.ExceptionOnce("lobby-maps", e, "Reading public maps failed");
            }
        }

        private void Rebuild(GorillaComputer computer)
        {
            GorillaNetworkJoinTrigger? previous = Selected;
            maps.Clear();
            mapNames.Clear();
            foreach (GorillaNetworkJoinTrigger trigger in computer.primaryTriggersByZone.Values)
                if (PublicLobbies.IsPublicMap(trigger)) maps.Add(trigger);
            maps.Sort((a, b) => string.CompareOrdinal(a.networkZone, b.networkZone));
            foreach (GorillaNetworkJoinTrigger trigger in maps) mapNames.Add(DisplayNames.Humanize(trigger.networkZone));
            int index = previous != null ? maps.IndexOf(previous) : -1;
            if (index < 0 && PhotonNetworkController.Instance != null) index = maps.IndexOf(PhotonNetworkController.Instance.currentJoinTrigger);
            if (index < 0) index = maps.FindIndex(trigger => PublicLobbies.MapBlocker(trigger) == null);
            SelectMap(Math.Max(0, index));
        }

        internal void SelectMap(int index)
        {
            MapIndex = index;
            ModeIndex = 0;
            modes.Clear();
            modeNames.Clear();
            GorillaNetworkJoinTrigger? trigger = Selected;
            if (trigger == null) return;
            GameModeType current = BaseMode(trigger.GetDesiredGameModeType());
            foreach (GameModeType mode in GameMode.GameModeZoneMapping.GetModesForZone(trigger.zone, false))
            {
                GameModeType choice = BaseMode(mode);
                if (choice == GameModeType.None || choice == GameModeType.Count || modes.Contains(choice)) continue;
                if (choice == current) ModeIndex = modes.Count;
                modes.Add(choice);
                modeNames.Add(DisplayNames.Humanize(choice.ToString()));
            }
        }

        internal static GameModeType BaseMode(GameModeType mode) => mode switch
        {
            GameModeType.SuperInfect => GameModeType.Infection,
            GameModeType.SuperCasual => GameModeType.Casual,
            _ => mode
        };

        internal void Join()
        {
            if (Selected != null && ModeIndex >= 0 && ModeIndex < modes.Count)
                PublicLobbies.Join(Selected, modes[ModeIndex]);
        }
    }
}
