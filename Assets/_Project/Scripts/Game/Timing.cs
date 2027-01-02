using System.Collections.Generic;
using System.Diagnostics;

namespace Slidventure.Game
{
    /// <summary>Test builds only: how long every step of a frame takes, and the worst it ever was. The real game leaves the calls out.</summary>
    public static class Timing
    {
        public static readonly Dictionary<string, (double Sum, double Worst, float At, int Count)> Steps = new Dictionary<string, (double, double, float, int)>();
        public static bool On;
        public static float S;
        static readonly Stopwatch Clock = Stopwatch.StartNew();
        static double _last, _total;
        /// <summary>Every single step that took long, in the order they happened.</summary>
        public static readonly List<string> Slow = new List<string>();

        /// <summary>All steps since the last reset.</summary>
        public static double Total(bool reset = false) { double t = _total; if (reset) _total = 0; return t; }

        [Conditional("UNITY_EDITOR"), Conditional("SLIDVENTURE_DEMO")]
        public static void Begin() => _last = Clock.Elapsed.TotalMilliseconds;

        /// <summary>The time since the last call belongs to this step.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("SLIDVENTURE_DEMO")]
        public static void Mark(string step)
        {
            double now = Clock.Elapsed.TotalMilliseconds, took = now - _last;
            _last = now;
            if (!On) return;
            _total += took;
            if (took > 0.7) Slow.Add($"{step} {took:0.0} ms at {S:0} m");
            Steps.TryGetValue(step, out var old);
            Steps[step] = (old.Sum + took, took > old.Worst ? took : old.Worst, took > old.Worst ? S : old.At, old.Count + 1);
        }
    }
}
