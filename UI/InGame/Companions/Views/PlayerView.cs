// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay.Playback;
using Zetori.TagManager;
using Zetori.UI.InGame.Pages;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class PlayerView : ICompanionView
    {
        private const float DetailsInterval = 0.25f;

        private string title = string.Empty;
        private string details = string.Empty;
        private Color color = Color.white;
        private object? described;
        private float nextDetails;

        public float Height => 0.078f;

        internal VRRig? Rig { get; private set; }

        internal ReplayPuppet? Puppet { get; private set; }

        internal bool Use(object? subject)
        {
            Rig = subject as VRRig;
            Puppet = subject as ReplayPuppet;
            if (Rig != null && (Rig.Creator == null || !Rig.Creator.InRoom)) Rig = null;
            if (Puppet != null && !Puppet.Visible) Puppet = null;
            return Rig != null || Puppet != null;
        }

        public void Draw(InGameSurface surface)
        {
            object? subject = Rig != null ? Rig : Puppet;
            if (subject != described || Time.unscaledTime >= nextDetails)
            {
                described = subject;
                nextDetails = Time.unscaledTime + DetailsInterval;
                Describe();
            }
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(title, color);
            surface.EnterRegion(InGameRegion.Body);
            surface.Label(details);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
            described = null;
            Rig = null;
            Puppet = null;
        }

        private void Describe()
        {
            if (Rig != null)
            {
                title = DisplayFormat.NoParse(TagManagerControl.NameOf(Rig.Creator));
                color = InGameDetails.Legible(Rig.playerColor);
                details = Line(RigFrameRate.Read(Rig), RigPlatform.Resolve(Rig), RigTagState.IsTagged(Rig));
            }
            else if (Puppet != null)
            {
                title = DisplayFormat.NoParse(Puppet.Actor.Name);
                color = InGameDetails.Legible(Puppet.Actor.Color);
                details = Line(Puppet.Current.Fps, Puppet.Actor.Platform, Puppet.Current.Tag != Replay.ReplayTagState.None);
            }
        }

        private static string Line(int frameRate, int platform, bool tagged) =>
            $"{frameRate} FPS   {InGameDetails.PlatformText(platform)}{(tagged ? "   Tagged" : string.Empty)}";
    }
}
