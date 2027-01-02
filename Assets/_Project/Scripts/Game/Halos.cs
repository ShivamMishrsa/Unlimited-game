using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The soft shine around coins, gems, powers and flames. All of them are one mesh, so they cost one draw.</summary>
    public sealed class Halos : MonoBehaviour
    {
        const int Max = 56;
        const float Ahead = 75f;

        static readonly Color32 Coin = Models.C(0xFFB52A), Gem = Models.C(0x5FE6FF), Orb = Models.C(0xFF8A2A);

        readonly Vector3[] _verts = new Vector3[Max * 4];
        readonly Color32[] _colors = new Color32[Max * 4];
        readonly Vector4[] _uv = new Vector4[Max * 4];
        readonly List<Vector4> _places = new List<Vector4>(8);
        readonly List<Color> _shades = new List<Color>(8);
        Mesh _mesh;
        CourseGenerator _course;
        Vector3 _right, _up, _eye;
        int _n;

        public void Init(CourseGenerator course, Material material)
        {
            _course = course;
            var tris = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                int[] t = { 0, 1, 2, 0, 2, 3 };
                for (int k = 0; k < 6; k++) tris[i * 6 + k] = i * 4 + t[k];
            }
            _mesh = new Mesh { name = "Halos" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts; _mesh.SetUVs(0, _uv); _mesh.colors32 = _colors; _mesh.triangles = tris;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A light for this picture only, like a flame.</summary>
        public void Light(Vector3 at, float size, Color color) { _places.Add(new Vector4(at.x, at.y, at.z, size)); _shades.Add(color); }

        void Add(Vector3 at, float size, Color32 color, float strong, float flicker, float phase, float closer = 0.35f)
        {
            if (_n >= Max) return;
            // Closer to the eye, so neither the thing itself nor the ground cuts through it.
            // It gets smaller by the same part, so it looks as big as before.
            var way = _eye - at;
            float far = Mathf.Max(way.magnitude, closer + 0.5f);
            at += way / far * closer;
            size *= 1f - closer / far;
            Vector3 x = _right * size, y = _up * size;
            int i = _n++ * 4;
            _verts[i] = at - x - y; _verts[i + 1] = at - x + y; _verts[i + 2] = at + x + y; _verts[i + 3] = at + x - y;
            color.a = (byte)(Mathf.Clamp01(strong) * 255f);
            for (int k = 0; k < 4; k++) { _colors[i + k] = color; _uv[i + k] = new Vector4(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f, flicker, phase); }
        }

        /// <summary>After the camera has moved.</summary>
        public void Follow(RunSimulation sim, TrackPath path, Transform eye)
        {
            _n = 0;
            _right = eye.right; _up = eye.up; _eye = eye.position;
            for (int i = 0; i < _places.Count; i++) { Vector3 at = _places[i]; Add(at, _places[i].w, _shades[i], _shades[i].a, 0.15f, i * 2f, _places[i].w * 1.7f); }
            _places.Clear(); _shades.Clear();
            var items = _course.Items;
            for (int i = 0; i < items.Count && _n < Max; i++)
            {
                var it = items[i];
                if (it.S > sim.S + Ahead + 20f) break;
                if (it.Used || it.Smashed || it.S > sim.S + Ahead || it.S < sim.S - 5f || it.Arrived(sim.S) < 1f) continue;
                // They come up softly in the distance and are gone before they fill the screen.
                float away = it.S - sim.S, k = Mathf.Clamp01((Ahead - away) / 25f) * Mathf.Clamp01((away + 5f) / 6f);
                float size, strong, flicker, h = it.H; Color32 color;
                switch (it.Kind)
                {
                    case ItemKind.Coin: bool gem = it.Variant > 0; size = gem ? 1.25f : 0.85f; strong = gem ? 0.7f : 0.27f; flicker = gem ? 0.3f : 0.22f; color = gem ? Gem : Coin; break;
                    case ItemKind.Power: size = 1.9f; strong = 0.75f; flicker = 0.2f; color = PowerIcons.ColorOf((PowerKind)(it.Variant % Powers.Count)); break;
                    case ItemKind.Orb: size = 1.6f; strong = 0.7f; flicker = 0.25f; color = Orb; break;
                    default: continue;
                }
                float x = it.XAt(sim.MoveTime);
                if (it.Ride != RideKind.Kite) h += CourseGenerator.Bank(x, _course.BankAmount(it.S));
                // A row of coins lights up one after the other, like a wave that runs towards the rider.
                Add(path.At(it.S).Point(x, h), size, color, strong * k, flicker, it.S * 0.55f);
            }
            for (int i = _n * 4; i < _verts.Length; i++) _verts[i] = _eye;
            _mesh.vertices = _verts;
            _mesh.colors32 = _colors;
            _mesh.SetUVs(0, _uv);
            _mesh.RecalculateBounds();
        }
    }
}
