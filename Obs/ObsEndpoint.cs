// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Zetori.Obs
{
    internal sealed class ObsEndpoint
    {
        internal const string DefaultHost = "127.0.0.1";
        internal const int DefaultPort = 4455;

        private const string ForbiddenCharacters = "/\\@?#%";

        private ObsEndpoint(string host, int port, bool isLoopback, Uri uri)
        {
            Host = host;
            Port = port;
            IsLoopback = isLoopback;
            Uri = uri;
        }

        internal static ObsEndpoint Default { get; } = Create(DefaultHost, DefaultPort)!;

        internal string Host { get; }

        internal int Port { get; }

        internal bool IsLoopback { get; }

        internal Uri Uri { get; }

        internal static ObsEndpoint? Create(string? host, int port)
        {
            if (host == null || host.Length == 0 || port < 1 || port > ushort.MaxValue || HasForbiddenCharacter(host)) return null;
            string name = Unbracket(host);
            if (!TryClassify(name, out bool isLoopback)) return null;
            string authority = IsIPv6(name) ? $"[{name}]" : name;
            return Uri.TryCreate($"ws://{authority}:{port}/", UriKind.Absolute, out Uri? uri)
                ? new ObsEndpoint(name, port, isLoopback, uri)
                : null;
        }

        internal static ObsEndpoint? Parse(string? text)
        {
            if (text == null || text.Length == 0) return null;
            int separator = text.LastIndexOf(':');
            bool hostOnly = separator < 0 || text[text.Length - 1] == ']' || (text[0] != '[' && text.IndexOf(':') != separator);
            if (hostOnly) return Create(text, DefaultPort);
            return int.TryParse(text.Substring(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int port)
                ? Create(text.Substring(0, separator), port)
                : null;
        }

        public override string ToString() => IsIPv6(Host) ? $"[{Host}]:{Port}" : $"{Host}:{Port}";

        private static bool IsIPv6(string name) => name.IndexOf(':') >= 0;

        private static bool HasForbiddenCharacter(string host) =>
            host.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || ForbiddenCharacters.IndexOf(c) >= 0);

        private static string Unbracket(string host) =>
            host.Length > 2 && host[0] == '[' && host[host.Length - 1] == ']' && IsIPv6(host)
                ? host.Substring(1, host.Length - 2)
                : host;

        private static bool TryClassify(string name, out bool isLoopback)
        {
            isLoopback = false;
            if (IsIPv6(name))
            {
                if (name.IndexOf('[') >= 0 || name.IndexOf(']') >= 0 || !IPAddress.TryParse(name, out IPAddress? address) ||
                    address.AddressFamily != AddressFamily.InterNetworkV6) return false;
                isLoopback = address.Equals(IPAddress.IPv6Loopback);
                return true;
            }
            if (name.All(c => c == '.' || IsDigit(c)))
            {
                string[] octets = name.Split('.');
                if (octets.Length != 4 || !octets.All(IsOctet)) return false;
                isLoopback = octets[0] == "127";
                return true;
            }
            if (Uri.CheckHostName(name) != UriHostNameType.Dns) return false;
            isLoopback = string.Equals(name, "localhost", StringComparison.OrdinalIgnoreCase);
            return true;
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';

        private static bool IsOctet(string text) =>
            text.Length >= 1 && text.Length <= 3 && (text.Length == 1 || text[0] != '0') &&
            int.Parse(text, CultureInfo.InvariantCulture) <= byte.MaxValue;
    }
}
