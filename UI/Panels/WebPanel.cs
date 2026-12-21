// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Base.Config.Keys;
using Zetori.GameCamera;
using Zetori.GameCamera.Modes;
using Zetori.GameCamera.Webs;
using Zetori.Shared;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class WebPanel
    {
        private const int WebNameLength = 24;

        private readonly DiskChangeCheck webFolder = CameraWebFile.WatchFolder();
        private Vector2 scroll;
        private string webName = string.Empty;
        private string[] webNames = Array.Empty<string>();
        private Action[] webLoad = Array.Empty<Action>();
        private Action[] webDelete = Array.Empty<Action>();
        private bool websDirty = true;

        internal void Draw(IPanelSurface panel)
        {
            CameraWeb.Sync();
            if (websDirty || webFolder.Changed()) RefreshWebs();
            int nodes = CameraWeb.Nodes.Count;
            panel.Label(Status(nodes));
            panel.Button("Use Web Camera", CameraManager.UseWeb, CameraManager.ActiveMode != CameraMode.Web);
            panel.Hint("Switch the spectator camera to the camera web.");
            DrawSelection(panel, nodes);
            DrawEditing(panel, nodes);
            DrawFiles(panel, nodes);
        }

        private static string Status(int nodes)
        {
            if (nodes == 0) return "No nodes placed";
            string web = CameraWeb.Name.Length > 0 ? CameraWeb.Name : "Unsaved";
            return $"{web}: node {Mathf.Min(WebCamera.ActiveNode, nodes - 1) + 1} of {nodes}";
        }

        private static void DrawSelection(IPanelSurface panel, int nodes)
        {
            WebCamera.Dynamic = panel.Toggle("Selection", WebCamera.Dynamic, "Dynamic", "Manual");
            panel.Hint(CasterConfig.WebDynamic);
            if (WebCamera.Dynamic) return;
            using (panel.Row())
            {
                panel.Button("Previous", WebCamera.PreviousNode, nodes > 1);
                panel.Hint("Switch to the previous camera node.");
                panel.Button("Next", WebCamera.NextNode, nodes > 1);
                panel.Hint("Switch to the next camera node.");
            }
        }

        private static void DrawEditing(IPanelSurface panel, int nodes)
        {
            bool editing = WebCamera.Editing;
            panel.Button($"Edit Nodes: {(editing ? "On" : "Off")}", () => WebCamera.SetEditing(!editing));
            panel.Hint("Fly the camera around to place and remove the web's nodes.");
            if (!editing) return;
            panel.Label($"Hold right mouse to fly. {KeyNames.Of(CasterConfig.WebPlaceNodeKey.Value)} adds a node, {KeyNames.Of(CasterConfig.WebRemoveNodeKey.Value)} removes the nearest.");
            panel.Button("Add Node Here", AddNodeAtCamera);
            panel.Hint("Place a node at the camera.");
            panel.Button("Remove Nearest", RemoveNodeNearestCamera, nodes > 0);
            panel.Hint("Remove the node nearest the camera.");
            panel.Button("Clear Nodes", CameraWeb.Clear, nodes > 0);
            panel.Hint("Remove every node from the web.");
        }

        private void DrawFiles(IPanelSurface panel, int nodes)
        {
            webName = panel.TextField(webName, WebNameLength, Presets.Sanitize);
            panel.Hint("Type a name for the web.");
            panel.Button("Save Web", SaveWeb, webName.Trim().Length > 0 && nodes > 0);
            panel.Hint("Save the nodes under this name.");
            if (webNames.Length == 0)
            {
                panel.Label("No webs saved.");
                return;
            }
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, webNames.Length, () =>
            {
                for (int i = 0; i < webNames.Length; i++)
                {
                    int index = i;
                    using (panel.Row())
                    {
                        panel.Button(webNames[index], webLoad[index]);
                        panel.Hint("Load this web.");
                        panel.Button("x", webDelete[index]);
                        panel.Hint("Delete this web.");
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

        private void SaveWeb()
        {
            if (CameraWeb.Save(webName)) websDirty = true;
        }

        private void RefreshWebs()
        {
            websDirty = false;
            webNames = CameraWebFile.Names();
            webLoad = new Action[webNames.Length];
            webDelete = new Action[webNames.Length];
            for (int i = 0; i < webNames.Length; i++)
            {
                string name = webNames[i];
                webLoad[i] = () =>
                {
                    CameraWeb.Load(name);
                    webName = name;
                };
                webDelete[i] = () =>
                {
                    CameraWebFile.Delete(name);
                    websDirty = true;
                };
            }
        }
    }
}
