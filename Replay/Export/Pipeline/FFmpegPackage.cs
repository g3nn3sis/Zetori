// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO.Compression;
using Zetori.Base;
using Zetori.Shared;

namespace Zetori.Replay.Export.Pipeline
{
    internal sealed class FFmpegPackage
    {
        private const string Version = "9.1";
        private const string Build = "ffmpeg-" + Version + "-essentials_build";
        private const string Url = "https://github.com/GyanD/codexffmpeg/releases/download/" + Version + "/" + Build + ".zip";
        private const long ArchiveBytes = 119467219;
        private const int TimeoutMilliseconds = 60000;
        private const int BufferSize = 81920;

        internal const string EntryName = Build + "/bin/" + FFmpegLocator.ExecutableName;

        private static readonly FFmpegPackage Release = new FFmpegPackage(
            "B9BBBB3ACECE000CBEEC994F856649354E52C773807841E78908374B24D658FD",
            "ED8F66CB877087A96F5BBB40A2944F0E764F2AD8870D5CB647360D912E62BC07", 110590976);

        private readonly string archiveHash;
        private readonly string executableHash;
        private readonly long executableBytes;

        internal FFmpegPackage(string archiveHash, string executableHash, long executableBytes)
        {
            this.archiveHash = archiveHash;
            this.executableHash = executableHash;
            this.executableBytes = executableBytes;
        }

        internal static string? Resolve(bool install, CancellationToken cancellation, Action<int>? progress)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(local)) throw new IOException("The local application data folder is unavailable.");
            string folder = Path.Combine(local, PluginInfo.Name, FFmpegLocator.DataFolderName, Version);
            return Release.Resolve(folder, install ? Download : null, cancellation);

            void Download(Stream target) => Http.Download(Url, target, TimeoutMilliseconds, ArchiveBytes, cancellation, progress);
        }

        internal string? Resolve(string folder, Action<Stream>? download, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            string path = Path.Combine(folder, FFmpegLocator.ExecutableName);
            if (File.Exists(path))
            {
                using FileStream cached = File.OpenRead(path);
                if (cached.Length == executableBytes && FileHash.Sha256(cached) == executableHash) return path;
            }
            if (download == null) return null;

            Directory.CreateDirectory(folder);
            using var file = new FileStream(Path.Combine(folder, Path.GetRandomFileName()), FileMode.CreateNew,
                FileAccess.ReadWrite, FileShare.None, BufferSize, FileOptions.DeleteOnClose);
            download(file);
            cancellation.ThrowIfCancellationRequested();
            file.Position = 0;
            if (FileHash.Sha256(file) != archiveHash) throw new InvalidDataException("The FFmpeg download failed verification.");
            file.Position = 0;
            using var archive = new ZipArchive(file, ZipArchiveMode.Read);
            ZipArchiveEntry? entry = archive.GetEntry(EntryName);
            if (entry == null || entry.Length != executableBytes) throw new InvalidDataException("The FFmpeg download is missing the expected encoder.");
            using (Stream check = entry.Open())
                if (FileHash.Sha256(check) != executableHash) throw new InvalidDataException("The FFmpeg executable failed verification.");
            cancellation.ThrowIfCancellationRequested();
            AtomicFile.Write(path, target =>
            {
                using Stream source = entry.Open();
                source.CopyTo(target);
                cancellation.ThrowIfCancellationRequested();
            });
            return path;
        }
    }
}
