// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules
{
    internal sealed class FieldSnapshot
    {
        public FieldSnapshot(float now, bool isMaster, bool voiceBusy, IReadOnlyDictionary<string, PlayerSnapshot> present)
        {
            Now = now;
            IsMaster = isMaster;
            VoiceBusy = voiceBusy;
            Present = present;
        }

        public float Now { get; }

        public bool IsMaster { get; }

        public bool VoiceBusy { get; }

        public IReadOnlyDictionary<string, PlayerSnapshot> Present { get; }
    }
}
