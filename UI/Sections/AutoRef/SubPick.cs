// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Rules;

namespace Zetori.UI.Sections.AutoRef
{
    internal sealed class SubPick
    {
        public SubPick(Match match, string incomingKey)
        {
            Match = match;
            IncomingKey = incomingKey;
        }

        public Match Match { get; }

        public string IncomingKey { get; }
    }
}
