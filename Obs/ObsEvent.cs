// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal sealed class ObsEvent
    {
        internal ObsEvent(string type, JObject data)
        {
            Type = type;
            Data = data;
        }

        internal string Type { get; }

        internal JObject Data { get; }
    }
}
