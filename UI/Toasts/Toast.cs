// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;

namespace Zetori.UI.Toasts
{
    internal static class Toast
    {
        private const string TestMessage = "Test notification";

        internal static ToastFeed Feed { get; } = new ToastFeed();

        private static bool Enabled => CasterConfig.Toasts != null && CasterConfig.Toasts.Value;

        internal static void Show(ToastTopic topic, string message, ToastKind kind = ToastKind.Info, float minimumSeconds = 0f)
        {
            if (Enabled && Setting(topic).Value) Feed.Add(message, kind, minimumSeconds);
        }

        internal static void ShowTest()
        {
            if (Enabled) Feed.Add(TestMessage, ToastKind.Info);
        }

        private static ConfigEntry<bool> Setting(ToastTopic topic) => topic switch
        {
            ToastTopic.Room => CasterConfig.ToastRoom,
            ToastTopic.Players => CasterConfig.ToastPlayers,
            ToastTopic.Recording => CasterConfig.ToastRecording,
            ToastTopic.Replays => CasterConfig.ToastReplays,
            ToastTopic.Photos => CasterConfig.ToastPhotos,
            ToastTopic.Presets => CasterConfig.ToastPresets,
            ToastTopic.CheatAlerts => CasterConfig.CheatAlerts,
            _ => throw new ArgumentOutOfRangeException(nameof(topic), topic, null)
        };
    }
}
