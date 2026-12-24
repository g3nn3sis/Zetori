// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Security.Cryptography;
using System.Text;
using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsAuthenticationTests
    {
        [Theory]
        [InlineData("supersecretpassword")]
        [InlineData("p\u00e4ssw\u00f6rd \u2713")]
        public void MatchesTheProtocolDerivation(string password)
        {
            using var hash = SHA256.Create();
            string secret = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(password + ObsServerMessages.Salt)));
            string expected = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(secret + ObsServerMessages.Challenge)));

            Assert.Equal(expected, ObsAuthentication.Create(password, ObsServerMessages.Salt, ObsServerMessages.Challenge));
        }
    }
}
