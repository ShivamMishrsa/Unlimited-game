#if UNITY_EDITOR || SLIDVENTURE_DEMO
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Slidventure.Game
{
    /// <summary>
    /// Test builds only. "-demo snow|river|canyon|fail|danger|long|touch|powers|hints-snow|hints-river|hints-canyon folder" plays by itself, saves screenshots and numbers, then quits.
    /// The parts do not depend on each other, so they can run at the same time.
    /// </summary>
    public sealed class DemoMode : MonoBehaviour
    {
        GameBootstrap _game;
        RunSimulation _sim;
        string _part, _folder;
        readonly List<float> _times = new List<float>();
        int _skip;
        bool _measure;

        void Start()
        {
            _game = GetComponent<GameBootstrap>();
            _sim = _game.Sim;
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-demo");
            if (i < 0 || i + 2 >= args.Length) { enabled = false; return; }
            _part = args[i + 1];
            _folder = args[i + 2];
            Directory.CreateDirectory(_folder);
            SaveData.ReadOnly = true;
            _game.FixedSeed = 5;
            // The title screen was already prepared with a random place; the first run replaces it.
            _game.FixedPlace = _part == "river" || _part == "hints-river" || _part == "danger" ? PlaceKind.River : _part == "canyon" || _part == "hints-canyon" ? PlaceKind.Canyon : PlaceKind.Snow;
            if (_part.StartsWith("hints")) _game.FixedSeed = SeedWithEverything(_game.FixedPlace.Value);
            _game.Prepare();
            if (_part == "touch") { StartCoroutine(Touch()); return; }
            if (_part == "powers") { StartCoroutine(AllPowers()); return; }
            if (_part.StartsWith("hints")) { StartCoroutine(Hints()); return; }
            if (_part == "danger") { StartCoroutine(Dangers()); return; }
            bool ride = _part != "long" && _part != "fail";
            _game.Bot = new AutoRider { DoTricks = ride };
            StartCoroutine(ride ? Ride() : _part == "long" ? LongRide() : Fail());
        }

        void Update()
        {
            // Frames spent on saving a screenshot are not counted.
            if (_skip > 0) { _skip--; return; }
            if (_measure) _times.Add(Time.unscaledDeltaTime * 1000f);
        }

        IEnumerator Shot(string label)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, label + ".png"));
            _skip = 6;
            yield return null;
            yield return null;
        }

        void Log(string text) => Debug.Log("[Demo] " + _part + ": " + text);

        IEnumerator Ride()
        {
            yield return new WaitForSeconds(1.2f);
            yield return Shot(_part + "-00-title");
            _game.StartRun();
            _measure = true;
            var kinds = new HashSet<string>();
            bool trick = false;
            RideKind before = _sim.Ride;
            // Through this place, over the link, and a little way into the next place.
            var first = _sim.Span.Place;
            float stop = float.MaxValue;
            while (!_sim.Over && _sim.S < stop)
            {
                bool shot = false;
                if (stop == float.MaxValue && _sim.Span.Place != first) stop = _sim.S + 90f;
                if (_sim.Ride != before)
                {
                    before = _sim.Ride;
                    yield return new WaitForSeconds(0.22f);
                    yield return Shot(_part + "-03-change-to-" + before + (int)_sim.S);
                    yield return new WaitForSeconds(0.7f);
                    yield return Shot(_part + "-04-now-" + before + (int)_sim.S);
                }
                foreach (var row in _sim.Course.Rows)
                {
                    float d = row.S - row.HalfLength - _sim.S;
                    if (d > 5f && d < 9f && kinds.Add(_sim.Ride + "-" + row.Kind)) { yield return Shot(_part + "-02-" + _sim.Ride + "-" + row.Kind); shot = true; break; }
                }
                if (!shot && !trick && _sim.InTrick && _sim.TrickProgress > 0.3f) { trick = true; yield return Shot(_part + "-05-trick"); }
                yield return null;
            }
            _times.Sort();
            Log($"{_sim.S:0} m, end {_sim.End}, hits {_sim.SmallHits}, score {_sim.Score}; frame median {_times[_times.Count / 2]:0.0} ms, 99% {_times[_times.Count * 99 / 100]:0.0} ms, worst {_times[_times.Count - 1]:0.0} ms");
            Application.Quit();
        }

        IEnumerator LongRide()
        {
            _game.StartRun();
            Time.timeScale = 3f;
            Span span = null;
            string places = "";
            float next = 600f, flag = SaveData.BestDistance - 16f;
            while (!_sim.Over && _sim.S < 3700f)
            {
                if (flag > 0f && _sim.S > flag) { flag = -1f; yield return Shot("21-best-flag"); }
                if (_sim.S > next) { yield return Shot("20-long-" + next); next += 600f; }
                if (_sim.Span.NewPlace && _sim.Span != span) { span = _sim.Span; places += " " + span.Place; }
                yield return null;
            }
            Log($"{_sim.S:0} m, places{places}, end {_sim.End}, hits {_sim.SmallHits}, camera is {Camera.main.transform.position.magnitude:0} m from the origin, slope pieces {FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} mesh objects");
            Application.Quit();
        }

        // ---- Real touch events, through the same path as a finger on a phone ----

        Touchscreen _screen;

        void Finger(UnityEngine.InputSystem.TouchPhase phase, Vector2 pos) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = 1, phase = phase, position = pos * new Vector2(Screen.width, Screen.height) });

        IEnumerator Stroke(Vector2 from, Vector2 to, float seconds)
        {
            Finger(UnityEngine.InputSystem.TouchPhase.Began, from);
            yield return null;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Finger(UnityEngine.InputSystem.TouchPhase.Moved, Vector2.Lerp(from, to, t / seconds));
                yield return null;
            }
            Finger(UnityEngine.InputSystem.TouchPhase.Ended, to);
            yield return null;
        }

        IEnumerator Touch()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
            var low = new Vector2(0.4f, 0.3f);
            yield return new WaitForSeconds(1f);
            yield return Shot("08-title-wide");

            yield return Stroke(low, low, 0.05f);
            yield return new WaitForSeconds(0.3f);
            Log("tap starts the run: " + (_sim.S > 1f));
            _sim.Course.Items.Clear();

            yield return Stroke(low, low + new Vector2(0.2f, 0f), 0.25f);
            yield return new WaitForSeconds(0.4f);
            Log($"drag steers: {_sim.X > 1.5f} (x = {_sim.X:0.0})");

            yield return Stroke(low, low + new Vector2(0f, 0.2f), 0.1f);
            bool jumped = !_sim.Grounded;
            yield return Stroke(low, low, 0.03f);
            Log($"swipe up jumps: {jumped}, tap in the air starts a trick: {_sim.InTrick}");
            yield return Shot("08-trick-wide");
            while (!_sim.Grounded) yield return null;
            Log($"trick finished: {_sim.Tricks == 1}, hits {_sim.SmallHits}");

            _game.Pause();
            float at = _sim.S;
            yield return new WaitForSeconds(0.4f);
            Log("pause stops the ride: " + (_sim.S == at));
            yield return Shot("08-paused-wide");
            var beside = new Vector2(0.05f, 0.08f);
            yield return Stroke(beside, beside, 0.05f);
            Log("tapping beside a button changes nothing: " + (_game.StateName == "Paused"));
            bool music = Settings.Music;
            yield return TapOn("Music");
            Log("music switch works: " + (Settings.Music != music));
            yield return TapOn("Music");
            yield return TapOn("Continue");
            yield return new WaitForSeconds(0.7f);
            yield return Shot("08-count-wide");
            Log("counts down first: " + (_sim.S == at));
            yield return new WaitForSeconds(1.2f);
            Log("then the ride goes on: " + (_sim.S > at && _game.StateName == "Riding"));

            float x = _sim.TargetX;
            yield return TapOn("pause");
            Log("pause button works and does not steer: " + (_game.StateName == "Paused" && _sim.TargetX == x));
            yield return TapOn("Home");
            yield return new WaitForSeconds(0.5f);
            Log("home button works: " + (_game.StateName == "Title"));
            yield return TapOn("gear");
            yield return Shot("08-settings-wide");
            yield return Stroke(low, low, 0.05f);
            Log("settings stay open and the game does not start: " + (_game.StateName == "Title"));
            yield return TapOn("Done");
            yield return Stroke(low, low, 0.05f);
            yield return new WaitForSeconds(0.3f);
            Log("starts again after settings: " + (_game.StateName == "Riding") + ", sounds played " + _game.SoundsPlayed);
            _sim.Course.Items.Clear();

            yield return Stroke(low + new Vector2(0f, 0.2f), low, 0.1f);
            Log("swipe down tucks: " + _sim.Tucked);
            yield return Shot("08-tuck-wide");
            while (!_sim.Over) yield return null;
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("08-over-wide");
            yield return Stroke(low, low, 0.05f);
            Log("tap rides again: " + (!_sim.Over && _sim.S < 20f));
            Application.Quit();
        }

        /// <summary>Finds a visible button by name and taps the middle of it.</summary>
        IEnumerator TapOn(string label)
        {
            yield return null;
            foreach (var r in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (r.name == label && r.gameObject.activeInHierarchy)
                {
                    Vector2 at = r.TransformPoint(r.rect.center);
                    at = new Vector2(at.x / Screen.width, at.y / Screen.height);
                    yield return Stroke(at, at, 0.05f);
                    yield break;
                }
            Log("BUTTON NOT FOUND: " + label);
        }

        /// <summary>Every power-up, a frozen lake and a tunnel, each seen once.</summary>
        IEnumerator AllPowers()
        {
            _game.Bot = new AutoRider();
            _game.StartRun();
            while (_sim.S < 70f) yield return null;
            foreach (PowerKind kind in Enum.GetValues(typeof(PowerKind)))
            {
                _sim.Give(kind);
                yield return new WaitForSeconds(1.3f);
                if (kind == PowerKind.Freeze) { PutBump(); yield return new WaitForSeconds(0.5f); PutBump(); yield return new WaitForSeconds(0.7f); }
                yield return Shot("50-" + kind);
                while (kind != PowerKind.Shield && _sim.PowerLeft(kind) > 0.5f) { Time.timeScale = 3f; yield return null; }
                Time.timeScale = 1f;
                if (_sim.Over) break;
            }
            bool lake = false, tunnel = false, pickup = false, big = false;
            Time.timeScale = 2f;
            while (!_sim.Over && _sim.S < 6000f && !(lake && tunnel && pickup && big))
            {
                if (!lake && _sim.OnIce && _sim.Course.IsIce(_sim.S - 12f)) { lake = true; yield return Shot("51-lake"); }
                foreach (var it in _sim.Course.Items)
                {
                    float d = it.S - _sim.S;
                    if (!pickup && it.Kind == ItemKind.Power && d > 5f && d < 8f) { pickup = true; yield return Shot("51-pickup"); break; }
                    if (!tunnel && it.Kind == ItemKind.Rail && d > 7f && d < 9f) { tunnel = true; yield return Shot("51-tunnel"); break; }
                }
                if (!big && _sim.S > 1500f && _sim.Span.Place == PlaceKind.Snow && !_sim.Flying)
                {
                    big = true;
                    PutBump(); yield return new WaitForSeconds(1.6f); PutBump(); yield return new WaitForSeconds(1.4f);
                    yield return Shot("51-big-snowball");
                }
                yield return null;
            }
            Log($"powers: end {_sim.End}, {_sim.S:0} m, lake {lake}, tunnel {tunnel}, pickup {pickup}, big snowball {big}, quality level {_game.QualityLevel}, sounds {_game.SoundsPlayed}");
            Application.Quit();
        }

        /// <summary>A course whose first ride needs every gesture, so no hint goes untested.</summary>
        static int SeedWithEverything(PlaceKind place)
        {
            var course = new CourseGenerator();
            var ride = place == PlaceKind.Snow ? RideKind.Sled : place == PlaceKind.River ? RideKind.Tube : RideKind.Kite;
            for (int seed = 1; seed < 5000; seed++)
            {
                course.Reset(seed, place);
                course.ExtendTo(500f);
                bool up = false, down = false, jump = ride == RideKind.Kite;      // the kite can do a trick after any rise
                foreach (var row in course.Rows)
                {
                    var span = course.SpanAt(row.S);
                    if (span.Ride != ride) { if (up || down) break; continue; }
                    up |= row.Kind == RowKind.Gap || row.Kind == RowKind.Wall;
                    down |= row.Kind == RowKind.LowBar;
                    jump |= row.Kind == RowKind.RampGap;
                }
                if (up && down && jump) return seed;
            }
            return 1;
        }

        /// <summary>A first-time player who only copies the hints, and afterwards remembers what they taught.</summary>
        IEnumerator Hints()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _screen = InputSystem.AddDevice<Touchscreen>();
            var low = new Vector2(0.5f, 0.3f);
            var shots = new HashSet<string>();
            yield return new WaitForSeconds(0.5f);
            {
                var place = _part == "hints-river" ? PlaceKind.River : _part == "hints-canyon" ? PlaceKind.Canyon : PlaceKind.Snow;
                _game.FixedPlace = place;
                _game.StartRun();
                var ride = place == PlaceKind.Snow ? RideKind.Sled : place == PlaceKind.River ? RideKind.Tube : RideKind.Kite;
                float wait = 0f;
                while (wait < 60f && (_sim.Ride == ride || !_game.Coach.Knows(ride, Hint.Steer)) && !(_game.Coach.Knows(ride, Hint.Up) && _game.Coach.Knows(ride, Hint.Down) && _game.Coach.Knows(ride, Hint.Tap)))
                {
                    // Obstacles that only need steering are removed; this test is about the gestures.
                    _sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Block || i.Kind == ItemKind.Bump || i.Kind == ItemKind.Moving);
                    var hint = _game.Coach.Current;
                    if (_sim.Over) break;
                    // Ramps are reached by steering, not by a gesture.
                    foreach (var row in _sim.Course.Rows)
                        if (row.S > _sim.S) { if (row.Kind == RowKind.RampGap) _sim.TargetX = row.SafeX; break; }
                    if (hint == Hint.None) hint = Remembered(ride);
                    if (hint != Hint.None)
                    {
                        string name = $"30-hint-{_sim.Ride}-{hint}";
                        if (_game.Coach.Current != Hint.None && shots.Add(name)) { yield return new WaitForSeconds(0.12f); yield return Shot(name); }
                        if (hint == Hint.Steer) { yield return Stroke(low, low + new Vector2(0.18f, 0f), 0.25f); yield return Stroke(low, low - new Vector2(0.18f, 0f), 0.25f); }
                        else if (hint == Hint.Up)
                        {
                            yield return Stroke(low, low + new Vector2(0f, 0.2f), 0.09f);
                            if (_sim.Gliding) { yield return new WaitForSeconds(0.6f); Log($"kite height after dragging up and letting go: {_sim.H:0.0} (wall top {Tuning.WallTop})"); }
                        }
                        else if (hint == Hint.Down) yield return Stroke(low, low - new Vector2(0f, 0.2f), 0.09f);
                        else yield return Stroke(low, low, 0.03f);
                    }
                    wait += Time.deltaTime;
                    yield return null;
                }
                Log($"{ride}: steer {_game.Coach.Knows(ride, Hint.Steer)}, up {_game.Coach.Knows(ride, Hint.Up)}, down {_game.Coach.Knows(ride, Hint.Down)}, trick {_game.Coach.Knows(ride, Hint.Tap)}, end {_sim.End}, {_sim.S:0} m in {wait:0} s");
                if (!_sim.Over) { _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 6f, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f }); }
                while (!_game.IsOver) yield return null;
                yield return new WaitForSeconds(0.4f);
            }
            Application.Quit();
        }

        Hint Remembered(RideKind ride)
        {
            if (_sim.Ride != ride || (ride != RideKind.Kite && !_sim.Grounded)) return Hint.None;
            foreach (var row in _sim.Course.Rows)
            {
                float start = row.S - row.HalfLength;
                if (start < _sim.S) continue;
                if ((start - _sim.S) / _sim.Speed > 0.34f) break;
                if ((row.Kind == RowKind.Gap || row.Kind == RowKind.Wall) && _game.Coach.Knows(ride, Hint.Up)) return Hint.Up;
                if (row.Kind == RowKind.LowBar && _game.Coach.Knows(ride, Hint.Down)) return Hint.Down;
                break;
            }
            return Hint.None;
        }

        /// <summary>The wave and the storm: seen from close by, and catching the rider.</summary>
        IEnumerator Dangers()
        {
            foreach (var place in new[] { PlaceKind.River, PlaceKind.Canyon })
            {
                _game.FixedPlace = place;
                _game.Bot = new AutoRider();
                _game.StartRun();
                while (_sim.S < 60f || (place == PlaceKind.Canyon && !_sim.Gliding)) yield return null;
                yield return new WaitForSeconds(1.2f);
                for (int i = 0; !_sim.Over && i < 4; i++)
                {
                    PutBump();
                    yield return new WaitForSeconds(0.8f);
                    if (!_sim.Over) yield return Shot($"40-{place}-hit{i}");
                }
                yield return Over("40-" + place + "-caught");
            }
            // A crash in the air.
            _game.StartRun();
            while (!_sim.Gliding) yield return null;
            yield return new WaitForSeconds(1.5f);
            _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = _sim.S + 8f, X = _sim.X, HalfWidth = 5f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
            while (!_sim.Over) yield return null;
            yield return Over("40-air-crash");
            Application.Quit();
        }

        void PutBump() => _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, S = _sim.S + 3f, X = _sim.X, HalfWidth = 2f, HalfLength = 0.5f, Bottom = -9f, Top = 9f });

        IEnumerator Fail()
        {
            // Hit bumps until the snowball arrives.
            _game.StartRun();
            while (_sim.S < 90f) yield return null;
            for (int i = 0; !_sim.Over && i < 6; i++)
            {
                PutBump();
                yield return new WaitForSeconds(0.35f);
                yield return Shot("04-hit" + i);
                yield return new WaitForSeconds(0.6f);
                if (!_sim.Over) yield return Shot("04-hit" + i + "b");
            }
            yield return Over("05-caught");

            // Restart, then crash into a real obstacle by riding straight at it.
            _game.StartRun();
            Log($"restart took {_game.LastRestartSeconds * 1000f:0} ms");
            _game.Bot = new Ram();
            while (!_sim.Over) yield return null;
            yield return Over("06-crash");

            // Restart, then never jump, to fall into a gap.
            _game.StartRun();
            _game.Bot = new AutoRider { NeverJump = true };
            Time.timeScale = 2f;
            while (!_sim.Over) yield return null;
            Time.timeScale = 1f;
            yield return Over("07-fell");
            Application.Quit();
        }

        IEnumerator Over(string label)
        {
            Log("ending " + _sim.End);
            yield return new WaitForSeconds(0.25f);
            yield return Shot(label);
            while (!_game.IsOver) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot(label + "-screen");
        }

        sealed class Ram : AutoRider
        {
            public override void Drive(RunSimulation sim)
            {
                foreach (var it in sim.Course.Items)
                    if (it.Kind == ItemKind.Block && it.S > sim.S - 1f) { sim.TargetX = it.X; return; }
            }
        }
    }
}
#endif
