// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using FluxUI.Loading;
using GorillaLocomotion;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;
using Zetori.Hud;

namespace Zetori.UI.Loading
{
    internal sealed class HeadsetLoadingCard : IDisposable
    {
        private const float Distance = 1.7f;
        private const float Drop = 0.18f;
        private const float WidthMetres = 1.12f;
        private const float TextUnitsPerEm = 10f;
        private const float LabelSize = 12f;
        private const float StateSize = 14f;
        private const float FooterWidth = LoadingCard.Width - 32f;

        private readonly HeadsetText text = new HeadsetText($"_{PluginInfo.Name} Loading", "Status",
            new Vector2(FooterWidth, LoadingCard.RowHeight), 0f, LabelSize * TextUnitsPerEm);
        private readonly string version = $"v{PluginInfo.Version}";
        private Sprite? sprite;
        private Material? material;
        private Transform? anchor;

        internal void Show(Texture2D? backdrop, LoadingStep[] steps, bool canContinue)
        {
            GTPlayer? player = GTPlayer.Instance;
            Camera? camera = player != null ? player.mainCamera : null;
            text.Headset = camera;
            if (camera == null)
            {
                Hide();
                return;
            }
            Transform root = text.RootUnder(camera.transform);
            text.ApplyFont(HudFonts.PlainFont);
            if (anchor == null || anchor != root)
            {
                root.localPosition = new Vector3(0f, -Drop, Distance);
                root.localScale = Vector3.one * (WidthMetres / LoadingCard.Width);
                CreateBackground(root, backdrop);
                for (int i = 0; i < steps.Length; i++)
                {
                    Rect cell = LoadingCard.Cell(i);
                    Place(i * 2, cell.center.x, cell.y + LoadingCard.NameTop, cell.width, LabelSize);
                    Place(i * 2 + 1, cell.center.x, cell.y + LoadingCard.StateTop, cell.width, StateSize);
                }
                Place(steps.Length * 2, LoadingCard.Width * 0.5f, LoadingCard.FooterTop, FooterWidth, LabelSize);
                Place(steps.Length * 2 + 1, LoadingCard.Width - 46f, 8f, 72f, LabelSize);
                anchor = root;
            }
            for (int i = 0; i < steps.Length; i++)
            {
                Set(i * 2, steps[i].Name, LoadingCard.Indicator(steps[i]));
                Set(i * 2 + 1, steps[i].State, Color.white);
            }
            Set(steps.Length * 2, LoadingScreen.Footer(steps, canContinue), Color.white);
            Set(steps.Length * 2 + 1, version, Color.white);
            text.Show();
        }

        private void CreateBackground(Transform root, Texture2D? backdrop)
        {
            Texture2D texture = backdrop != null ? backdrop : Texture2D.whiteTexture;
            if (sprite == null)
                sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                    (float)texture.width / LoadingCard.Width, 0, SpriteMeshType.FullRect);
            if (material == null)
            {
                material = new Material(Canvas.GetDefaultCanvasMaterial());
                material.SetFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
                material.renderQueue = (int)RenderQueue.Overlay;
            }
            var background = new GameObject("Banner");
            background.transform.SetParent(root, false);
            var renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -1;
            if (backdrop == null)
            {
                renderer.color = new Color(0.04f, 0.05f, 0.08f);
                background.transform.localScale = new Vector3(1f, (float)LoadingCard.Height / LoadingCard.Width, 1f);
            }
            text.Include(renderer);
        }

        private void Place(int index, float x, float top, float width, float size)
        {
            TextMeshPro label = text.RowAt(index);
            label.rectTransform.localPosition = new Vector3(x - LoadingCard.Width * 0.5f,
                LoadingCard.Height * 0.5f - top - LoadingCard.RowHeight * 0.5f, -1f);
            label.rectTransform.sizeDelta = new Vector2(width, LoadingCard.RowHeight);
            label.fontSizeMin = 10f * TextUnitsPerEm;
            label.fontSizeMax = size * TextUnitsPerEm;
            label.enableAutoSizing = true;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.sortingOrder = 1;
        }

        private void Set(int index, string value, Color color)
        {
            TextMeshPro label = text.RowAt(index);
            if (label.text != value) label.text = value;
            if (label.color != color) label.color = color;
        }

        internal void Hide() => text.Hide();

        public void Dispose()
        {
            Hide();
            text.Dispose();
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
            if (material != null) UnityEngine.Object.Destroy(material);
        }
    }
}
