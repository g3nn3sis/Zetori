// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Obs;

namespace Zetori.Tests.Obs
{
    public sealed class ObsAutomationTests
    {
        private readonly ObsAutomation automation = new ObsAutomation();
        private readonly List<ObsAction> actions = new List<ObsAction>();
        private bool replayOpen;
        private bool matchRunning;
        private bool recording;
        private string cameraMode = "Default";
        private double now;

        [Fact]
        public void DoesNothingWithoutRules()
        {
            Tick();
            replayOpen = matchRunning = recording = true;
            cameraMode = "Freecam";
            Tick();

            Assert.Empty(actions);
        }

        [Fact]
        public void IgnoresTheFirstSample()
        {
            automation.SetRule(ObsTrigger.ReplayOpened, ObsAction.StartRecord);
            automation.SetRule(ObsTrigger.CameraModeChanged, ObsAction.SaveReplayBuffer, "Default");
            replayOpen = true;

            Tick();
            Tick();

            Assert.Empty(actions);
        }

        [Fact]
        public void EmitsEachConfiguredActionOncePerEdge()
        {
            automation.SetRule(ObsTrigger.ReplayOpened, ObsAction.SwitchScene("Replay"));
            automation.SetRule(ObsTrigger.ReplayClosed, ObsAction.SwitchScene("Game"));
            automation.SetRule(ObsTrigger.MatchStarted, ObsAction.StartRecord);
            automation.SetRule(ObsTrigger.MatchEnded, ObsAction.StopRecord);
            automation.SetRule(ObsTrigger.RecordingStarted, ObsAction.SaveReplayBuffer);
            automation.SetRule(ObsTrigger.RecordingStopped, ObsAction.SwitchScene("Break"));
            Tick();

            replayOpen = matchRunning = recording = true;
            Tick();
            Tick();
            Assert.Equal(new[] { "SwitchScene:Replay", "StartRecord:", "SaveReplayBuffer:" }, Emitted());

            actions.Clear();
            replayOpen = matchRunning = recording = false;
            Tick();
            Tick();
            Assert.Equal(new[] { "SwitchScene:Game", "StopRecord:", "SwitchScene:Break" }, Emitted());
        }

        [Fact]
        public void ReactsOnlyToTheChosenCameraMode()
        {
            automation.SetRule(ObsTrigger.CameraModeChanged, ObsAction.SwitchScene("Drone"), "Freecam");
            Tick();

            cameraMode = "Spectator";
            Tick();
            Assert.Empty(actions);

            cameraMode = "Freecam";
            Tick();
            Tick();
            Assert.Equal(new[] { "SwitchScene:Drone" }, Emitted());
        }

        [Fact]
        public void RepeatedEdgesWaitForTheCooldown()
        {
            automation.SetRule(ObsTrigger.MatchStarted, ObsAction.StartRecord);
            automation.SetRule(ObsTrigger.MatchEnded, ObsAction.StopRecord);
            Tick();

            Toggle(0);
            Toggle(0.5);
            Toggle(0.5);
            Toggle(0.5);
            Assert.Equal(new[] { "StartRecord:", "StopRecord:" }, Emitted());

            actions.Clear();
            Toggle(ObsAutomation.CooldownSeconds);
            Assert.Equal(new[] { "StartRecord:" }, Emitted());
        }

        [Fact]
        public void ReopeningDuringTheCooldownStillEndsOnTheRightScene()
        {
            automation.SetRule(ObsTrigger.ReplayOpened, ObsAction.SwitchScene("Replay"));
            automation.SetRule(ObsTrigger.ReplayClosed, ObsAction.SwitchScene("Game"));
            Tick();
            replayOpen = true;
            Tick();
            now = 0.5;
            replayOpen = false;
            Tick();
            now = 1;
            replayOpen = true;
            Tick();
            Assert.Equal(new[] { "SwitchScene:Replay", "SwitchScene:Game" }, Emitted());

            now = ObsAutomation.CooldownSeconds;
            Tick();
            Tick();
            Assert.Equal(new[] { "SwitchScene:Replay", "SwitchScene:Game", "SwitchScene:Replay" }, Emitted());
        }

        [Fact]
        public void AnActionHeldBackIsDroppedOnceItNoLongerApplies()
        {
            automation.SetRule(ObsTrigger.CameraModeChanged, ObsAction.SwitchScene("Drone"), "Freecam");
            automation.SetRule(ObsTrigger.CameraModeChanged, ObsAction.SwitchScene("Chase"), "Follow");
            Tick();
            foreach (string mode in new[] { "Freecam", "Follow", "Freecam", "Default" })
            {
                cameraMode = mode;
                Tick();
            }
            now = ObsAutomation.CooldownSeconds * 2;
            Tick();

            Assert.Equal(new[] { "SwitchScene:Drone", "SwitchScene:Chase" }, Emitted());
        }

        [Fact]
        public void RemovingARuleStopsItsActions()
        {
            automation.SetRule(ObsTrigger.ReplayOpened, ObsAction.StartRecord);
            automation.SetRule(ObsTrigger.ReplayOpened, ObsAction.None);
            Tick();

            replayOpen = true;
            Tick();

            Assert.Empty(actions);
        }

        [Fact]
        public void ABlankSceneIsNoAction() => Assert.Equal(ObsActionKind.None, ObsAction.SwitchScene(" ").Kind);

        private void Toggle(double elapsed)
        {
            now += elapsed;
            matchRunning = !matchRunning;
            Tick();
        }

        private void Tick() => automation.Tick(replayOpen, matchRunning, cameraMode, recording, now, actions);

        private string[] Emitted() => actions.Select(action => $"{action.Kind}:{action.Scene}").ToArray();
    }
}
