// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Newtonsoft.Json.Linq;
using Zetori.Base;
using Zetori.Shared;

namespace Zetori.Updates
{
    internal static class WhatsNew
    {
        private static Task<string>? notes;

        internal static bool Ready => notes is { IsCompleted: true };

        internal static string Notes => notes is { Status: TaskStatus.RanToCompletion } ? notes.Result : string.Empty;

        internal static void Begin()
        {
            if (!LaunchHistory.Updated || notes != null) return;
            notes = Task.Run(FetchNotes);
        }

        private static string FetchNotes()
        {
            try
            {
                JArray releases = JArray.Parse(Http.GetText(GitHubReleases.Recent, GitHubReleases.Accept, GitHubReleases.TimeoutMilliseconds));
                JToken? running = releases.FirstOrDefault(release => ReleaseInfo.VersionOf(release) == PluginFiles.Running);
                return ((string?)running?["body"] ?? string.Empty).Trim();
            }
            catch (Exception e)
            {
                Log.Info($"Loading the release notes failed: {e.Message}");
                return string.Empty;
            }
        }
    }
}
