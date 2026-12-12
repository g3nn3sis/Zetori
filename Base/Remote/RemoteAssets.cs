// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using Zetori.Shared;

namespace Zetori.Base.Remote
{
    internal static class RemoteAssets
    {
        private const string BaseUrl = "https://dr2.zetori.dev/zetori/";
        private const int TimeoutMilliseconds = 15000;

        private static readonly ConcurrentDictionary<string, byte[]> downloaded = new ConcurrentDictionary<string, byte[]>(StringComparer.Ordinal);
        private static readonly int[] RetryDelaysMilliseconds = { 1000, 3000 };

        private static readonly ConcurrentQueue<string> failed = new ConcurrentQueue<string>();
        private static Task? launch;
        private static long receivedBytes;

        internal static bool Settled => launch is { IsCompleted: true };

        internal static string[] FailedNames => failed.ToArray();

        internal static long TotalBytes => RemoteManifest.Assets.Sum(asset => asset.Length);

        internal static long ReceivedBytes => Math.Min(Interlocked.Read(ref receivedBytes), TotalBytes);

        internal static float Progress => TotalBytes > 0 ? (float)ReceivedBytes / TotalBytes : 1f;

        internal static void Begin()
        {
            if (launch != null) return;
            IReadOnlyList<RemoteAsset> assets = RemoteManifest.Assets;
            Stopwatch elapsed = Stopwatch.StartNew();
            launch = Task.WhenAll(assets.Select(asset => Task.Run(() => Keep(asset))))
                .ContinueWith(_ => Log.Info($"Downloaded {downloaded.Count} of {assets.Count} assets in {elapsed.ElapsedMilliseconds} ms."));
        }

        internal static byte[]? Read(string name) => downloaded.TryGetValue(name, out byte[] bytes) ? bytes : null;

        internal static IEnumerable<string> Names(string prefix) =>
            RemoteManifest.Assets.Select(asset => asset.Name).Where(name => name.StartsWith(prefix, StringComparison.Ordinal));

        private static void Keep(RemoteAsset asset)
        {
            for (int attempt = 1; attempt <= RetryDelaysMilliseconds.Length + 1; attempt++)
            {
                try
                {
                    downloaded[asset.Name] = Download(asset);
                    return;
                }
                catch (Exception e)
                {
                    Log.Error($"Downloading {asset.Name} failed (attempt {attempt}): {e.Message}");
                }
                if (attempt <= RetryDelaysMilliseconds.Length) Thread.Sleep(RetryDelaysMilliseconds[attempt - 1]);
            }
            failed.Enqueue(asset.Name);
            Log.Warning($"Giving up on {asset.Name}; Zetori starts without it.");
        }

        private static byte[] Download(RemoteAsset asset)
        {
            byte[] bytes = Http.GetBytes(BaseUrl + asset.Hash, TimeoutMilliseconds, count => Interlocked.Add(ref receivedBytes, count));
            string actual = Sha256(bytes);
            if (!actual.Equals(asset.Hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"its SHA-256 is {actual}, expected {asset.Hash}");
            return bytes;
        }

        private static string Sha256(byte[] bytes)
        {
            using SHA256 sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty);
        }
    }
}
