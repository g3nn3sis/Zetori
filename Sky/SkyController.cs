// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared;
using Zetori.Sky.Live;
using Zetori.Sky.Live.Rendering;
using Zetori.Sky.Rendering;
using Zetori.World;

namespace Zetori.Sky
{
    internal sealed class SkyController : ObjectComponent
    {
        private const float FadeSeconds = 1.8f;
        private const float SettleSeconds = 1.5f;
        private const float DriftCycle = 0.022f;
        private const float DegreesPerTurn = 360f;
        private const float SecondsPerMinute = 60f;
        private const float HazeFalloff = 9f;
        private const float StarThreshold = 0.09f;
        private const float MaximumTime = 4096f;
        private const float NoonSlot = 5f;
        private const int SlotsPerDay = 10;

        private static SkyController? instance;

        private readonly SkySurfaces surfaces = new SkySurfaces();
        private readonly SkyMapBaker baker = new SkyMapBaker();
        private readonly LiveSky live = new LiveSky();
        private SkyTexture? shown;
        private SkyTexture? next;
        private Texture? map;
        private float fade;
        private float spun;
        private float replaceAt;
        private float liveShare;
        private float slot = NoonSlot;
        private int slotCount = SlotsPerDay;
        private long night;
        private bool raining;
        private bool mapStale = true;
        private bool matching;
        private bool matchPending;

        internal static SkyEntry? Showing => instance?.shown?.Entry;

        internal static bool Loading => instance?.next != null && instance.fade <= 0f;

        internal static string LiveStatus => instance?.live.Describe() ?? "Day";

        internal static SkyLighting? Lighting => instance != null ? instance.Describe() : null;

        private static SkySettings Settings => CasterConfig.Sky;

        private float Rotation => Mathf.Repeat(Settings.Rotation.Value / DegreesPerTurn + spun, 1f);

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            WatchSetting(Settings.MatchLight, MatchLight);
            WatchSetting(Settings.HoldTime, MatchLight);
            WatchSetting(Settings.Hour, MatchLight);
            WatchSetting(Settings.Brightness, () => mapStale = true);
            WatchSetting(Settings.Saturation, () => mapStale = true);
        }

        internal static bool Settled => instance == null || instance.ShowsChoice;

        internal static void Choose(SkyEntry entry)
        {
            Settings.Name.Value = entry.Name;
            Settings.Mode.Value = SkyMode.Chosen;
        }

        private void Update()
        {
            try { Tick(PictureClock.Step); }
            catch (Exception e) { Log.ExceptionOnce("sky", e, "Updating the sky failed"); }
        }

        private void Tick(float deltaTime)
        {
            FadeLive(deltaTime);
            if (matchPending) ApplyMatch();
            Want(Wanted());
            Fade(deltaTime);
            if (replaceAt > 0f && Time.unscaledTime >= replaceAt && Drawing) ReplaceSurfaces();
            if (shown == null) return;
            spun = Mathf.Repeat(spun + Settings.Spin.Value / DegreesPerTurn / SecondsPerMinute * deltaTime, 1f);
            Paint(shown);
        }

        private bool Drawing => shown != null || liveShare > 0f;

        private bool ShowsChoice => Settings.Mode.Value switch
        {
            SkyMode.Chosen => SkyLibrary.Find(Settings.Name.Value) is not { } wanted || (liveShare <= 0f && next == null && shown != null && shown.Entry.Matches(wanted)),
            SkyMode.DayAndNight => liveShare >= 1f,
            _ => !Drawing
        };

        private static float FadeStep(float deltaTime) => PictureClock.Paced ? 1f : deltaTime / FadeSeconds;

        private void FadeLive(float deltaTime)
        {
            bool wanted = Settings.Mode.Value == SkyMode.DayAndNight;
            if (wanted && matching != HoldsTime) MatchLight();
            bool covered = shown == null;
            float before = liveShare;
            if (wanted) liveShare = covered ? 1f : Mathf.MoveTowards(liveShare, 1f, FadeStep(deltaTime));
            else if (Settings.Mode.Value == SkyMode.Game) liveShare = 0f;
            else if (!covered) liveShare = Mathf.MoveTowards(liveShare, 0f, FadeStep(deltaTime));
            if (liveShare <= 0f)
            {
                if (before > 0f) Shader.SetGlobalVector(LiveSkyIds.Blend, Vector4.zero);
                return;
            }
            ReadClock();
            if (!live.Paint(Settings, Settings.HoldTime.Value ? SunTurn.AtHour(Settings.Hour.Value) : SunTurn.At(slot, slotCount), night, raining, Mathf.SmoothStep(0f, 1f, liveShare), deltaTime))
            {
                liveShare = 0f;
                Settings.Mode.Value = SkyMode.Game;
                return;
            }
            if (before <= 0f && covered) ReplaceSurfaces();
        }

        private void ReadClock()
        {
            if (!TimeManager.TryReadDay(out float current, out int count, out long day)) return;
            slot = current;
            slotCount = count;
            night = NightPlan.NightAt(day, current);
            raining = TimeManager.TryReadClock(out _, out bool wet) && wet;
        }

        private SkyEntry? Wanted() => Settings.Mode.Value switch
        {
            SkyMode.Chosen => SkyLibrary.Find(Settings.Name.Value),
            SkyMode.DayAndNight => liveShare < 1f ? shown?.Entry : null,
            _ => null
        };

        private void Want(SkyEntry? entry)
        {
            if (entry == null)
            {
                if (shown != null || next != null || (!Drawing && surfaces.Count > 0)) Clear();
                return;
            }
            SkyEntry? coming = next?.Entry ?? shown?.Entry;
            if (coming != null && coming.Matches(entry)) return;
            if (next != null && fade > 0f) return;
            next?.Dispose();
            next = new SkyTexture(entry);
            fade = 0f;
        }

        private void Fade(float deltaTime)
        {
            if (next == null) return;
            if (!next.Ready)
            {
                if (next.Failed) GiveUp();
                return;
            }
            if (shown == null)
            {
                Show(next);
                ReplaceSurfaces();
                return;
            }
            fade += FadeStep(deltaTime);
            mapStale = true;
            if (fade >= 1f) Show(next);
        }

        private void GiveUp()
        {
            next?.Dispose();
            next = null;
            Settings.Mode.Value = SkyMode.Game;
        }

        private void Show(SkyTexture texture)
        {
            shown?.Dispose();
            shown = texture;
            next = null;
            fade = 0f;
            mapStale = true;
            MatchLight();
        }

        private static bool HoldsTime => Settings.MatchLight.Value && Settings.HoldTime.Value && Settings.Mode.Value == SkyMode.DayAndNight;

        private void MatchLight()
        {
            bool match = HoldsTime || (Settings.MatchLight.Value && Settings.Mode.Value == SkyMode.Chosen && shown != null);
            if (!match)
            {
                if (matching) CasterConfig.StickTime.Value = false;
                matching = false;
                matchPending = false;
                return;
            }
            matchPending = true;
        }

        private void ApplyMatch()
        {
            if (!TimeManager.TryReadEnvironment(out _, out _)) return;
            matchPending = false;
            matching = true;
            if (HoldsTime) TimeManager.ShowSlot(SunTurn.SlotAt(SunTurn.AtHour(Settings.Hour.Value), slotCount));
            else if (shown != null) TimeManager.Show(shown.Entry.Moment);
            CasterConfig.StickTime.Value = true;
        }

        private void Paint(SkyTexture texture)
        {
            SkyEntry from = texture.Entry;
            SkyEntry to = next != null && fade > 0f ? next.Entry : from;
            float blend = next != null ? Mathf.SmoothStep(0f, 1f, fade) : 0f;
            Texture current = texture.Texture!;
            Texture coming = next != null && fade > 0f && next.Texture != null ? next.Texture : current;
            float time = Mathf.Repeat(Time.time, MaximumTime);
            float brightness = Settings.Brightness.Value;
            Vector3 sun = to.SunDirection(Rotation);
            Color haze = Color.Lerp(from.Haze, to.Haze, blend);
            float hazeAmount = Mathf.Clamp01(Mathf.Lerp(from.HazeAmount, to.HazeAmount, blend) * Settings.Haze.Value);
            Shader.SetGlobalTexture(SkyUniforms.First, current);
            Shader.SetGlobalTexture(SkyUniforms.Second, coming);
            Shader.SetGlobalVector(SkyUniforms.Parameters, new Vector4(blend, Rotation, brightness, HazeFalloff));
            Shader.SetGlobalVector(SkyUniforms.Motion, new Vector4(Mathf.Lerp(from.Drift, to.Drift, blend) * Settings.CloudDrift.Value, time * DriftCycle, time, 0f));
            Shader.SetGlobalVector(SkyUniforms.Tint, new Vector4(1f, 1f, 1f, Settings.Saturation.Value));
            Shader.SetGlobalVector(SkyUniforms.Haze, new Vector4(haze.linear.r, haze.linear.g, haze.linear.b, hazeAmount));
            Shader.SetGlobalVector(SkyUniforms.Stars, new Vector4(Mathf.Lerp(from.Stars, to.Stars, blend) * Settings.Stars.Value, StarThreshold, 1f, 0f));
            Shader.SetGlobalVector(SkyUniforms.Sun, new Vector4(sun.x, sun.y, sun.z, Mathf.Lerp(from.SunGlow, to.SunGlow, blend)));
            Shader.SetGlobalVector(SkyUniforms.SunColor, to.SunColor.linear);
            Shader.SetGlobalVector(SkyUniforms.Glow, new Vector4(Mathf.Lerp(from.Shimmer, to.Shimmer, blend), 0f, 0f, 0f));
            if (!mapStale) return;
            mapStale = false;
            map = baker.BakePanorama(current, coming, blend, new Vector4(1f, 1f, 1f, Settings.Saturation.Value));
        }

        private SkyLighting? Describe()
        {
            if (surfaces.Count == 0) return null;
            if (liveShare > 0.5f) return live.Lighting;
            if (shown == null || map == null) return null;
            SkyEntry entry = next != null && fade > 0.5f ? next.Entry : shown.Entry;
            return new SkyLighting(map, Rotation, Settings.Brightness.Value, entry.SunDirection(Rotation), entry.LightDirection(Rotation), entry.SunColor, entry.SunLight, entry.Haze, true, entry.Moment == SkyMoment.Night ? 1f : 0f);
        }

        private void ReplaceSurfaces()
        {
            replaceAt = 0f;
            surfaces.Replace();
        }

        private void Clear()
        {
            if (liveShare <= 0f) surfaces.Restore();
            next?.Dispose();
            next = null;
            shown?.Dispose();
            shown = null;
            map = null;
            fade = 0f;
            MatchLight();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => replaceAt = Time.unscaledTime + SettleSeconds;

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (!Drawing) return;
            if (RendersBothEyes(camera)) Shader.EnableKeyword(SkyUniforms.StereoKeyword);
            else Shader.DisableKeyword(SkyUniforms.StereoKeyword);
        }

        private static bool RendersBothEyes(Camera camera) =>
            XRSettings.isDeviceActive
            && XRSettings.stereoRenderingMode == XRSettings.StereoRenderingMode.SinglePassInstanced
            && camera.targetTexture == null
            && (!camera.TryGetComponent(out UniversalAdditionalCameraData data) || data.allowXRRendering);

        protected override void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            liveShare = 0f;
            Clear();
            live.Dispose();
            baker.Dispose();
            surfaces.Dispose();
            instance = null;
            base.OnDestroy();
        }
    }
}
