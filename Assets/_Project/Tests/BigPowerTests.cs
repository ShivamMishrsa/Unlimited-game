using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    public class BigPowerTests
    {
        const float Dt = 1f / 60f;
        static readonly ParallelOptions Cores = new ParallelOptions { MaxDegreeOfParallelism = 4 };
        static readonly CharacterKind[] Everyone = (CharacterKind[])Enum.GetValues(typeof(CharacterKind));

        /// <summary>A rider on an empty slope; full means that the big power can be used.</summary>
        static RunSimulation Run(CharacterKind who, bool full = true, PlaceKind place = PlaceKind.Snow)
        {
            var sim = new RunSimulation();
            sim.Reset(1, 0, place, Kit.For(who));
            Clear(sim);
            if (full) Fill(sim);
            return sim;
        }

        static void Clear(RunSimulation sim) { sim.Course.ExtendTo(1500f); sim.Course.Items.Clear(); }

        static void Fill(RunSimulation sim)
        {
            Coin(sim, sim.S, sim.X, BigPowers.Coins);
            sim.Step(Dt);
        }

        static TrackItem Coin(RunSimulation sim, float s, float x, int coins = 1)
        {
            var it = new TrackItem { Kind = ItemKind.Coin, S = s, X = x, H = sim.H + 0.75f, HalfWidth = 0.5f, HalfLength = 0.5f, Coins = coins };
            sim.Course.Items.Insert(0, it);
            return it;
        }

        static TrackItem Block(RunSimulation sim, float ahead)
        {
            var it = new TrackItem { Kind = ItemKind.Block, S = sim.S + ahead, X = sim.X, HalfWidth = 2f, HalfLength = 0.5f, Bottom = -9f, Top = 3f };
            sim.Course.Items.Add(it);
            return it;
        }

        static void Ride(RunSimulation sim, float seconds, Action each = null)
        {
            for (float t = 0f; t < seconds && !sim.Over; t += Dt) { sim.TargetX = 0f; sim.Step(Dt); each?.Invoke(); }
        }

        [Test]
        public void CoinsFillItUpAndADoubleTapUsesIt()
        {
            foreach (var who in Everyone)
            {
                var sim = Run(who, false);
                Assert.IsFalse(sim.UseBig(), "not full yet");
                for (int i = 0; i < BigPowers.Coins; i++)
                {
                    Assert.IsFalse(sim.BigReady, $"{who} after {i} coins");
                    Coin(sim, sim.S, sim.X);
                    sim.Step(Dt);
                }
                Assert.IsTrue(sim.BigReady, who.ToString());
                Assert.AreEqual(1, sim.Events.Count(e => e.Kind == RunEventKind.BigReady));
                Assert.IsTrue(sim.UseBig());
                Assert.IsFalse(sim.UseBig(), "only once");
                Assert.IsTrue(sim.BigOn);
                Ride(sim, BigPowers.Of(who).Seconds + 0.1f);
                Assert.IsFalse(sim.BigOn);
                Assert.AreEqual(1, sim.Events.Count(e => e.Kind == RunEventKind.BigEnded));
                Assert.IsFalse(sim.Over);
            }
        }

        [Test]
        public void TheDailyChallengeHasNone()
        {
            var sim = new RunSimulation();
            sim.Reset(1, 0, PlaceKind.Snow, Kit.Plain);
            Clear(sim);
            Fill(sim); Fill(sim);
            Assert.AreEqual(0f, sim.BigCharge);
            Assert.IsFalse(sim.UseBig());
        }

        [Test]
        public void EveryoneCanUseItEverywhereAndStaysSafe()
        {
            var problems = new ConcurrentQueue<string>();
            var used = new int[Characters.Count];
            Parallel.For(0, Characters.Count * 24, Cores, n =>
            {
                int who = n % Characters.Count;
                var sim = new RunSimulation();
                sim.Reset(1000 + n, 0, null, Kit.For((CharacterKind)who));
                var bot = new AutoRider { DoTricks = n / Characters.Count % 2 == 1 };
                int times = 0;
                while (!sim.Over && sim.SmallHits == 0 && sim.S < 6000f)
                {
                    bot.Drive(sim);
                    if (sim.UseBig()) times++;
                    sim.Step(Dt);
                }
                System.Threading.Interlocked.Add(ref used[who], times);
                if (sim.Over || sim.SmallHits > 0) problems.Enqueue($"{(CharacterKind)who} seed {1000 + n}: {sim.End} at {sim.S:0} m in {sim.Span.Place}, hits {sim.SmallHits}, big on {sim.BigOn}");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
            Assert.IsTrue(used.All(u => u > 24), "used " + string.Join(", ", used));
            TestContext.WriteLine("used " + string.Join(", ", used.Select((u, i) => $"{(CharacterKind)i} {u}")));
        }

        [Test]
        public void KaiAndPipSmashThroughEverything()
        {
            foreach (var who in new[] { CharacterKind.Kai, CharacterKind.Pip })
            {
                var sim = Run(who);
                bool shield = sim.HasShield;
                sim.UseBig();
                var a = Block(sim, 15f); var b = Block(sim, 45f);
                sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Gap, S = sim.S + 65f, HalfWidth = 9f, HalfLength = 6f });
                int score = sim.Score;
                Ride(sim, 4.2f);
                Assert.IsTrue(a.Smashed && b.Smashed, who.ToString());
                Assert.IsFalse(sim.Over, who.ToString());
                Assert.AreEqual(0, sim.SmallHits);
                Assert.AreEqual(shield, sim.HasShield, "the shield is saved for later");
                Assert.Greater(sim.Score, score + 100);
            }
        }

        [Test]
        public void TheBridgeNeverEndsOverAGap()
        {
            var sim = Run(CharacterKind.Pip);
            sim.UseBig();
            float ends = sim.S;
            Ride(sim, BigPowers.Of(CharacterKind.Pip).Seconds - 0.2f);
            sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Gap, S = sim.S + 16f, HalfWidth = 9f, HalfLength = 15f });
            Ride(sim, 3f);
            Assert.IsFalse(sim.Over);
            Assert.IsFalse(sim.BigOn);
        }

        [Test]
        public void PipIsFaster()
        {
            var a = Run(CharacterKind.Pip); var b = Run(CharacterKind.Pip);
            a.UseBig();
            Ride(a, 4f); Ride(b, 4f);
            Assert.Greater(a.S, b.S * 1.25f);
        }

        [Test]
        public void LunaGetsPointsOnceAndLandsSafely()
        {
            var sim = Run(CharacterKind.Luna);
            sim.UseBig();
            Block(sim, 20f);
            float top = 0f;
            Ride(sim, 4f, () => top = Mathf.Max(top, sim.H));
            Assert.Greater(top, 2.5f);
            Assert.IsTrue(sim.Grounded);
            Assert.IsFalse(sim.Over);
            Assert.AreEqual(1, sim.Tricks);
            Assert.AreEqual(BigPowers.SuperTrickPoints * 1.2f, sim.Events.Single(e => e.Kind == RunEventKind.TrickDone).Points, 1f);
        }

        [Test]
        public void MaxGetsThreeWithoutCountingAsPickedUp()
        {
            var sim = Run(CharacterKind.Max);
            sim.UseBig();
            Assert.IsTrue(sim.HasShield && sim.Has(PowerKind.Magnet) && sim.Has(PowerKind.DoubleScore));
            Assert.AreEqual(0, sim.Stats.Get(StatKind.Powers));
        }

        [Test]
        public void ZuriCountsCoinsThreeTimes()
        {
            var sim = Run(CharacterKind.Zuri);
            int before = sim.Coins;
            sim.UseBig();
            Coin(sim, sim.S, sim.X); sim.Step(Dt);
            Assert.AreEqual(before + 3, sim.Coins);
            Assert.AreEqual(sim.Coins, sim.Stats.Get(StatKind.Coins));
            Assert.AreEqual(0f, sim.BigCharge, "it does not fill itself up again");
        }

        [Test]
        public void BoltPullsCoinsFromFarAhead()
        {
            foreach (bool use in new[] { false, true })
            {
                var sim = Run(CharacterKind.Bolt);
                int before = sim.Coins;
                if (use) sim.UseBig();
                for (int i = 0; i < 8; i++) Coin(sim, sim.S + 30f - i, i % 2 == 0 ? 4.5f : -4.5f);
                Ride(sim, 0.9f);
                Assert.AreEqual(use ? before + 8 : before, sim.Coins);
            }
        }

        [Test]
        public void YukiStopsTheDangerAndMovingThings()
        {
            var sim = Run(CharacterKind.Yuki);
            sim.UseBig();
            float clock = sim.MoveTime;
            Ride(sim, 2f);
            Assert.AreEqual(clock, sim.MoveTime);
            Assert.AreEqual(0f, sim.DangerCloseness);
            sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Bump, S = sim.S + 3f, X = sim.X, HalfWidth = 2f, HalfLength = 0.5f, Bottom = -9f, Top = 9f });
            float distance = sim.DangerDistance;
            Ride(sim, 1f);
            Assert.AreEqual(1, sim.SmallHits);
            Assert.GreaterOrEqual(sim.DangerDistance, distance - 0.01f);
            Ride(sim, 8f);
            Assert.Greater(sim.MoveTime, clock);
        }

        [Test]
        public void CocoFloatsOverObstacles()
        {
            var sim = Run(CharacterKind.Coco);
            sim.UseBig();
            for (int i = 1; i < 5; i++) Block(sim, i * 18f);
            float low = 99f;
            Ride(sim, 5f, () => { if (sim.BigLeft < 0.8f) low = Mathf.Min(low, sim.H); });
            Assert.Greater(low, 3f);
            Ride(sim, 2f);
            Assert.IsTrue(sim.Grounded);
            Assert.AreEqual(0, sim.SmallHits);
        }

        [Test]
        public void ATrickOfTheFirstTapIsTakenBack()
        {
            var sim = Run(CharacterKind.Kai);
            sim.Jump(); sim.Step(Dt); sim.Step(Dt);
            sim.Trick();
            Assert.IsTrue(sim.InTrick);
            Assert.IsTrue(sim.UseBig());
            Assert.IsFalse(sim.InTrick);
        }

        [Test]
        public void TwoQuickTapsAreADoubleTap()
        {
            float t = 0f;
            var g = new GestureReader();
            Gesture Tap(Vector2 at) { g.Update(true, at, t, 1000f); t += 0.06f; var r = g.Update(false, at, t, 1000f); return r; }
            Assert.AreEqual(Gesture.Tap, Tap(new Vector2(500, 500)));
            t += 0.12f;
            Assert.AreEqual(Gesture.DoubleTap, Tap(new Vector2(540, 480)));
            t += 0.12f;
            Assert.AreEqual(Gesture.Tap, Tap(new Vector2(540, 480)), "the third tap starts again");
            t += 0.6f;
            Assert.AreEqual(Gesture.Tap, Tap(new Vector2(540, 480)), "too slow");
            t += 0.1f;
            Assert.AreEqual(Gesture.Tap, Tap(new Vector2(100, 480)), "two different places");
        }
    }
}
