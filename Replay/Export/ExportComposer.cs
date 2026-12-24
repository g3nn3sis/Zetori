// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Webs;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Export.Pipeline;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export
{
    internal static class ExportComposer
    {
        private const float FallbackFieldOfView = 60f;
        private const int PreviewLongSide = 640;

        private static float FieldOfView => CameraManager.ShotFieldOfView > 0f ? CameraManager.ShotFieldOfView : FallbackFieldOfView;

        internal static ExportProposal Compose(ReplayPlayer replay, bool capture)
        {
            ExportDraft draft = RenderService.Draft;
            Shot shot = Resolve(draft, replay, draft.Camera);
            if (shot.Source == null) return new ExportProposal(shot.Text);
            ExportSettings settings = CasterConfig.Export;
            var builder = new RenderJobBuilder(replay.Name, shot.Source)
            {
                Width = settings.Width.Value,
                Height = settings.Height.Value,
                Fps = settings.Fps.Value,
                Format = settings.Format.Value,
                Rate = settings.UseBitrate.Value ? RateControl.Bitrate(settings.Kbps.Value) : RateControl.Quality(settings.Quality.Value),
                Encoder = settings.Encoder.Value,
                Audio = new AudioOptions(settings.Voices.Value, settings.Effects.Value, settings.UseMixer.Value),
                Options = settings.Options.Value,
                ZfxQualityOverride = settings.OverrideZfx.Value ? settings.ZfxQuality.Value : null,
                Supersampling = settings.Supersampling.Value,
                MotionBlurSamples = settings.MotionBlur.Value,
                OutputDirectory = RenderService.OutputFolder
            };
            builder.Ranges.AddRange(Ranges(draft, replay));
            builder.FileName = draft.FileName.Length > 0 ? draft.FileName : SuggestedName(builder);
            string target = TargetOf(builder);
            builder.OverwriteConfirmed = target.Length > 0 && string.Equals(target, draft.ReplaceTarget, StringComparison.OrdinalIgnoreCase);
            if (capture)
                builder.Capture = RenderCapture.Of(
                    RenderSettingSections.Capture(CasterConfig.Entries), replay.Mixer.State, shot.Path, shot.Nodes.Select(node => node.ToFloat3()).ToArray());
            RenderJob job = builder.Build();
            IReadOnlyList<RenderProblem> problems = RenderValidator.Validate(job, RenderSurroundings.For(
                job, replay, RenderService.Encoders?.Encoders ?? Array.Empty<FFmpegEncoder>(), shot.Path != null, shot.Nodes.Count > 0,
                path => File.Exists(path) || Directory.Exists(path)));
            return new ExportProposal(job, shot.Text, problems, target, RenderService.Claims(target));
        }

        internal static RenderJob Preview(RenderJob job, double time)
        {
            RenderJobBuilder builder = job.ToBuilder();
            double scale = Math.Min(1.0, PreviewLongSide / (double)Math.Max(1, Math.Max(job.Width, job.Height)));
            builder.Width = Even(job.Width * scale);
            builder.Height = Even(job.Height * scale);
            builder.Supersampling = RenderJob.MinimumSupersampling;
            builder.MotionBlurSamples = RenderJob.MinimumMotionBlurSamples;
            builder.Ranges.Clear();
            builder.Ranges.Add(new RenderRange(time, time + 1.0 / Math.Max(1, job.Fps)));
            return builder.Build();
        }

        private static int Even(double size) => Math.Max(RenderValidator.MinimumSize, (int)Math.Round(size / 2.0) * 2);

        private static IReadOnlyList<RenderRange> Ranges(ExportDraft draft, ReplayPlayer replay) => ExportRanges.For(
            draft.Range, replay.Recording.Duration, new RenderRange(replay.Edit.Start, replay.Edit.End),
            replay.Edit.Reel.Select(shot => new RenderRange(shot.Start, shot.End)).ToArray(),
            new RenderRange(draft.CustomStart, draft.CustomEnd));

        private static bool Combines(string directory) => directory.IndexOfAny(Path.GetInvalidPathChars()) < 0;

        private static string SuggestedName(RenderJobBuilder builder)
        {
            string name = OutputPath.Sanitise(builder.ReplayName);
            return Combines(builder.OutputDirectory)
                ? OutputPath.FreeName(builder.OutputDirectory, name, builder.Format,
                    path => File.Exists(path) || Directory.Exists(path) || RenderService.Claims(path))
                : name;
        }

        private static string TargetOf(RenderJobBuilder builder) =>
            Combines(builder.OutputDirectory) && OutputPath.Check(builder.FileName, builder.Format) == null
                ? OutputPath.Target(builder.OutputDirectory, builder.FileName, builder.Format)
                : string.Empty;

        private static Shot Resolve(ExportDraft draft, ReplayPlayer replay, ExportCameraChoice choice) => choice switch
        {
            ExportCameraChoice.Spectated => Follow(draft, replay, choice, draft.ActorId),
            ExportCameraChoice.FirstPerson => Follow(draft, replay, choice, draft.ActorId),
            ExportCameraChoice.ThirdPerson => Follow(draft, replay, choice, draft.ActorId),
            ExportCameraChoice.Freecam => draft.Freecam is { } captured
                ? new Shot(CameraSource.Freecam(captured), "Fixed Freecam")
                : new Shot("Put the camera where you want it, then press Capture Position."),
            ExportCameraChoice.CameraWeb => Web(draft.WebName.Length > 0 ? draft.WebName : CameraWeb.Name),
            ExportCameraChoice.CameraPath => Along(replay, draft.PathName.Length > 0 ? draft.PathName : replay.Paths.Track.Name),
            _ => Current(draft, replay)
        };

        private static Shot Current(ExportDraft draft, ReplayPlayer replay)
        {
            switch (replay.Camera)
            {
                case CameraMode.Spectator:
                    return Follow(draft, replay, ExportCameraChoice.Spectated, ExportDraft.WatchedPlayer);
                case CameraMode.Freecam:
                    return Live() is { } shot
                        ? new Shot(CameraSource.Freecam(shot), "Fixed Freecam")
                        : new Shot("The game has no camera to capture yet.");
                case CameraMode.Web:
                    return Web(CameraWeb.Name);
                case CameraMode.Path:
                    return Along(replay, replay.Paths.Track.Name);
                default:
                    return new Shot("The camera you are using now cannot be rendered. Choose another camera source.");
            }
        }

        internal static CameraShot? Live()
        {
            CameraWrapper? live = CameraManager.camera;
            if (live == null || !live.IsAlive) return null;
            Transform view = live.Camera.transform;
            return new CameraShot(view.position.ToFloat3(), view.rotation.ToFloatQuaternion(), live.Camera.fieldOfView);
        }

        private static Shot Follow(ExportDraft draft, ReplayPlayer replay, ExportCameraChoice choice, int actorId)
        {
            ReplayActor? actor = actorId == ExportDraft.WatchedPlayer
                ? replay.Spectated?.Actor
                : replay.Recording.Actors.FirstOrDefault(found => found.Id == actorId);
            if (actor == null) return new Shot("Choose a player for the camera to follow.");
            return choice switch
            {
                ExportCameraChoice.FirstPerson => new Shot(CameraSource.FirstPerson(actor.Id, FieldOfView), $"First Person: {actor.Name}"),
                ExportCameraChoice.ThirdPerson => new Shot(
                    CameraSource.ThirdPerson(actor.Id, FieldOfView, draft.Distance, draft.Yaw, draft.Pitch), $"Third Person: {actor.Name}"),
                _ => new Shot(
                    CameraSource.SpectatedPlayer(actor.Id, FieldOfView, SpectatorCamera.HeadDistance, SpectatorCamera.OrbitYaw, SpectatorCamera.OrbitPitch),
                    $"Spectating: {actor.Name}")
            };
        }

        private static Shot Web(string name)
        {
            if (name.Length == 0) return new Shot("Choose a saved camera web.");
            IReadOnlyList<Vector3> nodes = string.Equals(name, CameraWeb.Name, StringComparison.OrdinalIgnoreCase)
                ? CameraWeb.Nodes.ToArray()
                : CameraWebFile.Load(name);
            if (nodes.Count == 0) return new Shot($"The camera web '{name}' is missing or has no nodes.");
            int node = string.Equals(name, CameraWeb.Name, StringComparison.OrdinalIgnoreCase) ? WebCamera.ActiveNode : 0;
            return new Shot(CameraSource.CameraWeb(name, FieldOfView, node), $"Camera Web: {name}") { Nodes = nodes };
        }

        private static Shot Along(ReplayPlayer replay, string name)
        {
            PathTrack? track = replay.Paths.Set.Paths.FirstOrDefault(found => found.Name == name);
            return track == null || track.IsEmpty
                ? new Shot($"The camera path '{name}' is missing or has no keyframes.")
                : new Shot(CameraSource.NamedPath(name), $"Keyframed Path: {name}") { Path = track };
        }

        private sealed class Shot
        {
            internal Shot(string unavailable) => Text = unavailable;

            internal Shot(CameraSource source, string text)
            {
                Source = source;
                Text = text;
            }

            internal CameraSource? Source { get; }
            internal string Text { get; }
            internal PathTrack? Path { get; set; }
            internal IReadOnlyList<Vector3> Nodes { get; set; } = Array.Empty<Vector3>();
        }
    }
}
