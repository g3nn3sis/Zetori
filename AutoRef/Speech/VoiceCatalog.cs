// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using Zetori.Base;

namespace Zetori.AutoRef.Speech
{
    internal static class VoiceCatalog
    {
        private const int ListTimeoutMs = 15000;
        private const string ListLogKey = "voice-list";

        private static readonly IReadOnlyList<InstalledVoice> None = Array.Empty<InstalledVoice>();
        private static Task<IReadOnlyList<InstalledVoice>>? listing;

        internal static IReadOnlyList<InstalledVoice> Voices
        {
            get
            {
                listing ??= Task.Run(ListNow);
                return listing.Status == TaskStatus.RanToCompletion ? listing.Result : None;
            }
        }

        private static IReadOnlyList<InstalledVoice> ListNow()
        {
            string listPath = SpeechWorkspace.PathFor(Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                SpeechWorkspace.Prepare();
                SpeechWorkspace.Run(VoiceListScript.Build(listPath), ListTimeoutMs);
                return VoiceListScript.Parse(File.ReadAllText(listPath, Encoding.UTF8));
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(ListLogKey, e, "Listing the Windows voices failed");
                return None;
            }
            finally
            {
                SpeechWorkspace.Delete(listPath);
            }
        }
    }
}
