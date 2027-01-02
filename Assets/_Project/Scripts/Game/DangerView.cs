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
        Transform _beam;
        /// <summary>Where the front of the danger is on the path, and how high.</summary>
        public float FrontS { get; private set; }
        public float FrontHeight { get; private set; }
        /// <summary>The middle of its foot.</summary>
        public Vector3 Centre { get; private set; }
        float _frozen;
        public float Radius { get; private set; }
        public Vector3 Contact { get; private set; }
        /// <summary>0 to 1: how far it is shown closer than it is. Only to look at, the rules do not know.</summary>
        public float Scare;

        public void Init(Material shared)
        {
            _material = new Material(shared);
            _dust = new Material(shared);
            _dust.EnableKeyword("_FADE");
            // The big ball comes with an avalanche: lumps of snow that roll and jump beside it.
            var snow = new LowPolyMesh[13];
            for (int i = 0; i < snow.Length; i++) snow[i] = i == 0 ? DangerModels.Snowball() : DangerModels.SnowLump(i);
            Build(PlaceKind.Snow, snow);
            Build(PlaceKind.Dunes, DangerModels.SandWhirl(false), DangerModels.SandWhirl(true), DangerModels.SandWhirl(false), DangerModels.SandWhirl(false));
            Build(PlaceKind.Volcano, LavaWave());
            Build(PlaceKind.Town, Flood());
            var elephant = DangerModels.Elephant();
            Build(PlaceKind.Jungle, elephant, elephant, elephant, elephant, elephant);
            var ice = new LowPolyMesh[14];
            for (int i = 0; i < ice.Length; i++) ice[i] = DangerModels.IceChunk(i);
            Build(PlaceKind.IceCave, ice);
            Build(PlaceKind.Canyon, Thunder(false));
            Build(PlaceKind.Sky, Thunder(true));
            var rotor = WorldModels.Rotor();
            Build(PlaceKind.City, DangerModels.Drone(), rotor, rotor, rotor, rotor);
        }

        static Color32 C(int hex, byte lit = 255) => Models.C(hex, lit);
        public static LowPolyMesh LavaWave() => DangerModels.Wave(C(0xE2461A, 40), C(0xFF6A1E, 20), WorldModels.LavaHot, C(0x7A2418), false);
        public static LowPolyMesh Flood() => DangerModels.Wave(C(0x6B5638), C(0x8A7450), C(0xE6DFCB), C(0x4E3F2A), true);
        public static LowPolyMesh Thunder(bool sky) => sky ? DangerModels.Storm(C(0x7664B4), C(0x5C4C9A), C(0xC3B4F0)) : DangerModels.Storm(C(0x4B4F68), C(0x3A3D55), C(0x7A7F9C));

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
            if (place != PlaceKind.City) return;
            // A searchlight that sweeps over the slope in front of the drone.
            var cone = new LowPolyMesh();
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f, b = (i + 1) / 18f * Mathf.PI * 2f;
                Color32 bright = Models.C(0xFFF0C8, 90), dim = Models.C(0xFFF0C8, 0);
                Vector3 P(float t, float r, float z) => new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, z);
                cone.Quad(P(b, 0.12f, 0.5f), P(b, 2.2f, 9f), P(a, 2.2f, 9f), P(a, 0.12f, 0.5f), bright, dim);
            }
            _beam = new GameObject("Beam").transform;
            _beam.SetParent(root, false);
            _beam.gameObject.AddComponent<MeshFilter>().sharedMesh = cone.ToMesh("Beam");
            var light = _beam.gameObject.AddComponent<MeshRenderer>();
            light.sharedMaterial = new Material(Resources.Load<Material>("Glow"));
            light.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
            if (!sim.Over) _gap = Mathf.Lerp(sim.DangerDistance, Mathf.Min(sim.DangerDistance, 5.4f), Scare);
            else
            {
                // It rolls on over the place of the crash, then slows down.
                _overTime += dt;
                speed = Mathf.Lerp(15f, 0f, _overTime / 1.5f);
                if (sim.End == RunEnd.Fell) speed = Mathf.Min(speed, Mathf.Max(0f, (_gap - 2f) * 5f));
                _gap -= speed * dt;
            }
            // Frozen: pale blue, and it stops turning.
            float frost = Mathf.MoveTowards(_frozen, sim.DangerFrozen ? 1f : 0f, dt * 3f);
            if (frost != _frozen) { _frozen = frost; SetGlow(new Color(0.32f, 0.75f, 1f, 0.72f * frost)); }
            speed *= 1f - _frozen;
            _x = Mathf.Lerp(_x, sim.X * 0.85f, 1f - Mathf.Exp(-3.5f * dt));
            float s = sim.S - Radius - 0.5f - _gap * 0.55f;
            FrontS = s;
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
                // Far behind the camera nobody sees it, but it would still be drawn for its shadow.
                bool on = _out[i] > 0.01f && (sim.Over || _gap < Tuning.DangerNear + 2f);
                if (_roots[i].gameObject.activeSelf != on) _roots[i].gameObject.SetActive(on);
                if (on) Move((PlaceKind)i, _roots[i], _parts[i], f, Radius, Mathf.Max(0.01f, Mathf.SmoothStep(0f, 1f, _out[i])), height, bounce);
            }
            FrontHeight = Mathf.Max(0f, height - 3f * _under);
            Contact = f.Point(_x, height + 0.2f);
            Centre = _roots[(int)sim.Span.Place].position;
        }

        void SetGlow(Color color) { _material.SetColor("_Glow", color); _dust.SetColor("_Glow", color); }

        void Move(PlaceKind place, Transform root, Transform[] parts, in TrackFrame f, float size, float shown, float height, float bounce)
        {
            float t = _clock, scale = size, x = _x, h = 0f;
            var turn = Quaternion.identity;
            switch (place)
            {
                case PlaceKind.Snow:
                    parts[0].localPosition = new Vector3(0, 0.94f + bounce / size, 0);
                    parts[0].localRotation = Quaternion.Euler(_roll, 0, 0);
                    for (int i = 1; i < parts.Length; i++)
                    {
                        float big = 0.24f + 0.34f * ((i * 7 % 12) / 11f), side = i % 2 == 0 ? 1f : -1f;
                        float hop = Mathf.Abs(Mathf.Sin(t * (3.2f - big * 2f) + i * 1.7f));
                        parts[i].localPosition = new Vector3(side * (1f + (i + 1) / 2 * 0.36f), big * 0.8f + hop * 0.42f, -0.35f + 0.45f * Mathf.Sin(t * 1.1f + i * 2.3f));
                        parts[i].localRotation = Quaternion.Euler(_roll / big * 0.6f, i * 47f, i * 20f);
                        parts[i].localScale = Vector3.one * big;
                    }
                    break;
                case PlaceKind.Dunes:
                    scale = size * 0.95f;
                    parts[0].localRotation = Quaternion.Euler(0, t * 150f, Mathf.Sin(t * 2f) * 4f);
                    parts[1].localRotation = Quaternion.Euler(0, -t * 230f, 0);
                    for (int i = 2; i < 4; i++)
                    {
                        float k = i == 2 ? -1f : 1f;
                        parts[i].localPosition = new Vector3((2.5f + 0.4f * Mathf.Sin(t * 1.3f + i)) * k, 0, -0.5f + 0.3f * Mathf.Sin(t * 1.9f + i));
                        parts[i].localRotation = Quaternion.Euler(0, t * 190f * k, Mathf.Sin(t * 2.4f + i) * 7f);
                        parts[i].localScale = new Vector3(0.75f, 1.35f, 0.75f);
                    }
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
                    scale = size * 1.02f;
                    x = _x * 0.7f;
                    for (int i = 0; i < parts.Length; i++)
                    {
                        float step = t * 9f + i * 2.1f;
                        parts[i].localPosition = new Vector3((i - 2) * 1.2f, Mathf.Abs(Mathf.Sin(step)) * 0.16f - 0.06f, i % 2 == 1 ? -0.75f : i == 2 ? -0.3f : 0.1f);
                        parts[i].localRotation = Quaternion.Euler(Mathf.Sin(step * 2f) * 7f, (2 - i) * 4f, Mathf.Sin(step) * 4f);
                        parts[i].localScale = Vector3.one * (i == 2 ? 1.05f : 0.92f);
                    }
                    break;
                case PlaceKind.IceCave:
                    // Pieces of the roof that tumble over each other.
                    for (int i = 0; i < parts.Length; i++)
                    {
                        float step = t * 1.5f + i * 0.37f, k = Mathf.Repeat(step, 1f);
                        float side = ((i * 5 % 14) - 6.5f) * 0.42f;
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
            // The wave and the storm reach over the whole slope.
            if (place == PlaceKind.Volcano || place == PlaceKind.Town) s.x *= Mathf.Max(1f, 7.2f / (2.9f * scale));
            if (place == PlaceKind.Canyon || place == PlaceKind.Sky) s.x *= 1.45f;
            if (place == PlaceKind.City && _beam != null) _beam.localRotation = Quaternion.Euler(16f + Mathf.Sin(t * 1.1f) * 5f, Mathf.Sin(t * 1.6f) * 17f, 0);
            // Lightning flickers by flipping the bolts from side to side.
            if ((place == PlaceKind.Canyon || place == PlaceKind.Sky) && Mathf.PerlinNoise(t * 9f, 3f) <= 0.5f) s.x = -s.x;
            root.localScale = s;
        }
    }
}
