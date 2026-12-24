// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;

namespace Zetori.Tests.Obs
{
    internal static class ObsServerMessages
    {
        internal const string Salt = "PZVbYpvAnZut2SS6JNJytDm9";
        internal const string Challenge = "ztTBnnuqrqaKDzRM3xcVdbYm";

        internal static string Hello(bool authentication = false)
        {
            var data = new JObject { ["obsStudioVersion"] = "31.0.0", ["obsWebSocketVersion"] = "5.5.0", ["rpcVersion"] = 1 };
            if (authentication) data["authentication"] = new JObject { ["challenge"] = Challenge, ["salt"] = Salt };
            return Envelope(0, data);
        }

        internal static string Identified() => Envelope(2, new JObject { ["negotiatedRpcVersion"] = 1 });

        internal static string Event(string type, JObject data) =>
            Envelope(5, new JObject { ["eventType"] = type, ["eventIntent"] = 1, ["eventData"] = data });

        internal static string Response(JObject request, JObject? data = null, int code = 100, string? comment = null)
        {
            var status = new JObject { ["result"] = code == 100, ["code"] = code };
            if (comment != null) status["comment"] = comment;
            var response = new JObject
            {
                ["requestType"] = request["requestType"],
                ["requestId"] = request["requestId"],
                ["requestStatus"] = status
            };
            if (data != null) response["responseData"] = data;
            return Envelope(7, response);
        }

        private static string Envelope(int op, JObject data) => new JObject { ["op"] = op, ["d"] = data }.ToString();
    }
}
