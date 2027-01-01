// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.GameCamera.Feed;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Player.Wardrobe;
using Zetori.Previews.Effects;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared.Dynamics;
using Zetori.Shared.Vr;
using Zetori.UI.InGame.Companions.Figures;
using Zetori.UI.InGame.Companions.Views;
using Zetori.UI.InGame.Pages;
using Zetori.UI.Sections;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.UI.InGame.Companions
{
    internal sealed class InGameCompanions : IDisposable
    {
        private const int WarmStepsPerFrame = 4;
        private const float SmallFigure = 0.15f;
        private const float LargeFigure = 0.27f;
        private const float CrossingStiffness = 60f;
        private const float CrossingDamping = 12f;
        private const float CrossingArc = 0.07f;
        private const float GreetingOpenness = 0.9f;

        private readonly InGamePages pages;
        private readonly CompanionWing left;
        private readonly CompanionWing right;
        private readonly CompanionFigure self;
        private readonly CompanionFigure guest;
        private readonly YouView you = new YouView();
        private readonly RoomView room;
        private readonly PlayerView player = new PlayerView();
        private readonly WardrobeView wardrobe;
        private readonly LookView look = new LookView();
        private readonly SkyView sky = new SkyView();
        private readonly EffectStage stage;
        private readonly EffectView effects;
        private readonly CameraFeed feed = new CameraFeed();
        private readonly TeamLineup lineup;
        private readonly CameraView camera;
        private readonly ReplayView replay;
        private readonly MatchView match;
        private readonly SoundView sound = new SoundView();
        private Spring crossing;
        private bool greeted;
        private int outfit;

        internal InGameCompanions(InGameModel panel, InGamePages pages, WardrobeSection wardrobeSection, Action<Action, bool> pressButton)
        {
            this.pages = pages;
            left = new CompanionWing(panel.Root, true, pressButton);
            right = new CompanionWing(panel.Root, false, pressButton);
            self = new CompanionFigure(panel.Root, "your figure");
            guest = new CompanionFigure(panel.Root, "player figure");
            room = new RoomView(pages.OpenPlayer, pages.OpenRecordedPlayer);
            wardrobe = new WardrobeView(wardrobeSection);
            stage = new EffectStage(panel.Root);
            effects = new EffectView(stage);
            lineup = new TeamLineup(panel.Root);
            camera = new CameraView(feed);
            replay = new ReplayView(feed);
            match = new MatchView(lineup);
        }

        internal bool Warming => left.Warming || right.Warming;

        internal string Hint => left.Hint.Length > 0 ? left.Hint : right.Hint;

        internal void WarmStep()
        {
            for (int i = 0; i < WarmStepsPerFrame && Warming; i++)
            {
                if (left.Warming) left.WarmStep();
                else right.WarmStep();
            }
        }

        internal void Tick(GorillaTagger tagger, HandGrip grip, InGameModel panel, bool open, bool interactive, object? spotlight, float movedAway, Color32 accent, float now, float deltaTime)
        {
            you.Tick(now);
            left.Show(CasterConfig.InGamePreviewPanel.Value ? ViewFor(pages.Topic, spotlight) : null);
            right.Show(you);
            left.Move(open && CasterConfig.InGamePreviewPanel.Value, panel.Expansion, movedAway, deltaTime);
            right.Move(open && CasterConfig.InGameYouPanel.Value && !ReplaySession.IsReplaying, panel.Expansion, movedAway, deltaTime);
            left.Update(tagger, grip, interactive, open, panel.RimMaterial, accent, now, deltaTime);
            right.Update(tagger, grip, interactive, open, panel.RimMaterial, accent, now, deltaTime);
            ShowSelf(deltaTime);
            ShowGuest(deltaTime);
            ShowEffect(deltaTime);
            ShowTeams(deltaTime);
            feed.Tick();
            if (!interactive) return;
            self.Touch(tagger, grip, deltaTime);
            guest.Touch(tagger, grip, deltaTime);
        }

        internal void Hide()
        {
            you.Flush();
            left.Hide();
            right.Hide();
            self.Hide();
            guest.Hide();
            stage.Hide();
            lineup.Hide();
            feed.Tick();
            greeted = false;
        }

        internal void SetHiddenFromView(bool hidden)
        {
            left.Model.SetHiddenFromView(hidden);
            right.Model.SetHiddenFromView(hidden);
            self.SetHiddenFromView(hidden);
            guest.SetHiddenFromView(hidden);
            stage.SetHiddenFromView(hidden);
            lineup.SetHiddenFromView(hidden);
        }

        internal void SetFeedHidden(bool hidden) => left.SetPictureHidden(feed.Picture, hidden);

        private ICompanionView ViewFor(CompanionTopic topic, object? spotlight)
        {
            switch (topic)
            {
                case CompanionTopic.Players:
                    return player.Use(spotlight ?? pages.OpenedPlayer) ? player : room;
                case CompanionTopic.Wardrobe:
                    return wardrobe;
                case CompanionTopic.Look:
                    look.Use(spotlight as ZfxPreset);
                    return look;
                case CompanionTopic.Sky:
                    sky.Use(spotlight);
                    return sky;
                case CompanionTopic.Effects:
                    effects.Use(spotlight as EffectGroupSettings);
                    return effects;
                case CompanionTopic.Camera:
                    return camera;
                case CompanionTopic.Replay:
                    replay.Use(spotlight as string);
                    return replay;
                case CompanionTopic.Match:
                    return match;
                case CompanionTopic.Sound:
                    return sound;
                default:
                    return room;
            }
        }

        private void ShowSelf(float deltaTime)
        {
            VRRig? rig = NetworkedPlayerManager.LocalRig;
            bool large = pages.Topic == CompanionTopic.Wardrobe && left.Shown;
            if (rig == null || ReplaySession.IsReplaying || !(large || right.Shown))
            {
                self.Hide();
                return;
            }
            if (!left.Shown || !right.Shown) crossing.Snap(large ? 1f : 0f);
            else crossing.Step(large ? 1f : 0f, deltaTime, CrossingStiffness, CrossingDamping);
            float across = Easing.Clamp01(crossing.Value);
            FigureMount mount = FigureMount.Between(MountOn(right, SmallFigure), MountOn(left, LargeFigure), crossing.Value);
            mount = new FigureMount(mount.Position + Vector3.back * (CrossingArc * 4f * across * (1f - across)), mount.Rotation, mount.Height);
            float openness = Mathf.Lerp(right.Openness, left.Openness, across);
            GreetOrTwirl(rig, openness);
            self.Show(rig.transform, rig.scaleFactor, RigRenderers.HeadCosmetics(rig), mount, openness, deltaTime);
        }

        private void GreetOrTwirl(VRRig rig, float openness)
        {
            if (!greeted && openness > GreetingOpenness)
            {
                greeted = true;
                outfit = WardrobeOutfits.Number;
                self.Greet(rig);
            }
            if (!greeted || outfit == WardrobeOutfits.Number) return;
            outfit = WardrobeOutfits.Number;
            self.Twirl();
        }

        private void ShowGuest(float deltaTime)
        {
            if (pages.Topic != CompanionTopic.Players || !left.Shown)
            {
                guest.Hide();
                return;
            }
            FigureMount mount = MountOn(left, LargeFigure);
            if (player.Rig is { } rig) guest.Show(rig.transform, rig.scaleFactor, RigRenderers.HeadCosmetics(rig), mount, left.Openness, deltaTime);
            else if (player.Puppet is ReplayPuppet puppet) guest.Show(puppet.Body, puppet.Body.localScale.x, null, mount, left.Openness, deltaTime);
            else guest.Hide();
        }

        private void ShowEffect(float deltaTime)
        {
            if (pages.Topic != CompanionTopic.Effects || !left.Shown || effects.Group is not { } group)
            {
                stage.Hide();
                return;
            }
            Pose top = left.TopInPanel(out float scale);
            stage.Show(group, effects.Tuning, top, scale * left.Openness, deltaTime);
        }

        private void ShowTeams(float deltaTime)
        {
            if (pages.Topic != CompanionTopic.Match || !left.Shown || ReplaySession.IsReplaying)
            {
                lineup.Hide();
                return;
            }
            Pose top = left.TopInPanel(out float scale);
            lineup.Show(top, scale, left.Openness, deltaTime);
        }

        private static FigureMount MountOn(CompanionWing wing, float height)
        {
            Pose top = wing.TopInPanel(out float scale);
            return new FigureMount(top.position, top.rotation, height * scale);
        }

        public void Dispose()
        {
            self.Dispose();
            guest.Dispose();
            stage.Dispose();
            lineup.Dispose();
            feed.Dispose();
            left.Dispose();
            right.Dispose();
        }
    }
}
