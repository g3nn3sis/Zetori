// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class PendingConfirmation
    {
        internal Confirmation? Current { get; private set; }

        internal void Ask(Confirmation confirmation) => Current ??= confirmation;

        internal void Accept()
        {
            Confirmation? accepted = Current;
            Current = null;
            accepted?.Accept();
        }

        internal void Cancel() => Current = null;
    }
}
