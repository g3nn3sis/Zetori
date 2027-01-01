// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Vr;
using Zetori.GameCamera.Webs;
using Zetori.Shared;
using UnityEngine;

namespace Zetori.UI.Sections
{
    internal sealed class WebSection
    {
        private const int WebNameLength = 24;

        private readonly DiskChangeCheck webFolder = CameraWebFile.WatchFolder();
        private Vector2 scroll;
        private string webName = string.Empty;
        private string[] webNames = Array.Empty<string>();
        private Action[] webLoad = Array.Empty<Action>();
        private bool websDirty = true;

        internal void Draw(IControlSurface surface)
        {
            CameraWeb.Sync();
            if (websDirty || webFolder.Changed()) RefreshWebs();
            int nodes = CameraWeb.Nodes.Count;
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(surface, nodes);
                return;
            }
            surface.Label(Status(nodes));
            surface.Button("Use Web Camera", CameraManager.UseWeb, CameraManager.ActiveMode != CameraMode.Web);
            surface.Hint("Switch the spectator camera to the camera web.");
            DrawSelection(surface, nodes);
            DrawEditing(surface, nodes);
            DrawFiles(surface, nodes);
        }

        private static string Status(int nodes)
        {
            if (nodes == 0) return "No nodes placed";
            string web = CameraWeb.Name.Length > 0 ? CameraWeb.Name : "Unsaved";
            return $"{web}: node {Mathf.Min(WebCamera.ActiveNode, nodes - 1) + 1} of {nodes}";
        }

        private static void DrawSelection(IControlSurface surface, int nodes)
        {
            WebCamera.Dynamic = surface.Toggle("Selection", WebCamera.Dynamic, "Dynamic", "Manual");
            surface.Hint(CasterConfig.WebDynamic);
            if (WebCamera.Dynamic) return;
            using (surface.Row())
            {
                surface.Button("Previous", WebCamera.PreviousNode, nodes > 1);
                surface.Hint("Switch to the previous camera node.");
                surface.Button("Next", WebCamera.NextNode, nodes > 1);
                surface.Hint("Switch to the next camera node.");
            }
        }

        private static void DrawEditing(IControlSurface surface, int nodes)
        {
            bool editing = WebCamera.Editing;
            surface.Button($"Edit Nodes: {(editing ? "On" : "Off")}", () => WebCamera.SetEditing(!editing));
            surface.Hint("Fly the camera around to place and remove the web's nodes.");
            if (!editing) return;
            surface.Label($"Hold right mouse to fly. {KeyNames.Of(CasterConfig.WebPlaceNodeKey.Value)} adds a node, {KeyNames.Of(CasterConfig.WebRemoveNodeKey.Value)} removes the nearest.");
            surface.Button("Add Node Here", AddNodeAtCamera);
            surface.Hint("Place a node at the camera.");
            surface.Button("Remove Nearest", RemoveNodeNearestCamera, nodes > 0);
            surface.Hint("Remove the node nearest the camera.");
            surface.Button("Clear Nodes", () => surface.Confirm("Clear Nodes", "Every node is removed from the current web. Nodes you haven't saved are lost, and saved webs are kept.", CameraWeb.Clear), nodes > 0);
            surface.Hint("Remove every node from the web.");
        }

        private void DrawFiles(IControlSurface surface, int nodes)
        {
            webName = surface.TextField(webName, WebNameLength, Presets.Typed);
            surface.Hint("Type a name for the web.");
            surface.Button("Save Web", () => ConfirmSaveWeb(surface, webName.Trim()), webName.Trim().Length > 0 && nodes > 0);
            surface.Hint("Save the nodes under this name.");
            if (webNames.Length == 0) surface.Label("No webs saved.");
            else DrawSaved(surface);
        }

        private void DrawSimple(IControlSurface surface, int nodes)
        {
            surface.Label(SimpleStatus(nodes));
            if (WebCamera.Editing) DrawPlacing(surface, nodes);
            else DrawWatching(surface, nodes);
            if (webNames.Length == 0) return;
            surface.Label("Saved camera sets");
            DrawSaved(surface);
        }

        private static string SimpleStatus(int nodes) => nodes switch
        {
            0 => "Place a few cameras around the map. The view then switches to whichever sees the action best.",
            1 => "1 camera placed. Add more to switch between.",
            _ => $"{nodes} cameras placed."
        };

        private static void DrawPlacing(IControlSurface surface, int nodes)
        {
            surface.Label(VrCameraRig.HeadsetActive
                ? "Move the camera to a good view, then add a camera there."
                : "Hold right mouse to look around and use the fly keys. At a good view, add a camera.");
            surface.Button("Add Camera Here", AddNodeAtCamera);
            surface.Hint("Place a camera where you are looking from.");
            surface.Button("Remove Nearest Camera", RemoveNodeNearestCamera, nodes > 0);
            surface.Hint("Remove the camera closest to you.");
            surface.Button("Done", () => WebCamera.SetEditing(false));
            surface.Hint("Stop placing and watch from your cameras.");
        }

        private void DrawWatching(IControlSurface surface, int nodes)
        {
            surface.Button(nodes == 0 ? "Place Cameras" : "Change Cameras", () => WebCamera.SetEditing(true));
            surface.Hint("Fly around and choose where the cameras go.");
            if (nodes == 0) return;
            surface.Button("Watch From These Cameras", CameraManager.UseWeb, CameraManager.ActiveMode != CameraMode.Web);
            surface.Hint("Switch the view to your cameras.");
            DrawSelection(surface, nodes);
            webName = surface.TextField(webName, WebNameLength, Presets.Typed);
            surface.Hint("Name these cameras, or leave it empty.");
            using (surface.Row())
            {
                surface.Button("Save", () => ConfirmSaveWeb(surface, SimpleName()));
                surface.Hint("Keep these cameras so you can use them again.");
                surface.Button("Start Over", () => surface.Confirm("Start Over", "These cameras are removed so you can place new ones. Changes you haven't saved are lost, and saved sets are kept.", StartOver));
                surface.Hint("Remove these cameras and place a new set.");
            }
        }

        private string SimpleName()
        {
            string typed = webName.Trim();
            if (typed.Length > 0) return typed;
            return CameraWeb.Name.Length > 0 ? CameraWeb.Name : WebNames.Free(webNames);
        }

        private void StartOver()
        {
            webName = string.Empty;
            CameraWeb.Load(string.Empty);
        }

        private void DrawSaved(IControlSurface surface)
        {
            scroll = surface.ScrollArea(scroll, DesktopSurface.ListHeight, webNames.Length, () =>
            {
                for (int i = 0; i < webNames.Length; i++)
                {
                    int index = i;
                    string name = webNames[index];
                    using (surface.Row())
                    {
                        surface.Button(name, webLoad[index]);
                        surface.Hint("Load this web.");
                        surface.Button("x", () => surface.Confirm("Delete Web", $"The camera web \"{name}\" is deleted for good. This can't be undone.", () => DeleteWeb(name)));
                        surface.Hint("Delete this web.");
                    }
                }
            });
        }

        private static void AddNodeAtCamera()
        {
            CameraWrapper? camera = CameraManager.camera;
            if (camera != null && camera.IsAlive) CameraWeb.Add(camera.Transform.position);
        }

        private static void RemoveNodeNearestCamera()
        {
            CameraWrapper? camera = CameraManager.camera;
            if (camera != null && camera.IsAlive) CameraWeb.RemoveNearest(camera.Transform.position);
        }

        private void ConfirmSaveWeb(IControlSurface surface, string name)
        {
            surface.ConfirmIf(webNames.Contains(name, StringComparer.OrdinalIgnoreCase), "Replace Web",
                $"The camera web \"{name}\" already exists and is replaced with the current nodes. This can't be undone.", () => SaveWeb(name));
        }

        private void SaveWeb(string name)
        {
            if (CameraWeb.Save(name)) websDirty = true;
        }

        private void DeleteWeb(string name)
        {
            CameraWebFile.Delete(name);
            websDirty = true;
        }

        private void RefreshWebs()
        {
            websDirty = false;
            webNames = CameraWebFile.Names();
            webLoad = new Action[webNames.Length];
            for (int i = 0; i < webNames.Length; i++)
            {
                string name = webNames[i];
                webLoad[i] = () =>
                {
                    CameraWeb.Load(name);
                    webName = name;
                };
            }
        }
    }
}
