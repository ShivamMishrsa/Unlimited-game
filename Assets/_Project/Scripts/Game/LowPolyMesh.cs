using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Collects flat-shaded, vertex-coloured triangles. All models in Stage 1 are made with it.</summary>
    public sealed class LowPolyMesh
    {
        public readonly List<Vector3> Verts = new List<Vector3>(4096);
        public readonly List<Vector3> Normals = new List<Vector3>(4096);
        public readonly List<Color32> Colors = new List<Color32>(4096);
        readonly List<int> _tris = new List<int>(4096);

        /// <summary>Applied to everything that is added.</summary>
        public Matrix4x4 At = Matrix4x4.identity;

        public LowPolyMesh Place(Vector3 pos, Vector3 euler = default, float scale = 1f)
        {
            At = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
            return this;
        }

        public void Clear()
        {
            Verts.Clear(); Normals.Clear(); Colors.Clear(); _tris.Clear();
            At = Matrix4x4.identity;
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            a = At.MultiplyPoint3x4(a); b = At.MultiplyPoint3x4(b); c = At.MultiplyPoint3x4(c);
            var n = Vector3.Cross(b - a, c - a).normalized;
            Verts.Add(a); Verts.Add(b); Verts.Add(c);
            Normals.Add(n); Normals.Add(n); Normals.Add(n);
            Colors.Add(color); Colors.Add(color); Colors.Add(color);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
        }

        /// <summary>A quad that fades from the colour of edge a-d to the colour of edge b-c.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 ad, Color32 bc)
        {
            int i = Colors.Count;
            Quad(a, b, c, d, ad);
            Colors[i + 1] = Colors[i + 2] = Colors[i + 4] = bc;
        }

        /// <summary>A box whose top can be smaller than its bottom, which looks softer than a plain cube.</summary>
        public LowPolyMesh Box(Vector3 centre, Vector3 size, Color32 color, float topScale = 1f)
        {
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float t = (i & 2) != 0 ? topScale : 1f;
                p[i] = centre + new Vector3((i & 1) != 0 ? h.x * t : -h.x * t, (i & 2) != 0 ? h.y : -h.y, (i & 4) != 0 ? h.z * t : -h.z * t);
            }
            Quad(p[2], p[6], p[7], p[3], color);
            Quad(p[0], p[1], p[5], p[4], color);
            Quad(p[0], p[2], p[3], p[1], color);
            Quad(p[4], p[5], p[7], p[6], color);
            Quad(p[0], p[4], p[6], p[2], color);
            Quad(p[1], p[3], p[7], p[5], color);
            return this;
        }

        /// <summary>A cylinder or cone standing on <paramref name="foot"/>.</summary>
        public LowPolyMesh Cone(Vector3 foot, float r0, float r1, float height, int sides, Color32 color, Color32? cap = null, float twist = 0f)
        {
            Vector3 Ring(float r, float y, int i)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + twist;
                return foot + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }
            var top = foot + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(r0, 0, i), b = Ring(r0, 0, i + 1), c = Ring(r1, height, i + 1), d = Ring(r1, height, i);
                if (r1 > 0.001f) Quad(a, d, c, b, color); else Tri(a, top, b, color);
                if (r1 > 0.001f) Tri(d, top, c, cap ?? color);
                if (r0 > 0.001f) Tri(a, b, foot, cap ?? color);
            }
            return this;
        }

        /// <summary>A ring lying flat. Colours repeat around it.</summary>
        public LowPolyMesh Ring(Vector3 centre, float radius, float thick, int around, int sides, params Color32[] colors)
        {
            Vector3 P(int i, int j)
            {
                float a = i / (float)around * Mathf.PI * 2f, b = j / (float)sides * Mathf.PI * 2f;
                float r = radius + Mathf.Cos(b) * thick;
                return centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(b) * thick, Mathf.Sin(a) * r);
            }
            for (int i = 0; i < around; i++)
                for (int j = 0; j < sides; j++)
                    Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), colors[i * colors.Length / around % colors.Length]);
            return this;
        }

        /// <summary>A flat triangle that can be seen from both sides.</summary>
        public void Sheet(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            Tri(a, b, c, color);
            Tri(a, c, b, color);
        }

        static readonly float G = (1f + Mathf.Sqrt(5f)) / 2f;
        static readonly Vector3[] IcoV =
        {
            new Vector3(-1, G, 0), new Vector3(1, G, 0), new Vector3(-1, -G, 0), new Vector3(1, -G, 0),
            new Vector3(0, -1, G), new Vector3(0, 1, G), new Vector3(0, -1, -G), new Vector3(0, 1, -G),
            new Vector3(G, 0, -1), new Vector3(G, 0, 1), new Vector3(-G, 0, -1), new Vector3(-G, 0, 1)
        };
        static readonly int[] IcoT =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };

        /// <summary>A lumpy ball. <paramref name="topColor"/> is used on faces that look up, for snow caps.</summary>
        public LowPolyMesh Ball(Vector3 centre, Vector3 radius, int detail, Color32 color, float lumps = 0f, Color32? topColor = null, float capAt = 0.45f)
        {
            for (int i = 0; i < IcoT.Length; i += 3)
                Split(IcoV[IcoT[i]].normalized, IcoV[IcoT[i + 1]].normalized, IcoV[IcoT[i + 2]].normalized, detail);
            return this;

            void Split(Vector3 a, Vector3 b, Vector3 c, int d)
            {
                if (d <= 0)
                {
                    bool cap = topColor.HasValue && (a.y + b.y + c.y) / 3f > capAt;
                    Tri(Point(a), Point(b), Point(c), cap ? topColor.Value : color);
                    return;
                }
                Vector3 ab = ((a + b) / 2f).normalized, bc = ((b + c) / 2f).normalized, ca = ((c + a) / 2f).normalized;
                Split(a, ab, ca, d - 1); Split(b, bc, ab, d - 1); Split(c, ca, bc, d - 1); Split(ab, bc, ca, d - 1);
            }

            Vector3 Point(Vector3 n)
            {
                float k = 1f + lumps * (Mathf.Sin(n.x * 5.1f + 1f) * Mathf.Sin(n.y * 4.3f + 2f) + 0.6f * Mathf.Sin(n.z * 6.7f + n.x * 3f));
                return centre + Vector3.Scale(n * k, radius);
            }
        }

        /// <summary>Copies another model in, already placed. Used to bake scenery into one mesh per slope piece.</summary>
        public void Append(LowPolyMesh other, Matrix4x4 m)
        {
            for (int i = 0; i < other.Verts.Count; i++)
            {
                Verts.Add(m.MultiplyPoint3x4(other.Verts[i]));
                Normals.Add(m.MultiplyVector(other.Normals[i]).normalized);
                Colors.Add(other.Colors[i]);
            }
        }

        public void WriteTo(Mesh mesh)
        {
            for (int i = _tris.Count; i < Verts.Count; i++) _tris.Add(i);
            if (_tris.Count > Verts.Count) _tris.RemoveRange(Verts.Count, _tris.Count - Verts.Count);
            mesh.Clear();
            mesh.indexFormat = Verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(Verts);
            mesh.SetNormals(Normals);
            mesh.SetColors(Colors);
            mesh.SetTriangles(_tris, 0, true);
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            WriteTo(m);
            return m;
        }
    }
}
