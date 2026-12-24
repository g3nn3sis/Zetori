// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Replay.Playback;
using Zetori.Replay.Storage;

namespace Zetori.Replay.Mixer
{
    internal sealed class ReplayMixer : IDisposable
    {
        private const float SaveDelay = 1f;

        private readonly string path;
        private readonly List<MixerStrip> voices = new List<MixerStrip>();
        private float saveAt = float.PositiveInfinity;

        internal ReplayMixer(string replayName, IReadOnlyList<ReplayPuppet> puppets)
        {
            path = Path.Combine(DataFolders.Replays, replayName + ReplayFiles.MixExtension);
            Load();
            Effects = new MixerStrip(MixerStrip.EffectsActor, "Effects", null);
            foreach (ReplayPuppet puppet in puppets)
            {
                foreach (AudioSource source in puppet.EffectSources) Effects.Add(source);
                if (puppet.Actor.Voice.Segments.Count == 0) continue;
                string name = puppet.Actor.IsLocal ? $"{puppet.Actor.Name} (your mic)" : puppet.Actor.Name;
                var strip = new MixerStrip(puppet.Actor.Id, name, puppet.Actor.Voice);
                strip.Add(puppet.VoiceSource);
                voices.Add(strip);
            }
        }

        internal MixerState State { get; } = new MixerState();

        internal IReadOnlyList<MixerStrip> Voices => voices;

        internal MixerStrip Effects { get; }

        internal float MasterLevel { get; private set; }

        internal MixerChannel Channel(MixerStrip strip) =>
            strip.Actor == MixerStrip.EffectsActor ? State.Effects : State.Player(strip.Actor);

        internal void Tick(float deltaTime, float duck)
        {
            Effects.Apply(State.Gain(State.Effects) * duck, deltaTime);
            float loudest = Effects.Level;
            foreach (MixerStrip strip in voices)
            {
                strip.Apply(State.PlayerGain(strip.Actor, State.Normalise ? strip.RecordedPeak : 0f) * duck, deltaTime);
                loudest = Math.Max(loudest, strip.Level);
            }
            MasterLevel = loudest;
            if (Time.unscaledTime >= saveAt) Save();
        }

        internal void Changed() => saveAt = Time.unscaledTime + SaveDelay;

        public void Dispose()
        {
            if (!float.IsPositiveInfinity(saveAt)) Save();
        }

        private void Load()
        {
            try
            {
                SidecarState loaded = MixerFile.Read(path, State);
                if (loaded is SidecarState.Damaged or SidecarState.Newer)
                    Log.Warning($"The mixer settings in '{Path.GetFileName(path)}' could not be read and are not used.");
            }
            catch (Exception e) { Log.Exception(e, "Reading the replay mixer settings failed"); }
        }

        private void Save()
        {
            saveAt = float.PositiveInfinity;
            try { MixerFile.Write(path, State); }
            catch (Exception e) { Log.Exception(e, "Saving the replay mixer settings failed"); }
        }
    }
}
