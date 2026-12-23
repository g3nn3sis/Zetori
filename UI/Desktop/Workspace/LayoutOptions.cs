// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.Desktop.Workspace
{
    internal static class LayoutOptions
    {
        internal static readonly GUILayoutOption[] ExpandAcross = { GUILayout.ExpandWidth(true) };
        internal static readonly GUILayoutOption[] FitContent = { GUILayout.ExpandHeight(false) };
    }
}
