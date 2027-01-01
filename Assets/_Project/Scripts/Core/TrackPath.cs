using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    public struct TrackFrame
    {
        public Vector3 Pos, Fwd, Right, Up;
        public Vector3 Point(float x, float h) => Pos + Right * x + Up * h;
        public Quaternion Rotation => Quaternion.LookRotation(Fwd, Up);
    }

    /// <summary>
    /// The endless winding centre line. The game is simulated in track space (s along, x across, h above),
    /// and this class turns that into world space.
    /// </summary>
    public sealed class TrackPath
    {
        const float Step = 1f;
        const float StraightStart = 50f;
        const float Lean = 9f;                    // degrees for each degree of turning in a metre

        readonly List<TrackFrame> _samples = new List<TrackFrame>(512);
        int _first;                       // sample number stored at _samples[0]
        float _a, _b, _c;
        int _seed;

        public void Reset(int seed)
        {
            _seed = seed;
            var rng = new System.Random(seed);
            _a = (float)rng.NextDouble() * 6.28f;
            _b = (float)rng.NextDouble() * 6.28f;
            _c = (float)rng.NextDouble() * 6.28f;
            _samples.Clear();
            _first = -60;                 // some slope exists behind the start line
            var f = MakeFrame(_first * Step);
            f.Pos = -f.Fwd * (-_first * Step);
            _samples.Add(f);
        }

        public float FirstS => _first * Step;

        TrackFrame MakeFrame(float s)
        {
            float bend = Mathf.SmoothStep(0f, 1f, s / StraightStart);
            // Wide bends with smaller ones in them. The slope leans into each bend, like a real run.
            float yaw = bend * (33f * Mathf.Sin(s / 95f + _b) + 13f * Mathf.Sin(s / 41f + _c)) + Bends.Yaw(_seed, s);
            float turning = bend * (33f / 95f * Mathf.Cos(s / 95f + _b) + 13f / 41f * Mathf.Cos(s / 41f + _c)) + Bends.Turning(_seed, s);
            float pitch = 13f + bend * 6f * Mathf.Sin(s / 38f + _a);
            var rot = Quaternion.Euler(pitch, yaw, -Lean * turning);
            return new TrackFrame { Fwd = rot * Vector3.forward, Right = rot * Vector3.right, Up = rot * Vector3.up };
        }

        public void ExtendTo(float s)
        {
            int need = Mathf.CeilToInt(s / Step) + 2;
            while (_first + _samples.Count <= need)
            {
                var last = _samples[_samples.Count - 1];
                var f = MakeFrame((_first + _samples.Count) * Step);
                f.Pos = last.Pos + (last.Fwd + f.Fwd) * (0.5f * Step);
                _samples.Add(f);
            }
        }

        public void ForgetBefore(float s)
        {
            int drop = Mathf.FloorToInt(s / Step) - 2 - _first;
            if (drop < 256) return;       // drop in batches; removing from a list front is not free
            _samples.RemoveRange(0, drop);
            _first += drop;
        }

        public TrackFrame At(float s)
        {
            ExtendTo(s);
            float t = Mathf.Max(0f, s / Step - _first);
            int i = (int)t;
            float k = t - i;
            var p = _samples[i];
            var q = _samples[i + 1];
            return new TrackFrame
            {
                Pos = Vector3.LerpUnclamped(p.Pos, q.Pos, k),
                Fwd = Vector3.LerpUnclamped(p.Fwd, q.Fwd, k).normalized,
                Right = Vector3.LerpUnclamped(p.Right, q.Right, k).normalized,
                Up = Vector3.LerpUnclamped(p.Up, q.Up, k).normalized
            };
        }

        /// <summary>Moves the whole world so that long runs never lose float precision.</summary>
        public void Shift(Vector3 offset)
        {
            for (int i = 0; i < _samples.Count; i++)
            {
                var f = _samples[i];
                f.Pos += offset;
                _samples[i] = f;
            }
        }
    }
}
