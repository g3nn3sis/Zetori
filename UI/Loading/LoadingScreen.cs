// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Remote;

namespace Zetori.UI.Loading
{
    internal static class LoadingScreen
    {
        private const float FillPerSecond = 4f;
        private const float LongestFillStep = 0.1f;

        private static readonly LoadingProgress progress = new LoadingProgress();
        private static readonly float[] filled = new float[LoadingSteps.Count];
        private static LoadingStep[] steps = Array.Empty<LoadingStep>();
        private static LoadingCard? card;

        internal static bool Showing => !progress.Finished;

        internal static void Tick(float dt)
        {
            if (!Showing)
            {
                Close();
                return;
            }
            steps = LoadingSteps.Read();
            for (int i = 0; i < steps.Length; i++)
                filled[i] = Mathf.MoveTowards(filled[i], steps[i].Fraction, Mathf.Min(dt, LongestFillStep) * FillPerSecond);
            if (RemoteAssets.Settled) progress.Tick(dt, steps.All(step => step.Settled));
            card ??= new LoadingCard();
        }

        internal static void Draw() => card?.Draw(steps, filled);

        private static void Close()
        {
            if (card == null) return;
            Log.Info($"Loading screen closed: {string.Join(", ", steps.Select(step => $"{step.Name} {step.State}"))}.");
            card.Dispose();
            card = null;
        }
    }
}
