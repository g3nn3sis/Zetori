// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ReplayEntry
    {
        internal string Name { get; }
        internal ReplayInfo Info { get; }
        internal bool HasCameraPath { get; }
        internal long Size { get; }
        internal DateTime Date { get; }

        internal ReplayEntry(string name, ReplayInfo info, bool hasCameraPath, long size, DateTime date)
        {
            Name = name;
            Info = info;
            HasCameraPath = hasCameraPath;
            Size = size;
            Date = date;
        }
    }
}
