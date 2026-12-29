// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Player;
using Zetori.Shared;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Effects.Tracking;

namespace Zetori.Previews.Effects
{
    internal sealed class EffectCatalogue
    {
        private const int SortedPerFrame = 24;
        private const int MostPerGroup = 10;
        private const string CloneSuffix = "(Clone)";

        private readonly Dictionary<EffectGroup, List<(string Name, GameObject Source)>> found = new Dictionary<EffectGroup, List<(string Name, GameObject Source)>>();
        private readonly HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<GameObject> waiting = new List<GameObject>();
        private int next;
        private bool gathered;

        internal bool Finished => gathered && next >= waiting.Count;

        internal IReadOnlyList<(string Name, GameObject Source)> Of(EffectGroup group) =>
            found.TryGetValue(group, out List<(string Name, GameObject Source)> sources) ? sources : Array.Empty<(string Name, GameObject Source)>();

        internal void Forget()
        {
            found.Clear();
            names.Clear();
            waiting.Clear();
            next = 0;
            gathered = false;
        }

        internal void Step()
        {
            if (!gathered)
            {
                Gather();
                return;
            }
            int stop = Math.Min(waiting.Count, next + SortedPerFrame);
            for (; next < stop; next++) Sort(waiting[next]);
        }

        private void Gather()
        {
            gathered = true;
            if (NetworkedPlayerManager.LocalRig is { } rig)
                foreach (ParticleSystem? system in new[] { rig.lavaParticleSystem, rig.rockParticleSystem, rig.iceParticleSystem, rig.snowFlakeParticleSystem })
                    if (system != null) Add(EffectGroup.TaggedPlayers, system.gameObject);
            foreach (Campfire fire in UnityEngine.Object.FindObjectsByType<Campfire>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Add(EffectGroup.Fire, fire.gameObject);
            if (ObjectPools.instance != null)
                foreach (Transform pooled in ObjectPools.instance.transform) waiting.Add(pooled.gameObject);
            foreach (ParticleSystem system in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (ObjectPools.instance == null || !system.transform.IsChildOf(ObjectPools.instance.transform)) waiting.Add(TopOf(system).gameObject);
        }

        private static ParticleSystem TopOf(ParticleSystem system)
        {
            ParticleSystem top = system;
            for (Transform? step = system.transform.parent; step != null && step.TryGetComponent(out ParticleSystem parent); step = step.parent) top = parent;
            return top;
        }

        private void Sort(GameObject source)
        {
            if (source == null || names.Contains(NameOf(source)) || source.GetComponentInParent<EffectCloneMark>(true) != null) return;
            ParticleSystem? system = source.GetComponentInChildren<ParticleSystem>(true);
            if (system == null || !system.TryGetComponent(out ParticleSystemRenderer renderer) || !renderer.enabled || renderer.sharedMaterial == null) return;
            try
            {
                if (EffectSorter.Sort(system) is EffectGroup group) Add(group, source);
            }
            catch (Exception e) { Log.ExceptionOnce("effect-catalogue", e, "Listing the game's effects for previews failed"); }
        }

        private void Add(EffectGroup group, GameObject source)
        {
            if (!found.TryGetValue(group, out List<(string Name, GameObject Source)> sources)) found[group] = sources = new List<(string Name, GameObject Source)>();
            string name = NameOf(source);
            if (sources.Count >= MostPerGroup || !names.Add(name)) return;
            sources.Add((DisplayNames.Humanize(name), source));
        }

        private static string NameOf(GameObject source)
        {
            string name = source.name;
            int clone = name.IndexOf(CloneSuffix, StringComparison.Ordinal);
            int number = name.IndexOf(" (", StringComparison.Ordinal);
            int end = clone >= 0 ? clone : number > 0 ? number : name.Length;
            return name.Substring(0, end).Trim();
        }
    }
}
