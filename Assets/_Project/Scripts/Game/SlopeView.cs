using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Builds the mountain around the track in reusable pieces that are moved ahead of the rider.</summary>
    public sealed class SlopeView : MonoBehaviour
    {
        const float Length = 40f;
        const float RowStep = 2f;
        static readonly float[] Cols = { -36f, -25f, -17f, -11.5f, -7.6f, -5.6f, -3.4f, -1.15f, 1.15f, 3.4f, 5.6f, 7.6f, 11.5f, 17f, 25f, 36f };

        sealed class Piece { public GameObject Go; public Mesh Mesh; public int Index; }

        readonly List<Piece> _pieces = new List<Piece>();
        readonly Stack<Piece> _free = new Stack<Piece>();
        readonly LowPolyMesh _build = new LowPolyMesh();
        readonly List<float> _rows = new List<float>();
        readonly List<TrackItem> _gaps = new List<TrackItem>();
        /// <summary>What stands beside the track in one world.</summary>
        sealed class Props { public LowPolyMesh[] Near; public LowPolyMesh Rock; public LowPolyMesh[] Homes; public float Size = 1.2f; }

        readonly Props[] _props = new Props[Places.Count];
        LowPolyMesh[] _spires, _houses, _islands, _towers, _crystals;
        LowPolyMesh _oasis, _goat, _sheep, _bush;
        LowPolyMesh[] _streetTrees, _mushrooms, _neonPalms;
        LowPolyMesh _liftPost, _cable, _cactus, _clayRock, _lamp, _cloud, _stalactite;
        LowPolyMesh[] _gondolas, _grass;
        TrackPath _path;
        CourseGenerator _course;
        Material _material;
        int _next;
        float _seed;

        /// <summary>Called for every group of animals that lives on a new piece.</summary>
        public System.Action<Herd> Settled;
        /// <summary>For the pictures of the tests.</summary>
        public float LastHome { get; private set; }

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            Surfaces.Of(default);
            _path = path; _course = course; _material = material;
            // Things beside the track are many and further away, so they get fewer triangles.
            LowPolyMesh.FineByDefault = false;
            LowPolyMesh Stone(Color32 c, Color32 top, float cap) => new LowPolyMesh().Ball(Vector3.zero, new Vector3(1.2f, 0.9f, 1f), 1, c, 0.16f, top, cap);
            _props[(int)PlaceKind.Snow] = new Props { Near = new[] { Models.PineTree(), Models.PineTree(4f), Models.PineTree(-5f), Models.PineTree(2f), SceneryModels.FrostTree() }, Rock = Stone(Models.Rock, Models.Snow, 0.4f), Homes = new[] { SceneryModels.IglooVillage(), SceneryModels.Igloo(), SceneryModels.IglooVillage(), Models.Cabin() } };
            _props[(int)PlaceKind.Dunes] = new Props { Near = new[] { WorldModels.Palm(7f), SceneryModels.Acacia(), PlaceModels.CactusPlant(), WorldModels.Palm(-5f) }, Rock = Stone(Models.C(0xC98F4E), Models.C(0xF6D592), 0.5f), Homes = new[] { WorldModels.Tent(), WorldModels.Ruin(), WorldModels.Tent() } };
            _props[(int)PlaceKind.Volcano] = new Props { Near = new[] { SceneryModels.EmberTree(0), WorldModels.Basalt(), SceneryModels.Obsidian(0), SceneryModels.EmberTree(1), WorldModels.BurntTree(), SceneryModels.Obsidian(1) }, Rock = Stone(Models.C(0x4E3D4B), Models.C(0x7A6470), 0.5f), Homes = new[] { SceneryModels.Crater() } };
            _props[(int)PlaceKind.Town] = new Props { Near = new[] { PlaceModels.RoundTree(false), PlaceModels.RoundTree(true), PlaceModels.RoundTree(false) }, Rock = PlaceModels.RoundTree(true) };
            _props[(int)PlaceKind.Jungle] = new Props { Near = new[] { WorldModels.JungleTree(0), WorldModels.JungleTree(1), WorldModels.Palm(6f), SceneryModels.Banana(), SceneryModels.FlowerBush(Models.C(0x2A6A34), Models.C(0x7CBC4E), Models.C(0xF0508C)) }, Rock = Stone(PlaceModels.Stone, PlaceModels.Grass, 0.5f), Homes = new[] { Models.Cabin(false) } };
            _props[(int)PlaceKind.Sky] = new Props { Near = new[] { WorldModels.BlossomTree(true) }, Rock = Stone(Models.White, Models.White, 0.5f) };
            _liftPost = Models.LiftPost();
            _cable = new LowPolyMesh().Box(Vector3.zero, new Vector3(0.07f, 0.07f, 1f), Models.Navy);
            _gondolas = new[] { Models.Gondola(0), Models.Gondola(1), Models.Gondola(2) };
            _oasis = SceneryModels.Oasis();
            _streetTrees = new[] { SceneryModels.StreetTree(0), SceneryModels.StreetTree(1), SceneryModels.StreetTree(2) };
            LowPolyMesh.Simpler = 2; _mushrooms = new[] { SceneryModels.GlowMushrooms(0), SceneryModels.GlowMushrooms(1) }; LowPolyMesh.Simpler = 0;
            _neonPalms = new[] { SceneryModels.NeonPalm(0), SceneryModels.NeonPalm(1) };
            _goat = AnimalModels.Of(AnimalKind.Goat, true).Still(); _sheep = AnimalModels.Of(AnimalKind.Sheep, true).Still();
            _bush = SceneryModels.FlowerBush(Models.C(0x4C8A3C), Models.C(0xA6D46A), Models.C(0xFF7AB8));
            _cactus = PlaceModels.CactusPlant();
            _clayRock = Stone(PlaceModels.Clay, PlaceModels.Cream, 0.5f);
            _spires = new[] { PlaceModels.Spire(-36f, 3f, 1.8f, 1), PlaceModels.Spire(-36f, 7f, 2.3f, 2), PlaceModels.Spire(-36f, -3f, 2.8f, 4) };
            _houses = new[] { WorldModels.House(0), WorldModels.House(1), WorldModels.House(2), WorldModels.House(3) };
            _lamp = WorldModels.StreetLamp();
            _islands = new[] { WorldModels.FloatingIsland(0), WorldModels.FloatingIsland(1), WorldModels.FloatingIsland(2) };
            _cloud = WorldModels.Cloud();
            _towers = new[] { WorldModels.Tower(0), WorldModels.Tower(1), WorldModels.Tower(2), WorldModels.Tower(3) };
            _crystals = new[] { WorldModels.CaveCrystals(0), WorldModels.CaveCrystals(1), WorldModels.CaveCrystals(2) };
            _stalactite = WorldModels.Stalactite();
            _grass = new[] { PlaceModels.Tuft(Models.C(0x2F6A30), Models.C(0x8CC052)), PlaceModels.Tuft(Models.C(0x9A7A44), Models.C(0xD9BE78)), PlaceModels.Tuft(Models.C(0x4C8A3C), Models.C(0xB4DC78)) };
            LowPolyMesh.FineByDefault = true;

            // Made as small as possible now. At their first use it would cost time, just when a new world begins.
            var all = new HashSet<LowPolyMesh> { _oasis, _goat, _sheep, _bush, _liftPost, _cable, _cactus, _clayRock, _lamp, _cloud, _stalactite };
            foreach (var set in new[] { _gondolas, _spires, _houses, _islands, _towers, _crystals, _grass, _streetTrees, _mushrooms, _neonPalms }) all.UnionWith(set);
            foreach (var p in _props) if (p != null) { all.UnionWith(p.Near); if (p.Rock != null) all.Add(p.Rock); if (p.Homes != null) all.UnionWith(p.Homes); }
            System.Threading.Tasks.Parallel.ForEach(all, m => m.Weld());
        }

        public void Restart(int seed)
        {
            foreach (var p in _pieces) { p.Go.SetActive(false); _free.Push(p); }
            _pieces.Clear();
            _work = null;
            _next = -1;
            _seed = seed % 1000 * 1.37f;
        }

        IEnumerator<bool> _work;              // the piece that is being built now
        readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
        const double Budget = 0.6;            // milliseconds a frame

        /// <summary>Adds missing pieces. During play a piece is built little by little over many frames, so there is never a stutter.</summary>
        public void Follow(float s, bool all)
        {
            while (_pieces.Count > 0 && (_pieces[0].Index + 1) * Length < s - 30f)
            {
                _pieces[0].Go.SetActive(false);
                _free.Push(_pieces[0]);
                _pieces.RemoveAt(0);
            }
            // Obstacles must already exist this far ahead, because gaps and cliffs are cut into the mesh.
            _clock.Restart();
            while (_work != null || (_next + 1) * Length < s + Tuning.ViewAhead - 30f)
            {
                if (_work == null) _work = Build(_next++);
                if (!_work.MoveNext()) _work = null;
                // Very fast riders must never catch up with the end of the slope.
                bool late = _next * Length < s + Tuning.ViewAhead - 75f;
                if (!all && !late && _clock.Elapsed.TotalMilliseconds > Budget) break;
            }
        }

        float _s0;                            // where the piece that is being built starts
        /// <summary>Asked again for everything, because the world may move while a piece is being built.</summary>
        Vector3 Origin => _path.At(_s0).Pos;

        IEnumerator<bool> Build(int index)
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
                go.AddComponent<MeshRenderer>();
            }
            piece.Index = index;
            _pieces.Add(piece);

            float s0 = index * Length, s1 = s0 + Length;
            _s0 = s0;
            _build.Clear();
            for (var part = AddGround(s0, s1); part.MoveNext();) yield return true;
            AddRoof(s0, s1);
            yield return true;
            _models.Clear();
            for (var part = AddScenery(index, s0, s1); part.MoveNext();) yield return true;
            foreach (var (model, place) in _models)
            {
                int at = 0;
                while (!_build.Append(model, place, ref at, 250)) yield return true;
                yield return true;
            }
            Timing.Mark("slope");
            _build.WriteTo(piece.Mesh);
            Timing.Mark("slope to card");
            Surfaces.Dress(piece.Go.GetComponent<MeshRenderer>(), piece.Mesh, _material);
            piece.Go.transform.position = Origin;
            piece.Go.SetActive(true);
        }

        // ---- What the ground is like at one distance ----

        const float LandingLength = 12f;      // ground comes back this far before a glide ends
        const float BlendLength = 26f;

        struct Ground
        {
            public float S;
            public PlaceKind Place, Other;
            public float Blend;               // how much of Other is mixed in, 0 to 0.5
            public bool Ice;                  // a frozen lake
            public float Bank;                // how far the walls of the ice cave are curved up
            public bool Hole, Open;           // a gap in the track; a glide over the canyon
        }

        Ground At(float s)
        {
            var g = new Ground { S = s, Hole = InGap(s), Ice = _course.IsIce(s), Bank = _course.BankAmount(s) };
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

        const int Faces = 15;
        readonly List<Ground> _grounds = new List<Ground>();
        readonly List<TrackFrame> _frames = new List<TrackFrame>();
        readonly List<float[]> _heights = new List<float[]>();
        // The last row of vertices of every strip, to join the next row to.
        readonly int[] _left = new int[Faces], _right = new int[Faces];
        readonly Surface[] _was = new Surface[Faces];

        IEnumerator<bool> AddGround(float s0, float s1)
        {
            _gaps.Clear();
            foreach (var it in _course.Items)
                if (it.Kind == ItemKind.Gap && it.S + it.HalfLength > s0 && it.S - it.HalfLength < s1) _gaps.Add(it);

            _rows.Clear();
            for (float s = s0; s < s1 + 0.01f; s += RowStep) _rows.Add(s);
            foreach (var g in _gaps) AddEdges(g.S - g.HalfLength, g.S + g.HalfLength, s0, s1);
            foreach (var span in _course.Spans)
                if (span.Ride == RideKind.Kite) AddEdges(span.Start, span.End - LandingLength, s0, s1);
            // One row more at both ends, only to know which way the ground is sloping there.
            _rows.Add(s0 - RowStep); _rows.Add(s1 + RowStep);
            _rows.Sort();

            int n = _rows.Count;
            _grounds.Clear(); _frames.Clear();
            for (int r = 0; r < n; r++)
            {
                var ground = At(_rows[r]);
                var frame = _path.At(_rows[r]);
                frame.Pos -= Origin;
                _grounds.Add(ground); _frames.Add(frame);
                if (_heights.Count <= r) _heights.Add(new float[Faces + 1]);
                for (int c = 0; c <= Faces; c++) _heights[r][c] = Height(c, ground);
                if (r % 6 == 5) yield return true;
            }

            for (int c = 0; c < Faces; c++) _left[c] = -1;
            for (int r = 1; r + 2 < n; r++)
            {
                float a = _rows[r], b = _rows[r + 1];
                Ground g0 = _grounds[r], g1 = _grounds[r + 1], mid = At((a + b) * 0.5f);
                float waves0 = Waves.Amount(_course, a), waves1 = Waves.Amount(_course, b);
                bool wall = b - a < 0.05f && (g0.Hole != g1.Hole || g0.Open != g1.Open);
                for (int c = 0; c < Faces; c++)
                {
                    bool inner = Mathf.Abs((Cols[c] + Cols[c + 1]) * 0.5f) < 9f;
                    if (wall || (mid.Hole && inner))
                    {
                        float[] h0 = _heights[r], h1 = _heights[r + 1];
                        Vector3 p00 = _frames[r].Point(Cols[c], h0[c]), p01 = _frames[r].Point(Cols[c + 1], h0[c + 1]), p10 = _frames[r + 1].Point(Cols[c], h1[c]), p11 = _frames[r + 1].Point(Cols[c + 1], h1[c + 1]);
                        // The face of a cliff gets darker towards the bottom, which makes the drop easy to see.
                        var place = !wall ? mid.Place : g0.Open || g0.Hole ? g1.Place : g0.Place;
                        CliffColors(place, c, out var lip, out var deep);
                        bool falls = g1.Hole || g1.Open;
                        _build.Skin = CliffSurface(place);
                        if (wall) _build.Quad(p00, p10, p11, p01, falls ? lip : deep, falls ? deep : lip); else _build.Quad(p00, p10, p11, p01, deep);
                        _build.Skin = null;
                        _left[c] = -1;
                        continue;
                    }
                    var kind = SurfaceOf(mid, c);
                    if (kind == Surface.River) { AddRiver(r, c, s0, mid, waves0, waves1); _left[c] = -1; continue; }
                    if (_left[c] < 0 || _was[c] != kind) { _left[c] = GroundVertex(r, c, c, kind, s0, mid); _right[c] = GroundVertex(r, c + 1, c, kind, s0, mid); _was[c] = kind; }
                    int l = GroundVertex(r + 1, c, c, kind, s0, mid), k = GroundVertex(r + 1, c + 1, c, kind, s0, mid);
                    if (((c + (int)(a / RowStep)) & 1) == 0) { _build.Face(_left[c], l, k); _build.Face(_left[c], k, _right[c]); }
                    else { _build.Face(_left[c], l, _right[c]); _build.Face(_right[c], l, k); }
                    _left[c] = l; _right[c] = k;
                }
                if (r % 3 == 2) yield return true;
            }
        }

        /// <summary>One corner of the ground, on edge <paramref name="v"/>, as a part of strip <paramref name="c"/>.</summary>
        int GroundVertex(int r, int v, int c, Surface kind, float s0, in Ground cell)
        {
            Corner(r, v, c, kind, cell, out var pos, out var normal, out var color);
            return _build.Vertex(pos, normal, color, new Vector4(Cols[v], _heights[r][v], _rows[r] - s0, (float)kind));
        }

        const int Fine = 2;
        readonly int[] _net = new int[(Fine + 1) * (Fine + 1)];

        /// <summary>Water needs a finer net, or the waves would have corners.</summary>
        void AddRiver(int r, int c, float s0, in Ground cell, float waves0, float waves1)
        {
            Corner(r, c, c, Surface.River, cell, out var p00, out var n00, out var c00); Corner(r, c + 1, c, Surface.River, cell, out var p01, out var n01, out var c01);
            Corner(r + 1, c, c, Surface.River, cell, out var p10, out var n10, out var c10); Corner(r + 1, c + 1, c, Surface.River, cell, out var p11, out var n11, out var c11);
            for (int i = 0; i <= Fine; i++)
                for (int j = 0; j <= Fine; j++)
                {
                    float u = i / (float)Fine, v = j / (float)Fine;
                    _net[i * (Fine + 1) + j] = _build.Vertex(Vector3.Lerp(Vector3.Lerp(p00, p01, v), Vector3.Lerp(p10, p11, v), u), Vector3.Lerp(Vector3.Lerp(n00, n01, v), Vector3.Lerp(n10, n11, v), u).normalized,
                        Color32.Lerp(Color32.Lerp(c00, c01, v), Color32.Lerp(c10, c11, v), u),
                        new Vector4(Mathf.Lerp(Cols[c], Cols[c + 1], v), Mathf.Lerp(waves0, waves1, u), Mathf.Lerp(_rows[r], _rows[r + 1], u) - s0, (float)Surface.River));
                }
            for (int i = 0; i < Fine; i++)
                for (int j = 0; j < Fine; j++)
                {
                    int a = i * (Fine + 1) + j, b = a + Fine + 1;
                    _build.Face(_net[a], _net[b], _net[b + 1]); _build.Face(_net[a], _net[b + 1], _net[a + 1]);
                }
        }

        void Corner(int r, int v, int c, Surface kind, in Ground cell, out Vector3 pos, out Vector3 normal, out Color32 color)
        {
            var g = _grounds[r];
            float s = _rows[r];
            float[] h = _heights[r];
            // How steep it is across and along the track, never over the edge of a cliff.
            int v0 = Mathf.Max(0, v - 1), v1 = Mathf.Min(Faces, v + 1), r0 = _rows[r] - _rows[r - 1] > 0.05f ? r - 1 : r, r1 = _rows[r + 1] - _rows[r] > 0.05f ? r + 1 : r;
            float across = (h[v1] - h[v0]) / (Cols[v1] - Cols[v0]), along = r1 > r0 ? (_heights[r1][v] - _heights[r0][v]) / (_rows[r1] - _rows[r0]) : 0f;
            var f = _frames[r];
            normal = (f.Up - f.Right * across - f.Fwd * along).normalized;

            // Two neighbouring strips of the same kind share their colour at the edge between them.
            color = StripColor(g, cell, c, s, normal.y, h[v]);
            int other = v == c ? c - 1 : c + 1;
            if (other >= 0 && other < Faces && SurfaceOf(cell, other) == kind && IsTrack(cell, c) == IsTrack(cell, other)) color = Color32.Lerp(color, StripColor(g, cell, other, s, normal.y, h[v]), 0.5f);
            pos = f.Point(Cols[v], h[v]);
        }

        static bool IsTrack(in Ground g, int col) => col >= 5 && col <= 9 && !g.Open;

        static Color32 StripColor(in Ground g, in Ground cell, int col, float s, float up, float height)
        {
            var color = cell.Ice && cell.Place == PlaceKind.Snow && col >= 4 && col <= 10 ? IceColor(col, s) : ColorOf(cell.Place, col, s, up, height, cell.Open);
            return g.Blend > 0f && g.Place == cell.Place ? Color32.Lerp(color, ColorOf(g.Other, col, s, up, height, cell.Open), g.Blend) : color;
        }

        static Surface CliffSurface(PlaceKind place)
        {
            switch (place)
            {
                case PlaceKind.Snow: case PlaceKind.IceCave: return Surface.Ice;
                case PlaceKind.Canyon: return Surface.Strata;
                case PlaceKind.City: return Surface.Facade;
                case PlaceKind.Dunes: return Surface.Earth;
                case PlaceKind.Jungle: return Surface.Water;
                default: return Surface.Rock;
            }
        }

        static Surface SurfaceOf(in Ground g, int col)
        {
            bool track = IsTrack(g, col);
            switch (g.Place)
            {
                case PlaceKind.Dunes: return Surface.Earth;
                // A river of lava on both sides, and streams that come down the slopes.
                case PlaceKind.Volcano: return col == 4 || col == 10 || (Mathf.Abs(col - 7) > 3 && (((int)Mathf.Floor(g.S / 10f) * 7 + col * 5) & 7) == 0) ? Surface.Lava : Surface.Rock;
                case PlaceKind.Town: return track ? Surface.River : Mathf.Abs(col - 7) <= 5 ? Surface.Brick : Surface.Earth;
                case PlaceKind.Jungle: return track ? Surface.River : Surface.Earth;
                case PlaceKind.IceCave: return col >= 4 && col <= 10 ? Surface.Ice : Surface.Rock;
                case PlaceKind.Canyon: return track ? Surface.Earth : g.Open && col >= 6 && col <= 8 ? Surface.Water : Surface.Strata;
                case PlaceKind.Sky: return track || col == 4 || col == 10 ? Surface.Earth : g.Open || col < 3 || col > 11 ? Surface.Plain : Surface.Rock;
                case PlaceKind.City: return track || (!g.Open && (col == 4 || col == 10)) ? Surface.Earth : !g.Open && (col == 3 || col == 11) ? Surface.Facade : Surface.Street;
                default: return g.Ice && col >= 4 && col <= 10 ? Surface.Ice : Surface.Snow;
            }
        }

        static void CliffColors(PlaceKind place, int c, out Color32 lip, out Color32 deep)
        {
            var world = Worlds.Of(place);
            lip = Color32.Lerp(world.LipA, world.LipB, (c & 1) == 0 ? 0.4f : 0.6f);
            deep = world.Deep;
        }

        void AddEdges(float a, float b, float s0, float s1) { AddRow(a, s0, s1); AddRow(a + 0.02f, s0, s1); AddRow(b - 0.02f, s0, s1); AddRow(b, s0, s1); }

        void AddRow(float s, float s0, float s1) { if (s > s0 && s < s1) _rows.Add(s); }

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
            int hash = ((int)Mathf.Floor(s / RowStep) * 73856093 ^ col * 19349663) & 15;
            switch (place)
            {
                case PlaceKind.Dunes:
                    if (track) return stripe ? Models.C(0xF6C27C) : Models.C(0xEFB46A);
                    return up < 0.8f ? Models.C(0xC9743E) : up < 0.93f ? Models.C(0xDE9450) : Models.C(0xEFB26A);
                case PlaceKind.Volcano:
                    if (track) return stripe ? Models.C(0x6C6A9C) : Models.C(0x605E8E);
                    if (col == 4 || col == 10) return WorldModels.Lava;
                    return up < 0.7f ? Models.C(0x3E3058) : up < 0.85f ? Models.C(0x503C66) : Models.C(0x624A74);
                case PlaceKind.Town:
                    if (track) return stripe ? Models.C(0x3E92B8) : Models.C(0x3686AE);
                    if (col == 4 || col == 10) return stripe ? Models.C(0xB9BDC6) : Models.C(0xA9AEB9);
                    return Mathf.Abs(col - 7) <= 5 ? Models.C(0x8E9099) : up < 0.8f ? Models.C(0x4E8A4A) : Models.C(0x6CA650);
                case PlaceKind.Jungle:
                    if (track) return stripe ? Models.C(0x149CC8) : Models.C(0x1CAACC);
                    if (col == 4 || col == 10) return Models.C(0xF2D488);
                    return up < 0.62f ? Models.C(0x86705E) : up < 0.82f ? Models.C(0x3A8434) : Models.C(0x66AE3A);
                case PlaceKind.IceCave:
                    if (track && col >= 6 && col <= 8) return hash == 0 ? Models.C(0xF2FCFF) : stripe ? Models.C(0xB0F2FA) : Models.C(0x9CE8F6);
                    // The part of the wall that can be ridden is as bright as the floor.
                    if (col >= 4 && col <= 10) return stripe ? Models.C(0x6CD0F0) : Models.C(0x7CDCF4);
                    return (hash & 3) == 0 ? Models.C(0x9A5CD8) : up < 0.6f ? Models.C(0x5A3CA8) : Models.C(0x6A58CC);
                case PlaceKind.Canyon:
                    if (track) return stripe ? Models.C(0xF8C882) : Models.C(0xF0B870);
                    if (open && col >= 6 && col <= 8) return Models.C(0x1E96B4);      // the river far below
                    return up < 0.8f ? Models.C(0xC85A36) : height < -20f ? Models.C(0xB46E4C) : Models.C(0xE29258);
                case PlaceKind.Sky:
                    if (track) return stripe ? Models.C(0x74CE72) : Models.C(0x66C26A);
                    if (height < -20f) return (hash & 1) == 0 ? Models.C(0xFFF4FA, 120) : Models.C(0xF6E2F6, 120);     // a sea of clouds
                    return height > -1.5f ? Models.C(0x52B062) : Models.C(0x8A6CC8);
                case PlaceKind.City:
                    if (track)
                        return stripe ? Models.C(0x5450B8) : Models.C(0x4A46AA);
                    // Lines of light along both edges of the roof.
                    if (!open && (col == 4 || col == 10) && height > -1.5f && stripe) return col == 4 ? WorldModels.Pink : WorldModels.Neon;
                    if (height < -20f)
                    {
                        // Streets far below; the shader adds the traffic.
                        return Models.C(0x1C1A34);
                    }
                    return Models.C(0x35335E);
                default:
                    if (track) return stripe ? Models.Snow : Models.C(0xE6EEFA);
                    return up < 0.62f ? Models.Rock : up < 0.8f ? Models.C(0xC4D4FA) : Models.SnowWarm;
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
            if (g.Open) return AirHeight(g.Place, x, g.S, col, true);
            if (ax < 5.7f) h = CourseGenerator.Bank(x, g.Bank);
            else
            {
                h = SideHeight(g.Place, x, g.S, col);
                if (ax < 8f && g.Bank > 0f) h = Mathf.Lerp(h, CourseGenerator.Bank(x, 1f), g.Bank);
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
            if (Places.IsAir(place)) return AirHeight(place, x, s, col, false);
            float ax = Mathf.Abs(x), side = x < 0 ? -1f : 1f, n = Noise(s * 0.13f + col * 13.7f), out01 = (ax - 7.6f) / 28f;
            if (ax < 8f)
            {
                float bank = Noise(s * 0.21f + col * 7f);
                switch (place)
                {
                    case PlaceKind.Snow: return _course.IsIce(s) ? 0.14f : 0.75f + 0.35f * bank;
                    case PlaceKind.Dunes: return 0.45f + 0.2f * bank;
                    case PlaceKind.Town: return 0.24f;
                    case PlaceKind.Volcano: return -0.12f + 0.1f * bank;      // the river of lava
                    case PlaceKind.Jungle: return 0.55f + 0.2f * bank;
                    default: return 0.75f + 0.35f * bank;
                }
            }
            // Hills on one side and sometimes an open valley on the other.
            float open = Mathf.PerlinNoise(s / 170f + _seed, side * 7.7f + 20f) * 2.3f - 0.75f;
            switch (place)
            {
                case PlaceKind.Dunes:
                    // Long, soft waves of sand.
                    float wave = Mathf.Sin(s * 0.075f + ax * 0.16f * side + _seed) * 0.5f + 0.5f;
                    return 0.7f + out01 * (1.5f + wave * 8f) + out01 * out01 * 4f * Mathf.Max(0f, open) + 0.25f * n;
                case PlaceKind.Volcano: return 1f + open * (out01 * 6f + out01 * out01 * 14f) + (0.9f + out01 * 6f) * n;
                case PlaceKind.Town: return ax < 21f ? 0.28f : 0.6f + open * out01 * out01 * 14f + 1.2f * n;
                case PlaceKind.IceCave: return (ax < 12f ? 9f : ax < 18f ? 14.5f : 17f) + n * 1.3f;
                case PlaceKind.Jungle: return 0.9f + open * (out01 * 7f + out01 * out01 * 8f) + (0.8f + out01 * 3f) * n;
                default: return 0.9f + open * (out01 * 7f + out01 * out01 * 13f) + (0.8f + out01 * 4.5f) * n;
            }
        }

        /// <summary>A narrow ridge, island or roof to slide on, or only the deep space below while gliding.</summary>
        float AirHeight(PlaceKind place, float x, float s, int col, bool open)
        {
            float ax = Mathf.Abs(x), n = Noise(s * 0.11f + col * 9.1f);
            if (place == PlaceKind.Sky)
            {
                if (open || ax > 14f) return -34f + n * 4f;
                return ax < 8f ? -0.3f + 0.25f * n : -7.5f + n * 2f;
            }
            if (place == PlaceKind.City) return !open && ax < 8f ? -0.12f : -36f;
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

        IEnumerator<bool> AddScenery(int index, float s0, float s1)
        {
            var rng = new System.Random(index * 7919 + (int)(_seed * 100f));
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            float middle = (s0 + s1) * 0.5f;
            var here = At(middle);
            int homeSide = rng.NextDouble() < (here.Place == PlaceKind.Volcano ? 0.5 : here.Place == PlaceKind.Snow ? 0.6 : 0.3) ? (rng.Next(2) * 2 - 1) : 0;
            // Every world shows its best side early on.
            if (index == 1 || (here.Place == PlaceKind.Snow && index % 4 == 2)) homeSide = index % 8 == 2 ? 1 : -1;
            float homeS = R(s0 + 8f, s1 - 8f);
            var home = At(homeS);
            var homes = _props[(int)home.Place]?.Homes;
            if (homes == null || home.Open || home.Blend > 0f || NearGap(homeS, 5f)) homeSide = 0;
            if (homeSide != 0) Put(homes[((index * 31 + (int)_seed) % homes.Length + homes.Length) % homes.Length], homeS, (home.Place == PlaceKind.Volcano ? 15f : home.Place == PlaceKind.Snow ? 10.9f : 12.6f) * homeSide, R(-12f, 12f) - 62f * homeSide, 1.2f, -0.3f);
            if (homeSide != 0) LastHome = homeS;
            // A pond on the other side of the desert.
            float pondS = R(s0 + 8f, s1 - 8f), pondX = 11f * (homeSide != 0 ? -homeSide : rng.Next(2) * 2 - 1);
            var pondAt = At(pondS);
            bool pond = pondAt.Place == PlaceKind.Dunes && pondAt.Blend <= 0f && index % 3 == 1 && !NearGap(pondS, 5f);
            if (pond)
            {
                var f = _path.At(pondS);
                float high = Mathf.Max(SurfaceHeight(pondX - 2f, pondS), SurfaceHeight(pondX + 2f, pondS), SurfaceHeight(pondX, pondS + 2f)) - 0.1f;
                _build.Append(_oasis, Matrix4x4.TRS(f.Point(pondX, high) - Origin, Quaternion.LookRotation(f.Fwd, f.Up), Vector3.one));
            }
            yield return true;

            // Animals choose their places first, so no tree grows there.
            float herdS = -99f, herdSide = 0f;
            Settle();

            yield return true;
            AddLift(index, s0);
            yield return true;
            AddStreet();

            for (int i = 0; i < 24; i++)
            {
                if (i % 2 == 0) yield return true;
                float s = R(s0, s1), side = rng.Next(2) * 2 - 1;
                float x = side * (i < 9 ? R(8f, 12.5f) : R(12f, 33f)), turn = R(0f, 360f), size = R(0f, 1f);
                int pick = rng.Next(12);
                if (NearGap(s, 1.5f) || NearCliff(s) || (homeSide == side && Mathf.Abs(s - homeS) < 6.5f && Mathf.Abs(x) < 20f) || (pond && x * pondX > 0f && Mathf.Abs(s - pondS) < 5f && Mathf.Abs(x) < 18f)) continue;
                if (side == herdSide && Mathf.Abs(x) < 13f && s > herdS - 2f && s < herdS + Herd.Range + 2f) continue;
                var g = At(s);
                var place = size < g.Blend ? g.Other : g.Place;
                if (place == PlaceKind.Snow && x > 13f && x < 19f && Lift(index)) continue;
                bool rock = i % 6 == 5;
                switch (place)
                {
                    case PlaceKind.Canyon:
                        // Rock towers in the valley, cactus on the walls.
                        if (i < 3) { float at = side * R(12.5f, 17f); PutAt(_spires[pick % 3], s, at, turn, 1f, 0f); if (size > 0.45f) PutAt(_goat, s, at, turn, 1.5f, pick % 3 == 0 ? 3.15f : pick % 3 == 1 ? 7.15f : -2.85f); }
                        else if (i > 8 && Mathf.Abs(x) > 27f) Put(rock ? _clayRock : _cactus, s, x, turn, 1.2f + size * 1.4f, -0.2f);
                        break;
                    case PlaceKind.Sky:
                        if (i < 4)
                        {
                            float at = side * R(13f, 27f), big = 0.9f + size * 0.6f, high = R(-13f, 7f);
                            PutAt(_islands[pick % 3], s, at, turn, big, high);
                            for (int k = 0; k < pick % 3; k++) PutAt(_sheep, s + 0.9f * k - 0.8f, at - 0.7f * big, turn + k * 110f, 1.1f, high + 0.12f * big);
                        }
                        else if (i < 9) PutAt(_cloud, s, side * R(15f, 38f), R(-25f, 25f), 0.8f + size, R(-20f, 12f));
                        else if (i < 13) PutAt(_cloud, s, side * R(0f, 26f), R(-25f, 25f), 1.3f + size, R(-30f, -24f));
                        else if (i < 18 && !g.Open) Put(i < 16 ? _props[(int)place].Near[0] : _bush, s, side * 6.9f, turn, 0.8f + size * 0.3f, -0.1f);
                        break;
                    case PlaceKind.City:
                        // Two rows of towers on each side; the row further away is taller.
                        if (i < 6) PutAt(_towers[pick % 4], s0 + (i / 2 + 0.2f + size * 0.4f) * 13.3f, (i % 2 * 2 - 1) * R(15.5f, 18f), 0f, 1f, R(-9f, 7f));
                        else if (i > 17 && i % 2 == 0 && !g.Open) Put(_neonPalms[pick % 2], s, side * 7.1f, turn, 0.9f + size * 0.3f, 0f);
                        else if (i < 12) PutAt(_towers[pick % 4], s0 + ((i - 6) / 2 + 0.2f + size * 0.4f) * 13.3f, (i % 2 * 2 - 1) * R(26f, 34f), 0f, 1.25f, R(2f, 19f));
                        break;
                    case PlaceKind.IceCave:
                        if (g.Blend > 0f) break;
                        if (i < 9) Put(_crystals[pick % 3], s, side * R(8.6f, 10.8f), turn, 0.8f + size * 0.7f, -0.3f);
                        else if (i > 14 && i < 21) Put(_mushrooms[pick % 2], s, side * R(8.4f, 12f), turn, 0.8f + size * 0.6f, -0.2f);
                        else if (i < 15 && g.Bank > 0.9f) PutAt(_stalactite, s, side * R(2f, 13f), turn, 0.8f + size * 0.5f, 17.2f - Mathf.Abs(x) * 0.1f);
                        break;
                    case PlaceKind.Town:
                        // Trees behind the houses.
                        if (Mathf.Abs(x) > 21f) Put(_props[(int)place].Near[pick % 3], s, x, turn, 1.4f + size * 1.1f, -0.15f);
                        break;
                    case PlaceKind.Dunes:
                        if (i % 2 == 0 || rock) Put(rock ? _props[(int)place].Rock : _props[(int)place].Near[pick % 4], s, x, turn, rock ? 0.7f + size : 1.05f + size * 0.6f, -0.2f);
                        break;
                    default:
                        var p = _props[(int)place];
                        if (place == PlaceKind.Volcano && i % 3 == 0) break;
                        Put(rock ? p.Rock : p.Near[pick % p.Near.Length], s, x, turn, rock ? 0.7f + size : place == PlaceKind.Volcano ? 0.9f + size * 0.7f : place == PlaceKind.Jungle ? 1f + size * 0.7f : 1.15f + size * 1.15f, rock ? 0.1f : -0.15f);
                        break;
                }
            }

            // Tufts of grass near the track, where they show the speed.
            for (int i = 0; i < 26; i++)
            {
                if (i % 6 == 0) yield return true;
                float s = R(s0, s1), side = rng.Next(2) * 2 - 1, x = side * R(7.9f, i < 16 ? 12f : 20f), turn = R(0f, 180f), size = R(0.8f, 1.5f);
                var g = At(s);
                if (g.Open || g.Blend > 0.1f || NearGap(s, 1.5f) || NearCliff(s)) continue;
                if (g.Place == PlaceKind.Jungle) Put(_grass[0], s, x, turn, size, 0f);
                else if (g.Place == PlaceKind.Dunes && i % 4 == 0) Put(_grass[1], s, x, turn, size, 0f);
                else if (g.Place == PlaceKind.Sky && i % 2 == 0) Put(_grass[2], s, side * R(5.9f, 7.4f), turn, size * 0.7f, 0f);
            }

            // Houses in two rows, with lamps between them.
            void AddStreet()
            {
                if (here.Place != PlaceKind.Town && here.Other != PlaceKind.Town) return;
                for (int i = 0; i < 8; i++)
                {
                    float s = s0 + (i / 2) * 10f + 5f, side = i % 2 * 2 - 1;
                    var g = At(s);
                    if (g.Place != PlaceKind.Town || g.Blend > 0.1f || NearCliff(s) || NearCliff(s - 4f) || NearCliff(s + 4f)) continue;
                    if (rng.NextDouble() < 0.86) Put(_houses[rng.Next(4)], s, side * 14.6f, 90f * side, 1f, 0f);
                    if (i % 4 == (index & 1) * 2) Put(_lamp, s + 5f, side * 8.4f, 0f, 1f, 0f);
                    else if (!(side == herdSide && s + 5f > herdS - 1f && s < herdS + Herd.Range)) Put(_streetTrees[rng.Next(3)], s + 5f, side * 8.9f, R(0f, 360f), 0.9f + (float)rng.NextDouble() * 0.25f, 0f);
                }
            }

            void Settle()
            {
                if (index < 0 || Settled == null) return;
                var there = At(s0 + 12f);
                if (rng.NextDouble() < 0.86)
                {
                    var guests = Zoo.Ground[(int)there.Place];
                    var guest = guests[rng.Next(guests.Length)];
                    float s = R(s0 + 2f, s1 - Herd.Range - 2f), side = homeSide != 0 && Mathf.Abs(homeS - s - 7f) < 14f ? -homeSide : pond ? -Mathf.Sign(pondX) : rng.Next(2) * 2 - 1;
                    bool free = true;
                    for (int i = 0; i <= 4 && free; i++) { float at = s + i * Herd.Range / 4f; var g = At(at); free = g.Place == there.Place && !g.Open && g.Bank < 0.05f && g.Blend < 0.25f && !NearGap(at, 2f) && !NearCliff(at) && !(homeSide == side && Mathf.Abs(homeS - at) < 5f); }
                    if (free)
                    {
                        var herd = new Herd { Kind = guest.Kind, Move = guest.Move, Count = rng.Next(guest.Least, guest.Most + 1), Seed = rng.Next(1000), S = s, X = side * R(guest.Near, guest.Far), Turn = -side * R(50f, 130f), Scale = guest.Scale, Place = there.Place };
                        for (int i = 0; i <= Herd.Steps; i++) herd.Ground[i] = SurfaceHeight(herd.X, s + i * Herd.Range / Herd.Steps);
                        herdS = s; herdSide = side;
                        Settled(herd);
                    }
                }
                if (rng.NextDouble() < 0.5)
                {
                    var fliers = Zoo.Air[(int)there.Place];
                    var guest = fliers[rng.Next(fliers.Length)];
                    var herd = new Herd { Kind = guest.Kind, Move = guest.Move, Count = rng.Next(guest.Least, guest.Most + 1), Seed = rng.Next(1000), S = R(s0, s1), X = (rng.Next(2) * 2 - 1) * R(guest.Near, guest.Far), Scale = guest.Scale, Place = there.Place };
                    for (int i = 0; i <= Herd.Steps; i++) herd.Ground[i] = 0f;
                    herd.Ground[0] = R(guest.Low, guest.High);
                    Settled(herd);
                }
            }

            void Put(LowPolyMesh model, float s, float x, float turn, float scale, float sink) => PutAt(model, s, x, turn, scale, SurfaceHeight(x, s) + sink);

            void PutAt(LowPolyMesh model, float s, float x, float turn, float scale, float height)
            {
                var f = _path.At(s);
                // Trees stand straight up, not at right angles to the slope.
                var pos = f.Point(x, height) - Origin;
                var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.Fwd, Vector3.up)) * Quaternion.Euler(0, turn, 0);
                _models.Add((model, Matrix4x4.TRS(pos, rot, Vector3.one * scale)));
            }
        }

        // What was placed on the piece that is being built; it is copied afterwards, a few corners at a time.
        readonly List<(LowPolyMesh Model, Matrix4x4 At)> _models = new List<(LowPolyMesh, Matrix4x4)>();

        static readonly Vector2[] RoofShape = { new Vector2(-19f, 13f), new Vector2(-10f, 17.5f), new Vector2(0f, 19f), new Vector2(10f, 17.5f), new Vector2(19f, 13f) };

        /// <summary>The roof of the ice cave. It is only drawn from below, so it does not throw a shadow.</summary>
        void AddRoof(float s0, float s1)
        {
            var origin = Origin;
            const float step = 5f;
            for (float s = s0; s < s1 - 0.1f; s += step)
            {
                Ground a = At(s), b = At(s + step);
                if (a.Place != PlaceKind.IceCave || b.Place != PlaceKind.IceCave || a.Blend > 0f || b.Blend > 0f) continue;
                var f0 = _path.At(s);
                var f1 = _path.At(s + step);
                f0.Pos -= origin; f1.Pos -= origin;
                for (int i = 0; i + 1 < RoofShape.Length; i++)
                {
                    float h00 = RoofShape[i].y + Noise(s * 0.3f + i * 5f), h01 = RoofShape[i + 1].y + Noise(s * 0.3f + i * 5f + 5f);
                    float h10 = RoofShape[i].y + Noise((s + step) * 0.3f + i * 5f), h11 = RoofShape[i + 1].y + Noise((s + step) * 0.3f + i * 5f + 5f);
                    Vector3 p00 = f0.Point(RoofShape[i].x, h00), p01 = f0.Point(RoofShape[i + 1].x, h01), p10 = f1.Point(RoofShape[i].x, h10), p11 = f1.Point(RoofShape[i + 1].x, h11);
                    var c = ((i + (int)(s / step)) & 1) == 0 ? Models.C(0x5A48B4) : Models.C(0x48389C);
                    _build.Skin = Surface.Rock;
                    _build.Tri(p00, p11, p10, c);
                    _build.Tri(p00, p01, p11, ((int)(s / step) * 7 + i) % 5 == 0 ? Models.C(0x7C5CD0) : c);
                    _build.Skin = null;
                }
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

        void AddLift(int index, float s0)
        {
            if (!Lift(index)) return;
            var origin = Origin;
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
