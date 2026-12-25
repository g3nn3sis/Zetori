// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Replay.Storage;

namespace Zetori.Replay.Library
{
    internal sealed class ReplayInfoStore
    {
        private readonly object gate = new object();
        private readonly ReplayFiles files;

        internal ReplayInfoStore(ReplayFiles files) => this.files = files;

        internal ReplayInfo? Read(string name)
        {
            lock (gate) return Load(name);
        }

        internal ReplayInfo Record(string name, ReplayFacts facts, Action<ReplayNotes>? annotate = null)
        {
            lock (gate)
            {
                ReplayInfo? existing = Load(name);
                bool richer = !facts.Complete && existing != null && existing.Facts.Complete && existing.Facts.Matches(facts.Length, facts.WriteTicks);
                var info = new ReplayInfo(richer ? existing!.Facts : facts, existing?.Notes ?? new ReplayNotes());
                annotate?.Invoke(info.Notes);
                Save(name, info);
                return info;
            }
        }

        internal ReplayInfo Annotate(string name, ReplayFacts fallback, Action<ReplayNotes> change, out bool saved)
        {
            lock (gate)
            {
                ReplayInfo? existing = Load(name);
                ReplayFacts facts = existing != null && existing.Facts.Version != 0 && existing.Facts.Matches(fallback.Length, fallback.WriteTicks)
                    ? existing.Facts
                    : fallback;
                var info = new ReplayInfo(facts, existing?.Notes ?? new ReplayNotes());
                change(info.Notes);
                saved = Save(name, info);
                return info;
            }
        }

        internal bool Exclusive(Func<bool> change)
        {
            lock (gate) return change();
        }

        private ReplayInfo? Load(string name)
        {
            SidecarState state = ReplayInfoFile.Read(PathOf(name), out ReplayInfo? info);
            if (state == SidecarState.Damaged) Log.WarningOnce($"replay-info-{name}", $"The saved details of replay '{name}' were damaged and are not used.");
            return state == SidecarState.Loaded ? info : null;
        }

        private bool Save(string name, ReplayInfo info) => File.Exists(files.PathOf(name)) && ReplayInfoFile.Write(PathOf(name), info);

        private string PathOf(string name) => files.PathOf(name, ReplayFiles.InfoExtension);
    }
}
