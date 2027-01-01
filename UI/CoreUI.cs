// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.GameCamera.Vr.Preview;
using Zetori.Hud;
using Zetori.Hud.Editing;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Replay.Timeline;
using Zetori.Shared;
using Zetori.UI.Discovery;
using Zetori.UI.InGame;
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
        private const int WarmDraws = 2;

        private readonly IdleHiding idle = new IdleHiding();
        private DesktopApp? app;
        private InGamePanel? inGamePanel;
        private ReplayTimeline? timeline;
        private float timelineProgress;
        private bool appReleased;
        private int warmDraws;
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

        internal static bool AppShown { get; private set; } = true;

        private static bool CtrlHeld => Keyboard.current is Keyboard keyboard && keyboard.ctrlKey.isPressed;

        private bool UpdatePromptHoldsApp => !appReleased && updatePrompt != null && updatePrompt.Expanded && !VrCameraRig.HeadsetActive;

        internal void Update()
        {
            if (LoadingScreen.Showing) return;
            DesktopHost.Instance.SyncTheme();
            Toast.Feed.Tick(Time.unscaledDeltaTime);
            TickUpdatePrompt();
            if (UpdatePromptHoldsApp) return;
            app ??= new DesktopApp();
            if (!appReleased) app.Veil(false);
            appReleased = true;
            KeyBinds.Tick();
            ApplyDefaultPreset(app);
            TickTour(app);
            TickWhatsNew();
            CloseAppOnEnteringVr();
            if (CasterConfig.KeyPressed(CasterConfig.MenuKey))
            {
                if (HudEditor.Editing) HudEditor.End();
                else
                {
                    Visible = !Visible || idle.Hidden;
                    idle.Wake();
                    InteractionSounds.Play(Visible ? InteractionCue.Open : InteractionCue.Close);
                }
            }
            if (CasterConfig.KeyPressed(CasterConfig.EditHudKey)) HudEditor.Toggle();
            if (CasterConfig.KeyPressed(CasterConfig.HideBroadcastHudKey)) BroadcastHud.Toggle();
            if (CasterConfig.KeyPressed(CasterConfig.SearchKey)) app.OpenSearch();
            if (CasterConfig.KeyPressed(CasterConfig.UndoKey) && CtrlHeld)
            {
                if (Keyboard.current.shiftKey.isPressed) SettingsHistory.Redo();
                else SettingsHistory.Undo();
            }
            if (PresetKeys.Pressed() is string preset && Presets.Load(preset)) app.ReapplyFromConfig();
            SyncTimelineToggle();
            timeline?.Tick(Time.unscaledDeltaTime);
            idle.Tick(hints != null && hints.KeepsAppAwake);
            AppShown = Visible && !idle.Hidden;
            (hints ??= new FeatureHints(app)).Tick(Time.unscaledDeltaTime, AppShown, tour != null || whatsNew != null || updatePrompt != null, inGamePanel);
            app.Reveal(AppShown);
            timelineProgress = Mathf.MoveTowards(timelineProgress, TimelineVisible ? 1f : 0f, Time.unscaledDeltaTime / FadeDuration);
            if (AppShown) app.Tick(timelineProgress > 0f);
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

        private void TickTour(DesktopApp orchestrator)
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
                PrepareApp();
                return;
            }
            if (app == null || !appReleased) return;
            if (VrCameraRig.HeadsetActive || VrPreview.MouseDriven) inGamePanel ??= new InGamePanel(app);
            try { inGamePanel?.Tick(); }
            catch (Exception e) { Log.ExceptionOnce("in-game-panel", e, "Updating the in-game panel failed"); }
        }

        private void PrepareInGamePanel()
        {
            HeadsetPreparation preparation = HeadsetPreparation.Current;
            if (!preparation.Wants(VrCameraRig.HeadsetActive) || preparation.PanelReady) return;
            try
            {
                Stopwatch watch = StartupTiming.Begin();
                if (app == null) app = new DesktopApp();
                else if (inGamePanel == null) inGamePanel = new InGamePanel(app);
                else if (inGamePanel.Prepare()) preparation.MarkPanelReady();
                StartupTiming.Report("preparing the in-game panel", watch);
            }
            catch (Exception e)
            {
                preparation.Fail();
                Log.ExceptionOnce("in-game-panel-prepare", e, "Preparing the in-game panel failed");
            }
        }

        private void PrepareApp()
        {
            if (VrCameraRig.HeadsetActive || warmDraws >= WarmDraws) return;
            try
            {
                if (app == null)
                {
                    Stopwatch watch = StartupTiming.Begin();
                    app = new DesktopApp();
                    app.Veil(true);
                    ApplyDefaultPreset(app);
                    StartupTiming.Report("creating the app", watch);
                }
                DesktopHost.Instance.SyncTheme();
                app.Reveal(true);
                app.Tick(false);
            }
            catch (Exception e)
            {
                warmDraws = WarmDraws;
                Log.ExceptionOnce("app-prepare", e, "Preparing the app failed");
            }
        }

        private void WarmApp()
        {
            if (app == null || VrCameraRig.HeadsetActive || warmDraws >= WarmDraws) return;
            app.Draw();
            if (Event.current.type == EventType.Repaint) warmDraws++;
        }

        private void ApplyDefaultPreset(DesktopApp orchestrator)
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

        private void CloseAppOnEnteringVr()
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
            if (LoadingScreen.Showing)
            {
                WarmApp();
                return;
            }
            if (app != null && appReleased) DrawLayers(app);
            DrawPrompts();
            Toast.Feed.Draw();
            if (appReleased) app?.DrawHoverHelp();
        }

        private void DrawPrompts()
        {
            hints?.Draw();
            tour?.Draw();
            whatsNew?.Draw();
            updatePrompt?.Draw();
        }

        private void DrawLayers(DesktopApp orchestrator)
        {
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
                else timeline?.ReleaseEditor();
                BeginLayer(previousColor, previousEnabled, 1f, AppShown);
                orchestrator.Draw();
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
            app?.Dispose();
            app = null;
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
            DesktopHost.Instance.Dispose();
            base.OnDestroy();
        }
    }
}
