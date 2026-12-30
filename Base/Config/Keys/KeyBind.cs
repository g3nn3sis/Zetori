// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine.InputSystem;

namespace Zetori.Base.Config.Keys
{
    internal sealed class KeyBind
    {
        internal string Label { get; }
        internal ConfigEntry<Key> Entry { get; }
        internal KeyTopic Topic { get; }
        internal KeyScope Scope { get; }

        internal KeyBind(string label, ConfigEntry<Key> entry, KeyTopic topic, KeyScope scope = KeyScope.Everywhere)
        {
            Label = label;
            Entry = entry;
            Topic = topic;
            Scope = scope;
        }
    }
}
