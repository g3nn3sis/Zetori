// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Obs
{
    internal sealed class ObsMessageBuffer
    {
        private readonly MemoryStream content = new MemoryStream();
        private readonly int limit;

        internal ObsMessageBuffer(int limit) => this.limit = limit;

        internal bool TryAppend(byte[] source, int count)
        {
            if (content.Length + count > limit) return false;
            content.Write(source, 0, count);
            return true;
        }

        internal string Take()
        {
            string text = Encoding.UTF8.GetString(content.GetBuffer(), 0, (int)content.Length);
            content.SetLength(0);
            return text;
        }
    }
}
