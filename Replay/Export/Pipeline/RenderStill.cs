// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Playback;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderStill : IDisposable
    {
        private const int BytesPerPixel = 4;

        private readonly RenderJob job;
        private readonly ReplayPlayer replay;
        private readonly RenderClock clock;
        private readonly RenderFrameSlot slot;
        private readonly RenderScene scene;
        private int warmed;
        private bool presented;
        private bool captured;

        internal RenderStill(RenderJob job, ReplayPlayer replay)
        {
            this.job = job;
            this.replay = replay;
            clock = RenderClock.For(job);
            slot = new RenderFrameSlot(new byte[checked(job.Width * job.Height * BytesPerPixel)]);
            Picture = new Texture2D(job.Width, job.Height, TextureFormat.RGBA32, false) { name = "_Zetori Export Preview", hideFlags = HideFlags.DontUnloadUnusedAsset };
            scene = new RenderScene(job, replay);
        }

        internal Texture2D Picture { get; }

        internal bool Update()
        {
            if (ReplaySession.Player != replay) throw new InvalidOperationException("The replay was closed before the preview finished.");
            double start = clock.Frame(0).ReplayTime;
            if (warmed < clock.WarmUpFrames)
            {
                scene.Present(clock.WarmUpTime(0, warmed), 0.0, warmed == 0, 1.0 / clock.Fps);
                warmed++;
            }
            else if (!presented)
            {
                scene.Present(start, 0.0, clock.WarmUpFrames == 0, 1.0 / clock.Fps);
                presented = true;
            }
            else if (!captured)
            {
                slot.Expect(scene.Layout, true);
                scene.Capture(slot.Received);
                scene.Hold();
                captured = true;
            }
            else if (slot.Ready)
            {
                if (slot.Failed) throw new IOException("The preview could not be read back from the graphics card.");
                slot.Composite(job.Width, job.Height);
                Picture.LoadRawTextureData(slot.Pixels);
                Picture.Apply();
                return true;
            }
            else scene.Hold();
            return false;
        }

        public void Dispose() => scene.Dispose();
    }
}
