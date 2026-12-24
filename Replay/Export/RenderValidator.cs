// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal static class RenderValidator
    {
        internal const int MinimumSize = 64;
        internal const int MaximumLongSide = 7680;
        internal const int MaximumShortSide = 4320;
        private const double DurationTolerance = 0.001;
        private const double BytesPerMegabyte = 1024.0 * 1024.0;

        private static readonly int[] FrameRates = { 24, 30, 60, 120 };
        private static readonly char[] Wildcards = { '*', '?' };

        internal static IReadOnlyList<RenderProblem> Validate(RenderJob job, RenderEnvironment environment)
        {
            var problems = new List<RenderProblem>();
            CheckReplay(job, environment, problems);
            CheckCamera(job, environment, problems);
            CheckOutput(job, environment, problems);
            CheckPicture(job, environment, problems);
            CheckEncoder(job, environment, problems);
            CheckSpace(job, environment, problems);
            return problems;
        }

        private static void CheckReplay(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            if (environment.ReplayDuration == null)
                problems.Add(new RenderProblem(RenderProblemKind.MissingReplay, $"The replay '{job.ReplayName}' could not be found."));
            if (job.Ranges.Count == 0)
                problems.Add(new RenderProblem(RenderProblemKind.NoRange, "Choose a part of the replay to render."));
            foreach (RenderRange range in job.Ranges)
            {
                if (!range.IsForward || (job.Fps > 0 && RenderClock.FramesIn(range, job.Fps) == 0))
                    problems.Add(new RenderProblem(RenderProblemKind.EmptyRange, "A range must end after it starts."));
                else if (range.Start < 0.0 || range.End > environment.ReplayDuration + DurationTolerance)
                    problems.Add(new RenderProblem(RenderProblemKind.RangeOutsideReplay, "A range reaches outside the replay."));
            }
        }

        private static void CheckCamera(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            if (environment.ReplayDuration == null) return;
            CameraSource camera = job.Camera;
            if (camera.FollowsActor && !environment.Players.Contains(camera.ActorId))
                problems.Add(new RenderProblem(RenderProblemKind.MissingPlayer, "The player the camera follows is not in this replay."));
            if (camera.Kind == CameraSourceKind.NamedPath && !environment.CameraPaths.Contains(camera.Name, StringComparer.OrdinalIgnoreCase))
                problems.Add(new RenderProblem(RenderProblemKind.MissingPath, $"The camera path '{camera.Name}' is missing or has no keyframes."));
            if (camera.Kind == CameraSourceKind.CameraWeb && !environment.CameraWebs.Contains(camera.Name, StringComparer.OrdinalIgnoreCase))
                problems.Add(new RenderProblem(RenderProblemKind.MissingWeb, $"The camera web '{camera.Name}' is missing or has no nodes."));
        }

        private static void CheckOutput(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            bool usableDirectory = IsUsableDirectory(job.OutputDirectory);
            if (!usableDirectory)
                problems.Add(new RenderProblem(RenderProblemKind.InvalidDirectory, "Choose a full folder path for the output."));
            RenderProblemKind? name = OutputPath.Check(job.FileName, job.Format);
            if (name != null) problems.Add(new RenderProblem(name.Value, DescribeName(name.Value)));
            if (!usableDirectory || name != null) return;

            string target = OutputPath.Target(job.OutputDirectory, job.FileName, job.Format);
            int frames = job.Fps > 0 ? RenderClock.For(job).TotalFrames : 0;
            if (OutputPath.LongestPathLength(target, job.Format, frames) > OutputPath.MaximumPathLength)
                problems.Add(new RenderProblem(RenderProblemKind.PathTooLong, "The output path is too long. Use a shorter name or folder."));
            else if (!job.OverwriteConfirmed && environment.Exists(target))
                problems.Add(new RenderProblem(RenderProblemKind.OutputExists, $"'{Path.GetFileName(target)}' already exists and will be replaced."));
        }

        private static bool IsUsableDirectory(string directory) =>
            !string.IsNullOrWhiteSpace(directory)
            && directory.IndexOfAny(Path.GetInvalidPathChars()) < 0
            && directory.IndexOfAny(Wildcards) < 0
            && Path.IsPathRooted(directory);

        private static string DescribeName(RenderProblemKind kind) => kind switch
        {
            RenderProblemKind.EmptyFileName => "Enter a file name.",
            RenderProblemKind.ReservedFileName => "Windows reserves this file name. Choose another.",
            _ => "A file name cannot contain < > : \" / \\ | ? * or end with a dot or space."
        };

        private static void CheckPicture(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            if (job.Width < MinimumSize || job.Height < MinimumSize)
                problems.Add(new RenderProblem(RenderProblemKind.TooSmall, $"Each side must be at least {MinimumSize} pixels."));
            if (Math.Max(job.Width, job.Height) > MaximumLongSide || Math.Min(job.Width, job.Height) > MaximumShortSide)
                problems.Add(new RenderProblem(RenderProblemKind.TooLarge, $"The largest size is {MaximumLongSide} by {MaximumShortSide} pixels."));
            if (!job.IsImageSequence && (job.Width % 2 != 0 || job.Height % 2 != 0))
                problems.Add(new RenderProblem(RenderProblemKind.OddDimensions, "H.264 and H.265 need an even width and height."));
            if (Math.Max(job.RenderWidth, job.RenderHeight) > environment.MaximumTextureSize)
                problems.Add(new RenderProblem(RenderProblemKind.ExceedsTextureSize,
                    $"This graphics card cannot render more than {environment.MaximumTextureSize} pixels on a side. Lower the size or supersampling."));
            if (!FrameRates.Contains(job.Fps))
                problems.Add(new RenderProblem(RenderProblemKind.UnsupportedFrameRate, "Choose 24, 30, 60 or 120 frames per second."));
        }

        private static void CheckEncoder(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            if (environment.Encoders == null) return;
            EncoderChoice choice = EncoderSelection.Choose(job, environment.Encoders);
            if (!choice.IsAvailable) problems.Add(new RenderProblem(RenderProblemKind.EncoderUnavailable, choice.Reason));
        }

        private static void CheckSpace(RenderJob job, RenderEnvironment environment, List<RenderProblem> problems)
        {
            if (environment.FreeBytes == null || job.Fps <= 0) return;
            RenderEstimate estimate = RenderEstimate.For(job);
            double needed = (double)estimate.Bytes + estimate.TemporaryBytes;
            if (needed <= environment.FreeBytes.Value) return;
            problems.Add(new RenderProblem(RenderProblemKind.InsufficientDiskSpace,
                $"About {Math.Ceiling(needed / BytesPerMegabyte)} MB is needed but only {Math.Floor(environment.FreeBytes.Value / BytesPerMegabyte)} MB is free."));
        }
    }
}
