using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    public sealed class ChaseCamera : MonoBehaviour
    {
        Camera _cam;
        float _x, _h, _near, _air, _shake, _intro, _big, _lean, _gust, _fov = 60f;
        float _turn, _lift, _push, _slow, _dip, _dipSpeed, _roll, _rollSpeed, _over, _overSide;
        Transform _mountains;

        public Camera Camera => _cam;
        public Material FarMaterial { get; private set; }

        public void Init(Material material)
        {
            _cam = gameObject.AddComponent<Camera>();
            _cam.nearClipPlane = 0.2f;
            _cam.farClipPlane = 900f;
            _cam.clearFlags = CameraClearFlags.Skybox;
            gameObject.AddComponent<AudioListener>();

            var far = new Material(Resources.Load<Material>("Far"));
            far.SetFloat("_HazeAmount", 0.62f);
            FarMaterial = far;
            // Far mountains travel with the camera, so they are always on the horizon.
            _mountains = new GameObject("Mountains").transform;
            // Five shapes, turned and stretched differently, look like sixteen and start the game faster.
            var shapes = new Mesh[5];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = Models.Mountain(i).ToMesh("Mountain");
            for (int i = 0; i < 16; i++)
            {
                var go = new GameObject("Mountain");
                go.transform.SetParent(_mountains, false);
                float a = i / 16f * Mathf.PI * 2f + 0.2f, r = 560f + (i % 3) * 60f, size = 120f + (i * 37 % 5) * 26f;
                go.transform.localPosition = new Vector3(Mathf.Sin(a) * r, -175f, Mathf.Cos(a) * r);
                go.transform.localRotation = Quaternion.Euler(0, i * 77f, 0);
                go.transform.localScale = new Vector3(size * 1.3f, size * (1.25f + (i % 4) * 0.24f), size * 1.3f);
                go.AddComponent<MeshFilter>().sharedMesh = shapes[i % shapes.Length];
                var r2 = go.AddComponent<MeshRenderer>();
                r2.sharedMaterial = far;
                r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void Restart(bool intro) { _x = _h = _near = _shake = _air = _big = _lean = _gust = _turn = _lift = _push = _slow = _dip = _dipSpeed = _roll = _rollSpeed = _over = 0f; _intro = intro ? 1f : 0f; }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>The ride came down: the camera sinks for a moment and swings back.</summary>
        public void Land(float hard) => _dipSpeed -= 4.6f * hard;

        /// <summary>Something went by very close. It tips away from that side.</summary>
        public void Nudge(float side) { _rollSpeed -= side * 38f; Shake(0.32f); }

        /// <summary>1 while the shop is open: the rider is shown in the upper half of the screen. 2 leaves room for the kite.</summary>
        public float Stage;
        const float HomeBack = 7f, HomeLens = 40f, HudHome = 800f;
        float _stage;

        /// <summary>0 to 1 in the first seconds of a run: the danger shows itself right behind the rider.</summary>
        public float Scare;

        /// <param name="waiting">True on the title screen: the camera stands behind the rider, who has turned round, and the big sight is in the distance.</param>
        public void Follow(RunSimulation sim, TrackPath path, Vector3 riderFeet, float dt, bool waiting)
        {
            _intro = waiting ? 1f : Mathf.MoveTowards(_intro, 0f, dt / 0.8f);
            _x = Mathf.Lerp(_x, sim.X * Mathf.Lerp(0.9f, 1f, Mathf.Abs(sim.BankTilt)), 1f - Mathf.Exp(-14f * dt));
            _air = Mathf.MoveTowards(_air, sim.Gliding ? 1f : 0f, dt * 1.6f);
            float air = Mathf.SmoothStep(0f, 1f, _air);
            // On the kite the camera goes up and down with the rider, level with the sail and low enough for the bridges.
            _h = Mathf.Lerp(_h, Mathf.Max(0f, sim.H) * Mathf.Lerp(0.45f, 1f, air), 1f - Mathf.Exp(-Mathf.Lerp(7f, 10f, air) * dt));
            _near = Mathf.Lerp(_near, sim.Over ? 0.85f : Mathf.Max(Scare * 0.75f, Mathf.SmoothStep(0f, 1f, sim.DangerCloseness * 1.7f)), 1f - Mathf.Exp(-(Scare > 0f ? 5f : 2.6f) * dt));
            _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            float fast = Mathf.InverseLerp(Tuning.StartSpeed, Tuning.TopSpeed, sim.Speed);

            float back = Mathf.Lerp(6.4f, 11.6f, _near), up = Mathf.Lerp(Mathf.Lerp(3.5f, 2.35f, air), Mathf.Lerp(9.2f, 6.5f, air), _near), ahead = Mathf.Lerp(9f, 5.5f, _near);
            _big = Mathf.MoveTowards(_big, sim.Has(PowerKind.Giant) && !sim.Over ? 1f : 0f, dt * 2f);
            float large = Mathf.SmoothStep(0f, 1f, _big);
            back += large * 2.6f; up += large * 1.5f;
            // Look over a big snowball or wave, never through it.
            float over = _near * (1f - air) * Mathf.Max(0f, DangerView.RadiusAt(sim.S) - 1.5f);
            back += over * 0.9f; up += over * 3.6f;
            var f = path.At(sim.S);
            float calm = 1f - Mathf.SmoothStep(0f, 1f, _intro);
            // Bends: it looks into them early and leans like a rider on a motorbike.
            float bend = Mathf.Clamp(Vector3.SignedAngle(f.Fwd, path.At(sim.S + 20f).Fwd, f.Up) / 34f, -1f, 1f);
            _turn = Mathf.Lerp(_turn, sim.Over ? 0f : bend, 1f - Mathf.Exp(-2.4f * dt));
            // Jumps: further back, so the place to land can be seen.
            _lift = Mathf.Lerp(_lift, !sim.Gliding && !sim.Over ? Mathf.Clamp01((sim.H - 0.25f) / 1.8f) : 0f, 1f - Mathf.Exp(-5f * dt));
            // Every gain in speed pulls it back and opens the view; then it catches up.
            if (_slow <= 0f) _slow = sim.Speed;
            _slow = Mathf.Lerp(_slow, sim.Speed, 1f - Mathf.Exp(-1.4f * dt));
            _push = Mathf.Lerp(_push, sim.Over ? 0f : Mathf.Clamp((sim.Speed - _slow) / 7f, -0.6f, 1.2f), 1f - Mathf.Exp(-6f * dt));
            // Two soft springs: one for landings, one for near misses.
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                _dipSpeed += (-170f * _dip - 17f * _dipSpeed) * step; _dip += _dipSpeed * step;
                _rollSpeed += (-120f * _roll - 13f * _rollSpeed) * step; _roll += _rollSpeed * step;
            }
            back += (_lift * 1.2f + _push * 1.1f) * calm; up += (_lift * 0.35f + _dip) * calm;
            var fb = path.At(sim.S - back * 0.5f);
            // Half of the bend behind keeps the slope centred in curves.
            Vector3 pos = f.Point(_x, up + _h) - Vector3.Slerp(f.Fwd, fb.Fwd, 0.5f) * back;
            Vector3 look = path.At(sim.S + ahead).Point(_x * 0.88f, 0.9f + _h * Mathf.Lerp(0.8f, 0.86f, air));
            look += f.Right * (_turn * 1.5f * calm);
            pos -= f.Right * (_turn * 0.55f * calm);
            // The hand that holds it is never quite still when it goes fast.
            float hand = (0.25f + 0.75f * fast) * calm * (sim.Over ? 0f : 1f);
            pos += f.Right * ((Mathf.PerlinNoise(Time.time * 0.8f, 4f) - 0.5f) * 0.14f * hand) + f.Up * ((Mathf.PerlinNoise(7f, Time.time * 1.1f) - 0.5f) * 0.1f * hand);
            // The end of a run: a slow move around the place where it happened.
            if (sim.Over) { if (_over == 0f) _overSide = _x > 0f ? 1f : -1f; _over = Mathf.Min(_over + dt, 2.6f); }
            else _over = Mathf.MoveTowards(_over, 0f, dt * 4f);       // after a second chance it swings back behind the rider
            if (_over > 0f && !waiting)
            {
                var middle = f.Point(_x, 0.6f + _h);
                pos = middle + Quaternion.AngleAxis(_overSide * Mathf.Lerp(26f, 8f, air) * Mathf.SmoothStep(0f, 1f, _over / 2.6f), f.Up) * (pos - middle) * Mathf.Lerp(1f, 0.86f, Mathf.SmoothStep(0f, 1f, _over / 2f));
                look = Vector3.Lerp(look, middle, Mathf.SmoothStep(0f, 1f, _over / 0.9f) * 0.75f);
            }

            float lens = 0f;
            if (_intro > 0f)
            {
                float k = Mathf.SmoothStep(0f, 1f, _intro);
                // Towards the big sight, which stands where the slope leads to.
                var way = path.At(sim.S + 70f).Fwd;
                var ahead0 = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(f.Fwd, Vector3.up), Vector3.ProjectOnPlane(way, Vector3.up), Vector3.up), f.Up) * f.Fwd;
                Vector3 homePos = f.Point(Mathf.Sin(Time.time * 0.45f) * 0.25f, 0.75f) - ahead0 * HomeBack;
                // The feet of the rider stand just above the goals and the buttons, on short and on long screens.
                float high = 1080f / Mathf.Min(_cam.aspect, 0.5625f), feetAt = HudHome / high;
                Vector3 toFeet = riderFeet - homePos;
                float tip = Mathf.Atan((0.5f - feetAt) * 2f * Mathf.Tan(HomeLens * 0.5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
                Vector3 homeLook = homePos + Quaternion.AngleAxis(-tip, Vector3.Cross(Vector3.up, toFeet)) * toFeet;
                // The shop comes closer and shows the rider above its card.
                _stage = Mathf.Lerp(_stage, Stage, 1f - Mathf.Exp(-9f * dt));
                float one = Mathf.Min(1f, _stage), two = Mathf.Max(0f, _stage - 1f);
                homePos = Vector3.Lerp(homePos, f.Point(-0.9f - two * 0.6f, 1.15f + two * 0.5f) - f.Fwd * (4.4f + two * 4.4f), one);
                homeLook = Vector3.Lerp(homeLook, f.Point(0f, -0.45f - two * 0.65f), one);
                pos = Vector3.Lerp(pos, homePos, k);
                look = Vector3.Lerp(look, homeLook, k);
                lens = k * (1f - one);
            }
            _lean = Mathf.Lerp(_lean, sim.SideSpeed, 1f - Mathf.Exp(-9f * dt));
            _gust = Mathf.Lerp(_gust, sim.Over ? 0f : sim.Weather.Push * RunSimulation.Hardness(sim.Speed), 1f - Mathf.Exp(-6f * dt));
            var shake = _shake * _shake * 0.5f * new Vector3(Mathf.PerlinNoise(Time.time * 28f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 28f) - 0.5f, 0f);
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(shake * 14f) * Quaternion.Euler(0, 0, (-_lean * 0.24f - _gust * 0.55f - _turn * 4.2f + _roll) * (1f - _intro) + shake.x * 9f);
            _fov = Mathf.Lerp(_fov, Mathf.Lerp(60f, 72f, fast) + air * 5f + _lift * 2f, 1f - Mathf.Exp(-3f * dt));
            _cam.fieldOfView = Mathf.Min(82f, _fov + _push * 8f * calm - Mathf.SmoothStep(0f, 1f, _over / 2f) * 6f);
            if (_intro > 0f) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, HomeLens, lens);
            _mountains.position = pos;
        }
    }
}
