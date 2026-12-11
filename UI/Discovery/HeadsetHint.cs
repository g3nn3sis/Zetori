// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using TMPro;
using UnityEngine;
using Zetori.Base;
using Zetori.Hud;
using Zetori.Notifications;

namespace Zetori.UI.Discovery
{
    internal sealed class HeadsetHint : IDisposable
    {
        private const int LineLength = 44;
        private const float Distance = 0.8f;
        private const float Height = -0.08f;
        private const float RowPitch = 0.04f;
        private const float FontSize = 0.2f;
        private const float LifeSeconds = 10f;
        private const float FadeInSeconds = 0.3f;
        private const float FadeOutSeconds = 0.5f;

        private static readonly Vector2 RowSize = new Vector2(1.2f, RowPitch);
        private static readonly Vector3 Position = new Vector3(0f, Height, Distance);

        private readonly HeadsetText text = new HeadsetText($"_{PluginInfo.Name} Headset Hint", "Hint", RowSize, RowPitch, FontSize);
        private IReadOnlyList<string> lines = Array.Empty<string>();
        private float age;

        internal bool Open { get; private set; }

        internal float ShownSeconds => age;

        internal void Show(string hint)
        {
            lines = HintLines.Split(hint, LineLength);
            age = 0f;
            Open = lines.Count > 0;
        }

        internal void Close()
        {
            Open = false;
            text.Hide();
        }

        internal void Tick(float dt)
        {
            if (!Open) return;
            age += dt;
            if (age >= LifeSeconds)
            {
                Close();
                return;
            }
            GTPlayer? player = GTPlayer.Instance;
            Camera? headset = player != null ? player.mainCamera : null;
            text.Headset = headset;
            if (headset == null)
            {
                text.Hide();
                return;
            }
            Render(headset, Opacity());
        }

        private void Render(Camera headset, float opacity)
        {
            Transform root = text.RootUnder(headset.transform);
            if (root.localPosition != Position) root.localPosition = Position;
            text.ApplyFont(NotificationStyle.Font);
            bool backdrops = NotificationStyle.HasBackground;
            Color textColor = NotificationStyle.TextColor;
            textColor.a = opacity;
            for (int i = 0; i < lines.Count; i++)
            {
                TextMeshPro row = text.RowAt(i);
                if (row.text != lines[i]) row.text = lines[i];
                if (row.color != textColor) row.color = textColor;
                if (backdrops) NotificationStyle.FrameBackdrop(text.BackdropAt(i), row, opacity, RowPitch);
            }
            text.HideRowsFrom(lines.Count);
            text.HideBackdropsFrom(backdrops ? lines.Count : 0);
            text.Show();
        }

        private float Opacity() => Mathf.Clamp01(Mathf.Min(age / FadeInSeconds, (LifeSeconds - age) / FadeOutSeconds));

        public void Dispose() => text.Dispose();
    }
}
