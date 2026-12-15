// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Player
{
    internal sealed class RigRoster
    {
        private readonly List<VRRig> rigs;

        internal static RigRoster Empty { get; } = new RigRoster(Array.Empty<VRRig>());

        internal RigRoster(IEnumerable<VRRig> active) => rigs = new List<VRRig>(active);

        internal int Count => rigs.Count;

        internal VRRig this[int index] => rigs[index];

        internal int IndexOf(VRRig rig) => rigs.IndexOf(rig);

        public List<VRRig>.Enumerator GetEnumerator() => rigs.GetEnumerator();
    }
}
