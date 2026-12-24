// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Sky.Live.Rendering;

namespace Zetori.Sky.Live
{
    internal sealed class LiveSky : IDisposable
    {
        private const float NoonTilt = 62f;
        private const float MoonTilt = 56f;
        private const float Midnight = 0.75f;
        private const float DuskSine = -0.03f;
        private const float DarkSine = -0.23f;
        private const float DayExposure = 20f;
        private const float DuskExposure = 34f;
        private const float WindPerSecond = 0.011f;
        private const float WindCycle = 3000f;
        private const float CloudChange = 0.03f;
        private const float RainClouds = 0.93f;
        private const float NightClouds = 0.75f;
        private const float HeldClouds = 0.35f;
        private const float RainShade = 0.45f;
        private const float LowestLight = 0.17f;
        private const float MapInterval = 0.2f;
        private const float MaximumTime = 2048f;
        private const int FullCloudSize = 1536;
        private const int CalmTiles = 2;
        private const int MovingTiles = 10;
        private static readonly Color MoonColor = new Color(0.55f, 0.7f, 1f);
        private static readonly (float Sine, Color Haze)[] HazeByHeight =
        {
            (-0.25f, new Color(0.13f, 0.17f, 0.25f)),
            (-0.1f, new Color(0.27f, 0.27f, 0.4f)),
            (0f, new Color(0.7f, 0.48f, 0.42f)),
            (0.12f, new Color(0.86f, 0.66f, 0.5f)),
            (0.35f, new Color(0.76f, 0.8f, 0.84f)),
            (0.9f, new Color(0.68f, 0.79f, 0.9f))
        };

        private readonly LiveSkyMaps maps;
        private SkyClock clock = new SkyClock();
        private SkyScene scene;
        private float rotation;
        private float weight;
        private LiveSkyState state;
        private Vector2 wind;
        private float clouds = -1f;
        private float rain;
        private float nextMap;
        private float brightness = 1f;
        private bool painted;

        internal LiveSky(int cloudSize = FullCloudSize) => maps = new LiveSkyMaps(cloudSize);

        internal SkyLighting? Lighting => painted && maps.Map != null
            ? new SkyLighting(maps.Map, 0f, 1f, state.LightStrength > 0f && state.Night > 0.5f ? state.Moon : state.Sun, state.LightDirection, state.LightColor, state.LightStrength * Mathf.Min(1f, brightness), state.Haze, true, state.Night)
            : null;

        internal string Describe()
        {
            float turn = clock.Turn;
            if (state.Sun.y < DuskSine) return state.MoonLight > 0.05f ? "Night, moon up" : "Night, stars out";
            if (state.Sun.y > 0.3f) return "Day";
            return turn > SunTurn.Noon && turn < 0.75f ? "Sunset" : "Sunrise";
        }

        internal void Restart()
        {
            clock = new SkyClock();
            clouds = -1f;
            rain = 0f;
            painted = false;
            maps.Restart();
        }

        internal void Reshare()
        {
            if (!painted) return;
            Share();
            maps.Share(state);
        }

        internal bool Paint(in SkyScene shown, float turned, float turn, long night, bool raining, float share, float deltaTime)
        {
            if (!maps.Prepare()) return false;
            scene = shown;
            rotation = turned;
            weight = share;
            clock.Advance(turn, night, deltaTime);
            rain = Mathf.MoveTowards(rain, raining ? 1f : 0f, CloudChange * 3f * deltaTime);
            float fair = (scene.HoldTime ? HeldClouds : clock.Plan.Clouds) * Mathf.Lerp(1f, NightClouds, state.Night);
            float wanted = Mathf.Lerp(fair, RainClouds, rain) * scene.Clouds;
            clouds = clouds < 0f ? wanted : Mathf.MoveTowards(clouds, wanted, CloudChange * 3f * deltaTime);
            wind += new Vector2(1f, 0.38f) * (WindPerSecond * scene.CloudDrift * deltaTime);
            wind = new Vector2(Mathf.Repeat(wind.x, WindCycle), Mathf.Repeat(wind.y, WindCycle));
            brightness = scene.Brightness;
            state = Read(Quaternion.Euler(0f, rotation, 0f), clock.Plan.PhaseFor(scene.Moon));
            Share();
            bool refresh = !painted || Time.unscaledTime >= nextMap || !clock.Settled;
            if (refresh) nextMap = Time.unscaledTime + MapInterval;
            maps.Bake(state, clock.Plan.Seed, clock.Settled ? CalmTiles : MovingTiles, refresh);
            painted = true;
            return true;
        }

        private LiveSkyState Read(Quaternion facing, float phase)
        {
            Vector3 sun = facing * Along(clock.Turn, NoonTilt);
            Vector3 moon = facing * Along(clock.Turn - phase, MoonTilt);
            float night = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DuskSine, DarkSine, sun.y));
            float moonLight = NightPlan.LightOf(phase) * Mathf.Clamp01(moon.y * 6f);
            float clearing = 1f - rain * RainShade;
            (float red, float green, float blue) = SunTint.At(sun.y);
            var sunColor = new Color(red, green, blue);
            float sunStrength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.02f, 0.09f, sun.y)) * clearing;
            bool moonlit = sun.y < DuskSine;
            float moonStrength = moonLight * night * 0.55f * clearing;
            Vector3 light = moonlit ? moon : sun;
            float exposure = Exposure(sun.y);
            float glow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.13f, 0.08f, sun.y));
            float risen = Mathf.Clamp01(night * 2f - 1f);
            Color bright = risen > 0f ? MoonColor.linear * (0.32f * moonLight * risen) : sunColor * (exposure * 0.62f * glow);
            Vector3 cloudLight = risen > 0f ? moon : new Vector3(sun.x, Mathf.Max(sun.y, 0.015f), sun.z).normalized;
            return new LiveSkyState
            {
                Sun = sun,
                Moon = moon,
                Night = night,
                MoonLight = moonLight,
                CloudLight = cloudLight,
                CloudColor = new Vector4(bright.r * clearing, bright.g * clearing, bright.b * clearing, 1f - rain * 0.35f),
                Weather = new Vector4(clouds, wind.x, wind.y, 0f),
                LightDirection = new Vector3(light.x, Mathf.Max(light.y, LowestLight), light.z).normalized,
                LightColor = moonlit ? MoonColor : sunColor.gamma,
                LightStrength = moonlit ? moonStrength : sunStrength,
                Haze = HazeAt(sun.y) * Mathf.Lerp(1f, 0.8f, rain)
            };
        }

        private void Share()
        {
            NightPlan plan = clock.Plan;
            float time = Mathf.Repeat(Time.time, MaximumTime);
            Quaternion facing = Quaternion.Euler(0f, rotation, 0f);
            Quaternion turning = facing * Turning(clock.Turn);
            Quaternion galaxy = turning * Quaternion.Inverse(Turning(Midnight)) * Quaternion.Euler(-plan.GalaxyHeight, plan.GalaxyTurn, plan.GalaxyRoll);
            Shader.SetGlobalVector(LiveSkyIds.Sun, new Vector4(state.Sun.x, state.Sun.y, state.Sun.z, 1f - rain * 0.85f));
            Shader.SetGlobalVector(LiveSkyIds.Moon, new Vector4(state.Moon.x, state.Moon.y, state.Moon.z, state.MoonLight));
            Shader.SetGlobalVector(LiveSkyIds.Night, new Vector4(state.Night, scene.Stars, scene.Galaxy, plan.Seed));
            Shader.SetGlobalVector(LiveSkyIds.View, new Vector4(Exposure(state.Sun.y) * (1f - rain * 0.55f), scene.Brightness, scene.Saturation, Mathf.Clamp01(scene.Haze * 0.4f)));
            Shader.SetGlobalVector(LiveSkyIds.Blend, new Vector4(maps.CloudBlend, time, weight, rain));
            Shader.SetGlobalMatrix(LiveSkyIds.Stars, Matrix4x4.Rotate(Quaternion.Inverse(turning)));
            Shader.SetGlobalMatrix(LiveSkyIds.GalaxyFrame, Matrix4x4.Rotate(Quaternion.Inverse(galaxy)));
        }

        private static Quaternion Turning(float turn) =>
            Quaternion.AngleAxis(360f * turn, new Vector3(0f, -Mathf.Cos(NoonTilt * Mathf.Deg2Rad), Mathf.Sin(NoonTilt * Mathf.Deg2Rad)));

        private static Vector3 Along(float turn, float tilt)
        {
            float angle = turn * 2f * Mathf.PI;
            float rise = Mathf.Sin(angle);
            return new Vector3(Mathf.Cos(angle), rise * Mathf.Sin(tilt * Mathf.Deg2Rad), rise * Mathf.Cos(tilt * Mathf.Deg2Rad));
        }

        private static float Exposure(float sine) => Mathf.Lerp(DuskExposure, DayExposure, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.4f, sine)));

        private static Color HazeAt(float sine)
        {
            if (sine <= HazeByHeight[0].Sine) return HazeByHeight[0].Haze;
            for (int i = 1; i < HazeByHeight.Length; i++)
            {
                if (sine > HazeByHeight[i].Sine) continue;
                return Color.Lerp(HazeByHeight[i - 1].Haze, HazeByHeight[i].Haze, Mathf.InverseLerp(HazeByHeight[i - 1].Sine, HazeByHeight[i].Sine, sine));
            }
            return HazeByHeight[HazeByHeight.Length - 1].Haze;
        }

        public void Dispose() => maps.Dispose();
    }
}
