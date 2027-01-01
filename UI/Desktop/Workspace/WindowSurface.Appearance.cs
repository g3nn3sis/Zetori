// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class WindowSurface
    {
        private WindowAppearance appearance = null!;
        private float barInset;

        private WindowSkin skin => appearance.Skin;

        private GUIStyle? titleStyle => appearance.Title;

        private GUIStyle? flat => appearance.Flat;

        private GUIStyle? rowLabel => appearance.Row;

        private GUIStyle? valueLabel => appearance.Value;

        private GUIStyle? centred => appearance.Centred;

        private GUIStyle? flatField => appearance.Entry;

        internal float AvailableWidth => Mathf.Max(1, (columnWidth ?? rect.width - Style.Padding * 2) - indent - barInset);
    }
}
