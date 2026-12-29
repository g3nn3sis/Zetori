// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedSnowball : TunedEffect
    {
        private const string GameMesh = "Snowball";

        private static readonly List<MeshFilter> Found = new List<MeshFilter>();

        private static Material? snow;

        private readonly (MeshFilter Filter, Renderer Renderer, Mesh Mesh, Material Material)[] balls;
        private readonly SnowballFollower? follower;
        private readonly EffectScene scene;
        private bool dressed;

        private TunedSnowball(Component source, (MeshFilter Filter, Renderer Renderer, Mesh Mesh, Material Material)[] balls, EffectScene scene) : base(source, EffectGroup.Throwables, false)
        {
            this.balls = balls;
            this.scene = scene;
            if (source is SlingshotProjectile projectile) follower = new SnowballFollower(projectile);
        }

        internal static TunedSnowball? For(Component source, EffectScene scene)
        {
            source.GetComponentsInChildren(true, Found);
            var balls = Found.Where(filter => filter.sharedMesh != null && filter.sharedMesh.name == GameMesh && filter.TryGetComponent(out Renderer _))
                .Select(filter => (filter, filter.GetComponent<Renderer>(), filter.sharedMesh, filter.GetComponent<Renderer>().sharedMaterial)).ToArray();
            return balls.Length > 0 ? new TunedSnowball(source, balls, scene) : null;
        }

        internal override void OnAppeared()
        {
            if (follower != null) scene.Wake(follower);
        }

        protected override void Adjust(in EffectTuning tuning)
        {
            bool realistic = tuning.Realistic && tuning.Shown && SnowMaterial() != null;
            if (realistic != dressed) Dress(realistic);
            if (follower == null) return;
            if (realistic) scene.Follow(follower);
            else scene.Release(follower);
        }

        private void Dress(bool realistic)
        {
            dressed = realistic;
            foreach ((MeshFilter filter, Renderer renderer, Mesh mesh, Material material) in balls)
            {
                if (filter == null || renderer == null) continue;
                filter.sharedMesh = realistic ? EffectShapes.Snowball : mesh;
                renderer.sharedMaterial = realistic ? SnowMaterial() : material;
            }
        }

        private static Material? SnowMaterial()
        {
            if (snow == null) snow = EffectMaterials.Create(EffectLook.Snow, false);
            return snow;
        }
    }
}
