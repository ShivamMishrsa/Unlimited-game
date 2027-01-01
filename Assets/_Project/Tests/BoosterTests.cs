using System.Linq;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    public class BoosterTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void EverybodyBeginsWithTwoRocketLaunchers()
        {
            Assert.AreEqual(2, new Profile().BoostersOf(BoosterKind.Rocket));
            Assert.AreEqual(0, new Profile().BoostersOf(BoosterKind.Magnet));
            // Somebody who played before there were boosters.
            var old = JsonUtility.FromJson<Profile>("{\"Coins\":70,\"Runs\":12}");
            old.Repair();
            Assert.AreEqual(2, old.BoostersOf(BoosterKind.Rocket));
            // Used up stays used up.
            old.Boosters[0] = 0;
            var again = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(old));
            again.Repair();
            Assert.AreEqual(0, again.BoostersOf(BoosterKind.Rocket));
        }

        [Test]
        public void BoostersCostCoinsAndAreUsedOnce()
        {
            var p = new Profile { Coins = 1150 };
            Assert.IsFalse(p.ChooseBooster(BoosterKind.Score, true), "none yet");
            Assert.IsTrue(p.BuyBooster(BoosterKind.Score));
            Assert.AreEqual(350, p.Coins);
            Assert.IsFalse(p.BuyBooster(BoosterKind.Score), "too expensive");
            Assert.AreEqual(0, p.UseBoosters().Count, "only chosen ones are used");
            Assert.IsTrue(p.ChooseBooster(BoosterKind.Score, true));
            Assert.IsTrue(p.ChooseBooster(BoosterKind.Rocket, true));
            Assert.IsTrue(p.ChooseBooster(BoosterKind.Rocket, false), "put back");
            CollectionAssert.AreEqual(new[] { BoosterKind.Score }, p.UseBoosters());
            Assert.AreEqual(0, p.BoostersOf(BoosterKind.Score));
            Assert.AreEqual(2, p.BoostersOf(BoosterKind.Rocket));
            Assert.AreEqual(0, p.UseBoosters().Count, "not again by itself");
        }

        [Test]
        public void TheRocketLauncherCarriesOverEverythingInEveryWorld()
        {
            float most = 0f, extra = 0f;
            int n = 0;
            foreach (PlaceKind place in System.Enum.GetValues(typeof(PlaceKind)))
                for (int seed = 0; seed < 12; seed++, n++)
                {
                    int Coins(bool rocket, out float seconds)
                    {
                        var sim = new RunSimulation();
                        sim.Reset(seed, 0, place);
                        if (rocket) sim.Boost(BoosterKind.Rocket);
                        var bot = new AutoRider();
                        // Nobody steers during the flight.
                        while (sim.S < Boosters.LaunchMetres - 1f && rocket) { sim.Step(Dt); Assert.IsFalse(sim.Over); Assert.IsTrue(sim.Flying, "at " + sim.S); }
                        seconds = sim.Time;
                        while (sim.S < 420f) { bot.Drive(sim); sim.Step(Dt); }
                        Assert.IsFalse(sim.Over, place + " " + seed);
                        Assert.IsFalse(sim.Launching);
                        Assert.AreEqual(0, sim.SmallHits, place + " " + seed);
                        if (rocket) Assert.AreEqual(0, sim.Stats.Get(StatKind.Powers) - sim.Events.Count(e => e.Kind == RunEventKind.PowerUp), "not counted as picked up");
                        return sim.Coins;
                    }
                    int with = Coins(true, out float time);
                    extra += with - Coins(false, out _);
                    most = Mathf.Max(most, time);
                }
            TestContext.WriteLine($"300 m in at most {most:0.0} s, {extra / n:0} coins more than riding");
            Assert.Less(most, 11.5f);
            Assert.Less(extra / n, Boosters.PriceOf(BoosterKind.Rocket) * 0.4f, "must not earn its own price");
        }

        [Test]
        public void MagnetAndDoubleScoreLastAsLongAsTheySay()
        {
            foreach (var kind in new[] { BoosterKind.Magnet, BoosterKind.Score })
            {
                var sim = new RunSimulation();
                sim.Reset(3, 0, PlaceKind.Snow);
                sim.Boost(kind);
                var power = Boosters.PowerOf(kind);
                float time = 0f;
                while (sim.Has(power)) { sim.Course.Items.Clear(); sim.Course.Rows.Clear(); sim.Step(Dt); time += Dt; }
                Assert.AreEqual(kind == BoosterKind.Magnet ? 30f : 45f, time, 0.1f);
            }
        }

        [Test]
        public void GatesComeEarlyAndGivePointsButNoCoins()
        {
            var sim = new RunSimulation();
            sim.Reset(5, 0, PlaceKind.Snow);
            var gates = new System.Collections.Generic.List<float>();
            var bot = new AutoRider();
            while (sim.S < 2100f)
            {
                bot.Drive(sim); sim.Step(Dt);
                foreach (var e in sim.Events) if (e.Kind == RunEventKind.Milestone) { gates.Add(Mathf.Round(sim.S / 10f) * 10f); Assert.GreaterOrEqual(e.Points, 50); }
                sim.Events.Clear();
            }
            CollectionAssert.AreEqual(new[] { 100f, 250f, 500f, 750f, 1000f, 1500f, 2000f }, gates);
        }

        [Test]
        public void TheFirstMinuteIsFull()
        {
            int second = 0, storm = 0, jump = 0, power = 0, n = 0;
            for (int seed = 0; seed < 90; seed++, n++)
            {
                var sim = new RunSimulation();
                sim.Reset(seed);
                var bot = new AutoRider();
                var first = sim.Span.Place;
                bool s2 = false, st = false, j = false, p = false;
                while (sim.Time < 60f && !sim.Over)
                {
                    bot.Drive(sim); sim.Step(Dt);
                    s2 |= sim.Span.Place != first;
                    foreach (var e in sim.Events)
                    {
                        st |= e.Kind == RunEventKind.StormComing;
                        j |= e.Kind == RunEventKind.RampLaunch && sim.Time < 6f;
                    }
                    if (sim.Time < 15f) p |= sim.Course.Items.Any(i => i.Kind == ItemKind.Power && i.S < sim.S + 30f);
                    sim.Events.Clear();
                }
                Assert.IsFalse(sim.Over, "seed " + seed);
                if (s2) second++; if (st) storm++; if (j) jump++; if (p) power++;
            }
            string report = $"of {n} rides: second world {second}, storm {storm}, jump in 6 s {jump}, power-up in 15 s {power}";
            TestContext.WriteLine(report);
            Assert.Greater(second, n * 0.95f, report);
            Assert.Greater(storm, n * 0.9f, report);
            Assert.Greater(jump, n * 0.9f, report);
            Assert.Greater(power, n * 0.8f, report);
        }
    }
}
