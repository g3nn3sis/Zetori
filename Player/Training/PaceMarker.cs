// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;

namespace Zetori.Player.Training
{
    internal sealed class PaceMarker : IDisposable
    {
        private GameObject? marker;
        private Material? material;

        internal void Show(PaceTrack track, float time)
        {
            if (marker == null)
            {
                Dispose();
                marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
                marker.name = "_Zetori Pace";
                marker.transform.localScale = Vector3.one * 0.16f;
                var renderer = marker.GetComponent<Renderer>();
                material = new Material(UberShader.ReferenceMaterial);
                material.SetColor(Shader.PropertyToID("_BaseColor"), Color.cyan);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var point = track.At(time);
            marker.transform.position = new Vector3(point.X, point.Y, point.Z);
            if (!marker.activeSelf) marker.SetActive(true);
        }

        internal void Hide()
        {
            if (marker != null && marker.activeSelf) marker.SetActive(false);
        }

        public void Dispose()
        {
            Hide();
            if (marker != null) UnityEngine.Object.Destroy(marker);
            if (material != null) UnityEngine.Object.Destroy(material);
            marker = null;
            material = null;
        }
    }
}
