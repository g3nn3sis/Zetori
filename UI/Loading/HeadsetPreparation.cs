// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Loading
{
    internal sealed class HeadsetPreparation
    {
        private bool tabletReady;
        private bool panelReady;
        private bool failed;

        internal static HeadsetPreparation Current { get; } = new HeadsetPreparation();

        internal bool TabletReady => tabletReady;

        internal bool PanelReady => panelReady;

        internal float Progress => (tabletReady ? 0.5f : 0f) + (panelReady ? 0.5f : 0f);

        internal string State => tabletReady ? "Warming the panel" : "Building the camera tablet";

        internal bool Complete(bool headsetActive) => !headsetActive || failed || (tabletReady && panelReady);

        internal bool Wants(bool headsetActive) => headsetActive && !failed;

        internal void MarkTabletReady() => tabletReady = true;

        internal void SkipTablet() => tabletReady = true;

        internal void MarkPanelReady() => panelReady = true;

        internal void Fail() => failed = true;
    }
}
