// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using HarmonyLib;

namespace Zetori.Base
{
    internal static class HarmonyPatches
    {
        private static Harmony? instance;

        internal static bool IsPatched { get; private set; }

        internal static void ApplyHarmonyPatches()
        {
            if (IsPatched) return;
            instance ??= new Harmony(PluginInfo.GUID);
            foreach (Type patch in AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly()).Where(IsPatchClass))
                Apply(instance, patch);
            IsPatched = true;
        }

        internal static void RemoveHarmonyPatches()
        {
            if (instance is null || !IsPatched) return;
            instance.UnpatchSelf();
            IsPatched = false;
        }

        private static bool IsPatchClass(Type type) => type.GetCustomAttributes(typeof(HarmonyAttribute), true).Length > 0;

        private static void Apply(Harmony harmony, Type patch)
        {
            try { harmony.CreateClassProcessor(patch).Patch(); }
            catch (Exception e)
            {
                Log.Exception(e, $"Attaching {patch.FullName} to this version of Gorilla Tag failed");
                Detach(harmony, patch);
            }
        }

        private static void Detach(Harmony harmony, Type patch)
        {
            foreach (MethodBase original in harmony.GetPatchedMethods().ToArray())
                foreach (MethodInfo method in OwnPatches(harmony, original).Where(method => method.DeclaringType == patch))
                    Unpatch(harmony, original, method);
        }

        private static MethodInfo[] OwnPatches(Harmony harmony, MethodBase original)
        {
            Patches? info = Harmony.GetPatchInfo(original);
            if (info == null) return Array.Empty<MethodInfo>();
            return info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                .Where(patch => patch.owner == harmony.Id)
                .Select(patch => patch.PatchMethod)
                .ToArray();
        }

        private static void Unpatch(Harmony harmony, MethodBase original, MethodInfo patch)
        {
            try { harmony.Unpatch(original, patch); }
            catch (Exception e) { Log.Exception(e, $"Detaching {patch.DeclaringType?.Name} from {original.DeclaringType?.Name}.{original.Name} failed"); }
        }
    }
}
