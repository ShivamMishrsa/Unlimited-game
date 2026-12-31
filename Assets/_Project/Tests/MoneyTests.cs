using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Tests
{
    public class MoneyTests
    {
        const float Dt = 1f / 60f;
        const int Year = 2027;

        // ---- Age ----

        [TestCase(2027, AgeGroup.Child)]
        [TestCase(2014, AgeGroup.Child)]    // may still be 12
        [TestCase(2013, AgeGroup.Teen)]     // surely 13
        [TestCase(2009, AgeGroup.Teen)]     // may still be 17
        [TestCase(2008, AgeGroup.Adult)]
        [TestCase(1950, AgeGroup.Adult)]
        [TestCase(0, AgeGroup.Unknown)]
        [TestCase(2028, AgeGroup.Unknown)]
        [TestCase(1880, AgeGroup.Unknown)]
        public void AgeGroups(int born, AgeGroup group) => Assert.AreEqual(group, Ages.GroupOf(born, Year));

        [Test]
        public void ChildrenAndUnknownPlayersCannotBuyAndSeeNoForcedAds()
        {
            foreach (var g in new[] { AgeGroup.Unknown, AgeGroup.Child }) { Assert.IsFalse(Ages.MayBuy(g)); Assert.IsFalse(Ages.MaySeeForcedAds(g)); }
            Assert.IsFalse(Ages.MayConsent(2011, Year));
            Assert.IsTrue(Ages.MayConsent(2010, Year));
            Assert.IsFalse(Ages.MayConsent(0, Year));
        }

        // ---- Full-screen ads ----

        static Profile Regular() => new Profile { Runs = 50, RunsSinceAd = 50 };

        [Test]
        public void AForcedAdNeedsEveryRule()
        {
            var rules = new AdRules();
            Assert.IsTrue(rules.MayShow(Regular(), AgeGroup.Adult, 1000f));
            Assert.IsTrue(rules.MayShow(Regular(), AgeGroup.Teen, 1000f));
            Assert.IsFalse(rules.MayShow(Regular(), AgeGroup.Child, 1000f));
            Assert.IsFalse(rules.MayShow(Regular(), AgeGroup.Unknown, 1000f));
            Assert.IsFalse(rules.MayShow(Regular(), AgeGroup.Adult, 20f), "right after opening the game");
            var me = Regular(); me.NoAds = true;
            Assert.IsFalse(rules.MayShow(me, AgeGroup.Adult, 1000f));
            me = Regular(); me.Runs = AdRules.FirstRunsFree;
            Assert.IsFalse(rules.MayShow(me, AgeGroup.Adult, 1000f));
        }

        [Test]
        public void ForcedAdsKeepTheirDistance()
        {
            // An hour of 40 second runs from the very first one.
            var rules = new AdRules();
            var me = new Profile();
            var sim = new RunSimulation();
            sim.Reset(1);
            float last = -999f; int lastRun = 0, shown = 0;
            for (int run = 1; run <= 90; run++)
            {
                me.AddRun(sim);
                float now = run * 40f;
                if (!rules.MayShow(me, AgeGroup.Adult, now)) continue;
                Assert.Greater(run, AdRules.FirstRunsFree);
                Assert.GreaterOrEqual(now - last, AdRules.SecondsBetween);
                if (shown > 0) Assert.GreaterOrEqual(run - lastRun, AdRules.RunsBetween);
                rules.Shown(me, now);
                last = now; lastRun = run; shown++;
            }
            Assert.Greater(shown, 10);
            Assert.AreEqual(shown, me.Usage.FullAds);
        }

        [Test]
        public void NoForcedAdSoonAfterARewardAd()
        {
            var rules = new AdRules();
            var me = Regular();
            rules.Rewarded(me, 1000f);
            Assert.IsFalse(rules.MayShow(me, AgeGroup.Adult, 1000f + AdRules.SecondsBetween - 1f));
            Assert.IsTrue(rules.MayShow(me, AgeGroup.Adult, 1000f + AdRules.SecondsBetween));
        }

        // ---- Second chance ----

        static RunSimulation Crashed(PlaceKind place, int seed, out float at)
        {
            var sim = new RunSimulation();
            sim.Reset(seed, 0, place);
            var bot = new AutoRider();
            while (sim.S < 150f + seed % 5 * 60f) { bot.Drive(sim); sim.Step(Dt); }
            sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = sim.S + 4f, X = sim.X, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
            while (!sim.Over) sim.Step(Dt);
            at = sim.S;
            return sim;
        }

        [Test]
        public void ARevivedRiderCanRideOnEverywhere()
        {
            var problems = new ConcurrentQueue<string>();
            Parallel.For(0, Places.Count * 12, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
            {
                var sim = Crashed((PlaceKind)(n % Places.Count), n, out float at);
                int score = sim.Score, coins = sim.Coins;
                if (!sim.Revive() || sim.Over || sim.Score != score || sim.Coins != coins) { problems.Enqueue($"{n}: not revived"); return; }
                var bot = new AutoRider();
                while (!sim.Over && sim.S < at + 400f) { bot.Drive(sim); sim.Step(Dt); }
                if (sim.Over) problems.Enqueue($"{(PlaceKind)(n % Places.Count)} seed {n}: {sim.End} {sim.S - at:0} m later");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void ReviveAfterAFallAndAfterTheDanger()
        {
            var problems = new ConcurrentQueue<string>();
            Parallel.For(0, 24, new ParallelOptions { MaxDegreeOfParallelism = 4 }, n =>
            {
                var sim = new RunSimulation();
                sim.Reset(n, 0, PlaceKind.Snow);
                var bot = new AutoRider { NeverJump = n % 2 == 0 };
                while (!sim.Over && sim.S < 5000f)
                {
                    if (n % 2 == 1 && sim.S > 200f) sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Bump, S = sim.S + 2f, X = sim.X, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -9f, Top = 9f });
                    bot.Drive(sim); sim.Step(Dt);
                }
                if (!sim.CanRevive) return;     // too early in the run
                var end = sim.End; float at = sim.S;
                sim.Course.Items.RemoveAll(i => i.Kind == ItemKind.Bump);
                sim.Revive();
                bot = new AutoRider();
                while (!sim.Over && sim.S < at + 200f) { bot.Drive(sim); sim.Step(Dt); }
                if (sim.Over) problems.Enqueue($"seed {n} {end}: {sim.End} {sim.S - at:0} m later");
            });
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void OnlyOneSecondChance()
        {
            var sim = Crashed(PlaceKind.Snow, 3, out _);
            Assert.IsTrue(sim.CanRevive);
            Assert.IsTrue(sim.Revive());
            Assert.IsFalse(sim.CanRevive);
            for (int i = 0; i < 240; i++) sim.Step(Dt);
            sim.Course.Items.Insert(0, new TrackItem { Kind = ItemKind.Block, S = sim.S + 4f, X = sim.X, HalfWidth = 9f, HalfLength = 0.5f, Bottom = -99f, Top = 99f });
            while (!sim.Over) sim.Step(Dt);
            Assert.IsFalse(sim.Revive());
            sim.Reset(4);
            Assert.IsFalse(sim.CanRevive);
        }

        // ---- Rewards ----

        [Test]
        public void ExtraGiftComesOnceADayAfterTheNormalOne()
        {
            var me = new Profile();
            Assert.AreEqual(0, me.TakeExtra(100), "the normal gift comes first");
            me.TakeGift(100);
            int before = me.Coins;
            Assert.AreEqual(Profile.ExtraGift, me.TakeExtra(100));
            Assert.AreEqual(0, me.TakeExtra(100));
            Assert.AreEqual(before + Profile.ExtraGift, me.Coins);
            Assert.AreEqual(0, me.TakeExtra(101));
            me.TakeGift(101);
            Assert.AreEqual(Profile.ExtraGift, me.TakeExtra(101));
        }

        [Test]
        public void AFreePowerIsUsedOnce()
        {
            var me = new Profile();
            Assert.IsNull(me.UsePower());
            foreach (int dice in new[] { 0, 1, 2, 3, -5, int.MinValue, int.MaxValue })
            {
                var kind = me.WinPower(dice);
                Assert.AreNotEqual(PowerKind.Shield, kind);
                Assert.AreEqual(kind, me.UsePower());
                Assert.IsNull(me.UsePower());
            }
        }

        // ---- Purchases ----

        [Test]
        public void EveryProductGivesWhatItSays()
        {
            Assert.AreEqual(Products.All.Length, Products.All.Select(p => p.Id).Distinct().Count());
            foreach (var p in Products.All)
            {
                var me = new Profile();
                Assert.IsTrue(me.Grant(p.Id, "r1"));
                Assert.AreEqual(p.Coins, me.Coins, p.Id);
                Assert.AreEqual(p.NoAds, me.NoAds, p.Id);
                Assert.AreEqual(p.Once, me.HasProduct(p), p.Id);
                if (p.Rider.HasValue) Assert.IsTrue(me.Owns(p.Rider.Value));
            }
            Assert.IsFalse(new Profile().Grant("something_else", "r1"));
        }

        [Test]
        public void OneReceiptCountsOnceAndCoinsCanBeBoughtAgain()
        {
            var me = new Profile();
            me.Grant("coins_10000", "a"); me.Grant("coins_10000", "a");
            Assert.AreEqual(10000, me.Coins);
            me.Grant("coins_10000", "b");
            Assert.AreEqual(20000, me.Coins);
            me.Grant(Products.Starter, "c"); me.Grant(Products.Starter, "d");
            Assert.AreEqual(30000, me.Coins, "restoring gives no second pack");
        }

        [Test]
        public void MoneyThingsSurviveSaving()
        {
            string folder = Path.Combine(Path.GetTempPath(), "slid-" + Guid.NewGuid());
            try
            {
                var me = new Profile { BirthYear = 2001 };
                me.Grant(Products.RemoveAds, "a"); me.Grant("coins_10000", "b");
                me.WinPower(1); me.Usage.CountRun(5); me.Usage.Earned(0.25, "USD");
                new SaveStore(folder).Save(me);
                var back = new SaveStore(folder).Load();
                Assert.AreEqual(JsonUtility.ToJson(me), JsonUtility.ToJson(back));
                back.Grant("coins_10000", "b");
                Assert.AreEqual(10000, back.Coins);
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        [Test]
        public void AFileFromBeforeTheShopIsStillGood()
        {
            var old = JsonUtility.FromJson<Profile>("{\"BestScore\":10,\"Coins\":70,\"Runs\":3,\"Owned\":3,\"Rider\":1}");
            old.Repair();
            Assert.AreEqual(0, old.BirthYear);
            Assert.AreEqual(-1, old.NextPower);
            Assert.IsNull(old.UsePower());
            Assert.IsFalse(old.NoAds);
            Assert.IsTrue(old.Grant("coins_10000", "x"));
            Assert.AreEqual(10070, old.Coins);
        }

        // ---- Counting ----

        [Test]
        public void UsageCountsDaysAndRuns()
        {
            var u = new Usage();
            u.Open(10); u.CountRun(10); u.CountRun(10);
            Assert.IsFalse(u.NextDay);
            u.CountRun(11);
            Assert.IsTrue(u.NextDay);
            Assert.AreEqual(2, u.Days);
            Assert.AreEqual(1, u.RunsToday);
            Assert.AreEqual(2, u.MostRunsInADay);
            var late = new Usage();
            late.Open(10); late.Open(14);
            Assert.IsFalse(late.NextDay);
        }
    }
}
