// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;
using Zetori.Sky.Live;
using Zetori.Zfx.Shaders.Grading;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal sealed class LookScene
    {
        internal const float HalfHeight = 0.6f;
        private const float GroundLine = -0.2f;
        private const float SunReach = 0.72f;
        private const float SunRise = 0.56f;
        private const int SkyBands = 16;
        private const int GroundBands = 5;
        private const int MostStars = 34;
        private const int GalaxyClumps = 18;
        private const int MostClouds = 7;
        private const int MostPuddles = 4;
        private const int MostMist = 7;
        private const int MostDust = 16;
        private const int Shafts = 4;
        private const float EdgeFade = 0.3f;
        private const float ShadowEnd = 0.92f;
        private const float SkyDepth = 0f;
        private const float StarDepth = 0.02f;
        private const float SunDepth = 0.05f;
        private const float CloudDepth = 0.14f;
        private const float HillDepth = 0.24f;
        private const float ShaftDepth = 0.32f;
        private const float FarTreeDepth = 0.42f;
        private const float GroundDepth = 0.36f;
        private const float ShadowDepth = 0.46f;
        private const float NearTreeDepth = 0.72f;
        private const float MistDepth = 0.86f;
        private const float DustDepth = 0.98f;

        private static readonly SceneColor Leaf = new SceneColor(0.24f, 0.46f, 0.17f);
        private static readonly SceneColor DarkLeaf = new SceneColor(0.15f, 0.33f, 0.15f);
        private static readonly SceneColor Bark = new SceneColor(0.4f, 0.27f, 0.18f);
        private static readonly SceneColor Ground = new SceneColor(0.42f, 0.4f, 0.2f);
        private static readonly SceneColor Moonlight = new SceneColor(0.86f, 0.91f, 1f);
        private static readonly SceneColor GalaxyTint = new SceneColor(0.62f, 0.54f, 0.86f);
        private static readonly (float X, float Size)[] FarTrees = { (-0.88f, 0.2f), (-0.42f, 0.26f), (0.02f, 0.19f), (0.36f, 0.25f), (0.9f, 0.22f) };
        private static readonly (float X, float Size)[] NearTrees = { (-0.68f, 0.44f), (0.66f, 0.5f) };

        private readonly ISceneBrush brush;
        private ZfxLook look = new ZfxLook();
        private Daylight daylight;
        private float time;
        private float sunX;
        private float sunY;
        private float rise;

        internal LookScene(ISceneBrush brush) => this.brush = brush;

        internal void Draw(ZfxLook shown, SkyScene sky, bool paintSky, float now)
        {
            look = shown;
            time = now;
            float angle = SunTurn.AtHour(sky.Hour) * 2f * (float)Math.PI;
            rise = (float)Math.Sin(angle);
            sunX = (float)Math.Cos(angle) * SunReach;
            sunY = GroundLine + rise * SunRise;
            daylight = Daylight.At(rise);
            if (paintSky) DrawSky(sky);
            DrawHills();
            DrawShafts();
            DrawGround();
            foreach ((float x, float size) in FarTrees) DrawTree(x, GroundLine + 0.02f, size, FarTreeDepth, 0.18f);
            DrawPuddles();
            foreach ((float x, float size) in NearTrees)
            {
                DrawShadow(x, size);
                DrawTree(x, GroundLine - 0.2f, size, NearTreeDepth, 0f);
            }
            DrawMist();
            DrawDust();
        }

        private void DrawSky(SkyScene sky)
        {
            float span = HalfHeight - GroundLine;
            for (int i = 0; i < SkyBands; i++)
            {
                float height = (i + 0.5f) / SkyBands;
                Bar(0f, GroundLine + height * span, SkyDepth, 2f, span / SkyBands * 1.05f, 0f, daylight.SkyAt(height));
            }
            if (daylight.Night > 0.05f) DrawNight(sky);
            if (rise > -0.08f) DrawSun();
            DrawClouds(sky.Clouds);
        }

        private void DrawNight(SkyScene sky)
        {
            for (int i = 0; i < GalaxyClumps; i++)
            {
                float along = i / (GalaxyClumps - 1f);
                float x = -0.85f + along * 1.7f;
                float y = 0.02f + along * 0.42f + SceneNoise.Between(i, 11, -0.04f, 0.04f);
                float size = SceneNoise.Between(i, 12, 0.1f, 0.2f);
                Disc(x, y, SkyDepth + 0.01f, size, size * 0.6f, SkyAround(y).Toward(GalaxyTint, 0.16f * sky.Galaxy * daylight.Night));
            }
            int stars = (int)Math.Round(MostStars * Math.Min(1f, sky.Stars / 1.5f) * daylight.Night);
            for (int i = 0; i < stars; i++)
            {
                float twinkle = 0.6f + 0.4f * (float)Math.Sin(time * SceneNoise.Between(i, 3, 1.5f, 4f) + i);
                float size = SceneNoise.Between(i, 4, 0.008f, 0.017f) * twinkle;
                Bar(SceneNoise.Between(i, 1, -0.95f, 0.95f), SceneNoise.Between(i, 2, -0.02f, 0.56f), StarDepth, size, size, 45f, SceneColor.White);
            }
            DrawMoon(sky.Moon);
        }

        private void DrawMoon(MoonChoice moon)
        {
            if (moon == MoonChoice.None) return;
            const float x = 0.32f;
            const float y = 0.34f;
            const float size = 0.17f;
            SceneColor around = SkyAround(y);
            Disc(x, y, StarDepth + 0.005f, size * 1.9f, size * 1.9f, around.Toward(Moonlight, 0.12f * daylight.Night));
            Disc(x, y, StarDepth + 0.01f, size, size, around.Toward(Moonlight, daylight.Night));
            if (moon == MoonChoice.Crescent) Disc(x - size * 0.24f, y + size * 0.1f, StarDepth + 0.015f, size * 0.88f, size * 0.88f, around);
            if (moon == MoonChoice.Half) Disc(x - size * 0.42f, y, StarDepth + 0.015f, size * 0.98f, size * 1.02f, around);
        }

        private void DrawSun()
        {
            float bloom = 1f + look[ZfxControl.Bloom] * 0.7f;
            SceneColor around = SkyAround(sunY);
            for (int ring = 3; ring >= 1; ring--)
            {
                float size = 0.14f + ring * 0.1f * bloom;
                Disc(sunX, sunY, SunDepth - ring * 0.005f, size, size, around.Toward(daylight.Light, 0.5f - ring * 0.13f));
            }
            Disc(sunX, sunY, SunDepth, 0.14f, 0.14f, daylight.Light.Toward(SceneColor.White, 0.6f));
        }

        private void DrawClouds(float amount)
        {
            int clouds = Math.Min(MostClouds, (int)Math.Round(amount * 3.4f));
            SceneColor lit = daylight.Horizon.Toward(daylight.Light.Toward(SceneColor.White, 0.45f), 0.65f).Times(1f - daylight.Night * 0.45f);
            for (int i = 0; i < clouds; i++)
            {
                float x = Drift(i, 0.012f);
                float y = SceneNoise.Between(i, 22, 0.14f, 0.48f);
                float size = SceneNoise.Between(i, 23, 0.2f, 0.34f) * AtEdge(x);
                Disc(x, y, CloudDepth, size, size * 0.3f, lit.Times(0.9f));
                Disc(x - size * 0.2f, y + size * 0.08f, CloudDepth + 0.01f, size * 0.46f, size * 0.32f, lit);
                Disc(x + size * 0.16f, y + size * 0.1f, CloudDepth + 0.02f, size * 0.54f, size * 0.38f, lit.Toward(SceneColor.White, 0.12f));
            }
        }

        private void DrawHills()
        {
            Peak(-0.45f, GroundLine, HillDepth, 1.05f, 0.27f, Aired(DarkLeaf, 0.62f));
            Peak(0.42f, GroundLine, HillDepth + 0.02f, 1.1f, 0.2f, Aired(DarkLeaf, 0.5f));
        }

        private void DrawShafts()
        {
            float strength = look[ZfxControl.LiveRays] * (1f - daylight.Night) * Math.Max(0f, Math.Min(1f, rise * 6f));
            if (strength <= 0.05f) return;
            float lean = -Math.Sign(sunX) * (18f + 24f * (1f - rise));
            for (int i = 0; i < Shafts; i++)
            {
                float sway = (float)Math.Sin(time * 0.4f + i * 1.7f) * 0.02f;
                float x = -0.45f + i * 0.3f + sway;
                SceneColor tint = Aired(DarkLeaf, 0.6f).Toward(daylight.Light, Math.Min(0.6f, 0.2f + strength * 0.2f));
                Bar(x, 0f, ShaftDepth, 0.022f + 0.012f * strength, 0.4f, lean, tint);
            }
        }

        private void DrawGround()
        {
            float depth = HalfHeight + GroundLine;
            for (int i = 0; i < GroundBands; i++)
            {
                float near = (i + 0.5f) / GroundBands;
                Bar(0f, GroundLine - near * depth, GroundDepth, 2f, depth / GroundBands * 1.05f, 0f, Aired(Ground.Times(1f - near * 0.18f), 0.32f * (1f - near)));
            }
        }

        private void DrawShadow(float x, float size)
        {
            float strength = look[ZfxControl.WorldShadows] * (daylight.Night > 0.5f ? 0.5f : 1f);
            if (strength <= 0.05f) return;
            float away = sunX > 0f ? -1f : 1f;
            float length = Math.Min(size * (0.5f + 0.9f * (1f - Math.Abs(rise))), (1f - away * x) / ShadowEnd);
            Bar(x + away * length * (ShadowEnd - 0.5f), GroundLine - 0.25f, ShadowDepth, length, size * 0.13f, -away * 12f, Aired(Ground, 0f).Times(1f - 0.55f * strength));
        }

        private void DrawPuddles()
        {
            int puddles = Math.Min(MostPuddles, (int)Math.Ceiling(look[ZfxControl.Puddles] * 5f - 0.4f));
            SceneColor water = Aired(Ground, 0.2f).Toward(Graded(daylight.SkyAt(0.25f)), 0.4f + 0.4f * Math.Min(1f, look[ZfxControl.Reflections]));
            for (int i = 0; i < puddles; i++)
            {
                float size = SceneNoise.Between(i, 31, 0.22f, 0.38f);
                float x = -0.32f + i * 0.24f;
                float y = GroundLine - 0.1f - i % 2 * 0.15f;
                brush.Disc(x, y, ShadowDepth + 0.02f, size, size * 0.24f, water);
                brush.Disc(x + size * 0.08f, y + size * 0.02f, ShadowDepth + 0.03f, size * 0.5f, size * 0.07f, water.Toward(SceneColor.White, 0.3f));
            }
        }

        private void DrawTree(float x, float foot, float size, float depth, float air)
        {
            float sway = (float)Math.Sin(time * 0.9f + x * 5f) * size * 0.018f;
            float glow = look[ZfxControl.LeafGlow] * 0.22f * (1f - daylight.Night);
            float toSun = sunX > x ? 1f : -1f;
            SceneColor leaves = Aired(Leaf, air);
            Bar(x, foot + size * 0.32f, depth, size * 0.13f, size * 0.7f, 0f, Aired(Bark, air));
            Disc(x + sway, foot + size * 0.74f, depth + 0.02f, size * 0.86f, size * 0.56f, Aired(DarkLeaf, air));
            Disc(x + sway * 1.4f - size * 0.12f * toSun, foot + size * 0.86f, depth + 0.04f, size * 0.62f, size * 0.46f, leaves);
            Disc(x + sway * 1.6f + size * 0.17f * toSun, foot + size * 0.92f, depth + 0.06f, size * 0.42f, size * 0.32f, leaves.Toward(daylight.Light, glow));
        }

        private void DrawMist()
        {
            float fog = look[ZfxControl.Fog];
            int strips = Math.Min(MostMist, (int)Math.Round(fog * 14f));
            SceneColor mist = Aired(Ground, 0.75f);
            for (int i = 0; i < strips; i++)
            {
                float x = Drift(i + 40, 0.02f);
                float width = Math.Min(SceneNoise.Between(i, 52, 0.5f, 0.8f), 2f * (1f - Math.Abs(x)));
                float y = GroundLine + SceneNoise.Between(i, 53, -0.18f, 0.03f + 0.012f * look[ZfxControl.FogHeight]);
                Disc(x, y, FarTreeDepth + 0.1f + (MistDepth - FarTreeDepth) * SceneNoise.Of(i, 54) * 0.8f, width, 0.018f + 0.035f * fog, mist);
            }
        }

        private void DrawDust()
        {
            float light = 1f - daylight.Night;
            int specks = (int)Math.Round(MostDust * Math.Min(1f, look[ZfxControl.SunDust] * 0.6f) * light);
            for (int i = 0; i < specks; i++)
            {
                float x = Drift(i + 80, 0.03f);
                float y = SceneNoise.Between(i, 62, -0.3f, 0.3f) + (float)Math.Sin(time * 0.7f + i * 2.1f) * 0.05f;
                float size = 0.012f * (0.5f + 0.5f * (float)Math.Sin(time * 2.2f + i * 1.3f)) * AtEdge(x);
                if (size > 0.002f) Bar(x, y, DustDepth, size, size, 45f, daylight.Light.Toward(SceneColor.White, 0.5f));
            }
        }

        private SceneColor Aired(SceneColor surface, float distance)
        {
            float shade = 0.72f + 0.28f * Math.Min(1f, look[ZfxControl.SunLight]);
            float air = distance * (0.35f + look[ZfxControl.Fog] * 1.3f + look[ZfxControl.DistanceHaze] * 0.6f);
            return surface.Lit(daylight.Light).Times(shade).Toward(daylight.Horizon, air);
        }

        private SceneColor SkyAround(float y) => daylight.SkyAt((y - GroundLine) / (HalfHeight - GroundLine));

        private float Drift(int index, float speed) => SceneNoise.Cycle(SceneNoise.Of(index, 21) + time * speed * SceneNoise.Between(index, 24, 0.7f, 1.3f)) * 2f - 1f;

        private static float AtEdge(float x) => Math.Max(0f, Math.Min(1f, (1f - Math.Abs(x)) / EdgeFade));

        private SceneColor Graded(SceneColor color)
        {
            (float r, float g, float b) = GradeLut.Graded(look, color.R, color.G, color.B);
            return new SceneColor(r, g, b);
        }

        private void Disc(float x, float y, float depth, float width, float height, SceneColor color)
        {
            if (width > 0.001f) brush.Disc(x, y, depth, width, height, Graded(color));
        }

        private void Bar(float x, float y, float depth, float width, float height, float degrees, SceneColor color) =>
            brush.Bar(x, y, depth, width, height, degrees, Graded(color));

        private void Peak(float x, float y, float depth, float width, float height, SceneColor color) =>
            brush.Peak(x, y, depth, width, height, Graded(color));
    }
}
