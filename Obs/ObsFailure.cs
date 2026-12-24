// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal enum ObsFailure
    {
        None,
        Cancelled,
        Unreachable,
        TimedOut,
        ConnectionLost,
        ProtocolError,
        PasswordRequired,
        AuthenticationFailed,
        UnsupportedVersion,
        SessionInvalidated
    }
}
