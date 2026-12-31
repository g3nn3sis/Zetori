// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base
{
    internal static class InfectionCheck
    {
        private const string VirusResource = "PatchInfo";

        internal static bool IsInfected() => HasVirusResource(typeof(InfectionCheck).Assembly.GetManifestResourceNames());

        internal static bool HasVirusResource(IEnumerable<string> resourceNames) =>
            resourceNames.Any(name => name.IndexOf(VirusResource, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
