// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    internal sealed class EffectHome
    {
        private static readonly FieldInfo? OriginalParent = AccessTools.Field(typeof(ObjectHierarchyFlattener), "originalParentTransform");
        private static readonly FieldInfo? Detached = AccessTools.Field(typeof(ObjectHierarchyFlattener), "initialized");

        private readonly List<Component> places = new List<Component>(2);
        private readonly List<string> path = new List<string>();

        internal EffectHome(Component effect)
        {
            places.Add(effect);
            Transform? step = effect.transform;
            while (step != null)
            {
                path.Add(step.name);
                Transform? taken = TakenFrom(step);
                if (taken != null) places.Add(taken);
                step = taken != null ? taken : step.parent;
            }
        }

        internal IReadOnlyList<string> Path => path;

        internal bool Has(Type owner) => Find(owner) != null;

        internal Component? Find(Type owner)
        {
            foreach (Component place in places)
            {
                Component found = place.GetComponentInParent(owner, true);
                if (found != null) return found;
            }
            return null;
        }

        internal bool IsUnder(Transform body)
        {
            foreach (Component place in places)
                if (place.transform.IsChildOf(body)) return true;
            return false;
        }

        private static Transform? TakenFrom(Transform place) =>
            place.TryGetComponent(out ObjectHierarchyFlattener flattener) && Detached?.GetValue(flattener) is true ? OriginalParent?.GetValue(flattener) as Transform : null;
    }
}
