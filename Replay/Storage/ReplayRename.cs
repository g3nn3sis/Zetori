// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Storage
{
    internal static class ReplayRename
    {
        internal static bool TryMove(string source, string target, string sourceCameraPath, string targetCameraPath)
        {
            if (!File.Exists(source)) return false;
            bool caseOnly = string.Equals(source, target, StringComparison.OrdinalIgnoreCase);
            if (!caseOnly && (File.Exists(target) || File.Exists(targetCameraPath))) return false;
            bool hasCameraPath = File.Exists(sourceCameraPath);
            File.Move(source, target);
            try
            {
                if (hasCameraPath) File.Move(sourceCameraPath, targetCameraPath);
                return true;
            }
            catch
            {
                File.Move(target, source);
                throw;
            }
        }
    }
}
