// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Library
{
    internal sealed class ThumbnailHandoff
    {
        private readonly Dictionary<string, (byte[]? Image, bool Saved)> waiting =
            new Dictionary<string, (byte[]?, bool)>(StringComparer.OrdinalIgnoreCase);

        internal void Expect(string name) => waiting[name] = (null, false);

        internal byte[]? Captured(string name, byte[] image)
        {
            if (!waiting.TryGetValue(name, out var state)) return image;
            if (!state.Saved)
            {
                waiting[name] = (image, false);
                return null;
            }
            waiting.Remove(name);
            return image;
        }

        internal byte[]? Saved(string name, bool succeeded)
        {
            if (!waiting.TryGetValue(name, out var state)) return null;
            if (succeeded && state.Image == null)
            {
                waiting[name] = (null, true);
                return null;
            }
            waiting.Remove(name);
            return succeeded ? state.Image : null;
        }

        internal void Abandon(string name) => waiting.Remove(name);
    }
}
