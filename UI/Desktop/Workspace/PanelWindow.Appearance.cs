// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed partial class PanelWindow
    {
        private const int MeasureCapacity = 2048;

        private sealed class Appearance
        {
            internal readonly PanelSkin Skin = new();
            internal readonly MeasureCache<(string Text, float Width, GUIStyle Style), int> Sizes = new(MeasureCapacity);
            internal readonly MeasureCache<(string Text, float Width, GUIStyle Style), float> Heights = new(MeasureCapacity);
            internal readonly MeasureCache<(string Text, GUIStyle Style), float> Widths = new(MeasureCapacity);
            internal GUIStyle? Title, Flat, Row, Value, Entry;
            internal int Revision = -1;
            internal float Scale;
        }

        private readonly Appearance appearance = new();

        private PanelSkin skin => appearance.Skin;

        private GUIStyle? titleStyle => appearance.Title;

        private GUIStyle? flat => appearance.Flat;

        private GUIStyle? rowLabel => appearance.Row;

        private GUIStyle? valueLabel => appearance.Value;

        private GUIStyle? flatField => appearance.Entry;

        internal float AvailableWidth => Mathf.Max(1, rect.width - Style.Padding * 2 - indent);
    }
}
