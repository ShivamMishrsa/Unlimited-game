using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The chosen rider on the chosen ride: leaning, tucking, jumping, tricks and the tumble at the end.</summary>
    public sealed class RiderView : MonoBehaviour
    {
        Transform _lean, _body, _head, _armL, _armR, _sled, _tube, _glider, _goggles, _eyes, _stars, _shield, _magnet, _rocket;
        Material _material;
        float _size, _shieldOut, _magnetOut, _rocketOut, _cheer, _push, _goggleDown;
        bool _ghost;
        BigView _big;
        RideShow _show;
        /// <summary>On the title screen the rider looks at the player and waves.</summary>
        public bool Waiting;
        float _facing;
        /// <summary>Set by the shop: this ride is shown instead of the one of the run, and the rider turns around slowly.</summary>
        public RideKind? Preview;
        float _turn;
        int _who = -1;
        readonly int[] _skin = { -1, -1, -1 };
        readonly Transform[] _scarf = new Transform[4];
        TrailRenderer[] _tracks;
        float _roll, _pitch, _tuck, _squash, _yaw, _endTime, _h, _sledOut, _tubeOut, _kiteOut, _tubeSpin, _wild;
        PlaceKind _place;
        RideKind _ride;
        bool _glided;
        Vector3 _endVelocity, _endSpin;
        int _trickKind;
        bool _landed;
        public Vector3 Feet { get; private set; }

        public void Init(Material shared, Material trackMaterial)
        {
            var material = _material = new Material(shared);
            _lean = Pivot("Lean", transform, Vector3.zero);
            // The models of these are set by Wear.
            _sled = Part("Sled", _lean, Vector3.zero, null, material);
            _tube = Part("Tube", _lean, Vector3.zero, null, material);
            _glider = Part("Glider", _lean, Vector3.zero, null, material);
            _body = Part("Body", _lean, new Vector3(0, 0.34f, -0.18f), null, material);
            _head = Part("Head", _body, new Vector3(0, 0.66f, 0.02f), null, material);
            _armL = Part("Arm L", _body, new Vector3(-0.27f, 0.5f, 0.02f), null, material);
            _armR = Part("Arm R", _body, new Vector3(0.27f, 0.5f, 0.02f), null, material);
            _goggles = Part("Goggles", _head, Vector3.zero, null, material);
            _eyes = Part("Eyes", _head, new Vector3(0, 0.22f, 0), Eyes(), material);
            _stars = Part("Stars", _head, new Vector3(0, 0.75f, 0), Stars(), material);
            var plates = new LowPolyMesh();
            for (int i = 0; i < 3; i++) plates.Append(PowerIcons.Badge(PowerKind.Shield, 0.25f), Matrix4x4.TRS(Quaternion.Euler(0, i * 120f, 0) * new Vector3(0, 0, -1.05f), Quaternion.Euler(0, i * 120f, 0), Vector3.one));
            _shield = Part("Shield", transform, new Vector3(0, 0.8f, 0), plates, material);
            _magnet = Part("Magnet", transform, new Vector3(0, 2.05f, 0), RedMagnet(), material);
            _rocket = Part("Rocket", _body, new Vector3(0, 0.3f, -0.45f), RocketPack(), material);
            Transform parent = _body;
            for (int i = 0; i < _scarf.Length; i++)
            {
                parent = _scarf[i] = Part("Scarf", parent, i == 0 ? new Vector3(0.13f, 0.55f, -0.17f) : new Vector3(0, 0, -0.21f), null, material);
            }

            _big = Pivot("Big power", transform, Vector3.zero).gameObject.AddComponent<BigView>();
            _big.Init(material);
            _show = Pivot("Ride show", _lean, Vector3.zero).gameObject.AddComponent<RideShow>();
            _show.Init(trackMaterial);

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
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh?.ToMesh(label);
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        static void SetModel(Transform part, LowPolyMesh model)
        {
            var filter = part.GetComponent<MeshFilter>();
            if (filter.sharedMesh != null) Destroy(filter.sharedMesh);
            filter.sharedMesh = model.ToMesh(part.name);
        }

        /// <summary>Dresses the rider. Does nothing if nothing changed, so it can be called every frame.</summary>
        public void Wear(CharacterKind who, int sled, int tube, int kite)
        {
            if (_who != (int)who)
            {
                _who = (int)who;
                var look = CharacterModels.Of(who);
                SetModel(_body, look.Body);
                SetModel(_head, look.Head);
                SetModel(_armL, look.Arm);
                SetModel(_armR, look.Arm);
                SetModel(_goggles, Goggles(look.GoggleFrame, look.GoggleGlass));
                for (int i = 0; i < _scarf.Length; i++)
                    SetModel(_scarf[i], new LowPolyMesh().Of(Surface.Cloth).Ball(new Vector3(0, 0, -0.11f), new Vector3(0.1f - i * 0.011f, 0.032f, 0.15f), 2, i % 2 == 0 ? look.ScarfA : look.ScarfB));
                _scarf[0].gameObject.SetActive(look.Scarf);
                _eyes.localPosition = new Vector3(0, 0.22f, look.EyeZ);
                _turn = -55f;       // the face comes into view first
            }
            Paint(_sled, RideKind.Sled, sled); Paint(_tube, RideKind.Tube, tube); Paint(_glider, RideKind.Kite, kite);
        }

        void Paint(Transform part, RideKind ride, int skin)
        {
            if (_skin[(int)ride] == skin) return;
            _skin[(int)ride] = skin;
            SetModel(part, CharacterModels.RideOf(ride, skin));
        }

        static LowPolyMesh Goggles(Color32 frame, Color32 glass)
        {
            var m = new LowPolyMesh();
            // One big curved lens in a soft frame.
            m.Ball(new Vector3(0, 0, 0.15f), new Vector3(0.198f, 0.092f, 0.13f), 3, frame);
            m.Ball(new Vector3(0, 0, 0.168f), new Vector3(0.172f, 0.073f, 0.126f), 3, glass);
            m.Ball(new Vector3(-0.07f, 0.026f, 0.262f), new Vector3(0.034f, 0.012f, 0.012f), 2, Models.C(0xFFFFFF, 40));
            m.Of(Surface.Cloth).Cone(new Vector3(0, -0.03f, -0.01f), 0.278f, 0.278f, 0.06f, 16, frame);
            return m;
        }

        static LowPolyMesh Eyes()
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
            {
                m.Ball(new Vector3(0.09f * k, 0, 0.208f), new Vector3(0.043f, 0.05f, 0.032f), 2, Models.C(0xFBFBF8, 200));
                m.Ball(new Vector3(0.087f * k, 0, 0.226f), new Vector3(0.026f, 0.033f, 0.018f), 2, Models.C(0x5A3A22));
                m.Ball(new Vector3(0.086f * k, 0, 0.234f), new Vector3(0.016f, 0.021f, 0.013f), 2, Models.C(0x1A1210));
                m.Ball(new Vector3(0.086f * k + 0.01f, 0.013f, 0.243f), Vector3.one * 0.007f, 1, Models.C(0xFFFFFF, 30));
            }
            return m;
        }

        static LowPolyMesh Stars()
        {
            var m = new LowPolyMesh();
            for (int i = 0; i < 4; i++)
            {
                m.Place(Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, 0, 0.42f), new Vector3(0, i * 90f, 45));
                m.Box(Vector3.zero, new Vector3(0.12f, 0.12f, 0.05f), Models.C(0xFFD23A, 20));
                m.Place(Quaternion.Euler(0, i * 90f, 0) * new Vector3(0, 0, 0.42f), new Vector3(0, i * 90f, 0));
                m.Box(Vector3.zero, new Vector3(0.12f, 0.12f, 0.05f), Models.C(0xFFD23A, 20));
            }
            return m.Place(Vector3.zero);
        }

        static LowPolyMesh RedMagnet()
        {
            var m = new LowPolyMesh();
            for (int i = 0; i < 6; i++)
            {
                float a = 195f + i * 30f;
                m.Place(new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.26f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.26f, 0), new Vector3(0, 0, a + 90f));
                m.Box(Vector3.zero, new Vector3(0.16f, 0.15f, 0.15f), Models.C(0xE8413C, 170));
            }
            m.Place(Vector3.zero);
            for (int k = -1; k <= 1; k += 2)
            {
                m.Box(new Vector3(0.26f * k, 0.08f, 0), new Vector3(0.15f, 0.18f, 0.15f), Models.C(0xE8413C, 170));
                m.Box(new Vector3(0.26f * k, 0.23f, 0), new Vector3(0.15f, 0.13f, 0.15f), Models.White);
            }
            return m;
        }

        static LowPolyMesh RocketPack()
        {
            var m = new LowPolyMesh();
            for (int k = -1; k <= 1; k += 2)
            {
                m.Place(new Vector3(0.17f * k, 0, 0));
                m.Cone(new Vector3(0, -0.3f, 0), 0.13f, 0.13f, 0.5f, 8, Models.White);
                m.Cone(new Vector3(0, 0.2f, 0), 0.13f, 0f, 0.22f, 8, Models.Red);
                m.Cone(new Vector3(0, -0.36f, 0), 0.12f, 0.08f, 0.08f, 8, Models.Navy);
                m.Place(new Vector3(0.17f * k, -0.36f, 0), new Vector3(180, 0, 0));
                m.Cone(Vector3.zero, 0.1f, 0f, 0.5f, 6, Models.C(0xFFB020, 0));
                m.Cone(new Vector3(0, -0.01f, 0), 0.06f, 0f, 0.32f, 6, Models.C(0xFFF3B0, 0));
            }
            return m.Place(Vector3.zero);
        }

        /// <summary>Tracks in the snow, foam on the water, dust in the canyon, or wind at the tips of the kite.</summary>
        void SetTracks(RideKind ride, PlaceKind place)
        {
            _ride = ride;
            _place = place;
            bool kite = ride == RideKind.Kite, tube = ride == RideKind.Tube;
            var c = kite ? new Color(1f, 1f, 1f, 0.7f) : Worlds.Of(place).Trail;
            for (int i = 0; i < 2; i++)
            {
                float k = i == 0 ? -1f : 1f;
                _tracks[i].transform.localPosition = kite ? new Vector3(1.7f * k, 1.85f, -0.8f) : tube ? new Vector3(0.62f * k, 0.03f, -0.35f) : new Vector3(0.27f * k, 0.03f, -0.5f);
                _tracks[i].widthMultiplier = kite ? 0.07f : tube ? 0.26f : 0.17f;
                _tracks[i].time = kite ? 0.45f : 0.9f;
                _tracks[i].startColor = c;
                c.a = 0f;
                _tracks[i].endColor = c;
                c.a = _tracks[i].startColor.a;
                _tracks[i].Clear();
            }
        }

        public void Restart(RideKind ride, PlaceKind place)
        {
            _sledOut = ride == RideKind.Sled ? 1f : 0f;
            _tubeOut = ride == RideKind.Tube ? 1f : 0f;
            _kiteOut = 0f;
            _glided = false;
            SetTracks(ride, place);
            _roll = _pitch = _tuck = _squash = _yaw = _h = _wild = 0f;
            _endTime = -1f;
            _landed = false;
            _size = 1f;
            _shieldOut = _magnetOut = _rocketOut = _cheer = _push = _goggleDown = _facing = 0f;
            transform.localScale = Vector3.one;
            _lean.localPosition = Vector3.zero;
            _lean.localRotation = Quaternion.identity;
            _lean.gameObject.SetActive(true);
            _big.Hide();
        }

        /// <summary>Back on the ride after a crash.</summary>
        public void Revive()
        {
            _roll = _pitch = _tuck = _squash = _yaw = 0f;
            _endTime = -1f;
            _landed = false;
            _lean.localPosition = Vector3.zero;
            _lean.localRotation = Quaternion.identity;
            _lean.gameObject.SetActive(true);
        }

        public void ClearTracks() { foreach (var t in _tracks) t.Clear(); _show.Clear(); }

        /// <summary>Ribbons, fire and glitter of a special ride.</summary>
        public void Show(RunSimulation sim, in TrackFrame f, bool riding, Effects effects, Halos halos, float dt)
        {
            var ride = Preview ?? sim.Ride;
            _show.Follow(ride, _skin[(int)ride], riding && !sim.Over, Waiting && Preview.HasValue, f, riding ? sim.Speed : 0f, effects, halos, dt);
        }

        static Vector3[] _points = new Vector3[256];

        /// <summary>All points of a trail at once: one by one takes so long that the picture stops.</summary>
        public static void Move(TrailRenderer trail, Vector3 offset)
        {
            if (trail.positionCount > _points.Length) _points = new Vector3[trail.positionCount * 2];
            int n = trail.GetPositions(_points);
            for (int i = 0; i < n; i++) _points[i] += offset;
            if (n > 0) trail.SetPositions(_points);
        }

        public void ShiftTracks(Vector3 offset)
        {
            foreach (var t in _tracks) Move(t, offset);
            _show.Shift(offset);
        }

        public void OnEvent(RunEventKind kind)
        {
            if (kind == RunEventKind.Land) _squash = 1f;
            else if (kind == RunEventKind.Jump || kind == RunEventKind.RampLaunch) _squash = -0.7f;
            else if (kind == RunEventKind.NewBest || kind == RunEventKind.PowerUp || kind == RunEventKind.Milestone || kind == RunEventKind.Boosted) _cheer = 0.9f;
            else if (kind == RunEventKind.BigUsed) { _big.Begin(); _cheer = 0.9f; }
            else if (kind == RunEventKind.TrickStart) _trickKind = (_trickKind + 1) % 3;
        }

        /// <summary>A quick push with both hands at the start.</summary>
        public void Push() => _push = 0.55f;

        void ShowPowers(RunSimulation sim, float dt)
        {
            bool on = !sim.Over;
            _size = Mathf.MoveTowards(_size, on && sim.Has(PowerKind.Giant) ? 1.9f : 1f, dt * 3.2f);
            transform.localScale = Vector3.one * _size;
            bool ghost = on && sim.Has(PowerKind.Ghost), safe = on && sim.Safe;
            // Blinks while nothing can hurt; the ghost blinks shortly before it ends.
            bool blink = Mathf.Repeat(sim.Time * 7f, 1f) < 0.5f;
            bool see = ghost ? sim.PowerLeft(PowerKind.Ghost) > 0.2f || blink : safe && blink;
            if (see != _ghost)
            {
                _ghost = see;
                if (see) _material.EnableKeyword("_FADE"); else _material.DisableKeyword("_FADE");
            }
            _material.SetColor("_Glow", ghost ? new Color(0.72f, 0.82f, 1f, 0.45f) : Color.clear);
            _shieldOut = Mathf.MoveTowards(_shieldOut, on && sim.HasShield ? 1f : 0f, dt * 5f);
            _magnetOut = Mathf.MoveTowards(_magnetOut, on && sim.Has(PowerKind.Magnet) ? 1f : 0f, dt * 5f);
            _rocketOut = Mathf.MoveTowards(_rocketOut, on && sim.Flying ? 1f : 0f, dt * 5f);
            Scale(_shield, _shieldOut);
            Scale(_magnet, _magnetOut * 0.78f);
            Scale(_rocket, _rocketOut);
            _shield.localRotation = Quaternion.Euler(0, sim.Time * 150f, 0);
            _magnet.localPosition = new Vector3(0, (sim.Gliding ? 2.6f : 2.05f) + Mathf.Sin(sim.Time * 5f) * 0.06f, 0);
            _magnet.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(sim.Time * 9f) * 14f);
            if (_rocketOut > 0f) _rocket.localScale = Vector3.Scale(_rocket.localScale, new Vector3(1, 1f + 0.16f * Mathf.Sin(Time.time * 47f), 1));
        }

        /// <summary>Goggles up and a friendly face while waiting; goggles down for the ride.</summary>
        void ShowFace(float dt)
        {
            _goggleDown = Waiting ? 0f : Mathf.MoveTowards(_goggleDown, 1f, dt * 3.5f);
            float k = Mathf.SmoothStep(0f, 1f, _goggleDown);
            _goggles.localPosition = Vector3.Lerp(new Vector3(0, 0.36f, 0.015f), new Vector3(0, 0.22f, 0), k);
            _goggles.localRotation = Quaternion.Euler(Mathf.Lerp(-14f, 0f, k), 0, 0);
            float blink = Mathf.Repeat(Time.time, 3.1f) < 0.12f ? 0.12f : 1f;
            _eyes.localScale = new Vector3(1, blink, 1);
            if (_eyes.gameObject.activeSelf == k > 0.95f) _eyes.gameObject.SetActive(k <= 0.95f);
            if (_stars.gameObject.activeSelf != _landed) _stars.gameObject.SetActive(_landed);
            if (_landed) _stars.localRotation = Quaternion.Euler(0, Time.time * 200f, 0);
        }

        public void Follow(RunSimulation sim, TrackPath path, float dt)
        {
            ShowPowers(sim, dt);
            _big.Follow(sim, dt);
            ShowFace(dt);
            var frame = path.At(sim.S);
            if (sim.Ride != _ride || sim.Span.Place != _place) SetTracks(sim.Ride, sim.Span.Place);
            ShowRide(sim, dt);
            if (sim.Over) { _river = Crest = 0f; Shader.SetGlobalVector("_SlideRider", Vector4.zero); Tumble(sim, frame, dt); return; }

            // Getting onto a ramp from the side is a step in the rules, but should look smooth.
            _h = sim.Grounded && sim.H > _h ? Mathf.MoveTowards(_h, sim.H, dt * 9f + sim.Speed * dt * 0.3f) : sim.H;
            Feet = frame.Point(sim.X, _h);
            // On the title screen the rider looks back at the player, and spins round when the ride begins.
            _facing = Waiting ? Mathf.Lerp(_facing, Preview.HasValue ? 180f : 158f, _facing < 90f ? 1f : 1f - Mathf.Exp(-9f * dt)) : Mathf.MoveTowards(_facing, 0f, dt * 380f);
            transform.SetPositionAndRotation(Feet, _facing > 0f ? frame.Rotation * Quaternion.Euler(0f, _facing, 0f) : frame.Rotation);

            float blend = 1f - Mathf.Exp(-14f * dt);
            _roll = Mathf.Lerp(_roll, -sim.SideSpeed * 2.9f + sim.BankTilt * 36f - sim.Weather.Push * RunSimulation.Hardness(sim.Speed) * (sim.Gliding ? 6.5f : 4.5f), blend);
            _yaw = Mathf.Lerp(_yaw, sim.SideSpeed * 2.6f, blend);
            float pitch = sim.Gliding ? Mathf.Clamp(-sim.VerticalSpeed * 3.4f, -28f, 32f) : sim.Grounded ? (sim.H > 0.05f && sim.OnRamp ? -13f : 0f) : Mathf.Clamp(-sim.VerticalSpeed * 2.2f, -20f, 24f);
            _pitch = Mathf.Lerp(_pitch, pitch, blend);
            _tuck = Mathf.Lerp(_tuck, sim.Tucked || (sim.IsBig(CharacterKind.Pip) && !sim.Gliding) ? 1f : 0f, 1f - Mathf.Exp(-22f * dt));
            _squash = Mathf.Lerp(_squash, 0f, 1f - Mathf.Exp(-9f * dt));

            float trick = sim.InTrick ? Mathf.SmoothStep(0f, 1f, sim.TrickProgress) * 360f : 0f;
            bool super = sim.IsBig(CharacterKind.Luna);
            if (super) trick = Mathf.SmoothStep(0f, 1f, 1f - sim.BigLeft) * 1080f;
            Vector3 spin = super ? new Vector3(trick / 3f, trick, 0) : _trickKind == 0 ? new Vector3(-trick, 0, 0) : _trickKind == 1 ? new Vector3(0, trick, 0) : new Vector3(0, 0, trick);
            // Flips turn around the middle of the body, not around the feet.
            var centre = new Vector3(0, 0.6f, 0);
            var spinRot = Quaternion.Euler(spin);
            _lean.localPosition = centre - spinRot * centre;
            _lean.localRotation = spinRot * Quaternion.Euler(_pitch, _yaw, _roll);

            // The faster it goes, the more the ride dances from side to side, and a storm shakes it even more. Only to look at: the rules do not know.
            float wild = Waiting || sim.InTrick || super ? 0f : sim.Fast * (sim.Grounded || sim.Gliding ? 1f : 0.4f), gale = Waiting ? 0f : sim.Weather.Strength * sim.Weather.Open;
            _wild = Mathf.MoveTowards(_wild, wild, dt * 2f);
            float swayX = Mathf.Sin(sim.Time * 4.3f) * 0.6f + Mathf.Sin(sim.Time * 7.1f) * 0.4f, swayY = Mathf.Sin(sim.Time * 6.2f + 1f);
            float flutter = (Mathf.PerlinNoise(sim.Time * 7f, 3f) - 0.5f) * 2f * gale;
            _lean.localPosition += new Vector3(swayX * 0.11f * _wild + flutter * 0.07f, 0, 0);
            _lean.localRotation *= Quaternion.Euler(swayY * 1.6f * _wild, flutter * 4f, -swayX * 4.5f * _wild + flutter * 6f);

            bool afloat = sim.Grounded && sim.Ride == RideKind.Tube;
            Float(sim, frame, afloat && !Waiting, dt);
            float bob = afloat ? Mathf.Sin(sim.Time * 7f) * (_river > 0.01f ? 0.015f : 0.05f) : sim.Grounded ? Mathf.Sin(sim.S * 0.9f) * 0.012f : 0f;
            if (afloat) _lean.localPosition += new Vector3(0, bob, 0);
            if (_river > 0f)
            {
                _lean.localPosition += new Vector3(0, _water, 0);
                _lean.localRotation = Quaternion.Euler(_waterPitch, 0, _waterRoll) * _lean.localRotation;
            }
            // Kneeling on the sled, sitting in the tube, hanging under the kite.
            var seat = new Vector3(0, 0.34f + (afloat ? 0f : bob) - _tuck * 0.02f, -0.18f - _tuck * 0.1f) * _sledOut
                + new Vector3(0, 0.27f - _tuck * 0.03f, -0.12f) * _tubeOut + new Vector3(0, 0.28f, -0.12f) * _kiteOut;
            float share = Mathf.Max(0.01f, _sledOut + _tubeOut + _kiteOut);
            _body.localPosition = seat / share;
            float lie = (14f * _sledOut - 4f * _tubeOut + 34f * _kiteOut) / share;
            // The rider leans against the wind.
            _body.localRotation = Quaternion.Euler(lie + _tuck * 62f, 0, -_roll * 0.35f + Mathf.Clamp(sim.Weather.Push * 3f, -8f, 8f));
            _body.localScale = new Vector3(1f + _squash * 0.1f, 1f - _squash * 0.16f, 1f + _squash * 0.1f);
            _head.localRotation = Quaternion.Euler(-10f - _tuck * 48f, _yaw * 0.6f, 0);

            float air = sim.Grounded ? 0f : 1f;
            float spread = sim.InTrick || super ? 80f : air * 38f;
            // On the kite both hands stay on the bar.
            var left = sim.Gliding ? Quaternion.Euler(-88f, -6f, 0) : Quaternion.Euler(28f - spread * 0.7f, -spread + 8f, 0);
            var right = sim.Gliding ? Quaternion.Euler(-88f, 6f, 0) : Quaternion.Euler(28f - spread * 0.7f, spread - 8f, 0);
            _armL.localRotation = Quaternion.Slerp(_armL.localRotation, left, blend);
            _armR.localRotation = Quaternion.Slerp(_armR.localRotation, right, blend);

            _cheer -= dt;
            _push -= dt;
            if (Waiting)
            {
                // Looks around, and waves every few seconds.
                float cycle = Mathf.Repeat(Time.time, 4.6f), up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(cycle * 4f, (2.4f - cycle) * 4f)));
                _armR.localRotation = Quaternion.Slerp(right, Quaternion.Euler(-58f, 82f + Mathf.Sin(Time.time * 11f) * 24f, 0), up);
                _head.localRotation = Quaternion.Euler(-12f + Mathf.Sin(Time.time * 1.7f) * 3f, 24f + Mathf.Sin(Time.time * 0.8f) * 9f, Mathf.Sin(Time.time * 1.1f) * 4f);
                _body.localRotation = Quaternion.Euler(8f + Mathf.Sin(Time.time * 2.4f) * 1.6f, 10f, 0);
                if (Preview == RideKind.Kite) _armL.localRotation = _armR.localRotation = Quaternion.Euler(-88f, 0, 0);
                // Once around, so the back can be seen too.
                _turn = Preview.HasValue ? _turn + dt * 40f : -55f;
                if (Preview.HasValue) _lean.localRotation = Quaternion.Euler(0, _turn, 0) * _lean.localRotation;
                _lean.localPosition = Vector3.zero;
            }
            else if (_push > 0f && sim.Grounded)
            {
                float swing = Mathf.Sin((0.55f - _push) / 0.55f * Mathf.PI * 2f);
                _armL.localRotation = Quaternion.Euler(60f + swing * 45f, -24f, 0);
                _armR.localRotation = Quaternion.Euler(60f + swing * 45f, 24f, 0);
            }
            else if (_cheer > 0f && !sim.Gliding) _armR.localRotation = Quaternion.Slerp(_armR.localRotation, Quaternion.Euler(-80f, 22f + Mathf.Sin(_cheer * 26f) * 14f, 0), Mathf.Clamp01(_cheer * 6f));

            for (int i = 0; i < _scarf.Length; i++)
            {
                float wave = Mathf.Sin(sim.Time * 13f - i * 1.1f);
                _scarf[i].localRotation = Quaternion.Euler(wave * 13f + (i == 0 ? 8f - _tuck * 60f : 0f) - _pitch * 0.3f, Mathf.Sin(sim.Time * 9f - i) * 9f - _yaw * 0.5f - (i == 0 ? 48f : 7f) * sim.Weather.Side * sim.Weather.Strength * (Weather.Quakes(sim.Weather.Place) ? 0f : 1f), 0);
            }
            foreach (var t in _tracks) t.emitting = !Waiting && _facing <= 0f && _river < 0.05f && (sim.Grounded || sim.Gliding);      // on a river the water itself shows the wake
        }

        /// <summary>The ride goes up and down with the river, tips over the crests and leaves a wake.</summary>
        void Float(RunSimulation sim, in TrackFrame frame, bool afloat, float dt)
        {
            float k = afloat ? Waves.Amount(sim.Course, sim.S) : 0f;
            _river = Mathf.MoveTowards(_river, k, dt * 6f);
            const float half = 0.7f;
            float front = Waves.Height(k, sim.X, sim.S + half), back = Waves.Height(k, sim.X, sim.S - half), left = Waves.Height(k, sim.X - half, sim.S), right = Waves.Height(k, sim.X + half, sim.S);
            float soft = 1f - Mathf.Exp(-22f * dt), high = (front + back + left + right) * 0.25f + (k > 0f ? 0.03f : 0f), before = _water;
            _water = Mathf.Lerp(_water, high, soft);
            _waterPitch = Mathf.Lerp(_waterPitch, Mathf.Clamp(-Mathf.Atan2(front - back, half * 2f) * Mathf.Rad2Deg * 1.15f, -14f, 14f), soft);
            _waterRoll = Mathf.Lerp(_waterRoll, Mathf.Clamp(Mathf.Atan2(right - left, half * 2f) * Mathf.Rad2Deg, -12f, 12f), soft);
            // The moment a crest has been climbed.
            float rise = _water - before;
            Crest = afloat && _rise > 0f && rise <= 0f && _water > Waves.High * 0.25f ? Mathf.Clamp01(_water / Waves.High) : 0f;
            _rise = rise;
            _drift = Mathf.Lerp(_drift, sim.SideSpeed / Mathf.Max(5f, sim.Speed), 1f - Mathf.Exp(-5f * dt));
            Shader.SetGlobalVector("_SlideRider", new Vector4(Feet.x, Feet.y, Feet.z, Mathf.Clamp01(_river * 1.25f)));
            Shader.SetGlobalVector("_SlideRiderWay", new Vector4(frame.Fwd.x, frame.Fwd.y, frame.Fwd.z, _drift));
        }

        /// <summary>More than 0 in the frame in which the ride goes over the top of a wave.</summary>
        public float Crest { get; private set; }
        /// <summary>How high the river lifts the ride now.</summary>
        public float Water => _river > 0f ? _water : 0f;
        float _river, _water, _waterPitch, _waterRoll, _rise, _drift;

        /// <summary>One ride folds away while the next one pops out.</summary>
        void ShowRide(RunSimulation sim, float dt)
        {
            float k = dt * 5f;
            var ride = Preview ?? sim.Ride;
            _sledOut = Mathf.MoveTowards(_sledOut, ride == RideKind.Sled ? 1f : 0f, k);
            _tubeOut = Mathf.MoveTowards(_tubeOut, ride == RideKind.Tube ? 1f : 0f, k);
            _kiteOut = Mathf.MoveTowards(_kiteOut, ride == RideKind.Kite ? 1f : 0f, k);
            Scale(_sled, _sledOut);
            Scale(_tube, _tubeOut);
            Scale(_glider, _kiteOut);
            _tubeSpin += sim.SideSpeed * 26f * dt;
            // Things with a face look ahead.
            _tube.localRotation = Quaternion.Euler(0, RideModels.HasFace(_skin[(int)RideKind.Tube]) ? 0f : _tubeSpin, 0);
        }

        static void Scale(Transform t, float out01)
        {
            bool on = out01 > 0.01f;
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            // Grows a little too far, then settles.
            t.localScale = Vector3.one * Mathf.Max(0.01f, out01 * (1f + 0.6f * Mathf.Sin(out01 * Mathf.PI)));
        }

        void Tumble(RunSimulation sim, TrackFrame frame, float dt)
        {
            if (_endTime < 0f)
            {
                _endTime = 0f;
                _glided = sim.Gliding;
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
            float floor = _glided ? -33f : sim.End == RunEnd.Fell ? -9f : 0.15f - sim.H;
            if (p.y < floor)
            {
                p.y = floor;
                _endVelocity = Vector3.Scale(_endVelocity, new Vector3(0.6f, -0.32f, 0.6f));
                _endSpin *= 0.45f;
                _landed = sim.End != RunEnd.Fell && !_glided;
            }
            _lean.localPosition = p;
            _lean.localRotation *= Quaternion.Euler(_endSpin * dt);
            // Always come to rest lying on one side, next to the track.
            if (_landed) _lean.localRotation = Quaternion.Slerp(_lean.localRotation, Quaternion.Euler(8f, 35f, 104f), 1f - Mathf.Exp(-7f * dt));
            Feet = transform.TransformPoint(new Vector3(p.x, 0, p.z));
        }
    }
}
