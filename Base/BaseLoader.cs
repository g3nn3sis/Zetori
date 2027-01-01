// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Diagnostics;
using BepInEx;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Player.Movement;
using Zetori.Shared;
using Zetori.UI;
using Zetori.UI.Desktop.Workspace.Drawing;
using Zetori.UI.Icons;
using Zetori.UI.Loading;
using Zetori.Updates;

namespace Zetori.Base
{
    [BepInPlugin(PluginInfo.GUID, PluginInfo.Name, PluginInfo.Version)]
    [BepInProcess(PluginInfo.GameProcess)]
    internal sealed class BaseLoader : BaseUnityPlugin
    {
        private bool stopped;
        private bool settingsReady;

        void Awake()
        {
            Log.Init(Logger);
            Initialize();
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void Initialize()
        {
            bool returningUser = Directory.Exists(DataFolders.Root) || File.Exists(Config.ConfigFilePath);
            Stopwatch watch = StartupTiming.Begin();
            CasterConfig.Bind(ConfigStorage.Open(Config.ConfigFilePath, MetadataHelper.GetMetadata(this)));
            settingsReady = true;
            StartupTiming.Report("reading the settings", watch);
            LaunchHistory.Record(returningUser);
            Log.Info($"{PluginInfo.Name} v{PluginInfo.Version} loaded.");
            InfectionWarning.Begin();
            StaleVersions.Remove();
            SessionFiles.Clear();
            LegacyExtracts.Remove();
            UpdateCheck.Begin();
            WhatsNew.Begin();
        }

        void Start()
        {
            if (stopped) return;
            IconLibrary.Preload(SkinMath.Px(WindowSkin.IconSize, UiScale.Factor));
            ComponentHost.Prepare();
            Stopwatch watch = StartupTiming.Begin();
            try { HarmonyPatches.ApplyHarmonyPatches(); }
            catch (Exception e) { Log.Exception(e, "Applying Harmony patches failed"); }
            StartupTiming.Report("attaching to the game", watch);
        }

        void Update()
        {
            FrameHitchLog.Tick(Time.unscaledDeltaTime, LoadingScreen.Showing ? "loading screen" : "in game");
            LaunchSpawn.Capture();
            LoadingScreen.Tick(Time.unscaledDeltaTime);
            if (!LoadingScreen.Showing) InfectionWarning.ShowWhenReady();
        }

        void LateUpdate() => LoadingScreen.Follow(Time.unscaledDeltaTime);

        void OnGUI() => LoadingScreen.Draw();

        void OnDestroy() => Shutdown();

        void OnApplicationQuit()
        {
            Shutdown();
            SessionFiles.Clear();
        }

        private void Shutdown()
        {
            if (stopped) return;
            stopped = true;
            LoadingScreen.Close();
            if (settingsReady) CasterConfig.SaveOnExit();
            ComponentHost.Stop();
            try { HarmonyPatches.RemoveHarmonyPatches(); }
            catch (Exception e) { Log.Exception(e, "Removing Harmony patches failed"); }
        }
    }
}
