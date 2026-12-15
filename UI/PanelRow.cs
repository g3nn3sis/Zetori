// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal readonly struct PanelRow : IDisposable
    {
        private readonly Action? end;

        internal PanelRow(Action end) => this.end = end;

        public void Dispose() => end?.Invoke();
    }
}
