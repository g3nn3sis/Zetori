// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;

namespace Zetori.Tests.Replay.Storage
{
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class BackgroundSaveCollection
    {
        internal const string Name = "BackgroundSaves";
    }
}
