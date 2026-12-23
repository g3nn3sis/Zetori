// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;
using TagEffects;
using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    [HarmonyPatch(typeof(TagEffectsLibrary), nameof(TagEffectsLibrary.placeEffects))]
    internal static class TagEffectPatch
    {
        private static readonly FieldInfo Pool = AccessTools.Field(typeof(TagEffectsLibrary), "tagEffectsPool");

        static void Postfix(GameObject prefab, TagEffectsLibrary ____instance)
        {
            if (prefab == null || !EffectController.Adjusting) return;
            if (Pool.GetValue(____instance) is not Dictionary<string, Queue<GameObjectOnDisableDispatcher>> pool || !pool.TryGetValue(prefab.name, out Queue<GameObjectOnDisableDispatcher> effects)) return;
            foreach (GameObjectOnDisableDispatcher effect in effects)
                if (effect != null) EffectController.Appeared(effect.gameObject, EffectGroup.Tags);
        }
    }
}
