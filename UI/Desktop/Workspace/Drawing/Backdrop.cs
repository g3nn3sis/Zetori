// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Shared.Assets;
using Zetori.UI.Desktop.Styling;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed class Backdrop : IDisposable
    {
        private const int NoiseSize = 128;
        private const float GrainAlpha = 0.09f;
        private const float RefractionBand = 22;
        private const int AllChannels = 15, ColorChannels = 14;
        private static readonly int ColorMask = Shader.PropertyToID("_ColorMask");
        private static readonly int RoomSlot = Shader.PropertyToID("_Room"), BrightSlot = Shader.PropertyToID("_Bright");
        private static readonly Vector2[] Taps = { new(-1, -1), new(1, -1), new(-1, 1), new(1, 1) };

        private readonly WindowHost host;
        private readonly List<RenderTexture> rented = new();
        private readonly RenderTexture?[] levels = new RenderTexture?[EffectMath.MaximumBlurLevels + 1];
        private readonly List<(float Pixels, RenderTexture Image)> blurred = new();
        private Action<RenderTexture>? grab;
        private RenderTexture? scene;
        private Material? painter, sealer, toner;
        private Texture2D? noise;
        private bool prepared, unavailable, inverted;
        private int width, height;

        internal Backdrop(WindowHost owner) => host = owner;

        internal void Recycle()
        {
            foreach (var texture in rented) RenderTexture.ReleaseTemporary(texture);
            rented.Clear();
            blurred.Clear();
            Array.Clear(levels, 0, levels.Length);
            scene = null;
        }

        internal RenderTexture? Picture()
        {
            RenderTexture? target = RenderTexture.active;
            if (!Capture(target)) return null;
            try { return Level(1); }
            catch (Exception error)
            {
                Fail(error);
                return null;
            }
            finally { RenderTexture.active = target; }
        }

        internal RenderTexture? Blur(float pixels)
        {
            RenderTexture? target = RenderTexture.active;
            if (!Capture(target)) return null;
            foreach (var item in blurred)
                if (Mathf.Abs(item.Pixels - pixels) < 0.25f) return item.Image;
            try
            {
                var (count, spread) = EffectMath.Blur(pixels);
                RenderTexture image = Level(count);
                for (int level = count; level > 0; level--)
                {
                    RenderTexture next = Rent(Size(width, level), Size(height, level), true);
                    Soften(image, next, spread);
                    image = next;
                }
                blurred.Add((pixels, image));
                return image;
            }
            catch (Exception error)
            {
                Fail(error);
                return null;
            }
            finally { RenderTexture.active = target; }
        }

        internal RenderTexture? Pane(Lens lens, Rect region, Theme theme, float scale)
        {
            if (region.width < 1 || region.height < 1) return null;
            RenderTexture? image = Blur(theme.GlassBlur * scale);
            if (image == null) return null;
            RenderTexture? target = RenderTexture.active;
            if (theme.Gloss && toner == null) return null;
            if (theme.Gloss) image = Toned(image, theme, target);
            int across = Mathf.CeilToInt(region.width), down = Mathf.CeilToInt(region.height);
            var offset = new Vector2(region.x / width, 1 - region.yMax / height);
            var size = new Vector2(region.width / width, region.height / height);
            try
            {
                RenderTexture pane = Rent(across, down, false);
                if (painter == null)
                {
                    Graphics.Blit(image, pane, size, offset);
                    return pane;
                }
                RenderTexture.active = pane;
                GL.Clear(false, true, Color.black);
                GL.PushMatrix();
                try
                {
                    GL.LoadOrtho();
                    painter.mainTexture = image;
                    painter.mainTextureOffset = offset;
                    painter.mainTextureScale = size;
                    Mesh mesh = lens.Shape(across, down, theme.CornerRadius * scale, RefractionBand * scale,
                        theme.GlassRefraction, theme.GlassDispersion);
                    if (theme.GlassRefraction > 0 && theme.GlassDispersion > 0)
                        for (int channel = 0; channel < Lens.Channels; channel++) Paint(mesh, channel, 8 >> channel);
                    else Paint(mesh, 1, ColorChannels);
                    if (theme.GlassGrain > 0) Grain(across, down, theme.GlassGrain * GrainAlpha);
                }
                finally { GL.PopMatrix(); }
                return pane;
            }
            catch (Exception error)
            {
                Fail(error);
                return null;
            }
            finally { RenderTexture.active = target; }
        }

        private RenderTexture Toned(RenderTexture image, Theme theme, RenderTexture? target)
        {
            RenderTexture toned = Rent(image.width, image.height, true);
            toner!.SetFloat(RoomSlot, PaneTone.Room(theme.Background.grayscale, theme.Opacity, theme.Bright));
            toner.SetFloat(BrightSlot, theme.Bright ? 1 : 0);
            Graphics.Blit(image, toned, toner);
            RenderTexture.active = target;
            return toned;
        }

        private bool Capture(RenderTexture? target)
        {
            if (scene != null) return true;
            if (unavailable || Event.current.type != EventType.Repaint) return false;
            try
            {
                Prepare();
                width = target != null ? target.width : Screen.width;
                height = target != null ? target.height : Screen.height;
                if (target == null && grab == null) return false;
                RenderTexture image = Rent(width, height, false);
                if (target != null) Graphics.Blit(target, image);
                else grab!(image);
                inverted = target == null && SystemInfo.graphicsUVStartsAtTop;
                scene = image;
                return true;
            }
            catch (Exception error)
            {
                Fail(error);
                return false;
            }
            finally { RenderTexture.active = target; }
        }

        private void Prepare()
        {
            if (prepared && sealer != null && noise != null) return;
            prepared = true;
            Release();
            var source = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule") ??
                Type.GetType("UnityEngine.ScreenCapture, UnityEngine.CoreModule");
            var method = source?.GetMethod("CaptureScreenshotIntoRenderTexture", new[] { typeof(RenderTexture) });
            grab = method == null ? null : (Action<RenderTexture>)Delegate.CreateDelegate(typeof(Action<RenderTexture>), method);
            painter = Create("UI/Default");
            sealer = Create("Hidden/Internal-Colored");
            toner = Create(ShaderLibrary.Pane);
            if (sealer != null)
            {
                sealer.SetInt("_SrcBlend", (int)BlendMode.One);
                sealer.SetInt("_DstBlend", (int)BlendMode.One);
                sealer.SetInt("_Cull", (int)CullMode.Off);
                sealer.SetInt("_ZWrite", 0);
                sealer.SetInt("_ZTest", (int)CompareFunction.Always);
            }
            noise = Textures.Build(NoiseSize, NoiseSize, EffectTextures.NoisePixels(NoiseSize, 7));
            noise.wrapMode = TextureWrapMode.Repeat;
            noise.filterMode = FilterMode.Point;
        }

        private static Material? Create(string name) => Create(Shader.Find(name));

        private static Material? Create(Shader? shader)
        {
            return shader == null ? null : new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        private static int Size(int pixels, int level) => Math.Max(1, pixels >> level);

        private RenderTexture Level(int level)
        {
            if (levels[level] is { } existing) return existing;
            RenderTexture image = Rent(Size(width, level), Size(height, level), true);
            if (level > 1) Graphics.Blit(Level(level - 1), image);
            else
            {
                Graphics.Blit(scene, image, new Vector2(1, inverted ? -1 : 1), new Vector2(0, inverted ? 1 : 0));
                Seal(image);
            }
            levels[level] = image;
            return image;
        }

        private void Seal(RenderTexture image)
        {
            if (sealer == null) return;
            RenderTexture.active = image;
            GL.PushMatrix();
            GL.LoadOrtho();
            sealer.SetPass(0);
            Quad(new Color(0, 0, 0, 1), Vector2.zero);
            GL.PopMatrix();
        }

        private void Soften(RenderTexture source, RenderTexture target, float spread)
        {
            if (painter == null)
            {
                Graphics.Blit(source, target);
                return;
            }
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadOrtho();
            painter.mainTexture = source;
            painter.mainTextureOffset = Vector2.zero;
            painter.mainTextureScale = Vector2.one;
            painter.SetInt(ColorMask, AllChannels);
            painter.SetPass(0);
            var texel = new Vector2(spread / source.width, spread / source.height);
            for (int i = 0; i < Taps.Length; i++) Quad(new Color(1, 1, 1, 1f / (i + 1)), Vector2.Scale(Taps[i], texel));
            GL.PopMatrix();
        }

        private void Paint(Mesh mesh, int channel, int mask)
        {
            painter!.SetInt(ColorMask, mask);
            painter.SetPass(0);
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity, channel);
        }

        private void Grain(int across, int down, float alpha)
        {
            painter!.mainTexture = noise;
            painter.mainTextureOffset = Vector2.zero;
            painter.mainTextureScale = new Vector2(across / (float)NoiseSize, down / (float)NoiseSize);
            painter.SetInt(ColorMask, ColorChannels);
            painter.SetPass(0);
            Quad(new Color(1, 1, 1, alpha), Vector2.zero);
        }

        private static void Quad(Color color, Vector2 offset)
        {
            GL.Begin(GL.QUADS);
            GL.Color(color);
            Corner(0, 0, offset);
            Corner(0, 1, offset);
            Corner(1, 1, offset);
            Corner(1, 0, offset);
            GL.End();
        }

        private static void Corner(float x, float y, Vector2 offset)
        {
            GL.TexCoord2(x + offset.x, y + offset.y);
            GL.Vertex3(x, y, 0);
        }

        private RenderTexture Rent(int across, int down, bool precise)
        {
            var format = precise && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            var texture = RenderTexture.GetTemporary(across, down, 0, format, RenderTextureReadWrite.Default);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            rented.Add(texture);
            return texture;
        }

        private void Fail(Exception error)
        {
            unavailable = true;
            scene = null;
            if (host.Error is { } report) report("Backdrop", error);
            else Debug.LogException(error);
        }

        private void Release()
        {
            if (painter is not null && painter != null) UnityEngine.Object.Destroy(painter);
            if (sealer is not null && sealer != null) UnityEngine.Object.Destroy(sealer);
            if (noise is not null && noise != null) UnityEngine.Object.Destroy(noise);
            if (toner is not null && toner != null) UnityEngine.Object.Destroy(toner);
            painter = sealer = toner = null;
            noise = null;
        }

        public void Dispose()
        {
            Recycle();
            Release();
            grab = null;
        }
    }
}
