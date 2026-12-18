// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Photo;
using Zetori.GameCamera.Vr;
using Zetori.Hud;
using Zetori.Hud.Editing;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.Shared;
using Zetori.UI.Discovery;
using Zetori.UI.InGame;
using Zetori.UI.Panels;
using Zetori.UI.Sounds;
using Zetori.UI.Tips;
using Zetori.UI.Toasts;
using Zetori.UI.Loading;
using Zetori.Updates;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Zetori.UI
{
    internal sealed class CoreUI : ObjectComponent
    {
        internal const float FadeDuration = 0.18f;

        private readonly IdlePanels idle = new IdlePanels();
        private PanelOrchestrator? panels;
        private InGamePanel? inGamePanel;
        private ReplayTimeline? timeline;
        private float timelineProgress;
        private bool panelsShown = true;
        private bool wasReplaying;
        private bool wasInVr;
        private bool desktopDefaultApplied;
        private bool vrDefaultApplied;
        private UpdatePrompt? updatePrompt;
        private bool updateOffered;
        private WhatsNewPrompt? whatsNew;
        private bool whatsNewOffered;
        private GuidedTour? tour;
        private bool tourOffered;
        private FeatureHints? hints;
        internal static bool Visible = true;
        internal static bool TimelineVisible = true;

        private static bool CtrlHeld => Keyboard.current is Keyboard keyboard && keyboard.ctrlKey.isPressed;

        private bool UpdatePromptHoldsPanels => panels == null && updatePrompt != null && updatePrompt.Expanded && !VrCameraRig.HeadsetActive;

        internal void Update()
        {
            if (LoadingScreen.Showing) return;
            DesktopThemeEditor.Sync();
            Toast.Feed.Tick(Time.unscaledDeltaTime);
            TickUpdatePrompt();
            if (UpdatePromptHoldsPanels) return;
            panels ??= new PanelOrchestrator();
            KeyBinds.Tick();
            ApplyDefaultPreset(panels);
            TickTour(panels);
            TickWhatsNew();
            ClosePanelsOnEnteringVr();
            if (CasterConfig.KeyPressed(CasterConfig.MenuKey))
            {
                if (HudEditor.Editing) HudEditor.End();
                else
                {
                    Visible = !Visible;
                    InteractionSounds.Play(Visible ? InteractionCue.Open : InteractionCue.Close);
                }
            }
            if (CasterConfig.KeyPressed(CasterConfig.EditHudKey)) HudEditor.Toggle();
            if (CasterConfig.KeyPressed(CasterConfig.HideBroadcastHudKey)) BroadcastHud.Toggle();
            if (CasterConfig.KeyPressed(CasterConfig.SearchKey)) panels.OpenSearch();
            if (CasterConfig.KeyPressed(CasterConfig.UndoKey) && CtrlHeld)
            {
                if (Keyboard.current.shiftKey.isPressed) SettingsHistory.Redo();
                else SettingsHistory.Undo();
            }
            if (PresetKeys.Pressed() is string preset && Presets.Load(preset)) panels.ReapplyFromConfig();
            SyncTimelineToggle();
            timeline?.Tick(Time.unscaledDeltaTime);
            idle.Tick(DesktopThemeEditor.Visible || (hints != null && hints.KeepsPanelsAwake));
            panelsShown = Visible && !idle.Hidden;
            (hints ??= new FeatureHints(panels)).Tick(Time.unscaledDeltaTime, panelsShown, tour != null || whatsNew != null || updatePrompt != null, inGamePanel);
            panels.Reveal(panelsShown);
            timelineProgress = Mathf.MoveTowards(timelineProgress, TimelineVisible ? 1f : 0f, Time.unscaledDeltaTime / FadeDuration);
            if (panelsShown) panels.Tick(timelineProgress > 0f);
        }

        private void TickUpdatePrompt()
        {
            if (!updateOffered && UpdateCheck.Offered is ReleaseInfo release)
            {
                updateOffered = true;
                updatePrompt = new UpdatePrompt(release);
            }
            if (updatePrompt == null) return;
            updatePrompt.Tick(Time.unscaledDeltaTime);
            if (!updatePrompt.Dismissed) return;
            updatePrompt.Dispose();
            updatePrompt = null;
        }

        private void TickTour(PanelOrchestrator orchestrator)
        {
            if (!tourOffered)
            {
                tourOffered = true;
                if (GuidedTour.Wanted) tour = new GuidedTour(orchestrator);
            }
            if (tour == null) return;
            tour.Tick(Time.unscaledDeltaTime);
            if (!tour.Finished) return;
            tour.Dispose();
            tour = null;
        }

        private void TickWhatsNew()
        {
            if (!whatsNewOffered && WhatsNew.Ready)
            {
                whatsNewOffered = true;
                if (WhatsNew.Notes.Length > 0) whatsNew = new WhatsNewPrompt(WhatsNew.Notes);
            }
            if (whatsNew == null) return;
            whatsNew.Tick(Time.unscaledDeltaTime);
            if (!whatsNew.Dismissed) return;
            whatsNew.Dispose();
            whatsNew = null;
        }

        internal void LateUpdate()
        {
            if (LoadingScreen.Showing)
            {
                PrepareInGamePanel();
                return;
            }
            if (panels == null) return;
            inGamePanel ??= new InGamePanel(panels);
            try { inGamePanel.Tick(); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel", e, "Updating the in-game panel failed"); }
        }

        private void PrepareInGamePanel()
        {
            HeadsetPreparation preparation = HeadsetPreparation.Current;
            if (!preparation.Wants(VrCameraRig.HeadsetActive) || preparation.PanelReady) return;
            try
            {
                Stopwatch watch = StartupTiming.Begin();
                panels ??= new PanelOrchestrator();
                inGamePanel ??= new InGamePanel(panels);
                if (inGamePanel.Prepare()) preparation.MarkPanelReady();
                StartupTiming.Report("preparing the in-game panel", watch);
            }
            catch (Exception e)
            {
                preparation.Fail();
                Log.ExceptionOnce("in-game-panel-prepare", e, "Preparing the in-game panel failed");
            }
        }

        private void ApplyDefaultPreset(PanelOrchestrator orchestrator)
        {
            bool inVr = VrCameraRig.HeadsetActive;
            if (inVr ? vrDefaultApplied : desktopDefaultApplied) return;
            if (inVr) vrDefaultApplied = true;
            else desktopDefaultApplied = true;
            if (Presets.LoadDefault(inVr ? PresetPlatform.Vr : PresetPlatform.Desktop)) orchestrator.ReapplyFromConfig();
            else if (inVr) CameraManager.mode = CameraMode.Camera;
            else if (CameraManager.mode == CameraMode.Camera) CameraManager.mode = CameraMode.Spectator;
            SettingsHistory.Clear();
        }

        private void ClosePanelsOnEnteringVr()
        {
            bool inVr = VrCameraRig.HeadsetActive;
            if (inVr && !wasInVr) Visible = false;
            wasInVr = inVr;
        }

        private void SyncTimelineToggle()
        {
            bool replaying = ReplaySession.IsReplaying;
            if (replaying && !wasReplaying) TimelineVisible = true;
            wasReplaying = replaying;
            if (replaying && CasterConfig.KeyPressed(CasterConfig.ReplayTimelineKey)) TimelineVisible = !TimelineVisible;
        }

        private static float Fade(float progress) => Mathf.SmoothStep(0f, 1f, progress);

        internal void OnGUI()
        {
            if (LoadingScreen.Showing) return;
            if (panels != null) DrawLayers(panels);
            DrawPrompts();
            Toast.Feed.Draw();
            panels?.DrawHoverHelp();
        }

        private void DrawPrompts()
        {
            hints?.Draw();
            tour?.Draw();
            whatsNew?.Draw();
            updatePrompt?.Draw();
        }

        private void DrawLayers(PanelOrchestrator orchestrator)
        {
            if (CasterConfig.PhotoThirdsGrid.Value) ThirdsGrid.Draw();
            ReplayPlayer? replay = ReplaySession.Player;
            bool showTimeline = replay != null && timelineProgress > 0f;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            try
            {
                if (showTimeline)
                {
                    UiScale.Begin();
                    BeginLayer(previousColor, previousEnabled, timelineProgress, TimelineVisible);
                    (timeline ??= new ReplayTimeline()).Draw(replay!);
                    GUI.matrix = previousMatrix;
                }
                BeginLayer(previousColor, previousEnabled, 1f, panelsShown);
                orchestrator.Draw();
                if (panelsShown) DesktopThemeEditor.Draw();
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                GUI.enabled = previousEnabled;
            }
        }

        private static void BeginLayer(Color baseColor, bool baseEnabled, float progress, bool interactive)
        {
            GUI.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * Fade(progress));
            GUI.enabled = baseEnabled && interactive;
        }

        protected override void OnDestroy()
        {
            inGamePanel?.Dispose();
            inGamePanel = null;
            panels?.Dispose();
            panels = null;
            timeline?.Dispose();
            timeline = null;
            updatePrompt?.Dispose();
            updatePrompt = null;
            whatsNew?.Dispose();
            whatsNew = null;
            tour?.Dispose();
            tour = null;
            hints?.Dispose();
            hints = null;
            Toast.Feed.Dispose();
            DesktopThemeEditor.Close();
            DesktopHost.Instance.Dispose();
            base.OnDestroy();
        }
    }
}
