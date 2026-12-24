// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathGizmos : ObjectComponent
    {
        private const float LineWidth = 0.015f;
        private const float FrustumWidth = 0.008f;
        private const float FrustumLength = 0.2f;
        private const float SelectedLength = 0.32f;
        private const float Aspect = 16f / 9f;
        private const int MaximumPathPoints = 4000;
        private const int MaximumFrustums = 128;
        private const string LineShader = "Sprites/Default";

        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private (PathTrack Track, int Revision, int Selection, string Path, string Selected, float Opacity, int Quality) built;
        private GameObject? root;
        private Material? material;
        private LineRenderer? ghost;
        private int used;

        internal static bool Suppressed { get; set; }

        private static CameraPathSettings Settings => CasterConfig.CameraPaths;

        internal void LateUpdate()
        {
            ReplayPlayer? replay = ReplaySession.Player;
            bool wanted = !Suppressed && Settings.ShowPath.Value && replay != null && replay.Paths.HasPath && replay.Camera != CameraMode.Path;
            if (wanted && root == null) Create();
            if (root == null) return;
            if (root.activeSelf != wanted) root.SetActive(wanted);
            if (!wanted) return;
            var signature = (replay!.Paths.Track, replay.Paths.Track.Revision, replay.Paths.Editor.Selection.Version,
                Settings.PathColor.Value, Settings.SelectedColor.Value, Settings.Opacity.Value, Settings.Quality.Value);
            if (signature != built)
            {
                built = signature;
                Rebuild(replay);
            }
            DrawPlayhead(replay);
        }

        private void Create()
        {
            root = new GameObject("_Zetori Camera Path");
            DontDestroyOnLoad(root);
            Shader shader = Shader.Find(LineShader);
            material = shader != null ? new Material(shader) : new Material(UberShader.ReferenceMaterial);
            ghost = CreateLine("Playhead", FrustumWidth);
        }

        private void Rebuild(ReplayPlayer replay)
        {
            used = 0;
            PathTrack track = replay.Paths.Track;
            Color path = Tinted(Settings.PathColor.Value);
            Color selected = Tinted(Settings.SelectedColor.Value);
            foreach (List<Float3> strip in PathGeometry.Strips(track, Settings.Quality.Value, MaximumPathPoints)) Draw(strip, path, LineWidth);
            int stride = Math.Max(1, (track.Keyframes.Count + MaximumFrustums - 1) / MaximumFrustums);
            for (int i = 0; i < track.Keyframes.Count; i++)
            {
                PathKeyframe keyframe = track.Keyframes[i];
                bool chosen = replay.Paths.Editor.Selection.Contains(keyframe.Id);
                if (!chosen && i % stride != 0) continue;
                float length = chosen ? SelectedLength : FrustumLength;
                Draw(PathGeometry.Frustum(keyframe.Shot, length, Aspect), chosen ? selected : path, FrustumWidth);
                if (chosen) DrawHandles(track, i, selected);
            }
            for (int i = used; i < lines.Count; i++) lines[i].enabled = false;
        }

        private void DrawHandles(PathTrack track, int index, Color color)
        {
            PathKeyframe keyframe = track.Keyframes[index];
            Float3 position = keyframe.Shot.Position;
            if (keyframe.Interpolation == PathInterpolation.Bezier && index < track.Keyframes.Count - 1)
                Draw(new[] { position, position + keyframe.OutHandle }, color, FrustumWidth);
            if (index > 0 && track.Keyframes[index - 1].Interpolation == PathInterpolation.Bezier)
                Draw(new[] { position, position + keyframe.InHandle }, color, FrustumWidth);
        }

        private void DrawPlayhead(ReplayPlayer replay)
        {
            bool visible = replay.TryEvaluatePath(replay.Cursor, out CameraShot shot);
            ghost!.enabled = visible;
            if (visible) Apply(ghost, PathGeometry.Frustum(shot, FrustumLength, Aspect), new Color(1f, 1f, 1f, Settings.Opacity.Value));
        }

        private void Draw(IReadOnlyList<Float3> points, Color color, float width)
        {
            if (used == lines.Count) lines.Add(CreateLine("Line", width));
            LineRenderer line = lines[used++];
            line.enabled = true;
            line.widthMultiplier = width;
            Apply(line, points, color);
        }

        private static void Apply(LineRenderer line, IReadOnlyList<Float3> points, Color color)
        {
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i].ToVector3());
            line.startColor = color;
            line.endColor = color;
        }

        private LineRenderer CreateLine(string name, float width)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(root!.transform, false);
            LineRenderer line = holder.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static Color Tinted(string hex)
        {
            Color color = ColorUtility.TryParseHtmlString("#" + hex, out Color parsed) ? parsed : Color.white;
            color.a = Settings.Opacity.Value;
            return color;
        }

        protected override void OnDestroy()
        {
            if (root != null) Destroy(root);
            if (material != null) Destroy(material);
            lines.Clear();
            base.OnDestroy();
        }
    }
}
