// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using GorillaGameModes;
using GorillaLocomotion;
using GorillaLocomotion.Gameplay;
using GorillaTag.Gravity;
using GorillaTagScripts.Builder;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zetori.Base;

namespace Zetori.Cheats.Signals
{
    internal static class MovementAssists
    {
        private const float RefreshInterval = 2f;

        private static readonly Type[] WorldAssists =
        {
            typeof(BasicGravityZone), typeof(GravityOverrideVolume), typeof(RadialGravity), typeof(StickControlledGravity),
            typeof(ForceVolume), typeof(RecyclerForceVolume), typeof(GliderWindVolume), typeof(GliderHoldable),
            typeof(GorillaZipline), typeof(CustomMapsGorillaZipline), typeof(BarrelCannon), typeof(BuilderSpeedBooster),
            typeof(MagicCauldron), typeof(AprilFoolsGravityFX)
        };

        private static readonly string[] LifecycleNames = { "Awake", "OnEnable", "Start" };

        private static readonly GameModeType[] AssistedModes = { GameModeType.SuperInfect, GameModeType.SuperCasual, GameModeType.Custom };

        private static readonly AccessTools.FieldRef<GTPlayer, float>?[] Levitations =
        {
            FieldOf("halloweenLevitationStrength"),
            FieldOf("halloweenLevitationBonusStrength")
        };

        private static readonly HashSet<Component> assists = new HashSet<Component>();
        private static readonly HashSet<GorillaSurfaceOverride> surfaces = new HashSet<GorillaSurfaceOverride>();
        private static readonly Queue<Type> pendingScans = new Queue<Type>();
        private static readonly Predicate<Component> DestroyedAssist = assist => assist == null;
        private static readonly Predicate<GorillaSurfaceOverride> DestroyedSurface = surface => surface == null;

        private static float nextRefresh;
        private static bool worldAssisted;

        internal static float SurfaceBoost { get; private set; } = 1f;

        internal static IReadOnlyList<MethodBase> LifecycleMethods { get; } = WorldAssists.SelectMany(LifecycleMethodsOf).Distinct().ToArray();

        private static Type[] UnhookedTypes { get; } = WorldAssists.Where(type => !LifecycleMethodsOf(type).Any()).Concat(new[] { typeof(GorillaSurfaceOverride) }).ToArray();

        internal static void Watch()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            QueueScans(WorldAssists);
            QueueScans(UnhookedTypes);
        }

        internal static void Stop() => SceneManager.sceneLoaded -= OnSceneLoaded;

        internal static void Register(object instance)
        {
            if (instance is GorillaSurfaceOverride surface) surfaces.Add(surface);
            else if (instance is Component component && IsAssist(component.GetType())) assists.Add(component);
        }

        internal static void Refresh(float now)
        {
            if (pendingScans.Count > 0)
            {
                Scan(pendingScans.Dequeue());
                return;
            }
            if (now < nextRefresh) return;
            assists.RemoveWhere(DestroyedAssist);
            surfaces.RemoveWhere(DestroyedSurface);
            worldAssisted = AnyAssistActive() || Levitating();
            SurfaceBoost = StrongestSurfaceBoost();
            nextRefresh = now + RefreshInterval;
        }

        internal static bool Assists(VRRig rig) =>
            worldAssisted
            || ModeAssisted()
            || rig.IsFrozen
            || rig.grabbedRopeIndex != -1
            || (rig.hoverboardVisual != null && rig.hoverboardVisual.IsHeld)
            || Linked(rig.leftHandLink)
            || Linked(rig.rightHandLink);

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => QueueScans(UnhookedTypes);

        private static void QueueScans(IEnumerable<Type> types)
        {
            foreach (Type type in types)
                if (!pendingScans.Contains(type)) pendingScans.Enqueue(type);
        }

        private static void Scan(Type type)
        {
            foreach (UnityEngine.Object found in UnityEngine.Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None))
                Register(found);
        }

        private static IEnumerable<MethodBase> LifecycleMethodsOf(Type type) =>
            LifecycleNames
                .Select(name => AccessTools.Method(type, name, Type.EmptyTypes))
                .Where(method => method != null && !method.IsAbstract)
                .Select(method => (MethodBase)AccessTools.DeclaredMethod(method.DeclaringType, method.Name, Type.EmptyTypes));

        private static bool IsAssist(Type type)
        {
            foreach (Type assist in WorldAssists)
                if (assist.IsAssignableFrom(type)) return true;
            return false;
        }

        private static bool AnyAssistActive()
        {
            foreach (Component assist in assists)
                if (assist is Behaviour behaviour ? behaviour.isActiveAndEnabled : assist.gameObject.activeInHierarchy) return true;
            return false;
        }

        private static bool Linked(TakeMyHand_HandLink? link) => link != null && link.IsLinkActive();

        private static bool ModeAssisted()
        {
            GorillaGameManager? manager = GorillaGameManager.instance;
            return manager != null && AssistedModes.Contains(manager.GameType());
        }

        private static bool Levitating()
        {
            GTPlayer? player = GTPlayer.Instance;
            if (player == null) return false;
            foreach (AccessTools.FieldRef<GTPlayer, float>? field in Levitations)
                if (field != null && field(player) > 0f) return true;
            return false;
        }

        private static float StrongestSurfaceBoost()
        {
            float strongest = 1f;
            foreach (GorillaSurfaceOverride surface in surfaces)
                if (surface.isActiveAndEnabled) strongest = Mathf.Max(strongest, surface.extraVelMaxMultiplier);
            return strongest;
        }

        private static AccessTools.FieldRef<GTPlayer, float>? FieldOf(string name)
        {
            if (AccessTools.Field(typeof(GTPlayer), name) != null) return AccessTools.FieldRefAccess<GTPlayer, float>(name);
            Log.Warning($"The game's {name} is missing in this game version; Halloween levitation cannot pause the gravity signal.");
            return null;
        }
    }
}
