// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Sky;
using Zetori.UI.InGame.Companions.Scenes;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class SkyView : ICompanionView, IDisposable
    {
        private const float SceneHeight = 0.109f;
        private const int DescriptionLines = 4;
        private const float PanSpeed = 0.012f;
        private const float PictureWidth = 0.42f;
        private const float PictureFoot = 0.42f;
        private const float PictureHeight = 0.5f;
        private const string LiveTitle = "Day & Night";
        private const string GameTitle = "Game Sky";
        private const string LiveTip = "The sky at the hour shown now. Point at a sky to look around in it.";
        private const string GameTip = "Gorilla Tag's own sky, sketched at the game's hour. Point at a sky to look around in it.";

        private readonly SceneWindow window = new SceneWindow(SceneHeight);
        private readonly ZfxLook plain = new ZfxLook();
        private LookScene? scene;
        private SkyEntry? entry;

        private static SkySettings Settings => CasterConfig.Sky;

        public float Height => 0.231f;

        internal void Use(SkyEntry? pointed) => entry = pointed ?? (Settings.Mode.Value == SkyMode.Chosen ? SkyLibrary.Find(Settings.Name.Value) : null);

        public void Draw(InGameSurface surface)
        {
            bool live = Settings.Mode.Value == SkyMode.DayAndNight;
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(entry?.Name ?? (live ? LiveTitle : GameTitle), Color.white);
            surface.EnterRegion(InGameRegion.Body);
            window.Reserve(surface);
            surface.Caption(entry?.Description ?? (live ? LiveTip : GameTip), DescriptionLines);
        }

        public void Present(InGameModel model, float deltaTime)
        {
            SceneCanvas canvas = window.Canvas(model);
            Texture2D? picture = entry != null ? SkyThumbnails.Of(entry) : null;
            if (window.Due(deltaTime, out _))
            {
                scene ??= new LookScene(canvas);
                canvas.Begin();
                scene.Draw(plain, entry != null ? SkyScene.At(HourOf(entry.Moment), 1f) : LookView.CurrentSky(), picture == null, Time.unscaledTime);
                canvas.End();
            }
            window.Settle();
            if (picture == null) canvas.HideBackdrop();
            else window.ShowBackdrop(picture, new Rect(Mathf.PingPong(Time.unscaledTime * PanSpeed, 1f - PictureWidth), PictureFoot, PictureWidth, PictureHeight));
        }

        public void Conceal()
        {
            entry = null;
            window.Conceal();
        }

        private static float HourOf(SkyMoment moment) => moment switch
        {
            SkyMoment.Morning => 7.4f,
            SkyMoment.Day => 12.5f,
            SkyMoment.Evening => 17.3f,
            _ => 22f
        };

        public void Dispose() => window.Dispose();
    }
}
