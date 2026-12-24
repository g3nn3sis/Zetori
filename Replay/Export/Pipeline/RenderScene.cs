// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Framing;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;
using Zetori.Zfx.Shaders;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class RenderScene : IDisposable
    {
        private const int DepthBits = 24;

        private readonly RenderJob job;
        private readonly ReplayPlayer replay;
        private readonly RenderShots shots;
        private readonly RenderHud hud;
        private readonly FramingStage framing = new FramingStage();
        private readonly RenderTexture drawn;
        private readonly RenderTexture output;
        private readonly float captureDeltaTime;
        private readonly float timeScale;
        private readonly int vSync;
        private readonly int targetFrameRate;
        private Camera? camera;
        private (Pose Pose, float FieldOfView, float NearClip, CameraClearFlags Flags, Color Background) saved;
        private (float ReplayTime, float OutputTime, bool Cut) presented;
        private (Vector3 Position, Vector3 Right) ears;
        private float since;
        private float ahead;

        internal RenderScene(RenderJob job, ReplayPlayer replay)
        {
            this.job = job;
            this.replay = replay;
            captureDeltaTime = Time.captureDeltaTime;
            timeScale = Time.timeScale;
            vSync = QualitySettings.vSyncCount;
            targetFrameRate = Application.targetFrameRate;
            ahead = 1f / job.Fps;
            try
            {
                drawn = Texture(job.RenderWidth, job.RenderHeight);
                output = drawn.width == job.Width && drawn.height == job.Height ? drawn : Texture(job.Width, job.Height);
                CasterConfig.Override(RenderSettingsPlan.For(job));
                replay.BeginExport(job.Camera.ActorId);
                shots = new RenderShots(job, replay);
                hud = new RenderHud(job);
                PathGizmos.Suppressed = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Time.captureDeltaTime = ahead;
                CameraManager.Takeover = Place;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal Texture Picture => output;

        internal PictureLayout Layout { get; private set; }

        internal bool Placed { get; private set; }

        internal void Present(double replayTime, double outputTime, bool cut, double step)
        {
            Time.timeScale = 1f;
            since = ahead;
            ahead = (float)step;
            Time.captureDeltaTime = ahead;
            presented = ((float)replayTime, (float)outputTime, cut);
            Placed = false;
            replay.Present(presented.ReplayTime, cut ? -1f : since);
        }

        internal void Hold() => Time.timeScale = 0f;

        internal void Hear(ListenerTrack listener)
        {
            listener.Add(presented.OutputTime, ears.Position.ToFloat3(), ears.Right.ToFloat3());
        }

        internal void Capture(Action<AsyncGPUReadbackRequest> done)
        {
            if (!Placed) throw new InvalidOperationException("The game has no camera to render with.");
            if (output != drawn) Graphics.Blit(drawn, output);
            AsyncGPUReadback.Request(output, 0, TextureFormat.RGBA32, done);
        }

        public void Dispose()
        {
            CameraManager.Takeover = null;
            AsyncGPUReadback.WaitAllRequests();
            if (camera != null)
            {
                camera.targetTexture = null;
                camera.clearFlags = saved.Flags;
                camera.backgroundColor = saved.Background;
                camera.fieldOfView = saved.FieldOfView;
                camera.nearClipPlane = saved.NearClip;
                camera.transform.SetPositionAndRotation(saved.Pose.position, saved.Pose.rotation);
                camera = null;
            }
            hud?.Dispose();
            framing.Dispose();
            replay.EndExport();
            CasterConfig.EndOverride();
            PathGizmos.Suppressed = false;
            Time.captureDeltaTime = captureDeltaTime;
            Time.timeScale = timeScale;
            QualitySettings.vSyncCount = vSync;
            Application.targetFrameRate = targetFrameRate;
            if (output != drawn) Release(output);
            Release(drawn);
        }

        private void Place(CameraWrapper wrapper)
        {
            PathGizmos.Suppressed = true;
            if (camera != wrapper.Camera) Adopt(wrapper.Camera);
            Camera view = wrapper.Camera;
            view.nearClipPlane = CasterConfig.NearClipPlane.Value;
            if (presented.Cut)
            {
                framing.Reset();
                ZfxController.Cut();
            }
            shots.Place(view, presented.ReplayTime, presented.OutputTime, since, presented.Cut);
            Layout = framing.Compose(view, (float)job.Width / job.Height, shots.Subject, since, 0f);
            hud.Attach(view);
            ears = (view.transform.position, view.transform.right);
            Placed = true;
        }

        private void Adopt(Camera view)
        {
            camera = view;
            saved = (new Pose(view.transform.position, view.transform.rotation), view.fieldOfView, view.nearClipPlane, view.clearFlags, view.backgroundColor);
            view.targetTexture = drawn;
            if (job.Format != RenderFormat.TransparentPngSequence) return;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
        }

        private static RenderTexture Texture(int width, int height)
        {
            var texture = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "_Zetori Render" };
            if (texture.Create()) return texture;
            UnityEngine.Object.Destroy(texture);
            throw new InvalidOperationException($"The graphics card could not create a {width} x {height} picture.");
        }

        private static void Release(RenderTexture texture)
        {
            if (texture == null) return;
            texture.Release();
            UnityEngine.Object.Destroy(texture);
        }
    }
}
