// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI.Desktop.Workspace.Navigation
{
    internal static class Pointer
    {
        internal static bool Available => Mouse.current != null;

        internal static Vector2 Position => Mouse.current is { } mouse ? mouse.position.ReadValue() : default;

        internal static bool Held => Mouse.current is { } mouse && mouse.leftButton.isPressed;

        internal static bool LeftPressed => Mouse.current is { } mouse && mouse.leftButton.wasPressedThisFrame;

        internal static bool Pressed => LeftPressed || Mouse.current is { } mouse && mouse.rightButton.wasPressedThisFrame;
    }
}
