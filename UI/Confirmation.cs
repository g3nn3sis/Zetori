// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI
{
    internal sealed class Confirmation
    {
        internal const string AcceptLabel = "OK";
        internal const string CancelLabel = "Cancel";

        internal Confirmation(string title, string message, Action accept) => (Title, Message, Accept) = (title, message, accept);

        internal string Title { get; }

        internal string Message { get; }

        internal Action Accept { get; }
    }
}
