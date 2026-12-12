// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Toasts
{
    internal static class Toast
    {
        internal static ToastFeed Feed { get; } = new ToastFeed();

        internal static void Show(string message, ToastKind kind = ToastKind.Info)
        {
            if (CasterConfig.Toasts == null || !CasterConfig.Toasts.Value) return;
            Feed.Add(message, kind);
        }
    }
}
