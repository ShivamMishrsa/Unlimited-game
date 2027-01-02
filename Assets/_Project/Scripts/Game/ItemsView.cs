using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Shows obstacles, coins and orbs with reused objects.</summary>
    public sealed class ItemsView : MonoBehaviour
    {
        sealed class View { public GameObject Go; public Transform T; public TrackItem Item; public int Model; public Quaternion Rot; public Vector3 Base; public float Roll, LastX; public Transform Mark; public bool Falling, Arriving; public float Height; }

        readonly List<View> _live = new List<View>();
        readonly HashSet<TrackItem> _shown = new HashSet<TrackItem>();
        readonly Dictionary<int, Stack<View>> _free = new Dictionary<int, Stack<View>>();
        readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();
        TrackPath _path;
        CourseGenerator _course;
        Material _material;
        Transform _best, _gate;
        float _gateS;
        Mesh _target;
        float _riderS;
        float _bestS;
        public bool Shows(TrackItem it) => _shown.Contains(it);
        /// <summary>Called when a falling rock reaches the ground.</summary>
        public System.Action<Vector3> Landed;
        const float FallFrom = 34f, FallAhead = 34f;

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            _path = path; _course = course; _material = material;
            // Every model is made now, so nothing has to be built during a run.
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
                foreach (ItemKind kind in System.Enum.GetValues(typeof(ItemKind)))
                    for (int kite = 0; kite < 2; kite++)
                        for (int variant = 0; variant < 8; variant++)
                        {
                            var it = new TrackItem { Kind = kind, Place = place, Ride = kite == 1 ? RideKind.Kite : RideKind.Sled, Variant = variant };
                            int key = Key(it);
                            if (_meshes.ContainsKey(key) || (kite == 1 && !Places.IsAir(place))) continue;
                            _meshes[key] = Make(it).ToMesh(kind + " " + place + " " + variant);
                            _free[key] = new Stack<View>();
                        }

            _target = WorldModels.Target().ToMesh("Target");
            _gate = NewObject("Gate", Models.MilestoneGate().ToMesh("Gate")).transform;
            _best = NewObject("Best flag", Models.BestFlag().ToMesh("BestFlag")).transform;
        }

        GameObject NewObject(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Surfaces.Dress(go.AddComponent<MeshRenderer>(), mesh, _material);
            return go;
        }

        public void Restart(float bestDistance)
        {
            foreach (var v in _live) Recycle(v);
            _live.Clear();
            _shown.Clear();
            _bestS = bestDistance;
            _best.gameObject.SetActive(false);
            _gate.gameObject.SetActive(false);
            _gateS = 0f;
        }

        void Recycle(View v) { v.Go.SetActive(false); v.Item = null; v.Falling = v.Arriving = false; if (v.Mark != null) v.Mark.gameObject.SetActive(false); _free[v.Model].Push(v); }

        /// <summary>Items with the same key look the same and can share objects.</summary>
        static int Key(TrackItem it)
        {
            bool air = it.Ride == RideKind.Kite;
            int variant = 0;
            int place = (int)it.Place;
            switch (it.Kind)
            {
                case ItemKind.Bump: variant = air ? it.Variant % 2 : it.Variant == 4 ? 4 : it.Variant % 4; break;
                case ItemKind.Rail: variant = it.Variant % 2; place = 0; air = false; break;
                case ItemKind.Power: variant = it.Variant % Powers.Count; place = 0; air = false; break;
                case ItemKind.Block: variant = !air && it.Variant == 4 ? 4 : it.Variant % 4; break;
                case ItemKind.Deck: variant = it.Variant % 2; place = 0; air = false; break;
                case ItemKind.Mud: case ItemKind.Bouncer: case ItemKind.Hoop: place = 0; air = false; break;
                case ItemKind.Moving: variant = air ? it.Variant % 2 : 0; break;
                case ItemKind.Launch: variant = it.Variant % 3; place = 0; air = false; break;
                case ItemKind.Coin: variant = Mathf.Min(it.Variant, 1); place = 0; air = false; break;
                case ItemKind.Ramp: variant = it.Variant % 2; place = 0; air = false; break;
                case ItemKind.Gap: place = 0; air = false; break;
                case ItemKind.Wall: air = true; break;
            }
            return ((int)it.Kind * 10 + place) * 2 * 10 + (air ? 10 : 0) + variant;
        }

        static LowPolyMesh Make(TrackItem it)
        {
            bool air = it.Ride == RideKind.Kite, snow = it.Place == PlaceKind.Snow;
            var place = it.Place;
            var set = PlaceModels.AirSet.Of(place);
            int v = it.Variant;
            switch (it.Kind)
            {
                case ItemKind.Bump:
                    if (air) return place == PlaceKind.City ? WorldModels.SmallDrone() : PlaceModels.Bird(v % 2);
                    if (snow) return v == 4 ? Models.IceHole() : Models.Bump(v % 4);
                    return place == PlaceKind.Canyon ? PlaceModels.CanyonBump(v % 4) : WorldModels.Bump(place, v % 4);
                case ItemKind.Block:
                    if (air) return SceneryModels.Pillar(place, -40f, 13f, 0.88f, v % 4 + 1);
                    if (snow) return v % 4 == 0 ? Models.PineTree() : v % 4 == 1 ? Models.Boulder() : v % 4 == 2 ? Models.Snowman() : Models.LogPile();
                    return place == PlaceKind.Canyon ? PlaceModels.CanyonBlock(v % 4) : WorldModels.Block(place, place == PlaceKind.Volcano ? v : v % 4);
                case ItemKind.LowBar: return air ? PlaceModels.Arch(set, place) : WorldModels.LowBar(place);
                case ItemKind.Rail: return Models.Rail(v % 2);
                case ItemKind.Deck: return WorldModels.Deck(v % 2);
                case ItemKind.Hill: return WorldModels.Hill(place);
                case ItemKind.Mud: return WorldModels.SinkingSand();
                case ItemKind.Bouncer: return WorldModels.BouncyCloud();
                case ItemKind.Hoop: return WorldModels.WindHoop();
                case ItemKind.Power: return PowerIcons.Pickup((PowerKind)(v % Powers.Count));
                case ItemKind.Wall: return PlaceModels.Wall(set);
                case ItemKind.Gap: return Models.GapFlags();
                case ItemKind.Moving: return air ? place == PlaceKind.City ? WorldModels.HoloScreen(v % 2) : PlaceModels.Balloon(v % 2) : WorldModels.Roller(place);
                case ItemKind.Ramp: return v == 1 ? Models.Ramp(Tuning.DeckHalfWidth, Tuning.RampLength, Tuning.DeckTop) : Models.Ramp(1.35f, Tuning.RampLength, Tuning.RampHeight);
                case ItemKind.Launch: return PlaceModels.Launch((RideKind)(v % 3));
                case ItemKind.Coin: return v > 0 ? Models.Gem() : Models.Coin();
                default: return air ? PlaceModels.WindRing() : place == PlaceKind.Jungle || place == PlaceKind.Town ? PlaceModels.RiverOrb() : Models.Orb();
            }
        }

        /// <summary>The walls of the ice cave lift everything that lies on them.</summary>
        float Bank(TrackItem it, float x) => it.Place == PlaceKind.IceCave && it.Ride == RideKind.Tube ? CourseGenerator.Bank(x, _course.BankAmount(it.S)) : 0f;

        static bool Swims(TrackItem it) => it.Ride != RideKind.Kite && Waves.IsRiver(it.Place) && (it.Kind == ItemKind.Coin || it.Kind == ItemKind.Bump || it.Kind == ItemKind.Moving || it.Kind == ItemKind.Orb);

        public void Follow(float s, float time)
        {
            _riderS = s;
            foreach (var it in _course.Items)
                if (!it.Used && it.S > s - 20f && it.S < s + 170f && (!it.IsSudden || s >= it.WakeS) && _shown.Add(it)) Show(it);

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var v = _live[i];
                var it = v.Item;
                bool taken = it.Smashed || (it.Used && it.Kind >= ItemKind.Coin);
                if (taken || it.S < s - 25f)
                {
                    _shown.Remove(it);
                    Recycle(v);
                    _live[i] = _live[_live.Count - 1];
                    _live.RemoveAt(_live.Count - 1);
                    continue;
                }
                // What swims on a river goes up and down with the waves.
                float wave = Swims(it) ? Waves.At(_course, it.Kind == ItemKind.Moving ? v.LastX : it.X, it.S) : 0f;
                if (wave != 0f && !v.Arriving && it.Kind != ItemKind.Moving) v.T.position = _path.At(it.S).Point(it.X, v.Height + wave);
                if (it.Kind == ItemKind.Coin)
                {
                    v.T.rotation = v.Rot * Quaternion.Euler(0, time * 170f + it.S * 14f, 0);
                    // Pulled by the magnet.
                    if (it.X != v.LastX) { v.LastX = it.X; v.T.position = _path.At(it.S).Point(it.X, it.H + Bank(it, it.X) + wave); }
                }
                else if (it.Kind == ItemKind.Power)
                {
                    var f = _path.At(it.S);
                    v.T.SetPositionAndRotation(f.Point(it.X, it.H + Mathf.Sin(time * 3f) * 0.12f), v.Rot * Quaternion.Euler(0, Mathf.Sin(time * 2.2f) * 35f, 0));
                    v.T.localScale = Vector3.one * (1.1f + 0.06f * Mathf.Sin(time * 6f));
                }
                else if (it.Kind == ItemKind.Orb)
                {
                    v.T.rotation = v.Rot * Quaternion.Euler(0, Mathf.Sin(time * 2f) * 25f, time * 90f);
                    v.T.localScale = Vector3.one * (1.15f + 0.12f * Mathf.Sin(time * 7f));
                }
                else if (it.Kind == ItemKind.Moving)
                {
                    float way = v.Arriving ? 1f - it.Arrived(s) : 0f, x = it.XAt(time) + (it.FromX - it.X) * (way > 0f ? way * way : 0f);
                    if (it.Ride == RideKind.Kite)
                    {
                        var air = _path.At(it.S);
                        v.T.SetPositionAndRotation(air.Point(x, Mathf.Sin(time * 1.3f) * 0.25f), air.Rotation * Quaternion.Euler(0, it.Place == PlaceKind.City ? 0f : time * 20f, (v.LastX - x) * 60f));
                        v.LastX = x;
                        continue;
                    }
                    v.Roll -= (x - v.LastX) / 0.64f * Mathf.Rad2Deg;
                    v.LastX = x;
                    var f = _path.At(it.S);
                    v.T.SetPositionAndRotation(f.Point(x, 0.64f + Bank(it, x) + wave + 2.2f * Mathf.Abs(Mathf.Sin(way * 5f)) * way), f.Rotation * Quaternion.Euler(0, 0, v.Roll));
                }
            }

            foreach (var v in _live) Animate(v, s, time);

            foreach (var v in _live)
                if (v.Item.Kind == ItemKind.Bump && v.Item.Ride == RideKind.Kite)
                {
                    // The shader beats the wings of birds; the body only rocks a little.
                    v.T.rotation = v.Rot * Quaternion.Euler(Mathf.Sin(time * 2.3f + v.Item.S) * 5f, 0, Mathf.Sin(time * 1.7f + v.Item.S) * 9f);
                }

            // The gate stays until it is behind the camera, then stands at the next place. There is no ground for it under a glide.
            if (_gateS <= 0f || _gateS < s - 12f)
            {
                _gateS = Milestones.After(_gateS <= 0f ? s : _gateS);
                _gate.gameObject.SetActive(false);
            }
            if (!_gate.gameObject.activeSelf && _gateS < s + 170f && _course.SpanAt(_gateS).Ride != RideKind.Kite)
            {
                var f = _path.At(_gateS);
                _gate.SetPositionAndRotation(f.Pos, f.Rotation);
                _gate.gameObject.SetActive(true);
            }

            bool showBest = _bestS > 60f && _bestS > s - 20f && _bestS < s + 170f;
            if (showBest && !_best.gameObject.activeSelf)
            {
                var f = _path.At(_bestS);
                _best.SetPositionAndRotation(f.Pos, f.Rotation);
            }
            if (_best.gameObject.activeSelf != showBest) _best.gameObject.SetActive(showBest);
        }

        /// <summary>Small movements of the special things in each world.</summary>
        void Animate(View v, float s, float time)
        {
            var it = v.Item;
            if (v.Arriving) { Arrive(v, s, time); return; }
            switch (it.Kind)
            {
                case ItemKind.Mud: v.T.rotation = v.Rot * Quaternion.Euler(0, -time * 60f, 0); break;
                case ItemKind.Hoop: v.T.rotation = v.Rot * Quaternion.Euler(0, 0, time * 40f + it.S * 9f); break;
                case ItemKind.Bouncer:
                    float after = Mathf.Max(0f, s - it.S) / 9f, wobble = it.Passed && after < 1f ? Mathf.Sin(after * 22f) * (1f - after) * 0.4f : Mathf.Sin(time * 4f) * 0.05f;
                    v.T.localScale = new Vector3(1f - wobble * 0.4f, 1f + wobble, 1f - wobble * 0.4f);
                    break;
                case ItemKind.LowBar:
                    // Vines swing towards the rider and back; the hanging part stays at the same height.
                    if (it.Place == PlaceKind.Jungle && it.Ride != RideKind.Kite) v.T.rotation = v.Rot * Quaternion.Euler(Mathf.Sin(time * 2.4f + it.S) * 7f, 0, 0);
                    break;
                case ItemKind.Block:
                    if (!v.Falling) break;
                    // It has landed long before the rider can reach it.
                    float left = Mathf.Clamp01((it.S - s - FallAhead) / 26f);
                    v.T.position = _path.At(it.S).Point(it.X, FallFrom * left);
                    v.T.rotation = v.Rot * Quaternion.Euler(left * 300f, 0, left * 200f);
                    v.Mark.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(time * 14f));
                    if (left > 0f) break;
                    v.Falling = false;
                    v.Mark.gameObject.SetActive(false);
                    Landed?.Invoke(v.T.position);
                    break;
            }
        }

        /// <summary>A sudden obstacle on its way: bars and rocks drop, walls and pillars rise, and the rest has rolled in from the side.</summary>
        void Arrive(View v, float s, float time)
        {
            var it = v.Item;
            float p = it.Arrived(s), left = 1f - p;
            bool air = it.Ride == RideKind.Kite;
            var f = _path.At(it.S);
            if (it.Kind != ItemKind.Moving)
            {
                float off = it.Kind == ItemKind.Wall || (it.Kind == ItemKind.Block && air) ? -26f * left * left : (it.Kind == ItemKind.Block ? 15f : 11f) * (1f - p * p);
                v.T.position = f.Point(it.X, v.Height + Bank(it, it.X) + off);
            }
            if (v.Mark != null) v.Mark.localScale = Vector3.one * (1.15f + 0.15f * Mathf.Sin(time * 22f));
            if (p < 1f) return;
            v.Arriving = false;
            if (v.Mark != null) v.Mark.gameObject.SetActive(false);
            if (!air) Landed?.Invoke(f.Point(it.X, 0.1f));
        }

        void Show(TrackItem it)
        {
            int model = Key(it);
            View v;
            if (_free[model].Count > 0) v = _free[model].Pop();
            else
            {
                v = new View { Model = model, Go = NewObject(it.Kind.ToString(), _meshes[model]) };
                v.T = v.Go.transform;
                if (it.Kind == ItemKind.Coin) v.Go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            v.Item = it;
            v.Roll = 0f;
            v.LastX = it.XAt(0f);
            float s = it.Kind == ItemKind.Gap ? it.S - it.HalfLength - 0.3f : it.S;
            var f = _path.At(s);
            v.Rot = f.Rotation;
            var rot = v.Rot;
            bool air = it.Ride == RideKind.Kite;
            float h = it.Kind == ItemKind.Bump && air ? (it.Bottom + it.Top) * 0.5f : it.H;
            if (it.Kind == ItemKind.Block && !air)
                rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.Fwd, Vector3.up)) * Quaternion.Euler(0, it.Variant == 2 && it.Place == PlaceKind.Snow ? 0f : it.S * 40f % 30f - 15f, 0);
            else if (it.Kind == ItemKind.Bump && !air) rot *= Quaternion.Euler(0, it.S * 57f % 360f, 0);
            if (it.Kind == ItemKind.LowBar && it.Place == PlaceKind.Jungle && !air) h += WorldModels.VineTop;
            if (it.Kind == ItemKind.Hoop) h += 0.6f;
            v.Height = h;
            v.Arriving = it.IsSudden && it.Arrived(_riderS) < 1f;
            v.T.SetPositionAndRotation(f.Point(it.Kind == ItemKind.Gap ? 0f : it.X, h + Bank(it, it.X)), rot);
            if (it.Kind == ItemKind.Block && it.Variant == 4 && !air)
            {
                v.Rot = rot;
                v.Falling = it.S - _riderS > FallAhead + 5f;
                if (v.Mark == null)
                {
                    v.Mark = NewObject("Target", _target).transform;
                }
                v.Mark.SetPositionAndRotation(f.Point(it.X, 0f), f.Rotation);
                v.Mark.gameObject.SetActive(v.Falling);
            }
            if (v.Arriving)
            {
                if (it.Kind == ItemKind.Block) v.Rot = rot;
                if (!air && (it.Kind == ItemKind.Block || it.Kind == ItemKind.Moving))
                {
                    // A red ring shows at once where it will be.
                    if (v.Mark == null) v.Mark = NewObject("Target", _target).transform;
                    v.Mark.SetPositionAndRotation(f.Point(it.X, Bank(it, it.X)), f.Rotation);
                    v.Mark.gameObject.SetActive(true);
                }
                v.LastX = it.FromX;
                if (it.Kind != ItemKind.Moving) Arrive(v, _riderS, 0f);
            }
            v.T.localScale = Vector3.one * (it.Kind == ItemKind.Block && it.Variant == 0 && it.Place == PlaceKind.Snow ? 1.08f : 1f);
            v.Go.SetActive(true);
            _live.Add(v);
        }
    }
}
