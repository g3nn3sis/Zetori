// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Effects;
using Zetori.UI.InGame;
using Zetori.UI.InGame.Visuals;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraSparks
    {
        private const float FaceDepth = -0.019f;

        private readonly Transform group;
        private readonly Material material;
        private readonly Transform[] sparks = new Transform[TouchBurst.SparkCount];
        private TouchBurst burst;
        private Color tint;

        internal VrCameraSparks(InGameModel shell)
        {
            group = new GameObject("touch sparks").transform;
            group.SetParent(shell.Root, false);
            group.gameObject.SetActive(false);
            material = shell.CreateMaterial(Color.white);
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = VrCameraDrawing.Quad(shell, "spark", group, Vector3.zero, Vector2.one, material).transform;
        }

        internal void Start(Vector3 local, Color accent, float now, bool strong)
        {
            burst.Start(now, strong);
            tint = InGameTheme.AccentAt(new Vector2(local.x, local.y), accent);
            group.localPosition = new Vector3(local.x, local.y, FaceDepth);
            group.gameObject.SetActive(true);
        }

        internal void Step(float now, bool enabled)
        {
            if (!group.gameObject.activeSelf) return;
            if (!enabled || !burst.Active(now))
            {
                group.gameObject.SetActive(false);
                return;
            }
            VrCameraDrawing.Paint(material, Color.Lerp(tint, Color.white, 0.15f + 0.55f * burst.Energy(now)));
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = new TouchSpark(burst, now, i);
                sparks[i].localPosition = spark.Offset;
                sparks[i].localScale = new Vector3(spark.Size.x, spark.Size.y, 1f);
            }
        }
    }
}
