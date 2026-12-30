// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop
{
    internal interface IPanelWorkspace : IDisposable
    {
        void Show(bool value);

        void Veil(bool veiled);

        void Tick(PanelId? first, float upper, float lower);

        void Draw();

        void Open(PanelId id, IReadOnlyList<string> folds);

        bool Search();

        void Restore();

        void Reset();
    }
}
