// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.GameCamera;

namespace Zetori.Obs
{
    internal sealed class ObsSettings
    {
        internal const string Section = "OBS";

        private readonly ConfigEntry<ObsActionKind>[] actions;
        private readonly ConfigEntry<string>[] scenes;
        private readonly ConfigEntry<string>[] cameraScenes;

        internal ObsSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", false, "Connect to OBS Studio through its WebSocket server.");
            Host = config.Bind(Section, "Host", ObsEndpoint.DefaultHost, "Computer OBS runs on. 127.0.0.1 is this one. Any other address has to be confirmed.");
            Port = config.Bind(Section, "Port", ObsEndpoint.DefaultPort, new ConfigDescription("Port of the OBS WebSocket server.", new AcceptableValueRange<int>(1, ushort.MaxValue)));
            AutoReconnect = config.Bind(Section, "Reconnect Automatically", true, "Keep trying when the connection drops.");
            Automation = config.Bind(Section, "Automation", false, "Let the events below record, save the replay buffer or switch scenes. Nothing here ever starts a stream.");

            ObsTrigger[] triggers = Triggers;
            actions = new ConfigEntry<ObsActionKind>[triggers.Length];
            scenes = new ConfigEntry<string>[triggers.Length];
            for (int i = 0; i < triggers.Length; i++)
            {
                actions[i] = config.Bind(Section, $"On {Label(triggers[i])}", ObsActionKind.None, "What OBS does when this happens.");
                scenes[i] = config.Bind(Section, $"On {Label(triggers[i])} Scene", string.Empty, "Scene to switch to when the action is Switch Scene.");
            }
            string[] modes = Enum.GetNames(typeof(CameraMode));
            cameraScenes = new ConfigEntry<string>[modes.Length];
            for (int i = 0; i < modes.Length; i++)
                cameraScenes[i] = config.Bind(Section, $"Scene For {modes[i]} Camera", string.Empty, "Scene to switch to when this camera is chosen. Empty leaves the scene alone.");
        }

        internal static ObsTrigger[] Triggers { get; } =
        {
            ObsTrigger.ReplayOpened, ObsTrigger.ReplayClosed, ObsTrigger.MatchStarted, ObsTrigger.MatchEnded,
            ObsTrigger.RecordingStarted, ObsTrigger.RecordingStopped
        };

        internal ConfigEntry<bool> Enabled { get; }
        internal ConfigEntry<string> Host { get; }
        internal ConfigEntry<int> Port { get; }
        internal ConfigEntry<bool> AutoReconnect { get; }
        internal ConfigEntry<bool> Automation { get; }

        internal ConfigEntry<ObsActionKind> Action(int trigger) => actions[trigger];

        internal ConfigEntry<string> Scene(int trigger) => scenes[trigger];

        internal ConfigEntry<string> CameraScene(CameraMode mode) => cameraScenes[(int)mode];

        internal static string Label(ObsTrigger trigger) => trigger switch
        {
            ObsTrigger.ReplayOpened => "Replay Opened",
            ObsTrigger.ReplayClosed => "Replay Closed",
            ObsTrigger.MatchStarted => "Match Started",
            ObsTrigger.MatchEnded => "Match Ended",
            ObsTrigger.RecordingStarted => "Recording Started",
            ObsTrigger.RecordingStopped => "Recording Stopped",
            _ => trigger.ToString()
        };
    }
}
