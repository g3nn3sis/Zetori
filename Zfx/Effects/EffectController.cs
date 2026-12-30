// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Previews.Effects;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Glows;
using Zetori.Zfx.Effects.Engine.Ground;
using Zetori.Zfx.Effects.Tracking;
using Zetori.Zfx.Effects.Tuning;

namespace Zetori.Zfx.Effects
{
    internal sealed class EffectController : ObjectComponent
    {
        private const float ScanInterval = 20f;
        private const float SettleSeconds = 1.5f;
        private const double FrameShare = 0.3;

        private static readonly EffectTuning[] Tunings = Enumerable.Repeat(EffectTuning.Plain, EffectGroups.Count).ToArray();

        private static readonly Func<Component[]>[] Searches =
        {
            () => FindObjectsByType<Campfire>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            () => FindObjectsByType<WaterRippleEffect>(FindObjectsSortMode.None),
            () => FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            () => FindObjectsByType<TrailRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None),
            () => FindObjectsByType<SnowballThrowable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        };

        private static EffectController? instance;

        private readonly Stopwatch work = new Stopwatch();
        private EffectEngine engine = null!;
        private EffectRoster roster = null!;
        private readonly List<Component> waiting = new List<Component>();
        private bool settingsChanged = true;
        private bool adjusting;
        private bool passWanted;
        private bool wasReplaying;
        private int next;
        private int nextWaiting;
        private int nextSearch = Searches.Length;
        private int version = 1;
        private float nextScan;

        private static EffectSettings Settings => CasterConfig.Effects;

        internal static bool Adjusting => instance is { adjusting: true };

        internal static EffectTuning TuningOf(EffectGroup group) => Tunings[(int)group];

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            engine = new EffectEngine();
            roster = new EffectRoster(engine.World);
            WatchSetting(Settings.Enabled, OnSettingChanged);
            foreach (EffectGroupSettings group in Settings.Groups)
            {
                foreach (ConfigEntry<bool> entry in group.Switches) WatchSetting(entry, OnSettingChanged);
                foreach (ConfigEntry<float> entry in group.Sliders) WatchSetting(entry, OnSettingChanged);
            }
            SceneManager.sceneLoaded += OnSceneLoaded;
            VRRigCache.OnActiveRigsChanged += ScanSoon;
        }

        internal static EffectGlows? Glows => instance is { adjusting: true } controller ? controller.engine.World.Glows : null;

        internal static void Flash(EffectGroup group, in EffectGlow glow, float life)
        {
            EffectTuning tuning = TuningOf(group);
            if (tuning.Shown && tuning.Realistic) Glows?.Flash(glow, life);
        }

        internal static void Tapped(Transform? hand, bool isLeftHand, int surface, Vector3 toward, float scale)
        {
            if (instance is not { adjusting: true } controller || hand == null || !SnowGround.Is(HandTapSounds.Surface(surface)?.name)) return;
            HandPrints.Press(controller.engine.World, hand, !isLeftHand, toward, scale);
        }

        internal static GameObject CloneUntouched(GameObject source, Transform parent)
        {
            if (instance is not { adjusting: true } controller) return Instantiate(source, parent, false);
            var touched = new List<TunedEffect>(controller.roster.Inside(source));
            if (source.TryGetComponent(out Campfire fire) && controller.roster.Find(fire) is { } flames) touched.Add(flames);
            foreach (TunedEffect effect in touched) effect.Use(EffectTuning.Plain, controller.version);
            GameObject clone = Instantiate(source, parent, false);
            foreach (TunedEffect effect in touched) controller.Use(effect);
            return clone;
        }

        internal static void Appeared(GameObject? root, EffectGroup? group = null)
        {
            if (instance is not { adjusting: true } controller || root == null) return;
            try { controller.UseInside(root, group); }
            catch (Exception e) { Log.ExceptionOnce("effect-appeared", e, "Adjusting a new effect failed"); }
        }

        internal static void Changed(Component? source)
        {
            if (instance is not { adjusting: true } controller || source == null) return;
            try { controller.UseAgain(source); }
            catch (Exception e) { Log.ExceptionOnce("effect-changed", e, "Adjusting an effect the game changed failed"); }
        }

        private bool HasTime => work.Elapsed.TotalMilliseconds < FrameShare;

        private void Update()
        {
            work.Restart();
            if (settingsChanged) ReadSettings();
            if (wasReplaying != ReplaySession.IsReplaying)
            {
                wasReplaying = !wasReplaying;
                passWanted = true;
                ScanSoon();
            }
            if (adjusting) Discover();
            ContinuePass();
        }

        private void LateUpdate()
        {
            if (!adjusting && !engine.IsDrawing) return;
            try { engine.Step(); }
            catch (Exception e) { Log.ExceptionOnce("effect-engine", e, "Drawing the effects failed"); }
        }

        protected override void OnShutdown()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            VRRigCache.OnActiveRigsChanged -= ScanSoon;
            instance = null;
            for (int i = 0; i < Tunings.Length; i++) Tunings[i] = EffectTuning.Plain;
            for (int i = 0; i < roster.Count; i++) Use(roster[i]);
            roster.Clear();
            engine.Dispose();
        }

        private void OnSettingChanged() => settingsChanged = true;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ScanSoon();

        private void ScanSoon() => nextScan = Mathf.Min(nextScan, Time.unscaledTime + SettleSeconds);

        private void ReadSettings()
        {
            settingsChanged = false;
            bool wasAdjusting = adjusting;
            adjusting = false;
            foreach (EffectGroupSettings group in Settings.Groups)
            {
                EffectTuning tuning = Settings.Read(group.Info.Group);
                Tunings[(int)group.Info.Group] = tuning;
                adjusting |= !tuning.IsPlain;
            }
            version++;
            engine.World.Tune();
            passWanted = true;
            if (adjusting && !wasAdjusting) nextScan = 0f;
        }

        private void Discover()
        {
            if (nextWaiting < waiting.Count)
            {
                SortWaiting();
                return;
            }
            if (nextSearch < Searches.Length)
            {
                waiting.AddRange(Searches[nextSearch++]());
                return;
            }
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + ScanInterval;
            roster.DropGone();
            next = 0;
            nextSearch = 0;
        }

        private void SortWaiting()
        {
            for (; nextWaiting < waiting.Count && HasTime; nextWaiting++)
            {
                Component source = waiting[nextWaiting];
                if (source != null && !IsRestingInPool(source)) Sort(source);
            }
            if (nextWaiting < waiting.Count) return;
            waiting.Clear();
            nextWaiting = 0;
            passWanted = true;
        }

        private void Sort(Component source)
        {
            if (source.GetComponentInParent<EffectCloneMark>(true) != null) return;
            try { roster.Find(source); }
            catch (Exception e) { Log.ExceptionOnce("effect-sort", e, "Sorting one of the game's effects failed"); }
        }

        private void ContinuePass()
        {
            if (next >= roster.Count)
            {
                if (!passWanted) return;
                passWanted = false;
                next = 0;
            }
            for (; next < roster.Count && HasTime; next++) Use(roster[next]);
            if (next >= roster.Count && !adjusting && !passWanted) roster.Clear();
        }

        private void Use(TunedEffect effect)
        {
            try { effect.Use(TuningOf(effect.Group), version); }
            catch (Exception e) { Log.ExceptionOnce("effect-adjust", e, "Adjusting one of the game's effects failed"); }
        }

        private void UseInside(GameObject root, EffectGroup? group)
        {
            foreach (TunedEffect effect in roster.Inside(root))
            {
                bool moved = group is EffectGroup wanted && effect.Group != wanted;
                if (moved) effect.Group = group!.Value;
                if (moved || effect.Version != version) Use(effect);
                effect.OnAppeared();
            }
        }

        private void UseAgain(Component source)
        {
            if (roster.Find(source) is not TunedEffect effect) return;
            Use(effect);
            effect.OnAppeared();
        }

        private static bool IsRestingInPool(Component source) =>
            ObjectPools.instance != null && !source.gameObject.activeInHierarchy && source.transform.IsChildOf(ObjectPools.instance.transform);
    }
}
