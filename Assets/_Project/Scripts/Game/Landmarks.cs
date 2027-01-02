using System.Threading.Tasks;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// One big sight for each world, far ahead where the slope leads to. It travels with the camera like the mountains, so it is
    /// always there, and it swings in slowly after a bend. When a world ends, its sight sinks into the haze and the next one rises.
    /// </summary>
    public sealed class Landmarks : MonoBehaviour
    {
        const float Far = 420f, Size = 3.5f;
        static readonly int Ahead = Shader.PropertyToID("_SlideAhead"), HazeAmount = Shader.PropertyToID("_HazeAmount"), Power = Shader.PropertyToID("_Power");

        sealed class Sight { public Task<(LowPolyMesh Solid, HaloMesh Light)> Made; public Mesh Solid, Light; }

        readonly Sight[] _sights = new Sight[Worlds.All.Length];
        Transform _front, _back;
        readonly MeshFilter[] _solid = new MeshFilter[2], _light = new MeshFilter[2];
        Material _stone, _glow;
        PlaceKind? _shown;
        float _up, _heading;
        bool _still = true;

        public void Init(Material material, Material halo)
        {
            _stone = new Material(Resources.Load<Material>("Far")); _glow = new Material(halo);
            _front = Group("Landmark", 0);
            _back = Group("Landmark behind", 1);
            // Made beside the game, so the start and a new world never wait for them.
            for (int i = 0; i < _sights.Length; i++)
            {
                var place = (PlaceKind)i;
                _sights[i] = new Sight { Made = Task.Run(() => { var made = LandmarkModels.Of(place); made.Item1.Weld(); return made; }) };
            }
        }

        Transform Group(string label, int i)
        {
            var at = new GameObject(label).transform;
            at.SetParent(transform, false);
            _solid[i] = Part("Solid", _stone);
            _light[i] = Part("Light", _glow);
            return at;
            MeshFilter Part(string name, Material m)
            {
                var go = new GameObject(name);
                go.transform.SetParent(at, false);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                return go.AddComponent<MeshFilter>();
            }
        }

        public void Restart() => _still = true;

        /// <param name="storm">0 to 1: it can hardly be seen in a storm.</param>
        /// <param name="title">The camera looks back up the slope, so the sight has to stand there.</param>
        public void Follow(PlaceKind place, TrackPath path, float s, Vector3 eye, float storm, bool title, float dt)
        {
            // The others are finished one by one while the title is shown, so a new world finds its sight ready.
            if (title && !_still) for (int i = 0; i < _sights.Length; i++) if (_sights[i].Made != null && _sights[i].Made.IsCompleted) { Ready((PlaceKind)i); break; }
            var way = path.At(s + 70f).Fwd;
            float heading = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            _heading = _still ? heading : Mathf.LerpAngle(_heading, heading, 1f - Mathf.Exp(-1.5f * dt));
            if (_shown != place)
            {
                _up = _still || _shown == null ? 0f : Mathf.MoveTowards(_up, 0f, dt / 1.1f);
                if (_up <= 0f && Ready(place))
                {
                    _shown = place;
                    var sight = _sights[(int)place];
                    for (int i = 0; i < 2; i++) { _solid[i].sharedMesh = sight.Solid; _light[i].sharedMesh = sight.Light; }
                    if (_still) _up = 1f;
                }
            }
            else _up = _still ? 1f : Mathf.MoveTowards(_up, 1f, dt / 1.6f);
            if (_shown == place) _still = false;

            float up = Mathf.SmoothStep(0f, 1f, _up), foot = place == PlaceKind.Sky ? Mathf.Sin(Time.time * 0.5f) * 2.5f : place == PlaceKind.Snow ? 4f : 0f;
            var turn = Quaternion.Euler(0f, _heading, 0f);
            Put(_front, turn, -108f + foot - (1f - up) * 110f);
            Put(_back, turn * Quaternion.Euler(0f, 180f, 0f), 62f + foot);
            if (_back.gameObject.activeSelf != title) _back.gameObject.SetActive(title);
            _stone.SetFloat(HazeAmount, Mathf.Lerp(1f, Mathf.Lerp(0.2f, 0.93f, storm), up));
            _glow.SetFloat(Power, up * (1f - 0.8f * storm));
            Shader.SetGlobalVector(Ahead, turn * Vector3.forward);

            void Put(Transform what, Quaternion to, float high)
            {
                what.SetPositionAndRotation(eye + to * new Vector3(0f, 0f, Far) + Vector3.up * high, to);
                what.localScale = Vector3.one * Size;
            }
        }

        /// <summary>The mesh is made ready in the picture before it is needed.</summary>
        bool Ready(PlaceKind place)
        {
            var sight = _sights[(int)place];
            if (sight.Made == null) return true;
            if (!_still && !sight.Made.IsCompleted) return false;
            var (solid, light) = sight.Made.Result;
            sight.Solid = solid.ToMesh("Landmark");
            sight.Light = light.ToMesh("Landmark light");
            sight.Made = null;
            return true;
        }
    }

    /// <summary>Quads of soft light in one mesh.</summary>
    public sealed class HaloMesh
    {
        readonly System.Collections.Generic.List<Vector3> _at = new System.Collections.Generic.List<Vector3>();
        readonly System.Collections.Generic.List<Vector4> _uv = new System.Collections.Generic.List<Vector4>();
        readonly System.Collections.Generic.List<Color32> _color = new System.Collections.Generic.List<Color32>();

        /// <summary>A round light that faces the slope.</summary>
        public HaloMesh Spot(Vector3 at, float wide, float high, int color, float strong, float flicker = 0f)
        {
            float phase = at.x * 1.7f + at.y * 0.9f;
            var c = Models.C(color); c.a = (byte)(Mathf.Clamp01(strong) * 255f);
            Corner(-1, -1); Corner(-1, 1); Corner(1, 1); Corner(1, -1);
            return this;
            void Corner(float x, float y) { _at.Add(at + new Vector3(x * wide, y * high, 0)); _uv.Add(new Vector4(x, y, flicker, phase)); _color.Add(c); }
        }

        /// <summary>A beam from a lamp, leaning to the side.</summary>
        public HaloMesh Beam(Vector3 from, float length, float lean, float wide, int color, float strong, float flicker = 0f)
        {
            var c = Models.C(color); c.a = (byte)(Mathf.Clamp01(strong) * 255f);
            Vector3 along = new Vector3(Mathf.Sin(lean * Mathf.Deg2Rad), Mathf.Cos(lean * Mathf.Deg2Rad), 0), side = new Vector3(along.y, -along.x, 0);
            void Corner(Vector3 p, float x, float y) { _at.Add(p); _uv.Add(new Vector4(x, y, flicker, from.x)); _color.Add(c); }
            // Two strips that share the middle line, so it stays straight.
            for (int k = -1; k <= 1; k += 2)
            {
                Corner(from, 0, 0.1f); Corner(from + along * length, 0, 1f); Corner(from + along * length + side * (wide * k), k, 1f); Corner(from + side * (wide * 0.12f * k), k, 0.1f);
            }
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(_at); m.SetUVs(0, _uv); m.SetColors(_color);
            var tris = new int[_at.Count / 4 * 6];
            for (int i = 0; i < _at.Count / 4; i++) { int t = i * 6, v = i * 4; tris[t] = v; tris[t + 1] = v + 1; tris[t + 2] = v + 2; tris[t + 3] = v; tris[t + 4] = v + 2; tris[t + 5] = v + 3; }
            m.triangles = tris;
            m.RecalculateBounds();
            m.UploadMeshData(true);
            return m;
        }
    }
}
