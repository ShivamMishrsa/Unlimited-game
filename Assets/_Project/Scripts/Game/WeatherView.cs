using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// Shows the storms: flying leaves and paper, whirls of dust, water over the pavements, lightning, and the marks
    /// where something is about to come down. The rules are in Weather.
    /// </summary>
    public sealed class WeatherView : MonoBehaviour
    {
        sealed class Flyer { public Transform T; public float S, X, H, Fast, Turn; }
        sealed class Hit { public Transform Root, Mark, Column, Thing, Bolt; public Strike Shown; public bool Down; }

        readonly Flyer[] _flyers = new Flyer[12];
        readonly Transform[] _whirls = new Transform[2];
        readonly float[] _whirlS = new float[2];
        readonly Hit[] _hits = new Hit[4];
        Transform _bolt;
        Mesh _boltMesh, _rock, _ice, _flood;
        readonly Mesh[][] _litter = new Mesh[Places.Count][];
        Material _solid, _glow, _dust;
        GameObject _floodGo;
        PlaceKind _place;
        float _nextFlash, _flash, _boltLeft, _thunderIn = -1f, _boltX;

        public float Wet { get; private set; }
        /// <summary>Light of the lightning, from 0 to 1.</summary>
        public float Flash => _flash;
        /// <summary>Called when something comes down: where, and how close to the rider.</summary>
        public System.Action<Vector3, float> Landed;
        public System.Action Thunder;

        static bool Flashes(PlaceKind p) => p == PlaceKind.Town || p == PlaceKind.Jungle || p == PlaceKind.Canyon || p == PlaceKind.Sky || p == PlaceKind.City;

        public void Init(Material solid)
        {
            _solid = new Material(solid);
            _dust = new Material(solid); _dust.EnableKeyword("_FADE");
            _glow = new Material(Resources.Load<Material>("Glow"));

            for (int i = 0; i < _litter.Length; i++) _litter[i] = Litter((PlaceKind)i);
            for (int i = 0; i < _flyers.Length; i++) _flyers[i] = new Flyer { T = Part("Flyer", transform, null, _solid) };
            var whirl = DangerModels.SandWhirl(false).ToMesh("Whirl");
            for (int i = 0; i < 2; i++) _whirls[i] = Part("Whirl", transform, whirl, _dust);

            _boltMesh = Bolt().ToMesh("Bolt");
            _bolt = Part("Lightning", transform, _boltMesh, _glow);
            _rock = new LowPolyMesh().Of(Surface.Lava).Ball(Vector3.zero, new Vector3(0.75f, 0.68f, 0.72f), 2, Models.C(0xFF7A20, 0), 0.12f).ToMesh("Burning rock");
            var spike = new LowPolyMesh().Of(Surface.Ice);
            spike.Place(Vector3.zero, new Vector3(180, 0, 0)).Cone(new Vector3(0, -1.5f, 0), 0.5f, 0f, 2.6f, 9, Models.C(0xBDEBFF)).Cone(new Vector3(0.35f, -1.4f, 0.1f), 0.25f, 0f, 1.5f, 7, Models.C(0xE4F8FF));
            _ice = spike.Place(Vector3.zero).ToMesh("Icicle");

            // The mark: a ring with a cross inside, and a column of light for things in the air.
            var ring = new LowPolyMesh();
            Color32 c = Models.C(0xFFFFFF);
            for (int i = 0; i < 28; i++)
            {
                float a = i / 28f * Mathf.PI * 2f, b = (i + 1) / 28f * Mathf.PI * 2f;
                Vector3 P(float r, float t) => new Vector3(Mathf.Cos(t) * r, 0.06f, Mathf.Sin(t) * r);
                ring.Sheet(P(0.86f, a), P(1f, a), P(1f, b), c); ring.Sheet(P(0.86f, a), P(1f, b), P(0.86f, b), c);
                Color32 soft = c; soft.a = 70;
                ring.Sheet(Vector3.up * 0.05f, P(0.86f, a), P(0.86f, b), soft);
            }
            var mark = ring.ToMesh("Mark");
            var pillar = new LowPolyMesh();
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f, b = (i + 1) / 16f * Mathf.PI * 2f;
                Color32 low = c, high = c; low.a = 130; high.a = 0;
                Vector3 A = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), B = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), up = Vector3.up * 9f;
                pillar.Quad(A, A + up, B + up, B, low, high);
            }
            var column = pillar.ToMesh("Column");
            for (int i = 0; i < _hits.Length; i++)
            {
                var h = _hits[i] = new Hit { Root = new GameObject("Strike").transform };
                h.Root.SetParent(transform, false);
                h.Mark = Part("Mark", h.Root, mark, new Material(_glow));
                h.Column = Part("Column", h.Root, column, h.Mark.GetComponent<MeshRenderer>().sharedMaterial);
                h.Thing = Part("Thing", h.Root, _rock, _solid);
                h.Bolt = Part("Bolt", h.Root, _boltMesh, _glow);
                h.Root.gameObject.SetActive(false);
            }

            _flood = new Mesh { name = "Flood" };
            _flood.MarkDynamic();
            _floodGo = Part("Flood", transform, _flood, _solid).gameObject;
            _floodGo.SetActive(false);
        }

        static Transform Part(string label, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>A jagged line of light from the top (0) to the ground (-1), with two branches.</summary>
        static LowPolyMesh Bolt()
        {
            var m = new LowPolyMesh();
            var rng = new System.Random(8);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            void Line(Vector3 from, Vector3 to, int n, float wide)
            {
                Vector3 last = from;
                for (int i = 1; i <= n; i++)
                {
                    var at = Vector3.Lerp(from, to, i / (float)n) + (i < n ? new Vector3(R(-0.055f, 0.055f), 0, R(-0.03f, 0.03f)) : Vector3.zero);
                    for (int k = 0; k < 2; k++)
                    {
                        // A thin white core inside a wide blue glow.
                        float w = wide * (k == 0 ? 1f : 4f) * (1f - 0.5f * i / n);
                        Color32 c = k == 0 ? Models.C(0xFFFFFF) : Models.C(0x7FA0FF, 70);
                        Vector3 side = new Vector3(w, 0, 0), deep = new Vector3(0, 0, w);
                        m.Sheet(last - side, at - side, at + side, c); m.Sheet(last - side, at + side, last + side, c);
                        m.Sheet(last - deep, at - deep, at + deep, c); m.Sheet(last - deep, at + deep, last + deep, c);
                    }
                    last = at;
                }
            }
            Line(Vector3.zero, new Vector3(0, -1f, 0), 11, 0.0055f);
            Line(new Vector3(0.02f, -0.3f, 0), new Vector3(0.22f, -0.68f, 0.05f), 5, 0.003f);
            Line(new Vector3(-0.02f, -0.5f, 0), new Vector3(-0.17f, -0.85f, -0.04f), 4, 0.003f);
            return m;
        }

        /// <summary>What the wind of each world carries.</summary>
        static Mesh[] Litter(PlaceKind place)
        {
            Mesh Leaf(int a, int b)
            {
                var m = new LowPolyMesh(); Color32 c = Models.C(a), d = Models.C(b);
                Vector3 root = new Vector3(0, 0, -0.2f), tip = new Vector3(0, 0.05f, 0.24f), left = new Vector3(-0.1f, 0.05f, 0), right = new Vector3(0.1f, 0.05f, 0), mid = Vector3.zero;
                m.Sheet(root, left, mid, c); m.Sheet(left, tip, mid, c); m.Sheet(root, mid, right, d); m.Sheet(mid, tip, right, d);
                return m.ToMesh("Leaf");
            }
            Mesh Paper(int a)
            {
                var m = new LowPolyMesh(); var c = Models.C(a);
                Vector3 p = new Vector3(-0.15f, 0.05f, -0.2f), q = new Vector3(0.15f, 0.02f, -0.2f), r = new Vector3(0.15f, 0.06f, 0.2f), s = new Vector3(-0.15f, 0, 0.2f), mid = new Vector3(0, -0.03f, 0);
                m.Sheet(p, q, mid, c); m.Sheet(q, r, mid, c); m.Sheet(r, s, mid, c); m.Sheet(s, p, mid, c);
                return m.ToMesh("Paper");
            }
            Mesh Bush()
            {
                var m = new LowPolyMesh();
                for (int i = 0; i < 6; i++) m.Place(Vector3.zero, new Vector3(i * 47f, i * 71f, i * 23f)).Ring(Vector3.zero, 0.24f + 0.02f * (i % 3), 0.014f, 10, 3, Models.C(i % 2 == 0 ? 0x9A7444 : 0xB98F58));
                return m.Place(Vector3.zero).ToMesh("Bush");
            }
            switch (place)
            {
                case PlaceKind.Snow: return new[] { Leaf(0x2F6B4A, 0x3E8058), Leaf(0xF4F8FF, 0xDCE9FA) };
                case PlaceKind.Dunes: return new[] { Bush(), Leaf(0xB98F58, 0x9A7444) };
                case PlaceKind.Volcano: return new[] { Leaf(0x3A3038, 0x4A3E46), Leaf(0x2A2228, 0x3A3038) };
                case PlaceKind.Town: return new[] { Paper(0xF2EFE6), Leaf(0xC9822E, 0xA8621E), Leaf(0x8A9A3A, 0x6E8030) };
                case PlaceKind.Jungle: return new[] { Leaf(0x3E9A44, 0x2F7E38), Leaf(0x6DB84A, 0x57A03E) };
                case PlaceKind.Canyon: return new[] { Bush(), Leaf(0xB9743A, 0x8E5528) };
                case PlaceKind.Sky: return new[] { Leaf(0xFFC2DC, 0xFF9FC8), Leaf(0xFFE4EE, 0xFFC8DE) };
                case PlaceKind.City: return new[] { Paper(0xE8E6FF), Paper(0xFF8AE0), Paper(0x7FE8FF) };
                default: return null;
            }
        }

        public void Restart()
        {
            _flash = _boltLeft = 0f; _thunderIn = -1f; _nextFlash = 0.8f;
            _bolt.gameObject.SetActive(false);
            _floodGo.SetActive(false);
            foreach (var f in _flyers) { f.S = -99f; f.T.gameObject.SetActive(false); }
            for (int i = 0; i < 2; i++) { _whirlS[i] = -99f; _whirls[i].gameObject.SetActive(false); }
            foreach (var h in _hits) { h.Shown = null; h.Root.gameObject.SetActive(false); }
        }

        public void Follow(RunSimulation sim, TrackPath path, float dt)
        {
            var w = sim.Weather;
            _place = w.Phase == WeatherPhase.Calm ? sim.Span.Place : w.Place;
            var f = path.At(sim.S);
            float k = w.Strength;
            bool simple = Shader.IsKeywordEnabled("_SLIDE_SIMPLE");
            var wind = f.Right * (w.Side * k * (Weather.Quakes(_place) ? 0.15f : 1f));
            Shader.SetGlobalVector("_SlideWind", new Vector4(wind.x, wind.y, wind.z, k));
            var storm = Worlds.Of(_place).Storm;
            Wet = storm.Wet * k;
            Shader.SetGlobalVector("_SlideStorm", new Vector4(k, _flash, storm.Wet * k, _place == PlaceKind.IceCave ? k : 0f));
            var drift = storm.Drift.linear; drift.a = storm.Drift.a * k;
            Shader.SetGlobalColor("_SlideDrift", drift);

            Waves.Follow(Waves.IsRiver(_place) ? k : 0f);
            Fly(sim, path, k, dt, simple ? 6 : _flyers.Length);
            Whirl(sim, path, k, dt);
            Lightning(sim, f, k, dt);
            ShowStrikes(sim, path);
            Flood(sim, path, _place == PlaceKind.Town ? k : 0f);
        }

        void Fly(RunSimulation sim, TrackPath path, float k, float dt, int count)
        {
            var models = _litter[(int)_place];
            for (int i = 0; i < _flyers.Length; i++)
            {
                var f = _flyers[i];
                bool on = k > 0.12f && models != null && i < count;
                if (on && (f.S < sim.S - 3f || Mathf.Abs(f.X) > 19f))
                {
                    f.S = sim.S + Random.Range(16f, 52f); f.X = -sim.Weather.Side * Random.Range(4f, 18f); f.H = Random.Range(0.6f, 5.5f); f.Fast = Random.Range(8f, 14f); f.Turn = Random.Range(0f, 360f);
                    f.T.GetComponent<MeshFilter>().sharedMesh = models[Random.Range(0, models.Length)];
                }
                if (f.T.gameObject.activeSelf != on) f.T.gameObject.SetActive(on);
                if (!on) { f.S = -99f; continue; }
                f.X += sim.Weather.Side * f.Fast * (0.35f + 0.65f * k) * dt;
                f.Turn += dt * 420f;
                float t = Time.time * 3f + i * 1.7f;
                f.T.position = path.At(f.S).Point(f.X, Mathf.Max(0.35f, f.H + Mathf.Sin(t) * 0.7f));
                f.T.rotation = Quaternion.Euler(f.Turn, i * 60f + f.Turn * 0.4f, Mathf.Sin(t) * 60f);
                f.T.localScale = Vector3.one * Mathf.Clamp01(k * 2.5f);
            }
        }

        /// <summary>Whirls of dust that cross the land beside the track.</summary>
        void Whirl(RunSimulation sim, TrackPath path, float k, float dt)
        {
            bool on = k > 0.25f && (_place == PlaceKind.Dunes || (_place == PlaceKind.Canyon && !sim.Gliding));
            for (int i = 0; i < 2; i++)
            {
                if (_whirls[i].gameObject.activeSelf != on) _whirls[i].gameObject.SetActive(on);
                if (!on) { _whirlS[i] = -99f; continue; }
                if (_whirlS[i] < sim.S - 5f) _whirlS[i] = sim.S + 70f + i * 35f + Random.Range(0f, 20f);
                float side = i == 0 ? -1f : 1f, sway = Mathf.Sin(Time.time * 0.9f + i * 2f);
                _whirls[i].position = path.At(_whirlS[i]).Point(side * 12.5f + sway * 2.5f, -0.2f);
                _whirls[i].rotation = Quaternion.Euler(sway * 5f, Time.time * 260f * side, sway * 6f);
                _whirls[i].localScale = new Vector3(1.5f, 3.4f, 1.5f) * Mathf.Clamp01((k - 0.2f) * 2f);
            }
        }

        void Lightning(RunSimulation sim, in TrackFrame f, float k, float dt)
        {
            // Soft and never quick after another: strong flicker is bad for some people.
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 2.6f);
            _boltLeft -= dt;
            if (k > 0.3f && Flashes(_place) && !sim.Over)
            {
                _nextFlash -= dt * (0.4f + k);
                if (_nextFlash <= 0f)
                {
                    _nextFlash = Random.Range(2.2f, 3.8f);
                    _flash = 0.75f; _boltLeft = 0.22f; _thunderIn = Random.Range(0.35f, 0.9f);
                    _boltX = Random.Range(60f, 170f) * (Random.value < 0.5f ? -1f : 1f);
                }
            }
            if (_thunderIn > 0f && (_thunderIn -= dt) <= 0f) Thunder?.Invoke();
            bool on = _boltLeft > 0f;
            if (_bolt.gameObject.activeSelf != on) _bolt.gameObject.SetActive(on);
            if (!on) return;
            var fwd = Vector3.ProjectOnPlane(f.Fwd, Vector3.up).normalized;
            _bolt.position = f.Pos + fwd * 380f + Vector3.Cross(Vector3.up, fwd) * _boltX + Vector3.up * 150f;
            _bolt.rotation = Quaternion.LookRotation(fwd);
            _bolt.localScale = new Vector3(_boltX > 0f ? 230f : -230f, 230f, 230f);
        }

        void ShowStrikes(RunSimulation sim, TrackPath path)
        {
            var strikes = sim.Weather.Strikes;
            foreach (var h in _hits)
            {
                if (h.Shown != null && !strikes.Contains(h.Shown)) { h.Shown = null; h.Root.gameObject.SetActive(false); }
            }
            foreach (var k in strikes)
            {
                Hit hit = null;
                foreach (var h in _hits) if (h.Shown == k) hit = h;
                if (hit == null)
                {
                    foreach (var h in _hits) if (h.Shown == null) { hit = h; break; }
                    if (hit == null) continue;
                    hit.Shown = k; hit.Down = false;
                    hit.Root.gameObject.SetActive(true);
                    var place = sim.Weather.Place;
                    bool bolt = place == PlaceKind.Sky;
                    hit.Column.gameObject.SetActive(true);
                    hit.Thing.gameObject.SetActive(!bolt);
                    hit.Bolt.gameObject.SetActive(false);
                    hit.Thing.GetComponent<MeshFilter>().sharedMesh = place == PlaceKind.IceCave ? _ice : _rock;
                    hit.Mark.gameObject.SetActive(true);
                }
                Place(hit, k, sim, path);
            }
        }

        void Place(Hit hit, Strike k, RunSimulation sim, TrackPath path)
        {
            var place = sim.Weather.Place;
            bool bolt = place == PlaceKind.Sky;
            var f = path.At(k.S);
            float ground = bolt ? (sim.Gliding ? 0.6f : 0f) : CourseGenerator.Bank(k.X, sim.Course.BankAmount(k.S));
            hit.Root.SetPositionAndRotation(f.Point(k.X, ground), f.Rotation);
            float p = k.Progress(sim.Time), after = sim.Time - k.Lands, wide = Tuning.StrikeRadius;
            // The ring closes in, so the moment can be read from it.
            hit.Mark.localScale = new Vector3(wide * Mathf.Lerp(2.1f, 1.05f, p), 1f, wide * Mathf.Lerp(2.1f, 1.05f, p));
            hit.Column.localScale = new Vector3(wide, bolt ? 1f : 0.32f, wide);
            float blink = 0.65f + 0.35f * Mathf.Sin(p * p * 38f), fade = after > 0f ? Mathf.Clamp01(1f - after / Tuning.StrikeBurns) : 1f;
            var glow = hit.Mark.GetComponent<MeshRenderer>().sharedMaterial;
            glow.SetFloat("_Power", (0.35f + 0.75f * p) * blink * fade);
            glow.SetColor("_Color", place == PlaceKind.Volcano ? new Color(1f, 0.32f, 0.08f) : place == PlaceKind.IceCave ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.9f, 0.4f));
            if (!hit.Down)
            {
                float fall = Mathf.InverseLerp(0.45f, 1f, p), h = 30f * (1f - fall * fall);
                hit.Thing.localPosition = new Vector3(place == PlaceKind.Volcano ? (1f - fall) * 9f : 0f, h + 0.4f, place == PlaceKind.Volcano ? (1f - fall) * 10f : 0f);
                hit.Thing.localRotation = place == PlaceKind.IceCave ? Quaternion.identity : Quaternion.Euler(p * 500f, k.Variant, p * 300f);
                hit.Thing.gameObject.SetActive(!bolt && fall > 0.01f);
            }
            if (!hit.Down && k.Landed)
            {
                hit.Down = true;
                hit.Thing.gameObject.SetActive(false);
                Landed?.Invoke(hit.Root.position, k.S - sim.S);
                if (bolt) { hit.Bolt.gameObject.SetActive(true); hit.Bolt.localPosition = Vector3.up * 24f; hit.Bolt.localScale = new Vector3(24f, 25f, 24f); _flash = Mathf.Max(_flash, 0.5f); }
            }
            if (hit.Down) { hit.Bolt.gameObject.SetActive(bolt && after < 0.2f); hit.Column.gameObject.SetActive(fade > 0f); }
        }

        // ---- The street under water ----

        static readonly float[] Out = { 5.3f, 8.5f, 13f, 20f };
        const int Rows = 40;
        readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        readonly List<Color32> _c = new List<Color32>();
        readonly List<Vector4> _u = new List<Vector4>();
        readonly List<int> _t = new List<int>();

        /// <summary>The water rises over the pavements on both sides.</summary>
        void Flood(RunSimulation sim, TrackPath path, float k)
        {
            bool on = k > 0.05f;
            if (_floodGo.activeSelf != on) _floodGo.SetActive(on);
            if (!on) return;
            _v.Clear(); _n.Clear(); _c.Clear(); _u.Clear(); _t.Clear();
            var span = sim.Span;
            float from = Mathf.Max(sim.S - 14f, span.Start + 3f), to = Mathf.Min(sim.S + 145f, span.End - Tuning.LaunchLength - 2f), step = Mathf.Max(0f, to - from) / (Rows - 1), whole = Mathf.Floor(sim.S / 40f) * 40f;
            var origin = path.At(sim.S).Pos;
            Color32 near = Models.C(0x6F93A6), far = Models.C(0x5C7F93);
            for (int side = -1; side <= 1; side += 2)
            {
                int first = _v.Count;
                for (int r = 0; r < Rows; r++)
                {
                    float s = from + step * r, level = Mathf.Lerp(-0.1f, 0.46f, k) + 0.05f * Mathf.Sin(s * 0.7f + Time.time * 4f);
                    // It runs down into the gaps and does not stand at the ends.
                    foreach (var it in sim.Course.Items) if (it.Kind == ItemKind.Gap && Mathf.Abs(it.S - s) < it.HalfLength + 2.5f) level = -3f;
                    if (r == 0 || r == Rows - 1) level = -1f;
                    var f = path.At(s);
                    for (int c = 0; c < Out.Length; c++)
                    {
                        _v.Add(f.Point(side * Out[c], c == 0 ? Mathf.Min(level, 0.03f) : level) - origin); _n.Add(f.Up); _c.Add(c < 2 ? near : far);
                        _u.Add(new Vector4(side * Out[c], 0f, s - whole, (float)Surface.Water));
                        if (r == 0 || c == 0) continue;
                        int i = first + r * Out.Length + c, a = i - Out.Length - 1, b = i - 1, d = i - Out.Length;
                        if (side > 0) { _t.Add(a); _t.Add(b); _t.Add(i); _t.Add(a); _t.Add(i); _t.Add(d); }
                        else { _t.Add(a); _t.Add(i); _t.Add(b); _t.Add(a); _t.Add(d); _t.Add(i); }
                    }
                }
            }
            _flood.Clear();
            _flood.SetVertices(_v); _flood.SetNormals(_n); _flood.SetColors(_c); _flood.SetUVs(0, _u); _flood.SetTriangles(_t, 0);
            _floodGo.transform.SetPositionAndRotation(origin, Quaternion.identity);
        }
    }
}
