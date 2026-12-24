// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal sealed class ObsUpdate
    {
        private ObsUpdate(ObsEvent? obsEvent, ObsResponse? response)
        {
            Event = obsEvent;
            Response = response;
        }

        internal static ObsUpdate Reset { get; } = new ObsUpdate(null, null);

        internal ObsEvent? Event { get; }

        internal ObsResponse? Response { get; }

        internal static ObsUpdate From(ObsEvent obsEvent) => new ObsUpdate(obsEvent, null);

        internal static ObsUpdate From(ObsResponse response) => new ObsUpdate(null, response);
    }
}
