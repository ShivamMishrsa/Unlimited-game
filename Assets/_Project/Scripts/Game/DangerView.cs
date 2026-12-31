using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What chases the rider. Every world has its own: a snowball, a sandstorm, lava, a flood, elephants, falling ice, storms or a drone.</summary>
    public sealed class DangerView : MonoBehaviour
    {
        // One root for each world, with its moving parts below it.
        readonly Transform[] _roots = new Transform[Places.Count];
        readonly Transform[][] _parts = new Transform[Places.Count][];
        readonly float[] _out = new float[Places.Count];
        float _clock, _x, _roll, _gap, _overTime, _under;
        Material _material, _dust;
        float _frozen;
        public float Radius { get; private set; }
        public Vector3 Contact { get; private set; }

        public void Init(Material shared)
        {
            _material = new Material(shared);
            _dust = new Material(shared);
            _dust.EnableKeyword("_FADE");
            Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
            Build(PlaceKind.Snow, WorldModels.Snowball());
            Build(PlaceKind.Dunes, WorldModels.SandWhirl(false), WorldModels.SandWhirl(true));
            Build(PlaceKind.Volcano, PlaceModels.Wave(C(0xE2461A, 40), C(0xFF6A1E, 20), WorldModels.LavaHot, C(0x7A2418)));
            Build(PlaceKind.Town, PlaceModels.Wave(C(0x3F7C9C), C(0x5694B2), C(0xDCEEF5), C(0x2C566E), true));
            var elephant = WorldModels.Elephant();
            Build(PlaceKind.Jungle, elephant, elephant, elephant);
            var ice = new LowPolyMesh[8];
            for (int i = 0; i < ice.Length; i++) ice[i] = WorldModels.IceChunk(i);
            Build(PlaceKind.IceCave, ice);
            Build(PlaceKind.Canyon, PlaceModels.Storm(C(0x4B4F68), C(0x3A3D55), C(0x7A7F9C)));
            Build(PlaceKind.Sky, PlaceModels.Storm(C(0x7664B4), C(0x5C4C9A), C(0xC3B4F0)));
            var rotor = WorldModels.Rotor();
            Build(PlaceKind.City, WorldModels.Drone(), rotor, rotor, rotor, rotor);
        }

        void Build(PlaceKind place, params LowPolyMesh[] models)
        {
            var root = new GameObject(place + " danger").transform;
            root.SetParent(transform, false);
            root.gameObject.SetActive(false);
            var parts = new Transform[models.Length];
            for (int i = 0; i < models.Length; i++)
            {
                var t = parts[i] = new GameObject("Part").transform;
                t.SetParent(root, false);
                var mesh = models[i].ToMesh(place + " danger");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                Surfaces.Dress(t.gameObject.AddComponent<MeshRenderer>(), mesh, place == PlaceKind.Dunes ? _dust : _material);
            }
            _roots[(int)place] = root;
            _parts[(int)place] = parts;
        }

        /// <summary>It grows as it rolls.</summary>
        public static float RadiusAt(float s) => Mathf.Lerp(1.25f, 2.6f, Mathf.Sqrt(Mathf.Clamp01(s / 3000f)));

        public void Restart(PlaceKind place)
        {
            for (int i = 0; i < _out.Length; i++) _out[i] = i == (int)place ? 1f : 0f;
            _x = 0f; _roll = 0f; _gap = Tuning.DangerStart; _overTime = 0f; _under = 0f; _frozen = 0f;
            SetGlow(Color.clear);
        }

        public void Follow(RunSimulation sim, TrackPath path, float dt)
        {
            Radius = RadiusAt(sim.S);
            float speed = sim.Speed;
            if (!sim.Over) _gap = sim.DangerDistance;
            else
            {
                // It rolls on over the place of the crash, then slows down.
                _overTime += dt;
                speed = Mathf.Lerp(15f, 0f, _overTime / 1.5f);
                if (sim.End == RunEnd.Fell) speed = Mathf.Min(speed, Mathf.Max(0f, (_gap - 2f) * 5f));
                _gap -= speed * dt;
            }
            // Frozen: pale blue, and it stops turning.
            float frost = Mathf.MoveTowards(_frozen, sim.Has(PowerKind.Freeze) ? 1f : 0f, dt * 3f);
            if (frost != _frozen) { _frozen = frost; SetGlow(new Color(0.32f, 0.75f, 1f, 0.72f * frost)); }
            speed *= 1f - _frozen;
            _x = Mathf.Lerp(_x, sim.X * 0.85f, 1f - Mathf.Exp(-3.5f * dt));
            float s = sim.S - Radius - 0.5f - _gap * 0.55f;
            var f = path.At(s);
            float bounce = Mathf.Abs(Mathf.Sin(s * 0.35f)) * 0.12f;
            _roll += speed * dt / Radius * Mathf.Rad2Deg;
            _clock += dt * (1f - _frozen);
            float height = sim.Gliding ? Mathf.Max(0f, sim.H) : 0f;
            for (int i = 0; i < _out.Length; i++) _out[i] = Mathf.MoveTowards(_out[i], i == (int)sim.Span.Place ? 1f : 0f, dt * 1.6f);

            // Behind a glider it stays low, so it never hides the rider, and rises only for the final strike.
            float low = sim.Gliding && !sim.Over ? Mathf.Clamp01((_gap - 0.3f) / 1.5f) : 0f;
            _under = Mathf.Lerp(_under, low, 1f - Mathf.Exp(-7f * dt));
            for (int i = 0; i < _roots.Length; i++)
            {
                bool on = _out[i] > 0.01f;
                if (_roots[i].gameObject.activeSelf != on) _roots[i].gameObject.SetActive(on);
                if (on) Move((PlaceKind)i, _roots[i], _parts[i], f, Radius, Mathf.Max(0.01f, Mathf.SmoothStep(0f, 1f, _out[i])), height, bounce);
            }
            Contact = f.Point(_x, height + 0.2f);
        }

        void SetGlow(Color color) { _material.SetColor("_Glow", color); _dust.SetColor("_Glow", color); }

        void Move(PlaceKind place, Transform root, Transform[] parts, in TrackFrame f, float size, float shown, float height, float bounce)
        {
            float t = _clock, scale = size, x = _x, h = 0f;
            var turn = Quaternion.identity;
            switch (place)
            {
                case PlaceKind.Snow:
                    h = size * 0.94f + bounce;
                    turn = Quaternion.Euler(_roll, 0, 0);
                    break;
                case PlaceKind.Dunes:
                    scale = size * 0.95f;
                    parts[0].localRotation = Quaternion.Euler(0, t * 150f, Mathf.Sin(t * 2f) * 4f);
                    parts[1].localRotation = Quaternion.Euler(0, -t * 230f, 0);
                    break;
                case PlaceKind.Volcano:
                case PlaceKind.Town:
                    scale = size * 1.05f;
                    x = _x * 0.3f;
                    h = -0.15f + Mathf.Sin(t * (place == PlaceKind.Town ? 5f : 3f)) * 0.12f;
                    turn = Quaternion.Euler(Mathf.Sin(t * 3f) * 4f, 0, 0);
                    break;
                case PlaceKind.Jungle:
                    // Three elephants, out of step with each other.
                    scale = size * 1.15f;
                    x = _x * 0.7f;
                    for (int i = 0; i < parts.Length; i++)
                    {
                        float step = t * 9f + i * 2.1f;
                        parts[i].localPosition = new Vector3((i - 1) * 1.3f, Mathf.Abs(Mathf.Sin(step)) * 0.16f - 0.06f, i == 1 ? -0.75f : 0.1f);
                        parts[i].localRotation = Quaternion.Euler(Mathf.Sin(step * 2f) * 7f, (1 - i) * 5f, Mathf.Sin(step) * 4f);
                        parts[i].localScale = Vector3.one * (i == 1 ? 1.05f : 0.95f);
                    }
                    break;
                case PlaceKind.IceCave:
                    // Pieces of the roof that tumble over each other.
                    for (int i = 0; i < parts.Length; i++)
                    {
                        float step = t * 1.5f + i * 0.37f, k = Mathf.Repeat(step, 1f);
                        float side = ((i * 5 % 8) - 3.5f) * 0.42f;
                        parts[i].localPosition = new Vector3(side, 0.4f + 5.5f * k * (1f - k) * (i % 2 == 0 ? 0.28f : 0.18f) + (i % 3) * 0.24f, -0.9f + 1.3f * k);
                        parts[i].localRotation = Quaternion.Euler(step * 290f, i * 50f, step * 70f);
                        parts[i].localScale = Vector3.one * (0.85f + (i % 3) * 0.16f);
                    }
                    break;
                case PlaceKind.City:
                    scale = size * 0.95f;
                    h = height + size * Mathf.Lerp(1.15f, -1.1f, _under) + Mathf.Sin(t * 3f) * 0.1f;
                    turn = Quaternion.Euler(12f, Mathf.Sin(t * 1.7f) * 8f, Mathf.Sin(t * 2.3f) * 6f);
                    for (int k = 0; k < 4; k++)
                    {
                        parts[k + 1].localPosition = new Vector3((k & 1) == 0 ? -1.05f : 1.05f, 0.34f, (k & 2) == 0 ? -0.7f : 0.7f);
                        parts[k + 1].localRotation = Quaternion.Euler(0, t * 1300f * ((k & 1) == 0 ? 1f : -1f), 0);
                    }
                    break;
                default:
                    scale = size * 0.95f;
                    h = height + size * Mathf.Lerp(1.25f, -1.5f, _under);
                    turn = Quaternion.Euler(0, Mathf.Sin(t * 2f) * 12f, Mathf.Sin(t * 3.1f) * 5f);
                    break;
            }
            root.SetPositionAndRotation(f.Point(x, h), f.Rotation * turn);
            var s = Vector3.one * (scale * shown);
            // Lightning flickers by flipping the bolts from side to side.
            if ((place == PlaceKind.Canyon || place == PlaceKind.Sky) && Mathf.PerlinNoise(t * 9f, 3f) <= 0.5f) s.x = -s.x;
            root.localScale = s;
        }
    }
}
