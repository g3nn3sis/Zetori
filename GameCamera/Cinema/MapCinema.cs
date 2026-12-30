// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zetori.GameCamera.Vr;
using Zetori.Shared;
using Zetori.Shared.Dynamics;

namespace Zetori.GameCamera.Cinema
{
    internal sealed class MapCinema : IDisposable
    {
        private const string ObjectName = "_Zetori Map Cinema";
        private const int Width = 1600;
        private const int Height = 380;
        private const int DepthBits = 24;
        private const float PicturesPerSecond = 40f;
        private const float ShotSeconds = 11f;
        private const float FadeSeconds = 0.9f;
        private const float MapCheckSeconds = 0.5f;
        private const float SettleSeconds = 1f;
        private const float OutOfRange = 70f;
        private const float DrawnFirst = -90f;
        private const int PicturesToDevelop = 6;
        private const int LightStep = 24;

        private static MapCinema? current;

        private readonly ShotScout scout = new ShotScout();
        private readonly Cadence cadence = new Cadence(PicturesPerSecond);
        private readonly List<float> light = new List<float>(Width / LightStep * (Height / LightStep + 1));
        private GameObject? holder;
        private Camera? camera;
        private RenderTexture? texture;
        private AsyncGPUReadbackRequest? proof;
        private Vector3 scoutedFrom;
        private int map;
        private float nextMapCheck;
        private float settledAt;
        private float played;
        private int next;
        private int pictures;
        private int refused;
        private bool showing;
        private bool cut;

        internal Texture? Picture => texture;

        internal bool Running { get; private set; }

        internal float Level { get; private set; }

        internal static bool Films(Camera filming) => current is { } cinema && cinema.camera != null && cinema.camera == filming;

        internal static bool TakeCut()
        {
            if (current is not { cut: true } cinema) return false;
            cinema.cut = false;
            return true;
        }

        internal void Tick(bool still)
        {
            if (VrCameraRig.HeadsetActive || PictureClock.Paced || CameraManager.camera is not { IsAlive: true } output || GTPlayer.Instance is not { } player || player.mainCamera == null)
            {
                Rest();
                return;
            }
            current = this;
            float now = Time.unscaledTime;
            FollowMap(player.mainCamera.transform.position, now);
            if (now < settledAt) return;
            if (!scout.Finished)
            {
                scout.Step();
                return;
            }
            if (scout.Shots.Count == 0) return;
            if (camera == null) Create();
            if (!showing) Begin(output.Camera);
            Play(still);
            camera!.enabled = cadence.Due(now);
            if (camera.enabled) pictures++;
        }

        internal void Rest()
        {
            if (camera != null && camera.enabled) camera.enabled = false;
        }

        private void FollowMap(Vector3 viewer, float now)
        {
            if (now < nextMapCheck) return;
            nextMapCheck = now + MapCheckSeconds;
            ZoneManagement? zones = ZoneManagement.instance;
            bool loading = zones != null && zones.AnyActiveLoadOps();
            int loaded = MapOf(zones);
            int layers = GTPlayer.LocomotionEnabledLayers;
            if (layers == 0 || !loading && loaded == map && (viewer - scoutedFrom).sqrMagnitude < OutOfRange * OutOfRange) return;
            map = loaded;
            scoutedFrom = viewer;
            settledAt = now + SettleSeconds;
            Stop();
            scout.Begin(viewer, layers);
        }

        private static int MapOf(ZoneManagement? zones)
        {
            int mark = 17;
            if (zones == null) return mark;
            foreach (GTZone zone in zones.activeZones) mark = mark * 31 + (int)zone;
            return mark;
        }

        private void Stop()
        {
            Rest();
            Running = showing = false;
            Level = 0f;
            next = refused = 0;
            proof = null;
        }

        private void Begin(Camera output)
        {
            camera!.cullingMask = output.cullingMask;
            camera.farClipPlane = output.farClipPlane;
            camera.clearFlags = output.clearFlags;
            camera.backgroundColor = output.backgroundColor;
            showing = cut = true;
            played = 0f;
            pictures = 0;
            proof = null;
            Level = 0f;
        }

        private void Play(bool still)
        {
            CinemaShot shot = scout.Shots[next % scout.Shots.Count];
            Pose pose = shot.At(still ? 0f : played / ShotSeconds);
            camera!.transform.SetPositionAndRotation(pose.position, pose.rotation);
            if (!IsDeveloped()) return;
            Running = true;
            played += Time.unscaledDeltaTime;
            bool single = scout.Shots.Count == 1 || still;
            float ending = single ? 1f : (ShotSeconds - played) / FadeSeconds;
            Level = Easing.SmoothStep(Mathf.Clamp01(Mathf.Min(played / FadeSeconds, ending)));
            if (played < ShotSeconds) return;
            if (single) played = ShotSeconds;
            else Next();
        }

        private void Next()
        {
            next++;
            showing = false;
        }

        private bool IsDeveloped()
        {
            if (played > 0f || refused >= scout.Shots.Count) return true;
            if (pictures < PicturesToDevelop) return false;
            if (!SystemInfo.supportsAsyncGPUReadback) return true;
            proof ??= AsyncGPUReadback.Request(texture, 0, TextureFormat.RGBA32);
            AsyncGPUReadbackRequest request = proof.Value;
            if (!request.done) return false;
            if (request.hasError || !IsFlat(request)) return true;
            refused++;
            Next();
            return false;
        }

        private bool IsFlat(AsyncGPUReadbackRequest request)
        {
            var pixels = request.GetData<Color32>();
            light.Clear();
            for (int y = LightStep / 2; y < Height; y += LightStep)
                for (int x = LightStep / 2; x < Width; x += LightStep)
                {
                    Color32 pixel = pixels[y * Width + x];
                    light.Add((pixel.r * 0.3f + pixel.g * 0.6f + pixel.b * 0.1f) / byte.MaxValue);
                }
            return PictureRating.IsFlat(light);
        }

        private void Create()
        {
            texture = new RenderTexture(Width, Height, DepthBits) { name = ObjectName };
            holder = new GameObject(ObjectName);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.targetTexture = texture;
            camera.depth = DrawnFirst;
            camera.fieldOfView = ShotScout.FieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
        }

        public void Dispose()
        {
            if (current == this) current = null;
            scout.Forget();
            Running = showing = false;
            if (camera != null) camera.targetTexture = null;
            if (holder != null) UnityEngine.Object.Destroy(holder);
            if (texture != null)
            {
                texture.Release();
                UnityEngine.Object.Destroy(texture);
            }
            holder = null;
            camera = null;
            texture = null;
        }
    }
}
