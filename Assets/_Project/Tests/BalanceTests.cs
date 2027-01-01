using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    /// <summary>How hard the slope is, and what it pays. The numbers are written to the test output.</summary>
    public class BalanceTests
    {
        const float Dt = 1f / 60f;
        static readonly ParallelOptions Cores = new ParallelOptions { MaxDegreeOfParallelism = 4 };

        [Test]
        public void OneRunDoesNotPayForTheWholeShop()
        {
            // A rider who never crashes and takes every coin on the way, with the magnets that lie there.
            const int runs = 60;
            float[] marks = { 1000f, 2000f, 4000f, 8000f };
            var coins = new int[marks.Length, runs]; var times = new float[marks.Length, runs];
            Parallel.For(0, runs, Cores, seed =>
            {
                var sim = new RunSimulation();
                sim.Reset(seed, 0, null, Kit.For(CharacterKind.Kai));
                var bot = new AutoRider();
                for (int m = 0; m < marks.Length; m++)
                {
                    while (!sim.Over && sim.S < marks[m]) { bot.Drive(sim); if (sim.BigReady) sim.UseBig(); sim.Step(Dt); sim.Events.Clear(); }
                    coins[m, seed] = sim.Coins; times[m, seed] = sim.Time;
                }
            });
            string report = "perfect rider: ";
            var mean = new float[marks.Length];
            for (int m = 0; m < marks.Length; m++)
            {
                var c = Enumerable.Range(0, runs).Select(i => coins[m, i]).ToArray();
                mean[m] = (float)c.Average();
                report += $"{marks[m]:0} m ({Enumerable.Range(0, runs).Average(i => times[m, i]):0} s): {mean[m]:0} coins, most {c.Max()}; ";
            }
            TestContext.WriteLine(report);
            // Four kilometres are three minutes at full concentration, eight more than five.
            Assert.Less(mean[2], 330f, report);
            Assert.Less(mean[3], 650f, report);
            Assert.Greater(mean[0], 60f, report);      // but the first minute still feels rich
        }

        [Test]
        public void EverythingOnTheSlopeTogetherIsNotAFortune()
        {
            // The most that could ever be taken: every coin and gem, also those on both sides at once.
            string report = "all coins that exist, to 2000 m and 4000 m:";
            foreach (bool treasure in new[] { false, true })
            {
                float two = 0f, four = 0f;
                for (int seed = 0; seed < 60; seed++)
                {
                    var c = new CourseGenerator();
                    c.Reset(seed, null, treasure);
                    c.ExtendTo(4000f);
                    two += c.Items.Where(i => i.Kind == ItemKind.Coin && i.S < 2000f).Sum(i => i.Coins) / 60f;
                    four += c.Items.Where(i => i.Kind == ItemKind.Coin && i.S < 4000f).Sum(i => i.Coins) / 60f;
                }
                report += $" {(treasure ? "Zuri" : "others")} {two:0}, {four:0};";
                Assert.Less(four, treasure ? 900f : 600f, report);
            }
            TestContext.WriteLine(report);
        }

        /// <summary>Rides into the worst place while it waits, and answers as late as a person.</summary>
        sealed class Dreamer
        {
            readonly AutoRider _bot;
            readonly float _seconds;
            public Dreamer(float seconds = 0.42f) { _seconds = seconds; _bot = new AutoRider { Reaction = seconds }; }
            public void Drive(RunSimulation sim)
            {
                foreach (var row in sim.Course.Rows)
                {
                    if (sim.S > row.S + row.HalfLength + 0.6f) continue;
                    if (row.WakeS <= 0f || sim.S >= row.WakeS + sim.Speed * _seconds) break;
                    // Right in front of the thing that is furthest from the safe side.
                    float worst = row.SafeX;
                    foreach (var it in sim.Course.Items)
                        if (it.IsSudden && it.WakeS == row.WakeS && it.HalfWidth < 2f && Mathf.Abs(it.X - row.SafeX) > Mathf.Abs(worst - row.SafeX)) worst = it.X;
                    sim.TargetX = worst;
                    if (sim.Gliding) sim.TargetH = Tuning.KiteCruise;
                    return;
                }
                _bot.Drive(sim);
            }
        }

        internal static string Blame(RunSimulation sim)
        {
            var hit = sim.Events.LastOrDefault(e => e.Kind == RunEventKind.SmallHit || e.Kind == RunEventKind.Ended);
            string what = hit.Item == null ? "a strike or a fall" : $"{hit.Item.Kind} at {hit.Item.S:0.0}, {hit.Item.X:0.0}{(hit.Item.IsSudden ? " (sudden)" : "")}";
            return $", rider at {sim.S:0.0}, {sim.X:0.00} going to {sim.TargetX:0.0} hit {what}; bend {sim.Bend:0.0}, wind {sim.Weather.Push:0.0} {sim.Weather.Place} {sim.Weather.Phase}";
        }

        [Test]
        public void SlowDecisionsEndTheRideSooner()
        {
            // In 0.16.0 everything could be seen seconds before, so all of these riders went on for ever.
            float[] seconds = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f };
            var middle = new float[seconds.Length];
            string report = "seconds to decide and the middle distance (at most 8 km):";
            for (int k = 0; k < seconds.Length; k++)
            {
                var far = new float[60];
                int n = k;
                Parallel.For(0, far.Length, Cores, seed =>
                {
                    var sim = new RunSimulation();
                    sim.Reset(seed);
                    var rider = new Dreamer(seconds[n]);
                    while (!sim.Over && sim.S < 8000f) { rider.Drive(sim); sim.Step(Dt); sim.Events.Clear(); }
                    far[seed] = sim.S;
                });
                middle[k] = far.OrderBy(f => f).ElementAt(far.Length / 2);
                report += $" {seconds[k]:0.0} s {middle[k]:0} m;";
            }
            TestContext.WriteLine(report);
            Assert.Greater(middle[0], 3000f, report);
            Assert.Less(middle[4], 2500f, report);
        }

        [Test]
        public void WindNeverHoldsTheTubeAtTheEdge()
        {
            int tried = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var sim = new RunSimulation();
                sim.Reset(seed, 0, PlaceKind.Jungle);
                sim.Weather.Force(PlaceKind.Jungle);
                void Hold(float x, float seconds) { for (float t = 0f; t < seconds; t += Dt) { sim.Course.Items.Clear(); sim.TargetX = x; sim.Step(Dt); } }
                Hold(0f, 3.6f);
                float side = Mathf.Sign(sim.Weather.Push);
                Hold(side * 9f, 0.6f);
                if (Mathf.Abs(sim.Weather.Push) < 0.3f || sim.Ride != RideKind.Tube) continue;
                tried++;
                Assert.Greater(sim.X * side, 4f);
                Hold(0f, 0.6f);
                Assert.Less(Mathf.Abs(sim.X), 1.2f, $"seed {seed}: still at {sim.X:0.0}");
            }
            Assert.Greater(tried, 5);
        }

        [Test]
        public void SuddenThingsCanBeAvoidedFromTheWorstPlace()
        {
            var problems = new System.Collections.Concurrent.ConcurrentQueue<string>();
            int seen = 0;
            Parallel.For(0, 120, Cores, seed =>
            {
                var sim = new RunSimulation();
                sim.Reset(seed);
                var rider = new Dreamer();
                int last = 0;
                while (!sim.Over && sim.S < 6000f)
                {
                    rider.Drive(sim); sim.Step(Dt);
                    if (sim.SmallHits == last) continue;
                    last = sim.SmallHits;
                    // What falls in a storm has a mark that this rider does not look at.
                    if (sim.Events.Last(e => e.Kind == RunEventKind.SmallHit).Item != null) break;
                }
                System.Threading.Interlocked.Add(ref seen, sim.Events.Count(e => e.Kind == RunEventKind.Sudden));
                if (sim.Over || sim.S < 6000f)
                {
                    var row = sim.Course.Rows.FirstOrDefault(r => r.S + r.HalfLength > sim.S - 2f);
                    problems.Enqueue($"seed {seed}: {sim.End} at {sim.S:0} m, {sim.Ride}, {row.Kind}{(row.WakeS > 0f ? " sudden" : "")}{Blame(sim)}");
                }
            });
            TestContext.WriteLine($"{seen} sudden rows in 120 rides of 6 km, problems {problems.Count}");
            Assert.Greater(seen, 120 * 15);
            Assert.IsEmpty(problems, string.Join("; ", problems.Take(20)));
        }

        [Test]
        public void SuddenRowsComeLaterAndLeaveLessTimeFurtherDown()
        {
            int early = 0, late = 0, behind = 0, bends = 0;
            var kinds = new System.Collections.Generic.HashSet<RowKind>();
            for (int seed = 0; seed < 60; seed++)
            {
                var c = new CourseGenerator();
                c.Reset(seed);
                c.ExtendTo(5200f);
                foreach (var row in c.Rows.Where(r => r.WakeS > 0f))
                {
                    Assert.Greater(row.S, Tuning.SuddenFrom);
                    kinds.Add(row.Kind);
                    float seconds = (row.S - row.HalfLength - row.WakeS) / Tuning.SpeedAt(row.S);
                    Assert.That(seconds, Is.InRange(0.95f, 2f), $"seed {seed}, {row.Kind} at {row.S:0}");
                    // Before it wakes up the slope is empty, so nobody has to look at two things at once.
                    Assert.IsFalse(c.Rows.Any(o => o.S < row.S && o.Kind != RowKind.Calm && o.S + o.HalfLength > row.WakeS), $"seed {seed} at {row.S:0}");
                    foreach (var it in c.Items.Where(i => i.IsSudden && i.WakeS == row.WakeS)) Assert.Less(it.WakeS + it.WakeLength, it.S - it.HalfLength - 5f);
                    if (row.S < 1200f) early++; else if (row.S > 4000f && row.S < 4940f) late++;
                }
                for (int i = 0; Bends.StartOf(seed, i) < 5000f; i++)
                {
                    float from = Bends.StartOf(seed, i);
                    bends++;
                    if (c.Rows.Any(r => r.WakeS > 0f && Bends.IsBehind(seed, r.S))) { if (c.Rows.Any(r => r.WakeS > 0f && r.S > from && r.S < from + 120f)) behind++; }
                }
            }
            TestContext.WriteLine($"sudden rows in 60 rides: {early} in 260-1200 m, {late} in 4000-4940 m; {behind} of {bends} bends have one behind them");
            Assert.Greater(late, early * 1.15f);
            Assert.Greater(behind, bends * 0.4f);
            CollectionAssert.IsSubsetOf(new[] { RowKind.Moving, RowKind.Blocks, RowKind.LowBar, RowKind.Wall }, kinds);
        }

        [Test]
        public void SharpBendsAreFeltButDoNotThrowTheRiderAway()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                float from = Bends.StartOf(seed, 1), side = Bends.SideOf(seed, 1), most = 0f;
                Assert.AreEqual(-side, Bends.SideOf(seed, 2), "they take turns");
                for (float s = from - 20f; s < from + Bends.Length + 20f; s += 0.5f)
                {
                    // The turn that is drawn is the sum of what the rules say.
                    Assert.AreEqual(Bends.Turning(seed, s + 0.25f), (Bends.Yaw(seed, s + 0.5f) - Bends.Yaw(seed, s)) * 2f, 0.05f);
                }
                var sim = new RunSimulation();
                sim.Reset(seed, 0, PlaceKind.Snow);
                var bot = new AutoRider();
                int told = 0;
                while (sim.S < from + Bends.Length && !sim.Over)
                {
                    if (sim.S > from - 40f) { sim.Course.Items.Clear(); sim.TargetX = 0f; }
                    else bot.Drive(sim);
                    sim.Step(Dt);
                    if (sim.Bend != 0f && sim.S > from) most = Mathf.Max(most, -sim.X * side);
                }
                told = sim.Events.Count(e => e.Kind == RunEventKind.SharpBend);
                if (sim.Over || sim.Gliding || sim.Weather.Phase != WeatherPhase.Calm) continue;
                Assert.GreaterOrEqual(told, 2);
                Assert.That(most, Is.InRange(0.1f, 0.9f), $"seed {seed}");
            }
        }
    }
}
