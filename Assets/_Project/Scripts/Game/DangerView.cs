using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What chases the rider: a growing snowball, a flood wave or a dark storm.</summary>
    public sealed class DangerView : MonoBehaviour
    {
        Transform _ball, _wave, _storm;
        readonly float[] _out = new float[3];
        float _x, _roll, _gap, _overTime, _under;
        Material _material;
        float _frozen;
        public float Radius { get; private set; }
        public Vector3 Contact { get; private set; }

        public void Init(Material shared)
        {
            var material = _material = new Material(shared);
            var m = new LowPolyMesh();
            m.Ball(Vector3.zero, Vector3.one, 2, Models.Snow, 0.045f);
            // Things it has picked up on the way.
            var rng = new System.Random(4);
            for (int i = 0; i < 11; i++)
            {
                var dir = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f).normalized;
                m.At = Matrix4x4.TRS(dir * 0.9f, Quaternion.FromToRotation(Vector3.up, dir), Vector3.one);
                if (i % 3 == 0) m.Cone(Vector3.zero, 0.05f, 0.03f, 0.42f, 5, Models.WoodDark);
                else if (i % 3 == 1) m.Ball(Vector3.zero, Vector3.one * 0.2f, 1, Models.Rock, 0.1f);
                else m.Cone(Vector3.zero, 0.2f, 0f, 0.42f, 6, Models.Pine, Models.PineDark);
            }
            _ball = new GameObject("Snowball").transform;
            _ball.SetParent(transform, false);
            _ball.gameObject.AddComponent<MeshFilter>().sharedMesh = m.ToMesh("Snowball");
            _ball.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            _wave = Part("Wave", PlaceModels.Wave(), material);
            _storm = Part("Storm", PlaceModels.Storm(), material);
        }

        Transform Part(string label, LowPolyMesh mesh, Material material)
        {
            var t = new GameObject(label).transform;
            t.SetParent(transform, false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.ToMesh(label);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        /// <summary>It grows as it rolls.</summary>
        public static float RadiusAt(float s) => Mathf.Lerp(1.25f, 2.6f, Mathf.Sqrt(Mathf.Clamp01(s / 3000f)));

        public void Restart(PlaceKind place)
        {
            for (int i = 0; i < 3; i++) _out[i] = i == (int)place ? 1f : 0f;
            _x = 0f; _roll = 0f; _gap = Tuning.DangerStart; _overTime = 0f; _under = 0f; _frozen = 0f;
            _material.SetColor("_Glow", Color.clear);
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
            if (frost != _frozen) { _frozen = frost; _material.SetColor("_Glow", new Color(0.32f, 0.75f, 1f, 0.72f * frost)); }
            speed *= 1f - _frozen;
            _x = Mathf.Lerp(_x, sim.X * 0.85f, 1f - Mathf.Exp(-3.5f * dt));
            float s = sim.S - Radius - 0.5f - _gap * 0.55f;
            var f = path.At(s);
            float bounce = Mathf.Abs(Mathf.Sin(s * 0.35f)) * 0.12f;
            _roll += speed * dt / Radius * Mathf.Rad2Deg;
            float height = sim.Gliding ? Mathf.Max(0f, sim.H) : 0f;
            for (int i = 0; i < 3; i++) _out[i] = Mathf.MoveTowards(_out[i], i == (int)sim.Span.Place ? 1f : 0f, dt * 1.6f);

            Put(_ball, _out[0], Radius);
            _ball.SetPositionAndRotation(f.Point(_x, Radius * 0.94f + bounce), f.Rotation * Quaternion.Euler(_roll, 0, 0));
            Put(_wave, _out[1], Radius * 1.05f);
            _wave.SetPositionAndRotation(f.Point(_x * 0.3f, -0.15f + Mathf.Sin(sim.Time * 5f) * 0.12f), f.Rotation * Quaternion.Euler(Mathf.Sin(sim.Time * 3f) * 4f, 0, 0));
            Put(_storm, _out[2], Radius * 0.95f);
            // Lightning flickers by flipping the bolts from side to side.
            float flip = Mathf.PerlinNoise(sim.Time * 9f, 3f) > 0.5f ? 1f : -1f;
            // Behind a glider it stays low, so it never hides the rider, and rises only for the final strike.
            float low = sim.Gliding && !sim.Over ? Mathf.Clamp01((_gap - 0.3f) / 1.5f) : 0f;
            _under = Mathf.Lerp(_under, low, 1f - Mathf.Exp(-7f * dt));
            _storm.SetPositionAndRotation(f.Point(_x, height + Radius * Mathf.Lerp(1.25f, -1.5f, _under)), f.Rotation * Quaternion.Euler(0, Mathf.Sin(sim.Time * 2f) * 12f, Mathf.Sin(sim.Time * 3.1f) * 5f));
            var size = _storm.localScale;
            size.x *= flip;
            _storm.localScale = size;
            Contact = f.Point(_x, height + 0.2f);
        }

        static void Put(Transform t, float out01, float scale)
        {
            bool on = out01 > 0.01f;
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            t.localScale = Vector3.one * (scale * Mathf.Max(0.01f, Mathf.SmoothStep(0f, 1f, out01)));
        }
    }
}
