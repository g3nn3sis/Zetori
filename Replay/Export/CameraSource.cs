// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export
{
    internal sealed class CameraSource
    {
        internal const int NoActor = -1;

        internal CameraSource(CameraSourceKind kind, int actorId, CameraShot shot, string name, float fieldOfView, float distance, float yaw, float pitch, int node = 0)
        {
            Kind = kind;
            ActorId = actorId;
            Shot = shot;
            Name = name;
            FieldOfView = kind == CameraSourceKind.NamedPath
                ? 0f
                : Math.Max(CameraShot.MinimumFieldOfView, Math.Min(CameraShot.MaximumFieldOfView, fieldOfView));
            Distance = distance;
            Yaw = yaw;
            Pitch = pitch;
            Node = Math.Max(0, node);
        }

        internal CameraSourceKind Kind { get; }
        internal int ActorId { get; }
        internal CameraShot Shot { get; }
        internal string Name { get; }
        internal float FieldOfView { get; }
        internal float Distance { get; }
        internal float Yaw { get; }
        internal float Pitch { get; }
        internal int Node { get; }

        internal bool FollowsActor =>
            Kind == CameraSourceKind.SpectatedPlayer || Kind == CameraSourceKind.FirstPerson || Kind == CameraSourceKind.ThirdPerson;

        internal static CameraSource SpectatedPlayer(int actorId, float fieldOfView, float distance, float yaw, float pitch) =>
            new CameraSource(CameraSourceKind.SpectatedPlayer, actorId, default, string.Empty, fieldOfView, distance, yaw, pitch);

        internal static CameraSource FirstPerson(int actorId, float fieldOfView) =>
            new CameraSource(CameraSourceKind.FirstPerson, actorId, default, string.Empty, fieldOfView, 0f, 0f, 0f);

        internal static CameraSource ThirdPerson(int actorId, float fieldOfView, float distance, float yaw, float pitch) =>
            new CameraSource(CameraSourceKind.ThirdPerson, actorId, default, string.Empty, fieldOfView, distance, yaw, pitch);

        internal static CameraSource Freecam(CameraShot shot) =>
            new CameraSource(CameraSourceKind.Freecam, NoActor, shot, string.Empty, shot.FieldOfView, 0f, 0f, 0f);

        internal static CameraSource CameraWeb(string webName, float fieldOfView, int node = 0) =>
            new CameraSource(CameraSourceKind.CameraWeb, NoActor, default, webName, fieldOfView, 0f, 0f, 0f, node);

        internal static CameraSource NamedPath(string pathName) =>
            new CameraSource(CameraSourceKind.NamedPath, NoActor, default, pathName, 0f, 0f, 0f, 0f);
    }
}
