using Slidventure.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slidventure.Game
{
    /// <summary>Builds the scene, then runs the loop: title, ride, game over, ride again.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        enum State { Title, Riding, Paused, Over }

        const float OverDelay = 0.75f;        // time to watch the crash
        const float TapDelay = 0.3f;          // stops an accidental restart
        const float ShiftDistance = 1200f;

        public readonly RunSimulation Sim = new RunSimulation();
        public AutoRider Bot;                 // set by the demo mode only
        public int? FixedSeed;
        public PlaceKind? FixedPlace;
        public readonly Coach Coach = new Coach();
        public bool IsOver => _state == State.Over && _overShown;
        public float LastRestartSeconds { get; private set; }

        readonly TrackPath _path = new TrackPath();
        readonly PlayerInput _input = new PlayerInput();
        Transform _world;
        SlopeView _slope;
        ItemsView _items;
        RiderView _rider;
        DangerView _danger;
        ChaseCamera _camera;
        Effects _effects;
        Hud _hud;
        Mood _mood;
        Light _sun;
        PlaceKind _place;
        State _state;
        float _stateTime;
        bool _overShown;
        int _oldBestScore;
        float _oldBestDistance;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var lowPoly = Resources.Load<Material>("LowPoly");
            var snow = Resources.Load<Material>("Snowflake");
            var strip = new Material(snow);
            strip.SetFloat("_Strip", 1f);
            SetUpLight();

            _world = new GameObject("World").transform;
            _slope = Add<SlopeView>("Slope"); _slope.Init(_path, Sim.Course, lowPoly);
            _items = Add<ItemsView>("Items"); _items.Init(_path, Sim.Course, lowPoly);
            _rider = Add<RiderView>("Rider"); _rider.Init(lowPoly, strip);
            _danger = Add<DangerView>("Danger"); _danger.Init(lowPoly);
            _effects = Add<Effects>("Effects"); _effects.Init(snow);
            _camera = new GameObject("Camera").AddComponent<ChaseCamera>(); _camera.Init(lowPoly);
            _mood = new Mood(_sun, _camera.FarMaterial);
            _camera.gameObject.tag = "MainCamera";
            _hud = new GameObject("Hud").AddComponent<Hud>(); _hud.Init();

            Prepare();
            _camera.Restart(true);
            _state = State.Title;
            _hud.ShowTitle();
#if UNITY_EDITOR || SLIDVENTURE_DEMO
            gameObject.AddComponent<DemoMode>();
#endif
        }

        T Add<T>(string label) where T : Component
        {
            var go = new GameObject(label);
            go.transform.SetParent(_world, false);
            return go.AddComponent<T>();
        }

        void SetUpLight()
        {
            var sun = _sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(38f, -42f, 0f);
            sun.intensity = 0.78f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.35f;
            RenderSettings.sun = sun;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.skybox = Resources.Load<Material>("Sky");
            Shader.SetGlobalVector("_SlideHazeRange", new Vector4(45f, 1f / 165f));
            Shader.SetGlobalVector("_SlideSunDir", -sun.transform.forward);
        }

        /// <summary>Puts a fresh slope in place. No scene is loaded, so a restart is instant.</summary>
        public void Prepare()
        {
            float began = Time.realtimeSinceStartup;
            int seed = FixedSeed ?? Random.Range(1, int.MaxValue);
            _oldBestScore = SaveData.BestScore;
            _oldBestDistance = SaveData.BestDistance;
            Sim.Reset(seed, _oldBestScore, FixedPlace);
            _place = Sim.Span.Place;
            _mood.Set(_place);
            _effects.SetPlace(_place);
            Coach.Restart();
            _path.Reset(seed);
            _slope.Restart(seed);
            _slope.Follow(0f, true);
            _items.Restart(_oldBestDistance);
            _rider.Restart(Sim.Ride, _place);
            _danger.Restart(_place);
            _effects.ClearAll();
            _input.Reset();
            _overShown = false;
            Show(0f);
            _rider.ClearTracks();
            LastRestartSeconds = Time.realtimeSinceStartup - began;
        }

        public void StartRun()
        {
            if (_state != State.Title) { Prepare(); _camera.Restart(false); }
            _state = State.Riding;
            _stateTime = 0f;
            _hud.ShowPlay();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _stateTime += dt;
            _input.Update(Sim, _state == State.Riding && Bot == null, dt);

            switch (_state)
            {
                case State.Title:
                    if (_input.Pressed) StartRun();
                    else if (_input.Back) Application.Quit();
                    break;
                case State.Riding:
                    if (_input.Back) { Pause(); return; }
                    Bot?.Drive(Sim);
                    if (Bot == null) Coach.Follow(Sim, dt);
                    _hud.ShowHint(Coach.Current, Sim.Ride);
                    dt *= Coach.TimeScale;
                    Sim.Step(dt);
                    HandleEvents();
                    if (Sim.Over)
                    {
                        _state = State.Over;
                        _stateTime = 0f;
                        SaveData.AddRun(Sim.Score, Sim.S, Sim.Coins);
                    }
                    break;
                case State.Paused:
                    if (!_input.Pressed) return;
                    _state = State.Riding;
                    _hud.ShowPaused(false);
                    break;
                case State.Over:
                    if (!_overShown && _stateTime > OverDelay) { _overShown = true; _hud.ShowOver(Sim, _oldBestScore, _oldBestDistance); }
                    if (_overShown && _stateTime > OverDelay + TapDelay && _input.Pressed) StartRun();
                    break;
            }
            Show(dt);
        }

        /// <summary>A phone call or another app must not cost the player a run.</summary>
        void OnApplicationPause(bool paused) { if (paused) Pause(); }

        public void Pause()
        {
            if (_state != State.Riding) return;
            _state = State.Paused;
            _hud.ShowPaused(true);
        }

        void Show(float dt)
        {
            float s = Sim.S;
            _path.ExtendTo(s + Tuning.ViewAhead + 60f);
            _path.ForgetBefore(s - 60f);
            KeepNearOrigin(s);
            _slope.Follow(s, false);
            _mood.Follow(Sim.Span.Place, dt);
            _items.Follow(s, _state == State.Title ? Time.time : Sim.Time);
            _rider.Follow(Sim, _path, dt);
            _danger.Follow(Sim, _path, dt);
            _camera.Follow(Sim, _path, _rider.Feet, dt, _state == State.Title);
            _hud.Follow(Sim, _state == State.Riding);

            var f = _path.At(s);
            _effects.Snowfall(_rider.Feet + f.Fwd * 14f);
            if (_state == State.Riding)
            {
                if (Sim.Grounded) _effects.Spray(_rider.Feet, f.Fwd, f.Right, f.Up, Sim.Speed, Sim.SideSpeed, dt);
                if (Sim.DangerCloseness > 0.02f) _effects.SnowballSpray(_danger.Contact + f.Fwd * _danger.Radius * 0.7f, f.Fwd, f.Right, _danger.Radius, Sim.Speed, dt);
            }
        }

        void KeepNearOrigin(float s)
        {
            var pos = _path.At(s).Pos;
            if (pos.sqrMagnitude < ShiftDistance * ShiftDistance) return;
            _path.Shift(-pos);
            foreach (Transform group in _world)
                foreach (Transform child in group)
                    if (group != _rider.transform && group != _effects.transform) child.position -= pos;
            _rider.transform.position -= pos;
            _rider.ShiftTracks(-pos);
            _effects.Shift(-pos);
        }

        void HandleEvents()
        {
            var fwd = _path.At(Sim.S).Fwd * Sim.Speed;
            var body = _rider.Feet + Vector3.up * 0.7f;
            foreach (var e in Sim.Events)
            {
                _rider.OnEvent(e.Kind);
                Coach.OnEvent(e.Kind);
                switch (e.Kind)
                {
                    case RunEventKind.RideChanged:
                        if (Sim.Span.Place != _place) { _place = Sim.Span.Place; _effects.SetPlace(_place); }
                        _effects.Burst(body, fwd * 0.9f, 26, 0.3f);
                        _hud.Say(Sim.Ride == RideKind.Tube ? "Tube!" : Sim.Ride == RideKind.Kite ? "Fly!" : "Sled!", new Color(1f, 0.82f, 0.2f));
                        break;
                    case RunEventKind.Bounce: _camera.Shake(0.45f); _effects.Burst(_rider.Feet, fwd * 0.7f, 8, 0.2f); break;
                    case RunEventKind.Coin: _effects.Sparkle(body, fwd * 0.9f, 4, new Color(1f, 0.85f, 0.25f)); break;
                    case RunEventKind.Orb: _effects.Sparkle(body, fwd * 0.9f, 22, new Color(1f, 0.55f, 0.15f)); _hud.Say("Boost!", new Color(1f, 0.62f, 0.2f)); break;
                    case RunEventKind.NearMiss: _hud.Say("Near miss +" + e.Points, new Color(0.55f, 0.93f, 1f)); break;
                    case RunEventKind.TrickDone: _hud.Say("Trick! +" + e.Points, new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.TrickFailed: _hud.Say("Too late!", new Color(1f, 0.5f, 0.42f)); break;
                    case RunEventKind.MultiplierUp: _hud.PopMultiplier(); _hud.Say("Clean ride x" + Sim.Multiplier, Color.white); break;
                    case RunEventKind.NewBest: _hud.Say("New best!", new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.Land: _effects.Burst(_rider.Feet, fwd * 0.6f, Sim.Ride == RideKind.Tube ? 34 : 14, Sim.Ride == RideKind.Tube ? 0.28f : 0.2f); _camera.Shake(0.35f); break;
                    case RunEventKind.SmallHit: _effects.Burst(body, fwd * 0.5f, 22, 0.26f); _camera.Shake(0.9f); _hud.Hit(); break;
                    case RunEventKind.Ended:
                        if (Sim.End != RunEnd.Fell) _effects.Burst(body, fwd * 0.2f, 60, 0.4f);
                        _camera.Shake(1.2f);
                        break;
                }
            }
            Sim.Events.Clear();
        }
    }
}
