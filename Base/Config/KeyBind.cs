// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace Zetori.Base.Config
{
    internal sealed class KeyBind
    {
        internal string Label { get; }
        internal ConfigEntry<Key> Entry { get; }
        internal KeyScope Scope { get; }

        internal KeyBind(string label, ConfigEntry<Key> entry, KeyScope scope = KeyScope.Everywhere)
        {
            Label = label;
            Entry = entry;
            Scope = scope;
        }

        internal bool SharesKeyWith(KeyBind other) =>
            Entry.Value != Key.None && Entry.Value == other.Entry.Value && ActiveTogether(Scope, other.Scope);

        private static bool ActiveTogether(KeyScope a, KeyScope b) =>
            !(a == KeyScope.SpectatorCamera && b == KeyScope.WebCamera) && !(a == KeyScope.WebCamera && b == KeyScope.SpectatorCamera);
    }
}
