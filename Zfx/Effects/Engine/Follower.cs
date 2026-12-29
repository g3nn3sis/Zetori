// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine
{
    internal abstract class Follower
    {
        private readonly Component source;

        protected Follower(Component source, StandIn part, EffectGroup group)
        {
            this.source = source;
            Part = part;
            Group = group;
        }

        internal StandIn Part { get; }

        internal EffectGroup Group { get; }

        internal bool Followed { get; set; }

        internal bool Listed { get; set; }

        internal bool Awake { get; set; }

        internal bool IsThere => source != null;

        internal bool IsActive => source != null && source.gameObject.activeInHierarchy;

        internal virtual void OnWake()
        {
        }

        internal virtual void OnStop()
        {
        }

        internal abstract void Step(EffectScene scene, float deltaTime);

        protected static bool TryCue(EffectScene scene, EffectGroup group, Vector3 at, Vector3 normal, float reach, float scale, Color color, out EffectCue cue)
        {
            EffectTuning tuning = scene.TuningOf(group);
            float near = EffectBudget.Near(Vector3.Distance(scene.Viewer, at), reach) * scene.Detail;
            cue = new EffectCue(scene.ToLocal(at), scene.ToLocalDirection(normal), scale / Mathf.Max(1e-4f, scene.WorldScale) * tuning.Size, tuning.Amount * near, color);
            return tuning.Shown && near > 0f && tuning.Amount > 0f;
        }
    }
}
