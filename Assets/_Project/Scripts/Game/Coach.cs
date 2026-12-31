using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    public enum Hint { None, Steer, Up, Down, Tap, Power }

    /// <summary>
    /// Shows a picture of the right gesture the first time each ride needs it, and slows the game down
    /// for a moment so there is time to try it. A learned gesture is never shown again.
    /// </summary>
    public sealed class Coach
    {
        const float PowerHint = 3f;           // seconds of real time; after that it can be found out later
        const float SlowDown = 0.2f, TrickSlowDown = 0.4f;

        readonly HashSet<string> _known = new HashSet<string>();
        float _steered, _steerTime, _lastX, _tapTime, _powerTime;
        RideKind _ride;

        public Hint Current { get; private set; }
        public float TimeScale { get; private set; } = 1f;

        /// <summary>For tests: forget everything that was learned.</summary>
        public void ForgetAll()
        {
            _known.Clear();
            foreach (RideKind ride in System.Enum.GetValues(typeof(RideKind)))
                foreach (Hint hint in System.Enum.GetValues(typeof(Hint)))
                    if (!SaveData.ReadOnly) PlayerPrefs.DeleteKey(Name(ride, hint));
        }

        static string Name(RideKind ride, Hint hint) => hint == Hint.Power ? "hint_Power" : (ride == RideKind.Kite ? "hint2_" : "hint_") + ride + "_" + hint;

        public bool Knows(RideKind ride, Hint hint)
        {
            string name = Name(ride, hint);
            if (_known.Contains(name)) return true;
            if (SaveData.ReadOnly || PlayerPrefs.GetInt(name, 0) == 0) return false;
            _known.Add(name);
            return true;
        }

        void Learn(Hint hint)
        {
            string name = Name(_ride, hint);
            if (!_known.Add(name) || SaveData.ReadOnly) return;
            PlayerPrefs.SetInt(name, 1);
        }

        public void Restart() { Current = Hint.None; TimeScale = 1f; _steered = _steerTime = _tapTime = _powerTime = 0f; _lastX = 0f; }

        public void OnEvent(RunEventKind kind)
        {
            if (kind == RunEventKind.Jump || kind == RunEventKind.Rise) Learn(Hint.Up);
            else if (kind == RunEventKind.Tuck || kind == RunEventKind.Dive) Learn(Hint.Down);
            else if (kind == RunEventKind.BigUsed) Learn(Hint.Power);
            else if (kind == RunEventKind.TrickStart) Learn(Hint.Tap);
            else if (kind == RunEventKind.RideChanged) _steered = _steerTime = 0f;
            // A big jump, or the start of a glide, is the moment for a trick.
            if (kind == RunEventKind.RampLaunch || kind == RunEventKind.Rise) _tapTime = 0.38f;
        }

        public static string Word(RideKind ride, Hint hint)
        {
            switch (hint)
            {
                case Hint.Steer: return ride == RideKind.Tube ? "Drift" : "Steer";
                case Hint.Up: return ride == RideKind.Kite ? "Rise" : ride == RideKind.Tube ? "Hop" : "Jump";
                case Hint.Down: return ride == RideKind.Kite ? "Dive" : "Duck";
                case Hint.Tap: return "Trick";
                case Hint.Power: return "Big power";
                default: return "";
            }
        }

        public void Follow(RunSimulation sim, float dt)
        {
            _ride = sim.Ride;
            _tapTime -= dt;
            Current = Choose(sim, dt);
            float goal = Current == Hint.Up || Current == Hint.Down ? SlowDown : Current == Hint.Tap || Current == Hint.Power ? TrickSlowDown : 1f;
            TimeScale = Mathf.MoveTowards(TimeScale, goal, dt * 8f);
        }

        /// <summary>
        /// Game seconds before the obstacle. Short enough that a player who reacts at once still clears it,
        /// because a jump or a duck that starts too early also ends too early.
        /// </summary>
        float Warning(RowKind row)
        {
            if (_ride == RideKind.Kite) return 0.6f;
            return row == RowKind.LowBar ? 0.42f : 0.34f;
        }

        Hint Choose(RunSimulation sim, float dt)
        {
            if (!sim.Flying) foreach (var row in sim.Course.Rows)
            {
                float start = row.S - row.HalfLength;
                if (start < sim.S) continue;
                if ((start - sim.S) / sim.Speed > Warning(row.Kind) || start > sim.Span.End) break;
                if ((row.Kind == RowKind.Gap || row.Kind == RowKind.Wall) && !Knows(_ride, Hint.Up)) return Hint.Up;
                if (row.Kind == RowKind.LowBar && !Knows(_ride, Hint.Down)) return Hint.Down;
                break;
            }
            if (sim.BigReady && sim.Grounded && _powerTime < PowerHint && !Knows(_ride, Hint.Power)) { _powerTime += Time.unscaledDeltaTime; return Hint.Power; }
            if (_tapTime > 0f && !sim.Grounded && !sim.InTrick && !Knows(_ride, Hint.Tap)) return Hint.Tap;

            if (Knows(_ride, Hint.Steer)) return Hint.None;
            _steerTime += dt;
            _steered += Mathf.Abs(sim.TargetX - _lastX);
            _lastX = sim.TargetX;
            if (_steered > 3f || _steerTime > 5f) { Learn(Hint.Steer); return Hint.None; }
            return Hint.Steer;
        }
    }
}
