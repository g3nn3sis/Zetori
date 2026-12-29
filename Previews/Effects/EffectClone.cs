// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Replay.Cosmetics.Puppets;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Tracking;
using Zetori.Zfx.Effects.Tuning;

namespace Zetori.Previews.Effects
{
    internal sealed class EffectClone : IDisposable
    {
        private const float WidestSpread = 3f;
        private const float LargestScale = 3f;
        private const float SmallestExtent = 0.02f;
        private const float LeastCycle = 1.1f;
        private const float LongestCycle = 4f;
        private const float CyclePause = 0.25f;
        private const float DistanceRate = 2.5f;
        private const float OrbitRadius = 0.055f;
        private const float OrbitRate = 3.2f;
        private const float EdgeQuantile = 0.86f;
        private const float LeastParticle = 0.009f;
        private const float MostGrowth = 6f;
        private const int ShortenPasses = 2;

        private static readonly float[] Moments = { 0.1f, 0.3f, 0.6f, 1f, 1.7f, 2.6f };

        private readonly GameObject mount;
        private readonly Transform content;
        private readonly List<ParticleSystem> systems = new List<ParticleSystem>();
        private readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<TunedEffect> tuned = new List<TunedEffect>();
        private readonly List<float> across = new List<float>();
        private readonly List<float> upward = new List<float>();
        private readonly List<bool> gameHidden = new List<bool>();
        private readonly CloneFlames? flames;
        private readonly EffectScene scene;
        private readonly float cycle;
        private ParticleSystem.Particle[] particles = new ParticleSystem.Particle[256];
        private EffectTuning? used;
        private float played;
        private float turn;
        private int version;
        private float sizes;
        private float averageSize;
        private bool hiddenFromView;

        internal EffectClone(GameObject source, EffectGroup group, Transform stand, Vector2 room)
        {
            mount = new GameObject("effect");
            mount.SetActive(false);
            mount.AddComponent<EffectCloneMark>();
            mount.transform.SetParent(stand, false);
            GameObject copy = EffectController.CloneUntouched(source, mount.transform);
            content = copy.transform;
            if (copy.TryGetComponent(out Campfire fire)) flames = new CloneFlames(fire);
            CosmeticStripper.Strip(copy);
            copy.SetActive(true);
            content.localPosition = Vector3.zero;
            content.localRotation = source.transform.rotation;
            content.localScale = source.transform.lossyScale;
            copy.GetComponentsInChildren(true, systems);
            copy.GetComponentsInChildren(true, trails);
            copy.GetComponentsInChildren(true, renderers);
            foreach (Renderer renderer in renderers) renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (ParticleSystem system in systems) Prepare(system);
            cycle = CycleOf();
            mount.transform.SetParent(null, false);
            mount.SetActive(true);
            Fit(stand, room);
            scene = new EffectScene(mount.transform, _ => used ?? EffectTuning.Plain);
            ParticleSystem[] originals = source.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Count; i++)
            {
                ParticleSystem original = originals.Length == systems.Count ? originals[i] : systems[i];
                tuned.Add(new TunedParticles(systems[i], group, false, chosen => original != null ? EffectSorter.PartOf(original, chosen) : StandIn.None, scene));
            }
            foreach (TrailRenderer trail in trails) tuned.Add(new TunedTrail(trail, group, false));
            Play();
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (hidden == hiddenFromView) return;
            hiddenFromView = hidden;
            if (hidden) gameHidden.Clear();
            for (int i = 0; i < renderers.Count; i++)
            {
                if (hidden) gameHidden.Add(renderers[i] == null || renderers[i].forceRenderingOff);
                if (renderers[i] != null) renderers[i].forceRenderingOff = hidden || gameHidden[i];
            }
            scene.SetHidden(hidden);
        }

        internal void Step(in EffectTuning tuning, float deltaTime)
        {
            if (used is not { } before || !before.Equals(tuning)) Use(tuning);
            played += deltaTime * Mathf.Max(0.25f, tuning.Speed);
            if (played >= cycle) Play();
            flames?.Step(scene, deltaTime);
            scene.Step(deltaTime, mount.transform.position, 1f, false, false);
            if (scene.Bends) EffectEngine.BendForPreview();
            if (trails.Count == 0) return;
            turn += deltaTime * OrbitRate;
            mount.transform.localPosition = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 2f) * 0.5f, Mathf.Sin(turn)) * OrbitRadius;
        }

        private void Use(in EffectTuning tuning)
        {
            used = tuning;
            version++;
            scene.Tune();
            foreach (TunedEffect effect in tuned) effect.Use(tuning, version);
            flames?.Use(tuning);
            Play();
        }

        private void Play()
        {
            played = 0f;
            foreach (ParticleSystem system in systems)
            {
                if (system.main.loop && system.isPlaying) continue;
                system.Clear(false);
                system.Play(false);
            }
        }

        private static void Prepare(ParticleSystem system)
        {
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.None;
            main.useUnscaledTime = true;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            ParticleSystem.CollisionModule collision = system.collision;
            collision.enabled = false;
            ParticleSystem.TriggerModule trigger = system.trigger;
            trigger.enabled = false;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = true;
            if (emission.rateOverDistance.constantMax > 0f && emission.rateOverTime.constantMax <= 0f)
            {
                emission.rateOverTime = emission.rateOverDistance.constantMax * DistanceRate;
                emission.rateOverDistance = 0f;
            }
            ParticleSystem.ShapeModule shape = system.shape;
            if (shape.enabled && shape.shapeType is ParticleSystemShapeType.SkinnedMeshRenderer or ParticleSystemShapeType.MeshRenderer) shape.shapeType = ParticleSystemShapeType.Sphere;
        }

        private float CycleOf()
        {
            float longest = LeastCycle;
            foreach (ParticleSystem system in systems)
            {
                ParticleSystem.MainModule main = system.main;
                longest = Mathf.Max(longest, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax + CyclePause);
            }
            return Mathf.Min(LongestCycle, longest);
        }

        private void Fit(Transform stand, Vector2 room)
        {
            Bounds bounds = Measure();
            float spread = Mathf.Max(bounds.size.x, bounds.size.z);
            if (spread > WidestSpread)
            {
                foreach (ParticleSystem system in systems) Gather(system, WidestSpread / spread);
                bounds = Measure();
            }
            for (int i = 0; i < ShortenPasses && bounds.size.y > WidestSpread; i++)
            {
                foreach (ParticleSystem system in systems) Shorten(system, Mathf.Sqrt(WidestSpread / bounds.size.y));
                bounds = Measure();
            }
            float width = Mathf.Max(SmallestExtent, Mathf.Max(bounds.size.x, bounds.size.z));
            float scale = Mathf.Min(LargestScale, Mathf.Min(room.x / width, room.y / Mathf.Max(SmallestExtent, bounds.size.y)));
            Enlarge(scale);
            content.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            mount.transform.SetParent(stand, false);
            mount.transform.localPosition = Vector3.zero;
            mount.transform.localRotation = Quaternion.identity;
            mount.transform.localScale = Vector3.one * scale;
            float world = mount.transform.lossyScale.x;
            foreach (TrailRenderer trail in trails)
            {
                trail.widthMultiplier *= world;
                trail.minVertexDistance *= world;
                trail.Clear();
            }
        }

        private static void Gather(ParticleSystem system, float share)
        {
            ParticleSystem.ShapeModule shape = system.shape;
            shape.scale *= share;
            shape.position *= share;
            system.transform.localPosition *= share;
        }

        private static void Shorten(ParticleSystem system, float share)
        {
            ParticleSystem.MainModule main = system.main;
            main.startLifetimeMultiplier *= share;
        }

        private void Enlarge(float scale)
        {
            float shown = averageSize * scale;
            if (averageSize <= 0f || shown >= LeastParticle) return;
            float growth = Mathf.Min(MostGrowth, LeastParticle / shown);
            foreach (ParticleSystem system in systems)
            {
                ParticleSystem.MainModule main = system.main;
                main.startSizeMultiplier *= growth;
            }
        }

        private Bounds Measure()
        {
            sizes = 0f;
            across.Clear();
            upward.Clear();
            var solid = new Bounds();
            bool any = false;
            foreach (Renderer renderer in renderers)
            {
                if (renderer is ParticleSystemRenderer or TrailRenderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                if (any) solid.Encapsulate(renderer.bounds);
                else solid = renderer.bounds;
                any = true;
            }
            foreach (float moment in Moments)
                foreach (ParticleSystem system in systems) Sample(system, moment);
            foreach (ParticleSystem system in systems) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            averageSize = across.Count > 0 ? sizes * 2f / across.Count : 0f;
            if (across.Count == 0) return any ? solid : new Bounds(Vector3.zero, Vector3.one * SmallestExtent);
            across.Sort();
            upward.Sort();
            float reach = At(across, EdgeQuantile);
            float low = At(upward, 1f - EdgeQuantile);
            float high = At(upward, EdgeQuantile);
            var moving = new Bounds(new Vector3(0f, (low + high) * 0.5f, 0f), new Vector3(reach * 2f, Mathf.Max(SmallestExtent, high - low), reach * 2f));
            if (any) moving.Encapsulate(solid);
            return moving;
        }

        private void Sample(ParticleSystem system, float moment)
        {
            system.Simulate(moment, false, true);
            int count = system.particleCount;
            if (particles.Length < count) particles = new ParticleSystem.Particle[count];
            count = system.GetParticles(particles);
            Transform space = system.transform;
            float scale = space.lossyScale.x;
            for (int i = 0; i < count; i++)
            {
                Vector3 place = space.TransformPoint(particles[i].position);
                float half = particles[i].GetCurrentSize(system) * scale * 0.5f;
                sizes += half;
                across.Add(new Vector2(place.x, place.z).magnitude + half);
                upward.Add(place.y - half);
                upward.Add(place.y + half);
            }
        }

        private static float At(List<float> sorted, float share) => sorted[Mathf.Clamp(Mathf.RoundToInt((sorted.Count - 1) * share), 0, sorted.Count - 1)];

        public void Dispose()
        {
            scene.Dispose();
            if (mount != null) UnityEngine.Object.Destroy(mount);
        }
    }
}
