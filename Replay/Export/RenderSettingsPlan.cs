// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Replay.Export
{
    internal static class RenderSettingsPlan
    {
        private const string Off = "false";

        internal static string For(RenderJob job)
        {
            var text = new StringBuilder(job.Capture.Settings).AppendLine();
            Set(text, "Interface", "Toasts", Off);
            Set(text, "In-Game Panel", "Show On Stream", Off);
            Set(text, "ZFX", "Keep Frame Rate", Off);
            if (!job.Includes(RenderOptions.Nametags)) Set(text, "Nametags", "Enabled", Off);
            if (!job.Includes(RenderOptions.Letterbox)) Set(text, "Letterbox", "Enabled", Off);
            if (!job.Includes(RenderOptions.Framing)) Set(text, "Framing", "Enabled", Off);
            if (!job.Includes(RenderOptions.Zfx)) Set(text, "ZFX", "Enabled", Off);
            else if (job.ZfxQualityOverride is { } quality) Set(text, "ZFX", "Window Quality", quality.ToString());
            return text.ToString();
        }

        private static void Set(StringBuilder text, string section, string key, string value) =>
            text.Append('[').Append(section).Append(']').AppendLine().Append(key).Append(" = ").Append(value).AppendLine();
    }
}
