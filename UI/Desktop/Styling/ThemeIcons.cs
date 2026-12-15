// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using UnityEngine;

namespace Zetori.UI.Desktop.Styling
{
    internal sealed class ThemeIcons : IDisposable
    {
        private static readonly MethodInfo? LoadImage = typeof(ImageConversion).GetMethod(
            "LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
        private readonly Dictionary<string, Texture2D> entries = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);

        internal Texture2D? Find(string name) => entries.TryGetValue(name, out var icon) ? icon : null;

        internal static ThemeIcons Load(string directory)
        {
            if (LoadImage == null) throw new NotSupportedException("PNG decoding unavailable.");
            var icons = new ThemeIcons();
            try
            {
                long pixels = 0;
                foreach (string file in Directory.EnumerateFiles(directory, "*.png"))
                {
                    if (icons.entries.Count >= 512 || new FileInfo(file).Length > 4194304)
                        throw new InvalidDataException("Icon pack exceeds 512 icons or 4 MiB per file.");
                    byte[] bytes = File.ReadAllBytes(file);
                    if (bytes.Length < 24 || bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71)
                        throw new InvalidDataException("Invalid PNG icon " + file);
                    pixels += Dimension(bytes, 16) * Dimension(bytes, 20);
                    if (pixels > 16777216) throw new InvalidDataException("Icon pack exceeds 16 megapixels.");
                    string name = Path.GetFileNameWithoutExtension(file);
                    if (icons.entries.ContainsKey(name)) throw new InvalidDataException("Duplicate icon " + name);
                    var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    icons.entries.Add(name, image);
                    if (!(LoadImage.Invoke(null, new object[] { image, bytes, true }) is true))
                        throw new InvalidDataException("Unable to decode icon " + name);
                    image.wrapMode = TextureWrapMode.Clamp;
                    image.name = name;
                }
                if (icons.entries.Count == 0) throw new InvalidDataException("No PNG icons found.");
                return icons;
            }
            catch
            {
                icons.Dispose();
                throw;
            }
        }

        private static int Dimension(byte[] bytes, int i)
        {
            int length = bytes[i] << 24 | bytes[i + 1] << 16 | bytes[i + 2] << 8 | bytes[i + 3];
            if (length < 1 || length > 1024) throw new InvalidDataException("Icon dimensions must be 1–1024 px.");
            return length;
        }

        public void Dispose()
        {
            foreach (var texture in entries.Values) UnityEngine.Object.Destroy(texture);
            entries.Clear();
        }
    }
}
