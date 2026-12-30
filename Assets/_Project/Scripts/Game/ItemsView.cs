using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Shows obstacles, coins and orbs with reused objects.</summary>
    public sealed class ItemsView : MonoBehaviour
    {
        sealed class View { public GameObject Go; public Transform T; public TrackItem Item; public int Model; public Quaternion Rot; public Vector3 Base; public float Roll, LastX; }

        const int BumpAt = 4, LowBarAt = 8, FlagsAt = 9, MovingAt = 10, RampAt = 11, CoinAt = 12, OrbAt = 13;

        readonly List<View> _live = new List<View>();
        readonly HashSet<TrackItem> _shown = new HashSet<TrackItem>();
        Stack<View>[] _free;
        Mesh[] _meshes;
        TrackPath _path;
        CourseGenerator _course;
        Material _material;
        Transform _best;
        float _bestS;

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            _path = path; _course = course; _material = material;
            var models = new[]
            {
                Models.PineTree(), Models.Boulder(), Models.Snowman(), Models.LogPile(),
                Models.Bump(0), Models.Bump(1), Models.Bump(2), Models.Bump(3),
                Models.LowBar(), Models.GapFlags(), Models.RollingLog(),
                Models.Ramp(1.35f, Tuning.RampLength, Tuning.RampHeight), Models.Coin(), Models.Orb()
            };
            _meshes = new Mesh[models.Length];
            _free = new Stack<View>[models.Length];
            for (int i = 0; i < models.Length; i++) { _meshes[i] = models[i].ToMesh("Item" + i); _free[i] = new Stack<View>(); }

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

        static int ModelOf(TrackItem it)
        {
            switch (it.Kind)
            {
                case ItemKind.Block: return it.Variant;
                case ItemKind.Bump: return BumpAt + it.Variant;
                case ItemKind.LowBar: return LowBarAt;
                case ItemKind.Gap: return FlagsAt;
                case ItemKind.Moving: return MovingAt;
                case ItemKind.Ramp: return RampAt;
                case ItemKind.Coin: return CoinAt;
                default: return OrbAt;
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
                bool taken = it.Used && (it.Kind == ItemKind.Coin || it.Kind == ItemKind.Orb);
                if (taken || it.S < s - 25f)
                {
                    _shown.Remove(it);
                    Recycle(v);
                    _live[i] = _live[_live.Count - 1];
                    _live.RemoveAt(_live.Count - 1);
                    continue;
                }
                if (it.Kind == ItemKind.Coin) v.T.rotation = v.Rot * Quaternion.Euler(0, time * 170f + it.S * 14f, 0);
                else if (it.Kind == ItemKind.Orb)
                {
                    v.T.rotation = v.Rot * Quaternion.Euler(0, Mathf.Sin(time * 2f) * 25f, time * 90f);
                    v.T.localScale = Vector3.one * (1.15f + 0.12f * Mathf.Sin(time * 7f));
                }
                else if (it.Kind == ItemKind.Moving)
                {
                    float x = it.XAt(time);
                    v.Roll -= (x - v.LastX) / 0.64f * Mathf.Rad2Deg;
                    v.LastX = x;
                    var f = _path.At(it.S);
                    v.T.SetPositionAndRotation(f.Point(x, 0.64f), f.Rotation * Quaternion.Euler(0, 0, v.Roll));
                }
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
            int model = ModelOf(it);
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
            if (it.Kind == ItemKind.Block)
                rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.Fwd, Vector3.up)) * Quaternion.Euler(0, it.Variant == 2 ? 0f : it.S * 40f % 30f - 15f, 0);
            else if (it.Kind == ItemKind.Bump) rot *= Quaternion.Euler(0, it.S * 57f % 360f, 0);
            v.T.SetPositionAndRotation(f.Point(it.Kind == ItemKind.Gap ? 0f : it.X, it.H), rot);
            v.T.localScale = Vector3.one * (it.Kind == ItemKind.Block && it.Variant == 0 ? 1.08f : 1f);
            v.Go.SetActive(true);
            _live.Add(v);
        }
    }
}
