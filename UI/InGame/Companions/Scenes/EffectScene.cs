// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Effects;

namespace Zetori.UI.InGame.Companions.Scenes
{
    internal sealed class EffectScene
    {
        internal const float HalfHeight = 0.72f;
        private const float Floor = -0.58f;
        private const int MostMotes = 96;
        private const int BackdropBands = 6;
        private const float MoteDepth = 0.5f;
        private const float PropDepth = 0.3f;
        private const float BurstSeconds = 1.5f;
        private const float TapSeconds = 0.9f;
        private const float ThrowSeconds = 1.7f;
        private const float RippleSeconds = 1.8f;

        private static readonly SceneColor BackdropTop = new SceneColor(0.05f, 0.06f, 0.1f);
        private static readonly SceneColor BackdropFoot = new SceneColor(0.12f, 0.13f, 0.18f);
        private static readonly SceneColor Prop = new SceneColor(0.27f, 0.2f, 0.16f);
        private static readonly SceneColor Stone = new SceneColor(0.24f, 0.25f, 0.29f);

        private readonly ISceneBrush brush;
        private EffectTuning tuning = EffectTuning.Plain;
        private SceneColor color;
        private float clock;

        internal EffectScene(ISceneBrush brush) => this.brush = brush;

        internal void Draw(EffectGroup group, EffectTuning shown, float deltaTime)
        {
            tuning = shown;
            clock += deltaTime * shown.Speed;
            color = shown.Color is { } own ? new SceneColor(own.Red, own.Green, own.Blue) : NaturalColor(group);
            DrawBackdrop();
            DrawProps(group);
            if (!shown.Shown) return;
            switch (group)
            {
                case EffectGroup.Fire: DrawFire(); break;
                case EffectGroup.TaggedPlayers: DrawDrips(); break;
                case EffectGroup.Tags: DrawBurst(0f, 0f, 26); break;
                case EffectGroup.HandTaps: DrawTaps(); break;
                case EffectGroup.Cosmetics: DrawTrail(); break;
                case EffectGroup.Throwables: DrawThrow(); break;
                case EffectGroup.Water: DrawWater(); break;
                case EffectGroup.Weather: DrawRain(); break;
                default: DrawVolcano(); break;
            }
        }

        internal static SceneColor NaturalColor(EffectGroup group) => group switch
        {
            EffectGroup.Fire => new SceneColor(1f, 0.52f, 0.12f),
            EffectGroup.TaggedPlayers => new SceneColor(1f, 0.33f, 0.08f),
            EffectGroup.Tags => new SceneColor(1f, 0.88f, 0.45f),
            EffectGroup.HandTaps => new SceneColor(0.8f, 0.74f, 0.64f),
            EffectGroup.Cosmetics => new SceneColor(0.9f, 0.78f, 1f),
            EffectGroup.Throwables => new SceneColor(0.8f, 0.92f, 1f),
            EffectGroup.Water => new SceneColor(0.55f, 0.82f, 1f),
            EffectGroup.Weather => new SceneColor(0.68f, 0.78f, 0.95f),
            _ => new SceneColor(1f, 0.45f, 0.2f)
        };

        private void DrawBackdrop()
        {
            for (int i = 0; i < BackdropBands; i++)
            {
                float height = (i + 0.5f) / BackdropBands;
                brush.Bar(0f, HalfHeight * (height * 2f - 1f), 0f, 2f, HalfHeight * 2.05f / BackdropBands, 0f, BackdropFoot.Toward(BackdropTop, height));
            }
        }

        private void DrawProps(EffectGroup group)
        {
            switch (group)
            {
                case EffectGroup.Fire:
                    brush.Bar(-0.05f, Floor + 0.03f, PropDepth, 0.62f, 0.09f, 9f, Prop);
                    brush.Bar(0.05f, Floor + 0.03f, PropDepth + 0.05f, 0.62f, 0.09f, -9f, Prop.Times(1.25f));
                    break;
                case EffectGroup.TaggedPlayers:
                    brush.Disc(0f, 0.12f, PropDepth, 0.62f, 0.56f, Stone);
                    brush.Disc(0f, 0.18f, PropDepth + 0.02f, 0.44f, 0.32f, Stone.Times(1.4f));
                    break;
                case EffectGroup.HandTaps:
                    brush.Bar(0f, Floor, PropDepth, 1.8f, 0.05f, 0f, Stone);
                    break;
                case EffectGroup.Water:
                    brush.Disc(0f, -0.28f, PropDepth, 1.7f, 0.6f, new SceneColor(0.1f, 0.24f, 0.36f));
                    break;
                case EffectGroup.Map:
                    brush.Peak(0f, Floor - 0.1f, PropDepth, 1.3f, 0.52f, Stone);
                    break;
            }
        }

        private void DrawFire()
        {
            int motes = Scaled(24);
            for (int i = 0; i < motes; i++)
            {
                float life = SceneNoise.Cycle(clock * SceneNoise.Between(i, 1, 0.5f, 0.9f) + SceneNoise.Of(i, 2));
                float spread = (1f - life) * 0.24f;
                float x = SceneNoise.Between(i, 3, -1f, 1f) * spread + (float)Math.Sin(clock * 3f + i) * 0.03f;
                Mote(x, Floor + 0.08f + life * 0.95f, 0.2f * (1f - life * 0.85f), i, color.Toward(SceneColor.White, 0.35f * (1f - life)).Times(1f - life * 0.45f));
            }
        }

        private void DrawDrips()
        {
            int motes = Scaled(20);
            for (int i = 0; i < motes; i++)
            {
                float life = SceneNoise.Cycle(clock * SceneNoise.Between(i, 1, 0.35f, 0.7f) + SceneNoise.Of(i, 2));
                float x = SceneNoise.Between(i, 3, -0.3f, 0.3f);
                Mote(x, 0.02f + SceneNoise.Between(i, 4, 0f, 0.28f) - life * life * 0.62f, 0.09f * (1f - life * 0.5f), i, color.Times(1f - life * 0.4f));
            }
        }

        private void DrawBurst(float x, float y, int motes)
        {
            float life = SceneNoise.Cycle(clock / BurstSeconds);
            float reach = 1f - (1f - life) * (1f - life) * (1f - life);
            int count = Scaled(motes);
            for (int i = 0; i < count; i++)
            {
                double angle = (i + SceneNoise.Of(i, 1) * 0.6f) / count * 2.0 * Math.PI;
                float distance = reach * SceneNoise.Between(i, 2, 0.35f, 0.72f);
                Mote(x + (float)Math.Cos(angle) * distance, y + (float)Math.Sin(angle) * distance * 0.85f - life * life * 0.12f, 0.1f * (1f - life), i, color.Toward(SceneColor.White, 0.6f * (1f - life)));
            }
        }

        private void DrawTaps()
        {
            float beat = clock / TapSeconds;
            float life = SceneNoise.Cycle(beat);
            float x = (int)Math.Floor(beat) % 2 == 0 ? -0.38f : 0.38f;
            int motes = Scaled(16);
            for (int i = 0; i < motes; i++)
            {
                double angle = SceneNoise.Of(i, 1) * Math.PI;
                float distance = (float)Math.Sqrt(life) * SceneNoise.Between(i, 2, 0.12f, 0.38f);
                Mote(x + (float)Math.Cos(angle) * distance, Floor + 0.05f + (float)Math.Sin(angle) * distance * 0.8f, 0.13f * (1f - life), i, color.Times(1f - life * 0.4f));
            }
        }

        private void DrawTrail()
        {
            int motes = Scaled(26);
            for (int i = 0; i < motes; i++)
            {
                float age = i / (float)Math.Max(1, motes);
                float when = clock * 1.6f - age * 1.9f;
                float x = (float)Math.Sin(when) * 0.62f + SceneNoise.Between(i, 1, -0.05f, 0.05f) * age * 3f;
                float y = (float)Math.Sin(when * 2f) * 0.32f - age * age * 0.18f;
                Mote(x, y, 0.1f * (1f - age), i, color.Toward(SceneColor.White, 0.7f * (1f - age)));
            }
        }

        private void DrawThrow()
        {
            float life = SceneNoise.Cycle(clock / ThrowSeconds);
            const float flight = 0.62f;
            int motes = Scaled(18);
            if (life >= flight)
            {
                float hit = (life - flight) / (1f - flight);
                for (int i = 0; i < motes; i++)
                {
                    double angle = SceneNoise.Of(i, 1) * 2.0 * Math.PI;
                    float distance = (float)Math.Sqrt(hit) * SceneNoise.Between(i, 2, 0.1f, 0.34f);
                    Mote(0.62f + (float)Math.Cos(angle) * distance * 0.8f, -0.16f + (float)Math.Sin(angle) * distance, 0.1f * (1f - hit), i, color);
                }
                return;
            }
            for (int i = motes - 1; i >= 0; i--)
            {
                float age = i / (float)motes;
                float along = life / flight - age * 0.42f;
                if (along < 0f) continue;
                Mote(-0.72f + along * 1.34f, -0.34f + along * 0.18f + 4f * along * (1f - along) * 0.56f, 0.15f * (1f - age * 0.8f), i, color.Toward(SceneColor.White, i == 0 ? 0.6f : 0f).Times(1f - age * 0.5f));
            }
        }

        private void DrawWater()
        {
            int rings = Math.Min(8, Math.Max(1, Scaled(3)));
            SceneColor water = new SceneColor(0.1f, 0.24f, 0.36f);
            for (int i = 0; i < rings && tuning.Amount > 0f; i++)
            {
                float life = SceneNoise.Cycle(clock / RippleSeconds + i / (float)rings);
                float size = Math.Min(1.5f, life * 1.2f * tuning.Size);
                float depth = PropDepth + 0.02f + (1f - life) * 0.08f;
                brush.Disc(0f, -0.28f, depth, size, size * 0.34f, water.Toward(Bright(color), 0.7f * (1f - life)));
                brush.Disc(0f, -0.28f, depth + 0.004f, size * 0.88f, size * 0.29f, water);
            }
            int drops = Scaled(12);
            for (int i = 0; i < drops; i++)
            {
                float life = SceneNoise.Cycle(clock / RippleSeconds * 1.4f + SceneNoise.Of(i, 1) * 0.3f);
                float x = SceneNoise.Between(i, 2, -0.42f, 0.42f) * life;
                Mote(x, -0.26f + 4f * life * (1f - life) * SceneNoise.Between(i, 3, 0.25f, 0.62f), 0.07f * (1f - life * 0.4f), i, color);
            }
        }

        private void DrawRain()
        {
            int motes = Scaled(30);
            float width = 0.014f * tuning.Size;
            for (int i = 0; i < motes; i++)
            {
                float life = SceneNoise.Cycle(clock * SceneNoise.Between(i, 1, 0.9f, 1.4f) + SceneNoise.Of(i, 2));
                float x = SceneNoise.Between(i, 3, -0.86f, 0.94f) - life * 0.1f;
                float length = Math.Min(0.3f, 0.13f * tuning.Size);
                float y = (HalfHeight - length) * (1f - life * 2f);
                brush.Bar(x, y, MoteDepth * SceneNoise.Between(i, 4, 0.3f, 1.4f), width, length, -5f, Bright(color));
            }
        }

        private void DrawVolcano()
        {
            int motes = Scaled(26);
            for (int i = 0; i < motes; i++)
            {
                float life = SceneNoise.Cycle(clock * SceneNoise.Between(i, 1, 0.4f, 0.65f) + SceneNoise.Of(i, 2));
                float x = SceneNoise.Between(i, 3, -0.6f, 0.6f) * life;
                float y = -0.16f + 4f * life * (1f - life) * SceneNoise.Between(i, 4, 0.4f, 0.78f) - life * 0.28f;
                Mote(x, y, 0.11f * (1f - life * 0.6f), i, color.Toward(SceneColor.White, 0.4f * (1f - life)).Times(1f - life * 0.4f));
            }
        }

        private int Scaled(int motes) => Math.Min(MostMotes, (int)Math.Round(motes * tuning.Amount));

        private void Mote(float x, float y, float size, int index, SceneColor tint)
        {
            float shown = size * tuning.Size;
            if (shown < 0.004f) return;
            float half = shown * 0.5f;
            float placedX = Inside(x, 1f - half);
            float placedY = Inside(y, HalfHeight - half);
            float depth = MoteDepth + SceneNoise.Of(index, 9) * 0.45f;
            SceneColor bright = Bright(tint);
            if (tuning.Brightness > 1.2f) brush.Disc(placedX, placedY, depth - 0.02f, shown * 1.5f, shown * 1.5f, BackdropFoot.Toward(bright, 0.4f));
            brush.Disc(placedX, placedY, depth, shown, shown, bright);
        }

        private SceneColor Bright(SceneColor tint) => tuning.Brightness <= 1f
            ? BackdropFoot.Toward(tint, tuning.Brightness)
            : tint.Times(1f + (tuning.Brightness - 1f) * 0.3f).Toward(SceneColor.White, (tuning.Brightness - 1f) * 0.18f);

        private static float Inside(float value, float limit) => Math.Max(-Math.Max(0f, limit), Math.Min(Math.Max(0f, limit), value));
    }
}
