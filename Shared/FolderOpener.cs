// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;

namespace Zetori.Shared
{
    internal static class FolderOpener
    {
        internal static void Open(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                using Process? opened = Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
            }
            catch (Exception e) { Log.Exception(e, $"Opening the folder '{folder}' failed"); }
        }
    }
}
