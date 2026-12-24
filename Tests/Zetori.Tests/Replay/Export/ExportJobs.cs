// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.Export
{
    internal static class ExportJobs
    {
        internal static RenderJobBuilder Builder()
        {
            var shot = new CameraShot(new Float3(1f, 2f, 3f), FloatQuaternion.FromEuler(10f, 20f, 0f), 70f);
            var builder = new RenderJobBuilder("Forest", CameraSource.Freecam(shot))
            {
                OutputDirectory = @"C:\Videos",
                FileName = "clip"
            };
            builder.Ranges.Add(new RenderRange(2.0, 12.0));
            return builder;
        }

        internal static RenderJob Job(Action<RenderJobBuilder>? change = null)
        {
            RenderJobBuilder builder = Builder();
            change?.Invoke(builder);
            return builder.Build();
        }
    }
}
