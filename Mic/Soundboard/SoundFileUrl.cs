// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Linq;

namespace Zetori.Mic.Soundboard
{
    internal static class SoundFileUrl
    {
        private const string Scheme = "file:///";
        private const char DriveSeparator = ':';

        internal static string Of(string path) =>
            Scheme + string.Join("/", path.Replace('\\', '/').Split('/').Select(Escape));

        private static string Escape(string segment, int index) =>
            index == 0 && segment.Length > 0 && segment[segment.Length - 1] == DriveSeparator ? segment : Uri.EscapeDataString(segment);
    }
}
