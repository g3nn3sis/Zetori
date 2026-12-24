// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class RenderQueue
    {
        private readonly List<RenderQueueItem> items = new List<RenderQueueItem>();
        private int nextId = 1;

        internal RenderQueue() { }

        internal RenderQueue(IEnumerable<RenderQueueItem> restored)
        {
            foreach (RenderQueueItem item in restored)
            {
                if (item.IsActive) item.State = RenderItemState.Waiting;
                items.Add(item);
                nextId = Math.Max(nextId, item.Id + 1);
            }
        }

        internal IReadOnlyList<RenderQueueItem> Items => items;
        internal RenderQueueItem? Active => items.Find(item => item.IsActive);
        internal RenderQueueItem? Next => Active != null ? null : items.Find(item => item.State == RenderItemState.Waiting);

        internal RenderQueueItem Add(RenderJob job)
        {
            var item = new RenderQueueItem(nextId++, job);
            items.Add(item);
            return item;
        }

        internal RenderQueueItem? Find(int id) => items.Find(item => item.Id == id);

        internal bool Claims(string target) => items.Exists(item =>
            (item.State == RenderItemState.Waiting || item.IsActive)
            && string.Equals(OutputPath.Target(item.Job.OutputDirectory, item.Job.FileName, item.Job.Format), target, StringComparison.OrdinalIgnoreCase));

        internal bool Start(int id) => Active == null && Change(id, RenderItemState.Running, RenderItemState.Waiting);

        internal bool Pause(int id) => Change(id, RenderItemState.Paused, RenderItemState.Running);

        internal bool Resume(int id) => Change(id, RenderItemState.Running, RenderItemState.Paused);

        internal bool Complete(int id) => Change(id, RenderItemState.Completed, RenderItemState.Running);

        internal bool Fail(int id, string error)
        {
            if (!Change(id, RenderItemState.Failed, RenderItemState.Running, RenderItemState.Paused)) return false;
            Find(id)!.Error = error;
            return true;
        }

        internal bool Cancel(int id) =>
            Change(id, RenderItemState.Cancelled, RenderItemState.Waiting, RenderItemState.Running, RenderItemState.Paused);

        internal bool Retry(int id) => Change(id, RenderItemState.Waiting, RenderItemState.Failed, RenderItemState.Cancelled);

        internal bool AllowOverwrite(int id)
        {
            RenderQueueItem? item = Find(id);
            if (item == null || item.IsActive) return false;
            RenderJobBuilder builder = item.Job.ToBuilder();
            builder.OverwriteConfirmed = true;
            item.Job = builder.Build();
            item.State = RenderItemState.Waiting;
            item.Error = string.Empty;
            return true;
        }

        internal bool Remove(int id) => items.RemoveAll(item => item.Id == id && !item.IsActive) > 0;

        internal bool Move(int id, int index)
        {
            RenderQueueItem? item = Find(id);
            if (item == null) return false;
            items.Remove(item);
            items.Insert(Math.Max(0, Math.Min(items.Count, index)), item);
            return true;
        }

        private bool Change(int id, RenderItemState to, params RenderItemState[] from)
        {
            RenderQueueItem? item = Find(id);
            if (item == null || !from.Contains(item.State)) return false;
            item.State = to;
            item.Error = string.Empty;
            return true;
        }
    }
}
