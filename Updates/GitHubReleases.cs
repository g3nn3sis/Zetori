// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Updates
{
    internal static class GitHubReleases
    {
        internal const string Accept = "application/vnd.github+json";
        internal const string Latest = Releases + "/latest";
        internal const string Recent = Releases + "?per_page=30";
        internal const int TimeoutMilliseconds = 5000;

        private const string Releases = "https://api.github.com/repos/g3nn3sis/Zetori/releases";
    }
}
