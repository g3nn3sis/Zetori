// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Obs
{
    internal static class ObsStatusText
    {
        private const double FairCongestion = 0.1;
        private const double PoorCongestion = 0.5;
        private const long BytesPerMegabyte = 1024 * 1024;

        internal static string Quality(double congestion) =>
            congestion < FairCongestion ? "Good" : congestion < PoorCongestion ? "Fair" : "Poor";

        internal static string Dropped(long skipped, long total)
        {
            double share = total > 0 ? skipped * 100.0 / total : 0.0;
            return $"{skipped} of {total} ({share.ToString("0.0", CultureInfo.InvariantCulture)}%)";
        }

        internal static string FreeSpace(double megabytes) => $"{UI.DisplayFormat.FileSize((long)(megabytes * BytesPerMegabyte))} free";
    }
}
