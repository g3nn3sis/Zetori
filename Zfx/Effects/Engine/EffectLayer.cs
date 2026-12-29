// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Zfx.Effects.Engine.Drawing;
using Zetori.Zfx.Effects.Tuning;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class EffectLayer : IDisposable
    {
        private const float Gravity = 9.81f;
        private const float TurbulenceSize = 1.3f;
        private const float FurthestStreak = 0.5f;

        internal const float Aim = 0.0001f;

        private static readonly List<ParticleSystemVertexStream> Streams = new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.Center, ParticleSystemVertexStream.SizeX,
            ParticleSystemVertexStream.Velocity
        };

        private readonly LayerSpec spec;
        private readonly GameObject holder;
        private readonly ParticleSystem system;
        private readonly ParticleSystemRenderer renderer;
        private readonly Material material;
        private Color? tint;
        private float speed = 1f;

        internal EffectLayer(LayerId id, Transform root, Material material)
        {
            spec = LayerSpecs.Of(id);
            this.material = material;
            holder = new GameObject($"Zetori {id}") { layer = root.gameObject.layer };
            holder.SetActive(false);
            holder.transform.SetParent(root, false);
            system = holder.AddComponent<ParticleSystem>();
            renderer = holder.GetComponent<ParticleSystemRenderer>();
            Prepare();
            Draw(id);
            holder.SetActive(true);
            system.Play();
        }

        internal bool IsAlive => system.particleCount > 0;

        internal float Fullness => (float)system.particleCount / spec.Most;

        internal static List<ParticleSystemVertexStream> VertexStreams => Streams;

        internal void Tune(in EffectTuning tuning)
        {
            tint = tuning.Color is (float red, float green, float blue) ? new Color(red, green, blue) : null;
            material.SetFloat(EffectMaterials.Glow, spec.Glow * tuning.Brightness);
            if (speed == tuning.Speed) return;
            speed = tuning.Speed;
            ParticleSystem.MainModule main = system.main;
            main.simulationSpeed = speed;
        }

        internal void SetHidden(bool hidden) => renderer.forceRenderingOff = hidden;

        internal void Emit(Vector3 place, Vector3 velocity, float size, float life, Color color) => Emit(place, velocity, new Vector2(size, size), life, color);

        internal void Emit(Vector3 place, Vector3 velocity, Vector2 size, float life, Color color)
        {
            var particle = new ParticleSystem.EmitParams
            {
                applyShapeToPosition = false,
                position = place,
                velocity = velocity,
                startSize3D = new Vector3(size.x, size.y, size.x),
                startLifetime = life,
                startColor = tint is Color own ? EffectColors.Tint(color, own) : color,
                randomSeed = EffectDice.Seed()
            };
            if (spec.Spin > 0f)
            {
                particle.rotation3D = Turns ? EffectDice.Direction() * 180f : new Vector3(0f, 0f, EffectDice.Between(-180f, 180f) * SpinShare);
                particle.angularVelocity3D = Turns ? EffectDice.Direction() * spec.Spin : new Vector3(0f, 0f, EffectDice.Between(-spec.Spin, spec.Spin));
            }
            system.Emit(particle, 1);
        }

        public void Dispose()
        {
            if (holder != null) UnityEngine.Object.Destroy(holder);
            UnityEngine.Object.Destroy(material);
        }

        private bool Turns => EffectLooks.IsSolid(spec.Look);

        private float SpinShare => spec.Look == EffectLook.Puff ? 0.12f : 1f;

        private void Prepare()
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = spec.Most;
            main.startSize3D = true;
            main.startRotation3D = true;
            main.startSpeed = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            PrepareMotion();
            PrepareLifetime();
        }

        private void PrepareMotion()
        {
            if (spec.Fall != 0f)
            {
                ParticleSystem.ForceOverLifetimeModule force = system.forceOverLifetime;
                force.enabled = true;
                force.space = ParticleSystemSimulationSpace.Local;
                force.y = -Gravity * spec.Fall;
            }
            if (spec.Drag > 0f)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = system.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.limit = float.MaxValue;
                limit.dampen = 0f;
                limit.drag = spec.Drag;
                limit.multiplyDragByParticleSize = false;
                limit.multiplyDragByParticleVelocity = false;
            }
            if (spec.Turbulence <= 0f) return;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.frequency = TurbulenceSize;
            noise.strength = spec.Turbulence;
            noise.scrollSpeed = 0.5f;
        }

        private void PrepareLifetime()
        {
            if (spec.StartSize != 1f || spec.EndSize != 1f)
            {
                ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, SizeCurve());
            }
            if (spec.FadeIn > 0f || spec.FadeOut < 1f && !Turns)
            {
                var fade = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, alphaKeys = FadeKeys() };
                ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
                color.enabled = true;
                color.color = fade;
            }
            if (spec.Spin <= 0f) return;
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
        }

        private AnimationCurve SizeCurve()
        {
            if (Turns) return new AnimationCurve(new Keyframe(0f, spec.StartSize, 0f, 0f), new Keyframe(spec.FadeOut, spec.StartSize * 0.92f, 0f, 0f), new Keyframe(1f, spec.EndSize, 0f, 0f));
            float change = spec.EndSize - spec.StartSize;
            return new AnimationCurve(new Keyframe(0f, spec.StartSize, change * 2f, change * 2f), new Keyframe(1f, spec.EndSize, change * 0.3f, change * 0.3f));
        }

        private GradientAlphaKey[] FadeKeys()
        {
            var keys = new List<GradientAlphaKey>(4);
            if (spec.FadeIn > 0f) keys.Add(new GradientAlphaKey(0f, 0f));
            keys.Add(new GradientAlphaKey(1f, spec.FadeIn));
            if (spec.FadeOut > spec.FadeIn) keys.Add(new GradientAlphaKey(1f, spec.FadeOut));
            if (spec.FadeOut < 1f) keys.Add(new GradientAlphaKey(0f, 1f));
            return keys.ToArray();
        }

        private void Draw(LayerId id)
        {
            material.SetFloat(EffectMaterials.Softness, spec.Softness);
            material.SetFloat(EffectMaterials.Strength, spec.Strength);
            material.SetFloat(EffectMaterials.Glow, spec.Glow);
            material.SetFloat(EffectMaterials.Lift, spec.Lift);
            material.SetFloat(EffectMaterials.Pace, spec.Pace);
            material.SetFloat(EffectMaterials.Anchor, spec.Anchor);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.sortMode = spec.Look is EffectLook.Puff ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None;
            renderer.sortingFudge = -(int)id;
            renderer.maxParticleSize = 4f;
            renderer.alignment = ParticleSystemRenderSpace.Facing;
            switch (spec.Shape)
            {
                case EffectShape.Facing:
                    renderer.renderMode = ParticleSystemRenderMode.Billboard;
                    break;
                case EffectShape.Upright:
                    renderer.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                    break;
                case EffectShape.Flat:
                    renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                    break;
                case EffectShape.Streaked:
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale = Mathf.Min(FurthestStreak, spec.Stretch);
                    renderer.lengthScale = 1f;
                    break;
                default:
                    renderer.renderMode = ParticleSystemRenderMode.Mesh;
                    renderer.alignment = ParticleSystemRenderSpace.Local;
                    renderer.mesh = EffectShapes.Of(spec.Shape);
                    renderer.enableGPUInstancing = false;
                    break;
            }
            renderer.SetActiveVertexStreams(Streams);
        }
    }
}
