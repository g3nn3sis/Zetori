// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.InputSystem;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;

namespace Zetori.UI
{
    internal sealed class IdlePanels
    {
        private float lastActivity;

        internal bool Hidden { get; private set; }

        internal void Tick(bool keepAwake)
        {
            float now = Time.unscaledTime;
            if (!CasterConfig.AutoHidePanels.Value || KeyBinds.Capturing || keepAwake || MouseActive()) lastActivity = now;
            Hidden = now - lastActivity >= CasterConfig.AutoHideSeconds.Value;
        }

        internal void Wake()
        {
            lastActivity = Time.unscaledTime;
            Hidden = false;
        }

        private static bool MouseActive()
        {
            Mouse? mouse = Mouse.current;
            return mouse != null
                && (mouse.delta.ReadValue() != Vector2.zero || mouse.scroll.ReadValue() != Vector2.zero || mouse.leftButton.isPressed || mouse.rightButton.isPressed);
        }
    }
}
