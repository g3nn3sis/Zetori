// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Previews;
using Zetori.Sky;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class SkyView : ICompanionView
    {
        private const int DescriptionLines = 3;
        private const string LiveTitle = "Day & Night";
        private const string GameTitle = "Game Sky";
        private const string NowTip = "On right now. Point at a sky or a time of day to see it over Forest.";

        private ForestPhoto? photo;
        private string title = string.Empty;
        private string description = string.Empty;

        public float Height => 0.216f;

        internal void Use(object? pointed)
        {
            switch (pointed)
            {
                case SkyEntry entry:
                    Show(ForestPhotos.Of(entry), entry.Name, entry.Description);
                    break;
                case SkyMoment moment:
                    Show(ForestPhotos.Of(moment), moment.ToString(), $"Forest in the {moment.ToString().ToLowerInvariant()}.");
                    break;
                default:
                    Show(ForestPhotos.CurrentSky, NowTitle(), NowTip);
                    break;
            }
        }

        private void Show(ForestPhoto? shown, string name, string words)
        {
            photo = shown;
            title = name;
            description = words;
        }

        private static string NowTitle() => CasterConfig.Sky.Mode.Value switch
        {
            SkyMode.Chosen => CasterConfig.Sky.Name.Value,
            SkyMode.DayAndNight => LiveTitle,
            _ => GameTitle
        };

        public void Draw(InGameSurface surface)
        {
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            surface.Photo(photo?.Whole, ForestPhoto.Aspect);
            surface.Caption(description, DescriptionLines);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal() => photo = null;
    }
}
