// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal interface IWindowShell
    {
        IReadOnlyList<WindowState> States { get; }

        bool WantsPicture { get; }

        Rect Place(float screenWidth, float screenHeight);

        void Draw(WindowSurface window, Vector2 size);
    }
}
