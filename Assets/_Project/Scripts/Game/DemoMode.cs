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
    /// Test builds only. "-demo ride|fail|long|touch folder" plays by itself, saves screenshots and numbers, then quits.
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
            if (_part == "touch") { StartCoroutine(Touch()); return; }
            _game.Bot = new AutoRider { DoTricks = _part == "ride" };
            StartCoroutine(_part == "ride" ? Ride() : _part == "long" ? LongRide() : Fail());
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
            yield return Shot("01-title");
            _game.StartRun();
            _measure = true;
            var kinds = new HashSet<RowKind>();
            bool trick = false;
            while (!_sim.Over && _sim.S < 760f)
            {
                bool shot = false;
                foreach (var row in _sim.Course.Rows)
                {
                    float d = row.S - row.HalfLength - _sim.S;
                    if (d > 5f && d < 9f && kinds.Add(row.Kind)) { yield return Shot("02-" + row.Kind); shot = true; break; }
                }
                if (!shot && !trick && _sim.InTrick && _sim.TrickProgress > 0.3f) { trick = true; yield return Shot("03-trick"); }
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
            float next = 600f, flag = SaveData.BestDistance - 16f;
            while (!_sim.Over && _sim.S < 3700f)
            {
                if (flag > 0f && _sim.S > flag) { flag = -1f; yield return Shot("21-best-flag"); }
                if (_sim.S > next) { yield return Shot("20-long-" + next); next += 600f; }
                yield return null;
            }
            Log($"{_sim.S:0} m, end {_sim.End}, hits {_sim.SmallHits}, camera is {Camera.main.transform.position.magnitude:0} m from the origin, slope pieces {FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length} mesh objects");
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
            yield return Stroke(low, low, 0.05f);
            yield return new WaitForSeconds(0.2f);
            Log("tap continues the ride: " + (_sim.S > at));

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

        void PutBump() => _sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, S = _sim.S + 3f, X = _sim.X, HalfWidth = 2f, HalfLength = 0.5f, Top = 9f });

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
