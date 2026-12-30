using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Kai on the sled: leaning, tucking, jumping, tricks and the tumble at the end.</summary>
    public sealed class RiderView : MonoBehaviour
    {
        Transform _lean, _body, _head, _armL, _armR, _sled;
        readonly Transform[] _scarf = new Transform[4];
        TrailRenderer[] _tracks;
        float _roll, _pitch, _tuck, _squash, _yaw, _endTime, _h;
        Vector3 _endVelocity, _endSpin;
        int _trickKind;
        bool _landed;
        public Vector3 Feet { get; private set; }

        public void Init(Material material, Material trackMaterial)
        {
            _lean = Pivot("Lean", transform, Vector3.zero);
            _sled = Part("Sled", _lean, Vector3.zero, Sled(), material);
            _body = Part("Body", _lean, new Vector3(0, 0.34f, -0.18f), Body(), material);
            _head = Part("Head", _body, new Vector3(0, 0.66f, 0.02f), Head(), material);
            _armL = Part("Arm L", _body, new Vector3(-0.27f, 0.5f, 0.02f), Arm(), material);
            _armR = Part("Arm R", _body, new Vector3(0.27f, 0.5f, 0.02f), Arm(), material);
            Transform parent = _body;
            for (int i = 0; i < _scarf.Length; i++)
            {
                var m = new LowPolyMesh().Box(new Vector3(0, 0, -0.11f), new Vector3(0.17f - i * 0.02f, 0.05f, 0.24f), i % 2 == 0 ? Models.Yellow : Models.Orange);
                parent = _scarf[i] = Part("Scarf", parent, i == 0 ? new Vector3(0.13f, 0.55f, -0.17f) : new Vector3(0, 0, -0.21f), m, material);
            }

            _tracks = new TrailRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var t = Pivot("Track", transform, new Vector3(i == 0 ? -0.27f : 0.27f, 0.03f, -0.5f));
                t.localRotation = Quaternion.Euler(-90f, 0, 0);
                var trail = t.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = trackMaterial;
                trail.alignment = LineAlignment.TransformZ;
                trail.time = 0.9f;
                trail.minVertexDistance = 0.4f;
                trail.widthMultiplier = 0.17f;
                trail.startColor = new Color(0.47f, 0.64f, 0.88f, 0.75f);
                trail.endColor = new Color(0.47f, 0.64f, 0.88f, 0f);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _tracks[i] = trail;
            }
        }

        static Transform Pivot(string label, Transform parent, Vector3 pos)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Transform Part(string label, Transform parent, Vector3 pos, LowPolyMesh mesh, Material material)
        {
            var t = Pivot(label, parent, pos);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.ToMesh(label);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        static LowPolyMesh Sled()
        {
            var m = new LowPolyMesh();
            for (int i = 0; i < 4; i++)
                m.Box(new Vector3(-0.27f + i * 0.18f, 0.27f, -0.02f), new Vector3(0.16f, 0.06f, 1.3f), i % 2 == 0 ? Models.Red : Models.C(0xF45B4E));
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.28f * k, 0.06f, -0.08f), new Vector3(0.07f, 0.08f, 1.3f), Models.WoodLight);
                // Runners that curl up at the front.
                m.Place(new Vector3(0.28f * k, 0.15f, 0.64f), new Vector3(-45, 0, 0)).Box(Vector3.zero, new Vector3(0.07f, 0.08f, 0.32f), Models.WoodLight);
                m.Place(new Vector3(0.28f * k, 0.36f, 0.74f), new Vector3(-85, 0, 0)).Box(Vector3.zero, new Vector3(0.07f, 0.08f, 0.24f), Models.WoodLight);
                m.Place(Vector3.zero);
                m.Box(new Vector3(0.28f * k, 0.17f, 0.35f), new Vector3(0.06f, 0.18f, 0.08f), Models.Wood);
                m.Box(new Vector3(0.28f * k, 0.17f, -0.45f), new Vector3(0.06f, 0.18f, 0.08f), Models.Wood);
            }
            m.Box(new Vector3(0, 0.46f, 0.75f), new Vector3(0.66f, 0.06f, 0.06f), Models.Wood);
            return m;
        }

        static LowPolyMesh Body()
        {
            var m = new LowPolyMesh();
            // Kneeling legs, jacket and a small backpack.
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.15f * k, 0.04f, 0.12f), new Vector3(0.21f, 0.2f, 0.6f), Models.Navy, 0.85f);
                m.Box(new Vector3(0.15f * k, 0.02f, -0.27f), new Vector3(0.19f, 0.16f, 0.26f), Models.WoodDark, 0.85f);
            }
            m.Cone(new Vector3(0, 0.08f, 0), 0.31f, 0.21f, 0.5f, 8, Models.Teal);
            m.Cone(new Vector3(0, 0.08f, 0), 0.325f, 0.315f, 0.09f, 8, Models.White);
            m.Cone(new Vector3(0, 0.55f, 0), 0.23f, 0.23f, 0.12f, 8, Models.Yellow);
            m.Box(new Vector3(0, 0.34f, -0.29f), new Vector3(0.32f, 0.36f, 0.17f), Models.Orange, 0.85f);
            m.Box(new Vector3(0, 0.29f, -0.385f), new Vector3(0.2f, 0.14f, 0.05f), Models.Yellow);
            return m;
        }

        static LowPolyMesh Head()
        {
            var m = new LowPolyMesh();
            m.Ball(new Vector3(0, 0.2f, 0), new Vector3(0.25f, 0.24f, 0.25f), 1, Models.Skin);
            m.Ball(new Vector3(0, 0.17f, -0.05f), new Vector3(0.262f, 0.235f, 0.235f), 1, Models.C(0x5A3320));
            m.Cone(new Vector3(0, 0.23f, -0.01f), 0.285f, 0.275f, 0.1f, 9, Models.White);
            m.Cone(new Vector3(0, 0.32f, -0.01f), 0.265f, 0.15f, 0.16f, 9, Models.Orange);
            m.Cone(new Vector3(0, 0.48f, -0.01f), 0.15f, 0.03f, 0.07f, 9, Models.Orange);
            m.Ball(new Vector3(0, 0.6f, -0.01f), Vector3.one * 0.1f, 1, Models.White);
            m.Box(new Vector3(0, 0.2f, 0.2f), new Vector3(0.36f, 0.13f, 0.12f), Models.Navy);
            m.Box(new Vector3(0, 0.2f, 0.255f), new Vector3(0.29f, 0.09f, 0.04f), Models.C(0x6FE3F5, 90));
            return m;
        }

        static LowPolyMesh Arm()
        {
            var m = new LowPolyMesh();
            m.Box(new Vector3(0, -0.02f, 0.21f), new Vector3(0.14f, 0.15f, 0.44f), Models.Teal);
            m.Ball(new Vector3(0, -0.02f, 0.47f), Vector3.one * 0.105f, 1, Models.Red);
            return m;
        }

        public void Restart()
        {
            _roll = _pitch = _tuck = _squash = _yaw = _h = 0f;
            _endTime = -1f;
            _landed = false;
            _lean.localPosition = Vector3.zero;
            _lean.localRotation = Quaternion.identity;
            _lean.gameObject.SetActive(true);
        }

        public void ClearTracks() { foreach (var t in _tracks) t.Clear(); }

        public void ShiftTracks(Vector3 offset)
        {
            foreach (var t in _tracks)
                for (int i = 0; i < t.positionCount; i++) t.SetPosition(i, t.GetPosition(i) + offset);
        }

        public void OnEvent(RunEventKind kind)
        {
            if (kind == RunEventKind.Land) _squash = 1f;
            else if (kind == RunEventKind.Jump || kind == RunEventKind.RampLaunch) _squash = -0.7f;
            else if (kind == RunEventKind.TrickStart) _trickKind = (_trickKind + 1) % 3;
        }

        public void Follow(RunSimulation sim, TrackPath path, float dt)
        {
            var frame = path.At(sim.S);
            if (sim.Over) { Tumble(sim, frame, dt); return; }

            // Getting onto a ramp from the side is a step in the rules, but should look smooth.
            _h = sim.Grounded && sim.H > _h ? Mathf.MoveTowards(_h, sim.H, dt * 9f + sim.Speed * dt * 0.3f) : sim.H;
            Feet = frame.Point(sim.X, _h);
            transform.SetPositionAndRotation(Feet, frame.Rotation);

            float blend = 1f - Mathf.Exp(-14f * dt);
            _roll = Mathf.Lerp(_roll, -sim.SideSpeed * 2.9f, blend);
            _yaw = Mathf.Lerp(_yaw, sim.SideSpeed * 2.6f, blend);
            float pitch = sim.Grounded ? (sim.H > 0.05f ? -13f : 0f) : Mathf.Clamp(-sim.VerticalSpeed * 2.2f, -20f, 24f);
            _pitch = Mathf.Lerp(_pitch, pitch, blend);
            _tuck = Mathf.Lerp(_tuck, sim.Tucked ? 1f : 0f, 1f - Mathf.Exp(-22f * dt));
            _squash = Mathf.Lerp(_squash, 0f, 1f - Mathf.Exp(-9f * dt));

            float trick = sim.InTrick ? Mathf.SmoothStep(0f, 1f, sim.TrickProgress) * 360f : 0f;
            Vector3 spin = _trickKind == 0 ? new Vector3(-trick, 0, 0) : _trickKind == 1 ? new Vector3(0, trick, 0) : new Vector3(0, 0, trick);
            // Flips turn around the middle of the body, not around the feet.
            var centre = new Vector3(0, 0.6f, 0);
            var spinRot = Quaternion.Euler(spin);
            _lean.localPosition = centre - spinRot * centre;
            _lean.localRotation = spinRot * Quaternion.Euler(_pitch, _yaw, _roll);

            float bob = sim.Grounded ? Mathf.Sin(sim.S * 0.9f) * 0.012f : 0f;
            _body.localPosition = new Vector3(0, 0.34f + bob - _tuck * 0.02f, -0.18f - _tuck * 0.1f);
            _body.localRotation = Quaternion.Euler(14f + _tuck * 62f, 0, -_roll * 0.35f);
            _body.localScale = new Vector3(1f + _squash * 0.1f, 1f - _squash * 0.16f, 1f + _squash * 0.1f);
            _head.localRotation = Quaternion.Euler(-10f - _tuck * 48f, _yaw * 0.6f, 0);

            float air = sim.Grounded ? 0f : 1f;
            float spread = sim.InTrick ? 80f : air * 38f;
            _armL.localRotation = Quaternion.Slerp(_armL.localRotation, Quaternion.Euler(28f - spread * 0.7f, -spread + 8f, 0), blend);
            _armR.localRotation = Quaternion.Slerp(_armR.localRotation, Quaternion.Euler(28f - spread * 0.7f, spread - 8f, 0), blend);

            for (int i = 0; i < _scarf.Length; i++)
            {
                float wave = Mathf.Sin(sim.Time * 13f - i * 1.1f);
                _scarf[i].localRotation = Quaternion.Euler(wave * 13f + (i == 0 ? 8f - _tuck * 60f : 0f) - _pitch * 0.3f, Mathf.Sin(sim.Time * 9f - i) * 9f - _yaw * 0.5f, 0);
            }
            foreach (var t in _tracks) t.emitting = sim.Grounded;
        }

        void Tumble(RunSimulation sim, TrackFrame frame, float dt)
        {
            if (_endTime < 0f)
            {
                _endTime = 0f;
                foreach (var t in _tracks) t.emitting = false;
                switch (sim.End)
                {
                    case RunEnd.Fell: _endVelocity = new Vector3(0, -2f, 8f); _endSpin = new Vector3(150, 20, 30); break;
                    case RunEnd.Caught: _endVelocity = new Vector3(1.5f, 7.5f, 9f); _endSpin = new Vector3(-420, 60, 140); break;
                    default: _endVelocity = new Vector3(sim.X > 0 ? -1.6f : 1.6f, 6.5f, -3.5f); _endSpin = new Vector3(-330, 80, 170); break;
                }
            }
            _endTime += dt;
            var p = _lean.localPosition;
            _endVelocity.y -= 20f * dt;
            p += _endVelocity * dt;
            float floor = sim.End == RunEnd.Fell ? -9f : 0.15f - sim.H;
            if (p.y < floor)
            {
                p.y = floor;
                _endVelocity = Vector3.Scale(_endVelocity, new Vector3(0.6f, -0.32f, 0.6f));
                _endSpin *= 0.45f;
                _landed = sim.End != RunEnd.Fell;
            }
            _lean.localPosition = p;
            _lean.localRotation *= Quaternion.Euler(_endSpin * dt);
            // Always come to rest lying on one side, next to the track.
            if (_landed) _lean.localRotation = Quaternion.Slerp(_lean.localRotation, Quaternion.Euler(8f, 35f, 104f), 1f - Mathf.Exp(-7f * dt));
            Feet = transform.TransformPoint(new Vector3(p.x, 0, p.z));
        }
    }
}
