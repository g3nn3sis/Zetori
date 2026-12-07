// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef
{
    internal sealed class DecodedSetting<T>
    {
        private readonly Func<string, T> decode;
        private string? decodedFrom;
        private T value = default!;

        internal DecodedSetting(Func<string, T> decode) => this.decode = decode;

        internal T Read(string text)
        {
            if (decodedFrom != null && string.Equals(text, decodedFrom, StringComparison.Ordinal)) return value;
            value = decode(text);
            decodedFrom = text;
            return value;
        }
    }
}
