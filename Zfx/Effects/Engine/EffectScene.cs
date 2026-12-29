// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Zfx.Effects.Engine.Drawing;
using Zetori.Zfx.Effects.Engine.Fire;
using Zetori.Zfx.Effects.Engine.Glows;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class EffectScene : IDisposable
    {
        private const int CheckedPerFrame = 24;

        private readonly Transform root;
        private readonly Func<EffectGroup, EffectTuning> tunings;
        private readonly EffectLayer?[] layers = new EffectLayer?[LayerSpecs.Count];
        private readonly List<Follower> followers = new List<Follower>();
        private readonly List<Follower> awake = new List<Follower>();
        private readonly bool[] failed = new bool[LayerSpecs.Count];
        private readonly List<FireBody> fires = new List<FireBody>();
        private bool bodyShown;
        private int next;
        private bool hidden;

        internal EffectScene(Transform root, Func<EffectGroup, EffectTuning> tunings)
        {
            this.root = root;
            this.tunings = tunings;
        }

        internal Vector3 Viewer { get; private set; }

        internal float Detail { get; private set; } = 1f;

        internal bool CastsLight { get; private set; }

        internal bool Flashes { get; private set; }

        internal bool IsAlive { get; private set; }

        internal bool Bends { get; private set; }

        internal EffectGlows Glows { get; } = new EffectGlows();

        internal float WorldScale => root.lossyScale.x;

        internal EffectTuning TuningOf(EffectGroup group) => tunings(group);

        internal EffectLayer? Layer(LayerId id)
        {
            int index = (int)id;
            if (layers[index] is { } made) return made;
            if (failed[index]) return null;
            Material? material = EffectMaterials.Create(LayerSpecs.Of(id).Look, true, LayerSpecs.Of(id).Sheet);
            if (material == null)
            {
                failed[index] = true;
                return null;
            }
            var layer = new EffectLayer(id, root, material);
            layer.Tune(tunings(LayerSpecs.Of(id).Group));
            layer.SetHidden(hidden);
            layers[index] = layer;
            return layer;
        }

        internal Vector3 ToLocal(Vector3 world) => root.InverseTransformPoint(world);

        internal void Shine(Vector3 place, float range, Vector3 color, float size) => Glows.Shine(Lit(place, range, color, size));

        internal void Flash(Vector3 place, float range, Vector3 color, float size, float life) => Glows.Flash(Lit(place, range, color, size), life);

        private EffectGlow Lit(Vector3 place, float range, Vector3 color, float size) => new EffectGlow(root.TransformPoint(place), range * WorldScale, color, size * WorldScale);

        internal Vector3 ToLocalDirection(Vector3 world) => root.InverseTransformDirection(world);

        internal void Follow(Follower follower)
        {
            if (follower.Followed) return;
            follower.Followed = true;
            if (!follower.Listed) followers.Add(follower);
            follower.Listed = true;
            Wake(follower);
        }

        internal void Release(Follower follower)
        {
            if (follower.Followed) follower.OnStop();
            follower.Followed = false;
        }

        internal FireBody AddFire(FireMaterials materials, float width, bool large)
        {
            var fire = new FireBody(root, materials, width, large);
            fire.SetHidden(hidden);
            fires.Add(fire);
            return fire;
        }

        internal void Remove(FireBody fire)
        {
            fires.Remove(fire);
            fire.Dispose();
        }

        internal void ReportBody() => bodyShown = true;

        internal void Wake(Follower follower)
        {
            if (!follower.Followed || follower.Awake || !follower.IsActive) return;
            follower.Awake = true;
            follower.OnWake();
            awake.Add(follower);
        }

        internal void Tune()
        {
            for (int i = 0; i < layers.Length; i++)
                layers[i]?.Tune(tunings(LayerSpecs.Of((LayerId)i).Group));
        }

        internal void SetHidden(bool wanted)
        {
            hidden = wanted;
            foreach (EffectLayer? layer in layers) layer?.SetHidden(wanted);
            foreach (FireBody fire in fires) fire.SetHidden(wanted);
        }

        internal void Step(float deltaTime, Vector3 viewer, float detail, bool castsLight, bool flashes)
        {
            Viewer = viewer;
            Detail = detail;
            CastsLight = castsLight;
            Flashes = flashes;
            Glows.Step(deltaTime);
            LookForActive();
            bodyShown = false;
            for (int i = awake.Count - 1; i >= 0; i--) Step(awake[i], i, deltaTime);
            IsAlive = bodyShown;
            Bends = false;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] is not { IsAlive: true }) continue;
                IsAlive = true;
                Bends |= LayerSpecs.Bends((LayerId)i);
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i]?.Dispose();
                layers[i] = null;
            }
            foreach (Follower follower in followers)
            {
                Release(follower);
                follower.Listed = false;
                follower.Awake = false;
            }
            followers.Clear();
            awake.Clear();
            foreach (FireBody fire in fires.ToArray()) Remove(fire);
        }

        private void LookForActive()
        {
            int left = Math.Min(CheckedPerFrame, followers.Count);
            while (left-- > 0 && followers.Count > 0)
            {
                if (next >= followers.Count) next = 0;
                Follower follower = followers[next];
                if (follower.Followed && follower.IsThere)
                {
                    Wake(follower);
                    next++;
                    continue;
                }
                Release(follower);
                follower.Listed = false;
                followers[next] = followers[followers.Count - 1];
                followers.RemoveAt(followers.Count - 1);
            }
        }

        private void Step(Follower follower, int index, float deltaTime)
        {
            if (follower.Followed && follower.IsActive)
            {
                try { follower.Step(this, deltaTime); }
                catch (Exception e) { Log.ExceptionOnce($"effect-{follower.Part}", e, $"Drawing the {follower.Part} effect failed"); }
                return;
            }
            if (follower.Followed) follower.OnStop();
            follower.Awake = false;
            awake[index] = awake[awake.Count - 1];
            awake.RemoveAt(awake.Count - 1);
        }
    }
}
