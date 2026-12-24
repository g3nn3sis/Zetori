// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player;
using Zetori.Player.Voice;
using UnityEngine;

namespace Zetori.Replay.Playback
{
    internal sealed class LiveWorldMask : IDisposable
    {
        private const float RescanInterval = 0.25f;

        private readonly HashSet<Renderer> hidden = new HashSet<Renderer>();
        private readonly HashSet<AudioSource> muted = new HashSet<AudioSource>();
        private readonly HashSet<VoiceGain> suppressedVoices = new HashSet<VoiceGain>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<AudioSource> sources = new List<AudioSource>();
        private readonly List<Renderer> rendererScratch = new List<Renderer>();
        private readonly List<AudioSource> sourceScratch = new List<AudioSource>();
        private float nextScan;
        private int rigSignature;

        internal LiveWorldMask() => Application.onBeforeRender += Hide;

        internal void Enforce()
        {
            int signature = RigSignature();
            if (Time.unscaledTime >= nextScan || signature != rigSignature) Rescan(signature);
            Hide();
        }

        private void Hide()
        {
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || renderer.forceRenderingOff) continue;
                renderer.forceRenderingOff = true;
                hidden.Add(renderer);
            }
            foreach (AudioSource source in sources)
            {
                if (source == null || source.mute) continue;
                source.mute = true;
                muted.Add(source);
            }
        }

        private static int RigSignature()
        {
            VRRig? local = NetworkedPlayerManager.LocalRig;
            int signature = local != null ? local.GetInstanceID() : 0;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
                if (rig != null) signature = unchecked(signature * 31 + rig.GetInstanceID());
            return signature;
        }

        private void Rescan(int signature)
        {
            rigSignature = signature;
            nextScan = Time.unscaledTime + RescanInterval;
            renderers.Clear();
            sources.Clear();
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) Collect(local);
            foreach (VRRig rig in VRRigCache.ActiveRigs)
                if (rig != null && rig != local) Collect(rig);
        }

        private void Collect(VRRig rig)
        {
            rig.GetComponentsInChildren(true, rendererScratch);
            renderers.AddRange(rendererScratch);
            rig.GetComponentsInChildren(true, sourceScratch);
            AudioSource? voice = rig.isOfflineVRRig ? null : RigAppearance.VoiceOf(rig);
            foreach (AudioSource source in sourceScratch)
                if (source != voice) sources.Add(source);
            if (voice == null) return;
            if (!voice.TryGetComponent(out VoiceGain gain)) gain = voice.gameObject.AddComponent<VoiceGain>();
            gain.Suppressed = true;
            suppressedVoices.Add(gain);
        }

        public void Dispose()
        {
            Application.onBeforeRender -= Hide;
            foreach (VoiceGain gain in suppressedVoices)
                if (gain != null) gain.Suppressed = false;
            suppressedVoices.Clear();
            foreach (Renderer renderer in hidden)
                if (renderer != null) renderer.forceRenderingOff = false;
            foreach (AudioSource source in muted)
                if (source != null) source.mute = false;
            hidden.Clear();
            muted.Clear();
            renderers.Clear();
            sources.Clear();
        }
    }
}
