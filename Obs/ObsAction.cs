// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal readonly struct ObsAction
    {
        private ObsAction(ObsActionKind kind, string? scene = null)
        {
            Kind = kind;
            Scene = scene;
        }

        internal ObsActionKind Kind { get; }

        internal string? Scene { get; }

        internal static ObsAction None => default;

        internal static ObsAction StartRecord => new ObsAction(ObsActionKind.StartRecord);

        internal static ObsAction StopRecord => new ObsAction(ObsActionKind.StopRecord);

        internal static ObsAction SaveReplayBuffer => new ObsAction(ObsActionKind.SaveReplayBuffer);

        internal static ObsAction SwitchScene(string scene) =>
            string.IsNullOrWhiteSpace(scene) ? None : new ObsAction(ObsActionKind.SwitchScene, scene);
    }
}
