// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayScanRow
    {
        internal string Name { get; }
        internal long Length { get; }
        internal long WriteTicks { get; }
        internal DateTime Date { get; }
        internal bool HasCameraPath { get; }
        internal long Size { get; }
        internal ReplayInfo? Info { get; set; }

        internal ReplayScanRow(string name, long length, long writeTicks, DateTime date, bool hasCameraPath, long size)
        {
            Name = name;
            Length = length;
            WriteTicks = writeTicks;
            Date = date;
            HasCameraPath = hasCameraPath;
            Size = size;
        }
    }
}
