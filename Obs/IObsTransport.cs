// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal interface IObsTransport : IDisposable
    {
        Task ConnectAsync(Uri uri, CancellationToken cancellation);

        Task SendAsync(string text, CancellationToken cancellation);

        Task<ObsFrame> ReceiveAsync(CancellationToken cancellation);

        Task CloseAsync(CancellationToken cancellation);
    }
}
