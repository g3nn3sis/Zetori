// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;

namespace Zetori.Shared.Importing
{
    internal sealed class FileImport<T> where T : class
    {
        private readonly string title;
        private readonly string description;
        private readonly IReadOnlyList<string> extensions;
        private readonly Func<string, T> read;
        private readonly Func<T, string> apply;
        private Task<T?>? running;

        internal FileImport(string title, string description, string extension, Func<string, T> read, Func<T, string> apply)
            : this(title, description, new[] { extension }, read, apply)
        {
        }

        internal FileImport(string title, string description, IReadOnlyList<string> extensions, Func<string, T> read, Func<T, string> apply)
        {
            this.title = title;
            this.description = description;
            this.extensions = extensions;
            this.read = read;
            this.apply = apply;
            Pick = StartPicker;
        }

        internal Action Pick { get; }
        internal bool IsRunning => running != null;
        internal string? Status { get; private set; }

        private void StartPicker()
        {
            if (IsRunning) return;
            Status = null;
            try
            {
                IntPtr owner = FilePicker.ActiveWindow();
                var result = new TaskCompletionSource<T?>();
                var thread = new Thread(() => PickAndRead(owner, result)) { IsBackground = true, Name = $"Zetori {title}" };
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                running = result.Task;
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        internal bool Poll()
        {
            if (running == null || !running.IsCompleted) return false;
            Task<T?> finished = running;
            running = null;
            if (finished.IsFaulted)
            {
                Fail(finished.Exception!.GetBaseException());
                return false;
            }
            if (finished.Result is not T imported) return false;
            try
            {
                Status = $"Imported {apply(imported)}.";
                return true;
            }
            catch (Exception e)
            {
                Fail(e);
                return false;
            }
        }

        private void PickAndRead(IntPtr owner, TaskCompletionSource<T?> result)
        {
            try
            {
                string? source = FilePicker.Pick(owner, title, description, extensions);
                result.SetResult(source == null ? null : read(source));
            }
            catch (Exception e)
            {
                result.SetException(e);
            }
        }

        private void Fail(Exception e)
        {
            Log.Exception(e, $"{title} failed");
            Status = $"Import failed: {e.Message}";
        }
    }
}
