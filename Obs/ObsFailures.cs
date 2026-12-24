// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal static class ObsFailures
    {
        private const int AuthenticationFailedCode = 4009;
        private const int UnsupportedRpcVersionCode = 4010;
        private const int SessionInvalidatedCode = 4011;

        internal static ObsFailure FromCloseCode(int? code) => code switch
        {
            AuthenticationFailedCode => ObsFailure.AuthenticationFailed,
            UnsupportedRpcVersionCode => ObsFailure.UnsupportedVersion,
            SessionInvalidatedCode => ObsFailure.SessionInvalidated,
            _ => ObsFailure.ConnectionLost
        };

        internal static bool IsTerminal(ObsFailure failure) => failure is ObsFailure.PasswordRequired or
            ObsFailure.AuthenticationFailed or ObsFailure.UnsupportedVersion or ObsFailure.SessionInvalidated;

        internal static string? Describe(ObsFailure failure) => failure switch
        {
            ObsFailure.Unreachable => "Could not reach OBS. Check that it is running with its WebSocket server enabled.",
            ObsFailure.TimedOut => "OBS did not answer in time.",
            ObsFailure.ConnectionLost => "The connection to OBS was lost.",
            ObsFailure.ProtocolError => "OBS sent a message that could not be read.",
            ObsFailure.PasswordRequired => "OBS requires a password.",
            ObsFailure.AuthenticationFailed => "OBS rejected the password.",
            ObsFailure.UnsupportedVersion => "This OBS WebSocket version is not supported.",
            ObsFailure.SessionInvalidated => "OBS ended this connection.",
            _ => null
        };
    }
}
