// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Base.Config.Keys;

namespace Zetori.Tests.Base.Config.Keys
{
    public sealed class KeyScopesTests
    {
        [Fact]
        public void ExclusiveModesCanReuseShortcuts()
        {
            Assert.False(KeyScopes.ActiveTogether(KeyScope.Recording, KeyScope.Replay));
            Assert.False(KeyScopes.ActiveTogether(KeyScope.SpectatorCamera, KeyScope.WebCamera));
        }

        [Fact]
        public void IndependentActionsStillConflict()
        {
            Assert.True(KeyScopes.ActiveTogether(KeyScope.Flying, KeyScope.Recording));
            Assert.True(KeyScopes.ActiveTogether(KeyScope.WebCamera, KeyScope.Replay));
            Assert.True(KeyScopes.ActiveTogether(KeyScope.SpectatorCamera, KeyScope.Replay));
        }

        [Fact]
        public void ConflictChecksDoNotDependOnBindingOrder()
        {
            var scopes = (KeyScope[])Enum.GetValues(typeof(KeyScope));
            foreach (KeyScope scope in scopes)
            {
                Assert.True(KeyScopes.ActiveTogether(scope, scope));
                Assert.True(KeyScopes.ActiveTogether(scope, KeyScope.Everywhere));
                foreach (KeyScope other in scopes)
                    Assert.Equal(KeyScopes.ActiveTogether(scope, other), KeyScopes.ActiveTogether(other, scope));
            }
        }
    }
}
