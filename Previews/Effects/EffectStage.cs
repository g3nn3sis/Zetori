// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Zfx.Effects;

namespace Zetori.Previews.Effects
{
    internal sealed class EffectStage : IDisposable
    {
        private const float SecondsEach = 5f;
        private const float RelistSeconds = 60f;

        private static readonly Vector2 Room = new Vector2(0.2f, 0.21f);

        private readonly EffectCatalogue catalogue = new EffectCatalogue();
        private readonly Transform stand;
        private EffectClone? clone;
        private EffectGroup? group;
        private int shown;
        private float shownFor;
        private float listedAt = float.NegativeInfinity;
        private bool hiddenFromView;

        internal EffectStage(Transform panelRoot)
        {
            stand = new GameObject("effect stage").transform;
            stand.SetParent(panelRoot, false);
            stand.gameObject.SetActive(false);
        }

        internal string Name { get; private set; } = string.Empty;

        internal int Count => group is { } current ? catalogue.Of(current).Count : 0;

        internal int Shown => shown;

        internal bool Listing => !catalogue.Finished;

        internal void Skip(int step)
        {
            if (Count < 2) return;
            shown = (shown + step + Count) % Count;
            Clear();
        }

        internal void Show(EffectGroup wanted, in EffectTuning tuning, Pose place, float scale, float deltaTime)
        {
            if (Time.unscaledTime - listedAt > RelistSeconds && clone == null)
            {
                listedAt = Time.unscaledTime;
                catalogue.Forget();
            }
            if (!catalogue.Finished) catalogue.Step();
            if (group != wanted)
            {
                group = wanted;
                shown = 0;
                Clear();
            }
            if (!stand.gameObject.activeSelf) stand.gameObject.SetActive(true);
            stand.localPosition = place.position;
            stand.localRotation = place.rotation;
            stand.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            if (clone == null) Create(wanted);
            if (clone == null) return;
            shownFor += deltaTime;
            clone.Step(tuning, deltaTime);
            if (shownFor > SecondsEach && tuning.IsUntouched) Skip(1);
        }

        private void Create(EffectGroup wanted)
        {
            IReadOnlyList<(string Name, GameObject Source)> sources = catalogue.Of(wanted);
            if (sources.Count == 0) return;
            shown %= sources.Count;
            (string name, GameObject source) = sources[shown];
            Name = name;
            shownFor = 0f;
            if (source == null)
            {
                catalogue.Forget();
                return;
            }
            try
            {
                clone = new EffectClone(source, wanted, stand, Room);
                clone.SetHiddenFromView(hiddenFromView);
            }
            catch (Exception e)
            {
                Log.ExceptionOnce($"effect-stage-{name}", e, $"Previewing the effect {name} failed");
                shown++;
            }
        }

        internal void SetHiddenFromView(bool hidden)
        {
            if (hidden == hiddenFromView) return;
            hiddenFromView = hidden;
            clone?.SetHiddenFromView(hidden);
        }

        internal void Hide()
        {
            if (group == null) return;
            group = null;
            Clear();
            stand.gameObject.SetActive(false);
        }

        private void Clear()
        {
            clone?.Dispose();
            clone = null;
            Name = string.Empty;
        }

        public void Dispose()
        {
            Clear();
            if (stand != null) UnityEngine.Object.Destroy(stand.gameObject);
        }
    }
}
