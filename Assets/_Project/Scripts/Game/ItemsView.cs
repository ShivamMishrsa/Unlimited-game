using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Shows obstacles, coins and orbs with reused objects.</summary>
    public sealed class ItemsView : MonoBehaviour
    {
        sealed class View { public GameObject Go; public Transform T; public TrackItem Item; public int Model; public Quaternion Rot; public Vector3 Base; public float Roll, LastX; }

        readonly List<View> _live = new List<View>();
        readonly HashSet<TrackItem> _shown = new HashSet<TrackItem>();
        readonly Dictionary<int, Stack<View>> _free = new Dictionary<int, Stack<View>>();
        readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();
        TrackPath _path;
        CourseGenerator _course;
        Material _material;
        Transform _best;
        float _bestS;

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            _path = path; _course = course; _material = material;
            // Every model is made now, so nothing has to be built during a run.
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
                foreach (ItemKind kind in System.Enum.GetValues(typeof(ItemKind)))
                    for (int kite = 0; kite < 2; kite++)
                        for (int variant = 0; variant < 9; variant++)
                        {
                            var it = new TrackItem { Kind = kind, Place = place, Ride = kite == 1 ? RideKind.Kite : RideKind.Sled, Variant = variant };
                            int key = Key(it);
                            if (_meshes.ContainsKey(key) || (kite == 1 && place != PlaceKind.Canyon)) continue;
                            _meshes[key] = Make(it).ToMesh(kind + " " + place + " " + variant);
                            _free[key] = new Stack<View>();
                        }

            _best = NewObject("Best flag", Models.BestFlag().ToMesh("BestFlag")).transform;
        }

        GameObject NewObject(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = _material;
            return go;
        }

        public void Restart(float bestDistance)
        {
            foreach (var v in _live) Recycle(v);
            _live.Clear();
            _shown.Clear();
            _bestS = bestDistance;
            _best.gameObject.SetActive(false);
        }

        void Recycle(View v) { v.Go.SetActive(false); v.Item = null; _free[v.Model].Push(v); }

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
                case ItemKind.Block: variant = it.Variant % 4; break;
                case ItemKind.Moving: variant = air ? it.Variant % 2 : 0; if (!air) place = 0; break;
                case ItemKind.Launch: variant = it.Variant; place = 0; air = false; break;
                case ItemKind.Coin: variant = Mathf.Min(it.Variant, 1); place = 0; air = false; break;
                case ItemKind.Ramp: case ItemKind.Gap: place = 0; air = false; break;
                case ItemKind.Wall: air = true; place = 0; break;
            }
            return ((int)it.Kind * 10 + place) * 2 * 10 + (air ? 10 : 0) + variant;
        }

        static LowPolyMesh Make(TrackItem it)
        {
            bool air = it.Ride == RideKind.Kite, snow = it.Place == PlaceKind.Snow, river = it.Place == PlaceKind.River;
            int v = it.Variant;
            switch (it.Kind)
            {
                case ItemKind.Bump:
                    return air ? PlaceModels.Bird(v % 2) : snow && v == 4 ? Models.IceHole() : snow ? Models.Bump(v % 4) : river ? PlaceModels.RiverBump(v % 4) : PlaceModels.CanyonBump(v % 4);
                case ItemKind.Block:
                    if (air) return PlaceModels.Spire(-40f, 13f, 0.88f, v % 4 + 1, true);
                    if (river) return PlaceModels.RiverBlock(v % 4);
                    if (!snow) return PlaceModels.CanyonBlock(v % 4);
                    return v % 4 == 0 ? Models.PineTree() : v % 4 == 1 ? Models.Boulder() : v % 4 == 2 ? Models.Snowman() : Models.LogPile();
                case ItemKind.LowBar: return air ? PlaceModels.Arch() : Models.LowBar(snow);
                case ItemKind.Rail: return Models.Rail(v % 2);
                case ItemKind.Power: return PowerIcons.Pickup((PowerKind)(v % Powers.Count));
                case ItemKind.Wall: return PlaceModels.Wall();
                case ItemKind.Gap: return Models.GapFlags();
                case ItemKind.Moving: return air ? PlaceModels.Balloon(v % 2) : Models.RollingLog();
                case ItemKind.Ramp: return Models.Ramp(1.35f, Tuning.RampLength, Tuning.RampHeight);
                case ItemKind.Launch: return PlaceModels.Launch((RideKind)(v / 3), (PlaceKind)(v % 3));
                case ItemKind.Coin: return v > 0 ? Models.Gem() : Models.Coin();
                default: return air ? PlaceModels.WindRing() : river ? PlaceModels.RiverOrb() : Models.Orb();
            }
        }

        public void Follow(float s, float time)
        {
            foreach (var it in _course.Items)
                if (!it.Used && it.S > s - 20f && it.S < s + 170f && _shown.Add(it)) Show(it);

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
                if (it.Kind == ItemKind.Coin)
                {
                    v.T.rotation = v.Rot * Quaternion.Euler(0, time * 170f + it.S * 14f, 0);
                    // Pulled by the magnet.
                    if (it.X != v.LastX) { v.LastX = it.X; v.T.position = _path.At(it.S).Point(it.X, it.H); }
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
                    float x = it.XAt(time);
                    if (it.Ride == RideKind.Kite)
                    {
                        var air = _path.At(it.S);
                        v.T.SetPositionAndRotation(air.Point(x, Mathf.Sin(time * 1.3f) * 0.25f), air.Rotation * Quaternion.Euler(0, time * 20f, (v.LastX - x) * 60f));
                        v.LastX = x;
                        continue;
                    }
                    v.Roll -= (x - v.LastX) / 0.64f * Mathf.Rad2Deg;
                    v.LastX = x;
                    var f = _path.At(it.S);
                    v.T.SetPositionAndRotation(f.Point(x, 0.64f), f.Rotation * Quaternion.Euler(0, 0, v.Roll));
                }
            }

            foreach (var v in _live)
                if (v.Item.Kind == ItemKind.Bump && v.Item.Ride == RideKind.Kite)
                {
                    // Flapping: the wings are part of one mesh, so the whole bird stretches a little.
                    float flap = Mathf.Sin(time * 11f + v.Item.S);
                    v.T.localScale = new Vector3(1f - 0.12f * Mathf.Abs(flap), 1f + 0.75f * flap, 1f);
                }

            bool showBest = _bestS > 60f && _bestS > s - 20f && _bestS < s + 170f;
            if (showBest && !_best.gameObject.activeSelf)
            {
                var f = _path.At(_bestS);
                _best.SetPositionAndRotation(f.Pos, f.Rotation);
            }
            if (_best.gameObject.activeSelf != showBest) _best.gameObject.SetActive(showBest);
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
            v.T.SetPositionAndRotation(f.Point(it.Kind == ItemKind.Gap ? 0f : it.X, h), rot);
            v.T.localScale = Vector3.one * (it.Kind == ItemKind.Block && it.Variant == 0 && it.Place == PlaceKind.Snow ? 1.08f : 1f);
            v.Go.SetActive(true);
            _live.Add(v);
        }
    }
}
