// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Local;

namespace Zetori.Tests.Player.Local
{
    public sealed class NameVerdictsTests
    {
        [Fact]
        public void OnlyASuccessResultApprovesTheName()
        {
            Assert.Equal(NameVerdict.Approved, Read(0L));
            Assert.Equal(NameVerdict.Approved, Read("0"));
            Assert.Equal(NameVerdict.Refused, Read(1L));
            Assert.Equal(NameVerdict.Banned, Read(2d));
        }

        [Fact]
        public void AnUnreadableResponseNeverApprovesTheName()
        {
            Assert.Equal(NameVerdict.Unknown, NameVerdicts.Read(null));
            Assert.Equal(NameVerdict.Unknown, NameVerdicts.Read("0"));
            Assert.Equal(NameVerdict.Unknown, NameVerdicts.Read(new Dictionary<string, object>()));
            Assert.Equal(NameVerdict.Unknown, Read(null!));
            Assert.Equal(NameVerdict.Unknown, Read("ok"));
            Assert.Equal(NameVerdict.Unknown, Read(3L));
        }

        private static NameVerdict Read(object value) => NameVerdicts.Read(new Dictionary<string, object> { ["result"] = value });
    }
}
