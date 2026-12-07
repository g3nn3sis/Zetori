// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using UnityEngine;

namespace Zetori.Shared
{
    internal sealed class DiskChangeCheck
    {
        private const float IntervalSeconds = 1f;

        private readonly Func<string> path;
        private DateTime stamp;
        private float nextCheck;

        internal DiskChangeCheck(Func<string> path) => this.path = path;

        internal bool Changed()
        {
            if (Time.unscaledTime < nextCheck) return false;
            nextCheck = Time.unscaledTime + IntervalSeconds;
            DateTime current = ReadStamp();
            if (current == stamp) return false;
            stamp = current;
            return true;
        }

        private DateTime ReadStamp()
        {
            string target = path();
            try
            {
                if (Directory.Exists(target)) return Directory.GetLastWriteTimeUtc(target);
                if (File.Exists(target)) return File.GetLastWriteTimeUtc(target);
                return DateTime.MinValue;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce($"disk-change-{target}", e, $"Checking '{target}' for changes failed");
                return stamp;
            }
        }
    }
}
