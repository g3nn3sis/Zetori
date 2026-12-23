// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Functions;

namespace Zetori.Tests.Functions
{
    public sealed class ExperiencesTests
    {
        private static Experience Named(string name) => Experiences.All.Single(experience => experience.Name == name);

        [Fact]
        public void EachExperienceLoadsItsOwnSet()
        {
            var sets = Experiences.All.Select(experience => string.Join(",", FunctionCatalog.All.Where(function => experience.Loads(function.Id)).Select(function => function.Id)));
            Assert.Equal(Experiences.All.Count, sets.Distinct().Count());
        }

        [Fact]
        public void HeadsetPlayersGetNoBroadcastTools()
        {
            Experience play = Named("Play in VR");
            Assert.True(play.Loads(FunctionId.VrCamera));
            Assert.True(play.Loads(FunctionId.Zfx));
            Assert.True(play.Loads(FunctionId.Sky));
            Assert.False(play.Loads(FunctionId.Casting));
            Assert.False(play.Loads(FunctionId.Referee));
            Assert.False(play.Loads(FunctionId.Flight));
        }

        [Fact]
        public void EverythingLoadsEveryFunction() =>
            Assert.All(FunctionCatalog.All, function => Assert.True(Named("Everything").Loads(function.Id)));

        [Fact]
        public void CurrentIsFoundOnlyOnAnExactMatch()
        {
            Experience cast = Named("Cast");
            Assert.Same(cast, Experiences.Current(cast.Loads));
            Assert.Null(Experiences.Current(id => id != FunctionId.Safety && cast.Loads(id)));
        }
    }
}
