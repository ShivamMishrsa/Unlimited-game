using Slidventure.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slidventure.Game
{
    /// <summary>Builds the scene, then runs the loop: title, ride, game over, ride again.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        enum State { Title, Riding, Paused, Counting, Over }

        const float OverDelay = 0.75f;        // time to watch the crash
        const float TapDelay = 0.3f;          // stops an accidental restart
        const float CountStep = 0.5f;         // 3, 2, 1 after a pause
        const float ShiftDistance = 1200f;

        public readonly RunSimulation Sim = new RunSimulation();
        public AutoRider Bot;                 // set by the demo mode only
        public int? FixedSeed;
        public PlaceKind? FixedPlace;
        public readonly Coach Coach = new Coach();
        public bool IsOver => _state == State.Over && _overShown;
        public float SetUpSeconds { get; private set; }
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
        Audio _audio;
        Quality _quality;
        int _counted;
        public int QualityLevel => _quality.Level;
        public int SoundsPlayed => _audio.Played;
        public string StateName => _state.ToString();
        Light _sun;
        PlaceKind _place;
        State _state;
        float _stateTime;
        bool _overShown;
        int _oldBestScore;
        float _oldBestDistance;

        void Awake()
        {
            float began = Time.realtimeSinceStartup;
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
            _items.Landed = OnRockLanded;
            _rider = Add<RiderView>("Rider"); _rider.Init(lowPoly, strip);
            _danger = Add<DangerView>("Danger"); _danger.Init(lowPoly);
            _effects = Add<Effects>("Effects"); _effects.Init(snow);
            _camera = new GameObject("Camera").AddComponent<ChaseCamera>(); _camera.Init(lowPoly);
            _mood = new Mood(_sun, _camera.FarMaterial);
            _camera.gameObject.tag = "MainCamera";
            _hud = new GameObject("Hud").AddComponent<Hud>(); _hud.Init();
            _audio = new GameObject("Audio").AddComponent<Audio>(); _audio.Init();
            _quality = new Quality();
            _input.Catch = OnPress;

            Prepare();
            _camera.Restart(true);
            _state = State.Title;
            _hud.ShowTitle();
            SetUpSeconds = Time.realtimeSinceStartup - began;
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
            _rider.Push();
            _audio.Play("ride", 0.8f);
        }

        /// <summary>A finger or mouse press; true when a button used it.</summary>
        bool OnPress(Vector2 at)
        {
            var tap = _hud.Press(at, out bool caught);
            if (tap != Hud.Tap.None) { _audio.Play("button"); Buzz.Play(10, 60); }
            switch (tap)
            {
                case Hud.Tap.Pause: Pause(); break;
                case Hud.Tap.Settings: _hud.ShowMenu(true); break;
                case Hud.Tap.Close: _hud.ShowMenu(false); break;
                case Hud.Tap.Resume: Resume(); break;
                case Hud.Tap.Restart: _hud.ShowMenu(false); StartRun(); break;
                case Hud.Tap.Home: GoHome(); break;
            }
            return caught;
        }

        void Resume()
        {
            _hud.ShowMenu(false);
            _state = State.Counting;
            _stateTime = 0f;
            _counted = 0;
        }

        void GoHome()
        {
            _hud.ShowMenu(false);
            Prepare();
            _camera.Restart(true);
            _state = State.Title;
            _hud.ShowTitle();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _stateTime += dt;
            _input.Update(Sim, _state == State.Riding && Bot == null, dt);

            switch (_state)
            {
                case State.Title:
                    if (_input.Back) { if (_hud.MenuOpen) _hud.ShowMenu(false); else Application.Quit(); }
                    else if (_input.Pressed && !_hud.MenuOpen) StartRun();
                    break;
                case State.Riding:
                    if (_input.Back) { Pause(); return; }
                    Bot?.Drive(Sim);
                    if (Bot == null) Coach.Follow(Sim, dt);
                    _hud.ShowHint(Coach.Current, Sim.Ride);
                    _quality.Measure(Time.unscaledDeltaTime);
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
                    if (_input.Back) Resume();
                    _audio.Follow(Sim, false, true, dt);
                    return;
                case State.Counting:
                    if (_input.Back) { Pause(); return; }
                    int n = 3 - (int)(_stateTime / CountStep);
                    if (n != _counted && n > 0) { _counted = n; _audio.Play("tick", 0.7f, n == 1 ? 1.3f : 1f); }
                    _hud.ShowCount(n, 1.25f - 0.35f * Mathf.Repeat(_stateTime / CountStep, 1f));
                    _audio.Follow(Sim, false, true, dt);
                    if (n > 0) return;
                    _input.Reset();
                    _state = State.Riding;
                    break;
                case State.Over:
                    if (!_overShown && _stateTime > OverDelay) { _overShown = true; _hud.ShowOver(Sim, _oldBestScore, _oldBestDistance); }
                    if (_overShown && _input.Back) { GoHome(); break; }
                    if (_overShown && _stateTime > OverDelay + TapDelay && _input.Pressed) StartRun();
                    break;
            }
            Show(dt);
        }

        /// <summary>A phone call or another app must not cost the player a run.</summary>
        void OnApplicationPause(bool paused) { if (paused) Pause(); }

        public void Pause()
        {
            if (_state != State.Riding && _state != State.Counting) return;
            _state = State.Paused;
            _hud.ShowCount(0, 1f);
            _hud.ShowMenu(true, true);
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
            _rider.Waiting = _state == State.Title;
            _rider.Follow(Sim, _path, dt);
            _audio.Follow(Sim, _state == State.Riding, false, dt);
            _danger.Follow(Sim, _path, dt);
            _camera.Follow(Sim, _path, _rider.Feet, dt, _state == State.Title);
            _hud.Follow(Sim, _state == State.Riding);

            var f = _path.At(s);
            _effects.Snowfall(_rider.Feet + f.Fwd * 14f);
            if (_state == State.Riding)
            {
                if (Sim.Grounded) _effects.Spray(_rider.Feet, f.Fwd, f.Right, f.Up, Sim.Speed, Sim.SideSpeed, dt);
                if (Sim.InWind) _effects.Sparkle(_rider.Feet + f.Up * Random.Range(-1f, 3f) + f.Right * Random.Range(-3f, 3f) + f.Fwd * 16f, f.Fwd * (Sim.Speed * -0.6f), 1, Color.white);
                if (Sim.Flying) _effects.Sparkle(_rider.Feet + f.Up * 0.7f - f.Fwd * 0.5f, f.Fwd * (Sim.Speed * 0.3f) - f.Up * 3f, 2, new Color(1f, 0.62f, 0.15f));
                if (Sim.DangerCloseness > 0.02f) _effects.SnowballSpray(_danger.Contact + f.Fwd * _danger.Radius * 0.7f, f.Fwd, f.Right, _danger.Radius, Sim.Speed, dt);
            }
        }

        void OnRockLanded(Vector3 at)
        {
            _effects.Burst(at, Vector3.zero, 12, 0.36f);
            if (_state != State.Riding) return;
            _camera.Shake(0.3f);
            _audio.Play("hit", 0.35f, 0.7f);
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
                _audio.OnEvent(e, Sim);
                switch (e.Kind)
                {
                    case RunEventKind.RideChanged:
                        if (Sim.Span.Place != _place) { _place = Sim.Span.Place; _effects.SetPlace(_place); }
                        _effects.Burst(body, fwd * 0.9f, 26, 0.3f);
                        _hud.Say(Sim.Ride == RideKind.Tube ? "Tube!" : Sim.Ride == RideKind.Kite ? "Fly!" : "Sled!", new Color(1f, 0.82f, 0.2f));
                        if (Sim.Span.NewPlace) _hud.Say(Worlds.Of(_place).Name, Color.white);
                        break;
                    case RunEventKind.Mud: _effects.Burst(_rider.Feet, fwd * 0.6f, 14, 0.26f); _camera.Shake(0.4f); _hud.Say("Sinking sand!", new Color(1f, 0.8f, 0.45f)); break;
                    case RunEventKind.Bounce: _camera.Shake(0.45f); _effects.Burst(_rider.Feet, fwd * 0.7f, 8, 0.2f); break;
                    case RunEventKind.Coin: _effects.Sparkle(body, fwd * 0.9f, 4, new Color(1f, 0.85f, 0.25f)); break;
                    case RunEventKind.Orb: _effects.Sparkle(body, fwd * 0.9f, 22, new Color(1f, 0.55f, 0.15f)); _hud.Say("Boost!", new Color(1f, 0.62f, 0.2f)); break;
                    case RunEventKind.PowerUp:
                        var color = (Color)PowerIcons.ColorOf(e.Power);
                        _effects.Sparkle(body, fwd * 0.9f, 26, color);
                        _hud.Say(PowerIcons.Names[(int)e.Power], Color.Lerp(color, Color.white, 0.45f));
                        break;
                    case RunEventKind.Smash:
                        _effects.Burst(body + fwd.normalized, fwd * 0.8f, 26, 0.34f);
                        _camera.Shake(0.55f);
                        if (e.Points > 0) _hud.Say("Smash +" + e.Points, new Color(0.6f, 1f, 0.65f));
                        break;
                    case RunEventKind.Rescue:
                        _effects.Sparkle(body, fwd * 0.9f, 40, new Color(0.45f, 0.75f, 1f));
                        _camera.Shake(0.8f);
                        _hud.Say("Saved!", new Color(0.6f, 0.85f, 1f));
                        break;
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
