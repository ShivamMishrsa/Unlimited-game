using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Boards with arrows on the outside of every sharp bend, so it can be seen from far away.</summary>
    public sealed class BendView : MonoBehaviour
    {
        const int Boards = 6;
        const float Side = 5.5f, Between = 9f, SeenFrom = 165f;

        readonly Transform[,] _boards = new Transform[2, Boards];
        readonly MeshFilter[,] _filters = new MeshFilter[2, Boards];
        readonly int[] _shown = { -1, -1 };
        readonly Mesh[] _arrow = new Mesh[2];
        TrackPath _path;
        CourseGenerator _course;
        int _seed;

        public void Init(TrackPath path, CourseGenerator course, Material material)
        {
            _path = path; _course = course;
            for (int i = 0; i < 2; i++) _arrow[i] = Board(i == 0 ? 1f : -1f).ToMesh("Arrow board");
            for (int b = 0; b < 2; b++)
                for (int i = 0; i < Boards; i++)
                {
                    var go = new GameObject("Arrow board");
                    go.transform.SetParent(transform, false);
                    _filters[b, i] = go.AddComponent<MeshFilter>();
                    _filters[b, i].sharedMesh = _arrow[0];
                    Surfaces.Dress(go.AddComponent<MeshRenderer>(), _arrow[0], material);
                    go.SetActive(false);
                    _boards[b, i] = go.transform;
                }
        }

        /// <param name="way">1 = the arrow points to the right.</param>
        static LowPolyMesh Board(float way)
        {
            var m = new LowPolyMesh();
            Color32 red = Models.C(0xE8262E), white = Models.C(0xFFFFFF, 90), post = Models.C(0x3A3F4A);
            m.Cone(new Vector3(0, -1.2f, 0.06f), 0.07f, 0.06f, 2.7f, 6, post);
            m.Box(new Vector3(0, 1.75f, 0), new Vector3(1.5f, 1f, 0.08f), red);
            for (int i = 0; i < 2; i++)
                for (int k = -1; k <= 1; k += 2)
                    m.Place(new Vector3((i * 0.52f - 0.24f) * way, 1.75f + 0.17f * k, -0.05f), new Vector3(0, 0, -45f * k * way)).Box(Vector3.zero, new Vector3(0.56f, 0.15f, 0.05f), white);
            return m.Place(Vector3.zero);
        }

        public void Restart(int seed)
        {
            _seed = seed;
            _shown[0] = _shown[1] = -1;
            foreach (var t in _boards) t.gameObject.SetActive(false);
        }

        public void Follow(float s)
        {
            int next = Bends.IndexAt(_seed, s + SeenFrom);
            if (next < 0 || _shown[next & 1] == next) return;
            int b = next & 1;
            _shown[b] = next;
            float start = Bends.StartOf(_seed, next), side = Bends.SideOf(_seed, next);
            for (int i = 0; i < Boards; i++)
            {
                float at = start + 4f + i * Between;
                var span = _course.SpanAt(at);
                bool free = true;
                foreach (var it in _course.Items)
                {
                    if (it.S > at + 20f) break;
                    if ((it.Kind == ItemKind.Gap || it.Kind == ItemKind.Launch) && Mathf.Abs(it.S - at) < it.HalfLength + 1.5f) free = false;
                }
                var t = _boards[b, i];
                t.gameObject.SetActive(free);
                if (!free) continue;
                var f = _path.At(at);
                float x = -side * Side, h = span.Ride == RideKind.Kite ? Tuning.KiteCruise - 1f : CourseGenerator.Bank(x, _course.BankAmount(at));
                _filters[b, i].sharedMesh = _arrow[side > 0f ? 0 : 1];
                // Turned a little towards the rider who is coming.
                t.SetPositionAndRotation(f.Point(x, h), f.Rotation * Quaternion.Euler(0, -14f * side, 0));
            }
        }
    }
}
