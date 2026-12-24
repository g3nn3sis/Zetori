// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal sealed class ReplayFiles
    {
        internal const string ReplayExtension = ".gcreplay";
        internal const string CameraPathExtension = ".gcpath";
        internal const string CameraPathsExtension = ".gcpaths";
        internal const string CameraPathsBackupExtension = ".gcpaths.bak";
        internal const string InfoExtension = ".gcinfo";
        internal const string MixExtension = ".gcmix";
        internal const string ThumbnailExtension = ".png";

        private static readonly string[] CompanionExtensions =
        {
            CameraPathExtension, CameraPathsExtension, CameraPathsBackupExtension, InfoExtension, MixExtension
        };

        private readonly string replays;
        private readonly string thumbnails;

        internal ReplayFiles(string replays, string thumbnails)
        {
            this.replays = replays;
            this.thumbnails = thumbnails;
        }

        internal string PathOf(string name, string extension = ReplayExtension) => Path.Combine(replays, name + extension);

        internal string ThumbnailOf(string name) => Path.Combine(thumbnails, name + ThumbnailExtension);

        internal string[] All(string name) => new[] { PathOf(name) }
            .Concat(CompanionExtensions.Select(extension => PathOf(name, extension)))
            .Append(ThumbnailOf(name))
            .ToArray();

        internal bool Exists(string name) => All(name).Any(File.Exists);

        internal bool Rename(string name, string newName)
        {
            if (!File.Exists(PathOf(name))) return false;
            if (name == newName) return true;
            if (!string.Equals(name, newName, StringComparison.OrdinalIgnoreCase) && Exists(newName)) return false;
            Move(Pairs(name, newName));
            return true;
        }

        internal bool MoveIn(string source, string name)
        {
            if (!File.Exists(source) || Exists(name)) return false;
            Move(CompanionExtensions
                .Select(extension => (Path.ChangeExtension(source, extension), PathOf(name, extension)))
                .Prepend((source, PathOf(name))));
            return true;
        }

        internal IReadOnlyList<(string Item, Exception Error)> Delete(string name)
        {
            var failures = Attempt(All(name).Take(1).Where(File.Exists), File.Delete);
            return failures.Count > 0 ? failures : Attempt(All(name).Skip(1).Where(File.Exists), File.Delete);
        }

        internal string Duplicate(string name)
        {
            string source = PathOf(name);
            if (!File.Exists(source)) throw new FileNotFoundException($"Replay '{name}' does not exist.", source);
            string copy = CopyName(name);
            AllOrNothing(Pairs(name, copy), File.Copy, (_, target) => File.Delete(target));
            return copy;
        }

        private string CopyName(string name)
        {
            string copy = $"{name} copy";
            for (int number = 2; Exists(copy); number++) copy = $"{name} copy {number}";
            return copy;
        }

        private IEnumerable<(string Source, string Target)> Pairs(string name, string newName) =>
            All(name).Zip(All(newName), (source, target) => (source, target));

        private static void Move(IEnumerable<(string Source, string Target)> files) =>
            AllOrNothing(files, File.Move, (source, target) => File.Move(target, source));

        private static void AllOrNothing(IEnumerable<(string Source, string Target)> files, Action<string, string> apply, Action<string, string> revert)
        {
            var done = new Stack<(string Source, string Target)>();
            try
            {
                foreach ((string source, string target) in files.Where(file => File.Exists(file.Source)))
                {
                    apply(source, target);
                    done.Push((source, target));
                }
            }
            catch (Exception failure)
            {
                var stranded = Attempt(done, file => revert(file.Source, file.Target));
                if (stranded.Count == 0) throw;
                throw new AggregateException(stranded.Select(file => file.Error).Prepend(failure));
            }
        }

        private static List<(T Item, Exception Error)> Attempt<T>(IEnumerable<T> items, Action<T> action)
        {
            var failures = new List<(T Item, Exception Error)>();
            foreach (T item in items)
            {
                try { action(item); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { failures.Add((item, e)); }
            }
            return failures;
        }
    }
}
