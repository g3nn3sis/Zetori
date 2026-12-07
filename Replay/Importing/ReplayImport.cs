// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Storage;

namespace Zetori.Replay.Importing
{
    internal static class ReplayImport
    {
        private const string FileDescription = "Zetori replays";

        internal static Task<string?> Start()
        {
            IntPtr owner = ReplayFilePicker.ActiveWindow();
            var result = new TaskCompletionSource<string?>();
            var thread = new Thread(() => Run(owner, result)) { IsBackground = true, Name = "Zetori replay import" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return result.Task;
        }

        private static void Run(IntPtr owner, TaskCompletionSource<string?> result)
        {
            try
            {
                string? source = ReplayFilePicker.Pick(owner, FileDescription, ReplayFile.Extension);
                result.SetResult(source == null ? null : ReplayFile.Import(source));
            }
            catch (Exception e)
            {
                result.SetException(e);
            }
        }
    }
}
