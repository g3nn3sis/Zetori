// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace.Navigation
{
    internal readonly struct FocusedControl
    {
        internal FocusedControl(ControlRole role, Rect area) => (Role, Area) = (role, area);

        internal ControlRole Role { get; }

        internal Rect Area { get; }
    }
}
