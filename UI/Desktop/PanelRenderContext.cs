// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal sealed class PanelRenderContext<TSurface> where TSurface : class
    {
        internal TSurface? Current { get; private set; }

        internal TSurface? Source { get; private set; }

        internal Action<TSurface> Bind(TSurface surface, Action<TSurface> draw) => source =>
        {
            TSurface? previous = Current;
            TSurface? previousSource = Source;
            Source = source;
            Current = surface;
            try { draw(surface); }
            finally
            {
                Current = previous;
                Source = previousSource;
            }
        };
    }
}
