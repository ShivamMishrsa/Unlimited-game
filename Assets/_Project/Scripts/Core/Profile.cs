using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>What one finished run changed.</summary>
    public sealed class RunReport
    {
        public int Set;                                             // the set the missions below belong to
        public readonly int[] Progress = new int[Missions.PerSet];
        public bool SetDone;
        public readonly List<string> News = new List<string>();
    }

    /// <summary>Everything the player has earned. It is saved as one file; the rules for changing it are all here.</summary>
    [Serializable]
    public sealed class Profile
    {
        public const float StampMetres = 300f;
        public const float DailyGoal = 800f;
        public const int DailyCoins = 250;
        public static readonly int[] Gifts = { 100, 150, 200, 250, 300, 400, 1000 };

        public int BestScore, Coins, Runs;
        public float BestDistance;
        public int Rider, Owned = 1;                    // Owned has one bit for each character
        public int[] SkinsOwned = { 1, 1, 1 };          // the same for the skins of each ride
        public int[] Skin = new int[3];
        public int[] Levels = new int[Powers.Count];
        public int Set;                                 // mission sets finished
        public int[] MissionProgress = new int[Missions.PerSet];
        public float SnowMetres, TubeMetres;            // counted over all runs, for the goals of the riders
        public int Tricks, PowersTaken, GemsTaken;
        public int Stamps;                              // one bit for each world
        public int GiftsTaken, GiftDay = -1;            // the day of the last gift
        public int DailyDay = -1, DailyScore;
        public float DailyDistance;
        public bool DailyPaid;

        public int BirthYear;                           // 0 = not asked yet
        public bool NoAds, HasStarter;
        public int RunsSinceAd;
        public int ExtraDay = -1;                       // the day of the last extra gift
        public int NextPower = -1;                      // a free power-up that waits for the next normal run
        public int[] Boosters = { Core.Boosters.FreeRockets, 0, 0 };    // an older save has none of this line, so its player gets the free ones too
        public List<string> Receipts = new List<string>();
        public Usage Usage = new Usage();

        // ---- Characters, skins and upgrades ----

        public CharacterKind Who => (CharacterKind)Rider;
        public bool Owns(CharacterKind who) => (Owned & 1 << (int)who) != 0;
        public bool OwnsSkin(RideKind ride, int skin) => (SkinsOwned[(int)ride] & 1 << skin) != 0;

        public int GoalProgress(CharacterKind who)
        {
            float n = 0f;
            switch (who)
            {
                case CharacterKind.Luna: case CharacterKind.Coco: n = Tricks; break;
                case CharacterKind.Max: n = PowersTaken; break;
                case CharacterKind.Zuri: n = GemsTaken; break;
                case CharacterKind.Pip: n = TubeMetres; break;
                case CharacterKind.Bolt: n = BestScore; break;
                case CharacterKind.Yuki: n = SnowMetres; break;
            }
            return Mathf.Min((int)n, Characters.Of(who).Target);
        }

        public bool GoalDone(CharacterKind who) => GoalProgress(who) >= Characters.Of(who).Target;

        bool Pay(int price)
        {
            if (price <= 0 || Coins < price) return false;
            Coins -= price;
            return true;
        }

        public bool Choose(CharacterKind who)
        {
            if (!Owns(who)) return false;
            Rider = (int)who;
            return true;
        }

        public bool Buy(CharacterKind who)
        {
            if (Owns(who) || !GoalDone(who) || !Pay(Characters.Of(who).Price)) return false;
            Owned |= 1 << (int)who;
            return Choose(who);
        }

        public bool ChooseSkin(RideKind ride, int skin)
        {
            if (!OwnsSkin(ride, skin)) return false;
            Skin[(int)ride] = skin;
            return true;
        }

        public bool BuySkin(RideKind ride, int skin)
        {
            if (OwnsSkin(ride, skin) || !Pay(Skins.Of(ride, skin).Price)) return false;
            SkinsOwned[(int)ride] |= 1 << skin;
            return ChooseSkin(ride, skin);
        }

        public bool Upgrade(PowerKind kind)
        {
            if (!Pay(Powers.UpgradePrice(Levels[(int)kind]))) return false;
            Levels[(int)kind]++;
            return true;
        }

        public float ScoreScale => 1f + Missions.BonusPerSet * Mathf.Min(Set, Missions.MaxBonusSets);

        public Kit MakeKit()
        {
            var kit = Kit.For(Who);
            kit.ScoreScale = ScoreScale;
            Array.Copy(Levels, kit.Levels, kit.Levels.Length);
            for (int i = 0; i < 3; i++) kit.Rides[i] = Skins.Of((RideKind)i, Skin[i]);
            return kit;
        }

        // ---- Daily gift. Days are whole numbers, so a missed day simply changes nothing. ----

        public static int DayOf(DateTime time) => (int)(time.Date - new DateTime(2020, 1, 1)).TotalDays;

        /// <summary>One gift a day. A clock that was wrong, far in the future, must not block the gifts for ever.</summary>
        public bool GiftReady(int today) => today > GiftDay || GiftDay > today + 1;
        public int NextGift => GiftsTaken % Gifts.Length;

        public int TakeGift(int today)
        {
            if (!GiftReady(today)) return 0;
            int coins = Gifts[NextGift];
            GiftDay = today;
            GiftsTaken++;
            Coins += coins;
            return coins;
        }

        // ---- Rewards for an ad that the player chose to watch ----

        public const int ExtraGift = 150;

        /// <summary>One extra gift a day, after the normal one.</summary>
        public bool ExtraReady(int today) => !GiftReady(today) && (today > ExtraDay || ExtraDay > today + 1);

        public int TakeExtra(int today)
        {
            if (!ExtraReady(today)) return 0;
            ExtraDay = today;
            Coins += ExtraGift;
            return ExtraGift;
        }

        /// <summary>A shield is not in here: Kai already has one.</summary>
        static readonly PowerKind[] FreePowers = { PowerKind.Magnet, PowerKind.Rocket, PowerKind.DoubleScore, PowerKind.Giant };

        public PowerKind WinPower(int dice)
        {
            var kind = FreePowers[(int)((uint)dice % FreePowers.Length)];
            NextPower = (int)kind;
            return kind;
        }

        public PowerKind? UsePower()
        {
            if (NextPower < 0) return null;
            var kind = (PowerKind)NextPower;
            NextPower = -1;
            return kind;
        }

        // ---- Boosters for the start of a ride ----

        [NonSerialized] int _ready;                     // chosen for the next ride
        public int BoostersOf(BoosterKind kind) => Boosters[(int)kind];
        public bool BoosterReady(BoosterKind kind) => (_ready & 1 << (int)kind) != 0 && BoostersOf(kind) > 0;

        public bool BuyBooster(BoosterKind kind)
        {
            if (!Pay(Core.Boosters.PriceOf(kind))) return false;
            Boosters[(int)kind]++;
            return true;
        }

        /// <summary>Chooses one for the next ride, or puts it back. False if there is none.</summary>
        public bool ChooseBooster(BoosterKind kind, bool on)
        {
            if (on && BoostersOf(kind) <= 0) return false;
            if (on) _ready |= 1 << (int)kind; else _ready &= ~(1 << (int)kind);
            return true;
        }

        /// <summary>The chosen boosters are used up. The next ride starts without, until some are chosen again.</summary>
        public List<BoosterKind> UseBoosters()
        {
            var used = new List<BoosterKind>();
            for (int i = 0; i < Core.Boosters.Count; i++)
            {
                if (!BoosterReady((BoosterKind)i)) continue;
                Boosters[i]--;
                used.Add((BoosterKind)i);
            }
            _ready = 0;
            return used;
        }

        // ---- Real purchases ----

        const int ReceiptsKept = 100;

        /// <summary>
        /// Gives what was bought. A store may report one purchase again, for example when the phone switched off
        /// in the middle, so each receipt counts only once. False means there is no such product.
        /// </summary>
        public bool Grant(string productId, string receipt)
        {
            var p = Products.Of(productId);
            if (p == null) return false;
            if (!string.IsNullOrEmpty(receipt))
            {
                if (Receipts.Contains(receipt)) return true;
                Receipts.Add(receipt);
                if (Receipts.Count > ReceiptsKept) Receipts.RemoveAt(0);
            }
            if (p.Once && HasProduct(p)) return true;
            NoAds |= p.NoAds;
            if (p.Id == Products.Starter) HasStarter = true;
            Coins += p.Coins;
            if (p.Rider.HasValue) { Owned |= 1 << (int)p.Rider.Value; Choose(p.Rider.Value); }
            Usage.Purchases++;
            return true;
        }

        public bool HasProduct(Product p) => p.Id == Products.RemoveAds ? NoAds : p.Id == Products.Starter && HasStarter;

        // ---- Daily challenge ----

        /// <summary>The same number for everyone in the world on one day.</summary>
        public static int DailySeed(int day)
        {
            uint h = (uint)day * 2654435761u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return (int)(h & 0x7FFFFFFF);
        }

        public void OpenDaily(int day)
        {
            if (DailyDay == day) return;
            DailyDay = day;
            DailyScore = 0;
            DailyDistance = 0f;
            DailyPaid = false;
        }

        // ---- A finished run ----

        public bool HasStamp(PlaceKind place) => (Stamps & 1 << (int)place) != 0;
        public const int AllStamps = (1 << Places.Count) - 1;
        public int StampCount { get { int n = 0; for (int i = 0; i < Places.Count; i++) if (HasStamp((PlaceKind)i)) n++; return n; } }

        /// <param name="dailyDay">The day of the daily challenge, or -1 for a normal run.</param>
        public RunReport AddRun(RunSimulation sim, int dailyDay = -1)
        {
            var stats = sim.Stats;
            var report = new RunReport { Set = Set };
            int doneBefore = 0;
            for (int i = 0; i < Characters.Count; i++) if (GoalDone((CharacterKind)i)) doneBefore |= 1 << i;
            Runs++;
            RunsSinceAd++;
            Coins += sim.Coins;
            BestScore = Mathf.Max(BestScore, sim.Score);
            BestDistance = Mathf.Max(BestDistance, sim.S);

            if (dailyDay >= 0)
            {
                OpenDaily(dailyDay);
                DailyScore = Mathf.Max(DailyScore, sim.Score);
                DailyDistance = Mathf.Max(DailyDistance, sim.S);
                if (!DailyPaid && DailyDistance >= DailyGoal)
                {
                    DailyPaid = true;
                    Coins += DailyCoins;
                    report.News.Add($"Daily challenge: +{DailyCoins} coins!");
                }
            }

            report.SetDone = true;
            for (int i = 0; i < Missions.PerSet; i++)
            {
                MissionProgress[i] = report.Progress[i] = Missions.Progress(Set, i, MissionProgress[i], stats);
                report.SetDone &= MissionProgress[i] >= Missions.Target(Set, i);
            }
            if (report.SetDone)
            {
                Set++;
                Array.Clear(MissionProgress, 0, MissionProgress.Length);
                Boosters[(int)BoosterKind.Rocket]++;
                if (Set <= Missions.MaxBonusSets) report.News.Add($"Missions done! Score x{ScoreScale:0.0}");
                else { Coins += Missions.CoinsAfterLimit; report.News.Add($"Missions done! +{Missions.CoinsAfterLimit} coins"); }
                report.News.Add("+1 rocket launcher!");
            }

            SnowMetres += stats.PlaceMetres[(int)PlaceKind.Snow];
            Tricks += stats.Get(StatKind.Tricks);
            PowersTaken += stats.Get(StatKind.Powers);
            GemsTaken += stats.Get(StatKind.Gems);
            for (int i = 0; i < Places.Count; i++) if (Places.RideOf((PlaceKind)i) == RideKind.Tube) TubeMetres += stats.PlaceMetres[i];
            for (int i = 0; i < Characters.Count; i++)
            {
                var who = (CharacterKind)i;
                var c = Characters.Of(who);
                if (Owns(who) || !GoalDone(who)) continue;
                if (c.IsSpecial) { Owned |= 1 << i; report.News.Add($"New rider: {c.Name}!"); }
                else if ((doneBefore & 1 << i) == 0) report.News.Add($"{c.Name} is in the shop now!");
            }

            bool all = Stamps == AllStamps;
            for (int i = 0; i < Places.Count; i++) if (stats.PlaceMetres[i] >= StampMetres) Stamps |= 1 << i;
            if (!all && Stamps == AllStamps)
            {
                for (int i = 0; i < 3; i++) SkinsOwned[i] |= 1 << Skins.Prize;
                report.News.Add("All stamps! Rainbow rides!");
            }
            return report;
        }

        /// <summary>Makes any loaded data safe to use, for example from an older version of the game.</summary>
        public void Repair()
        {
            SkinsOwned = Fit(SkinsOwned, 3); Skin = Fit(Skin, 3);
            Levels = Fit(Levels, Powers.Count); MissionProgress = Fit(MissionProgress, Missions.PerSet);
            if (Boosters == null || Boosters.Length == 0) Boosters = new[] { Core.Boosters.FreeRockets, 0, 0 };
            Boosters = Fit(Boosters, Core.Boosters.Count);
            for (int i = 0; i < Boosters.Length; i++) Boosters[i] = Mathf.Max(0, Boosters[i]);
            Owned |= 1;
            for (int i = 0; i < 3; i++)
            {
                SkinsOwned[i] |= 1;
                if (Stamps == AllStamps) SkinsOwned[i] |= 1 << Skins.Prize;
                if (Skin[i] < 0 || Skin[i] >= Skins.CountOf((RideKind)i) || !OwnsSkin((RideKind)i, Skin[i])) Skin[i] = 0;
            }
            for (int i = 0; i < Levels.Length; i++) Levels[i] = Mathf.Clamp(Levels[i], 0, Powers.MaxLevel);
            if (Rider < 0 || Rider >= Characters.Count || !Owns(Who)) Rider = 0;
            Receipts = Receipts ?? new List<string>(); Usage = Usage ?? new Usage();
            if (NextPower >= Powers.Count) NextPower = -1;
            Coins = Mathf.Max(0, Coins); Set = Mathf.Max(0, Set); GiftsTaken = Mathf.Max(0, GiftsTaken);
        }

        static int[] Fit(int[] a, int n)
        {
            a = a ?? new int[n];
            if (a.Length != n) Array.Resize(ref a, n);
            return a;
        }
    }
}
