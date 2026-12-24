// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Zetori.Obs
{
    internal static class ObsProtocol
    {
        internal const int RpcVersion = 1;

        private const int GeneralEvents = 1;
        private const int SceneEvents = 4;
        private const int TransitionEvents = 16;
        private const int OutputEvents = 64;

        internal const int EventSubscriptions = GeneralEvents | SceneEvents | TransitionEvents | OutputEvents;

        internal static string Identify(string? authentication)
        {
            var data = new JObject { ["rpcVersion"] = RpcVersion, ["eventSubscriptions"] = EventSubscriptions };
            if (authentication != null) data["authentication"] = authentication;
            return Envelope(ObsOpCode.Identify, data);
        }

        internal static string Request(string requestType, string requestId, JObject? data)
        {
            var request = new JObject { ["requestType"] = requestType, ["requestId"] = requestId };
            if (data != null) request["requestData"] = data;
            return Envelope(ObsOpCode.Request, request);
        }

        internal static bool TryDecode(string? text, out ObsOpCode op, out JObject data)
        {
            op = default;
            data = new JObject();
            if (text == null) return false;
            try
            {
                using var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None };
                JObject message = JObject.Load(reader);
                if (reader.Read()) return false;
                if ((message["op"] as JValue)?.Value is not long code || code < 0 || code > int.MaxValue ||
                    message["d"] is not JObject payload) return false;
                op = (ObsOpCode)code;
                data = payload;
                return true;
            }
            catch (Exception) { return false; }
        }

        internal static bool TryReadHello(JObject data, out string? salt, out string? challenge)
        {
            salt = null;
            challenge = null;
            if (ObsJson.Integer(data, "rpcVersion") < RpcVersion) return false;
            JToken? authentication = data["authentication"];
            if (authentication == null) return true;
            salt = ObsJson.Text(authentication as JObject, "salt");
            challenge = ObsJson.Text(authentication as JObject, "challenge");
            return salt != null && challenge != null;
        }

        internal static ObsEvent? ReadEvent(JObject data) =>
            ObsJson.Text(data, "eventType") is { } type
                ? new ObsEvent(type, data["eventData"] as JObject ?? new JObject())
                : null;

        internal static ObsResponse? ReadResponse(JObject data, out string requestId)
        {
            requestId = ObsJson.Text(data, "requestId") ?? string.Empty;
            var status = data["requestStatus"] as JObject;
            if (requestId.Length == 0 || ObsJson.Text(data, "requestType") is not { } type ||
                (status?["result"] as JValue)?.Value is not bool succeeded || ObsJson.Number(status, "code") is not { } code) return null;
            return new ObsResponse(type, succeeded ? ObsOutcome.Success : ObsOutcome.Rejected, (int)code,
                ObsJson.Text(status, "comment"), data["responseData"] as JObject);
        }

        private static string Envelope(ObsOpCode op, JObject data) =>
            new JObject { ["op"] = (int)op, ["d"] = data }.ToString(Formatting.None);
    }
}
