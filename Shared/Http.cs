// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Net;
using Zetori.Base;

namespace Zetori.Shared
{
    internal static class Http
    {
        internal const string BinaryContent = "application/octet-stream";

        private static string UserAgent => $"{PluginInfo.Name}/{PluginInfo.Version}";

        internal static string GetText(string url, string accept, int timeoutMilliseconds)
        {
            using HttpWebResponse response = Send(url, accept, timeoutMilliseconds);
            using var reader = new StreamReader(response.GetResponseStream());
            return reader.ReadToEnd();
        }

        internal static void Download(string url, string path, int timeoutMilliseconds)
        {
            using HttpWebResponse response = Send(url, BinaryContent, timeoutMilliseconds);
            using Stream source = response.GetResponseStream();
            using FileStream target = File.Create(path);
            source.CopyTo(target);
        }

        internal static void Download(string url, Stream target, int timeoutMilliseconds, long expectedBytes, CancellationToken cancellation, Action<int>? progress)
        {
            cancellation.ThrowIfCancellationRequested();
            HttpWebRequest request = Request(url, BinaryContent, timeoutMilliseconds);
            using CancellationTokenRegistration registration = cancellation.Register(request.Abort);
            try
            {
                progress?.Invoke(0);
                using var response = (HttpWebResponse)request.GetResponse();
                if (response.ContentLength >= 0 && response.ContentLength != expectedBytes)
                    throw new InvalidDataException("Unexpected download size.");
                using Stream source = response.GetResponseStream();
                CopyDownload(source, target, expectedBytes, cancellation, progress);
            }
            catch (Exception) when (cancellation.IsCancellationRequested)
            {
                throw new OperationCanceledException(cancellation);
            }
        }

        internal static void CopyDownload(Stream source, Stream target, long expectedBytes, CancellationToken cancellation, Action<int>? progress)
        {
            byte[] buffer = new byte[81920];
            long received = 0;
            while (true)
            {
                cancellation.ThrowIfCancellationRequested();
                int count = source.Read(buffer, 0, buffer.Length);
                if (count == 0) break;
                received += count;
                if (received > expectedBytes) throw new InvalidDataException("Download exceeded its expected size.");
                target.Write(buffer, 0, count);
                progress?.Invoke((int)(100 * received / expectedBytes));
            }
            if (received != expectedBytes) throw new EndOfStreamException("The download ended early.");
        }

        private static HttpWebResponse Send(string url, string accept, int timeoutMilliseconds) =>
            (HttpWebResponse)Request(url, accept, timeoutMilliseconds).GetResponse();

        private static HttpWebRequest Request(string url, string accept, int timeoutMilliseconds)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = UserAgent;
            request.Accept = accept;
            request.Timeout = timeoutMilliseconds;
            request.ReadWriteTimeout = timeoutMilliseconds;
            return request;
        }
    }
}
