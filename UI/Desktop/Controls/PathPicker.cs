// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Security;
using UnityEngine;

namespace Zetori.UI.Desktop.Controls
{
    internal sealed class PathPicker
    {
        private const int PageSize = 12;

        private readonly bool foldersOnly;
        private string location;
        private Task<Listing>? pending;
        private Listing listing = new Listing();
        private bool open;
        private int page;

        public PathPicker(bool foldersOnly, string? initialDirectory = null)
        {
            this.foldersOnly = foldersOnly;
            location = initialDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        public string? Draw(string label)
        {
            if (GUILayout.Button(label))
            {
                open = !open;
                if (open) Navigate(location);
            }
            if (!open) return null;
            if (pending != null && pending.IsCompleted && Event.current.type == EventType.Layout)
            {
                listing = pending.GetAwaiter().GetResult();
                pending = null;
            }
            GUILayout.BeginVertical(GUI.skin.box);
            if (pending != null)
            {
                GUILayout.Label("Reading directory...");
                GUILayout.EndVertical();
                return null;
            }
            GUILayout.Label(location);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Drives")) Navigate(string.Empty);
            if (listing.Parent != null && GUILayout.Button("Up")) Navigate(listing.Parent);
            if (GUILayout.Button("Refresh")) Navigate(location);
            GUILayout.EndHorizontal();
            if (listing.Error != null) GUILayout.Label(listing.Error);
            int count = listing.Entries.Length;
            int start = page * PageSize;
            string? result = null;
            for (int i = start; i < Math.Min(start + PageSize, count); i++)
            {
                if (!GUILayout.Button(listing.Labels[i])) continue;
                if (i < listing.Directories) Navigate(listing.Entries[i]);
                else result = listing.Entries[i];
            }
            GUILayout.BeginHorizontal();
            if (start > 0 && GUILayout.Button("Previous")) page--;
            if (start + PageSize < count && GUILayout.Button("Next")) page++;
            GUILayout.EndHorizontal();
            if (foldersOnly && location.Length > 0 && listing.Error == null && GUILayout.Button("Select this folder"))
                result = location;
            if (result != null || GUILayout.Button("Cancel")) open = false;
            GUILayout.EndVertical();
            return result;
        }

        private void Navigate(string directory)
        {
            location = directory;
            page = 0;
            pending = Task.Run(() => new Listing(directory, foldersOnly));
        }

        private sealed class Listing
        {
            internal string[] Entries { get; } = Array.Empty<string>();
            internal string[] Labels { get; } = Array.Empty<string>();
            internal int Directories { get; }
            internal string? Parent { get; }
            internal string? Error { get; }

            internal Listing()
            {
            }

            internal Listing(string directory, bool foldersOnly)
            {
                try
                {
                    bool drives = directory.Length == 0;
                    if (!drives) Parent = Directory.GetParent(directory)?.FullName ?? string.Empty;
                    string[] dirs = drives ? Directory.GetLogicalDrives() : Directory.GetDirectories(directory);
                    string[] files = drives || foldersOnly ? Array.Empty<string>() : Directory.GetFiles(directory);
                    Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    Directories = dirs.Length;
                    Entries = new string[dirs.Length + files.Length];
                    dirs.CopyTo(Entries, 0);
                    files.CopyTo(Entries, dirs.Length);
                    Labels = new string[Entries.Length];
                    for (int i = 0; i < Entries.Length; i++)
                        Labels[i] = drives ? Entries[i] : Path.GetFileName(Entries[i]) + (i < Directories ? "/" : string.Empty);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is ArgumentException || ex is NotSupportedException)
                {
                    Error = ex.Message;
                }
            }
        }
    }
}
