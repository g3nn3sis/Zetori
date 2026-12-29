// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Tuning;

namespace Zetori.Zfx.Effects.Tracking
{
    internal sealed class EffectRoster
    {
        private readonly Dictionary<int, TunedEffect> known = new Dictionary<int, TunedEffect>();
        private readonly Dictionary<int, TunedEffect[]> pooled = new Dictionary<int, TunedEffect[]>();
        private readonly HashSet<int> ignored = new HashSet<int>();
        private readonly List<TunedEffect> effects = new List<TunedEffect>();
        private readonly List<ParticleSystem> particles = new List<ParticleSystem>();
        private readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        private readonly List<int> gone = new List<int>();

        private readonly EffectScene scene;

        internal EffectRoster(EffectScene scene) => this.scene = scene;

        internal int Count => effects.Count;

        internal TunedEffect this[int index] => effects[index];

        internal TunedEffect? Find(Component source)
        {
            int id = source.GetInstanceID();
            if (known.TryGetValue(id, out TunedEffect effect)) return effect;
            if (ignored.Contains(id)) return null;
            TunedEffect? created = Create(source);
            if (created == null)
            {
                ignored.Add(id);
                return null;
            }
            known.Add(id, created);
            effects.Add(created);
            return created;
        }

        internal TunedEffect[] Inside(GameObject root)
        {
            int id = root.GetInstanceID();
            if (pooled.TryGetValue(id, out TunedEffect[] inside)) return inside;
            root.GetComponentsInChildren(true, particles);
            root.GetComponentsInChildren(true, trails);
            var found = new List<TunedEffect>(particles.Count + trails.Count);
            foreach (ParticleSystem system in particles) Add(found, system);
            foreach (TrailRenderer trail in trails) Add(found, trail);
            if (root.TryGetComponent(out WaterRippleEffect ripple)) Add(found, ripple);
            if (root.TryGetComponent(out SlingshotProjectile projectile)) Add(found, projectile);
            inside = found.ToArray();
            pooled.Add(id, inside);
            return inside;
        }

        internal void DropGone()
        {
            effects.RemoveAll(effect => !effect.Alive);
            DropGone(known, effect => !effect.Alive);
            DropGone(pooled, inside => inside.Length > 0 && Array.TrueForAll(inside, effect => !effect.Alive));
        }

        internal void Clear()
        {
            known.Clear();
            ignored.Clear();
            pooled.Clear();
            effects.Clear();
        }

        private void DropGone<T>(Dictionary<int, T> from, Predicate<T> isGone)
        {
            gone.Clear();
            foreach (KeyValuePair<int, T> entry in from)
                if (isGone(entry.Value)) gone.Add(entry.Key);
            foreach (int id in gone) from.Remove(id);
        }

        private void Add(List<TunedEffect> found, Component source)
        {
            if (Find(source) is TunedEffect effect) found.Add(effect);
        }

        private TunedEffect? Create(Component source) => source switch
        {
            ParticleSystem system when EffectSorter.Sort(system) is EffectGroup group => new TunedParticles(system, group, EffectSorter.IsAsleep(system), chosen => EffectSorter.PartOf(system, chosen), scene),
            TrailRenderer trail when EffectSorter.Sort(trail) is EffectGroup group => new TunedTrail(trail, group, EffectSorter.IsAsleep(trail)),
            Campfire fire => new TunedFlames(fire, scene),
            WaterRippleEffect ripple when ripple.TryGetComponent(out SpriteRenderer sprite) => new TunedRipple(sprite, scene),
            SlingshotProjectile or SnowballThrowable => TunedSnowball.For(source, scene),
            _ => null
        };
    }
}
