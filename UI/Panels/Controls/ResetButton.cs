// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI.Panels.Controls
{
    internal sealed class ResetButton
    {
        private const float ConfirmSeconds = 3f;
        private const string Help = "Put this panel's settings back to their defaults. Click twice to confirm.";

        private readonly ConfigEntryBase[] entries;
        private readonly Action? afterReset;
        private readonly Action press;
        private float confirmUntil = float.NegativeInfinity;

        internal ResetButton(ConfigEntryBase[] entries, Action? afterReset)
        {
            this.entries = entries;
            this.afterReset = afterReset;
            press = Press;
        }

        private bool Confirming => Time.unscaledTime < confirmUntil;

        internal void Draw(IPanelSurface panel)
        {
            bool confirming = Confirming;
            panel.Button(confirming ? "Click Again To Reset" : "Reset Panel", press, confirming || !AtDefaults());
            panel.Hint(Help);
        }

        private bool AtDefaults()
        {
            foreach (ConfigEntryBase entry in entries)
                if (!Equals(entry.BoxedValue, entry.DefaultValue)) return false;
            return true;
        }

        private void Press()
        {
            if (!Confirming)
            {
                confirmUntil = Time.unscaledTime + ConfirmSeconds;
                return;
            }
            confirmUntil = float.NegativeInfinity;
            foreach (ConfigEntryBase entry in entries) entry.BoxedValue = entry.DefaultValue;
            afterReset?.Invoke();
        }
    }
}
