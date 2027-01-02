using Slidventure.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Slidventure.Game
{
    /// <summary>Builds the scene, then runs the loop: title, ride, game over, ride again.</summary>
    public sealed partial class GameBootstrap : MonoBehaviour
    {
        enum State { Title, Riding, Paused, Counting, Over }

        const float OverDelay = 0.75f;        // time to watch the crash
        const float TapDelay = 0.3f;          // stops an accidental restart
        const float CountStep = 0.5f;         // 3, 2, 1 after a pause
        public static float ShiftDistance = 2500f;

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
        Wildlife _wild;
        ItemsView _items;
        RiderView _rider;
        DangerView _danger;
        ChaseCamera _camera;
        Landmarks _sights;
        Halos _halos;
        LightShafts _shafts;
        float _rush;
        Effects _effects;
        WeatherView _storm;
        Hud _hud;
        Mood _mood;
        MirrorView _mirror;
        ContactShadows _contact;
        Audio _audio;
        Quality _quality;
        int _counted;
        public int QualityLevel => _quality.Level;
        public void SetQuality(int level) { _quality.Set(level); _quality.Settle(_sun); }
        public int SoundsPlayed => _audio.Played;
        public string StateName => _state.ToString();
        Light _sun;
        PlaceKind _place;
        State _state;
        float _stateTime;
        bool _overShown;
        int _oldBestScore;
        float _oldBestDistance;
        /// <summary>The self-playing tests of the ride use no rider powers.</summary>
        public bool PlainKit;
        int _seed, _daily = -1;               // _daily is the day of the challenge, or -1 in a normal run
        bool _counts;                         // this run has not been added to the progress yet
        int _told;                            // missions and stamps already announced in this run
        RunReport _report;
        BendView _bends;
        int _warned, _turned, _landed;

        /// <summary>The self-playing tests of the ride have no ads, shop or age question.</summary>
        public bool NoMoney;
        public IAds Ads { get; private set; }
        public readonly Shop Shop = new Shop();
        readonly AdRules _adRules = new AdRules();
        bool _asked, _adOpen, _revived, _offered, _adChecked;
        AgeGroup Group => Ages.GroupOf(SaveData.Now.BirthYear, System.DateTime.Now.Year);

        void Awake()
        {
            float began = Time.realtimeSinceStartup;
            // Numbers look the same on every phone; the font does not have the signs of all languages.
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Surfaces.Init();
            var lowPoly = Resources.Load<Material>("LowPoly");
            var snow = Resources.Load<Material>("Snowflake");
            var strip = new Material(snow);
            strip.SetFloat("_Strip", 1f);
            SetUpLight();

            _world = new GameObject("World").transform;
            _slope = Add<SlopeView>("Slope"); _slope.Init(_path, Sim.Course, lowPoly);
            _wild = Add<Wildlife>("Animals"); _wild.Init(_path, lowPoly);
            _slope.Settled = _wild.Add;
            _items = Add<ItemsView>("Items"); _items.Init(_path, Sim.Course, lowPoly);
            _items.Landed = OnRockLanded;
            _bends = Add<BendView>("Bends"); _bends.Init(_path, Sim.Course, lowPoly);
            _rider = Add<RiderView>("Rider"); _rider.Init(lowPoly, strip);
            _danger = Add<DangerView>("Danger"); _danger.Init(lowPoly);
            _effects = Add<Effects>("Effects"); _effects.Init(snow);
            _storm = Add<WeatherView>("Weather"); _storm.Init(lowPoly);
            _storm.Landed = OnStrike;
            _storm.Thunder = () => { if (_state == State.Riding) _audio.Play("thunder", 0.5f, Random.Range(0.75f, 1f)); };
            var halo = Resources.Load<Material>("Halo");
            _camera = new GameObject("Camera").AddComponent<ChaseCamera>(); _camera.Init(lowPoly);
            _sights = new GameObject("Landmarks").AddComponent<Landmarks>(); _sights.Init(lowPoly, halo);
            _halos = new GameObject("Halos").AddComponent<Halos>(); _halos.Init(Sim.Course, halo);
            _shafts = new GameObject("Light shafts").AddComponent<LightShafts>(); _shafts.Init(Resources.Load<Material>("Shaft"));
            _mirror = new GameObject("Mirror").AddComponent<MirrorView>(); _mirror.Init(_camera.Camera);
            _contact = new GameObject("Contact shadows").AddComponent<ContactShadows>(); _contact.Init(Sim.Course);
            _mood = new Mood(_sun, _camera.FarMaterial);
            _camera.gameObject.tag = "MainCamera";
            _hud = new GameObject("Hud").AddComponent<Hud>(); _hud.Init();
            _audio = new GameObject("Audio").AddComponent<Audio>(); _audio.Init();
            _wild.Call = (kind, side) => { if (_state == State.Riding) _audio.Animal(kind, side); };
            _quality = new Quality(); _quality.Settle(_sun);
            _input.Catch = OnPress;
            SetUpMoney();

            Prepare();
            _camera.Restart(true);
            _state = State.Title;
            _hud.ShowTitle();
            SetUpSeconds = Time.realtimeSinceStartup - began;
#if UNITY_EDITOR || SLIDVENTURE_DEMO
            Debug.Log($"[Demo] start: {SetUpSeconds:0.00} s");
            gameObject.AddComponent<DemoMode>();
#endif
        }

        /// <summary>
        /// The first pictures of the title draw every material once, as small as a dot. Phones prepare a material when it is
        /// first seen, and that would make the game stop for a moment in the middle of a ride, when a new world begins.
        /// </summary>
        void Start() => StartCoroutine(Warm());

        System.Collections.IEnumerator Warm()
        {
            var some = new System.Collections.Generic.Dictionary<Material, Mesh>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mesh = r.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (mesh == null || mesh.vertexCount == 0) continue;
                foreach (var m in r.sharedMaterials) if (m != null && !some.ContainsKey(m)) some[m] = mesh;
            }
            _hud.Warm();
            for (int i = 0; i < 3; i++)
            {
                _mirror.Warm();
                var at = _camera.transform;
                _effects.Warm(at.position + at.forward * 3f - at.up * 1.4f);
                foreach (var one in some)
                {
                    if (one.Key == null || one.Value == null) continue;      // the rider was dressed again meanwhile
                    var look = new RenderParams(one.Key) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(at.position + at.forward * 3f, Vector3.one) };
                    var place = Matrix4x4.TRS(at.position + at.forward * 3f - at.up * 1.4f, Quaternion.identity, Vector3.one * 0.0005f);
                    for (int k = 0; k < one.Value.subMeshCount; k++) Graphics.RenderMesh(look, one.Value, k, place);
                }
                yield return null;
            }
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
        public void Prepare() => Prepare(_daily >= 0 ? Profile.DailySeed(_daily) : FixedSeed ?? Random.Range(1, int.MaxValue));

        void Prepare(int seed)
        {
            float began = Time.realtimeSinceStartup;
            // Numbers look the same on every phone; the font does not have the signs of all languages.
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var me = SaveData.Now;
            bool daily = _daily >= 0;
            if (daily) me.OpenDaily(_daily);
            _seed = seed;
            _oldBestScore = daily ? me.DailyScore : me.BestScore;
            _oldBestDistance = daily ? me.DailyDistance : me.BestDistance;
            Sim.Reset(seed, _oldBestScore, daily ? null : FixedPlace, daily || PlainKit ? Kit.Plain : me.MakeKit());
            _counts = true;
            _told = _warned = _turned = 0;
            _place = Sim.Span.Place;
            _mood.Set(_place);
            _effects.SetPlace(_place);
            Coach.Restart();
            _path.Reset(seed);
            _wild.Restart();
            _slope.Restart(seed);
            _slope.Follow(0f, true);
            _items.Restart(_oldBestDistance);
            _bends.Restart(seed);
            _rider.Restart(Sim.Ride, _place);
            _danger.Restart(_place);
            _storm.Restart();
            _mirror.Restart();
            _sights.Restart();
            _effects.ClearAll();
            _input.Reset();
            _overShown = _offered = _adChecked = _revived = false;
            Show(0f);
            _rider.ClearTracks();
            if (_quality != null && _quality.Settle(_sun)) StartCoroutine(Warm());
            LastRestartSeconds = Time.realtimeSinceStartup - began;
        }

        float _scare = 9f;                    // seconds since the ride button; the danger shows itself once at the start
        const float ScareEnd = 3.1f;
        /// <summary>0 to 1: it rushes in right behind the rider, and is left behind. Only to look at: the rules know nothing of it.</summary>
        float Scare => _scare >= ScareEnd || Sim.Over ? 0f : Mathf.SmoothStep(0f, 1f, (_scare - 0.3f) / 0.7f) * (1f - Mathf.SmoothStep(0f, 1f, (_scare - 1.7f) / (ScareEnd - 1.7f)));

        public void StartRun()
        {
            Bank();
            if (_state == State.Title) _audio.Play("rumble", 0.7f);
            _scare = _state == State.Title ? 0f : ScareEnd;
            _hud.SetRunCoins(0);
            if (_state != State.Title) { Prepare(); _camera.Restart(false); }
            _state = State.Riding;
            _stateTime = 0f;
            _hud.ShowPlay();
            _rider.Push();
            _audio.Play("ride", 0.8f);
            if (_scare < ScareEnd && _daily < 0) _hud.Say("Outrun it!", new Color(1f, 0.82f, 0.2f));
            if (_daily >= 0) { _hud.Say("Daily challenge", new Color(1f, 0.82f, 0.2f)); return; }
            if (PlainKit) return;
            var power = SaveData.Now.UsePower();
            var boosters = SaveData.Now.UseBoosters();
            if (!power.HasValue && boosters.Count == 0) return;
            SaveData.Save();
            if (power.HasValue) Sim.Give(power.Value);
            foreach (var b in boosters) Sim.Boost(b);
        }

        void StartDaily()
        {
            _daily = Hud.ChallengeDay;
            Prepare();
            StartRun();
            _camera.Restart(false);
        }

        /// <summary>Adds the run to the progress, once: after a crash, and also when the player leaves in the middle.</summary>
        void Bank()
        {
            if (!_counts || Sim.S < 1f) return;
            _counts = false;
            _report = SaveData.Now.AddRun(Sim, _daily);
            SaveData.Now.Usage.CountRun(Today);
            SaveData.Save();
        }

        /// <summary>Leaves the shop. A new rider has other powers, so the same slope is prepared again.</summary>
        void ClosePage()
        {
            _hud.OpenPage(Page.None);
            Prepare(_seed);
        }

        /// <summary>Tells about finished missions and new stamps at the moment they happen.</summary>
        void Announce()
        {
            var me = SaveData.Now;
            for (int i = 0; i < Missions.PerSet; i++)
            {
                int target = Missions.Target(me.Set, i);
                if ((_told & 1 << i) != 0 || me.MissionProgress[i] >= target || Missions.Progress(me.Set, i, me.MissionProgress[i], Sim.Stats) < target) continue;
                Tell(i, "Mission done!", new Color(0.55f, 1f, 0.65f));
            }
            int place = (int)Sim.Span.Place;
            if ((_told & 8 << place) == 0 && !me.HasStamp((PlaceKind)place) && Sim.Stats.PlaceMetres[place] >= Profile.StampMetres)
                Tell(3 + place, "New world stamp!", new Color(1f, 0.82f, 0.2f));

            void Tell(int bit, string text, Color color)
            {
                _told |= 1 << bit;
                _hud.Say(text, color);
                _audio.Play("multiplier", 0.8f, 1.2f);
            }
        }

        /// <summary>A finger or mouse press; true when a button used it.</summary>
        bool OnPress(Vector2 at)
        {
            var tap = _hud.Press(at, out bool caught);
            if (tap == Hud.Tap.Bought) { _audio.Play("rescue", 0.8f); Buzz.Play(25, 110); }
            else if (tap == Hud.Tap.Refused) _audio.Play("powerend", 0.6f, 0.8f);
            else if (tap != Hud.Tap.None) { _audio.Play("button"); Buzz.Play(10, 60); }
            switch (tap)
            {
                case Hud.Tap.Pause: Pause(); break;
                case Hud.Tap.Ride: StartRun(); break;
                case Hud.Tap.Settings: _hud.ShowMenu(true); break;
                case Hud.Tap.Close: _hud.ShowMenu(false); break;
                case Hud.Tap.Resume: Resume(); break;
                case Hud.Tap.Restart: _hud.ShowMenu(false); StartRun(); break;
                case Hud.Tap.Home: GoHome(); break;
                case Hud.Tap.Back: ClosePage(); break;
                case Hud.Tap.RideDaily: StartDaily(); break;
                case Hud.Tap.FreePower: GetPower(); break;
                case Hud.Tap.Double: if (_hud.DoublesCoins) DoubleCoins(); else GetPower(); break;
                case Hud.Tap.Extra: GetExtra(); break;
                case Hud.Tap.BuyReal: BuyReal(_hud.WantedProduct); break;
                case Hud.Tap.Restore: Restore(); break;
                case Hud.Tap.Privacy: ShowPrivacy(true); break;
                case Hud.Tap.Numbers: ShowNumbers(); break;
                case Hud.Tap.Bought:
                    SaveData.Save();
                    _effects.Sparkle(_rider.Feet + Vector3.up * 0.9f, Vector3.up * 2f, 30, new Color(1f, 0.85f, 0.25f));
                    break;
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

#if UNITY_EDITOR || SLIDVENTURE_DEMO
        public void GoHomeForTest() => GoHome();
#endif

        void GoHome()
        {
            _hud.ShowMenu(false);
            Bank();
            _daily = -1;
            Prepare();
            _camera.Restart(true);
            _state = State.Title;
            _hud.ShowTitle();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _stateTime += dt;
            FollowMoney();
            _input.Update(Sim, _state == State.Riding && Bot == null, dt);

            switch (_state)
            {
                case State.Title:
                    if (_input.Back) { if (_hud.DialogBack()) { } else if (_hud.MenuOpen) _hud.ShowMenu(false); else if (_hud.PageOpen) ClosePage(); else { Debug.Log("Closed with the back button"); Application.Quit(); } }
                    else if (_input.Pressed && !_hud.MenuOpen && !_hud.PageOpen && !_hud.DialogOpen && !_adOpen) StartRun();
                    break;
                case State.Riding:
                    if (_input.Back) { Pause(); return; }
                    Bot?.Drive(Sim);
                    if (Bot == null) Coach.Follow(Sim, dt);
                    _hud.ShowHint(Coach.Current, Sim.Ride);
                    _quality.Measure(Time.unscaledDeltaTime);
                    _scare += dt;
                    dt *= Coach.TimeScale;
                    Timing.Begin();
                    Sim.Step(dt);
                    Timing.Mark("rules");
                    HandleEvents();
                    Timing.Mark("events");
                    Announce();
                    if (Sim.Over)
                    {
                        _state = State.Over;
                        _stateTime = 0f;
                        // While the player decides, the run is only saved; it may go on.
                        _offered = MayRevive;
                        if (_offered) SaveNow(); else Bank();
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
                    if (n > 0)
                    {
                        // After a crash the rider gets back up and the camera swings round meanwhile.
                        if (_revived) Show(dt); else _audio.Follow(Sim, false, true, dt);
                        return;
                    }
                    _revived = false;
                    _input.Reset();
                    _state = State.Riding;
                    break;
                case State.Over:
                    if (_hud.DialogOpen || _adOpen) { if (_input.Back) _hud.DialogBack(); break; }
                    if (!_overShown && _stateTime > OverDelay)
                    {
                        if (_offered) { _offered = false; OfferRevive(); break; }
                        if (!_adChecked) { _adChecked = true; if (ShowAdBetweenRuns()) break; }
                        _overShown = true;
                        _stateTime = OverDelay;
                        _hud.ShowOver(Sim, _oldBestScore, _oldBestDistance, _daily >= 0); _hud.ShowReport(_report);
                        _hud.RefreshAll();
                    }
                    if (_overShown && _input.Back) { GoHome(); break; }
                    if (_overShown && _stateTime > OverDelay + TapDelay && _input.Pressed) StartRun();
                    break;
            }
            Show(dt);
        }

        /// <summary>A phone call or another app must not cost the player a run.</summary>
        void OnApplicationPause(bool paused) { if (paused) Leave(); }

        void OnApplicationQuit() => Leave();

        void Leave()
        {
            Pause();
            if (_state == State.Paused && _counts) SaveData.SaveWith(Sim, _daily);
        }

        public void Pause()
        {
            if (_state != State.Riding && _state != State.Counting) return;
            _state = State.Paused;
            _hud.ShowCount(0, 1f);
            _hud.ShowMenu(true, true);
        }

        void Show(float dt)
        {
            float s = Timing.S = Sim.S;
            Timing.Begin();
            _path.ExtendTo(s + Tuning.ViewAhead + 60f);
            _path.ForgetBefore(s - 60f);
            KeepNearOrigin(s);
            Timing.Mark("path");
            _slope.Follow(s, false);
            Timing.Mark("slope");
            _wild.Follow(s, dt);
            Timing.Mark("animals");
            _storm.Follow(Sim, _path, dt);
            _mood.Weather(Sim.Weather.Phase == WeatherPhase.Calm ? Sim.Span.Place : Sim.Weather.Place, Sim.Weather.Strength, _storm.Flash);
            // The light of the next world is ahead of it, so most of the change is over at the border.
            _mood.Follow(Sim.Course.SpanAt(s + Mathf.Clamp(Sim.Speed * 2.4f, 16f, 60f)).Place, dt);
            _mood.Ground(_path.At(s + 12f), dt);
            Timing.Mark("weather, mood");
            _items.Follow(s, _state == State.Title ? Time.time : Sim.MoveTime);
            _bends.Follow(s);
            Timing.Mark("items");
            _rider.Waiting = _state == State.Title;
            Dress();
            _rider.Follow(Sim, _path, dt);
            Timing.Mark("rider");
            _audio.Follow(Sim, _state == State.Riding, false, dt);
            Timing.Mark("audio");
            float scare = _danger.Scare = _state == State.Title ? 0f : Scare, close = Mathf.Max(Sim.DangerCloseness, scare * 0.8f);
            _camera.Scare = _state == State.Title || _scare >= ScareEnd || Sim.Over ? 0f : Mathf.Max(scare, _scare < 1f ? Mathf.SmoothStep(0f, 1f, _scare / 0.5f) : 0f);
            _danger.Follow(Sim, _path, dt);
            Timing.Mark("danger");
            _camera.Follow(Sim, _path, _rider.Feet, dt, _state == State.Title);
            _sights.Follow(Sim.Course.SpanAt(s + 16f).Place, _path, s, _camera.transform.position, Sim.Weather.Strength, _state == State.Title, dt);
            _mirror.Follow(Sim, _path, _storm.Wet, dt);
            _contact.Follow(Sim, _path);
            _rider.Show(Sim, _path.At(s), _state == State.Riding, _effects, _halos, dt);
            if (Sim.Flying && !Sim.Over) _halos.Light(_rider.Feet + Vector3.up * 0.6f, 2f, new Color(1f, 0.6f, 0.2f, 0.7f));
            _halos.Follow(Sim, _path, _camera.transform);
            _shafts.Follow(_path, s, _camera.transform.position, -_sun.transform.forward, _mood.Beams, _mood.Sweep, _quality.Level >= 4 ? 0 : _quality.Level == 3 ? 3 : 11);
            Timing.Mark("camera, mirror");
            _hud.Follow(Sim, _state == State.Riding);
            Timing.Mark("hud");

            var f = _path.At(s);
            _effects.Snowfall(_rider.Feet + f.Fwd * 14f - f.Right * (Sim.Weather.Side * Sim.Weather.Strength * 11f));
            _effects.Storm(Sim.Weather.Phase == WeatherPhase.Calm ? Sim.Span.Place : Sim.Weather.Place, Sim.Weather.Strength, Sim.Weather.Side, f, _rider.Feet, _state == State.Riding ? Sim.Speed : 0f, dt);
            if (_state == State.Riding && Sim.Weather.Phase == WeatherPhase.Storm && Weather.Quakes(Sim.Weather.Place)) _camera.Shake(0.2f + 0.12f * Mathf.Abs(Sim.Weather.Push));
            if (_state == State.Riding && close > 0.02f && !Sim.DangerFrozen)
            {
                _effects.Front(Sim.Span.Place, _path.At(_danger.FrontS), _danger.FrontHeight, _danger.Radius, Sim.Speed, close, dt);
                _effects.Shroud(Sim.Span.Place, _path.At(_danger.FrontS), _danger.Centre, _danger.Radius, Sim.Speed, dt);
                if (scare > 0.5f) _camera.Shake(0.22f);
            }
            if (_state == State.Riding)
            {
                _rush = Mathf.MoveTowards(_rush, Sim.Flying || Sim.Launching ? 1f : Sim.Fast * 0.8f, dt * 2f);
                _effects.Rush(_rider.Feet, f, Sim.Speed, _rush, dt);
                if (_rider.Crest > 0f) _effects.Splash(_rider.Feet + f.Up * _rider.Water, f.Fwd, f.Right, f.Up, Sim.Speed, _rider.Crest);
                if (Sim.Grounded) _effects.Spray(_rider.Feet + f.Up * _rider.Water, f.Fwd, f.Right, f.Up, Sim.Speed, Sim.SideSpeed, dt);
                if (Sim.BigOn) _effects.Sparkle(_rider.Feet + f.Up * Random.Range(0.1f, 1.6f) + f.Right * Random.Range(-1f, 1f) - f.Fwd * 0.4f, f.Fwd * (Sim.Speed * 0.45f) + f.Up * 1.5f, 1, BigView.ColorOf(Sim.Kit.Big.Value));
                if (Sim.InWind) _effects.Sparkle(_rider.Feet + f.Up * Random.Range(-1f, 3f) + f.Right * Random.Range(-3f, 3f) + f.Fwd * 16f, f.Fwd * (Sim.Speed * -0.6f), 1, Color.white);
                if (Sim.Launching) { _effects.Sparkle(_rider.Feet + f.Up * 0.5f - f.Fwd * 0.8f, f.Fwd * (Sim.Speed * 0.15f) - f.Up * 2f, 3, new Color(1f, 0.85f, 0.3f)); _effects.Puff(_rider.Feet - f.Fwd * 1.2f, f.Fwd * (Sim.Speed * 0.1f), 0.9f, 0.7f, new Color(1f, 1f, 1f, 0.55f)); }
                if (Sim.Flying) _effects.Sparkle(_rider.Feet + f.Up * 0.7f - f.Fwd * 0.5f, f.Fwd * (Sim.Speed * 0.3f) - f.Up * 3f, 2, new Color(1f, 0.62f, 0.15f));
                if (close > 0.02f) _effects.SnowballSpray(_danger.Contact + f.Fwd * _danger.Radius * 0.7f, f.Fwd, f.Right, _danger.Radius, Sim.Speed, dt);
            }
        }

        /// <summary>The chosen rider and rides, or what the shop is showing.</summary>
        void Dress()
        {
            var me = SaveData.Now;
            bool riders = _hud.Page == Page.Riders, rides = _hud.Page == Page.Rides;
            _rider.Preview = rides ? _hud.ShownRide : riders ? RideKind.Sled : (RideKind?)null;
            _rider.Wear(riders ? _hud.ShownRider : me.Who,
                rides ? _hud.ShownSkin(RideKind.Sled) : me.Skin[0], rides ? _hud.ShownSkin(RideKind.Tube) : me.Skin[1], rides ? _hud.ShownSkin(RideKind.Kite) : me.Skin[2]);
            if (_danger.gameObject.activeSelf == _hud.PageOpen) _danger.gameObject.SetActive(!_hud.PageOpen);     // not behind the shop
            _camera.Stage = rides && _hud.ShownRide == RideKind.Kite ? 2f : _hud.PageOpen ? 1f : 0f;
        }

        void OnRockLanded(Vector3 at)
        {
            _effects.Burst(at, Vector3.zero, 12, 0.36f);
            // Several things can land in the same picture, but one sound is enough.
            if (_state != State.Riding || Time.frameCount == _landed) return;
            _landed = Time.frameCount;
            _camera.Shake(0.3f);
            _audio.Play("hit", 0.35f, 0.7f);
        }

        void OnStrike(Vector3 at, float ahead)
        {
            _effects.Crater(at, Vector3.up, Sim.Weather.Place);
            if (_state != State.Riding) return;
            _camera.Shake(Mathf.Lerp(0.55f, 0.2f, ahead / 20f));
            _audio.Play(Sim.Weather.Place == PlaceKind.IceCave ? "crack" : Sim.Weather.Place == PlaceKind.Sky ? "thunder" : "smash", 0.6f, Random.Range(0.8f, 1f));
        }

        /// <summary>The first sign of a storm: a sound and its name, two seconds before anything happens.</summary>
        void Warn()
        {
            var place = Sim.Weather.Place;
            _hud.Say(Worlds.Of(place).Storm.Name, new Color(1f, 0.78f, 0.35f));
            _audio.Play(place == PlaceKind.IceCave ? "crack" : place == PlaceKind.Dunes || place == PlaceKind.Snow || place == PlaceKind.Canyon ? "fall" : "thunder", 0.7f, place == PlaceKind.Volcano ? 0.6f : 0.8f);
            Buzz.Play(30, 90);
        }

        void KeepNearOrigin(float s)
        {
            var pos = _path.At(s).Pos;
            if (pos.sqrMagnitude < ShiftDistance * ShiftDistance) return;
            Timing.Mark("path");
            _path.Shift(-pos);
            Timing.Mark("shift: path");
            foreach (Transform group in _world)
                foreach (Transform child in group)
                    if (group != _rider.transform && group != _effects.transform) child.position -= pos;
            Timing.Mark("shift: things");
            _rider.transform.position -= pos;
            _rider.ShiftTracks(-pos);
            Timing.Mark("shift: trails");
            _effects.Shift(-pos);
            Timing.Mark("shift: effects");
        }

        static readonly Color[] Confetti = { new Color(1f, 0.35f, 0.3f), new Color(1f, 0.85f, 0.25f), new Color(0.35f, 0.9f, 0.5f), new Color(0.4f, 0.7f, 1f) };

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
                        if (Sim.Span.NewPlace) { _hud.Say(Worlds.Of(_place).Name, Color.white); _audio.Play("newworld", 0.6f); }
                        break;
                    case RunEventKind.StormComing: Warn(); break;
                    // Said only at first; after that everybody knows the sound.
                    case RunEventKind.Sudden: if (_warned++ < 3) _hud.Say("Watch out!", new Color(1f, 0.42f, 0.3f)); break;
                    case RunEventKind.SharpBend: if (_turned++ < 2) _hud.Say("Sharp turn!", new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.Mud: _effects.Burst(_rider.Feet, fwd * 0.6f, 14, 0.26f); _camera.Shake(0.4f); _hud.Say("Sinking sand!", new Color(1f, 0.8f, 0.45f)); break;
                    case RunEventKind.Bounce: _camera.Shake(0.45f); _camera.Land(1.4f); _effects.Burst(_rider.Feet, fwd * 0.7f, 8, 0.2f); break;
                    case RunEventKind.Coin: _effects.Sparkle(body, fwd * 0.9f, 4, new Color(1f, 0.85f, 0.25f)); _effects.Pop(body, fwd, 0.85f, new Color(1f, 0.85f, 0.3f, 0.4f)); break;
                    case RunEventKind.Orb: _effects.Sparkle(body, fwd * 0.9f, 22, new Color(1f, 0.55f, 0.15f)); _effects.Pop(body, fwd, 3.4f, new Color(1f, 0.6f, 0.2f)); _hud.Say("Boost!", new Color(1f, 0.62f, 0.2f)); break;
                    case RunEventKind.PowerUp:
                        var color = (Color)PowerIcons.ColorOf(e.Power);
                        _effects.Sparkle(body, fwd * 0.9f, 26, color);
                        _effects.Pop(body, fwd, 3.6f, color);
                        _hud.Say(PowerIcons.Names[(int)e.Power], Color.Lerp(color, Color.white, 0.45f));
                        break;
                    case RunEventKind.Boosted:
                        Color start = PowerIcons.ColorOf(e.Power);
                        _hud.Say(e.Power == PowerKind.Rocket ? "Rocket launch!" : PowerIcons.Names[(int)e.Power], Color.Lerp(start, Color.white, 0.4f));
                        _effects.Sparkle(body, fwd * 0.6f, 40, start);
                        if (e.Power != PowerKind.Rocket) break;
                        _effects.Burst(_rider.Feet, -fwd * 0.3f, 70, 0.5f);
                        _camera.Shake(1.3f);
                        break;
                    case RunEventKind.Milestone:
                        _hud.Say($"{Mathf.RoundToInt(Mathf.Floor(Sim.S / 50f) * 50f):N0} m! +{e.Points}", new Color(1f, 0.82f, 0.2f));
                        for (int k = 0; k < 4; k++) _effects.Sparkle(body + _path.At(Sim.S).Right * (k * 2.4f - 3.6f) + Vector3.up * 2.5f, fwd * 0.95f + Vector3.up * 2f, 12, Confetti[k]);
                        break;
                    case RunEventKind.BigReady:
                        _effects.Sparkle(body, fwd * 0.9f, 24, BigView.ColorOf(Sim.Kit.Big.Value));
                        break;
                    case RunEventKind.BigUsed:
                        Color big = BigView.ColorOf(Sim.Kit.Big.Value);
                        _effects.Sparkle(body, fwd * 0.9f, 60, big);
                        _effects.Pop(body, fwd, 7f, big);
                        _camera.Shake(0.6f);
                        _hud.Say(BigPowers.Of(Sim.Kit.Big.Value).Name + "!", Color.Lerp(big, Color.white, 0.4f));
                        break;
                    case RunEventKind.Smash:
                        _effects.Burst(body + fwd.normalized, fwd * 0.8f, 14, 0.3f);
                        _effects.Debris(body + fwd.normalized, fwd * 0.85f, 22);
                        _camera.Shake(0.55f);
                        if (e.Points > 0) _hud.Say("Smash +" + e.Points, new Color(0.6f, 1f, 0.65f));
                        break;
                    case RunEventKind.Rescue:
                        _effects.Sparkle(body, fwd * 0.9f, 40, new Color(0.45f, 0.75f, 1f));
                        _camera.Shake(0.8f);
                        _hud.Say("Saved!", new Color(0.6f, 0.85f, 1f));
                        break;
                    case RunEventKind.Revived: _effects.Sparkle(body, fwd * 0.9f, 40, new Color(1f, 0.85f, 0.25f)); _hud.Say("Second chance!", new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.NearMiss: _camera.Nudge(e.Item != null ? Mathf.Sign(Sim.X - e.Item.XAt(Sim.MoveTime)) : 1f); _hud.Say("Near miss +" + e.Points, new Color(0.55f, 0.93f, 1f)); break;
                    case RunEventKind.TrickDone: _hud.Say("Trick! +" + e.Points, new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.TrickFailed: _hud.Say("Too late!", new Color(1f, 0.5f, 0.42f)); break;
                    case RunEventKind.MultiplierUp: _hud.PopMultiplier(); _hud.Say("Clean ride x" + Sim.Multiplier, Color.white); break;
                    case RunEventKind.NewBest: _hud.Say("New best!", new Color(1f, 0.82f, 0.2f)); break;
                    case RunEventKind.Land: _effects.Land(_rider.Feet, _path.At(Sim.S), Sim.Speed, Sim.Ride == RideKind.Tube); _camera.Shake(0.3f); _camera.Land(1f); break;
                    case RunEventKind.SmallHit: _effects.Burst(body, fwd * 0.5f, 10, 0.24f); _effects.Debris(body, fwd * 0.6f, 16); _camera.Shake(0.9f); _hud.Hit(); break;
                    case RunEventKind.Ended:
                        if (Sim.End != RunEnd.Fell) { _effects.Burst(body, fwd * 0.2f, 34, 0.36f); _effects.Debris(body, fwd * 0.3f, 34); }
                        _camera.Shake(1.2f);
                        break;
                }
            }
            Sim.Events.Clear();
        }
    }
}
