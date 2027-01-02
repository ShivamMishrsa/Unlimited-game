using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Beams of light beside the slope: sun through the air, light from above in the cave, searchlights in the city. One mesh, one draw.</summary>
    public sealed class LightShafts : MonoBehaviour
    {
        const int Most = 12;
        const float Gap = 11f;
        static readonly Color32[] Lamps = { Models.C(0xFF5AD0), Models.C(0x50E6FF), Models.C(0xA070FF) };

        readonly Vector3[] _verts = new Vector3[Most * 4];
        readonly Color32[] _colors = new Color32[Most * 4];
        readonly Vector3[] _uv = new Vector3[Most * 4];
        Mesh _mesh;
        MeshRenderer _draw;

        public void Init(Material material)
        {
            var tris = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 1; tris[i * 6 + 2] = i * 4 + 2;
                tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 2; tris[i * 6 + 5] = i * 4 + 3;
            }
            _mesh = new Mesh { name = "Light shafts" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts; _mesh.SetUVs(0, _uv); _mesh.colors32 = _colors; _mesh.triangles = tris;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _draw = gameObject.AddComponent<MeshRenderer>();
            _draw.sharedMaterial = material;
            _draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static float Pick(int i, float k) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.547f, 1f);

        /// <param name="sun">Where the sun is.</param>
        /// <param name="sweep">0: all beams come from the sun. 1: they are searchlights that turn slowly.</param>
        public void Follow(TrackPath path, float s, Vector3 eye, Vector3 sun, float strong, float sweep, int count)
        {
            bool on = strong > 0.01f && count > 0;
            if (_draw.enabled != on) _draw.enabled = on;
            if (!on) return;
            count = Mathf.Min(count, Most);
            // The closest beams cover the most of the picture, so slow phones start further away.
            int first = Mathf.FloorToInt(s / Gap) + (count < 6 ? 2 : 1);
            float reach = (count + (count < 6 ? 2 : 0)) * Gap;
            for (int i = 0; i < Most; i++)
            {
                // Every beam has its own place beside the slope, so it stands still while the rider passes.
                int n = first + i, v = i * 4;
                float at = n * Gap, away = at - s;
                // They appear and go softly, one after the other.
                float shown = i >= count ? 0f : Mathf.Clamp01((reach - away) / 30f) * Mathf.Lerp(1f, 0.4f, away / reach);
                float side = (n & 1) == 0 ? -1f : 1f, x = side * Mathf.Lerp(5.2f, 13f, Pick(n, 1f));
                var f = path.At(at);
                Vector3 foot = f.Point(x, -1.5f);
                float t = Time.time * 0.35f + n * 1.7f;
                Vector3 lamp = (f.Up + f.Right * (Mathf.Sin(t) * 0.5f) + f.Fwd * (Mathf.Cos(t * 0.8f) * 0.2f)).normalized;
                // From the side of the sun, but never towards the eye, where they would vanish.
                Vector3 from = (f.Up + f.Right * (Mathf.Sign(Vector3.Dot(sun, f.Right)) * 0.62f) + f.Fwd * 0.1f).normalized;
                Vector3 way = Vector3.Slerp(from, lamp, sweep);
                float high = Mathf.Lerp(16f, 26f, Pick(n, 2f)), wide = Mathf.Lerp(1.1f, 3f, Pick(n, 3f)) * Mathf.Lerp(1f, 0.6f, sweep);
                Vector3 across = Vector3.Cross(way, foot + way * (high * 0.4f) - eye).normalized * wide;
                // Sunbeams are as wide above as below; a searchlight opens up.
                float top = Mathf.Lerp(1.2f, 2.6f, sweep);
                _verts[v] = foot - across; _verts[v + 1] = foot + way * high - across * top; _verts[v + 2] = foot + way * high + across * top; _verts[v + 3] = foot + across;
                Color32 c = Lamps[(n % 3 + 3) % 3];
                c.a = (byte)(Mathf.Clamp01(strong * shown) * 255f);
                for (int k = 0; k < 4; k++) { _colors[v + k] = c; _uv[v + k] = new Vector3(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : 0f, n % 64 * 0.137f); }
            }
            _mesh.vertices = _verts;
            _mesh.SetUVs(0, _uv);
            _mesh.colors32 = _colors;
            _mesh.RecalculateBounds();
        }
    }
}
