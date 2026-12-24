// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Security.Cryptography;

namespace Zetori.Shared
{
    internal static class FileHash
    {
        internal static string Sha256(Stream source)
        {
            using SHA256 sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(source)).Replace("-", string.Empty);
        }
    }
}
