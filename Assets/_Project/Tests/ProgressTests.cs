using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    public class ProgressTests
    {
        const float Dt = 1f / 60f;
        static readonly ParallelOptions Cores = new ParallelOptions { MaxDegreeOfParallelism = 4 };
        static IEnumerable<CharacterKind> Everyone => (CharacterKind[])Enum.GetValues(typeof(CharacterKind));

        static RunSimulation Run(CharacterKind who, PlaceKind place = PlaceKind.Snow, bool empty = true, int seed = 1)
        {
            var sim = new RunSimulation();
            sim.Reset(seed, 0, place, Kit.For(who));
            if (empty) sim.Course.Items.Clear();
            return sim;
        }

        static RunSimulation Finished(Action<RunStats> fill = null)
        {
            var sim = Run(CharacterKind.Luna);
            sim.Stats.Reset();
            fill?.Invoke(sim.Stats);
            return sim;
        }

        // ---- Characters ----

        [Test]
        public void EveryCharacterCanRideEverySlope()
        {
            var problems = new ConcurrentQueue<string>();
            Parallel.For(0, 8 * 24, Cores, n =>
            {
                var who = (CharacterKind)(n % 8);
                var kit = Kit.For(who);
                // Half of them with every upgrade bought.
                if (n / 8 % 2 == 1) for (int i = 0; i < kit.Levels.Length; i++) kit.Levels[i] = Powers.MaxLevel;
                var sim = new RunSimulation();
                sim.Reset(n, 0, null, kit);
                var bot = new AutoRider { DoTricks = n / 16 % 2 == 1 };
                while (!sim.Over && sim.SmallHits == 0 && sim.S < 6000f) { bot.Drive(sim); sim.Step(Dt); }
                if (sim.Over || sim.SmallHits > 0) problems.Enqueue($"{who} seed {n}: {sim.End} at {sim.S:0} m, hits {sim.SmallHits}");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void KaiStartsWithAShieldAndOthersDoNot()
        {
            foreach (var who in Everyone) Assert.AreEqual(who == CharacterKind.Kai, Run(who).HasShield, who.ToString());
        }

        [Test]
        public void LunaGetsMoreForTricks()
        {
            int Points(CharacterKind who)
            {
                var sim = Run(who);
                sim.Jump(); sim.Step(Dt); sim.Trick();
                for (int i = 0; i < 40; i++) sim.Step(Dt);
                return sim.Events.Single(e => e.Kind == RunEventKind.TrickDone).Points;
            }
            Assert.AreEqual(100, Points(CharacterKind.Zuri));
            Assert.AreEqual(120, Points(CharacterKind.Luna));
        }

        [Test]
        public void MaxAndUpgradesMakePowersLonger()
        {
            var kit = Kit.For(CharacterKind.Max);
            Assert.AreEqual(12f, kit.SecondsOf(PowerKind.Magnet), 0.01f);
            kit = Kit.For(CharacterKind.Luna);
            kit.Levels[(int)PowerKind.Magnet] = 5;
            Assert.AreEqual(15f, kit.SecondsOf(PowerKind.Magnet), 0.01f);
            var sim = new RunSimulation();
            sim.Reset(1, 0, PlaceKind.Snow, kit);
            sim.Course.Items.Clear();
            sim.Give(PowerKind.Magnet);
            for (float t = 0f; t < 14.5f; t += Dt) { sim.Step(Dt); sim.Course.Items.Clear(); }
            Assert.IsTrue(sim.Has(PowerKind.Magnet));
            for (float t = 0f; t < 1f; t += Dt) { sim.Step(Dt); sim.Course.Items.Clear(); }
            Assert.IsFalse(sim.Has(PowerKind.Magnet));
        }

        [Test]
        public void ZuriFindsMoreGems()
        {
            int Gems(bool treasure)
            {
                int n = 0;
                for (int seed = 0; seed < 20; seed++)
                {
                    var c = new CourseGenerator();
                    c.Reset(seed, null, treasure);
                    c.ExtendTo(4000f);
                    n += c.Items.Count(i => i.Kind == ItemKind.Coin && i.Coins > 1);
                }
                return n;
            }
            Assert.Greater(Gems(true), Gems(false) * 1.5f);
        }

        [Test]
        public void PipSteersQuickerOnWater()
        {
            float SecondsAcross(CharacterKind who)
            {
                var sim = Run(who, PlaceKind.Jungle);
                sim.TargetX = 3f;
                float t = 0f;
                while (sim.X < 2.7f && t < 3f) { sim.Step(Dt); sim.Course.Items.Clear(); t += Dt; }
                return t;
            }
            Assert.Less(SecondsAcross(CharacterKind.Pip), SecondsAcross(CharacterKind.Luna) * 0.85f);
        }

        [Test]
        public void BoltPullsOnlyCloseCoins()
        {
            int Coins(CharacterKind who, float x)
            {
                var sim = Run(who);
                sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Coin, S = 20f, X = x, H = 0.55f, HalfWidth = 0.55f, HalfLength = 0.5f });
                while (sim.S < 25f) sim.Step(Dt);
                return sim.Coins;
            }
            Assert.AreEqual(1, Coins(CharacterKind.Bolt, 2f));
            Assert.AreEqual(0, Coins(CharacterKind.Bolt, 3.5f));
            Assert.AreEqual(0, Coins(CharacterKind.Luna, 2f));
        }

        [Test]
        public void YukiSurvivesOneMoreHit()
        {
            int Hits(CharacterKind who)
            {
                var sim = Run(who);
                int n = 0;
                while (!sim.Over && n < 10)
                {
                    sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, S = sim.S + 1f, X = 0f, HalfWidth = 2f, HalfLength = 0.5f, Top = 0.45f });
                    n++;
                    for (int i = 0; i < 80 && !sim.Over; i++) sim.Step(Dt);
                    sim.Course.Items.Clear();
                }
                return n;
            }
            Assert.AreEqual(Hits(CharacterKind.Luna) + 1, Hits(CharacterKind.Yuki));
        }

        [Test]
        public void CocoStaysInTheAirLonger()
        {
            float Air(CharacterKind who)
            {
                var sim = Run(who);
                sim.Jump(); sim.Step(Dt);
                float t = 0f;
                while (!sim.Grounded) { sim.Step(Dt); t += Dt; }
                return t;
            }
            Assert.Greater(Air(CharacterKind.Coco), Air(CharacterKind.Luna) + 0.03f);
        }

        // ---- Shop ----

        [Test]
        public void BuyingNeedsEnoughCoinsAndHappensOnce()
        {
            var p = new Profile { Coins = 15999, Tricks = 200 };
            Assert.IsFalse(p.Buy(CharacterKind.Luna));
            Assert.AreEqual(15999, p.Coins);
            p.Coins = 16500;
            Assert.IsTrue(p.Buy(CharacterKind.Luna));
            Assert.AreEqual(500, p.Coins);
            Assert.AreEqual(CharacterKind.Luna, p.Who);
            Assert.IsFalse(p.Buy(CharacterKind.Luna));
            Assert.AreEqual(500, p.Coins);
            Assert.IsFalse(p.Choose(CharacterKind.Max));
            Assert.IsTrue(p.Choose(CharacterKind.Kai));
        }

        [Test]
        public void CoinsAloneDoNotBuyARider()
        {
            var p = new Profile { Coins = 10000000 };
            for (int i = 1; i < Characters.Count; i++) Assert.IsFalse(p.Buy((CharacterKind)i), ((CharacterKind)i).ToString());
            Assert.AreEqual(10000000, p.Coins);
            var r = p.AddRun(Finished(s =>
            {
                s.Add(StatKind.Tricks, 200); s.Add(StatKind.Powers, 500); s.Add(StatKind.Gems, 1000);
                for (int i = 3; i < 6; i++) s.PlaceMetres[i] = 17000f;
            }));
            foreach (var who in new[] { CharacterKind.Luna, CharacterKind.Max, CharacterKind.Zuri, CharacterKind.Pip })
            {
                Assert.AreEqual(1, r.News.Count(n => n.StartsWith(Characters.Of(who).Name + " is in the shop")), who.ToString());
                Assert.IsTrue(p.Buy(who), who.ToString());
            }
            Assert.IsFalse(p.Buy(CharacterKind.Bolt));
            p.BestScore = 50000;
            Assert.IsTrue(p.Buy(CharacterKind.Bolt));
            Assert.IsFalse(p.AddRun(Finished(s => { })).News.Any(n => n.Contains("shop")), "the news comes once");
        }

        [Test]
        public void RidersFromBeforeTheNewPricesStay()
        {
            var p = JsonUtility.FromJson<Profile>("{\"Owned\":67,\"Rider\":6,\"Tricks\":20,\"SnowMetres\":3100,\"SkinsOwned\":[3,1,1],\"Skin\":[1,0,0]}");
            p.Repair();
            Assert.AreEqual(CharacterKind.Yuki, p.Who);
            Assert.IsTrue(p.Choose(CharacterKind.Luna));
            Assert.AreEqual(1, p.Skin[0]);
        }

        [Test]
        public void SpecialRidesHaveASmallBonusOnlyOnTheirOwnRide()
        {
            var p = new Profile { Coins = 300000 };
            int wings = Skins.CountOf(RideKind.Kite) - 1;
            Assert.IsTrue(p.BuySkin(RideKind.Kite, wings));
            Assert.AreEqual(0, p.Coins);
            p.Repair();
            Assert.AreEqual(wings, p.Skin[(int)RideKind.Kite]);
            var kit = p.MakeKit();
            Assert.AreEqual(0.1f, kit.On(RideKind.Kite).Coins, 0.001f);
            Assert.AreEqual(0f, kit.On(RideKind.Sled).Coins);
            Assert.AreEqual(0f, Kit.Plain.On(RideKind.Kite).Coins);

            int special = 0;
            foreach (RideKind ride in Enum.GetValues(typeof(RideKind)))
                for (int i = Skins.Colours; i < Skins.CountOf(ride); i++)
                {
                    var look = Skins.Of(ride, i);
                    special++;
                    Assert.IsNotEmpty(look.About);
                    Assert.Greater(look.Price, 0);
                    Assert.LessOrEqual(Mathf.Max(look.Coins, look.Score), 0.1f);
                }
            Assert.AreEqual(16, special);
        }

        [Test]
        public void TheRocketSledGivesOneCoinMoreForTen()
        {
            int Coins(int skin)
            {
                var kit = new Kit();
                kit.Rides[0] = Skins.Of(RideKind.Sled, skin);
                var sim = new RunSimulation();
                sim.Reset(1, 0, PlaceKind.Snow, kit);
                sim.Course.Items.Clear();
                for (int i = 0; i < 20; i++) sim.Course.Items.Add(new TrackItem { Kind = ItemKind.Coin, Coins = 1, S = 10f + i, X = 0f, H = 0.55f, HalfWidth = 0.55f, HalfLength = 0.5f });
                while (sim.S < 32f) sim.Step(Dt);
                Assert.AreEqual(sim.Coins, sim.Stats.Get(StatKind.Coins));
                return sim.Coins;
            }
            Assert.AreEqual(20, Coins(0));
            Assert.AreEqual(22, Coins(Skins.CountOf(RideKind.Sled) - 1));
        }

        [Test]
        public void SpecialThingsCannotBeBought()
        {
            var p = new Profile { Coins = 1000000 };
            Assert.IsFalse(p.Buy(CharacterKind.Yuki));
            Assert.IsFalse(p.Buy(CharacterKind.Coco));
            Assert.IsFalse(p.BuySkin(RideKind.Sled, Skins.Prize));
            Assert.AreEqual(1000000, p.Coins);
        }

        [Test]
        public void SkinsBelongToOneRide()
        {
            var p = new Profile { Coins = 6000 };
            Assert.IsTrue(p.BuySkin(RideKind.Tube, 1));
            Assert.AreEqual(1, p.Skin[(int)RideKind.Tube]);
            Assert.IsFalse(p.OwnsSkin(RideKind.Sled, 1));
            Assert.IsFalse(p.ChooseSkin(RideKind.Sled, 1));
        }

        [Test]
        public void UpgradesStopAtFive()
        {
            var p = new Profile { Coins = 1000000 };
            for (int i = 0; i < 5; i++) Assert.IsTrue(p.Upgrade(PowerKind.Rocket));
            int left = p.Coins;
            Assert.IsFalse(p.Upgrade(PowerKind.Rocket));
            Assert.AreEqual(left, p.Coins);
            Assert.AreEqual(5, p.MakeKit().Levels[(int)PowerKind.Rocket]);
        }

        // ---- Missions ----

        [Test]
        public void MissionsAddUpAndRaiseTheScore()
        {
            var p = new Profile();
            // Set 0: 100 coins, 10 jumps, 400 m in one run.
            var r = p.AddRun(Finished(s => { s.Add(StatKind.Coins, 60); s.Add(StatKind.Jumps, 10); s.Add(StatKind.Metres, 300); }));
            Assert.IsFalse(r.SetDone);
            CollectionAssert.AreEqual(new[] { 60, 10, 300 }, p.MissionProgress);
            r = p.AddRun(Finished(s => { s.Add(StatKind.Coins, 60); s.Add(StatKind.Metres, 150); }));
            CollectionAssert.AreEqual(new[] { 100, 10, 300 }, p.MissionProgress, "one-run missions do not add up");
            r = p.AddRun(Finished(s => s.Add(StatKind.Metres, 450)));
            Assert.IsTrue(r.SetDone);
            Assert.AreEqual(0, r.Set);
            Assert.AreEqual(1, p.Set);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, p.MissionProgress);
            Assert.AreEqual(1.1f, p.MakeKit().ScoreScale, 0.001f);
        }

        [Test]
        public void ScoreBonusHasALimitAndThenPaysCoins()
        {
            var p = new Profile { Set = 25 };
            Assert.AreEqual(3f, p.ScoreScale, 0.001f);
            p.AddRun(Finished(s => { foreach (StatKind k in Enum.GetValues(typeof(StatKind))) s.Add(k, 1000000); }));
            Assert.AreEqual(3f, p.ScoreScale, 0.001f);
            Assert.AreEqual(Missions.CoinsAfterLimit, p.Coins);
        }

        [Test]
        public void EverySetHasThreeDifferentMissionsThatGetHarder()
        {
            for (int set = 0; set < 60; set++)
            {
                Assert.AreEqual(3, Enumerable.Range(0, 3).Select(i => Missions.Of(set, i).Stat).Distinct().Count(), "set " + set);
                for (int i = 0; i < 3; i++)
                {
                    int next = set + Missions.KindCount;     // the same mission, later
                    Assert.GreaterOrEqual(Missions.Target(next, i), Missions.Target(set, i));
                    Assert.LessOrEqual(Missions.Target(set, i), Missions.Of(set, i).Most);
                    Assert.IsFalse(Missions.Text(set, i).Contains("{"));
                }
            }
        }

        [Test]
        public void StatsMatchTheRun()
        {
            var sim = new RunSimulation();
            sim.Reset(3, 0, PlaceKind.Canyon, Kit.Plain);
            var bot = new AutoRider { DoTricks = true };
            int jumps = 0, orbs = 0, powers = 0;
            while (!sim.Over && sim.S < 3000f)
            {
                bot.Drive(sim);
                sim.Step(Dt);
                foreach (var e in sim.Events) { if (e.Kind == RunEventKind.Jump) jumps++; if (e.Kind == RunEventKind.Orb) orbs++; if (e.Kind == RunEventKind.PowerUp) powers++; }
                sim.Events.Clear();
            }
            var s = sim.Stats;
            Assert.AreEqual(sim.Coins, s.Get(StatKind.Coins));
            Assert.AreEqual(sim.Tricks, s.Get(StatKind.Tricks));
            Assert.AreEqual(sim.NearMisses, s.Get(StatKind.NearMisses));
            Assert.AreEqual(sim.Score, s.Get(StatKind.Score));
            Assert.AreEqual(jumps, s.Get(StatKind.Jumps)); Assert.AreEqual(orbs, s.Get(StatKind.Orbs)); Assert.AreEqual(powers, s.Get(StatKind.Powers));
            Assert.AreEqual(sim.S, s.Get(StatKind.Metres), 3f);
            Assert.AreEqual(sim.S, s.PlaceMetres.Sum(), 3f);
            Assert.AreEqual(s.PlaceMetres.Count(m => m >= 20f), s.Get(StatKind.Worlds));
            Assert.Greater(s.Get(StatKind.GlideMetres), 200);
        }

        // ---- Special riders and stamps ----

        [Test]
        public void SnowMetresUnlockYukiAndTricksUnlockCoco()
        {
            var p = new Profile();
            p.AddRun(Finished(s => s.PlaceMetres[(int)PlaceKind.Snow] = 74900f));
            Assert.IsFalse(p.Owns(CharacterKind.Yuki));
            var r = p.AddRun(Finished(s => { s.PlaceMetres[(int)PlaceKind.Snow] = 200f; s.Add(StatKind.Tricks, 3000); }));
            Assert.IsTrue(p.Owns(CharacterKind.Yuki));
            Assert.IsTrue(p.Owns(CharacterKind.Coco));
            Assert.AreEqual(2, r.News.Count(n => n.StartsWith("New rider")));
            Assert.IsTrue(p.Choose(CharacterKind.Yuki));
        }

        [Test]
        public void NineStampsGiveTheRainbowRides()
        {
            var p = new Profile();
            for (int i = 0; i < Places.Count; i++)
            {
                Assert.IsFalse(p.OwnsSkin(RideKind.Kite, Skins.Prize));
                p.AddRun(Finished(s => s.PlaceMetres[i] = i == 4 ? 299f : 300f));
            }
            Assert.AreEqual(8, p.StampCount);
            var r = p.AddRun(Finished(s => s.PlaceMetres[4] = 300f));
            Assert.AreEqual(1, r.News.Count(n => n.Contains("stamps")));
            foreach (RideKind ride in Enum.GetValues(typeof(RideKind))) Assert.IsTrue(p.ChooseSkin(ride, Skins.Prize));
        }

        [Test]
        public void EveryWorldIsLongEnoughForItsStamp()
        {
            for (int i = 0; i < Places.Count; i++)
            {
                var sim = new RunSimulation();
                sim.Reset(i + 1, 0, (PlaceKind)i);
                var bot = new AutoRider();
                while (sim.Span.Place == (PlaceKind)i) { bot.Drive(sim); sim.Step(Dt); }
                Assert.Greater(sim.Stats.PlaceMetres[i], Profile.StampMetres * 1.2f, ((PlaceKind)i).ToString());
            }
        }

        // ---- Daily ----

        [Test]
        public void GiftsPauseWhenADayIsMissed()
        {
            var p = new Profile();
            Assert.AreEqual(100, p.TakeGift(500));
            Assert.AreEqual(0, p.TakeGift(500), "only one a day");
            Assert.AreEqual(150, p.TakeGift(501));
            Assert.AreEqual(200, p.TakeGift(520), "goes on after a long break");
            for (int i = 0; i < 4; i++) p.TakeGift(521 + i);
            Assert.AreEqual(Profile.Gifts.Sum(), p.Coins);
            Assert.AreEqual(100, p.TakeGift(530), "starts again after the seventh");
            Assert.IsFalse(p.GiftReady(529), "turning the clock back one day gives nothing");
            Assert.IsTrue(p.GiftReady(400), "a clock that was far wrong does not block the gifts");
        }

        [Test]
        public void DailyChallengeIsTheSameForEveryoneAndPaysOnce()
        {
            var seeds = Enumerable.Range(2000, 400).Select(Profile.DailySeed).ToArray();
            Assert.AreEqual(400, seeds.Distinct().Count());
            Assert.IsTrue(seeds.All(s => s >= 0));
            // Every world opens some days.
            var first = new HashSet<PlaceKind>();
            foreach (int s in seeds) { var c = new CourseGenerator(); c.Reset(s); first.Add(c.Spans[0].Place); }
            Assert.AreEqual(Places.Count, first.Count);

            var p = new Profile();
            var sim = new RunSimulation();
            sim.Reset(Profile.DailySeed(2500), 0, null, Kit.Plain);
            var bot = new AutoRider();
            while (sim.S < 810f) { bot.Drive(sim); sim.Step(Dt); }
            p.AddRun(sim, 2500);
            Assert.AreEqual(sim.Coins + Profile.DailyCoins, p.Coins);
            p.AddRun(sim, 2500);
            Assert.AreEqual(sim.Coins * 2 + Profile.DailyCoins, p.Coins);
            Assert.AreEqual(sim.Score, p.DailyScore);
            p.OpenDaily(2501);
            Assert.AreEqual(0, p.DailyScore);
            Assert.IsFalse(p.DailyPaid);
        }

        // ---- Saving ----

        static void InFolder(Action<string> test)
        {
            string folder = Path.Combine(Path.GetTempPath(), "slidventure-test-" + Guid.NewGuid().ToString("N"));
            try { test(folder); } finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        static Profile Rich()
        {
            var p = new Profile { Coins = 300000, BestScore = 51234, BestDistance = 567.8f, Set = 3, Stamps = 5, Tricks = 44, SnowMetres = 321.5f, DailyDay = 9, DailyPaid = true };
            p.Buy(CharacterKind.Bolt); p.BuySkin(RideKind.Kite, 2); p.Upgrade(PowerKind.Ghost); p.TakeGift(100);
            p.MissionProgress[1] = 7;
            return p;
        }

        [Test]
        public void EverythingIsStillThereAfterLoading() => InFolder(folder =>
        {
            Assert.IsNull(new SaveStore(folder).Load());
            var p = Rich();
            Assert.IsTrue(new SaveStore(folder).Save(p));
            Assert.AreEqual(JsonUtility.ToJson(p), JsonUtility.ToJson(new SaveStore(folder).Load()));
        });

        [Test]
        public void ADamagedFileFallsBackToTheOneBefore() => InFolder(folder =>
        {
            var store = new SaveStore(folder);
            var p = Rich();
            store.Save(p);
            int before = p.Coins;
            p.Coins += 50;
            store.Save(p);
            string main = Path.Combine(folder, "progress.sav");
            string whole = File.ReadAllText(main);
            foreach (var bad in new[] { "", "nonsense", whole.Substring(0, whole.Length / 2), whole.Replace("\"Coins\":", "\"Coins\":9") })
            {
                File.WriteAllText(main, bad);
                Assert.AreEqual(before, new SaveStore(folder).Load().Coins);
            }
            // Saving over a damaged file must keep the good backup until the new file is there.
            Assert.IsTrue(store.Save(p));
            Assert.AreEqual(p.Coins, store.Load().Coins);
            // Switched off between moving the old file away and moving the new one in.
            File.Delete(main);
            Assert.AreEqual(before, store.Load().Coins);
        });

        [Test]
        public void OldOrOddDataIsRepaired()
        {
            var p = JsonUtility.FromJson<Profile>("{\"Coins\":-5,\"Rider\":6,\"Levels\":[9,1],\"Skin\":[4,0,77],\"Owned\":0}");
            p.Repair();
            Assert.AreEqual(0, p.Coins);
            Assert.AreEqual(CharacterKind.Kai, p.Who);
            Assert.AreEqual(Powers.Count, p.Levels.Length);
            Assert.AreEqual(5, p.Levels[0]);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, p.Skin);
            Assert.IsTrue(p.Owns(CharacterKind.Kai));
        }

        // ---- Prices ----

        /// <summary>A casual player, from the first run on: when is each thing affordable? The numbers are printed for balancing.</summary>
        [Test]
        public void PricesFitTheTimeTheyShouldTake()
        {
            // Real beginners ride worse than the simulated rider, so runs are cut off at random between 20 and 90 seconds.
            const int players = 24, runs = 60;
            var gems = new float[players]; var powers = new float[players]; var tube = new float[players]; var best = new int[players]; var metres = new float[players];
            var coins = new float[players]; var minutes = new float[players]; var sets = new int[players]; var stamps = new int[players]; var snow = new float[players]; var tricks = new float[players];
            Parallel.For(0, players, Cores, n =>
            {
                var rng = new System.Random(n);
                var p = new Profile();
                for (int run = 0; run < runs; run++)
                {
                    var sim = new RunSimulation();
                    sim.Reset(n * 1000 + run, 0, null, p.MakeKit());
                    var rider = new RideTests.SloppyRider(n * 1000 + run);
                    float stop = 20f + 70f * (float)(rng.NextDouble() * rng.NextDouble());
                    while (!sim.Over && sim.Time < stop)
                    {
                        rider.Drive(sim);
                        if (!sim.Grounded && !sim.InTrick && sim.VerticalSpeed > 7f && rng.NextDouble() < 0.02) sim.Trick();
                        sim.Step(Dt);
                    }
                    p.AddRun(sim);
                    minutes[n] += sim.Time / 60f;
                    metres[n] += sim.S;
                }
                coins[n] = p.Coins; sets[n] = p.Set; stamps[n] = p.StampCount; snow[n] = p.SnowMetres; tricks[n] = p.Tricks; gems[n] = p.GemsTaken; powers[n] = p.PowersTaken; tube[n] = p.TubeMetres; best[n] = p.BestScore;
            });
            string report = $"after {runs} short runs ({minutes.Average():0} min): {coins.Average():0} coins, {coins.Sum() / minutes.Sum():0} a minute, {sets.Average():0.0} mission sets, {stamps.Average():0.0} stamps, {snow.Average():0} m snow, {tricks.Average():0} tricks; a minute: {metres.Sum() / minutes.Sum():0} m, {gems.Sum() / minutes.Sum():0.0} gems, {powers.Sum() / minutes.Sum():0.0} powers, {tube.Sum() / minutes.Sum():0} m tube, {snow.Sum() / minutes.Sum():0} m snow, {tricks.Sum() / minutes.Sum():0.0} tricks; best score {best.Average():0}, highest {best.Max()}";
            TestContext.WriteLine(report);
            // Half an hour of play a day, with a third of it lost to menus and starting again, plus a gift and the daily ride.
            float day = 20f * coins.Sum() / minutes.Sum() + (float)Profile.Gifts.Average() + Profile.DailyCoins;
            TestContext.WriteLine($"{day:0} coins a day: Luna after {Characters.Of(CharacterKind.Luna).Price / day:0.0} days, Bolt after {Characters.Of(CharacterKind.Bolt).Price / day:0.0}");
            // The first new rider takes about a week, not longer.
            Assert.That(Characters.Of(CharacterKind.Luna).Price / day, Is.InRange(4f, 7f), report);
        }
    }
}
