// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaNetworking;
using Photon.Pun;
using Zetori.Base.Community;
using Zetori.Base.Config;
using Zetori.History.Social;
using Zetori.Player;
using Zetori.Player.Local;
using Zetori.Replay;
using Zetori.TagManager;
using Zetori.UI.InGame;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal static class CommunityPanel
    {
        private const string Applied = "Look applied.";

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VRRig, Action> rows = new();
        private static SharedLook? preview;
        private static string status = string.Empty;
        private static IPanelSurface? drawing;
        private static readonly string? BackupPath = LookBackup.PersonalPath();
        private static Task<(bool Saved, LookCode? Look)>? operation;
        private static bool confirming;
        private static string? invite;

        internal static void Draw(IPanelSurface panel)
        {
            drawing = panel;
            try { DrawContent(panel); }
            finally { drawing = null; }
        }

        private static void DrawContent(IPanelSurface panel)
        {
            if (operation != null)
            {
                if (!operation.IsCompleted || !CanChangeLayout(panel))
                {
                    panel.Label("Accessing OneDrive folder...");
                    return;
                }
                FinishOperation();
            }
            if (!ReplaySession.IsReplaying && panel.Fold("Room & invites")) panel.Indented(DrawPlayers);
            InspectorPanel.Draw(panel);
            panel.Button("Preview from Clipboard", Paste);
            panel.Hint("Copy a ZetoriLook1 code first. Previewing leaves your settings unchanged.");
            panel.Button("Copy My Look", Copy);
            panel.Hint("Copy only your accent, active gradient and four HUD styles. Paste the code into a message to share.");
            if (status.Length > 0) panel.Label(status);
            if (preview != null) DrawPreview(panel, preview);
            if (status == Applied && SettingsHistory.CanUndo)
            {
                panel.Button("Undo Last Change", Undo);
                panel.Hint("Undo the most recent settings change. Applying a look counts as one change.");
            }
            panel.Button("Browse GitHub Gists", Browse);
            panel.Hint("Search public Gists in your browser. Copy just the ZetoriLook1 line to preview it here.");
            panel.Button("Share on GitHub Gist", Share);
            panel.Hint("Copy your look and open GitHub in your browser. Paste into a new public gist with ZetoriLook1 in the description to share.");
            if (panel.Fold("Starter Looks")) panel.Indented(DrawStarters);
            if (BackupPath != null && panel.Fold("Personal OneDrive")) panel.Indented(DrawBackup);
            else confirming = false;
        }

        private static bool CanChangeLayout(IPanelSurface panel) => panel is InGameSurface || Event.current.type == EventType.Layout;

        private static void DrawPlayers()
        {
            IPanelSurface panel = drawing!;
            if (!PhotonNetwork.InRoom)
            {
                panel.Button("Paste Invite", PasteInvite);
                panel.Hint("Preview a copied room code before joining.");
                if (invite != null)
                {
                    panel.Button("Join " + StreamerMode.RoomCode(invite), JoinInvite);
                    panel.Hint("Join the room from the pasted invite.");
                }
                return;
            }
            invite = null;
            if (InviteCode != null)
            {
                panel.Button("Copy Invite", CopyInvite);
                panel.Hint("Copy the private room code to share with friends.");
            }
            bool found = false;
            foreach (VRRig rig in NetworkedPlayerManager.ActiveRigs)
            {
                if (!LiveRoom.IsRemote(rig)) continue;
                string id = rig.Creator.UserId;
                if (string.IsNullOrEmpty(id)) continue;
                found = true;
                panel.HorizontalArea(rows.GetValue(rig, CreateRow));
            }
            if (!found) panel.Label("Join a room with other players to pin or spectate them.");
            panel.Button("Clear Pins", SessionPins.Clear);
            panel.Hint("Forget all pinned players. Pins are also cleared when the game closes.");
        }

        private static string? InviteCode => !StreamerMode.HidesRoomCodes && LiveRoom.Current is { IsVisible: false, Name.Length: > 0 } room
            ? room.Name
            : null;

        private static void CopyInvite()
        {
            string? code = InviteCode;
            if (code == null) return;
            GUIUtility.systemCopyBuffer = RoomInvite.Create(code);
            status = "Private room invite copied.";
        }

        private static void PasteInvite()
        {
            invite = RoomInvite.Read(GUIUtility.systemCopyBuffer, LocalPlayerManager.MaxNameLength);
            status = invite == null ? "Copy a room code or invite first." : string.Empty;
        }

        private static void JoinInvite()
        {
            if (invite == null || PhotonNetwork.InRoom) return;
            LocalPlayerManager.AttemptRoomJoin(invite, JoinType.Solo);
            invite = null;
        }

        private static Action CreateRow(VRRig rig)
        {
            Action spectate = () => NetworkedPlayerManager.Spectate(rig);
            Action toggle = () => SessionPins.Toggle(rig.Creator?.UserId);
            return () =>
            {
                IPanelSurface panel = drawing!;
                panel.Button(TagManagerControl.NameOf(rig.Creator), spectate);
                panel.Hint("Spectate this player.");
                panel.Button(SessionPins.Contains(rig.Creator?.UserId) ? "Unpin" : "Pin", toggle);
                panel.Hint("Keep this player near the top of the VR player list for this game session.");
            };
        }

        private static void DrawBackup()
        {
            IPanelSurface panel = drawing!;
            if (confirming)
            {
                panel.Label("Replace your saved look?");
                panel.Button("Replace Backup", Replace);
                panel.Hint("Overwrite ZetoriLook.txt in your personal OneDrive with your current look.");
                panel.Button("Keep Backup", Keep);
                panel.Hint("Leave the existing file unchanged.");
                return;
            }
            panel.Button("Back Up My Look", Save);
            panel.Hint("Save only your colours and HUD styles to ZetoriLook.txt. OneDrive handles sync.");
            panel.Button("Preview Backup", Restore);
            panel.Hint("Read your personal OneDrive look. Apply it only after reviewing the preview.");
        }

        private static void Save() => WriteBackup(false);

        private static void Replace() => WriteBackup(true);

        private static void Keep() => confirming = false;

        private static void WriteBackup(bool overwrite)
        {
            confirming = false;
            string code = SharedLook.CurrentCode();
            operation = Task.Run(() => (LookBackup.Write(BackupPath!, code, overwrite), (LookCode?)null));
        }

        private static void Restore()
        {
            Cancel();
            operation = Task.Run(() => (false, (LookCode?)LookBackup.Read(BackupPath!)));
        }

        private static void FinishOperation()
        {
            var completed = operation!;
            operation = null;
            if (completed.IsFaulted)
            {
                status = completed.Exception!.GetBaseException() switch
                {
                    FileNotFoundException => "No backup found.",
                    InvalidDataException => "Invalid look backup.",
                    _ => "Check OneDrive folder access."
                };
                return;
            }
            var result = completed.Result;
            if (result.Look != null)
            {
                preview = new SharedLook(result.Look);
                status = "OneDrive preview";
                return;
            }
            confirming = !result.Saved;
            status = result.Saved ? "Saved to OneDrive folder." : string.Empty;
        }

        private static void DrawStarters()
        {
            IPanelSurface panel = drawing!;
            panel.Button("Glacier", Glacier);
            panel.Hint("Preview a cool blue gradient with broadcast overlays.");
            panel.Button("Sundown", Sundown);
            panel.Hint("Preview a warm gradient with a League scoreboard.");
            panel.Button("Mint", Mint);
            panel.Hint("Preview a solid green accent with classic overlays.");
        }

        private static void DrawGradient()
        {
            IReadOnlyList<Color> colors = preview!.Gradient;
            for (int i = 0; i < colors.Count; i++) drawing!.ColorSwatch(colors[i]);
        }

        private static void DrawPreview(IPanelSurface panel, SharedLook look)
        {
            panel.Label("Accent");
            panel.ColorSwatch(look.Accent);
            if (look.Gradient.Count > 0)
            {
                panel.Label(look.GradientLabel);
                panel.HorizontalArea(DrawGradient);
            }
            panel.Label(look.ScoreboardLabel);
            panel.Label(look.LeaderboardLabel);
            panel.Label(look.LavaLabel);
            panel.Label(look.FeedLabel);
            panel.Button("Apply Look", Apply);
            panel.Hint("Change your colours and HUD styles together. Your overlay visibility and positions stay the same.");
            panel.Button("Cancel", Cancel);
            panel.Hint("Close the preview without changing your look.");
        }

        private static void Preview(string text)
        {
            LookCode? code = LookCode.Parse(text);
            preview = code == null ? null : new SharedLook(code);
            status = preview == null ? "Copy a valid ZetoriLook1 code." : string.Empty;
        }

        private static void Paste() => Preview(GUIUtility.systemCopyBuffer);

        private static void Glacier() => Preview("ZetoriLook1:61D9FF:1111:20:526BFF,61D9FF,AAF8EF");

        private static void Sundown() => Preview("ZetoriLook1:FF995E:2111:30:FFAF59,F35A71,9146CD");

        private static void Mint() => Preview("ZetoriLook1:60E6AA:0000");

        private static void Cancel()
        {
            preview = null;
            status = string.Empty;
        }

        private static void Apply()
        {
            if (preview == null) return;
            string before = SharedLook.CurrentCode();
            preview.Apply();
            Cancel();
            status = before == SharedLook.CurrentCode() ? "Already using this look." : Applied;
        }

        private static void Undo()
        {
            SettingsHistory.Undo();
            status = string.Empty;
        }

        private static void Copy()
        {
            GUIUtility.systemCopyBuffer = SharedLook.CurrentCode();
            status = "Look copied. Paste to share.";
        }

        private static void Browse() => Application.OpenURL("https://gist.github.com/search?q=ZetoriLook1");

        private static void Share()
        {
            Copy();
            Application.OpenURL("https://gist.github.com/");
        }
    }
}
