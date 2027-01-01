// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal sealed class WindowFolds
    {
        internal const float SlideSeconds = .18f;

        private sealed class Gate
        {
            internal bool Target;
            internal float Amount;
        }

        private readonly Dictionary<string, Gate> gates = new();
        private bool settling;

        private Gate State(string name)
        {
            if (!gates.TryGetValue(name, out var gate)) gates.Add(name, gate = new Gate());
            return gate;
        }

        internal void Aim(string name, bool open)
        {
            if (gates.TryGetValue(name, out Gate gate)) gate.Target = open;
            else gates.Add(name, new Gate { Target = open, Amount = open ? 1 : 0 });
        }

        internal bool IsOpen(string name) => State(name).Target;

        internal void Open(string name) => State(name).Target = true;

        internal float Revealed(string name) => State(name).Amount;

        internal bool IsShown(string name) => Revealed(name) > 0 || IsOpen(name);

        internal void Flip(string name)
        {
            var gate = State(name);
            gate.Target ^= true;
        }

        internal bool Moving { get; private set; }

        internal void Advance(float elapsed)
        {
            bool moved = false;
            foreach (var gate in gates.Values)
            {
                float step = elapsed / SlideSeconds, before = gate.Amount;
                gate.Amount = gate.Target ? Math.Min(1, gate.Amount + step) : Math.Max(0, gate.Amount - step);
                moved |= gate.Amount != before;
            }
            Moving = moved || settling;
            settling = moved;
        }
    }
}
