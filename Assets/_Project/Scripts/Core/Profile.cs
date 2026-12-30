using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>Colours for the sled, tube and kite. The last one cannot be bought: it is the prize for all nine stamps.</summary>
    public static class Skins
    {
        public const int Count = 5, Prize = Count - 1;
        public static readonly string[] Names = { "Classic", "Ocean", "Candy", "Night", "Rainbow" };
        static readonly int[] Prices = { 0, 500, 1000, 2000, 0 };
        public static int PriceOf(int skin) => Prices[skin];
    }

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
        public float SnowMetres;
        public int Tricks;
        public int Stamps;                              // one bit for each world
        public int GiftsTaken, GiftDay = -1;            // the day of the last gift
        public int DailyDay = -1, DailyScore;
        public float DailyDistance;
        public bool DailyPaid;

        // ---- Characters, skins and upgrades ----

        public CharacterKind Who => (CharacterKind)Rider;
        public bool Owns(CharacterKind who) => (Owned & 1 << (int)who) != 0;
        public bool OwnsSkin(RideKind ride, int skin) => (SkinsOwned[(int)ride] & 1 << skin) != 0;

        public int SpecialProgress(CharacterKind who, RunStats run = null)
        {
            float n = who == CharacterKind.Yuki ? SnowMetres + (run?.PlaceMetres[(int)PlaceKind.Snow] ?? 0f) : Tricks + (run?.Get(StatKind.Tricks) ?? 0);
            return Mathf.Min((int)n, Characters.Of(who).SpecialTarget);
        }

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
            if (Owns(who) || Characters.Of(who).IsSpecial || !Pay(Characters.Of(who).Price)) return false;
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
            if (OwnsSkin(ride, skin) || !Pay(Skins.PriceOf(skin))) return false;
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
            Runs++;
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
                if (Set <= Missions.MaxBonusSets) report.News.Add($"Missions done! Score x{ScoreScale:0.0}");
                else { Coins += Missions.CoinsAfterLimit; report.News.Add($"Missions done! +{Missions.CoinsAfterLimit} coins"); }
            }

            SnowMetres += stats.PlaceMetres[(int)PlaceKind.Snow];
            Tricks += stats.Get(StatKind.Tricks);
            foreach (var who in new[] { CharacterKind.Yuki, CharacterKind.Coco })
            {
                if (Owns(who) || SpecialProgress(who) < Characters.Of(who).SpecialTarget) continue;
                Owned |= 1 << (int)who;
                report.News.Add($"New rider: {Characters.Of(who).Name}!");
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
            Owned |= 1;
            for (int i = 0; i < 3; i++)
            {
                SkinsOwned[i] |= 1;
                if (Stamps == AllStamps) SkinsOwned[i] |= 1 << Skins.Prize;
                if (Skin[i] < 0 || Skin[i] >= Skins.Count || !OwnsSkin((RideKind)i, Skin[i])) Skin[i] = 0;
            }
            for (int i = 0; i < Levels.Length; i++) Levels[i] = Mathf.Clamp(Levels[i], 0, Powers.MaxLevel);
            if (Rider < 0 || Rider >= Characters.Count || !Owns(Who)) Rider = 0;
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
