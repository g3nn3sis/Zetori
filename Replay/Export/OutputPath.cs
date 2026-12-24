// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Replay.Export
{
    internal static class OutputPath
    {
        internal const int MaximumPathLength = 259;
        private const int MaximumSanitisedLength = 120;
        private const string VideoExtension = ".mp4";
        private const string PartSuffix = ".part";
        private const string AudioPartSuffix = ".wav.part";
        private const string MuxPartSuffix = ".mux.part";
        private const string SequenceAudioName = "audio.wav";
        private const string FallbackName = "render";
        private const string IllegalCharacters = "<>:\"/\\|?*";
        private const string PortDigits = "0123456789\u00b9\u00b2\u00b3";

        private static readonly string[] Devices = { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" };
        private static readonly string[] Ports = { "COM", "LPT" };

        internal static string Extension(RenderFormat format) =>
            format == RenderFormat.H264 || format == RenderFormat.H265 ? VideoExtension : string.Empty;

        internal static string Stem(string name, RenderFormat format)
        {
            string extension = Extension(format);
            return extension.Length > 0 && name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? name.Substring(0, name.Length - extension.Length)
                : name;
        }

        internal static RenderProblemKind? Check(string name, RenderFormat format)
        {
            string stem = Stem(name, format);
            if (string.IsNullOrWhiteSpace(stem)) return RenderProblemKind.EmptyFileName;
            if (stem.Any(IsIllegal) || stem.EndsWith(".", StringComparison.Ordinal) || stem.EndsWith(" ", StringComparison.Ordinal))
                return RenderProblemKind.IllegalFileName;
            return IsReserved(stem) ? RenderProblemKind.ReservedFileName : null;
        }

        internal static string Sanitise(string name)
        {
            string cleaned = new string(name.Select(character => IsIllegal(character) ? '_' : character).ToArray()).Trim();
            if (cleaned.Length > MaximumSanitisedLength) cleaned = cleaned.Substring(0, MaximumSanitisedLength);
            cleaned = cleaned.TrimEnd('.', ' ');
            if (cleaned.Length == 0) return FallbackName;
            return IsReserved(cleaned) ? "_" + cleaned : cleaned;
        }

        internal static string Target(string directory, string name, RenderFormat format) =>
            Path.Combine(directory, Stem(name, format) + Extension(format));

        internal static string FreeName(string directory, string name, RenderFormat format, Func<string, bool> exists)
        {
            string stem = Stem(name, format);
            string candidate = stem;
            for (int number = 2; exists(Target(directory, candidate, format)); number++)
                candidate = $"{stem} ({number.ToString(CultureInfo.InvariantCulture)})";
            return candidate;
        }

        internal static string Publish(string temporary, string target, bool overwrite)
        {
            string published = target;
            if (File.Exists(target) && !(overwrite && TryDelete(target)))
            {
                string folder = Path.GetDirectoryName(target)!;
                string name = FreeName(folder, Path.GetFileNameWithoutExtension(target), RenderFormat.H264, File.Exists);
                published = Target(folder, name, RenderFormat.H264);
            }
            File.Move(temporary, published);
            return published;
        }

        internal static string TemporaryVideo(string target) => target + PartSuffix;

        internal static string TemporaryAudio(string target) => target + AudioPartSuffix;

        internal static string TemporaryMux(string target) => target + MuxPartSuffix;

        internal static string FrameName(int index) => "frame_" + index.ToString("D6", CultureInfo.InvariantCulture) + ".png";

        internal static string FrameFile(string folder, int index) => Path.Combine(folder, FrameName(index));

        internal static string SequenceAudio(string folder) => Path.Combine(folder, SequenceAudioName);

        private static bool TryDelete(string path)
        {
            try
            {
                File.Delete(path);
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        internal static int LongestPathLength(string target, RenderFormat format, int frames) =>
            Extension(format).Length > 0
                ? TemporaryAudio(target).Length
                : target.Length + 1 + Math.Max(SequenceAudioName.Length, FrameName(Math.Max(0, frames - 1)).Length);

        private static bool IsIllegal(char character) => character < ' ' || IllegalCharacters.IndexOf(character) >= 0;

        private static bool IsReserved(string name)
        {
            int dot = name.IndexOf('.');
            string device = (dot < 0 ? name : name.Substring(0, dot)).TrimEnd(' ');
            if (Devices.Contains(device, StringComparer.OrdinalIgnoreCase)) return true;
            return device.Length == 4 && PortDigits.IndexOf(device[3]) >= 0
                && Ports.Contains(device.Substring(0, 3), StringComparer.OrdinalIgnoreCase);
        }
    }
}
