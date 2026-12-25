// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.GameCamera.Vr;
using Zetori.Shared;
using Zetori.UI;
using Zetori.UI.Loading;

namespace Zetori.Player.Performance
{
    internal sealed class FrameMonitor : ObjectComponent
    {
        private readonly FrameRateSample headset = new FrameRateSample("in the headset");
        private readonly FrameRateSample panelsOpen = new FrameRateSample("with the desktop panels open");
        private readonly FrameRateSample panelsClosed = new FrameRateSample("with the desktop panels closed");

        internal static FrameHistory History { get; } = new FrameHistory();

        private void OnEnable() => History.Reset();

        private void Update()
        {
            History.Record(Time.unscaledDeltaTime);
            if (LoadingScreen.Showing || PictureClock.Paced || !Application.isFocused) return;
            if (Current.Add(Time.unscaledDeltaTime) is string report) Log.Info(report);
        }

        private FrameRateSample Current => VrCameraRig.HeadsetActive ? headset : CoreUI.PanelsShown ? panelsOpen : panelsClosed;
    }
}
