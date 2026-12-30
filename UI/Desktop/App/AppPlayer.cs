// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Inspection;
using Zetori.Replay.Playback;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppPlayer
    {
        internal string Name { get; set; } = string.Empty;

        internal Color Color { get; set; } = Color.white;

        internal Texture? Fur { get; set; }

        internal string Platform { get; set; } = string.Empty;

        internal Texture? Logo { get; set; }

        internal int Fps { get; set; }

        internal string FpsText { get; set; } = string.Empty;

        internal bool Tagged { get; set; }

        internal bool You { get; set; }

        internal bool Pinned { get; set; }

        internal bool Host { get; set; }

        internal int Signals { get; set; }

        internal VRRig? Rig { get; set; }

        internal ReplayPuppet? Puppet { get; set; }

        internal int Slot { get; set; }

        internal float Loudness => Rig != null ? Mathf.Clamp01(PlayerReadings.Loudness(Rig)) : 0;

        internal bool Is(AppPlayer? other) => other != null && (Rig != null ? Rig == other.Rig : Puppet != null ? Puppet == other.Puppet : Name == other.Name);
    }
}
