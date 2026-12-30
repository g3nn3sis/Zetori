// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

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
        private const float FadeSeconds = 1.1f;
        private const float HeldFadeSeconds = 0.6f;
        private const float DrawnFirst = -90f;
        private const int PicturesToDevelop = 4;
        private const int LightStep = 24;

        private static MapCinema? current;

        private readonly Cadence cadence = new Cadence(PicturesPerSecond);
        private readonly List<float> light = new List<float>(Width / LightStep * (Height / LightStep + 1));
        private readonly List<Vector3> shown = new List<Vector3>();
        private readonly List<Vector3> refused = new List<Vector3>();
        private GameObject? holder;
        private Camera? camera;
        private RenderTexture? texture;
        private RenderTexture? held;
        private AsyncGPUReadbackRequest? proof;
        private CinemaShot shot;
        private int version = -1;
        private float played;
        private int pictures;
        private bool showing;
        private bool developed;
        private bool mapLeft;
        private bool cut;

        internal Texture? Picture => texture;

        internal Texture? Held => held;

        internal float Level { get; private set; }

        internal float HeldLevel { get; private set; }

        internal static bool Films(Camera filming) => current is { } cinema && cinema.camera != null && cinema.camera == filming;

        internal static bool TakeCut()
        {
            if (current is not { cut: true } cinema) return false;
            cinema.cut = false;
            return true;
        }

        internal void Tick(bool still)
        {
            if (VrCameraRig.HeadsetActive || PictureClock.Paced || CameraManager.camera is not { IsAlive: true } output)
            {
                Rest();
                return;
            }
            current = this;
            if (version != MapScout.Version) FollowMap();
            if (mapLeft) HeldLevel = Mathf.MoveTowards(HeldLevel, 0f, Time.unscaledDeltaTime / HeldFadeSeconds);
            if (!showing && !TryBegin(output.Camera))
            {
                Rest();
                return;
            }
            Play(still);
            camera!.enabled = showing && cadence.Due(Time.unscaledTime);
            if (camera.enabled) pictures++;
        }

        internal void Rest()
        {
            if (camera != null && camera.enabled) camera.enabled = false;
        }

        private void FollowMap()
        {
            version = MapScout.Version;
            shown.Clear();
            refused.Clear();
            if (!showing || MapScout.Stands(shot)) return;
            Hold();
            mapLeft = true;
        }

        private bool TryBegin(Camera output)
        {
            if (!TryPick(MapScout.Shots, out shot)) return false;
            if (camera == null) Create();
            camera!.cullingMask = output.cullingMask;
            camera.farClipPlane = output.farClipPlane;
            camera.clearFlags = output.clearFlags;
            camera.backgroundColor = output.backgroundColor;
            shown.Add(shot.From.position);
            showing = cut = true;
            developed = false;
            played = 0f;
            pictures = 0;
            proof = null;
            Level = 0f;
            return true;
        }

        private bool TryPick(IReadOnlyList<CinemaShot> shots, out CinemaShot picked)
        {
            picked = default;
            if (shots.Count == 0) return false;
            if (refused.Count >= shots.Count) refused.Clear();
            for (int round = 0; round < 2; round++)
            {
                foreach (CinemaShot offered in shots)
                {
                    if (shown.Contains(offered.From.position) || refused.Contains(offered.From.position)) continue;
                    picked = offered;
                    return true;
                }
                shown.Clear();
            }
            picked = shots[0];
            return true;
        }

        private void Play(bool still)
        {
            bool alone = still || MapScout.Finished && MapScout.Shots.Count < 2;
            float share = still ? 0f : played / ShotSeconds;
            Pose pose = shot.At(alone ? Easing.SmoothStep(Mathf.PingPong(share, 1f)) : share);
            camera!.transform.SetPositionAndRotation(pose.position, pose.rotation);
            if (!developed && !Develop()) return;
            mapLeft = false;
            played += Time.unscaledDeltaTime;
            Level = Easing.SmoothStep(Mathf.Clamp01(played / FadeSeconds));
            if (Level >= 1f) HeldLevel = 0f;
            if (played >= ShotSeconds && !alone) Hold();
        }

        private void Hold()
        {
            if (Level > 0f && texture != null)
            {
                Graphics.Blit(texture, held);
                HeldLevel = 1f;
            }
            showing = false;
            Level = 0f;
        }

        private bool Develop()
        {
            if (pictures < PicturesToDevelop) return false;
            developed = true;
            if (refused.Count + 1 >= MapScout.Shots.Count || !SystemInfo.supportsAsyncGPUReadback) return true;
            proof ??= AsyncGPUReadback.Request(texture, 0, TextureFormat.RGBA32);
            AsyncGPUReadbackRequest request = proof.Value;
            developed = request.done;
            if (!developed) return false;
            if (request.hasError || !IsFlat(request)) return true;
            refused.Add(shot.From.position);
            showing = false;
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
            held = new RenderTexture(Width, Height, 0) { name = ObjectName };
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
            showing = false;
            Level = HeldLevel = 0f;
            if (camera != null) camera.targetTexture = null;
            if (holder != null) UnityEngine.Object.Destroy(holder);
            Discard(texture);
            Discard(held);
            holder = null;
            camera = null;
            texture = held = null;
        }

        private static void Discard(RenderTexture? picture)
        {
            if (picture == null) return;
            picture.Release();
            UnityEngine.Object.Destroy(picture);
        }
    }
}
