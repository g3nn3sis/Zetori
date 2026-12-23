// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal readonly struct PanelRow : IDisposable
    {
        private readonly Action? close;

        public PanelRow(Action end)
        {
            close = end;
        }

        public void Dispose()
        {
            if (close != null) close();
        }
    }
}
