// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayerStage : IDisposable
    {
        private const int FramesUnseen = 3;
        private readonly InGameMirror mirror = new InGameMirror();
        private readonly MirrorTurn turn = new MirrorTurn();
        private Texture? picture;
        private AppPlayer? shown;
        private int drawnAt = -FramesUnseen;

        internal void Draw(AppCanvas canvas, AppPlayer player)
        {
            if (shown != null && !player.Is(shown) && !canvas.Theme.ReducedMotion) turn.Twirl();
            shown = player;
            drawnAt = Time.frameCount;
            MirrorTouch touch = canvas.Window.Mirror(picture, canvas.Width / InGameMirror.AspectRatio, string.Empty, string.Empty);
            if (touch.Held) turn.Drag(touch.Moved, Time.unscaledDeltaTime);
            if (touch.Faced) turn.Face();
        }

        internal void Tick()
        {
            if (shown == null || Time.frameCount - drawnAt >= FramesUnseen)
            {
                Rest();
                return;
            }
            turn.Step(Time.unscaledDeltaTime);
            try
            {
                if (shown.Rig != null) picture = mirror.Follow(shown.Rig, turn.Orbit, true);
                else if (shown.Puppet is { Visible: true } puppet) picture = mirror.Follow(puppet.Body, puppet.Body.localScale.x, turn.Orbit, cutOut: true);
                else Rest();
            }
            catch (Exception e)
            {
                Rest();
                Log.ExceptionOnce("app-player-stage", e, "Showing the chosen player failed");
            }
        }

        internal void Rest() => mirror.Conceal();

        public void Dispose() => mirror.Dispose();
    }
}
