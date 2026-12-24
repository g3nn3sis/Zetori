// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Xunit;
using Zetori.Base.Config;
using Zetori.Hud;

namespace Zetori.Tests.Base.Config
{
    [Collection("Time")]
    public sealed class SettingsHistoryTests : IDisposable
    {
        private const float SecondsBetweenFrames = 10f;

        private readonly string path = Path.Combine(Path.GetTempPath(), $"zetori-history-{Guid.NewGuid():N}.cfg");
        private readonly ConfigFile config;
        private readonly ConfigEntry<bool> enabled;
        private readonly ConfigEntry<HudStyle> style;
        private readonly ConfigEntry<float> scale;
        private readonly ConfigEntry<float> offsetY;

        public SettingsHistoryTests()
        {
            SettingsHistory.Clear();
            Time.frameCount = 1;
            Time.unscaledTime = 0f;
            config = new ConfigFile(path, false);
            enabled = config.Bind("Scoreboard", "Enabled", false, "");
            style = config.Bind("Scoreboard", "Style", HudStyle.Broadcast, "");
            scale = config.Bind("Scoreboard", "Scale", 1f, "");
            offsetY = config.Bind("Scoreboard", "Offset Y", 0f, "");
            SettingsHistory.Track(config);
        }

        public void Dispose()
        {
            SettingsHistory.Clear();
            if (File.Exists(path)) File.Delete(path);
        }

        private void ApplyLook(bool visible, HudStyle lookStyle, float lookScale, float lookOffsetY)
        {
            enabled.Value = visible;
            style.Value = lookStyle;
            scale.Value = lookScale;
            offsetY.Value = lookOffsetY;
        }

        private void NextFrame()
        {
            Time.frameCount++;
            Time.unscaledTime += SecondsBetweenFrames;
        }

        [Fact]
        public void ASilentChangeAddsNoUndoStep()
        {
            SettingsHistory.Silently(() => scale.Value = 0.5f);

            Assert.False(SettingsHistory.CanUndo);

            NextFrame();
            scale.Value = 0.75f;
            SettingsHistory.Undo();

            Assert.Equal(0.5f, scale.Value);
        }

        [Fact]
        public void RedoRestoresTheGroupAndNewChangesDiscardTheRedoBranch()
        {
            ApplyLook(true, HudStyle.Classic, 0.65f, -64f);
            NextFrame();
            scale.Value = 1.25f;
            SettingsHistory.Undo();
            SettingsHistory.Undo();
            SettingsHistory.Redo();
            Assert.True(enabled.Value);
            Assert.Equal(HudStyle.Classic, style.Value);
            Assert.Equal(0.65f, scale.Value);
            Assert.Equal(-64f, offsetY.Value);
            Assert.True(SettingsHistory.CanRedo);
            SettingsHistory.Redo();
            Assert.Equal(1.25f, scale.Value);
            SettingsHistory.Undo();
            scale.Value = 1.5f;
            Assert.False(SettingsHistory.CanRedo);
            SettingsHistory.Redo();
            Assert.Equal(1.5f, scale.Value);
        }

        [Fact]
        public void ChangesInTheFrameOfAMergedDragJoinTheSameStep()
        {
            scale.Value = 0.8f;
            Time.frameCount++;
            Time.unscaledTime += 0.1f;
            scale.Value = 0.7f;
            offsetY.Value = 40f;
            SettingsHistory.Undo();
            Assert.Equal(1f, scale.Value);
            Assert.Equal(0f, offsetY.Value);
            Assert.False(SettingsHistory.CanUndo);
        }

        [Fact]
        public void AWholeLookUndoesInOneStep()
        {
            ApplyLook(true, HudStyle.Classic, 0.65f, -64f);
            Assert.True(SettingsHistory.CanUndo);
            SettingsHistory.Undo();
            Assert.False(SettingsHistory.CanUndo);
            Assert.False(enabled.Value);
            Assert.Equal(HudStyle.Broadcast, style.Value);
            Assert.Equal(1f, scale.Value);
            Assert.Equal(0f, offsetY.Value);
        }

        [Fact]
        public void SwitchingLooksUndoesOneLookAtATime()
        {
            ApplyLook(true, HudStyle.Classic, 0.85f, 0f);
            NextFrame();
            ApplyLook(true, HudStyle.League, 1.1f, 0f);
            SettingsHistory.Undo();
            Assert.Equal(HudStyle.Classic, style.Value);
            Assert.Equal(0.85f, scale.Value);
            SettingsHistory.Undo();
            Assert.False(enabled.Value);
            Assert.False(SettingsHistory.CanUndo);
        }

        [Fact]
        public void EditingAfterALookIsItsOwnStep()
        {
            ApplyLook(true, HudStyle.Classic, 0.85f, 0f);
            NextFrame();
            offsetY.Value = 40f;
            SettingsHistory.Undo();
            Assert.Equal(0f, offsetY.Value);
            Assert.Equal(0.85f, scale.Value);
            Assert.True(SettingsHistory.CanUndo);
        }
    }
}
