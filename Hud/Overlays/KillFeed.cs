// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Hud.Layout;
using Zetori.Hud.Styles;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Photon.Pun;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class KillFeed : HudOverlay
    {
        internal static new bool enabled { get => CasterConfig.KillFeedEnabled.Value; set => CasterConfig.KillFeedEnabled.Value = value; }

        private const int MaxEntries = 5;
        private const float Lifetime = 6f;
        private const float FadeIn = 0.18f;
        private const float FadeOut = 0.6f;
        private const float RowSpacing = 6f;
        private const float Inset = 12f;
        private const int TagFrameSearch = 4;

        private static readonly Vector2 TopRight = new Vector2(1f, 1f);

        private readonly struct Entry
        {
            internal readonly string Name;
            internal readonly RigSkin? Skin;
            internal readonly float Born;

            internal Entry(string name, RigSkin? skin, float born)
            {
                Name = name;
                Skin = skin;
                Born = born;
            }
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Pill> rows = new List<Pill>();
        private readonly Dictionary<VRRig, bool> taggedState = new Dictionary<VRRig, bool>();

        private RectTransform? feed;
        private HudStyle rowStyle;
        private HudFlow rowFlow;
        private bool showingReplay;

        protected override bool Active => enabled && (PhotonNetwork.InRoom || ReplaySession.IsReplaying);

        protected override bool ShownWhileEditing => enabled;

        protected override void Arrange() =>
            Place(feed!, HudLayout.PositionOf(HudSlot.KillFeed), Inset, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY);

        protected override int SortingOrder => 5001;

        protected override ConfigEntry<HudStyle> Style => CasterConfig.KillFeedStyle;

        protected override ConfigEntry<int> Font => CasterConfig.KillFeedFont;

        protected override HudFlow Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.KillFeed));

        protected override bool Build(RectTransform canvas, HudStyle style, HudFlow flow)
        {
            rows.Clear();
            rowStyle = style;
            rowFlow = flow;
            feed = HudBuild.Child(canvas, "Feed");
            feed.anchorMin = TopRight;
            feed.anchorMax = TopRight;
            feed.pivot = TopRight;
            feed.sizeDelta = Vector2.zero;
            Placement = new HudPlacement("Kill Feed", feed, CasterConfig.KillFeedScale, CasterConfig.KillFeedOffsetX, CasterConfig.KillFeedOffsetY, EmptySize);
            return true;
        }

        protected override void Idle()
        {
            taggedState.Clear();
            entries.Clear();
            foreach (Pill row in rows) row.SetActive(false);
        }

        protected override void Refresh()
        {
            if (ReplaySession.Player is ReplayPlayer replay) ShowReplay(replay);
            else ShowLive();
            DrawEntries();
        }

        private void ShowLive()
        {
            if (showingReplay)
            {
                showingReplay = false;
                entries.Clear();
            }
            try { Detect(); }
            catch (Exception e) { Log.ExceptionOnce("killfeed-detect", e, "Reading tag changes failed"); }
            PruneExpired();
        }

        private void ShowReplay(ReplayPlayer replay)
        {
            showingReplay = true;
            taggedState.Clear();
            entries.Clear();
            ReplayRecording recording = replay.Recording;
            float now = Time.unscaledTime;
            for (int i = recording.Events.Count - 1; i >= 0 && entries.Count < MaxEntries; i--)
            {
                ReplayEvent replayEvent = recording.Events[i];
                if (replayEvent.Time > replay.Cursor) continue;
                float age = replay.Cursor - replayEvent.Time;
                if (age >= Lifetime) break;
                if (replayEvent.Kind != ReplayEventKind.Tagged) continue;
                ReplayActor? actor = recording.Actor(replayEvent.ActorId);
                entries.Add(new Entry(actor?.Name ?? "Player", actor != null ? TaggedSkin(actor, replayEvent.Time) : null, now - age));
            }
        }

        private static RigSkin? TaggedSkin(ReplayActor actor, float time)
        {
            if (!actor.TryFindSpan(time, ReplayRecording.SampleInterval, out int index, out _)) return null;
            int last = Mathf.Min(actor.Frames.Count - 1, index + TagFrameSearch);
            for (int i = index; i <= last; i++)
            {
                ActorFrame frame = actor.Frames[i];
                if (frame.Tag != ReplayTagState.None) return RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, frame.Material, actor.Color);
            }
            return null;
        }

        private void Detect()
        {
            VRRig[] rigs = NetworkedPlayerManager.activeRigs ?? Array.Empty<VRRig>();
            foreach (VRRig rig in rigs)
            {
                if (rig == null || rig.isOfflineVRRig) continue;
                bool tagged = RigTagState.IsTagged(rig);
                if (taggedState.TryGetValue(rig, out bool was))
                {
                    if (tagged && !was) Push(rig.Creator?.NickName ?? "Player", RigSkin.Of(rig));
                }
                taggedState[rig] = tagged;
            }
            Forget(rigs);
        }

        private void Forget(VRRig[] rigs)
        {
            List<VRRig>? stale = null;
            foreach (VRRig rig in taggedState.Keys)
                if (rig == null || Array.IndexOf(rigs, rig) < 0)
                    (stale ??= new List<VRRig>()).Add(rig!);
            if (stale == null) return;
            foreach (VRRig rig in stale) taggedState.Remove(rig);
        }

        private void Push(string name, RigSkin skin)
        {
            entries.Insert(0, new Entry(name, skin, Time.unscaledTime));
            if (entries.Count > MaxEntries) entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);
        }

        private void PruneExpired()
        {
            float now = Time.unscaledTime;
            for (int i = entries.Count - 1; i >= 0; i--)
                if (now - entries[i].Born >= Lifetime) entries.RemoveAt(i);
        }

        private void DrawEntries()
        {
            HudPosition position = HudLayout.PositionOf(HudSlot.KillFeed);
            ApplyFontIfChanged();
            Vector2 corner = AnchorOf(position);
            float direction = HudPositions.IsTop(position) ? -1f : 1f;

            float now = Time.unscaledTime;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                Pill row = GetRow(i);
                Align(row.Root, corner);
                SetAnchoredPosition(row.Root, new Vector2(0f, direction * i * (row.Height + RowSpacing)));
                row.Show(entry.Name);
                row.Paint(entry.Skin);

                float age = now - entry.Born;
                float fadeIn = Mathf.Clamp01(age / FadeIn);
                float fadeOut = Mathf.Clamp01((Lifetime - age) / FadeOut);
                float alpha = Mathf.Min(fadeIn, fadeOut);
                if (row.Group.alpha != alpha) row.Group.alpha = alpha;
            }
            for (int i = entries.Count; i < rows.Count; i++) rows[i].SetActive(false);
        }

        private static void Align(RectTransform row, Vector2 corner)
        {
            if (row.pivot == corner) return;
            row.anchorMin = corner;
            row.anchorMax = corner;
            row.pivot = corner;
        }

        private Pill GetRow(int index)
        {
            while (rows.Count <= index)
            {
                Pill pill = Pill.Create(rowStyle, PillKind.KillFeed, feed!, rowFlow);
                pill.Root.name = $"Entry{rows.Count}";
                rows.Add(pill);
                InvalidateFont();
            }
            Pill row = rows[index];
            row.SetActive(true);
            return row;
        }
    }
}
