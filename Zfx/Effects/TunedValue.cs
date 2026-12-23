// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal sealed class TunedValue<T>
    {
        private readonly Func<T, T, bool> same;
        private readonly Func<T, T> snapshot;
        private T original = default!;
        private T applied = default!;
        private bool held;

        internal TunedValue(Func<T, T, bool> same, Func<T, T>? snapshot = null)
        {
            this.same = same;
            this.snapshot = snapshot ?? (value => value);
        }

        internal T Original(T current)
        {
            if (!IsHeld(current)) original = snapshot(current);
            return original;
        }

        internal bool NeedsWrite(T current, T wanted)
        {
            if (!same(current, wanted)) return true;
            if (!IsHeld(current)) Keep(current);
            return false;
        }

        internal void Keep(T written)
        {
            applied = snapshot(written);
            held = true;
        }

        private bool IsHeld(T current) => held && same(current, applied);
    }
}
