// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.AutoRef.Rules.Zones;
using Zetori.Base;
using Zetori.Base.Config;

namespace Zetori.AutoRef
{
    internal sealed class ZoneBoxes : ObjectComponent
    {
        private const float EdgeThickness = 0.04f;

        private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");

        private readonly List<Material> materials = new List<Material>();
        private GameObject? root;

        internal void Update()
        {
            bool wanted = CasterConfig.AutoRefShowBounds.Value && AutoRefController.Enabled && GameRefereeHost.InForest;
            if (wanted && root == null) root = Build();
            if (root != null && root.activeSelf != wanted) root.SetActive(wanted);
        }

        private GameObject Build()
        {
            var parent = new GameObject("_Zetori AutoRef Bounds");
            DontDestroyOnLoad(parent);
            AddBox(parent.transform, ForestZones.Table, Color.red);
            AddBox(parent.transform, ForestZones.TableLimit, Color.yellow);
            AddBox(parent.transform, ForestZones.Concrete, Color.green);
            return parent;
        }

        private void AddBox(Transform parent, SquareZone zone, Color color)
        {
            var material = new Material(UberShader.ReferenceMaterial);
            material.SetColor(BaseColorProperty, color);
            materials.Add(material);
            (float X, float Z)[] corners = zone.Corners;
            for (int i = 0; i < corners.Length; i++)
            {
                var (x, z) = corners[i];
                var (nextX, nextZ) = corners[(i + 1) % corners.Length];
                var low = new Vector3(x, zone.Bottom, z);
                var high = new Vector3(x, zone.Top, z);
                AddEdge(parent, material, low, high);
                AddEdge(parent, material, low, new Vector3(nextX, zone.Bottom, nextZ));
                AddEdge(parent, material, high, new Vector3(nextX, zone.Top, nextZ));
            }
        }

        private static void AddEdge(Transform parent, Material material, Vector3 from, Vector3 to)
        {
            GameObject edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(edge.GetComponent<Collider>());
            edge.transform.SetParent(parent, false);
            Vector3 span = to - from;
            edge.transform.SetPositionAndRotation((from + to) * 0.5f, Quaternion.LookRotation(span));
            edge.transform.localScale = new Vector3(EdgeThickness, EdgeThickness, span.magnitude + EdgeThickness);
            var renderer = edge.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        protected override void OnDestroy()
        {
            if (root != null) Destroy(root);
            foreach (Material material in materials) Destroy(material);
            materials.Clear();
            base.OnDestroy();
        }
    }
}
