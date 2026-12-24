// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.InGame.Companions.Scenes;
using Zetori.Zfx.Effects;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class EffectView : ICompanionView, IDisposable
    {
        private const float SceneHeight = 0.131f;
        private const int DescriptionLines = 3;
        private const float NoteInterval = 0.15f;
        private const int NoteLines = 2;
        private const string PlainNote = "As the game has it. Open this group and change it to compare.";
        private const string HiddenNote = "Hidden. Turn it on to see it again.";
        private const string OffNote = "ZFX Effects is off, so the game's own effects show.";

        private readonly SceneWindow window = new SceneWindow(SceneHeight);
        private EffectScene? scene;
        private string note = string.Empty;
        private float nextNote;
        private EffectGroupSettings? group;

        public float Height => 0.274f;

        internal void Use(EffectGroupSettings? pointed) => group = pointed ?? group ?? CasterConfig.Effects.Groups[0];

        public void Draw(InGameSurface surface)
        {
            if (group == null) return;
            if (Time.unscaledTime >= nextNote)
            {
                nextNote = Time.unscaledTime + NoteInterval;
                note = NoteOf(group.Read());
            }
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(group.Info.Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            window.Reserve(surface);
            surface.Caption(group.Info.Description, DescriptionLines);
            surface.Caption(note, NoteLines);
        }

        public void Present(InGameModel model, float deltaTime)
        {
            if (group == null) return;
            SceneCanvas canvas = window.Canvas(model);
            if (window.Due(deltaTime, out float elapsed))
            {
                scene ??= new EffectScene(canvas);
                canvas.Begin();
                scene.Draw(group.Info.Group, CasterConfig.Effects.Enabled.Value ? group.Read() : EffectTuning.Plain, elapsed);
                canvas.End();
            }
            window.Settle();
        }

        public void Conceal() => window.Conceal();

        private static string NoteOf(EffectTuning tuning)
        {
            if (!CasterConfig.Effects.Enabled.Value) return OffNote;
            if (!tuning.Shown) return HiddenNote;
            return tuning.IsPlain ? PlainNote : $"Amount {tuning.Amount:0.0}x   Size {tuning.Size:0.0}x   Speed {tuning.Speed:0.0}x   Brightness {tuning.Brightness:0.0}x";
        }

        public void Dispose() => window.Dispose();
    }
}
