using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The growing snowball behind the rider.</summary>
    public sealed class DangerView : MonoBehaviour
    {
        Transform _ball;
        float _x, _roll, _gap, _overTime;
        public float Radius { get; private set; }
        public Vector3 Contact { get; private set; }

        public void Init(Material material)
        {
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
        }

        public void Restart() { _x = 0f; _roll = 0f; _gap = Tuning.DangerStart; _overTime = 0f; }

        public void Follow(RunSimulation sim, TrackPath path, float dt)
        {
            Radius = Mathf.Lerp(1.6f, 2.3f, Mathf.Clamp01(sim.S / 2500f));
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
            _x = Mathf.Lerp(_x, sim.X * 0.85f, 1f - Mathf.Exp(-3.5f * dt));
            float s = sim.S - Radius - 0.5f - _gap * 0.55f;
            var f = path.At(s);
            float bounce = Mathf.Abs(Mathf.Sin(s * 0.35f)) * 0.12f;
            _roll += speed * dt / Radius * Mathf.Rad2Deg;
            _ball.SetPositionAndRotation(f.Point(_x, Radius * 0.94f + bounce), f.Rotation * Quaternion.Euler(_roll, 0, 0));
            _ball.localScale = Vector3.one * Radius;
            Contact = f.Point(_x, 0.2f);
        }
    }
}
