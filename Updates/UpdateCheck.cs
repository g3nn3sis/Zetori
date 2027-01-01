// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared;

namespace Zetori.Updates
{
    internal static class UpdateCheck
    {
        private static readonly TimeSpan PromptWait = TimeSpan.FromSeconds(3);
        private static readonly Stopwatch elapsed = new Stopwatch();
        private static Task<ReleaseInfo?>? check;

        internal static bool Pending => check != null && !check.IsCompleted;

        internal static bool Failed { get; private set; }

        internal static bool Settled => check == null || check.IsCompleted || elapsed.Elapsed >= PromptWait;

        internal static ReleaseInfo? Offered
        {
            get
            {
                ReleaseInfo? newer = check is { Status: TaskStatus.RanToCompletion } ? check.Result : null;
                return newer != null && newer.Version.ToString() != CasterConfig.IgnoredUpdate.Value ? newer : null;
            }
        }

        internal static void Begin()
        {
            if (check != null) return;
            elapsed.Start();
            check = Task.Run(() => FetchNewer());
        }

        private static ReleaseInfo? FetchNewer()
        {
            try
            {
                ReleaseInfo? latest = ReleaseInfo.Parse(Http.GetText(GitHubReleases.Latest, GitHubReleases.Accept, GitHubReleases.TimeoutMilliseconds));
                if (latest == null)
                {
                    Failed = true;
                    return null;
                }
                if (latest.Version <= PluginFiles.Running) return null;
                Log.Info($"{PluginInfo.Name} {latest.Version} is available.");
                return latest;
            }
            catch (Exception e)
            {
                Failed = true;
                Log.Info($"Checking for updates failed: {e.Message}");
                return null;
            }
        }
    }
}
