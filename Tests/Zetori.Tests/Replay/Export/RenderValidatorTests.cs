// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Export;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderValidatorTests
    {
        private static RenderEnvironment Environment(double? duration = 60.0, long? freeBytes = null, int textureSize = 16384, Func<string, bool>? exists = null) =>
            new RenderEnvironment(duration, textureSize, freeBytes, exists ?? (_ => false))
            {
                Players = new[] { 3 },
                CameraPaths = new[] { "Sweep" },
                CameraWebs = new[] { "Ring" },
                Encoders = new[] { FFmpegEncoder.X264, FFmpegEncoder.X265 }
            };

        private static RenderProblemKind[] Kinds(Action<RenderJobBuilder>? change = null, RenderEnvironment? environment = null) =>
            RenderValidator.Validate(ExportJobs.Job(change), environment ?? Environment()).Select(problem => problem.Kind).ToArray();

        private static RenderProblemKind Parse(string kind) => (RenderProblemKind)Enum.Parse(typeof(RenderProblemKind), kind);

        [Fact]
        public void AnOrdinaryJobHasNoProblems() => Assert.Empty(Kinds());

        [Theory]
        [InlineData("", nameof(RenderProblemKind.EmptyFileName))]
        [InlineData("   ", nameof(RenderProblemKind.EmptyFileName))]
        [InlineData(".mp4", nameof(RenderProblemKind.EmptyFileName))]
        [InlineData("a/b", nameof(RenderProblemKind.IllegalFileName))]
        [InlineData("what?", nameof(RenderProblemKind.IllegalFileName))]
        [InlineData("tab\there", nameof(RenderProblemKind.IllegalFileName))]
        [InlineData("trailing.", nameof(RenderProblemKind.IllegalFileName))]
        [InlineData("trailing .mp4", nameof(RenderProblemKind.IllegalFileName))]
        [InlineData("con", nameof(RenderProblemKind.ReservedFileName))]
        [InlineData("LPT1.final", nameof(RenderProblemKind.ReservedFileName))]
        [InlineData("Com9 .mp4.mp4", nameof(RenderProblemKind.ReservedFileName))]
        public void RejectsFileNamesWindowsCannotUse(string name, string expected) =>
            Assert.Equal(new[] { Parse(expected) }, Kinds(builder => builder.FileName = name));

        [Theory]
        [InlineData("")]
        [InlineData("relative\\folder")]
        [InlineData("C:\\bad|folder")]
        [InlineData("C:\\*")]
        public void RejectsFoldersThatAreNotFullPaths(string folder) =>
            Assert.Equal(new[] { RenderProblemKind.InvalidDirectory }, Kinds(builder => builder.OutputDirectory = folder));

        [Fact]
        public void RejectsPathsWindowsCannotOpen()
        {
            Assert.Equal(new[] { RenderProblemKind.PathTooLong }, Kinds(builder => builder.FileName = new string('a', 240)));
            Assert.Empty(Kinds(builder => builder.FileName = new string('a', 200)));
        }

        [Fact]
        public void AnExistingOutputAsksForConfirmationOnce()
        {
            RenderEnvironment environment = Environment(exists: path => path == @"C:\Videos\clip.mp4");
            IReadOnlyList<RenderProblem> problems = RenderValidator.Validate(ExportJobs.Job(), environment);

            RenderProblem problem = Assert.Single(problems);
            Assert.Equal(RenderProblemKind.OutputExists, problem.Kind);
            Assert.True(problem.NeedsConfirmation);
            Assert.Empty(Kinds(builder => builder.OverwriteConfirmed = true, environment));
        }

        [Fact]
        public void EncodedVideoNeedsEvenSidesButImagesDoNot()
        {
            Assert.Equal(new[] { RenderProblemKind.OddDimensions }, Kinds(builder => builder.Width = 1919));
            Assert.Empty(Kinds(builder =>
            {
                builder.Width = 1919;
                builder.Format = RenderFormat.PngSequence;
            }));
        }

        [Theory]
        [InlineData(62, 1080, nameof(RenderProblemKind.TooSmall))]
        [InlineData(7682, 4320, nameof(RenderProblemKind.TooLarge))]
        [InlineData(7680, 4322, nameof(RenderProblemKind.TooLarge))]
        public void RejectsSizesOutsideTheLimits(int width, int height, string expected) =>
            Assert.Contains(Parse(expected), Kinds(builder =>
            {
                builder.Width = width;
                builder.Height = height;
                builder.Format = RenderFormat.PngSequence;
            }));

        [Fact]
        public void PortraitEquivalentsOfTheLargestSizeAreAllowed() => Assert.Empty(Kinds(builder =>
        {
            builder.Width = 4320;
            builder.Height = 7680;
            builder.Format = RenderFormat.PngSequence;
        }));

        [Fact]
        public void SupersamplingMustFitATexture()
        {
            RenderEnvironment environment = Environment(textureSize: 2048);

            Assert.Empty(Kinds(environment: environment));
            Assert.Equal(new[] { RenderProblemKind.ExceedsTextureSize }, Kinds(builder => builder.Supersampling = 2f, environment));
        }

        [Theory]
        [InlineData(25)]
        [InlineData(0)]
        public void RejectsOtherFrameRates(int fps) =>
            Assert.Equal(new[] { RenderProblemKind.UnsupportedFrameRate }, Kinds(builder => builder.Fps = fps, Environment(freeBytes: long.MaxValue)));

        [Theory]
        [InlineData(5.0, 5.0, nameof(RenderProblemKind.EmptyRange))]
        [InlineData(9.0, 2.0, nameof(RenderProblemKind.EmptyRange))]
        [InlineData(1.0, 1.00001, nameof(RenderProblemKind.EmptyRange))]
        [InlineData(-1.0, 2.0, nameof(RenderProblemKind.RangeOutsideReplay))]
        [InlineData(50.0, 61.0, nameof(RenderProblemKind.RangeOutsideReplay))]
        public void RejectsBadRanges(double start, double end, string expected) =>
            Assert.Equal(new[] { Parse(expected) }, Kinds(builder => builder.Ranges.Add(new RenderRange(start, end))));

        [Fact]
        public void AbsurdRangesAreReportedWithoutThrowing() => Assert.Contains(RenderProblemKind.RangeOutsideReplay, Kinds(builder =>
        {
            builder.Ranges.Add(new RenderRange(0.0, 1e12));
            builder.Ranges.Add(new RenderRange(0.0, 1e12));
        }, Environment(freeBytes: 0)));

        [Fact]
        public void NeedsARangeAndAReplay()
        {
            Assert.Equal(new[] { RenderProblemKind.NoRange }, Kinds(builder => builder.Ranges.Clear()));
            Assert.Equal(new[] { RenderProblemKind.MissingReplay }, Kinds(environment: Environment(duration: null)));
        }

        [Fact]
        public void NeverSubstitutesAMissingCameraSource()
        {
            Assert.Equal(new[] { RenderProblemKind.MissingPlayer }, Kinds(builder => builder.Camera = CameraSource.FirstPerson(4, 90f)));
            Assert.Equal(new[] { RenderProblemKind.MissingPath }, Kinds(builder => builder.Camera = CameraSource.NamedPath("Orbit")));
            Assert.Equal(new[] { RenderProblemKind.MissingWeb }, Kinds(builder => builder.Camera = CameraSource.CameraWeb("Sweep", 60f)));
            Assert.Empty(Kinds(builder => builder.Camera = CameraSource.FirstPerson(3, 90f)));
            Assert.Empty(Kinds(builder => builder.Camera = CameraSource.NamedPath("sweep")));
            Assert.Empty(Kinds(builder => builder.Camera = CameraSource.CameraWeb("ring", 60f)));
        }

        [Fact]
        public void AJobCanBeSubmittedBeforeAutomaticEncoderSetup()
        {
            RenderEnvironment environment = Environment();
            environment.Encoders = null;

            Assert.Empty(Kinds(environment: environment));
            Assert.Empty(Kinds(builder => builder.Format = RenderFormat.H265, environment));
            Assert.Equal(new[] { RenderProblemKind.OddDimensions }, Kinds(builder => builder.Height = 721, environment));
        }

        [Fact]
        public void ReportsAMissingEncoderButNeverForImages()
        {
            var environment = new RenderEnvironment(60.0, 16384, null, _ => false);

            Assert.Equal(new[] { RenderProblemKind.EncoderUnavailable }, Kinds(environment: environment));
            Assert.Empty(Kinds(builder => builder.Format = RenderFormat.TransparentPngSequence, environment));
        }

        [Fact]
        public void ComparesTheEstimateWithTheFreeSpace()
        {
            RenderEstimate estimate = RenderEstimate.For(ExportJobs.Job());
            long needed = estimate.Bytes + estimate.TemporaryBytes;

            Assert.Empty(Kinds(environment: Environment(freeBytes: needed)));
            Assert.Equal(new[] { RenderProblemKind.InsufficientDiskSpace }, Kinds(environment: Environment(freeBytes: needed - 1)));
        }
    }
}
