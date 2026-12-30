using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Builds the mountain around the track in reusable pieces that are moved ahead of the rider.</summary>
    public sealed class SlopeView : MonoBehaviour
    {
        const float Length = 40f;
        const float RowStep = 2.5f;
        static readonly float[] Cols = { -36f, -25f, -17f, -11.5f, -7.6f, -5.6f, -3.4f, -1.15f, 1.15f, 3.4f, 5.6f, 7.6f, 11.5f, 17f, 25f, 36f };

        sealed class Piece { public GameObject Go; public Mesh Mesh; public int Index; }

        readonly List<Piece> _pieces = new List<Piece>();
        readonly Stack<Piece> _free = new Stack<Piece>();
        readonly LowPolyMesh _build = new LowPolyMesh();
        readonly List<float> _rows = new List<float>();
        readonly List<TrackItem> _gaps = new List<TrackItem>();
        LowPolyMesh[] _trees, _greens, _spires;
        LowPolyMesh _igloo, _liftPost, _cable;
        LowPolyMesh[] _gondolas;
        LowPolyMesh _rock, _cabin, _mossRock, _hut, _cactus, _clayRock;
        TrackPath _path;
        CourseGenerator _course;
        Material _material;
        int _next;
        float _seed;

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            _path = path; _course = course; _material = material;
            _trees = new[] { Models.PineTree(), Models.PineTree(4f), Models.PineTree(-5f) };
            _rock = new LowPolyMesh().Ball(Vector3.zero, new Vector3(1.2f, 0.9f, 1f), 1, Models.Rock, 0.16f, Models.Snow, 0.4f);
            _cabin = Models.Cabin();
            _igloo = Models.Igloo();
            _liftPost = Models.LiftPost();
            _cable = new LowPolyMesh().Box(Vector3.zero, new Vector3(0.07f, 0.07f, 1f), Models.Navy);
            _gondolas = new[] { Models.Gondola(0), Models.Gondola(1), Models.Gondola(2) };
            _greens = new[] { PlaceModels.RoundTree(false), PlaceModels.RoundTree(true), PlaceModels.GreenPine() };
            _mossRock = new LowPolyMesh().Ball(Vector3.zero, new Vector3(1.2f, 0.9f, 1f), 1, PlaceModels.Stone, 0.16f, PlaceModels.Grass, 0.5f);
            _hut = Models.Cabin(false);
            _cactus = PlaceModels.CactusPlant();
            _clayRock = new LowPolyMesh().Ball(Vector3.zero, new Vector3(1.2f, 0.9f, 1f), 1, PlaceModels.Clay, 0.16f, PlaceModels.Cream, 0.5f);
            _spires = new[] { PlaceModels.Spire(-36f, 3f, 1.8f, 1), PlaceModels.Spire(-36f, 7f, 2.3f, 2), PlaceModels.Spire(-36f, -3f, 2.8f, 4) };
        }

        public void Restart(int seed)
        {
            foreach (var p in _pieces) { p.Go.SetActive(false); _free.Push(p); }
            _pieces.Clear();
            _next = -1;
            _seed = seed % 1000 * 1.37f;
        }

        /// <summary>Adds missing pieces. During play at most one per frame, so there is never a stutter.</summary>
        public void Follow(float s, bool all)
        {
            while (_pieces.Count > 0 && (_pieces[0].Index + 1) * Length < s - 30f)
            {
                _pieces[0].Go.SetActive(false);
                _free.Push(_pieces[0]);
                _pieces.RemoveAt(0);
            }
            // Obstacles must already exist this far ahead, because gaps and cliffs are cut into the mesh.
            while ((_next + 1) * Length < s + Tuning.ViewAhead - 30f)
            {
                Build(_next++);
                if (!all) break;
            }
        }

        void Build(int index)
        {
            Piece piece;
            if (_free.Count > 0) piece = _free.Pop();
            else
            {
                var go = new GameObject("Slope");
                go.transform.SetParent(transform, false);
                piece = new Piece { Go = go, Mesh = new Mesh { name = "Slope" } };
                piece.Mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            }
            piece.Index = index;
            _pieces.Add(piece);

            float s0 = index * Length, s1 = s0 + Length;
            var origin = _path.At(s0).Pos;
            _build.Clear();
            _build.At = Matrix4x4.Translate(-origin);
            AddGround(s0, s1);
            AddScenery(index, s0, s1, origin);
            _build.WriteTo(piece.Mesh);
            piece.Go.transform.position = origin;
            piece.Go.SetActive(true);
        }

        // ---- What the ground is like at one distance ----

        const float LandingLength = 12f;      // ground comes back this far before a glide ends
        const float BlendLength = 14f;

        struct Ground
        {
            public float S;
            public PlaceKind Place, Other;
            public float Blend;               // how much of Other is mixed in, 0 to 0.5
            public bool Ice;                  // a frozen lake
            public bool Hole, Open;           // a gap in the track; a glide over the canyon
        }

        Ground At(float s)
        {
            var g = new Ground { S = s, Hole = InGap(s), Ice = _course.IsIce(s) };
            Span span = null, near = null;
            float edge = 0f;
            var spans = _course.Spans;
            for (int i = 0; i < spans.Count; i++)
            {
                if (s >= spans[i].End && i + 1 < spans.Count) continue;
                span = spans[i];
                if (i > 0 && s - span.Start < BlendLength) { near = spans[i - 1]; edge = s - span.Start; }
                else if (i + 1 < spans.Count && span.End - s < BlendLength) { near = spans[i + 1]; edge = span.End - s; }
                break;
            }
            g.Place = g.Other = span.Place;
            g.Open = span.Ride == RideKind.Kite && s > span.Start && s < span.End - LandingLength;
            // On the landing strip of the last glide the next place already begins.
            if (span.Ride == RideKind.Kite && !g.Open && near != null && s > span.Start + 1f) { g.Place = near.Place; g.Other = near.Place; return g; }
            if (near != null && near.Place != span.Place && near.Ride != RideKind.Kite && !g.Open)
            {
                g.Other = near.Place;
                g.Blend = 0.5f * (1f - Mathf.SmoothStep(0f, 1f, edge / BlendLength));
            }
            return g;
        }

        void AddGround(float s0, float s1)
        {
            _gaps.Clear();
            foreach (var it in _course.Items)
                if (it.Kind == ItemKind.Gap && it.S + it.HalfLength > s0 && it.S - it.HalfLength < s1) _gaps.Add(it);

            _rows.Clear();
            for (float s = s0; s < s1 + 0.01f; s += RowStep) _rows.Add(s);
            foreach (var g in _gaps) AddEdges(g.S - g.HalfLength, g.S + g.HalfLength, s0, s1);
            foreach (var span in _course.Spans)
                if (span.Ride == RideKind.Kite) AddEdges(span.Start, span.End - LandingLength, s0, s1);
            _rows.Sort();

            var f0 = _path.At(_rows[0]);
            var g0 = At(_rows[0]);
            for (int r = 0; r + 1 < _rows.Count; r++)
            {
                float a = _rows[r], b = _rows[r + 1];
                var f1 = _path.At(b);
                var g1 = At(b);
                bool wall = b - a < 0.05f;
                var mid = At((a + b) * 0.5f);
                for (int c = 0; c + 1 < Cols.Length; c++)
                {
                    float xa = Cols[c], xb = Cols[c + 1];
                    float h00 = Height(c, g0), h01 = Height(c + 1, g0), h10 = Height(c, g1), h11 = Height(c + 1, g1);
                    Vector3 p00 = f0.Point(xa, h00), p01 = f0.Point(xb, h01), p10 = f1.Point(xa, h10), p11 = f1.Point(xb, h11);
                    bool inner = Mathf.Abs((xa + xb) * 0.5f) < 9f;
                    if (wall && (g0.Hole != g1.Hole || g0.Open != g1.Open))
                    {
                        // The face of a cliff gets darker towards the bottom, which makes the drop easy to see.
                        var place = g0.Open || g0.Hole ? g1.Place : g0.Place;
                        Color32 lip, deep;
                        CliffColors(place, c, out lip, out deep);
                        bool falls = g1.Hole || g1.Open;
                        _build.Quad(p00, p10, p11, p01, falls ? lip : deep, falls ? deep : lip);
                        continue;
                    }
                    if (mid.Hole && inner) { CliffColors(mid.Place, c, out _, out var bottom); _build.Quad(p00, p10, p11, p01, bottom); continue; }
                    if (((c + (int)(a / RowStep)) & 1) == 0)
                    {
                        Face(p00, p10, p11, c, a, mid, (h00 + h10 + h11) / 3f); Face(p00, p11, p01, c, a, mid, (h00 + h11 + h01) / 3f);
                    }
                    else
                    {
                        Face(p00, p10, p01, c, a, mid, (h00 + h10 + h01) / 3f); Face(p01, p10, p11, c, a, mid, (h01 + h10 + h11) / 3f);
                    }
                }
                f0 = f1;
                g0 = g1;
            }
        }

        static void CliffColors(PlaceKind place, int c, out Color32 lip, out Color32 deep)
        {
            bool even = (c & 1) == 0;
            switch (place)
            {
                case PlaceKind.River: lip = even ? PlaceModels.Foam : PlaceModels.WaterLight; deep = PlaceModels.WaterDeep; break;
                case PlaceKind.Canyon: lip = even ? PlaceModels.ClayLight : PlaceModels.Clay; deep = Models.C(0x5E2A1C); break;
                default: lip = even ? Models.Ice : Models.C(0xA5E2F8); deep = Models.IceDark; break;
            }
        }

        void AddEdges(float a, float b, float s0, float s1) { AddRow(a, s0, s1); AddRow(a + 0.02f, s0, s1); AddRow(b - 0.02f, s0, s1); AddRow(b, s0, s1); }

        void AddRow(float s, float s0, float s1) { if (s > s0 && s < s1) _rows.Add(s); }

        void Face(Vector3 a, Vector3 b, Vector3 c, int col, float s, in Ground g, float height)
        {
            float up = Vector3.Cross(b - a, c - a).normalized.y;
            var color = g.Ice && g.Place == PlaceKind.Snow && col >= 4 && col <= 10 ? IceColor(col, s) : ColorOf(g.Place, col, s, up, height, g.Open);
            if (g.Blend > 0f) color = Color32.Lerp(color, ColorOf(g.Other, col, s, up, height, g.Open), g.Blend);
            _build.Tri(a, b, c, color);
        }

        /// <summary>Blue ice with bright scratches and a few darker, deeper spots.</summary>
        static Color32 IceColor(int col, float s)
        {
            if (col == 4 || col == 10) return Models.C(0xD8F1FD);
            int hash = ((int)Mathf.Floor(s / RowStep) * 73856093 ^ col * 19349663) & 15;
            return hash == 0 ? Models.C(0xC4EEFE, 200) : hash == 1 ? Models.C(0x79CBF0, 215) : (hash & 1) == 0 ? Models.C(0x90D8F6, 205) : Models.C(0x8AD4F5, 205);
        }

        static Color32 ColorOf(PlaceKind place, int col, float s, float up, float height, bool open)
        {
            bool track = col >= 5 && col <= 9 && !open;
            // Soft stripes across the track make the speed easy to feel.
            bool stripe = ((int)Mathf.Floor(s / 5f) & 1) == 0;
            switch (place)
            {
                case PlaceKind.River:
                    if (track)
                    {
                        int hash = ((int)Mathf.Floor(s / RowStep) * 73856093 ^ col * 19349663) & 15;
                        return hash == 0 ? PlaceModels.Foam : hash < 4 ? Models.C(0x66D2EE, 215) : stripe ? PlaceModels.Water : PlaceModels.WaterLight;
                    }
                    if (col == 4 || col == 10) return PlaceModels.Shore;
                    return up < 0.62f ? PlaceModels.Stone : up < 0.82f ? PlaceModels.GrassDark : PlaceModels.Grass;
                case PlaceKind.Canyon:
                    if (track) return stripe ? PlaceModels.Sand : PlaceModels.SandDark;
                    if (open && col >= 6 && col <= 8) return Models.C(0x3FA3C4, 200);      // the river far below
                    return up < 0.8f ? PlaceModels.Strata(height) : height < -20f ? Models.C(0xC98A55) : PlaceModels.Sand;
                default:
                    if (track) return stripe ? Models.Snow : Models.C(0xE9F1FD);
                    return up < 0.62f ? Models.Rock : up < 0.8f ? Models.C(0xCFDFF5) : Models.SnowWarm;
            }
        }

        bool InGap(float s)
        {
            foreach (var g in _gaps) if (Mathf.Abs(s - g.S) < g.HalfLength - 0.01f) return true;
            return false;
        }

        float Height(int col, in Ground g)
        {
            float x = Cols[col], ax = Mathf.Abs(x), h;
            if (g.Open) return CanyonHeight(x, g.S, col, true);
            if (ax < 5.7f) h = 0f;
            else
            {
                h = SideHeight(g.Place, x, g.S, col);
                if (g.Blend > 0f) h = Mathf.Lerp(h, SideHeight(g.Other, x, g.S, col), g.Blend);
            }
            if (g.Hole)
            {
                if (ax < 8f) return -9f;
                if (ax < 12f) return h - 4f;
            }
            return h;
        }

        float SideHeight(PlaceKind place, float x, float s, int col)
        {
            if (place == PlaceKind.Canyon) return CanyonHeight(x, s, col, false);
            float ax = Mathf.Abs(x), side = x < 0 ? -1f : 1f;
            bool river = place == PlaceKind.River;
            if (ax < 8f && !river && _course.IsIce(s)) return 0.14f;
            if (ax < 8f) return river ? 0.55f + 0.2f * Noise(s * 0.21f + col * 7f) : 0.75f + 0.35f * Noise(s * 0.21f + col * 7f);
            // Hills on one side and sometimes an open valley on the other.
            float open = Mathf.PerlinNoise(s / 170f + _seed, side * 7.7f + 20f) * 2.3f - 0.75f;
            float out01 = (ax - 7.6f) / 28f;
            float rise = 0.9f + open * (out01 * 7f + out01 * out01 * (river ? 8f : 13f));
            return rise + (0.8f + out01 * (river ? 3f : 4.5f)) * Noise(s * 0.13f + col * 13.7f);
        }

        /// <summary>A narrow ridge between high walls, or only the deep valley while gliding.</summary>
        float CanyonHeight(float x, float s, int col, bool open)
        {
            float ax = Mathf.Abs(x), n = Noise(s * 0.11f + col * 9.1f);
            if (ax > 30f) return 19f + n * 9f;
            if (ax > 20f) return -4f + n * 7f;
            if (ax > 14f) return -30f + n * 3f;
            if (open) return -36f + (ax < 4f ? -1f : n * 1.5f);
            return ax < 8f ? -0.35f + 0.25f * n : -7f + n * 2f;
        }

        float Noise(float t) => Mathf.PerlinNoise(t + 100f, _seed + 0.37f) * 2f - 1f;

        float SurfaceHeight(float x, float s)
        {
            float r = Mathf.Floor(s / RowStep) * RowStep, t = (s - r) / RowStep;
            Ground g0 = At(r), g1 = At(r + RowStep);
            for (int c = 0; c + 1 < Cols.Length; c++)
                if (x <= Cols[c + 1])
                {
                    float k = (x - Cols[c]) / (Cols[c + 1] - Cols[c]);
                    return Mathf.Lerp(Mathf.Lerp(Height(c, g0), Height(c + 1, g0), k), Mathf.Lerp(Height(c, g1), Height(c + 1, g1), k), t);
                }
            return 0f;
        }

        void AddScenery(int index, float s0, float s1, Vector3 origin)
        {
            var rng = new System.Random(index * 7919 + (int)(_seed * 100f));
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            int cabinSide = rng.NextDouble() < 0.22 ? (rng.Next(2) * 2 - 1) : 0;
            float cabinS = R(s0 + 8f, s1 - 8f);
            var home = At(cabinS);
            if (home.Place == PlaceKind.Canyon || home.Blend > 0f || NearGap(cabinS, 5f)) cabinSide = 0;
            if (cabinSide != 0) Put(home.Place == PlaceKind.River ? _hut : (index * 31 + (int)_seed) % 3 == 0 ? _igloo : _cabin, cabinS, 13.5f * cabinSide, R(-25f, 25f) - 60f * cabinSide, 1.15f, -0.5f);

            AddLift(index, s0, origin);

            for (int i = 0; i < 24; i++)
            {
                float s = R(s0, s1), side = rng.Next(2) * 2 - 1;
                float x = side * (i < 9 ? R(8f, 12.5f) : R(12f, 33f)), turn = R(0f, 360f), size = R(0f, 1f);
                int pick = rng.Next(3);
                if (NearGap(s, 1.5f) || NearCliff(s) || (cabinSide == side && Mathf.Abs(s - cabinS) < 6f && Mathf.Abs(x) < 19f)) continue;
                var g = At(s);
                var place = size < g.Blend ? g.Other : g.Place;
                if (place == PlaceKind.Snow && x > 13f && x < 19f && Lift(index)) continue;
                bool rock = i % 6 == 5;
                if (place == PlaceKind.Canyon)
                {
                    // Rock towers in the valley, cactus on the walls.
                    if (i < 3) PutAt(_spires[pick], s, side * R(12.5f, 17f), turn, 1f, 0f);
                    else if (i > 8 && Mathf.Abs(x) > 27f) Put(rock ? _clayRock : _cactus, s, x, turn, 1.2f + size * 1.4f, -0.2f);
                }
                else if (place == PlaceKind.River) Put(rock ? _mossRock : _greens[pick], s, x, turn, rock ? 0.6f + size : 1.2f + size * 1.1f, -0.15f);
                else Put(rock ? _rock : _trees[pick], s, x, turn, rock ? 0.7f + size : 1.15f + size * 1.15f, rock ? 0.1f : -0.15f);
            }

            void Put(LowPolyMesh model, float s, float x, float turn, float scale, float sink) => PutAt(model, s, x, turn, scale, SurfaceHeight(x, s) + sink);

            void PutAt(LowPolyMesh model, float s, float x, float turn, float scale, float height)
            {
                var f = _path.At(s);
                // Trees stand straight up, not at right angles to the slope.
                var pos = f.Point(x, height) - origin;
                var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.Fwd, Vector3.up)) * Quaternion.Euler(0, turn, 0);
                _build.Append(model, Matrix4x4.TRS(pos, rot, Vector3.one * scale));
            }
        }

        /// <summary>The ski lift runs beside the slope for a while, then turns away.</summary>
        bool Lift(int index)
        {
            float s = index * Length + 20f;
            if (s < 0f || Mathf.PerlinNoise(index * 0.17f + _seed, 3.3f) < 0.47f) return false;
            var g = At(s);
            return g.Place == PlaceKind.Snow && g.Blend <= 0f && !g.Open;
        }

        void AddLift(int index, float s0, Vector3 origin)
        {
            if (!Lift(index)) return;
            const float x = 16f;
            var here = Post(s0 + 20f);
            _build.Append(_liftPost, Matrix4x4.TRS(here, Turn(s0 + 20f), Vector3.one));
            if (!Lift(index - 1)) return;
            var before = Post(s0 - 20f);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 up = Vector3.up * (Models.LiftHeight - 0.05f);
                Vector3 a = before + up + Turn(s0 - 20f) * new Vector3(1.6f * k, 0, 0), b = here + up + Turn(s0 + 20f) * new Vector3(1.6f * k, 0, 0), sag = Vector3.down * 0.7f, mid = (a + b) * 0.5f + sag;
                Cable(a, mid);
                Cable(mid, b);
                _build.Append(_gondolas[((index * 2 + k) % 3 + 3) % 3], Matrix4x4.TRS(mid, Turn(s0), Vector3.one * 1.1f));
            }

            Vector3 Post(float s) => _path.At(s).Point(x, SurfaceHeight(x, s)) - origin;
            Quaternion Turn(float s) => Quaternion.LookRotation(Vector3.ProjectOnPlane(_path.At(s).Fwd, Vector3.up));
            void Cable(Vector3 a, Vector3 b) => _build.Append(_cable, Matrix4x4.TRS((a + b) * 0.5f, Quaternion.LookRotation(b - a), new Vector3(1, 1, (b - a).magnitude)));
        }

        bool NearCliff(float s)
        {
            foreach (var span in _course.Spans)
                if (span.Ride == RideKind.Kite && (Mathf.Abs(s - span.Start) < 3f || Mathf.Abs(s - span.End + LandingLength) < 3f)) return true;
            return false;
        }

        bool NearGap(float s, float margin)
        {
            foreach (var g in _gaps) if (Mathf.Abs(s - g.S) < g.HalfLength + margin) return true;
            return false;
        }
    }
}
