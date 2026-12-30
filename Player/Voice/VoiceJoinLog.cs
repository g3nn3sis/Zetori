// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;
using Zetori.Base;
using Zetori.Replay;

namespace Zetori.Player.Voice
{
    internal sealed class VoiceJoinLog : ObjectComponent
    {
        private const float WatchSeconds = 15f;
        private const float SampleSeconds = 1f;

        private static VoiceJoinLog? instance;

        private readonly AudibleSources audible = new AudibleSources();
        private object? room;
        private readonly SpeakerBuffers speakers = new SpeakerBuffers();
        private volatile bool watching;
        private float joinedAt;
        private float sampledAt;
        private float longestFrame;
        private int frames;
        private int received;
        private int lost;

        internal static bool Watching => instance is { watching: true };

        protected override void Awake()
        {
            base.Awake();
            instance = this;
        }

        protected override void OnShutdown() => instance = null;

        internal void Update()
        {
            object? current = LiveRoom.Current;
            if (!ReferenceEquals(current, room))
            {
                room = current;
                watching = current != null;
                joinedAt = Time.unscaledTime;
                StartSample();
                return;
            }
            if (!watching) return;
            frames++;
            longestFrame = Mathf.Max(longestFrame, Time.unscaledDeltaTime);
            if (Time.unscaledTime - sampledAt < SampleSeconds) return;
            try { Report(); }
            catch (Exception e)
            {
                watching = false;
                Log.ExceptionOnce("voice-join-log", e, "Listening to the sounds after joining failed");
            }
            StartSample();
            watching &= Time.unscaledTime - joinedAt < WatchSeconds;
        }

        private void StartSample()
        {
            sampledAt = Time.unscaledTime;
            longestFrame = 0f;
            frames = 0;
            VoiceClient? client = Client();
            received = client?.FramesReceived ?? 0;
            lost = client?.FramesLost ?? 0;
        }

        private void Report()
        {
            VoiceClient? client = Client();
            float elapsed = Time.unscaledTime - sampledAt;
            Log.Info($"Voice {Time.unscaledTime - joinedAt:0} s after joining: {(client?.FramesReceived ?? received) - received} frames received, "
                + $"{(client?.FramesLost ?? lost) - lost} lost, {frames / elapsed:0} FPS, longest frame {longestFrame * 1000f:0} ms"
                + $"{(ReplaySession.IsRecording ? ", recording a replay" : string.Empty)}. Heard: {audible.Describe()}. Voices: {speakers.Describe()}.");
        }

        private static VoiceClient? Client()
        {
            VoiceConnection? connection = NetworkSystem.Instance != null ? NetworkSystem.Instance.VoiceConnection : null;
            return connection != null && connection.Client != null ? connection.VoiceClient : null;
        }
    }
}
