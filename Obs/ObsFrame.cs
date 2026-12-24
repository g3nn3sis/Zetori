// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal sealed class ObsFrame
    {
        private ObsFrame(bool isClose, string text, int? closeCode, string? closeReason)
        {
            IsClose = isClose;
            Text = text;
            CloseCode = closeCode;
            CloseReason = closeReason;
        }

        internal bool IsClose { get; }

        internal string Text { get; }

        internal int? CloseCode { get; }

        internal string? CloseReason { get; }

        internal static ObsFrame Message(string text) => new ObsFrame(false, text, null, null);

        internal static ObsFrame Closed(int? code, string? reason) => new ObsFrame(true, string.Empty, code, reason);
    }
}
