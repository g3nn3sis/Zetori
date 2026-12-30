// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Library;
using Zetori.Replay.Storage;

namespace Zetori.Tests.Replay.Library
{
    public sealed class ReplayInfoFileTests : IDisposable
    {
        private readonly string folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;
        private readonly string path;

        public ReplayInfoFileTests() => path = Path.Combine(folder, "a.gcinfo");

        [Fact]
        public void RoundTripsFactsAndNotes()
        {
            var notes = new ReplayNotes { Favourite = true, Description = "Final round\nwith a clutch", LastOpenedTicks = 99 };
            notes.AddTag("Scrim");
            notes.AddTag("finals");
            var facts = new ReplayFacts(1234, 5678, 61.5f, 11, 3, new[] { "ALPHA", "BETA", "GÄMMA" }, "Forest", true, 4, true);
            Assert.True(ReplayInfoFile.Write(path, new ReplayInfo(facts, notes)));

            Assert.Equal(SidecarState.Loaded, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Equal(1234, read!.Facts.Length);
            Assert.Equal(5678, read.Facts.WriteTicks);
            Assert.Equal(61.5f, read.Facts.Duration);
            Assert.Equal(11, read.Facts.Version);
            Assert.Equal(3, read.Facts.PlayerCount);
            Assert.Equal(new[] { "ALPHA", "BETA", "GÄMMA" }, read.Facts.PlayerNames);
            Assert.Equal("Forest", read.Facts.Map);
            Assert.True(read.Facts.HasVoice);
            Assert.Equal(4, read.Facts.HighlightCount);
            Assert.True(read.Facts.Complete);
            Assert.True(read.Notes.Favourite);
            Assert.Equal("Final round\nwith a clutch", read.Notes.Description);
            Assert.Equal(new[] { "Scrim", "finals" }, read.Notes.Tags);
            Assert.Equal(99, read.Notes.LastOpenedTicks);
        }

        [Fact]
        public void FactsMatchOnlyTheSameLengthAndWriteTime()
        {
            ReplayFacts facts = Facts();
            Assert.True(facts.Matches(10, 20));
            Assert.False(facts.Matches(11, 20));
            Assert.False(facts.Matches(10, 21));
        }

        [Fact]
        public void TagsAreTrimmedUniqueAndLimited()
        {
            var notes = new ReplayNotes();
            Assert.True(notes.AddTag("  Scrim  "));
            Assert.False(notes.AddTag("sCRIM"));
            Assert.False(notes.AddTag("   "));
            Assert.True(notes.AddTag(new string('a', 40)));
            Assert.Equal(new[] { "Scrim", new string('a', 32) }, notes.Tags);
            for (int i = 0; i < 20; i++) notes.AddTag("tag " + i);
            Assert.Equal(16, notes.Tags.Count);
            Assert.False(notes.AddTag("one more"));
            Assert.True(notes.HasTag(" SCRIM "));
            Assert.True(notes.RemoveTag("scrim"));
            Assert.False(notes.RemoveTag("scrim"));
            Assert.Equal(15, notes.Tags.Count);
        }

        [Fact]
        public void TheDescriptionIsLimitedWithoutSplittingACharacter()
        {
            var notes = new ReplayNotes { Description = new string('a', 600) };
            Assert.Equal(500, notes.Description.Length);
            notes.Description = new string('a', 499) + "\U0001F600";
            Assert.Equal(new string('a', 499), notes.Description);
        }

        [Fact]
        public void LongNamesAndListsAreCutToTheLimitsWhenWritten()
        {
            string[] names = Enumerable.Repeat(new string('n', 100), 2000).ToArray();
            var facts = new ReplayFacts(1, 2, 3f, 11, names.Length, names, new string('m', 100), false, 0, true);
            Assert.True(ReplayInfoFile.Write(path, new ReplayInfo(facts, new ReplayNotes())));

            Assert.Equal(SidecarState.Loaded, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Equal(1024, read!.Facts.PlayerNames.Count);
            Assert.Equal(2000, read.Facts.PlayerCount);
            Assert.Equal(64, read.Facts.PlayerNames[0].Length);
            Assert.Equal(64, read.Facts.Map.Length);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1025)]
        [InlineData(int.MaxValue)]
        public void AnImpossibleNameCountIsDamagedAndKeptAside(int names)
        {
            Assert.True(SidecarFile.Write(path, ReplayInfoFile.Magic, ReplayInfoFile.FormatVersion, writer =>
            {
                writer.Write(1L);
                writer.Write(2L);
                writer.Write(3f);
                writer.Write(11);
                writer.Write(4);
                writer.Write(names);
            }));
            byte[] damaged = File.ReadAllBytes(path);

            Assert.Equal(SidecarState.Damaged, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Null(read);
            Assert.True(ReplayInfoFile.Write(path, new ReplayInfo(Facts(), new ReplayNotes())));
            Assert.Equal(damaged, File.ReadAllBytes(path + ".bad"));
            Assert.Equal(SidecarState.Loaded, ReplayInfoFile.Read(path, out _));
        }

        [Fact]
        public void HighlightTimesComeBackAndAreMissingFromOlderFiles()
        {
            var facts = new ReplayFacts(1, 2, 60f, 11, 0, Array.Empty<string>(), "Forest", false, 2, true, new[] { 12.5f, 40f });
            Assert.True(ReplayInfoFile.Write(path, new ReplayInfo(facts, new ReplayNotes { Favourite = true })));
            Assert.Equal(SidecarState.Loaded, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Equal(new[] { 12.5f, 40f }, read!.Facts.HighlightTimes);

            File.Delete(path);
            Assert.True(SidecarFile.Write(path, ReplayInfoFile.Magic, 1, WriteFirstFormat));
            Assert.Equal(SidecarState.Loaded, ReplayInfoFile.Read(path, out read));
            Assert.Equal(3, read!.Facts.HighlightCount);
            Assert.Empty(read.Facts.HighlightTimes);
            Assert.True(read.Notes.Favourite);
        }

        private static void WriteFirstFormat(BinaryWriter writer)
        {
            writer.Write(1L);
            writer.Write(2L);
            writer.Write(60f);
            writer.Write(11);
            writer.Write(0);
            writer.Write(0);
            writer.Write("Forest");
            writer.Write(false);
            writer.Write(3);
            writer.Write(true);
            writer.Write(true);
            writer.Write(string.Empty);
            writer.Write(0);
            writer.Write(0L);
        }

        [Fact]
        public void ATruncatedFileIsDamaged()
        {
            Assert.True(ReplayInfoFile.Write(path, new ReplayInfo(Facts(), new ReplayNotes())));
            byte[] whole = File.ReadAllBytes(path);
            File.WriteAllBytes(path, whole.Take(whole.Length - 3).ToArray());
            Assert.Equal(SidecarState.Damaged, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Null(read);
        }

        [Fact]
        public void ANewerFileIsLeftAlone()
        {
            Assert.True(SidecarFile.Write(path, ReplayInfoFile.Magic, ReplayInfoFile.FormatVersion + 1, writer => writer.Write(1)));
            byte[] newer = File.ReadAllBytes(path);
            Assert.Equal(SidecarState.Newer, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Null(read);
            Assert.False(ReplayInfoFile.Write(path, new ReplayInfo(Facts(), new ReplayNotes())));
            Assert.Equal(newer, File.ReadAllBytes(path));
        }

        [Fact]
        public void AMissingFileIsMissing()
        {
            Assert.Equal(SidecarState.Missing, ReplayInfoFile.Read(path, out ReplayInfo? read));
            Assert.Null(read);
        }

        public void Dispose() => Directory.Delete(folder, true);

        private static ReplayFacts Facts() => new ReplayFacts(10, 20, 30f, 11, 0, Array.Empty<string>(), string.Empty, false, 0, false);
    }
}
