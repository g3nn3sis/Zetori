// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Mic.Ducking;
using Zetori.Replay;
using Zetori.Replay.Mixer;
using Zetori.Replay.Playback;
using Zetori.Shared;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels
{
    internal sealed class MixerPanel
    {
        private const float Percent = 0.01f;
        private const float FullVolume = 100f;
        private const float MaxPercent = 200f;
        private const float VolumeStep = 5f;
        private const float DeviceRefreshSeconds = 3f;
        private const string VoiceChat = "Voice Chat";

        private const string NoReplay = "Play a replay to mix its voices and sounds.";
        private const string MasterHint = "Volume of every voice and sound in this replay.";
        private const string NormaliseHint = "Bring quiet and loud voices closer to the same level.";
        private const string VolumeHint = "Volume of this channel in this replay. Saved with the replay.";
        private const string MuteHint = "Silence this channel.";
        private const string SoloHint = "Hear only the soloed channels.";
        private const string ResetHint = "Put this channel back to full volume.";
        private const string ResetAllHint = "Put every channel of this replay back to its starting settings.";
        private const string TestHint = "Act as if you were speaking for two seconds.";

        private readonly List<string> devices = new List<string>();
        private float refreshDevicesAt;

        private static DuckingSettings Settings => CasterConfig.Ducking;

        internal void Draw(IPanelSurface panel)
        {
            ReplayPlayer? replay = ReplaySession.Player;
            if (replay == null) panel.Label(NoReplay);
            else DrawMix(panel, replay.Mixer);
            DrawDuckingControls(panel);
        }

        internal static void DrawReplay(IPanelSurface panel)
        {
            if (ReplaySession.Player is { } replay) DrawMix(panel, replay.Mixer);
        }

        internal void DrawDuckingControls(IPanelSurface panel)
        {
            Settings.Enabled.Value = panel.FoldToggle("Ducking", Settings.Enabled.Value, out bool open);
            panel.Hint(Settings.Enabled);
            if (open) panel.Indented(() => DrawDucking(panel));
        }

        private static void DrawMix(IPanelSurface panel, ReplayMixer mixer)
        {
            MixerState state = mixer.State;
            if (Volume(panel, "Master", state.Master, MasterHint)) mixer.Changed();
            panel.ProgressBar(Decibels.Meter(mixer.MasterLevel));
            bool normalise = panel.Toggle("Even Out Voices", state.Normalise);
            panel.Hint(NormaliseHint);
            if (normalise != state.Normalise)
            {
                state.Normalise = normalise;
                mixer.Changed();
            }
            DrawChannel(panel, mixer, mixer.Effects);
            foreach (MixerStrip strip in mixer.Voices) DrawChannel(panel, mixer, strip);
            panel.Button("Reset All", () => panel.Confirm("Reset Mixer", "Every volume, mute and solo in this replay's mix goes back to normal. This can't be undone.", () =>
            {
                state.ResetAll();
                mixer.Changed();
            }));
            panel.Hint(ResetAllHint);
        }

        private static void DrawChannel(IPanelSurface panel, ReplayMixer mixer, MixerStrip strip)
        {
            MixerChannel channel = mixer.Channel(strip);
            if (Volume(panel, strip.Name, channel, VolumeHint)) mixer.Changed();
            panel.ProgressBar(Decibels.Meter(strip.Level));
            using (panel.Row())
            {
                panel.Button(channel.Muted ? "Unmute" : "Mute", () =>
                {
                    channel.Muted = !channel.Muted;
                    mixer.Changed();
                });
                panel.Hint(MuteHint);
                panel.Button(channel.Solo ? "Unsolo" : "Solo", () =>
                {
                    mixer.State.SetSolo(channel, !channel.Solo);
                    mixer.Changed();
                });
                panel.Hint(SoloHint);
                panel.Button("Reset", () =>
                {
                    mixer.State.Reset(channel);
                    mixer.Changed();
                }, !channel.IsDefault);
                panel.Hint(ResetHint);
            }
        }

        private static bool Volume(IPanelSurface panel, string label, MixerChannel channel, string hint)
        {
            float shown = Mathf.Round(channel.Volume * FullVolume);
            float chosen = panel.Slider(label, shown, 0f, MaxPercent, "F0", "%", VolumeStep);
            panel.Hint(hint);
            if (Mathf.Approximately(chosen, shown)) return false;
            channel.Volume = chosen * Percent;
            return true;
        }

        private void DrawDucking(IPanelSurface panel)
        {
            EnumChoice.Draw(panel, "Strength", Settings.Preset);
            if (Settings.Preset.Value == DuckingPreset.Custom) DrawCustom(panel);
            Settings.Soundboard.Value = panel.Toggle("Soundboard", Settings.Soundboard.Value);
            panel.Hint(Settings.Soundboard);
            Settings.Replay.Value = panel.Toggle("Replay", Settings.Replay.Value);
            panel.Hint(Settings.Replay);
            DrawDevice(panel);
            panel.ProgressBar(Decibels.Meter(Ducker.Level));
            panel.Label(Ducker.Ducking ? "Speaking: other audio is turned down." : "Quiet.");
            panel.Button("Test", Ducker.Test, Settings.Enabled.Value);
            panel.Hint(TestHint);
        }

        private static void DrawCustom(IPanelSurface panel)
        {
            SettingSliders.Stepped(panel, "Threshold", Settings.Threshold, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(panel, "Hysteresis", Settings.Hysteresis, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(panel, "Turn Down By", Settings.Reduction, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(panel, "Attack", Settings.Attack, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(panel, "Hold", Settings.Hold, 1f, 0.05f, "F2", "s");
            SettingSliders.Stepped(panel, "Release", Settings.Release, 1f, 0.05f, "F2", "s");
        }

        private void DrawDevice(IPanelSurface panel)
        {
            if (Time.unscaledTime >= refreshDevicesAt) RefreshDevices();
            int current = Mathf.Max(0, devices.IndexOf(Settings.Device.Value));
            int chosen = panel.Choice("Microphone", current, devices);
            panel.Hint(Settings.Device);
            if (chosen != current) Settings.Device.Value = chosen == 0 ? string.Empty : devices[chosen];
        }

        private void RefreshDevices()
        {
            refreshDevicesAt = Time.unscaledTime + DeviceRefreshSeconds;
            devices.Clear();
            devices.Add(VoiceChat);
            devices.AddRange(Microphone.devices);
            string chosen = Settings.Device.Value;
            if (chosen.Length > 0 && !devices.Contains(chosen)) devices.Add(chosen);
        }
    }
}
