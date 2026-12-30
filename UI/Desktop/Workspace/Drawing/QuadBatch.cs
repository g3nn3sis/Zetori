// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Zetori.Base;

namespace Zetori.UI.Desktop.Workspace.Drawing
{
    internal sealed class QuadBatch : IDisposable
    {
        private const int Capacity = 1024, SmallestMesh = 16, MeshGrowth = 4, MeshSizes = 4;
        private const MeshUpdateFlags Unchecked = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds |
            MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontRecalculateBounds;
        private static readonly int DepthTest = Shader.PropertyToID("unity_GUIZTestMode");
        private static readonly Func<Rect>? VisibleArea = FindVisibleArea();
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        [StructLayout(LayoutKind.Sequential)]
        private struct Corner
        {
            internal Vector3 Position;
            internal Color32 Tint;
            internal Vector2 Source;
        }

        private readonly Corner[] corners = new Corner[Capacity * 4];
        private readonly Mesh?[] meshes = new Mesh?[MeshSizes];
        private Material? material;
        private Texture? texture;
        private readonly List<BatchQuad> recorded = new();
        private int count, depth;
        private bool stale, recording;
        private Vector2 recordedFrom;
        private Vector2 origin, shift;
        private float left, top, right, bottom;

        internal Vector2 Scale { get; private set; } = Vector2.one;

        internal readonly struct Scope : IDisposable
        {
            private readonly QuadBatch batch;

            internal Scope(QuadBatch owner) => batch = owner;

            public void Dispose() => batch.Close();
        }

        internal static bool Sees(Rect area) => VisibleArea == null || VisibleArea().Overlaps(area);

        internal Scope Open()
        {
            if (depth++ == 0 || stale) ReadSpace();
            return new Scope(this);
        }

        private void Close()
        {
            if (--depth > 0) return;
            depth = 0;
            recording = false;
            Send();
        }

        private void ReadSpace()
        {
            stale = false;
            Matrix4x4 view = GUI.matrix;
            Scale = new Vector2(view.m00 > 0 ? view.m00 : 1, view.m11 > 0 ? view.m11 : 1);
            shift = new Vector2(view.m03, view.m13);
            origin = GUIUtility.GUIToScreenPoint(Vector2.zero) - shift;
            Rect visible = VisibleArea?.Invoke() ?? default;
            (left, top, right, bottom) = (visible.xMin, visible.yMin, visible.xMax, visible.yMax);
        }

        internal float AlignX(float x) => (Mathf.Round((x + origin.x) * Scale.x + shift.x) - shift.x) / Scale.x - origin.x;

        internal float AlignY(float y) => (Mathf.Round((y + origin.y) * Scale.y + shift.y) - shift.y) / Scale.y - origin.y;

        internal void Add(SkinAtlas atlas, SkinSprite sprite, Rect target, Rect source, Color from, Color to, float floor = float.PositiveInfinity, bool down = false)
        {
            Vector2 start = sprite.Origin, size = sprite.Size;
            Add(atlas.Texture!, target, new Rect(start.x + source.x * size.x, start.y + source.y * size.y, source.width * size.x, source.height * size.y),
                from, to, floor, down);
        }

        internal void Add(Texture image, Rect target, Rect source, Color from, Color to, float floor = float.PositiveInfinity, bool down = false)
        {
            if (VisibleArea == null)
            {
                Paint(image, target, source, Color.Lerp(from, to, 0.5f), floor);
                return;
            }
            float width = Mathf.Round(target.width * Scale.x) / Scale.x, height = Mathf.Round(target.height * Scale.y) / Scale.y;
            if (width <= 0 || height <= 0) return;
            float x = AlignX(target.x), y = AlignY(target.y);
            Color32 before = from, after = from == to ? before : to;
            if (recording) recorded.Add(new BatchQuad(x - recordedFrom.x, y - recordedFrom.y, width, height, source, before, after, floor - recordedFrom.y, down));
            Emit(image, x, y, width, height, source, before, after, floor, down);
        }

        internal void Record(Vector2 origin)
        {
            recorded.Clear();
            recordedFrom = new Vector2(AlignX(origin.x), AlignY(origin.y));
            recording = VisibleArea != null;
        }

        internal bool EndRecord(out BatchQuad[] quads)
        {
            quads = recording ? recorded.ToArray() : Array.Empty<BatchQuad>();
            bool kept = recording;
            recording = false;
            return kept;
        }

        internal void EndRecordInto(ref BatchQuad[] quads)
        {
            if (!recording) recorded.Clear();
            recording = false;
            if (quads.Length != recorded.Count) quads = new BatchQuad[recorded.Count];
            recorded.CopyTo(quads);
        }

        internal void Stamp(Texture image, BatchQuad[] quads, Vector2 origin)
        {
            float x = AlignX(origin.x), y = AlignY(origin.y);
            for (int i = 0; i < quads.Length; i++)
            {
                ref readonly BatchQuad quad = ref quads[i];
                Emit(image, x + quad.X, y + quad.Y, quad.Width, quad.Height, quad.Source, quad.From, quad.To, y + quad.Floor, quad.Down);
            }
        }

        private void Emit(Texture image, float x0, float y0, float width, float height, in Rect source, Color32 from, Color32 to, float floor, bool down)
        {
            float x1 = x0 + width, y1 = y0 + height;
            float near = x0 > left ? x0 : left, far = x1 < right ? x1 : right;
            float high = y0 > top ? y0 : top, low = y1 < bottom ? y1 : bottom;
            if (low > floor) low = floor;
            if (far <= near || low <= high) return;
            if (!ReferenceEquals(texture, image) || count == Capacity) Send();
            texture = image;
            float u0 = source.x, v0 = source.y + source.height, u1 = u0 + source.width, v1 = source.y;
            if (near > x0 || far < x1)
            {
                float start = (near - x0) / width, end = (far - x0) / width;
                if (!down) (from, to) = (Color32.Lerp(from, to, start), Color32.Lerp(from, to, end));
                u1 = u0 + source.width * end;
                u0 += source.width * start;
            }
            if (high > y0 || low < y1)
            {
                if (down) (from, to) = (Color32.Lerp(from, to, (high - y0) / height), Color32.Lerp(from, to, (low - y0) / height));
                v1 = v0 - source.height * (low - y0) / height;
                v0 -= source.height * (high - y0) / height;
            }
            int index = count++ * 4;
            Set(ref corners[index], near, high, u0, v0, from);
            Set(ref corners[index + 1], far, high, u1, v0, down ? from : to);
            Set(ref corners[index + 2], far, low, u1, v1, to);
            Set(ref corners[index + 3], near, low, u0, v1, down ? to : from);
        }

        private static void Set(ref Corner corner, float x, float y, float u, float v, Color32 tint)
        {
            corner.Position.x = x;
            corner.Position.y = y;
            corner.Source.x = u;
            corner.Source.y = v;
            corner.Tint = tint;
        }

        private static void Paint(Texture image, Rect target, Rect source, Color color, float floor)
        {
            if (target.yMin >= floor || target.width <= 0 || target.height <= 0) return;
            if (target.yMax > floor)
            {
                float kept = (floor - target.yMin) / target.height;
                source = new Rect(source.x, source.yMax - source.height * kept, source.width, source.height * kept);
                target.yMax = floor;
            }
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(target, image, source);
            GUI.color = previous;
        }

        internal void Flush()
        {
            Send();
            stale = depth > 0;
        }

        private void Send()
        {
            int used = count;
            count = 0;
            if (used == 0 || texture == null) return;
            Mesh shape = MeshFor(used);
            Material paint = material != null ? material : material = CreateMaterial();
            shape.SetVertexBufferData(corners, 0, 0, used * 4, 0, Unchecked);
            shape.SetSubMesh(0, new SubMeshDescriptor(0, used * 6) { vertexCount = used * 4 }, Unchecked);
            paint.mainTexture = texture;
            paint.SetPass(0);
            Graphics.DrawMeshNow(shape, Matrix4x4.identity);
        }

        private Mesh MeshFor(int quads)
        {
            int slot = 0, room = SmallestMesh;
            for (; room < quads; room *= MeshGrowth) slot++;
            Mesh? mesh = meshes[slot];
            return mesh != null ? mesh : meshes[slot] = CreateMesh(room);
        }

        private static Mesh CreateMesh(int room)
        {
            var created = new Mesh { name = "Zetori Panel Quads", hideFlags = HideFlags.HideAndDontSave };
            created.MarkDynamic();
            created.SetVertexBufferParams(room * 4, Layout);
            var indices = new ushort[room * 6];
            for (int quad = 0, i = 0; quad < room; quad++)
            {
                int first = quad * 4;
                indices[i++] = (ushort)first;
                indices[i++] = (ushort)(first + 1);
                indices[i++] = (ushort)(first + 2);
                indices[i++] = (ushort)first;
                indices[i++] = (ushort)(first + 2);
                indices[i++] = (ushort)(first + 3);
            }
            created.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
            created.SetIndexBufferData(indices, 0, 0, indices.Length, Unchecked);
            created.subMeshCount = 1;
            created.bounds = new Bounds(Vector3.zero, Vector3.one * 100000);
            return created;
        }

        private static Material CreateMaterial()
        {
            Shader? shader = Shader.Find("UI/Default");
            Material created = shader != null ? new Material(shader) : new Material(Canvas.GetDefaultCanvasMaterial());
            created.hideFlags = HideFlags.HideAndDontSave;
            created.SetFloat(DepthTest, (float)CompareFunction.Always);
            return created;
        }

        private static Func<Rect>? FindVisibleArea()
        {
            MethodInfo? getter = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip")
                ?.GetProperty("visibleRect", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetGetMethod(true);
            if (getter != null && getter.ReturnType == typeof(Rect)) return (Func<Rect>)Delegate.CreateDelegate(typeof(Func<Rect>), getter);
            Log.Warning("Panel drawing falls back to single textures: this Unity version hides the clip area.");
            return null;
        }

        public void Dispose()
        {
            texture = null;
            foreach (Mesh? mesh in meshes)
                if (mesh is not null && mesh != null) UnityEngine.Object.Destroy(mesh);
            Array.Clear(meshes, 0, meshes.Length);
            if (material is not null && material != null) UnityEngine.Object.Destroy(material);
            material = null;
        }
    }
}
