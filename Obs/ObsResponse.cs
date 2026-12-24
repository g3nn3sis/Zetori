// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal sealed class ObsResponse
    {
        internal const int NotReadyCode = 207;

        internal ObsResponse(string requestType, ObsOutcome outcome, int code = 0, string? comment = null, JObject? data = null)
        {
            RequestType = requestType;
            Outcome = outcome;
            Code = code;
            Comment = comment;
            Data = data ?? new JObject();
        }

        internal string RequestType { get; }

        internal ObsOutcome Outcome { get; }

        internal int Code { get; }

        internal string? Comment { get; }

        internal JObject Data { get; }

        internal bool Succeeded => Outcome == ObsOutcome.Success;

        internal bool Retryable => Outcome == ObsOutcome.Rejected && Code == NotReadyCode;
    }
}
