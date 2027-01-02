using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What a triangle is made of. The shader draws each one differently and uses the same numbers.</summary>
    public enum Surface { Plain, Snow, Rock, Wood, Water, Earth, Brick, Roof, Facade, Leaf, Ice, Strata, Wing, Street, Cloth, Fur, Lava, Metal, River }

    /// <summary>Collects vertex-coloured triangles. All models are made with it. Round shapes get soft shading by themselves.</summary>
    public sealed class LowPolyMesh
    {
        /// <summary>True for things seen from close by: softer boxes and rounder balls. New models take it over.</summary>
        /// <summary>Round shapes get simpler: 1 for small things close to the track, 2 for those further away.</summary>
        [System.ThreadStatic] public static int Simpler;
        public static bool FineByDefault { get => !_coarse; set => _coarse = !value; }
        [System.ThreadStatic] static bool _coarse;      // models are made on several threads at once

        public readonly List<Vector3> Verts = new List<Vector3>(1024);
        public readonly List<Vector3> Normals = new List<Vector3>(1024);
        public readonly List<Color32> Colors = new List<Color32>(1024);
        /// <summary>Position in the material, and the kind of surface.</summary>
        public readonly List<Vector4> Skins = new List<Vector4>(1024);
        readonly List<int> _tris = new List<int>(3072), _leaves = new List<int>();
        readonly bool _fine = FineByDefault;
        bool _welded;

        public int Triangles => (_tris.Count + _leaves.Count) / 3;

        /// <summary>Applied to everything that is added.</summary>
        public Matrix4x4 At = Matrix4x4.identity;
        /// <summary>What the next triangles are made of. Without it the colour decides.</summary>
        public Surface? Skin;
        /// <summary>False keeps the edges of cones sharp, for crystals.</summary>
        public bool Round = true;

        /// <summary>For legs and feet: how far they swing. The shader reads it from the kind of surface, so it stays below 0.4.</summary>
        public float Step;

        /// <summary>The same model with legs that stand still.</summary>
        public LowPolyMesh Still()
        {
            for (int i = 0; i < Skins.Count; i++) { var s = Skins[i]; s.w = Mathf.Round(s.w); Skins[i] = s; }
            return this;
        }

        public LowPolyMesh Of(Surface? skin) { Skin = skin; return this; }

        public LowPolyMesh Place(Vector3 pos, Vector3 euler = default, float scale = 1f)
        {
            At = Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
            return this;
        }

        public void Clear()
        {
            Verts.Clear(); Normals.Clear(); Colors.Clear(); Skins.Clear(); _tris.Clear(); _leaves.Clear();
            At = Matrix4x4.identity;
        }

        public int Vertex(Vector3 pos, Vector3 normal, Color32 color, Vector4 skin)
        {
            Verts.Add(pos); Normals.Add(normal); Colors.Add(color); Skins.Add(skin);
            return Verts.Count - 1;
        }

        public void Face(int a, int b, int c) { _tris.Add(a); _tris.Add(b); _tris.Add(c); }

        /// <summary>The same model elsewhere starts at another place in the material.</summary>
        Vector4 SkinAt(Vector3 local, Surface kind) =>
            new Vector4(local.x + At.m03 * 0.37f, local.y + At.m13 * 0.37f, local.z + At.m23 * 0.37f, (float)kind + Step);

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color32 color)
        {
            var kind = Skin ?? Surfaces.Of(color);
            Vector3 p = At.MultiplyPoint3x4(a), q = At.MultiplyPoint3x4(b), r = At.MultiplyPoint3x4(c);
            var n = Vector3.Cross(q - p, r - p).normalized;
            Face(Vertex(p, n, color, SkinAt(a, kind)), Vertex(q, n, color, SkinAt(b, kind)), Vertex(r, n, color, SkinAt(c, kind)));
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

        /// <summary>
        /// Shades everything added since <paramref name="from"/> as one curved surface.
        /// Edges sharper than <paramref name="crease"/> degrees stay visible.
        /// </summary>
        public LowPolyMesh Smooth(int from = 0, float crease = 180f)
        {
            float least = Mathf.Cos(crease * Mathf.Deg2Rad) - 0.001f;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = from; i < Verts.Count; i++)
            {
                var key = Vector3Int.RoundToInt(Verts[i] * 2000f);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<int>(8);
                list.Add(i);
            }
            var old = Normals.GetRange(from, Verts.Count - from);
            foreach (var list in groups.Values)
                foreach (int i in list)
                {
                    Vector3 sum = Vector3.zero, own = old[i - from];
                    foreach (int k in list) if (Vector3.Dot(own, old[k - from]) >= least) sum += old[k - from];
                    if (sum.sqrMagnitude > 0.0001f) Normals[i] = sum.normalized;
                }
            return this;
        }

        /// <summary>Shares vertices that are exactly the same.</summary>
        public LowPolyMesh Weld()
        {
            if (_welded) return this;
            var seen = new Dictionary<(Vector3, Vector3, int, Vector4), int>(Verts.Count);
            var to = new int[Verts.Count];
            int n = 0;
            for (int i = 0; i < to.Length; i++)
            {
                var c = Colors[i];
                var key = (Verts[i], Normals[i], c.r | c.g << 8 | c.b << 16 | c.a << 24, Skins[i]);
                if (seen.TryGetValue(key, out int at)) { to[i] = at; continue; }
                seen[key] = to[i] = n;
                Verts[n] = Verts[i]; Normals[n] = Normals[i]; Colors[n] = c; Skins[n] = Skins[i];
                n++;
            }
            int cut = Verts.Count - n;
            Verts.RemoveRange(n, cut); Normals.RemoveRange(n, cut); Colors.RemoveRange(n, cut); Skins.RemoveRange(n, cut);
            for (int i = 0; i < _tris.Count; i++) _tris[i] = to[_tris[i]];
            for (int i = 0; i < _leaves.Count; i++) _leaves[i] = to[_leaves[i]];
            _welded = true;
            return this;
        }

        // ---- Leaves ----

        /// <summary>
        /// One flat picture of leaves. It is lit as a part of a round tree around <paramref name="middle"/>.
        /// </summary>
        public void Card(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int picture, Color32 ab, Color32 cd, Vector3 middle, float swayAb = 0f, float swayCd = 1f)
        {
            float u = (picture & 1) * 0.5f + 0.006f, v = (picture >> 1) * 0.5f + 0.006f;
            const float w = 0.488f;
            int i = Verts.Count;
            Corner(a, u, v, ab, swayAb); Corner(b, u + w, v, ab, swayAb); Corner(c, u + w, v + w, cd, swayCd); Corner(d, u, v + w, cd, swayCd);
            _leaves.Add(i); _leaves.Add(i + 2); _leaves.Add(i + 1); _leaves.Add(i); _leaves.Add(i + 3); _leaves.Add(i + 2);
            void Corner(Vector3 p, float x, float y, Color32 color, float sway) =>
                Vertex(At.MultiplyPoint3x4(p), At.MultiplyVector((p - middle).normalized).normalized, color, new Vector4(x, y, sway, (float)Surface.Leaf));
        }

        /// <summary>A round mass of leaves: dark inside and below, light on top.</summary>
        public LowPolyMesh Crown(Vector3 centre, Vector3 radius, int cards, float size, Color32 dark, Color32 light, int seed, int picture = 0)
        {
            var rng = new System.Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var core = Color32.Lerp(dark, new Color32(20, 26, 20, 255), 0.18f);
            var skin = Skin;
            Skin = Surface.Earth;
            Ball(centre, radius * 0.7f, 0, core);
            Skin = skin;
            for (int i = 0; i < cards; i++)
            {
                // Evenly spread over a ball.
                float y = 1f - (i + 0.5f) / cards * 1.8f, turn = i * 2.4f + R(-0.3f, 0.3f), flat = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                var dir = new Vector3(Mathf.Cos(turn) * flat, y, Mathf.Sin(turn) * flat);
                var at = centre + Vector3.Scale(dir, radius) * R(0.62f, 0.88f);
                var face = Quaternion.LookRotation(dir + new Vector3(R(-0.5f, 0.5f), R(-0.4f, 0.4f), R(-0.5f, 0.5f)), Vector3.up) * Quaternion.Euler(0, 0, R(0f, 360f));
                float s = size * R(0.8f, 1.2f);
                Vector3 x = face * Vector3.right * s, up = face * Vector3.up * s;
                var c = Color32.Lerp(dark, light, Mathf.Clamp01(y * 0.5f + 0.5f + R(-0.18f, 0.18f)));
                Card(at - x - up, at + x - up, at + x + up, at - x + up, picture, c, c, centre - Vector3.up * radius.y * 0.35f, 0.6f, 0.6f);
            }
            return this;
        }

        /// <summary>A branch or a palm leaf from a to b, folded along the middle like a roof.</summary>
        public void Branch(Vector3 a, Vector3 b, float half, float fold, int picture, Color32 inner, Color32 outer, Vector3 middle, float from = 0f, float to = 1f)
        {
            Vector3 along = (b - a).normalized, side = Vector3.Cross(Vector3.up, along).normalized * half, down = Vector3.down * half * fold;
            float u0 = (picture & 1) * 0.5f + 0.006f, v0 = (picture >> 1) * 0.5f + 0.006f;
            const float w = 0.488f;
            for (int k = -1; k <= 1; k += 2)
            {
                int i = Verts.Count;
                float edge = k < 0 ? 0f : 1f;
                Corner(a, 0.5f, from, inner); Corner(a + side * k + down, edge, from, inner); Corner(b + side * k + down, edge, to, outer); Corner(b, 0.5f, to, outer);
                _leaves.Add(i); _leaves.Add(i + 1); _leaves.Add(i + 2); _leaves.Add(i); _leaves.Add(i + 2); _leaves.Add(i + 3);
            }
            void Corner(Vector3 p, float x, float y, Color32 color) =>
                Vertex(At.MultiplyPoint3x4(p), At.MultiplyVector((p - middle).normalized).normalized, color, new Vector4(u0 + x * w, v0 + y * w, y, (float)Surface.Leaf));
        }

        // ---- Shapes ----

        /// <summary>A box whose top can be smaller than its bottom, which looks softer than a plain cube.</summary>
        public LowPolyMesh Box(Vector3 centre, Vector3 size, Color32 color, float topScale = 1f)
        {
            Vector3 h = size * 0.5f;
            float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            if (_fine && thin > 0.045f && color.a > 40) return SoftBox(centre, h, color, topScale, Mathf.Min(thin * 0.24f, 0.09f));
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

        /// <summary>A box with rounded edges: six faces, twelve edges and eight corners.</summary>
        LowPolyMesh SoftBox(Vector3 centre, Vector3 h, Color32 color, float topScale, float soft)
        {
            var kind = Skin ?? Surfaces.Of(color);
            // Wood grain runs along the longest side.
            bool alongX = kind == Surface.Wood && h.x > h.y && h.x >= h.z, alongZ = kind == Surface.Wood && h.z > h.y && h.z > h.x;
            int start = Verts.Count;
            for (int i = 0; i < 8; i++)
                for (int axis = 0; axis < 3; axis++)
                {
                    var sign = new Vector3((i & 1) != 0 ? 1 : -1, (i & 2) != 0 ? 1 : -1, (i & 4) != 0 ? 1 : -1);
                    var p = h - Vector3.one * soft;
                    p[axis] = h[axis];
                    p = Vector3.Scale(p, sign);
                    float t = Mathf.Lerp(1f, topScale, p.y / (h.y * 2f) + 0.5f);
                    p.x *= t; p.z *= t;
                    var n = Vector3.zero;
                    n[axis] = sign[axis];
                    var at = centre + p;
                    var skin = alongX ? new Vector3(at.y, at.x, at.z) : alongZ ? new Vector3(at.x, at.z, at.y) : at;
                    Vertex(At.MultiplyPoint3x4(at), At.MultiplyVector(n).normalized, color, SkinAt(skin, kind));
                }
            int V(int corner, int axis) => start + corner * 3 + axis;
            for (int axis = 0; axis < 3; axis++)
            {
                int b = 1 << (axis + 1) % 3, c = 1 << (axis + 2) % 3, self = 1 << axis;
                Out(V(0, axis), V(b, axis), V(b | c, axis), V(c, axis)); Out(V(self, axis), V(self | b, axis), V(self | b | c, axis), V(self | c, axis));
                // The four edges that run along this axis join the faces of the other two.
                int o = (axis + 1) % 3, q = (axis + 2) % 3;
                for (int k = 0; k < 4; k++) { int e = ((k & 1) != 0 ? b : 0) | ((k & 2) != 0 ? c : 0); Out(V(e, o), V(e, q), V(e | self, q), V(e | self, o)); }
            }
            for (int i = 0; i < 8; i++) OutTri(V(i, 0), V(i, 1), V(i, 2));
            return this;

            void Out(int a, int b, int c, int d) { OutTri(a, b, c); OutTri(a, c, d); }
            void OutTri(int a, int b, int c)
            {
                // Turned so that it faces outwards.
                var n = Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]);
                if (Vector3.Dot(n, Normals[a] + Normals[b] + Normals[c]) >= 0f) Face(a, b, c); else Face(a, c, b);
            }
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
            bool round = Round && sides >= 6;
            if (round && _fine) sides = sides >= 8 ? Mathf.Min(24, sides * 3 / 2) : sides + 3;
            else if (round && sides < 12) sides += 3;
            int from = Verts.Count;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(r0, 0, i), b = Ring(r0, 0, i + 1), c = Ring(r1, height, i + 1), d = Ring(r1, height, i);
                if (r1 > 0.001f) Quad(a, d, c, b, color); else Tri(a, top, b, color);
                if (r1 > 0.001f) Tri(d, top, c, cap ?? color);
                if (r0 > 0.001f) Tri(a, b, foot, cap ?? color);
            }
            return round ? Smooth(from, 62f) : this;
        }

        /// <summary>
        /// A smooth soft shape along a line, for arms, legs and clothes. Every point has its place and, in w, how thick it is there.
        /// <paramref name="flat"/> makes it narrower in one direction.
        /// </summary>
        public LowPolyMesh Tube(Color32 color, int sides, Vector2 flat, params Vector4[] line)
        {
            int steps = Simpler == 0 ? 3 : Simpler == 1 ? 2 : 1;
            if (Simpler > 0) sides = Mathf.Max(4, Simpler == 1 ? sides * 3 / 4 : sides * 3 / 5);
            var rings = new List<Vector4>();
            for (int i = 0; i + 1 < line.Length; i++)
                for (int k = 0; k < steps; k++)
                {
                    // A curve through all points.
                    Vector4 a = line[Mathf.Max(0, i - 1)], b = line[i], c = line[i + 1], d = line[Mathf.Min(line.Length - 1, i + 2)];
                    float t = k / (float)steps;
                    rings.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
                }
            rings.Add(line[line.Length - 1]);
            // Round ends.
            Vector4 first = rings[0], last = rings[rings.Count - 1];
            Vector3 back = ((Vector3)(first - rings[1])).normalized, on = ((Vector3)(last - rings[rings.Count - 2])).normalized;
            Vector4 End(Vector4 at, Vector3 way, float far, float thick) { Vector3 p = (Vector3)at + way * (at.w * far); return new Vector4(p.x, p.y, p.z, at.w * thick); }
            rings.Insert(0, End(first, back, 0.3f, 0.8f)); rings.Insert(0, End(first, back, 0.45f, 0.45f)); rings.Insert(0, End(first, back, 0.5f, 0f));
            rings.Add(End(last, on, 0.3f, 0.8f)); rings.Add(End(last, on, 0.45f, 0.45f)); rings.Add(End(last, on, 0.5f, 0f));

            var whole = ((Vector3)(last - first)).normalized;
            var other = Mathf.Abs(whole.y) > 0.7f ? Vector3.forward : Vector3.up;
            var points = new Vector3[rings.Count, sides];
            for (int r = 0; r < rings.Count; r++)
            {
                var way = ((Vector3)(rings[Mathf.Min(rings.Count - 1, r + 1)] - rings[Mathf.Max(0, r - 1)])).normalized;
                Vector3 side = Vector3.Cross(way, other).normalized, up = Vector3.Cross(side, way);
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    points[r, i] = (Vector3)rings[r] + (side * (Mathf.Cos(a) * flat.x) + up * (Mathf.Sin(a) * flat.y)) * rings[r].w;
                }
            }
            int from = Verts.Count;
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    if (rings[r].w > 0f) Tri(points[r, i], points[r + 1, i], points[r, j], color);
                    if (rings[r + 1].w > 0f) Tri(points[r, j], points[r + 1, i], points[r + 1, j], color);
                }
            return Smooth(from);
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
            if (_fine) { around = around * 3 / 2; if (thick > 0.15f) sides += 3; }
            int from = Verts.Count;
            for (int i = 0; i < around; i++)
                for (int j = 0; j < sides; j++)
                    Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), colors[i * colors.Length / around % colors.Length]);
            return Smooth(from);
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
            // Stones are rough and keep some edges; everything else is round.
            var kind = Skin ?? Surfaces.Of(color);
            bool stone = lumps > 0.095f && (kind == Surface.Rock || kind == Surface.Strata);
            float size = Mathf.Max(radius.x, Mathf.Max(radius.y, radius.z));
            if (detail > 0 && (stone || (_fine && size > 0.12f && detail < 2))) detail++;
            if (Simpler > 0 && detail > 0 && size < (Simpler == 1 ? 0.06f : 0.34f)) detail--;
            int from = Verts.Count;
            var keep = Skin;
            Skin = kind;
            for (int i = 0; i < IcoT.Length; i += 3)
                Split(IcoV[IcoT[i]].normalized, IcoV[IcoT[i + 1]].normalized, IcoV[IcoT[i + 2]].normalized, detail);
            Skin = keep;
            return Smooth(from, stone ? 38f : 180f);

            void Split(Vector3 a, Vector3 b, Vector3 c, int d)
            {
                if (d <= 0)
                {
                    int first = Colors.Count;
                    Tri(Point(a), Point(b), Point(c), color);
                    if (topColor.HasValue) { Colors[first] = Capped(a); Colors[first + 1] = Capped(b); Colors[first + 2] = Capped(c); }
                    return;
                }
                Vector3 ab = ((a + b) / 2f).normalized, bc = ((b + c) / 2f).normalized, ca = ((c + a) / 2f).normalized;
                Split(a, ab, ca, d - 1); Split(b, bc, ab, d - 1); Split(c, ca, bc, d - 1); Split(ab, bc, ca, d - 1);
            }

            // Snow or moss gets thinner towards an uneven edge.
            Color32 Capped(Vector3 n) => Color32.Lerp(color, topColor.Value, Mathf.InverseLerp(capAt - 0.16f, capAt + 0.12f, n.y + 0.1f * Mathf.Sin(n.x * 7f + n.z * 9f)));

            Vector3 Point(Vector3 n)
            {
                float k = 1f + lumps * (Mathf.Sin(n.x * 5.1f + 1f) * Mathf.Sin(n.y * 4.3f + 2f) + 0.6f * Mathf.Sin(n.z * 6.7f + n.x * 3f));
                if (stone) k += lumps * 0.8f * (Mathf.Abs(Mathf.Sin(n.x * 11f + n.y * 6f)) - Mathf.Abs(Mathf.Sin(n.z * 9.3f - n.y * 7.7f)));
                return centre + Vector3.Scale(n * k, radius);
            }
        }

        /// <summary>Copies another model in, already placed. Used to bake scenery into one mesh per slope piece.</summary>
        public void Append(LowPolyMesh other, Matrix4x4 m) { int at = 0; while (!Append(other, m, ref at, int.MaxValue)) { } }

        /// <summary>The same in small steps, so a big model never takes a whole picture's time. True when it is complete.</summary>
        public bool Append(LowPolyMesh other, Matrix4x4 m, ref int at, int most)
        {
            other.Weld();
            int total = other.Verts.Count, to = most > total - at ? total : at + most;
            for (int i = at; i < to; i++)
            {
                Verts.Add(m.MultiplyPoint3x4(other.Verts[i]));
                Normals.Add(m.MultiplyVector(other.Normals[i]).normalized);
                Colors.Add(other.Colors[i]);
                Skins.Add(other.Skins[i]);
            }
            at = to;
            if (to < total) return false;
            int first = Verts.Count - total;
            for (int i = 0; i < other._tris.Count; i++) _tris.Add(other._tris[i] + first);
            for (int i = 0; i < other._leaves.Count; i++) _leaves.Add(other._leaves[i] + first);
            return true;
        }

        /// <summary>Solid triangles first; leaves are a second part, because they need another material.</summary>
        public void WriteTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = Verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(Verts);
            mesh.SetNormals(Normals);
            mesh.SetColors(Colors);
            mesh.SetUVs(0, Skins);
            mesh.subMeshCount = _leaves.Count > 0 ? 2 : 1;
            mesh.SetTriangles(_tris, 0, false);
            if (_leaves.Count > 0) mesh.SetTriangles(_leaves, 1, false);
            mesh.RecalculateBounds();
        }

        public Mesh ToMesh(string name)
        {
            Weld();
            var m = new Mesh { name = name };
            WriteTo(m);
            // Straight to the graphics card, not when it is first seen.
            m.UploadMeshData(true);
            return m;
        }
    }
}
