using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What the big power of each rider looks like: a wave of light when it starts, then something of its own.</summary>
    public sealed class BigView : MonoBehaviour
    {
        static readonly Color32[] Colors =
        {
            Models.C(0xFFA51F), Models.C(0xB56CFF), Models.C(0xFF4FA0), Models.C(0xFFC81E),
            Models.C(0x3FC4FF), Models.C(0xFFE93A), Models.C(0x7FE0FF), Models.C(0x5CD94E)
        };
        public static Color32 ColorOf(CharacterKind who) => Colors[(int)who];

        Transform _shell, _wave, _halo, _own, _leaf;
        readonly Transform[] _bolts = new Transform[4];
        Material _light, _waveLight, _material;
        float _out, _waveAge = 9f;
        int _who = -1;

        public void Init(Material solid)
        {
            _material = solid;
            var glow = Resources.Load<Material>("Glow");
            _light = new Material(glow); _light.SetFloat("_Rim", 1f); _light.SetFloat("_Solid", 0.75f);
            _waveLight = new Material(glow); _waveLight.SetFloat("_Solid", 0.6f);
            Color32 white = Models.C(0xFFFFFF);
            _shell = Part("Shell", new LowPolyMesh().Of(Surface.Plain).Ball(Vector3.zero, Vector3.one, 4, white), _light);
            _shell.localPosition = new Vector3(0, 0.75f, 0);
            var ring = new LowPolyMesh();
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f, b = (i + 1) / 40f * Mathf.PI * 2f;
                Color32 none = white; none.a = 0;
                Vector3 P(float r, float t) => new Vector3(Mathf.Cos(t) * r, 0.08f, Mathf.Sin(t) * r);
                ring.Quad(P(0.55f, a), P(1f, a), P(1f, b), P(0.55f, b), none, white);
                ring.Quad(P(0.55f, b), P(1f, b), P(1f, a), P(0.55f, a), none, white);
            }
            var flat = ring.ToMesh("Wave");
            _wave = Part("Wave", null, _waveLight); _wave.GetComponent<MeshFilter>().sharedMesh = flat;
            _halo = Part("Halo", null, _waveLight); _halo.GetComponent<MeshFilter>().sharedMesh = flat;
            _own = Part("Own", null, solid);
            for (int i = 0; i < _bolts.Length; i++) { _bolts[i] = Part("Spark", Spark(i), _waveLight); _bolts[i].localPosition = new Vector3(0, 0.7f, 0); }
            _leaf = Part("Leaf", Leaf(), solid);
            Hide();
        }

        Transform Part(string label, LowPolyMesh mesh, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh?.ToMesh(label);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (material != _material) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>A few jagged lines of electricity that reach forward and to the sides.</summary>
        static LowPolyMesh Spark(int seed)
        {
            var m = new LowPolyMesh();
            var rng = new System.Random(seed * 31 + 7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int n = 0; n < 6; n++)
            {
                float way = R(-1.1f, 1.1f);
                Vector3 at = new Vector3(Mathf.Sin(way), R(-0.2f, 0.4f), Mathf.Cos(way)) * 0.7f, step = new Vector3(Mathf.Sin(way), 0.02f, Mathf.Cos(way)) * R(0.4f, 0.75f);
                for (int i = 0; i < 7; i++)
                {
                    var to = at + step + new Vector3(R(-0.3f, 0.3f), R(-0.22f, 0.22f), R(-0.1f, 0.1f));
                    float w = 0.05f * (1f - i / 8f);
                    m.Sheet(at - Vector3.up * w, at + Vector3.up * w, to, Models.C(0xFFFFFF));
                    m.Sheet(at - Vector3.right * w, at + Vector3.right * w, to, Models.C(0xFFFFFF));
                    at = to;
                }
            }
            return m;
        }

        /// <summary>Coco's glider: one huge banana leaf with a rib, bent down at both ends.</summary>
        static LowPolyMesh Leaf()
        {
            var m = new LowPolyMesh();
            m.Of(Surface.Cloth);
            const int n = 14;
            Vector3 P(int i, float side)
            {
                float k = i / (float)n * 2f - 1f, wide = 0.62f * Mathf.Pow(Mathf.Max(0f, 1f - k * k), 0.55f);
                return new Vector3(k * 1.75f, -0.42f * k * k - Mathf.Abs(side) * 0.16f, side * wide);
            }
            Color32 dark = Models.C(0x2E8B34), light = Models.C(0x7BD24A);
            for (int i = 0; i < n; i++)
                for (int k = -1; k <= 1; k += 2)
                {
                    var c = (i & 1) == 0 ? dark : light;
                    m.Sheet(P(i, 0), P(i, k), P(i + 1, k), c);
                    m.Sheet(P(i, 0), P(i + 1, k), P(i + 1, 0), c);
                }
            m.Of(Surface.Wood);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = P(i, 0), b = P(i + 1, 0);
                m.Tube(Models.C(0xB9D86A), 6, Vector2.one, new Vector4(a.x, a.y, a.z, 0.035f), new Vector4(b.x, b.y, b.z, 0.035f));
            }
            for (int k = -1; k <= 1; k += 2) m.Tube(Models.C(0x8A5A3C), 6, Vector2.one, new Vector4(0.75f * k, -0.1f, 0, 0.022f), new Vector4(0.3f * k, -1.25f, 0.1f, 0.022f));
            return m;
        }

        /// <summary>Things that circle around the rider.</summary>
        static LowPolyMesh Own(CharacterKind who)
        {
            var m = new LowPolyMesh();
            void Around(int count, float radius, System.Action<int> add)
            {
                for (int i = 0; i < count; i++)
                {
                    m.Place(Quaternion.Euler(0, i * 360f / count, 0) * new Vector3(0, 0, -radius), new Vector3(0, i * 360f / count, 0));
                    add(i);
                }
                m.Place(Vector3.zero);
            }
            switch (who)
            {
                case CharacterKind.Kai:
                    for (int i = 0; i < 5; i++) m.Append(PowerIcons.Badge(PowerKind.Shield, 0.3f), Matrix4x4.TRS(Quaternion.Euler(0, i * 72f, 0) * new Vector3(0, 0, -1.35f), Quaternion.Euler(0, i * 72f, 0), Vector3.one));
                    break;
                case CharacterKind.Luna:
                    Around(7, 1.3f, i => Star(m, i % 2 == 0 ? 0.2f : 0.13f, Models.C(i % 2 == 0 ? 0xFFE27A : 0xE2C2FF, 20)));
                    break;
                case CharacterKind.Max:
                    var kinds = new[] { PowerKind.Magnet, PowerKind.Shield, PowerKind.DoubleScore };
                    for (int i = 0; i < 6; i++) m.Append(PowerIcons.Pickup(kinds[i % 3]), Matrix4x4.TRS(Quaternion.Euler(0, i * 60f, 0) * new Vector3(0, 0, -1.45f), Quaternion.Euler(0, i * 60f, 0), Vector3.one * 0.42f));
                    break;
                case CharacterKind.Zuri:
                    for (int i = 0; i < 8; i++) m.Append(i % 2 == 0 ? Models.Gem() : Models.Coin(), Matrix4x4.TRS(Quaternion.Euler(0, i * 45f, 0) * new Vector3(0, i % 2 * 0.35f, -1.35f), Quaternion.Euler(0, i * 45f, 0), Vector3.one * 0.55f));
                    break;
                case CharacterKind.Yuki:
                    m.Round = false;
                    m.Of(Surface.Ice);
                    for (int i = 0; i < 9; i++)
                    {
                        m.Place(Quaternion.Euler(0, i * 40f, 0) * new Vector3(0, i % 3 * 0.22f - 0.2f, -1.3f), new Vector3(i * 17f % 30f, i * 40f, i * 23f % 40f - 20f));
                        m.Cone(Vector3.zero, 0.1f, 0f, 0.34f, 6, Models.C(0xE4F8FF));
                        m.Cone(Vector3.zero, 0.1f, 0f, -0.2f, 6, Models.C(0x86CDF4));
                    }
                    m.Place(Vector3.zero);
                    break;
            }
            return m;
        }

        static void Star(LowPolyMesh m, float size, Color32 c)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 P(int k) { float a = k * 36f * Mathf.Deg2Rad, r = k % 2 == 0 ? size : size * 0.45f; return new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0); }
                Vector3 front = new Vector3(0, 0, -size * 0.3f);
                m.Tri(P(i), P(i + 1), front, c); m.Tri(P(i + 1), P(i), -front, c);
            }
        }

        public void Hide() { _out = 0f; _waveAge = 9f; Show(0f, 0f); }

        /// <summary>The wave of light at the start.</summary>
        public void Begin() => _waveAge = 0f;

        public void Follow(RunSimulation sim, float dt)
        {
            if (!sim.Kit.Big.HasValue) { if (_out > 0f) Hide(); return; }
            var who = sim.Kit.Big.Value;
            if (_who != (int)who)
            {
                _who = (int)who;
                var filter = _own.GetComponent<MeshFilter>();
                if (filter.sharedMesh != null) Destroy(filter.sharedMesh);
                var own = Own(who);
                filter.sharedMesh = own.Verts.Count > 0 ? own.ToMesh("Own") : null;
                Color c = ColorOf(who);
                _light.SetColor("_Color", c.linear * 1.25f);
                _waveLight.SetColor("_Color", c.linear * 1.25f);
            }
            _out = Mathf.MoveTowards(_out, sim.BigOn && !sim.Over ? 1f : 0f, dt * 5f);
            _waveAge += dt;
            Show(sim.Time, sim.BigLeft);
        }

        void Show(float time, float left)
        {
            var who = (CharacterKind)Mathf.Max(0, _who);
            bool on = _out > 0.01f, wave = _waveAge < 0.7f;
            // Blinks shortly before it ends.
            float soft = on && left > 0f && left < 0.2f ? 0.55f + 0.45f * Mathf.Sin(time * 26f) : 1f;
            float grow = _out * (1f + 0.4f * Mathf.Sin(_out * Mathf.PI));
            Set(_wave, wave);
            if (wave) { float k = _waveAge / 0.7f; _wave.localScale = Vector3.one * (1f + 9f * Mathf.Sqrt(k)); }
            Set(_halo, on);
            _halo.localScale = Vector3.one * (grow * (1.55f + 0.08f * Mathf.Sin(time * 8f)));
            _waveLight.SetFloat("_Power", (wave ? Mathf.Max(1f - _waveAge / 0.7f, on ? 0.6f : 0f) : 0.6f) * soft);

            Set(_shell, on);
            float size = who == CharacterKind.Kai || who == CharacterKind.Pip ? 1.32f : 1.18f;
            _shell.localScale = new Vector3(size, size, who == CharacterKind.Pip ? size * 1.45f : size) * grow;
            _light.SetFloat("_Power", (who == CharacterKind.Kai ? 1.15f : 0.75f) * soft);

            Set(_own, on && _own.GetComponent<MeshFilter>().sharedMesh != null);
            _own.localScale = Vector3.one * Mathf.Max(0.01f, grow);
            _own.localPosition = new Vector3(0, 0.75f + 0.06f * Mathf.Sin(time * 5f), 0);
            _own.localRotation = Quaternion.Euler(0, time * (who == CharacterKind.Luna ? 420f : 130f), 0);

            Set(_leaf, on && who == CharacterKind.Coco);
            _leaf.localScale = Vector3.one * Mathf.Max(0.01f, grow);
            _leaf.localPosition = new Vector3(0, 2.25f, 0);
            _leaf.localRotation = Quaternion.Euler(-8f, 0, Mathf.Sin(time * 2.6f) * 7f);

            int spark = (int)(Time.time * 18f) % _bolts.Length;
            for (int i = 0; i < _bolts.Length; i++) Set(_bolts[i], on && who == CharacterKind.Bolt && (i == spark || i == (spark + 2) % _bolts.Length));
        }

        static void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
