// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;

namespace Zetori.UI.Sounds
{
    internal sealed class InteractionSounds : ObjectComponent
    {
        private static InteractionSounds? instance;
        private InteractionAudio? audioPlayer;

        protected override void Awake()
        {
            base.Awake();
            try
            {
                audioPlayer = new InteractionAudio(gameObject);
                instance = this;
            }
            catch (Exception e) { Log.ExceptionOnce("interaction-audio-init", e, "Preparing interface sounds failed"); }
        }

        internal static void Play(InteractionCue cue)
        {
            if (!CasterConfig.InteractionSoundsEnabled.Value) return;
            InteractionSounds? player = instance;
            if (player == null || !player.isActiveAndEnabled || player.audioPlayer == null) return;
            player.audioPlayer.Volume = CasterConfig.InteractionVolume.Value;
            try { player.audioPlayer.Play(cue); }
            catch (Exception e) { Log.ExceptionOnce("interaction-audio-play", e, "Playing an interface sound failed"); }
        }

        protected override void OnShutdown()
        {
            if (instance == this) instance = null;
            audioPlayer?.Dispose();
            audioPlayer = null;
        }
    }
}
