// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal sealed class ZfxGovernor
    {
        private const float Smoothing = 0.05f;
        private const float SlowRatio = 1.12f;
        private const float WornSlowRatio = 1.05f;
        private const float VerySlowRatio = 1.4f;
        private const float FastRatio = 1.03f;
        private const float SlowSeconds = 1.5f;
        private const float FastSeconds = 12f;
        private const float LongestFrame = 0.1f;
        private const float LongestCrawl = 0.5f;
        private const int CrawlFrames = 15;
        private const float LongestWait = 1800f;
        private const float WaitGrowth = 4f;
        private const float TrialSeconds = 20f;
        private const float TrialSlowSeconds = 0.35f;
        private const float JudgeSeconds = 3f;
        private const float WorthwhileShare = 0.95f;

        private float average;
        private float slowFor;
        private float fastFor;
        private float patience = FastSeconds;
        private float trialLeft;
        private int crawling;
        private int windowReduction;
        private int headsetReduction;
        private bool worn;
        private float lateAverage;
        private float judgeIn;
        private float restlessFor;

        internal bool WindowRests { get; private set; }

        internal bool HeadsetRests { get; private set; }

        internal ZfxQuality LimitWindow(ZfxQuality wanted) => worn ? ZfxQuality.Performance : Lower(wanted, windowReduction);

        internal ZfxQuality LimitHeadset(ZfxQuality wanted) => Lower(wanted, headsetReduction);

        internal void Reset()
        {
            average = 0f;
            slowFor = 0f;
            fastFor = 0f;
            trialLeft = 0f;
            windowReduction = 0;
            headsetReduction = 0;
            patience = FastSeconds;
            worn = false;
            restlessFor = 0f;
            WakeUp();
        }

        private void WakeUp()
        {
            WindowRests = false;
            HeadsetRests = false;
            lateAverage = 0f;
            judgeIn = 0f;
        }

        internal void Observe(float frameSeconds, float targetSeconds, ZfxQuality? window, ZfxQuality? headset, bool headsetWorn)
        {
            worn = headsetWorn;
            if (frameSeconds <= 0f || targetSeconds <= 0f || IsHitch(frameSeconds)) return;
            average = average <= 0f ? frameSeconds : average + (frameSeconds - average) * Smoothing;
            slowFor = average > targetSeconds * (worn ? WornSlowRatio : SlowRatio) ? slowFor + frameSeconds : 0f;
            fastFor = average < targetSeconds * FastRatio ? fastFor + frameSeconds : 0f;
            trialLeft = Math.Max(0f, trialLeft - frameSeconds);
            restlessFor = Math.Max(0f, restlessFor - frameSeconds);
            if (judgeIn > 0f && Judge(frameSeconds)) return;
            if (slowFor >= (trialLeft > 0f ? TrialSlowSeconds : SlowSeconds)) SlowDown(average > targetSeconds * VerySlowRatio ? 2 : 1, window, headset);
            else if (fastFor >= patience) SpeedUp();
        }

        private bool Judge(float frameSeconds)
        {
            judgeIn -= frameSeconds;
            if (judgeIn > 0f || average <= lateAverage * WorthwhileShare) return false;
            WakeUp();
            slowFor = 0f;
            restlessFor = LongestWait;
            return true;
        }

        private bool IsHitch(float frameSeconds)
        {
            crawling = frameSeconds > LongestFrame && frameSeconds <= LongestCrawl ? crawling + 1 : 0;
            return frameSeconds > LongestFrame && crawling < CrawlFrames;
        }

        private void SlowDown(int steps, ZfxQuality? window, ZfxQuality? headset)
        {
            float late = average;
            bool lowered = false;
            for (int i = 0; i < steps; i++) lowered |= LowerOnce(window, headset);
            slowFor = 0f;
            if (!lowered) return;
            if (lateAverage <= 0f) lateAverage = late;
            fastFor = 0f;
            if (trialLeft > 0f) patience = Math.Min(LongestWait, patience * WaitGrowth);
            trialLeft = 0f;
        }

        private bool LowerOnce(ZfxQuality? window, ZfxQuality? headset)
        {
            if (worn) return LowerWorn(window, headset);
            if (window is not { } screen || windowReduction >= (int)screen) return false;
            windowReduction++;
            return true;
        }

        private bool LowerWorn(ZfxQuality? window, ZfxQuality? headset)
        {
            bool mayRest = restlessFor <= 0f;
            if (mayRest && window != null && !WindowRests) WindowRests = true;
            else if (headset is { } eyes && headsetReduction < (int)eyes) headsetReduction++;
            else if (mayRest && headset != null && !HeadsetRests) HeadsetRests = true;
            else return false;
            judgeIn = JudgeSeconds;
            return true;
        }

        private void SpeedUp()
        {
            fastFor = 0f;
            lateAverage = 0f;
            if (HeadsetRests) HeadsetRests = false;
            else if (headsetReduction > 0) headsetReduction--;
            else if (WindowRests) WindowRests = false;
            else if (windowReduction > 0) windowReduction--;
            else return;
            trialLeft = TrialSeconds;
        }

        private static ZfxQuality Lower(ZfxQuality wanted, int reduction) => (ZfxQuality)Math.Max((int)ZfxQuality.Performance, (int)wanted - reduction);
    }
}
