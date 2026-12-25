// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Player.Rig;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class TeamLineup : IDisposable
    {
        private const int MostPlayers = 10;
        private const float FigureHeight = 0.078f;
        private const float MoveSmoothTime = 0.22f;

        private sealed class Member
        {
            internal readonly CompanionFigure Figure;
            internal VRRig? Rig;
            internal Vector3 Place;
            internal Vector3 Wanted;
            internal Vector3 Speed;
            internal bool Kept;

            internal Member(CompanionFigure figure) => Figure = figure;
        }

        private readonly Transform panelRoot;
        private readonly List<Member> members = new List<Member>();
        private bool hiddenFromView;

        internal TeamLineup(Transform panelRoot) => this.panelRoot = panelRoot;

        internal void Arrange(IReadOnlyList<VRRig> first, IReadOnlyList<VRRig> second)
        {
            foreach (Member member in members) member.Kept = false;
            bool split = first.Count > 0 && second.Count > 0;
            Seat(first, split ? LineupSlots.Left : LineupSlots.Whole);
            Seat(second, split ? LineupSlots.Right : LineupSlots.Whole);
            foreach (Member member in members)
                if (!member.Kept) Dismiss(member);
        }

        private void Seat(IReadOnlyList<VRRig> players, LineupSlots slots)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (MemberFor(players[i], out bool arrived) is not { } member) return;
                (float across, float up, float back) = slots.Of(i, players.Count);
                member.Kept = true;
                member.Wanted = new Vector3(across, up, back);
                if (arrived) member.Place = member.Wanted;
            }
        }

        private Member? MemberFor(VRRig rig, out bool arrived)
        {
            arrived = false;
            foreach (Member member in members)
                if (member.Rig == rig) return member;
            arrived = true;
            foreach (Member member in members)
            {
                if (member.Rig != null) continue;
                member.Rig = rig;
                return member;
            }
            if (members.Count == MostPlayers) return null;
            var added = new Member(new CompanionFigure(panelRoot, "team figure")) { Rig = rig };
            added.Figure.SetHiddenFromView(hiddenFromView);
            members.Add(added);
            return added;
        }

        internal void Show(Pose top, float scale, float openness, float deltaTime)
        {
            foreach (Member member in members)
            {
                if (member.Rig == null)
                {
                    Dismiss(member);
                    continue;
                }
                member.Place = Vector3.SmoothDamp(member.Place, member.Wanted, ref member.Speed, MoveSmoothTime, Mathf.Infinity, deltaTime);
                var mount = new FigureMount(top.position + top.rotation * (member.Place * scale), top.rotation, FigureHeight * scale);
                member.Figure.Show(member.Rig.transform, member.Rig.scaleFactor, RigRenderers.HeadCosmetics(member.Rig), mount, openness, deltaTime);
            }
        }

        private static void Dismiss(Member member)
        {
            member.Rig = null;
            member.Speed = Vector3.zero;
            member.Figure.Hide();
        }

        internal void Hide()
        {
            foreach (Member member in members) Dismiss(member);
        }

        internal void SetHiddenFromView(bool hidden)
        {
            hiddenFromView = hidden;
            foreach (Member member in members) member.Figure.SetHiddenFromView(hidden);
        }

        public void Dispose()
        {
            foreach (Member member in members) member.Figure.Dispose();
            members.Clear();
        }
    }
}
