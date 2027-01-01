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
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class MixerSection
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

        internal void Draw(IControlSurface surface)
        {
            ReplayPlayer? replay = ReplaySession.Player;
            if (replay == null) surface.Label(NoReplay);
            else DrawMix(surface, replay.Mixer);
            DrawDuckingControls(surface);
        }

        internal static void DrawReplay(IControlSurface surface)
        {
            if (ReplaySession.Player is { } replay) DrawMix(surface, replay.Mixer);
        }

        internal void DrawDuckingControls(IControlSurface surface)
        {
            Settings.Enabled.Value = surface.FoldToggle("Ducking", Settings.Enabled.Value, out bool open);
            surface.Hint(Settings.Enabled);
            if (open) surface.Indented(() => DrawDucking(surface));
        }

        private static void DrawMix(IControlSurface surface, ReplayMixer mixer)
        {
            MixerState state = mixer.State;
            if (Volume(surface, "Master", state.Master, MasterHint)) mixer.Changed();
            surface.ProgressBar(Decibels.Meter(mixer.MasterLevel));
            bool normalise = surface.Toggle("Even Out Voices", state.Normalise);
            surface.Hint(NormaliseHint);
            if (normalise != state.Normalise)
            {
                state.Normalise = normalise;
                mixer.Changed();
            }
            DrawChannel(surface, mixer, mixer.Effects);
            foreach (MixerStrip strip in mixer.Voices) DrawChannel(surface, mixer, strip);
            surface.Button("Reset All", () => surface.Confirm("Reset Mixer", "Every volume, mute and solo in this replay's mix goes back to normal. This can't be undone.", () =>
            {
                state.ResetAll();
                mixer.Changed();
            }));
            surface.Hint(ResetAllHint);
        }

        private static void DrawChannel(IControlSurface surface, ReplayMixer mixer, MixerStrip strip)
        {
            MixerChannel channel = mixer.Channel(strip);
            if (Volume(surface, strip.Name, channel, VolumeHint)) mixer.Changed();
            surface.ProgressBar(Decibels.Meter(strip.Level));
            using (surface.Row())
            {
                surface.Button(channel.Muted ? "Unmute" : "Mute", () =>
                {
                    channel.Muted = !channel.Muted;
                    mixer.Changed();
                });
                surface.Hint(MuteHint);
                surface.Button(channel.Solo ? "Unsolo" : "Solo", () =>
                {
                    mixer.State.SetSolo(channel, !channel.Solo);
                    mixer.Changed();
                });
                surface.Hint(SoloHint);
                surface.Button("Reset", () =>
                {
                    mixer.State.Reset(channel);
                    mixer.Changed();
                }, !channel.IsDefault);
                surface.Hint(ResetHint);
            }
        }

        private static bool Volume(IControlSurface surface, string label, MixerChannel channel, string hint)
        {
            float shown = Mathf.Round(channel.Volume * FullVolume);
            float chosen = surface.Slider(label, shown, 0f, MaxPercent, "F0", "%", VolumeStep);
            surface.Hint(hint);
            if (Mathf.Approximately(chosen, shown)) return false;
            channel.Volume = chosen * Percent;
            return true;
        }

        private void DrawDucking(IControlSurface surface)
        {
            EnumChoice.Draw(surface, "Strength", Settings.Preset);
            if (Settings.Preset.Value == DuckingPreset.Custom) DrawCustom(surface);
            Settings.Soundboard.Value = surface.Toggle("Soundboard", Settings.Soundboard.Value);
            surface.Hint(Settings.Soundboard);
            Settings.Replay.Value = surface.Toggle("Replay", Settings.Replay.Value);
            surface.Hint(Settings.Replay);
            DrawDevice(surface);
            surface.ProgressBar(Decibels.Meter(Ducker.Level));
            surface.Label(Ducker.Ducking ? "Speaking: other audio is turned down." : "Quiet.");
            surface.Button("Test", Ducker.Test, Settings.Enabled.Value);
            surface.Hint(TestHint);
        }

        private static void DrawCustom(IControlSurface surface)
        {
            SettingSliders.Stepped(surface, "Threshold", Settings.Threshold, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(surface, "Hysteresis", Settings.Hysteresis, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(surface, "Turn Down By", Settings.Reduction, 1f, 1f, "F0", "dB");
            SettingSliders.Stepped(surface, "Attack", Settings.Attack, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(surface, "Hold", Settings.Hold, 1f, 0.05f, "F2", "s");
            SettingSliders.Stepped(surface, "Release", Settings.Release, 1f, 0.05f, "F2", "s");
        }

        private void DrawDevice(IControlSurface surface)
        {
            if (Time.unscaledTime >= refreshDevicesAt) RefreshDevices();
            int current = Mathf.Max(0, devices.IndexOf(Settings.Device.Value));
            int chosen = surface.Choice("Microphone", current, devices);
            surface.Hint(Settings.Device);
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
