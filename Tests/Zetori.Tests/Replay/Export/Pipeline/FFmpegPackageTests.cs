// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.IO.Compression;
using Xunit;
using Zetori.Replay.Export;
using Zetori.Replay.Export.Pipeline;
using Zetori.Shared;

namespace Zetori.Tests.Replay.Export.Pipeline
{
    public sealed class FFmpegPackageTests : IDisposable
    {
        private static readonly byte[] Encoder = { 1, 2, 3, 4 };
        private static readonly byte[] Archive = Pack(FFmpegPackage.EntryName);
        private static readonly FFmpegPackage Package = new FFmpegPackage(Hash(Archive), Hash(Encoder), Encoder.Length);

        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

        private string Cached => Path.Combine(folder, FFmpegLocator.ExecutableName);

        [Fact]
        public void ChecksWithoutDownloadingAndReusesVerifiedEncoderOffline()
        {
            Assert.Null(Package.Resolve(folder, null, default));
            Assert.Empty(Directory.GetFiles(folder));
            Assert.Equal(Cached, Package.Resolve(folder, Download, default));
            Assert.Equal(Encoder, File.ReadAllBytes(Cached));
            Assert.Equal(Cached, Package.Resolve(folder, _ => throw new IOException("Offline"), default));
            Assert.Equal(Cached, Assert.Single(Directory.GetFiles(folder)));
        }

        [Fact]
        public void RejectsThenRepairsCorruptCacheOfTheRightSize()
        {
            File.WriteAllBytes(Cached, new byte[Encoder.Length]);

            Assert.Null(Package.Resolve(folder, null, default));
            Assert.Equal(Cached, Package.Resolve(folder, Download, default));
            Assert.Equal(Encoder, File.ReadAllBytes(Cached));
        }

        [Fact]
        public void InvalidDownloadLeavesNoFiles()
        {
            Assert.Throws<InvalidDataException>(() => Package.Resolve(folder, stream => stream.WriteByte(0), default));
            Assert.Empty(Directory.GetFiles(folder));
        }

        [Fact]
        public void InvalidExecutableIsNeverPublished()
        {
            var wrongHash = new FFmpegPackage(Hash(Archive), Hash(new byte[Encoder.Length]), Encoder.Length);
            Assert.Throws<InvalidDataException>(() => wrongHash.Resolve(folder, Download, default));
            Assert.Empty(Directory.GetFiles(folder));
        }

        [Fact]
        public void OnlyTheExpectedArchiveEntryCanBeInstalled()
        {
            byte[] other = Pack("../ffmpeg.exe");
            var package = new FFmpegPackage(Hash(other), Hash(Encoder), Encoder.Length);
            Assert.Throws<InvalidDataException>(() => package.Resolve(folder, stream => stream.Write(other, 0, other.Length), default));
            Assert.Empty(Directory.GetFiles(folder));
        }

        [Fact]
        public void CancelledDownloadLeavesNoFiles()
        {
            using var cancellation = new CancellationTokenSource();
            Assert.Throws<OperationCanceledException>(() => Package.Resolve(folder, stream =>
            {
                Download(stream);
                cancellation.Cancel();
            }, cancellation.Token));
            Assert.Empty(Directory.GetFiles(folder));
        }

        public void Dispose() => Directory.Delete(folder, recursive: true);

        private static void Download(Stream stream) => stream.Write(Archive, 0, Archive.Length);

        private static string Hash(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            return FileHash.Sha256(stream);
        }

        private static byte[] Pack(string name)
        {
            using var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                using Stream entry = archive.CreateEntry(name).Open();
                entry.Write(Encoder, 0, Encoder.Length);
            }
            return stream.ToArray();
        }
    }
}
