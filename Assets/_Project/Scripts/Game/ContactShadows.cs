using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>A soft dark spot under the rider and under everything on the track. All of them are one mesh, so they cost one draw.</summary>
    public sealed class ContactShadows : MonoBehaviour
    {
        const int Max = 48;
        const float Ahead = 85f;

        readonly Vector3[] _verts = new Vector3[Max * 4];
        readonly Color32[] _colors = new Color32[Max * 4];
        Mesh _mesh;
        int _n;
        CourseGenerator _course;

        public void Init(CourseGenerator course)
        {
            _course = course;
            var uv = new Vector2[Max * 4];
            var tris = new int[Max * 6];
            for (int i = 0; i < Max; i++)
            {
                uv[i * 4] = new Vector2(-1, -1); uv[i * 4 + 1] = new Vector2(-1, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, -1);
                int[] t = { 0, 1, 2, 0, 2, 3 };
                for (int k = 0; k < 6; k++) tris[i * 6 + k] = i * 4 + t[k];
            }
            _mesh = new Mesh { name = "Contact shadows" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts; _mesh.uv = uv; _mesh.colors32 = _colors; _mesh.triangles = tris;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Resources.Load<Material>("Contact");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Add(in TrackFrame f, float x, float h, float wide, float along, float dark)
        {
            if (_n >= Max) return;
            // On the walls of the ice cave the spot lies as steep as the wall.
            float left = h, right = h;
            float bank = _course.BankAmount(_s);
            if (bank > 0f) { float mid = CourseGenerator.Bank(x, bank); left += CourseGenerator.Bank(x - wide, bank) - mid; right += CourseGenerator.Bank(x + wide, bank) - mid; }
            int i = _n++ * 4;
            // On a river it lies on the waves.
            float w = h < 0.3f ? Waves.Amount(_course, _s) : 0f, up = w > 0f ? 0.07f : 0.03f;
            _verts[i] = f.Point(x - wide, left + up + Waves.Height(w, x - wide, _s - along)) - f.Fwd * along; _verts[i + 1] = f.Point(x - wide, left + up + Waves.Height(w, x - wide, _s + along)) + f.Fwd * along;
            _verts[i + 2] = f.Point(x + wide, right + up + Waves.Height(w, x + wide, _s + along)) + f.Fwd * along; _verts[i + 3] = f.Point(x + wide, right + up + Waves.Height(w, x + wide, _s - along)) - f.Fwd * along;
            var c = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(dark) * 255f));
            _colors[i] = _colors[i + 1] = _colors[i + 2] = _colors[i + 3] = c;
        }

        float _s;

        public void Follow(RunSimulation sim, TrackPath path)
        {
            _n = 0;
            var here = path.At(sim.S);
            transform.position = Vector3.zero;
            // The rider: smaller and softer with height, so it shows where the landing will be.
            if (!sim.Over && !float.IsNaN(sim.GroundBelow) && !sim.Gliding)
            {
                _s = sim.S;
                float up = Mathf.Max(0f, sim.H - sim.GroundBelow), k = 1f / (1f + up * 0.35f);
                float size = (sim.Ride == RideKind.Tube ? 1.05f : 0.66f) * (sim.Has(PowerKind.Giant) ? 1.8f : 1f);
                Add(here, sim.X, sim.GroundBelow, size * (0.75f + 0.25f * k), (sim.Ride == RideKind.Tube ? 1.05f : 1.15f) * (0.75f + 0.25f * k), 0.85f * k);
            }
            var items = _course.Items;
            for (int i = 0; i < items.Count && _n < Max; i++)
            {
                var it = items[i];
                if (it.S > sim.S + Ahead + 20f) break;
                if (it.Used || it.Smashed || it.S > sim.S + Ahead || it.S < sim.S - 9f || it.Ride == RideKind.Kite || it.Arrived(sim.S) < 1f) continue;
                float wide, along, dark;
                switch (it.Kind)
                {
                    case ItemKind.Block: case ItemKind.Bump: wide = Mathf.Max(0.62f, it.HalfWidth) * 1.35f + 0.1f; along = it.HalfLength * 1.35f + 0.25f; dark = 0.8f; break;
                    case ItemKind.Moving: wide = it.HalfWidth * 1.2f + 0.1f; along = 0.85f; dark = 0.75f; break;
                    case ItemKind.Rail: case ItemKind.Deck: wide = it.HalfWidth * 1.3f; along = it.HalfLength * 1.12f; dark = 0.6f; break;
                    case ItemKind.Coin: if (it.H > 1.6f) continue; wide = 0.42f; along = 0.22f; dark = 0.4f; break;
                    case ItemKind.Power: case ItemKind.Orb: wide = 0.8f; along = 0.45f; dark = 0.45f; break;
                    default: continue;
                }
                _s = it.S;
                float x = it.XAt(sim.MoveTime);
                Add(path.At(it.S), x, CourseGenerator.Bank(x, _course.BankAmount(it.S)), wide, along, dark);
            }
            for (int i = _n * 4; i < _verts.Length; i++) _verts[i] = here.Pos;
            _mesh.vertices = _verts;
            _mesh.colors32 = _colors;
            _mesh.RecalculateBounds();
        }
    }
}
