// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.XR;
using Zetori.AutoRef.Speech;
using Zetori.Base.Config;
using Zetori.Mic.Soundboard;
using Zetori.Music;
using Zetori.UI.InGame.Visuals;

namespace Zetori.UI.InGame.Watch
{
    internal sealed class WatchFace
    {
        internal enum Page { Clock, Apps, Music, Sounds }

        private static readonly int Map = Shader.PropertyToID("_BaseMap");
        private static readonly Color LightBand = new Color(0.74f, 0.77f, 0.8f);
        private static readonly Color DarkBand = new Color(0.11f, 0.12f, 0.15f);
        private readonly InGameModel model;
        private readonly Material rim;
        private readonly Material strap;
        private readonly Material cover;
        private readonly Material[] keys = new Material[6];
        private readonly TextMeshPro[] labels = new TextMeshPro[6];
        private readonly TextMeshPro title;
        private readonly TextMeshPro subtitle;
        private readonly TextMeshPro detail;
        private readonly Transform dial;
        private readonly Transform hours;
        private readonly Transform minutes;
        private readonly Renderer album;
        private readonly Transform progress;
        private readonly Transform track;
        private float nextRefresh;
        private MediaState? shown;
        private int pressed = WatchTouch.None;
        private float flashUntil;
        private bool digital;

        internal Page Current { get; private set; }

        internal bool Sport { get; } = CasterConfig.WatchSportCase.Value;

        internal WatchFace(InGameModel model)
        {
            this.model = model;
            strap = model.CreateMaterial(DarkBand);
            rim = model.CreateMaterial(Color.white);
            BuildBand();
            if (Sport) Plate("Guard", 0.163f, 0.148f, 0.012f, 0.023f, 0.005f, strap);
            Plate("Bezel", 0.152f, 0.138f, Sport ? 0.009f : 0.019f, 0.014f, 0.002f, rim);
            Plate("Glass", 0.145f, 0.131f, Sport ? 0.006f : 0.016f, 0.004f, 0f, model.CreateMaterial(InGameModel.FaceColor));
            Mesh key = WatchShape.Case(WatchTouch.Width, WatchTouch.Height, 0.006f, 0.002f);
            model.Adopt(key);
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = model.CreateMaterial(InGameTheme.IdleColor);
                float x = WatchTouch.X(i);
                float y = WatchTouch.Y(i);
                SurfaceDrawing.Place(model, "Key", model.Root, new Vector3(x, y, -0.001f), key, keys[i]);
                labels[i] = Text("Label", x, y, 0.036f, 0.021f, 0.111f);
            }
            title = Text("Title", 0f, 0.044f, 0.128f, 0.028f, 0.25f);
            subtitle = Text("Subtitle", 0f, 0.021f, 0.127f, 0.015f, 0.112f);
            subtitle.color = InGameTheme.LabelColor;
            detail = Text("Detail", 0f, 0.011f, 0.127f, 0.011f, 0.085f);
            dial = new GameObject("Dial").transform;
            dial.SetParent(model.Root, false);
            dial.localPosition = new Vector3(-0.041f, 0.034f, -0.001f);
            Material white = model.CreateMaterial(Color.white);
            var ticks = new CombineInstance[12];
            for (int i = 0; i < ticks.Length; i++)
            {
                Quaternion tilt = Quaternion.AngleAxis(i * 30, Vector3.forward);
                Vector3 size = new Vector3(0.0016f, i % 3 == 0 ? 0.005f : 0.002f, 1f);
                ticks[i].mesh = model.Quad;
                ticks[i].transform = Matrix4x4.TRS(tilt * Vector3.up * 0.021f, tilt, size);
            }
            Combine("Hour marks", dial, ticks, white);
            hours = Hand(0.011f, 0.0027f, white);
            minutes = Hand(0.017f, 0.0018f, rim);
            cover = model.CreateMaterial(Color.white);
            cover.EnableKeyword("_USE_TEXTURE");
            album = SurfaceDrawing.Quad(model, "Cover", model.Root, new Vector3(-0.045f, 0.037f, -0.001f), Vector2.one * 0.04f, cover);
            track = SurfaceDrawing.Quad(model, "Duration", model.Root, new Vector3(0f, 0.010f, -0.001f), new Vector2(0.128f, 0.002f), model.CreateMaterial(InGameTheme.IdleColor)).transform;
            progress = SurfaceDrawing.Quad(model, "Position", model.Root, Vector3.zero, Vector2.one, rim).transform;
        }

        private void BuildBand()
        {
            Mesh band = Sport ? WatchShape.Case(0.098f, 0.022f, 0.005f, 0.011f) : WatchShape.Case(0.084f, 0.025f, 0.002f, 0.006f);
            model.Adopt(band);
            var links = new CombineInstance[20];
            for (int i = 0; i < links.Length; i++)
            {
                Quaternion angle = Quaternion.AngleAxis(i * 18, Vector3.right);
                Vector3 offset = Vector3.forward * 0.084f - angle * Vector3.forward * 0.074f;
                links[i].mesh = band;
                links[i].transform = Matrix4x4.TRS(offset, angle, Vector3.one);
            }
            Combine("Strap", model.Root, links, strap);
        }

        private void Combine(string name, Transform parent, CombineInstance[] parts, Material material)
        {
            var mesh = new Mesh { name = name };
            model.Adopt(mesh);
            mesh.CombineMeshes(parts);
            SurfaceDrawing.Place(model, name, parent, Vector3.zero, mesh, material);
        }

        private void Plate(string name, float width, float height, float radius, float depth, float z, Material material)
        {
            Mesh mesh = WatchShape.Case(width, height, radius, depth);
            model.Adopt(mesh);
            SurfaceDrawing.Place(model, name, model.Root, Vector3.forward * z, mesh, material);
        }

        private Transform Hand(float length, float width, Material material)
        {
            Transform pivot = new GameObject("Hand").transform;
            pivot.SetParent(dial, false);
            SurfaceDrawing.Quad(model, "Needle", pivot, new Vector3(0f, length * 0.5f, -width), new Vector2(width, length), material);
            return pivot;
        }

        private TextMeshPro Text(string name, float x, float y, float width, float height, float size)
        {
            TextMeshPro text = SurfaceDrawing.Text(model, name, model.Root, new Vector3(x, y, -0.003f), new Vector2(width, height), size, TextAlignmentOptions.Center);
            text.richText = false;
            return text;
        }

        internal void Change(Page page)
        {
            Current = page;
            nextRefresh = 0f;
            pressed = WatchTouch.None;
        }

        internal void Flash(int button, float now)
        {
            pressed = button;
            flashUntil = now + 0.15f;
        }

        internal void Refresh(float now)
        {
            Color accent = ColorSpace.Current.Color;
            SurfaceDrawing.Paint(rim, InGameTheme.LiftedIcon(accent));
            SurfaceDrawing.Paint(strap, CasterConfig.WatchLightStrap.Value ? LightBand : DarkBand);
            if (now >= nextRefresh || digital != CasterConfig.WatchDigital.Value || (Current == Page.Music && shown != WindowsMusic.Current))
            {
                nextRefresh = now + 1f;
                digital = CasterConfig.WatchDigital.Value;
                shown = WindowsMusic.Current;
                UpdatePage(now, shown);
            }
            for (int i = 0; i < keys.Length; i++)
            {
                bool available = Enabled(i);
                Color tint = !available ? InGameTheme.DisabledColor : i == pressed && now < flashUntil ? accent
                    : i == 4 ? Color.Lerp(InGameTheme.IdleColor, accent, 0.45f) : InGameTheme.IdleColor;
                SurfaceDrawing.Paint(keys[i], tint);
                Color color = available ? InGameTheme.TextOn(tint) : InGameTheme.DisabledTextColor;
                if (labels[i].color != color) labels[i].color = color;
            }
        }

        private void UpdatePage(float now, MediaState state)
        {
            bool music = Current == Page.Music;
            bool analog = Current == Page.Clock && !digital;
            bool art = music && WindowsMusic.Cover != null;
            dial.gameObject.SetActive(analog);
            album.enabled = art;
            if (art) cover.SetTexture(Map, WindowsMusic.Cover);
            bool timeline = music && state.HasDuration;
            track.gameObject.SetActive(timeline);
            progress.gameObject.SetActive(timeline);
            if (timeline)
            {
                float width = 0.128f * state.Progress;
                progress.localScale = new Vector3(width, 0.002f, 1f);
                progress.localPosition = new Vector3((width - 0.128f) * 0.5f, 0.010f, -0.002f);
            }
            float x = art || analog ? 0.023f : 0f;
            float span = art || analog ? 0.081f : 0.128f;
            Place(title, x, music ? 0.049f : 0.043f, span, music ? 0.016f : 0.029f);
            Place(subtitle, x, music ? 0.033f : 0.018f, span, 0.014f);
            Place(detail, x, 0.019f, span, 0.011f);
            detail.text = string.Empty;
            if (music)
            {
                title.text = WindowsMusic.Title;
                subtitle.text = WindowsMusic.Notice.Length > 0 ? WindowsMusic.Notice : WindowsMusic.Artist;
                detail.text = state.Volume >= 0 ? WindowsMusic.Volume + "   " + WindowsMusic.Timeline : WindowsMusic.Timeline;
                Labels("Prev", state.Playing ? "Pause" : "Play", "Next", "Vol -", "Home", "Vol +");
            }
            else if (Current == Page.Sounds)
            {
                title.text = "Room mic";
                string status = SoundboardPlayer.Status;
                subtitle.text = status.Length == 0 ? "Tap to play to everyone" : MediaState.Caption(status, 28);
                string[] files = SoundLibrary.Files;
                Labels(Favourite(files, 0), Favourite(files, 1), Favourite(files, 2), "Stop", "Home", "Edit");
            }
            else if (Current == Page.Clock)
            {
                DateTime time = DateTime.Now;
                hours.localRotation = Quaternion.AngleAxis(-30f * time.Hour - 0.5f * time.Minute, Vector3.forward);
                minutes.localRotation = Quaternion.AngleAxis(-6f * time.Minute, Vector3.forward);
                title.text = time.ToString("HH:mm", CultureInfo.InvariantCulture);
                subtitle.text = "Play  " + TimeSpan.FromSeconds(now).ToString(@"hh\:mm", CultureInfo.InvariantCulture);
                Labels(Battery(XRNode.LeftHand, "L"), Battery(XRNode.Head, "VR"), Battery(XRNode.RightHand, "R"), "Music", "Apps", "Room");
            }
            else
            {
                title.text = "ZETORI";
                subtitle.text = "Shortcuts";
                Labels("Room", "Inspect", "Sounds", "Music", "Home", "Settings");
            }
        }

        internal static string Sound(int button) => button switch
        {
            0 => CasterConfig.WatchSound1.Value,
            1 => CasterConfig.WatchSound2.Value,
            2 => CasterConfig.WatchSound3.Value,
            _ => string.Empty
        };

        private static string Favourite(string[] files, int button)
        {
            string file = Sound(button);
            return Array.IndexOf(files, file) >= 0 ? MediaState.Caption(SoundLibrary.NameOf(file), 10) : "Empty";
        }

        private static void Place(TextMeshPro text, float x, float y, float width, float height)
        {
            text.rectTransform.localPosition = new Vector3(x, y, -0.003f);
            text.rectTransform.sizeDelta = new Vector2(width, height);
        }

        private static string Battery(XRNode node, string label)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.batteryLevel, out float level) && level >= 0f && level <= 1f
                ? $"{label} {Mathf.RoundToInt(level * 100f)}%" : label + " --";
        }

        private void Labels(string a, string b, string c, string d, string e, string f)
        {
            labels[0].text = a;
            labels[1].text = b;
            labels[2].text = c;
            labels[3].text = d;
            labels[4].text = e;
            labels[5].text = f;
        }

        internal bool Enabled(int button)
        {
            if (Current == Page.Clock) return button >= 3;
            if (Current == Page.Sounds)
            {
                if (button >= 3) return button != 3 || SoundboardPlayer.IsBusy;
                return !RefereeVoice.HasPriority && Array.IndexOf(SoundLibrary.Files, Sound(button)) >= 0;
            }
            if (Current != Page.Music || button == 4) return true;
            MediaState state = WindowsMusic.Current;
            return WindowsMusic.Ready && button switch
            {
                0 => state.Previous,
                1 => state.PlayCommand != null,
                2 => state.Next,
                3 => state.Volume > 0,
                5 => state.Volume is >= 0 and < 100,
                _ => false
            };
        }
    }
}
