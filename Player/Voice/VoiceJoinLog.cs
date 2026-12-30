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

        private object? room;
        private bool watching;
        private float startedAt;
        private float longestFrame;
        private int frames;
        private int receivedBefore;
        private int lostBefore;

        internal void Update()
        {
            object? current = LiveRoom.Current;
            if (!ReferenceEquals(current, room))
            {
                room = current;
                Begin(current != null);
                return;
            }
            if (!watching) return;
            frames++;
            longestFrame = Mathf.Max(longestFrame, Time.unscaledDeltaTime);
            float elapsed = Time.unscaledTime - startedAt;
            if (elapsed < WatchSeconds) return;
            watching = false;
            Report(elapsed);
        }

        private void Begin(bool joined)
        {
            watching = joined;
            startedAt = Time.unscaledTime;
            longestFrame = 0f;
            frames = 0;
            VoiceClient? client = Client();
            receivedBefore = client?.FramesReceived ?? 0;
            lostBefore = client?.FramesLost ?? 0;
        }

        private void Report(float elapsed)
        {
            VoiceClient? client = Client();
            if (client == null) return;
            Log.Info($"Voice after joining: {client.FramesReceived - receivedBefore} frames received, {client.FramesLost - lostBefore} lost, "
                + $"{frames / elapsed:0} FPS, longest frame {longestFrame * 1000f:0} ms{(ReplaySession.IsRecording ? ", recording a replay" : string.Empty)}.");
        }

        private static VoiceClient? Client()
        {
            VoiceConnection? connection = NetworkSystem.Instance != null ? NetworkSystem.Instance.VoiceConnection : null;
            return connection != null && connection.Client != null ? connection.VoiceClient : null;
        }
    }
}
