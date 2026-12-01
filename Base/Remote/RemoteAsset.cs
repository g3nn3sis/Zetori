// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Base.Remote
{
    internal sealed class RemoteAsset
    {
        internal RemoteAsset(string name, string hash, long length)
        {
            Name = name;
            Hash = hash;
            Length = length;
        }

        internal string Name { get; }

        internal string Hash { get; }

        internal long Length { get; }
    }
}
