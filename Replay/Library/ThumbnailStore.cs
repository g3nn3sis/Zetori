// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;
using Zetori.Shared;

namespace Zetori.Replay.Library
{
    internal sealed class ThumbnailStore
    {
        private static readonly TimeSpan StampTolerance = TimeSpan.FromSeconds(2);

        private readonly ReplayFiles files;

        internal ThumbnailStore(ReplayFiles files) => this.files = files;

        internal bool IsCurrent(string name)
        {
            string thumbnail = files.ThumbnailOf(name);
            string replay = files.PathOf(name);
            return File.Exists(thumbnail) && File.Exists(replay)
                && (File.GetLastWriteTimeUtc(thumbnail) - File.GetLastWriteTimeUtc(replay)).Duration() <= StampTolerance;
        }

        internal byte[]? Read(string name) => IsCurrent(name) ? File.ReadAllBytes(files.ThumbnailOf(name)) : null;

        internal bool Write(string name, byte[] image)
        {
            string replay = files.PathOf(name);
            if (!File.Exists(replay)) return false;
            string thumbnail = files.ThumbnailOf(name);
            Directory.CreateDirectory(Path.GetDirectoryName(thumbnail)!);
            AtomicFile.Write(thumbnail, stream => stream.Write(image, 0, image.Length));
            File.SetLastWriteTimeUtc(thumbnail, File.GetLastWriteTimeUtc(replay));
            return true;
        }

        internal void Remove(string name)
        {
            string thumbnail = files.ThumbnailOf(name);
            if (File.Exists(thumbnail)) File.Delete(thumbnail);
        }
    }
}
