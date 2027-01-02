using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    public class RideTests
    {
        const float Dt = 1f / 60f;
        static readonly ParallelOptions Cores = new ParallelOptions { MaxDegreeOfParallelism = 4 };

        static RunSimulation NewRun(int seed = 1, int best = 0)
        {
            var sim = new RunSimulation();
            sim.Reset(seed, best);
            return sim;
        }

        static RunSimulation NewRunIn(PlaceKind place, int seed = 1)
        {
            var sim = new RunSimulation();
            sim.Reset(seed, 0, place);
            return sim;
        }

        /// <summary>A run with an empty slope, so one obstacle at a time can be tested.</summary>
        static RunSimulation EmptyRun(params TrackItem[] items)
        {
            var sim = NewRunIn(PlaceKind.Snow);
            sim.Course.Items.Clear();
            sim.Course.Items.AddRange(items);
            return sim;
        }

        static TrackItem Block(float s, float x) => new TrackItem { Kind = ItemKind.Block, S = s, X = x, HalfWidth = 0.7f, HalfLength = 0.6f, Top = 2.3f };
        static TrackItem Bump(float s, float x) => new TrackItem { Kind = ItemKind.Bump, S = s, X = x, HalfWidth = 0.6f, HalfLength = 0.5f, Top = 0.45f };
        static TrackItem Bar(float s) => new TrackItem { Kind = ItemKind.LowBar, S = s, HalfWidth = 6f, HalfLength = 0.35f, Bottom = 0.95f, Top = 2.5f };
        static TrackItem Gap(float s) => new TrackItem { Kind = ItemKind.Gap, S = s, HalfWidth = 20f, HalfLength = 2.5f };

        static void Ride(RunSimulation sim, float toS)
        {
            while (!sim.Over && sim.S < toS) sim.Step(Dt);
        }

        static int Count(RunSimulation sim, RunEventKind kind) => sim.Events.Count(e => e.Kind == kind);

        [Test]
        public void SafePathIsAlwaysRideable()
        {
            // Runs do not share anything, so several can be checked at the same time.
            var problems = new ConcurrentQueue<string>();
            Parallel.For(0, 150, Cores, seed =>
            {
                var sim = NewRun(seed);
                var bot = new AutoRider();
                while (!sim.Over && sim.SmallHits == 0 && sim.S < 8000f)
                {
                    bot.Drive(sim);
                    sim.Step(Dt);
                }
                if (sim.SmallHits > 0) problems.Enqueue($"seed {seed}: small hit at {sim.S:0} m");
                if (sim.Over) problems.Enqueue($"seed {seed}: {sim.End} at {sim.S:0} m");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void SafePathWorksAtLowFrameRate()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var sim = NewRun(seed);
                var bot = new AutoRider();
                while (!sim.Over && sim.S < 4000f) { bot.Drive(sim); sim.Step(1f / 25f); }
                Assert.AreEqual(RunEnd.None, sim.End, $"seed {seed}: ended at {sim.S:0} m");
            }
        }

        [Test]
        public void EveryObstacleTypeAppears()
        {
            var seen = new System.Collections.Generic.HashSet<ItemKind>();
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
            {
                var course = new CourseGenerator();
                course.Reset(3, place);
                course.ExtendTo(9000f);
                foreach (var it in course.Items) seen.Add(it.Kind);
            }
            foreach (ItemKind kind in System.Enum.GetValues(typeof(ItemKind)))
                Assert.IsTrue(seen.Contains(kind), kind + " is missing");
        }

        [Test]
        public void SameSeedGivesSameSlope()
        {
            var a = new CourseGenerator(); a.Reset(7); a.ExtendTo(3000f);
            var b = new CourseGenerator(); b.Reset(7);
            for (float s = 0; s < 3000f; s += 13f) b.ExtendTo(s);
            b.ExtendTo(3000f);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (int i = 0; i < a.Items.Count; i++) Assert.AreEqual(a.Items[i].S, b.Items[i].S);
            var c = new CourseGenerator(); c.Reset(8); c.ExtendTo(3000f);
            Assert.IsFalse(a.Items.Take(60).Select(i => i.S).SequenceEqual(c.Items.Take(60).Select(i => i.S)));
        }

        [Test]
        public void DoingNothingEndsTheRun()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var sim = NewRun(seed);
                Ride(sim, 5000f);
                Assert.IsTrue(sim.Over, "seed " + seed);
            }
        }

        [Test]
        public void EveryWorldHasAStormWithAWarningFirst()
        {
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
            {
                var sim = new RunSimulation(); var bot = new AutoRider();
                sim.Reset(12, 0, place);
                float warned = -1f, storm = -1f, warnedS = 0f, most = 0f;
                for (int i = 0; i < 60 * 45 && !sim.Over && storm < 0f; i++)
                {
                    bot.Drive(sim); sim.Step(Dt);
                    if (warned < 0f && sim.Events.Exists(e => e.Kind == RunEventKind.StormComing)) { warned = sim.Time; warnedS = sim.S; Assert.AreEqual(place, sim.Weather.Place); }
                    if (warned < 0f) { Assert.AreEqual(0f, sim.Weather.Push); Assert.AreEqual(0f, sim.Weather.Strength); }
                    if (sim.Weather.Phase == WeatherPhase.Storm) storm = sim.Time;
                    most = Mathf.Max(most, Mathf.Abs(sim.Weather.Push));
                    sim.Events.Clear();
                }
                Assert.GreaterOrEqual(warnedS, Tuning.WeatherFirst, place.ToString());
                Assert.Greater(storm, warned + 1.9f, place + " needs a warning of two seconds");
            }
        }

        [Test]
        public void StormsMoveTheRiderALittleAndMoreAtHighSpeed()
        {
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
            {
                {
                    var sim = new RunSimulation();
                    sim.Reset(3, 0, place);
                    sim.Weather.Force(place);
                    float low = 0f, high = 0f;
                    var ride = sim.Ride;
                    // Nobody steers. One gust, or a few jolts.
                    for (float t = 0f; t < Tuning.WeatherWarning + 3f && sim.Ride == ride; t += Dt)
                    {
                        sim.Course.Items.Clear();
                        sim.Step(Dt);
                        low = Mathf.Min(low, sim.X); high = Mathf.Max(high, sim.X);
                    }
                    TestContext.WriteLine($"{place}: {high - low:0.00} m");
                    Assert.That(high - low, Is.InRange(0.25f, 1.6f), place.ToString());
                }
            }
            Assert.AreEqual(1f, RunSimulation.Hardness(Tuning.StartSpeed), 0.001f);
            Assert.Greater(RunSimulation.Hardness(Tuning.TopSpeed), 1.3f);
        }

        [Test]
        public void WindPushesButSteeringAlwaysWins()
        {
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
            {
                var free = EmptyRun(); free.Weather.Force(place);
                float far = 0f, off = 0f;
                for (int i = 0; i < 60 * 6; i++) { free.Weather.Step(Dt, 0f, 14f, free.Time, new Span { Start = -10f, End = 9999f, Place = place }, free.Course); far += Mathf.Abs(free.Weather.Push) * Dt; }
                Assert.Greater(far, 1f, place + " storm can be felt");
                // Holding the finger still on one place is enough to stay there.
                off = Weather.WindOf(place) * Tuning.FastPush / RideFeel.Of(Places.RideOf(place)).SteerGain;
                Assert.Less(off, 0.4f, place + " storm is too strong");
            }
        }

        [Test]
        public void StrikesAreMarkedInTimeAndNeverHitTheSafePath()
        {
            int seen = 0;
            foreach (var place in new[] { PlaceKind.Volcano, PlaceKind.IceCave, PlaceKind.Sky })
                for (int seed = 0; seed < 25; seed++)
                {
                    var sim = new RunSimulation(); var bot = new AutoRider();
                    sim.Reset(seed, 0, place);
                    var known = new System.Collections.Generic.HashSet<Strike>();
                    while (!sim.Over && sim.S < 1100f)
                    {
                        bot.Drive(sim); sim.Step(Dt);
                        foreach (var k in sim.Weather.Strikes) if (known.Add(k)) { seen++; Assert.Greater(k.Lands - sim.Time, 1.5f); Assert.Greater(k.S, sim.S + 15f); Assert.LessOrEqual(Mathf.Abs(k.X), Tuning.HalfWidth); }
                        sim.Events.Clear();
                    }
                    Assert.IsFalse(sim.Over, place + " " + seed);
                    Assert.AreEqual(0, sim.SmallHits, place + " " + seed);
                }
            Assert.Greater(seen, 100);
        }

        [Test]
        public void AStrikeOnTheRiderIsASmallHit()
        {
            var sim = EmptyRun();
            sim.Weather.Strikes.Add(new Strike { S = 20f, X = 0f, Born = 0f, Lands = 0.9f });
            float before = sim.DangerDistance;
            Ride(sim, 40f);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(1, sim.SmallHits);
            Assert.Less(sim.DangerDistance, before);
        }

        [Test]
        public void SpeedRisesToALimit()
        {
            Assert.AreEqual(Tuning.StartSpeed, Tuning.SpeedAt(0f), 0.01f);
            Assert.Greater(Tuning.SpeedAt(1000f), Tuning.SpeedAt(100f));
            Assert.LessOrEqual(Tuning.SpeedAt(1e6f), Tuning.TopSpeed);
        }

        [Test]
        public void SteeringReachesTheTargetAndStaysOnTheSlope()
        {
            var sim = EmptyRun();
            sim.TargetX = 3f;
            Ride(sim, 20f);
            Assert.AreEqual(3f, sim.X, 0.1f);
            sim.TargetX = 100f;
            Ride(sim, 40f);
            Assert.LessOrEqual(sim.X, Tuning.HalfWidth + 0.001f);
        }

        [Test]
        public void BigBlockHeadOnEndsTheRun()
        {
            var sim = EmptyRun(Block(20f, 0f));
            Ride(sim, 40f);
            Assert.AreEqual(RunEnd.Crashed, sim.End);
        }

        [Test]
        public void ScrapingABlockIsOnlyASmallHit()
        {
            var sim = EmptyRun(Block(20f, 0.7f));
            Ride(sim, 40f);
            Assert.AreEqual(RunEnd.None, sim.End);
            Assert.AreEqual(1, sim.SmallHits);
        }

        [Test]
        public void SmallBumpBringsDangerCloserAndCanBeJumped()
        {
            var sim = EmptyRun(Bump(20f, 0f));
            float before = sim.DangerDistance;
            Ride(sim, 40f);
            Assert.AreEqual(1, sim.SmallHits);
            Assert.Less(sim.DangerDistance, before - 3f);

            sim = EmptyRun(Bump(20f, 0f));
            Ride(sim, 15f);
            sim.Jump();
            Ride(sim, 40f);
            Assert.AreEqual(0, sim.SmallHits);
        }

        [Test]
        public void LowBarNeedsATuck()
        {
            var sim = EmptyRun(Bar(20f));
            Ride(sim, 40f);
            Assert.AreEqual(RunEnd.Crashed, sim.End);

            sim = EmptyRun(Bar(20f));
            Ride(sim, 16f);
            sim.Tuck();
            Ride(sim, 40f);
            Assert.IsFalse(sim.Over);
        }

        [Test]
        public void GapNeedsAJump()
        {
            var sim = EmptyRun(Gap(25f));
            Ride(sim, 40f);
            Assert.AreEqual(RunEnd.Fell, sim.End);

            sim = EmptyRun(Gap(25f));
            Ride(sim, 20f);
            sim.Jump();
            Ride(sim, 50f);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(1, Count(sim, RunEventKind.Land));
        }

        [Test]
        public void AJumpALittleTooEarlyOrTooLateStillWorks()
        {
            // Too late: the front of the rider is already over the gap.
            var sim = EmptyRun(Gap(25f));
            var gap = sim.Course.Items[0];
            Ride(sim, gap.S - gap.HalfLength + 0.8f);
            Assert.IsTrue(sim.Grounded);
            sim.Jump();
            Ride(sim, 50f);
            Assert.IsFalse(sim.Over);

            // Too early: the swipe comes just before landing.
            sim = EmptyRun();
            sim.Jump();
            sim.Step(Dt);
            while (!(sim.VerticalSpeed < 0f && sim.H < 1.4f)) sim.Step(Dt);
            sim.Jump();
            for (int i = 0; i < 20; i++) sim.Step(Dt);
            Assert.AreEqual(2, Count(sim, RunEventKind.Jump));
        }

        [Test]
        public void RampLaunchesWithoutASwipe()
        {
            var ramp = new TrackItem { Kind = ItemKind.Ramp, S = 20f, X = 0f, HalfWidth = 1.35f, HalfLength = Tuning.RampLength / 2f, Top = Tuning.RampHeight };
            var sim = EmptyRun(ramp, Gap(26f));
            Ride(sim, 60f);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(1, Count(sim, RunEventKind.RampLaunch));
        }

        [Test]
        public void TricksPayWhenFinishedAndHurtWhenNot()
        {
            var sim = EmptyRun();
            sim.Jump();
            sim.Step(Dt);
            sim.Trick();
            Ride(sim, 30f);
            Assert.AreEqual(1, sim.Tricks);
            Assert.AreEqual(0, sim.SmallHits);

            sim = EmptyRun();
            sim.Jump();
            for (int i = 0; i < 6; i++) sim.Step(Dt);
            sim.Trick();
            sim.Step(Dt);
            sim.Tuck();      // diving in the middle of it
            Ride(sim, 30f);
            Assert.AreEqual(0, sim.Tricks);
            Assert.AreEqual(1, sim.SmallHits);
        }

        [Test]
        public void ATapTooLateForATrickIsNeverPunished()
        {
            // Every possible moment of a jump: the trick is either finished or not started.
            int done = 0;
            for (int wait = 1; wait < 60; wait++)
            {
                var sim = EmptyRun();
                sim.Jump();
                for (int i = 0; i < wait; i++) sim.Step(Dt);
                sim.Trick();
                Ride(sim, 40f);
                Assert.AreEqual(0, sim.SmallHits, "tap after " + wait);
                done += sim.Tricks;
            }
            Assert.Greater(done, 15);
        }

        [Test]
        public void SteeringDoesNotSwingPastTheFinger()
        {
            foreach (var place in new[] { PlaceKind.Snow, PlaceKind.Jungle })
            {
                var sim = NewRunIn(place);
                sim.Course.Items.Clear();
                sim.TargetX = 2f;
                float top = 0f, at90 = 9f;
                for (int i = 1; i < 90; i++) { sim.Step(Dt); top = Mathf.Max(top, sim.X); if (sim.X > 1.8f) at90 = Mathf.Min(at90, i * Dt); }
                TestContext.WriteLine($"{place}: past the finger {(top - 2f) * 100f:0} cm, there after {at90:0.00} s");
                Assert.Less(top, place == PlaceKind.Snow ? 2.03f : 2.15f, place.ToString());
                Assert.Less(at90, place == PlaceKind.Snow ? 0.27f : 0.36f, place.ToString());
            }
        }

        [Test]
        public void TheLightestTouchIsOnlyAPush()
        {
            float touch = 0.7f + Tuning.RiderHalfWidth - Tuning.HitSide;
            var sim = EmptyRun(Block(20f, touch - 0.06f));
            Ride(sim, 40f);
            Assert.AreEqual(0, sim.SmallHits);
            Assert.AreEqual(1, Count(sim, RunEventKind.Bounce));
            sim = EmptyRun(Block(20f, touch + 0.01f));
            Ride(sim, 40f);
            Assert.AreEqual(0, Count(sim, RunEventKind.Bounce));
        }

        [Test]
        public void AnEarlyOrLateTuckStillGetsUnderTheBar()
        {
            foreach (float at in new[] { 20f - 14f * 1.3f, 19.4f })
            {
                var sim = EmptyRun(Bar(20f));
                Ride(sim, at);
                sim.Tuck();
                Ride(sim, 40f);
                Assert.IsFalse(sim.Over, "tuck at " + at);
                Assert.IsFalse(sim.Tucked, "gets up again");
            }
        }

        [Test]
        public void ScrapingAlongATunnelWallNeverEndsTheRun()
        {
            for (float x = 1f; x < 2.2f; x += 0.1f)
            {
                // The player keeps pushing against the wall.
                var sim = EmptyRun();
                for (int i = 0; i < 6; i++) sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Rail, S = 20f + 3f * i, X = -1f, HalfWidth = 0.3f, HalfLength = 1.5f, Top = 2.6f });
                sim.TargetX = x;
                while (sim.S < 24f) sim.Step(Dt);
                while (!sim.Over && sim.S < 45f) { sim.TargetX = -3f; sim.Step(Dt); }
                Assert.IsFalse(sim.Over, "from " + x);
                Assert.LessOrEqual(sim.SmallHits, 1);
            }
        }

        [Test]
        public void LandingOnTheFarEdgeOfAGapCounts()
        {
            // The longest gap of its speed, jumped as early as the rules allow.
            var sim = EmptyRun(Gap(25f));
            float air = RideFeel.Of(RideKind.Sled).JumpAirTime * 14f;
            Ride(sim, 27.5f - air - 0.3f);
            sim.Jump();
            Ride(sim, 50f);
            Assert.IsFalse(sim.Over);
        }

        [Test]
        public void TrickOnTheGroundDoesNothing()
        {
            var sim = EmptyRun();
            sim.Trick();
            Ride(sim, 20f);
            Assert.AreEqual(0, sim.Tricks);
            Assert.AreEqual(0, sim.SmallHits);
        }

        [Test]
        public void TooManyBumpsLetTheDangerCatchYou()
        {
            var sim = EmptyRun(Bump(30f, 0f), Bump(60f, 0f), Bump(90f, 0f), Bump(120f, 0f));
            Ride(sim, 200f);
            Assert.AreEqual(RunEnd.Caught, sim.End);
        }

        [Test]
        public void OrbAndCleanRidingPushTheDangerBack()
        {
            var orb = new TrackItem { Kind = ItemKind.Orb, S = 10f, H = 0.8f, HalfWidth = 0.75f, HalfLength = 0.6f };
            var sim = EmptyRun(orb);
            Ride(sim, 30f);
            Assert.Greater(sim.DangerDistance, Tuning.DangerStart + 4f);

            sim = EmptyRun();
            for (int i = 0; i < 360; i++) sim.Step(Dt);
            Assert.Greater(sim.DangerDistance, Tuning.DangerStart + 1.5f);
        }

        [Test]
        public void CleanRidingRaisesTheMultiplierAndAHitResetsIt()
        {
            var sim = EmptyRun();
            sim.Course.Rows.Clear();
            while (sim.Time < 11f) { sim.Step(Dt); sim.Course.Items.Clear(); }
            Assert.AreEqual(2, sim.Multiplier);
            sim.Course.Items.Add(Bump(sim.S + 5f, sim.X));
            Ride(sim, sim.S + 10f);
            Assert.AreEqual(1, sim.Multiplier);
        }

        [Test]
        public void NewBestIsAnnouncedOnce()
        {
            var sim = NewRun(1, 200);
            var bot = new AutoRider();
            while (!sim.Over && sim.S < 1500f) { bot.Drive(sim); sim.Step(Dt); }
            Assert.AreEqual(1, Count(sim, RunEventKind.NewBest));
        }

        [Test]
        public void SteeringOffTheSideOfARampDoesNotLaunch()
        {
            var ramp = new TrackItem { Kind = ItemKind.Ramp, S = 20f, X = 0f, HalfWidth = 1.35f, HalfLength = Tuning.RampLength / 2f, Top = Tuning.RampHeight };
            var sim = EmptyRun(ramp);
            Ride(sim, 18f);
            sim.TargetX = 4.5f;
            float top = 0f;
            while (sim.S < 30f) { sim.Step(Dt); top = Mathf.Max(top, sim.H); }
            Assert.Greater(top, 0.3f, "never got onto the ramp");
            Assert.Less(top, Tuning.RampHeight);
            Assert.AreEqual(0, Count(sim, RunEventKind.RampLaunch));
        }

        [Test]
        public void PassingCloseToABlockIsANearMiss()
        {
            var sim = EmptyRun(Block(20f, 1.3f));
            Ride(sim, 40f);
            Assert.AreEqual(1, sim.NearMisses);
            Assert.AreEqual(0, sim.SmallHits);
            sim = EmptyRun(Block(20f, 3f));
            Ride(sim, 40f);
            Assert.AreEqual(0, sim.NearMisses);
        }

        [Test]
        public void DangerCanBeSurvivedTwiceButNotThreeTimes()
        {
            var sim = EmptyRun(Bump(20f, 0f), Bump(45f, 0f));
            Ride(sim, 100f);
            Assert.IsFalse(sim.Over);
            sim = EmptyRun(Bump(20f, 0f), Bump(45f, 0f), Bump(70f, 0f));
            Ride(sim, 150f);
            Assert.AreEqual(RunEnd.Caught, sim.End);
        }

        [Test]
        public void RandomControlsNeverBreakTheRules()
        {
            for (int seed = 0; seed < 400; seed++)
            {
                var rng = new System.Random(seed);
                var sim = NewRun(seed);
                var bot = new AutoRider();
                int score = 0;
                while (!sim.Over && sim.S < 3000f)
                {
                    // Mostly sensible riding with sudden random moves, so that runs last long enough to matter.
                    if (rng.NextDouble() < 0.97) bot.Drive(sim);
                    if (rng.NextDouble() < 0.02) sim.Jump();
                    if (rng.NextDouble() < 0.02) sim.Tuck();
                    if (rng.NextDouble() < 0.05) sim.Trick();
                    if (rng.NextDouble() < 0.03) sim.TargetX = (float)rng.NextDouble() * 12f - 6f;
                    sim.Step((float)rng.NextDouble() * 0.05f);
                    Assert.IsFalse(float.IsNaN(sim.S + sim.X + sim.H + sim.Speed + sim.DangerDistance), "seed " + seed);
                    Assert.LessOrEqual(Mathf.Abs(sim.X), sim.SideLimit + 0.001f);
                    Assert.GreaterOrEqual(sim.Score, score);
                    Assert.Less(sim.H, 12f);
                    if (!sim.Over) Assert.Greater(sim.H, -0.6f);
                    Assert.Less(sim.Course.Items.Count, 600, "items pile up");
                    score = sim.Score;
                    sim.Events.Clear();
                }
            }
        }

        // ---- Stage 2: tube, kite and the links between rides ----

        [Test]
        public void EveryPlaceCanStartARunAndIsRideable()
        {
            var problems = new ConcurrentQueue<string>();
            Parallel.For(0, Places.Count * 40, Cores, n =>
            {
                var place = (PlaceKind)(n % Places.Count);
                int seed = n / Places.Count;
                var sim = NewRunIn(place, seed);
                var bot = new AutoRider { DoTricks = seed % 2 == 0 };
                if (sim.Span.Place != place || !sim.Grounded) problems.Enqueue($"{place} seed {seed}: wrong start");
                while (!sim.Over && sim.SmallHits == 0 && sim.S < 2500f) { bot.Drive(sim); sim.Step(Dt); }
                if (sim.SmallHits > 0) problems.Enqueue($"{place} seed {seed}: hit at {sim.S:0} m on {sim.Ride} in {sim.Span.Place}{BalanceTests.Blame(sim)}");
                if (sim.Over) problems.Enqueue($"{place} seed {seed}: {sim.End} at {sim.S:0} m on {sim.Ride} in {sim.Span.Place}");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void PlacesNeverRepeatSoonAndAllAppear()
        {
            var all = new System.Collections.Generic.HashSet<PlaceKind>();
            for (int seed = 0; seed < 60; seed++)
            {
                var course = new CourseGenerator();
                course.Reset(seed);
                course.ExtendTo(12000f);
                PlaceKind? last = null;
                var places = course.Spans.Where(s => s.NewPlace).Select(s => s.Place).ToArray();
                for (int i = 0; i < places.Length; i++)
                {
                    all.Add(places[i]);
                    for (int k = 1; k <= 3 && i >= k; k++) Assert.AreNotEqual(places[i - k], places[i], $"seed {seed}: {places[i]} came back too soon");
                }
                foreach (var span in course.Spans)
                {
                    if (!span.NewPlace) { Assert.AreEqual(last, span.Place); continue; }
                    Assert.AreNotEqual(last, span.Place, "seed " + seed);
                    last = span.Place;
                }
                for (int i = 1; i < course.Spans.Count; i++) Assert.AreEqual(course.Spans[i - 1].End, course.Spans[i].Start);
            }
            Assert.AreEqual(Places.Count, all.Count);
        }

        [Test]
        public void FirstPlaceIsRandom()
        {
            var seen = new System.Collections.Generic.HashSet<PlaceKind>();
            for (int seed = 0; seed < 100; seed++) { var c = new CourseGenerator(); c.Reset(seed); seen.Add(c.Spans[0].Place); }
            Assert.AreEqual(Places.Count, seen.Count);
        }

        [Test]
        public void LinksBetweenRidesHaveNoObstacles()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var course = new CourseGenerator();
                course.Reset(seed);
                course.ExtendTo(9000f);
                foreach (var span in course.Spans.Skip(1))
                {
                    float v = Tuning.SpeedAt(span.Start);
                    foreach (var it in course.Items.Where(i => i.IsObstacle))
                        Assert.IsFalse(it.S + it.HalfLength > span.Start - v * 0.9f && it.S - it.HalfLength < span.Start + v * 1.2f,
                            $"seed {seed}: {it.Kind} at {it.S:0}, link at {span.Start:0}");
                }
            }
        }

        static RunSimulation EmptyGlide(out float start, params ItemKind[] kinds)
        {
            var sim = NewRunIn(PlaceKind.Canyon);
            start = sim.Span.End;
            sim.Course.Items.RemoveAll(i => i.Kind != ItemKind.Launch);
            while (!sim.Gliding) sim.Step(Dt);
            sim.Course.Items.Clear();
            for (int i = 0; i < 45; i++) sim.Step(Dt);
            sim.Course.Items.Clear();
            sim.Events.Clear();
            return sim;
        }

        [Test]
        public void LaunchOpensTheKiteWhichSettlesAtCruisingHeight()
        {
            var sim = EmptyGlide(out _);
            Assert.AreEqual(RideKind.Kite, sim.Ride);
            for (int i = 0; i < 30; i++) sim.Step(Dt);
            Assert.AreEqual(Tuning.KiteCruise, sim.H, 0.15f);
            Assert.IsFalse(sim.Grounded);
        }

        [Test]
        public void KiteStaysAtTheChosenHeight()
        {
            var sim = EmptyGlide(out _);
            sim.Jump();
            for (int i = 0; i < 40; i++) sim.Step(Dt);
            Assert.Greater(sim.H, Tuning.WallTop + 0.3f);
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.AreEqual(Tuning.KiteHigh, sim.H, 0.1f);
            Assert.AreEqual(1, Count(sim, RunEventKind.Rise));
            sim.TargetH = 2.4f;
            for (int i = 0; i < 40; i++) sim.Step(Dt);
            Assert.AreEqual(2.4f, sim.H, 0.1f);
            sim.Tuck();
            for (int i = 0; i < 40; i++) sim.Step(Dt);
            Assert.Less(sim.H + Tuning.StandHeight, Tuning.ArchBottom - 0.2f);
        }

        [Test]
        public void KiteHitsArchAndWallWhenNothingIsDone()
        {
            var arch = EmptyGlide(out _);
            arch.Course.Items.Add(new TrackItem { Kind = ItemKind.LowBar, S = arch.S + 20f, HalfWidth = 20f, HalfLength = 0.35f, Bottom = Tuning.ArchBottom, Top = 99f });
            Ride(arch, arch.S + 40f);
            Assert.AreEqual(RunEnd.Crashed, arch.End);
            var wall = EmptyGlide(out _);
            wall.Course.Items.Add(new TrackItem { Kind = ItemKind.Wall, S = wall.S + 20f, HalfWidth = 20f, HalfLength = 0.5f, Bottom = -99f, Top = Tuning.WallTop });
            Ride(wall, wall.S + 40f);
            Assert.AreEqual(RunEnd.Crashed, wall.End);
        }

        [Test]
        public void KiteLandsAndBecomesAnotherRide()
        {
            var sim = NewRunIn(PlaceKind.Canyon);
            var bot = new AutoRider();
            while (!sim.Gliding) { bot.Drive(sim); sim.Step(Dt); }
            while (sim.Gliding) { bot.Drive(sim); sim.Step(Dt); }
            sim.Events.Clear();
            for (int i = 0; i < 60; i++) { bot.Drive(sim); sim.Step(Dt); }
            Assert.IsTrue(sim.Grounded);
            Assert.AreEqual(RideKind.Sled, sim.Ride);
            Assert.AreEqual(1, Count(sim, RunEventKind.Land));
            Assert.AreEqual(0, sim.SmallHits);
        }

        [Test]
        public void OneTrickPerRiseInTheAir()
        {
            var sim = EmptyGlide(out _);
            for (int i = 0; i < 90; i++) { sim.Trick(); sim.Step(Dt); }
            Assert.AreEqual(1, sim.Tricks);
            sim.TargetH = Tuning.KiteCruise;
            Assert.AreEqual(1, sim.Tricks);
            sim.Jump();
            sim.Step(Dt);
            for (int i = 0; i < 90; i++) { sim.Trick(); sim.Step(Dt); }
            Assert.AreEqual(2, sim.Tricks);
        }

        [Test]
        public void TubeDriftsFurtherAndBouncesOffTheBank()
        {
            float Overshoot(PlaceKind place)
            {
                var sim = NewRunIn(place);
                sim.Course.Items.Clear();
                sim.TargetX = 2f;
                float top = 0f;
                for (int i = 0; i < 120; i++) { sim.Step(Dt); top = Mathf.Max(top, sim.X); }
                return top - 2f;
            }
            Assert.Greater(Overshoot(PlaceKind.Jungle), Overshoot(PlaceKind.Snow) + 0.05f);

            var tube = NewRunIn(PlaceKind.Jungle);
            tube.Course.Items.Clear();
            tube.TargetX = Tuning.HalfWidth;
            for (int i = 0; i < 150; i++) tube.Step(Dt);
            Assert.GreaterOrEqual(Count(tube, RunEventKind.Bounce), 1);
        }

        [Test]
        public void TubeScrapeBouncesWithoutAPenalty()
        {
            var sim = NewRunIn(PlaceKind.Jungle);
            sim.Course.Items.Clear();
            sim.Course.Items.Add(Block(20f, 0.8f));
            Ride(sim, 40f);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(0, sim.SmallHits);
            Assert.GreaterOrEqual(Count(sim, RunEventKind.Bounce), 1);
        }

        /// <summary>Knows what to do, but aims badly, reacts early or late, and sometimes forgets.</summary>
        internal sealed class SloppyRider
        {
            readonly System.Random _rng;
            float _row = -1f, _aim, _late;
            bool _forgets, _done;
            public SloppyRider(int seed) { _rng = new System.Random(seed); }

            float Bell() { float t = 0f; for (int i = 0; i < 6; i++) t += (float)_rng.NextDouble(); return (t - 3f) / 0.707f; }

            public void Drive(RunSimulation sim)
            {
                foreach (var row in sim.Course.Rows)
                {
                    if (sim.S > row.S + row.HalfLength + 0.6f) continue;
                    if (row.S != _row) { _row = row.S; _aim = Bell() * 0.6f; _late = Bell() * 0.11f; _forgets = _rng.NextDouble() < 0.03; _done = false; }
                    // It cannot know about a sudden row before it is seen.
                    if (row.WakeS > 0f && sim.S < row.WakeS + sim.Speed * (0.5f + _late * 1.2f)) { if (sim.Gliding) sim.TargetH = Tuning.KiteCruise; return; }
                    sim.TargetX = row.SafeX + _aim;
                    float start = row.S - row.HalfLength, v = sim.Speed, before = float.NaN;
                    bool up = row.Kind == RowKind.Gap || row.Kind == RowKind.Wall;
                    if (up) before = sim.Gliding ? 0.55f : (RideFeel.Of(sim.Ride).JumpAirTime - row.HalfLength * 2f / v) * 0.5f;
                    else if (row.Kind == RowKind.LowBar) before = sim.Gliding ? 0.55f : 0.3f;
                    if (!_done && !_forgets && sim.S >= start - v * (before - _late)) { _done = true; if (up) sim.Jump(); else sim.Tuck(); }
                    return;
                }
            }
        }

        [Test]
        public void NoRideIsMuchHarderThanTheOthers()
        {
            var seconds = new float[3];
            var ends = new int[3];
            var hits = new int[3];
            var lengths = new System.Collections.Generic.List<float>();
            Parallel.For(0, 600, Cores, seed =>
            {
                float[] mySeconds = new float[3];
                int[] myEnds = new int[3], myHits = new int[3];
                var sim = NewRunIn((PlaceKind)(seed % Places.Count), seed);
                var rider = new SloppyRider(seed);
                while (!sim.Over && sim.S < 4000f)
                {
                    int ride = (int)sim.Ride, before = sim.SmallHits;
                    rider.Drive(sim);
                    sim.Step(Dt);
                    mySeconds[ride] += Dt;
                    myHits[ride] += sim.SmallHits - before;
                    if (sim.Over) myEnds[ride]++;
                }
                lock (lengths)
                {
                    for (int i = 0; i < 3; i++) { seconds[i] += mySeconds[i]; hits[i] += myHits[i]; ends[i] += myEnds[i]; }
                    lengths.Add(sim.Time);
                }
            });
            lengths.Sort();
            var perMinute = new float[3];
            string report = $"sloppy rider: median run {lengths[lengths.Count / 2]:0} s, best tenth {lengths[lengths.Count * 9 / 10]:0} s";
            for (int i = 0; i < 3; i++)
            {
                perMinute[i] = ends[i] / seconds[i] * 60f;
                report += $"; {(RideKind)i} ends/min {perMinute[i]:0.00}, small hits/min {hits[i] / seconds[i] * 60f:0.00}";
            }
            TestContext.WriteLine(report);
            Assert.Less(perMinute.Max() / perMinute.Min(), 2f, report);
        }

        [Test]
        public void ResetStartsAFreshRun()
        {
            var sim = EmptyRun(Block(20f, 0f));
            Ride(sim, 40f);
            sim.Reset(5);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(0, sim.Score);
            Assert.AreEqual(0f, sim.S);
            Assert.AreEqual(1, sim.Multiplier);
        }

        [Test]
        public void TrackIsSmoothAndAlwaysDownhill()
        {
            var path = new TrackPath();
            path.Reset(11);
            var last = path.At(0f);
            for (float s = 0.5f; s < 6000f; s += 0.5f)
            {
                var f = path.At(s);
                Assert.Less(f.Pos.y, last.Pos.y);
                Assert.AreEqual(0.5f, Vector3.Distance(f.Pos, last.Pos), 0.02f);
                Assert.Less(Vector3.Angle(f.Fwd, last.Fwd), 1f);
                last = f;
                path.ForgetBefore(s - 40f);
            }
        }

        [Test]
        public void ShiftingTheWorldKeepsItsShape()
        {
            var path = new TrackPath();
            path.Reset(2);
            var a = path.At(100f); var b = path.At(140f);
            path.Shift(new Vector3(-500f, 30f, 12f));
            Assert.AreEqual(Vector3.Distance(a.Pos, b.Pos), Vector3.Distance(path.At(100f).Pos, path.At(140f).Pos), 0.01f);
            path.ExtendTo(900f);
            Assert.AreEqual(1f, Vector3.Distance(path.At(600f).Pos, path.At(601f).Pos), 0.02f);
        }
    }

    /// <summary>What makes each of the other worlds special.</summary>
    public class WorldTests
    {
        const float Dt = 1f / 60f;

        static RunSimulation Empty(PlaceKind place, params TrackItem[] items)
        {
            var sim = new RunSimulation();
            sim.Reset(1, 0, place);
            sim.Course.Items.Clear();
            sim.Course.Items.AddRange(items);
            return sim;
        }

        static void Ride(RunSimulation sim, float toS) { while (!sim.Over && sim.S < toS) sim.Step(Dt); }
        static int Count(RunSimulation sim, RunEventKind kind) => sim.Events.Count(e => e.Kind == kind);

        [Test]
        public void SpecialFeaturesStayInTheirOwnWorld()
        {
            var seen = new System.Collections.Generic.HashSet<ItemKind>();
            for (int seed = 0; seed < 40; seed++)
            {
                var c = new CourseGenerator();
                c.Reset(seed);
                c.ExtendTo(9000f);
                foreach (var it in c.Items)
                {
                    seen.Add(it.Kind);
                    if (it.Kind == ItemKind.Mud) Assert.AreEqual(PlaceKind.Dunes, it.Place);
                    if (it.Kind == ItemKind.Deck) Assert.AreEqual(PlaceKind.Town, it.Place);
                    if (it.Kind == ItemKind.Rail) Assert.AreEqual(PlaceKind.Snow, it.Place);
                    if (it.Kind == ItemKind.Hoop || it.Kind == ItemKind.Bouncer) Assert.AreEqual(PlaceKind.Sky, it.Place);
                    if (it.Kind == ItemKind.Hill) Assert.IsTrue(it.Place == PlaceKind.Dunes || it.Place == PlaceKind.Jungle);
                    if (it.Kind == ItemKind.Block && it.Variant == 4) Assert.AreEqual(PlaceKind.Volcano, it.Place);
                }
                foreach (var w in c.Winds) { Assert.AreEqual(PlaceKind.Sky, c.SpanAt(w.x).Place); Assert.AreEqual(RideKind.Kite, c.SpanAt(w.y).Ride); }
            }
            foreach (var kind in new[] { ItemKind.Mud, ItemKind.Deck, ItemKind.Hill, ItemKind.Hoop, ItemKind.Bouncer }) Assert.IsTrue(seen.Contains(kind), kind + " never appears");
        }

        [Test]
        public void SinkingSandSlowsButDoesNotCountAsAHit()
        {
            var sim = Empty(PlaceKind.Dunes, new TrackItem { Kind = ItemKind.Mud, S = 20f, HalfWidth = 0.75f, HalfLength = 1.3f, Top = 0.3f });
            Ride(sim, 20f);
            Assert.IsTrue(sim.InMud);
            Assert.Less(sim.Speed, Tuning.SpeedAt(20f) * 0.7f);
            Ride(sim, 26f);
            Assert.IsFalse(sim.InMud);
            Assert.AreEqual(0, sim.SmallHits);
            Assert.AreEqual(1, Count(sim, RunEventKind.Mud));
        }

        [Test]
        public void HillThrowsTheRiderIntoTheAir()
        {
            var sim = Empty(PlaceKind.Dunes, new TrackItem { Kind = ItemKind.Hill, S = 20f, HalfWidth = 20f, HalfLength = Tuning.HillLength * 0.5f, Top = Tuning.HillHeight });
            float top = 0f;
            while (sim.S < 45f) { sim.Step(Dt); top = Mathf.Max(top, sim.H); }
            Assert.Greater(top, Tuning.HillHeight + 1.8f);
            Assert.AreEqual(1, Count(sim, RunEventKind.RampLaunch));
            Assert.IsFalse(sim.Over);
        }

        [Test]
        public void RoofsCanBeRiddenAndHoldGems()
        {
            int found = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var sim = new RunSimulation();
                sim.Reset(seed, 0, PlaceKind.Town);
                sim.Course.ExtendTo(700f);
                var row = sim.Course.Rows.FirstOrDefault(r => r.Kind == RowKind.Deck);
                if (row.HalfLength == 0f) continue;
                found++;
                var deck = sim.Course.Items.First(i => i.Kind == ItemKind.Deck);
                float x = deck.X, first = row.S - row.HalfLength;
                Assert.Greater(Mathf.Abs(x - row.SafeX), Tuning.DeckHalfWidth + CourseGenerator.Corridor, "safe path is too close to the roofs");
                sim.Course.Items.RemoveAll(i => i.Kind != ItemKind.Deck && i.Kind != ItemKind.Ramp && i.Kind != ItemKind.Coin);
                sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Ramp && Mathf.Abs(i.S - row.S) > row.HalfLength + 6f);
                void Hold(float to) { while (!sim.Over && sim.S < to) { sim.TargetX = x; sim.Step(Dt); } }
                Hold(row.S);
                Assert.AreEqual(Tuning.DeckTop, sim.H, 0.05f, $"seed {seed}: not on the roof");
                Assert.IsTrue(sim.Grounded);
                Hold(row.S + row.HalfLength + 25f);
                Assert.IsFalse(sim.Over);
                Assert.AreEqual(0, sim.SmallHits);
                Assert.GreaterOrEqual(sim.Coins, 6 * Tuning.GemCoins);
            }
            Assert.Greater(found, 20);
        }

        [Test]
        public void ARoofIsAWallForWhoStaysDown()
        {
            var sim = Empty(PlaceKind.Town, new TrackItem { Kind = ItemKind.Deck, S = 20f, HalfWidth = Tuning.DeckHalfWidth, HalfLength = 1.5f, Top = Tuning.DeckTop });
            Ride(sim, 40f);
            Assert.AreEqual(RunEnd.Crashed, sim.End);
        }

        [Test]
        public void IceCaveWallsCanBeRiddenAndHoldGems()
        {
            var sim = Empty(PlaceKind.IceCave);
            sim.TargetX = 9f;
            Ride(sim, 30f);
            for (int i = 0; i < 120; i++) { sim.TargetX = 9f; sim.Step(Dt); }
            Assert.Greater(sim.X, Tuning.HalfWidth + 0.8f);
            Assert.Greater(sim.H, 1.2f);
            Assert.IsTrue(sim.Grounded);
            Assert.Greater(sim.BankTilt, 0.5f);
            sim.TargetX = 0f;
            for (int i = 0; i < 120; i++) sim.Step(Dt);
            Assert.AreEqual(0f, sim.H, 0.01f);

            int gems = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var c = new CourseGenerator();
                c.Reset(seed, PlaceKind.IceCave);
                c.ExtendTo(500f);
                gems += c.Items.Count(i => i.Coins == Tuning.GemCoins && Mathf.Abs(i.X) > Tuning.HalfWidth);
            }
            Assert.Greater(gems, 40);
        }

        [Test]
        public void CloudsBounceOverTheHole()
        {
            var sim = Empty(PlaceKind.Snow,
                new TrackItem { Kind = ItemKind.Bouncer, S = 15f, HalfWidth = 1.6f, HalfLength = 0.9f },
                new TrackItem { Kind = ItemKind.Gap, S = 20f, HalfWidth = 20f, HalfLength = 3.4f });
            Ride(sim, 40f);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(1, Count(sim, RunEventKind.RampLaunch));
            Assert.IsTrue(sim.Grounded);
        }

        [Test]
        public void WindTunnelsAreFast()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var sim = new RunSimulation();
                sim.Reset(seed, 0, PlaceKind.Sky);
                var bot = new AutoRider();
                while (!sim.Over && !sim.InWind && sim.S < 900f) { bot.Drive(sim); sim.Step(Dt); }
                if (!sim.InWind) continue;
                for (int i = 0; i < 45; i++) { bot.Drive(sim); sim.Step(Dt); }
                Assert.Greater(sim.Speed, Tuning.SpeedAt(sim.S) * 1.15f);
                return;
            }
            Assert.Fail("no wind tunnel found");
        }
    }

    public class PowerTests
    {
        const float Dt = 1f / 60f;

        static RunSimulation Empty(params TrackItem[] items)
        {
            var sim = new RunSimulation();
            sim.Reset(1, 0, PlaceKind.Snow);
            sim.Course.Items.Clear();
            sim.Course.Lakes.Clear();
            sim.Course.Items.AddRange(items);
            return sim;
        }

        static TrackItem Block(float s, float x = 0f) => new TrackItem { Kind = ItemKind.Block, S = s, X = x, HalfWidth = 0.7f, HalfLength = 0.6f, Top = 2.3f };
        static TrackItem Gap(float s) => new TrackItem { Kind = ItemKind.Gap, S = s, HalfWidth = 20f, HalfLength = 3f };
        static TrackItem Coin(float s, float x) => new TrackItem { Kind = ItemKind.Coin, S = s, X = x, H = 0.55f, HalfWidth = 0.55f, HalfLength = 0.5f };
        static void Ride(RunSimulation sim, float toS) { while (!sim.Over && sim.S < toS) sim.Step(Dt); }
        static int Count(RunSimulation sim, RunEventKind kind) => sim.Events.Count(e => e.Kind == kind);

        [Test]
        public void TouchingAPowerUpStartsItAndItEndsOnTime()
        {
            foreach (PowerKind kind in System.Enum.GetValues(typeof(PowerKind)))
            {
                var sim = Empty(new TrackItem { Kind = ItemKind.Power, Variant = (int)kind, S = 15f, H = 1f, HalfWidth = 0.8f, HalfLength = 0.6f });
                Ride(sim, 17f);
                Assert.IsTrue(sim.Has(kind), kind + " did not start");
                if (kind == PowerKind.Shield) continue;
                float left = Powers.SecondsOf(kind);
                for (float t = 0f; t < left - 0.4f; t += Dt) sim.Step(Dt);
                Assert.IsTrue(sim.Has(kind), kind + " ended too early");
                for (int i = 0; i < 30; i++) sim.Step(Dt);
                Assert.IsFalse(sim.Has(kind), kind + " did not end");
                Assert.AreEqual(1, Count(sim, RunEventKind.PowerEnded));
            }
        }

        [Test]
        public void MagnetPullsCoinsFromTheWholeSlope()
        {
            var with = Empty(Coin(40f, 4f), Coin(44f, -4f));
            with.Give(PowerKind.Magnet);
            Ride(with, 60f);
            Assert.AreEqual(2, with.Coins);
            var without = Empty(Coin(40f, 4f), Coin(44f, -4f));
            Ride(without, 60f);
            Assert.AreEqual(0, without.Coins);
        }

        [Test]
        public void ShieldSavesOneCrashAndOneFall()
        {
            var sim = Empty(Block(25f), Block(70f));
            sim.Give(PowerKind.Shield);
            Ride(sim, 50f);
            Assert.IsFalse(sim.Over);
            Assert.IsFalse(sim.HasShield);
            Assert.AreEqual(1, Count(sim, RunEventKind.Rescue));
            Ride(sim, 90f);
            Assert.AreEqual(RunEnd.Crashed, sim.End);

            sim = Empty(Gap(25f));
            sim.Give(PowerKind.Shield);
            Ride(sim, 50f);
            Assert.IsFalse(sim.Over, "shield did not save from the gap");
            Assert.IsTrue(sim.Grounded);
        }

        [Test]
        public void RocketFliesSafelyOverEverythingAndLandsSafely()
        {
            var items = Enumerable.Range(2, 30).Select(i => i % 3 == 0 ? Gap(i * 10f) : Block(i * 10f)).ToArray();
            var sim = Empty(items);
            sim.Give(PowerKind.Rocket);
            float start = sim.S;
            bool landed = false;
            for (float t = 0f; t < Powers.SecondsOf(PowerKind.Rocket) + Tuning.SafeAfterRocket - 0.1f; t += Dt)
            {
                sim.Step(Dt);
                Assert.IsFalse(sim.Over, $"{sim.End} after {t:0.0} s");
                landed |= !sim.Flying && sim.Grounded;
            }
            Assert.IsTrue(landed);
            Assert.AreEqual(0, sim.SmallHits);
            Assert.Greater(sim.S - start, 90f);
        }

        [Test]
        public void DoubleScoreDoublesDistanceAndCoins()
        {
            var one = Empty(Coin(20f, 0f)); Ride(one, 40f);
            var two = Empty(Coin(20f, 0f)); two.Give(PowerKind.DoubleScore); Ride(two, 40f);
            Assert.AreEqual(one.Score * 2, two.Score, 3);
            Assert.AreEqual(one.Coins, two.Coins);
        }

        [Test]
        public void GiantSmashesAndGhostPassesThrough()
        {
            var giant = Empty(Block(25f));
            giant.Give(PowerKind.Giant);
            Ride(giant, 40f);
            Assert.IsFalse(giant.Over);
            Assert.AreEqual(1, Count(giant, RunEventKind.Smash));
            Assert.IsTrue(giant.Events.Any(e => e.Kind == RunEventKind.Smash && e.Points > 0));

            var ghost = Empty(Block(25f), Gap(45f));
            ghost.Give(PowerKind.Ghost);
            Ride(ghost, 60f);
            Assert.IsFalse(ghost.Over);
            Assert.AreEqual(0, Count(ghost, RunEventKind.Smash) + ghost.SmallHits + ghost.NearMisses);
        }

        [Test]
        public void GhostNeverEndsOverAGap()
        {
            for (int k = 0; k < 40; k++)
            {
                var sim = Empty();
                sim.Give(PowerKind.Ghost);
                while (sim.PowerLeft(PowerKind.Ghost) > 0.06f) sim.Step(Dt);
                sim.Course.Items.Clear();
                sim.Course.Items.Add(Gap(sim.S + 3f + k * 0.25f));
                Ride(sim, sim.S + 25f);
                // A gap that starts after the ghost and its safe moment is over still needs a jump.
                if (k < 24) Assert.IsFalse(sim.Over, "gap " + k);
            }
        }

        [Test]
        public void SlowMotionSlowsTheSlopeButNotTheSteering()
        {
            float Metres(bool slow, out float x)
            {
                var sim = Empty();
                if (slow) sim.Give(PowerKind.SlowMotion);
                for (int i = 0; i < 60; i++) sim.Step(Dt);
                float from = sim.S;
                sim.TargetX = 4f;
                for (int i = 0; i < 12; i++) sim.Step(Dt);
                x = sim.X;
                return sim.S - from;
            }
            float normal = Metres(false, out float xNormal), slowed = Metres(true, out float xSlow);
            Assert.AreEqual(Tuning.SlowScale, slowed / normal, 0.05f);
            Assert.AreEqual(xNormal, xSlow, 0.05f);
        }

        [Test]
        public void FreezeStopsTheDanger()
        {
            var sim = Empty();
            sim.Give(PowerKind.Freeze);
            for (int i = 0; i < 4; i++)
            {
                sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, S = sim.S + 6f, HalfWidth = 0.6f, HalfLength = 0.5f, Top = 0.45f });
                for (int k = 0; k < 75; k++) sim.Step(Dt);
            }
            Assert.AreEqual(4, sim.SmallHits);
            Assert.IsFalse(sim.Over);
            Assert.Greater(sim.DangerDistance, Tuning.DangerStart);
        }

        [Test]
        public void TunnelsHoldGemsAndCanBeRiddenBothWays()
        {
            int found = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var sim = new RunSimulation();
                sim.Reset(seed, 0, PlaceKind.Snow);
                var row = sim.Course.Rows.FirstOrDefault(r => r.Kind == RowKind.Tunnel);
                for (int i = 0; row.HalfLength == 0f && i < 20; i++)
                {
                    sim.Course.ExtendTo(150f + i * 30f);
                    row = sim.Course.Rows.FirstOrDefault(r => r.Kind == RowKind.Tunnel);
                }
                if (row.HalfLength == 0f) continue;
                found++;
                var rails = sim.Course.Items.Where(i => i.Kind == ItemKind.Rail).Take(2).ToArray();
                float middle = (rails[0].X + rails[1].X) * 0.5f;
                Assert.Greater(Mathf.Abs(middle - row.SafeX), Tuning.TunnelRail + 0.3f + CourseGenerator.Corridor, "safe path is too close to the tunnel");
                // Only the tunnel is kept, and the rider goes for the gems.
                sim.Course.Items.RemoveAll(i => i.Kind != ItemKind.Rail && i.Kind != ItemKind.Coin);
                // The finger stays on the tunnel, also when the wind blows.
                while (!sim.Over && sim.S < row.S + row.HalfLength + 2f) { sim.TargetX = middle; sim.Step(Dt); }
                Assert.IsFalse(sim.Over);
                Assert.AreEqual(0, sim.SmallHits);
                Assert.GreaterOrEqual(sim.Coins, 6 * Tuning.GemCoins);
            }
            Assert.Greater(found, 25);
        }

        [Test]
        public void IceIsSlipperyAndOnlyInTheSnow()
        {
            float Overshoot(bool ice)
            {
                var sim = Empty();
                if (ice) sim.Course.Lakes.Add(new Vector2(-5f, 200f));
                sim.TargetX = 2f;
                float top = 0f;
                for (int i = 0; i < 120; i++) { sim.Step(Dt); top = Mathf.Max(top, sim.X); }
                return top - 2f;
            }
            Assert.Greater(Overshoot(true), Overshoot(false) + 0.15f);

            int lakes = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var c = new CourseGenerator();
                c.Reset(seed);
                c.ExtendTo(4000f);
                foreach (var lake in c.Lakes)
                {
                    lakes++;
                    Assert.AreEqual(PlaceKind.Snow, c.SpanAt(lake.x).Place);
                    Assert.AreEqual(PlaceKind.Snow, c.SpanAt(lake.y).Place);
                    Assert.IsFalse(c.Items.Any(i => i.Kind == ItemKind.Gap && i.S + i.HalfLength > lake.x && i.S - i.HalfLength < lake.y), "gap in a lake");
                }
            }
            Assert.Greater(lakes, 10);
        }

        [Test]
        public void EveryPowerUpAppearsAndNeverTwiceInARow()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int seed = 0; seed < 10; seed++)
            {
                var c = new CourseGenerator();
                c.Reset(seed);
                c.ExtendTo(6000f);
                var all = c.Items.Where(i => i.Kind == ItemKind.Power).ToArray();
                Assert.Greater(all.Length, 6);
                for (int i = 0; i < all.Length; i++)
                {
                    seen.Add(all[i].Variant);
                    if (i > 0) Assert.AreNotEqual(all[i - 1].Variant, all[i].Variant);
                }
            }
            Assert.AreEqual(Powers.Count, seen.Count);
        }
    }

    public class GestureTests
    {
        const float W = 1000f;

        static Gesture Move(GestureReader g, Vector2 from, Vector2 to, float seconds, ref float time, out float drag)
        {
            var found = Gesture.None;
            drag = 0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * 60f));
            for (int i = 0; i <= n; i++)
            {
                var r = g.Update(true, Vector2.Lerp(from, to, i / (float)n), time, W);
                drag += g.Drag;
                if (r != Gesture.None) { Assert.AreEqual(Gesture.None, found, "fired twice"); found = r; }
                time += 1f / 60f;
            }
            return found;
        }

        [Test]
        public void QuickUpAndDownAreSwipes()
        {
            float t = 0f;
            var g = new GestureReader();
            Assert.AreEqual(Gesture.SwipeUp, Move(g, new Vector2(500, 500), new Vector2(520, 750), 0.12f, ref t, out _));
            Assert.AreEqual(Gesture.None, g.Update(false, Vector2.zero, t, W));
            Assert.AreEqual(Gesture.SwipeDown, Move(g, new Vector2(500, 500), new Vector2(480, 250), 0.12f, ref t, out _));
        }

        [Test]
        public void SidewaysDragOnlySteers()
        {
            float t = 0f;
            var g = new GestureReader();
            Assert.AreEqual(Gesture.None, Move(g, new Vector2(300, 500), new Vector2(600, 520), 0.3f, ref t, out float drag));
            Assert.AreEqual(0.3f - GestureReader.Slack, drag, 0.001f);
            Assert.AreEqual(Gesture.None, g.Update(false, Vector2.zero, t, W));
        }

        [Test]
        public void SwipeWorksInTheMiddleOfADrag()
        {
            float t = 0f;
            var g = new GestureReader();
            Move(g, new Vector2(300, 500), new Vector2(600, 500), 0.4f, ref t, out _);
            Assert.AreEqual(Gesture.SwipeUp, Move(g, new Vector2(600, 500), new Vector2(620, 740), 0.12f, ref t, out _));
        }

        [Test]
        public void ARelaxedSwipeStillCounts()
        {
            float t = 0f;
            var g = new GestureReader();
            Assert.AreEqual(Gesture.SwipeUp, Move(g, new Vector2(500, 500), new Vector2(530, 620), 0.22f, ref t, out _));
        }

        [Test]
        public void TheKiteFollowsTheFingerBothWaysAtOnce()
        {
            var g = new GestureReader();
            Vector2 total = Vector2.zero;
            for (int i = 0; i <= 30; i++)
            {
                g.Update(true, new Vector2(500 + i * 5, 500 + i * 8), i / 60f, W);
                total += g.Move;
            }
            Assert.AreEqual(0.15f - GestureReader.Slack, total.x, 0.001f);
            Assert.AreEqual(0.24f - GestureReader.Slack, total.y, 0.001f);
        }

        [Test]
        public void PullingTheFingerBackIsNotASecondSwipe()
        {
            float t = 0f;
            var g = new GestureReader();
            Move(g, new Vector2(500, 500), new Vector2(500, 750), 0.12f, ref t, out _);
            Assert.AreEqual(Gesture.None, Move(g, new Vector2(500, 750), new Vector2(500, 640), 0.2f, ref t, out _));
        }

        [Test]
        public void AShakingFingerDoesNotSteer()
        {
            var g = new GestureReader();
            for (int i = 0; i < 120; i++)
            {
                g.Update(true, new Vector2(500 + ((i + 1) % 3 - 1) * 9, 500 + (i % 2) * 9), i / 60f, W);
                Assert.AreEqual(Vector2.zero, g.Move);
                Assert.AreEqual(0f, g.Drag);
            }
        }

        [Test]
        public void AShortQuickFlickWorksAlsoWhileSteering()
        {
            float t = 0f;
            var g = new GestureReader();
            Assert.AreEqual(Gesture.SwipeUp, Move(g, new Vector2(500, 500), new Vector2(505, 570), 0.07f, ref t, out _));
            g.Update(false, Vector2.zero, t, W);
            Move(g, new Vector2(300, 500), new Vector2(600, 500), 0.15f, ref t, out _);
            Assert.AreEqual(Gesture.SwipeUp, Move(g, new Vector2(600, 500), new Vector2(610, 600), 0.1f, ref t, out _), "straight after a fast drag");
        }

        [Test]
        public void ADiagonalDragStillSteers()
        {
            float t = 0f;
            var g = new GestureReader();
            Assert.AreEqual(Gesture.None, Move(g, new Vector2(300, 500), new Vector2(600, 700), 0.3f, ref t, out float drag));
            Assert.Greater(drag, 0.27f);
        }

        [Test]
        public void ASecondFingerTakesOverWithoutATapOrAJump()
        {
            var g = new GestureReader();
            g.Update(true, new Vector2(200, 500), 0f, W);
            g.Update(true, new Vector2(260, 500), 0.02f, W);
            g.Take(new Vector2(800, 200), 0.04f);
            Assert.AreEqual(0f, g.Drag);
            Assert.AreEqual(Gesture.None, g.Update(true, new Vector2(803, 201), 0.06f, W));
            Assert.AreEqual(0f, g.Drag);
            Assert.AreEqual(Gesture.None, g.Update(false, Vector2.zero, 0.08f, W), "not a tap");
        }

        [Test]
        public void ShortTouchIsATap()
        {
            var g = new GestureReader();
            g.Update(true, new Vector2(500, 500), 0f, W);
            g.Update(true, new Vector2(503, 498), 0.08f, W);
            Assert.AreEqual(Gesture.Tap, g.Update(false, Vector2.zero, 0.1f, W));
            g.Update(true, new Vector2(500, 500), 1f, W);
            g.Update(true, new Vector2(500, 500), 1.6f, W);
            Assert.AreEqual(Gesture.None, g.Update(false, Vector2.zero, 1.61f, W));
        }
    }
}
