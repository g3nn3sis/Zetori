// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Speech
{
    internal sealed class InstalledVoice
    {
        public InstalledVoice(string name, string language)
        {
            Name = name;
            Language = language;
        }

        public string Name { get; }

        public string Language { get; }
    }
}
