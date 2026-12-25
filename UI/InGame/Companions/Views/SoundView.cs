// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Mic;
using Zetori.Mic.Soundboard;
using Zetori.Mic.TextToSpeech;
using Zetori.Replay;
using Zetori.Replay.Mixer;
using Zetori.Replay.Playback;
using Zetori.Shared;
using Zetori.Shared.Audio;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class SoundView : ICompanionView
    {
        private const string Title = "Your Mic";
        private const string MixTitle = "Replay Mix";
        private const string QuietText = "Quiet";
        private const string TalkingText = "Talking";
        private const string SpeechText = "Your typed line";
        private const string NothingPlaying = "Nothing playing";
        private const string StopHint = "Stop the sound.";
        private const string PlayHint = "Play this sound to the room through your mic.";
        private const string NoSounds = "Add sounds on the Soundboard page and play them from here.";
        private const int TrailLength = 34;
        private const float TrailInterval = 0.045f;
        private const float TalkingLevel = 0.35f;
        private const float QuietDelay = 0.4f;
        private const int PadColumns = 2;
        private const int MostPads = 6;
        private const int MostVoices = 7;
        private const float NameWeight = 1.35f;
        private const float MeterWeight = 1f;
        private const float PlayingWeight = 3f;
        private const float LiveHeight = InGameMetrics.WaveHeight + InGameMetrics.ButtonHeight + InGameMetrics.SliderHeight + InGameMetrics.RowGap * 3f;
        private const float PadPitch = InGameMetrics.ButtonHeight + InGameMetrics.RowGap;
        private const float MeterPitch = InGameMetrics.SliderHeight + InGameMetrics.RowGap;

        private readonly LevelTrail trail = new LevelTrail(TrailLength, TrailInterval);
        private readonly List<(string Name, Action Play)> pads = new List<(string Name, Action Play)>();
        private readonly Action stop = StopAll;
        private string[]? padsFrom;
        private string status = QuietText;
        private float talkedAt = float.NegativeInfinity;

        public float Height
        {
            get
            {
                if (ReplaySession.Player is ReplayPlayer replay) return CompanionHeight.Chrome + (VoicesOf(replay) + 1) * MeterPitch;
                float sounds = pads.Count == 0 ? HeightOf(NoSounds) : (pads.Count + PadColumns - 1) / PadColumns * PadPitch;
                return CompanionHeight.Chrome + LiveHeight + HeightOf(status) + sounds;
            }
        }

        public void Draw(InGameSurface surface)
        {
            if (ReplaySession.Player is ReplayPlayer replay) DrawMix(surface, replay.Mixer);
            else DrawMicrophone(surface);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => trail.Clear();

        private static float HeightOf(string text) => InGameMetrics.LabelHeight(text, CompanionWing.ContentWidth);

        private static int VoicesOf(ReplayPlayer replay) => Mathf.Min(MostVoices, replay.Mixer.Voices.Count);

        private void DrawMicrophone(InGameSurface surface)
        {
            float level = Decibels.Meter(MicLevel.Read());
            float now = Time.unscaledTime;
            trail.Hear(level, now);
            if (level > TalkingLevel) talkedAt = now;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Wave(trail);
            string notice = MicOutput.Notice;
            status = notice.Length > 0 ? notice : now - talkedAt < QuietDelay ? TalkingText : QuietText;
            surface.Label(status);
            DrawPlaying(surface);
            DrawPads(surface);
        }

        private void DrawPlaying(InGameSurface surface)
        {
            bool sound = MicOutput.IsPlaying(MicLane.Sound);
            bool speech = !sound && MicOutput.IsPlaying(MicLane.Speech);
            using (surface.Row())
            {
                surface.Weighted(PlayingWeight);
                surface.Reading(sound ? SoundboardPlayer.Playing : speech ? SpeechText : NothingPlaying, string.Empty);
                surface.Button("Stop", stop, SoundboardPlayer.IsBusy || TypedSpeech.IsBusy);
                surface.Hint(StopHint);
            }
            surface.ProgressBar(sound ? MicOutput.Progress(MicLane.Sound) : speech ? MicOutput.Progress(MicLane.Speech) : 0f);
        }

        private void DrawPads(InGameSurface surface)
        {
            ReadPads();
            if (pads.Count == 0)
            {
                surface.Label(NoSounds);
                return;
            }
            bool free = !RefereeVoice.HasPriority;
            for (int first = 0; first < pads.Count; first += PadColumns)
            {
                using (surface.Row())
                {
                    for (int i = first; i < first + PadColumns; i++)
                    {
                        if (i >= pads.Count)
                        {
                            surface.Spacer();
                            continue;
                        }
                        surface.Button(pads[i].Name, pads[i].Play, free);
                        surface.Hint(PlayHint);
                    }
                }
            }
        }

        private void ReadPads()
        {
            string[] files = SoundLibrary.Files;
            if (ReferenceEquals(files, padsFrom)) return;
            padsFrom = files;
            pads.Clear();
            foreach (string file in files.Take(MostPads)) pads.Add((SoundLibrary.NameOf(file), () => SoundboardPlayer.Play(file)));
        }

        private static void DrawMix(InGameSurface surface, ReplayMixer mixer)
        {
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(MixTitle, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            DrawMeter(surface, "Everything", mixer.MasterLevel);
            for (int i = 0; i < mixer.Voices.Count && i < MostVoices; i++) DrawMeter(surface, mixer.Voices[i].Name, mixer.Voices[i].Level);
        }

        private static void DrawMeter(InGameSurface surface, string name, float level)
        {
            using (surface.Row())
            {
                surface.Weighted(NameWeight);
                surface.Reading(name, string.Empty);
                surface.Weighted(MeterWeight);
                surface.ProgressBar(Decibels.Meter(level));
            }
        }

        private static void StopAll()
        {
            SoundboardPlayer.Stop();
            TypedSpeech.Stop();
        }
    }
}
