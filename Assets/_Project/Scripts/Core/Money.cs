using System;
using System.Collections.Generic;

namespace Slidventure.Core
{
    public enum AgeGroup { Unknown, Child, Teen, Adult }

    /// <summary>What the age of the player means for ads, privacy and purchases.</summary>
    public static class Ages
    {
        public const int OldestYear = 120;

        public static bool IsPossible(int birthYear, int thisYear) => birthYear <= thisYear && birthYear >= thisYear - OldestYear;

        /// <summary>The birthday of this year may still be to come, so the lower of the two possible ages counts.</summary>
        public static int AgeOf(int birthYear, int thisYear) => Math.Max(0, thisYear - birthYear - 1);

        public static AgeGroup GroupOf(int birthYear, int thisYear)
        {
            if (!IsPossible(birthYear, thisYear)) return AgeGroup.Unknown;
            int age = AgeOf(birthYear, thisYear);
            return age < 13 ? AgeGroup.Child : age < 18 ? AgeGroup.Teen : AgeGroup.Adult;
        }

        /// <summary>In parts of Europe people under 16 cannot agree to data use themselves.</summary>
        public static bool MayConsent(int birthYear, int thisYear) => IsPossible(birthYear, thisYear) && AgeOf(birthYear, thisYear) >= 16;

        public static bool MayBuy(AgeGroup group) => group == AgeGroup.Teen || group == AgeGroup.Adult;
        /// <summary>Children only see ads they ask for.</summary>
        public static bool MaySeeForcedAds(AgeGroup group) => group == AgeGroup.Teen || group == AgeGroup.Adult;
    }

    /// <summary>Decides when a full-screen ad may come. It never comes without all of these rules agreeing.</summary>
    public sealed class AdRules
    {
        public const int FirstRunsFree = 5;         // a new player sees none in these runs
        public const int RunsBetween = 3;
        public const float SecondsBetween = 150f;   // also after the start of the game and after a reward ad

        float _last;

        /// <param name="now">Seconds since the game was opened.</param>
        public bool MayShow(Profile me, AgeGroup group, float now) =>
            Ages.MaySeeForcedAds(group) && !me.NoAds && me.Runs > FirstRunsFree && me.RunsSinceAd >= RunsBetween && now - _last >= SecondsBetween;

        public void Shown(Profile me, float now)
        {
            me.RunsSinceAd = 0;
            me.Usage.FullAds++;
            _last = now;
        }

        /// <summary>The player chose to watch an ad, so the next forced one is far away again.</summary>
        public void Rewarded(Profile me, float now)
        {
            me.Usage.RewardAds++;
            _last = now;
        }
    }

    public sealed class Product
    {
        public string Id, Name, About;
        public bool Once;               // bought one time and kept for ever
        public int Coins;
        public bool NoAds;
        public CharacterKind? Rider;
    }

    /// <summary>Everything that costs real money. Prices are set per country in the stores, never here.</summary>
    public static class Products
    {
        public const string RemoveAds = "remove_ads", Starter = "starter_pack";

        public static readonly Product[] All =
        {
            new Product { Id = Starter, Name = "Starter pack", About = "Rider Max and 10,000 coins", Once = true, Coins = 10000, Rider = CharacterKind.Max },
            new Product { Id = RemoveAds, Name = "Remove ads", About = "No more ads between runs", Once = true, NoAds = true },
            new Product { Id = "coins_10000", Name = "10,000 coins", About = "A small bag", Coins = 10000 },
            new Product { Id = "coins_40000", Name = "40,000 coins", About = "A full backpack", Coins = 40000 },
            new Product { Id = "coins_120000", Name = "120,000 coins", About = "A whole sled", Coins = 120000 },
        };

        public static Product Of(string id) => Array.Find(All, p => p.Id == id);
    }

    /// <summary>Numbers about how the game is used. They are counted on the phone and stay there.</summary>
    [Serializable]
    public sealed class Usage
    {
        public int FirstDay = -1, LastDay = -1, Days;
        public bool NextDay;                    // came back on the day after the first one
        public int RunsToday, MostRunsInADay;
        public int RewardAds, FullAds, Purchases;
        public double AdMoney;                  // the estimate from the ad network
        public string AdCurrency = "";

        public void Open(int today)
        {
            if (today == LastDay) return;
            if (FirstDay < 0) FirstDay = today;
            else if (today == FirstDay + 1) NextDay = true;
            LastDay = today;
            Days++;
            RunsToday = 0;
        }

        public void CountRun(int today)
        {
            Open(today);
            RunsToday++;
            MostRunsInADay = Math.Max(MostRunsInADay, RunsToday);
        }

        public void Earned(double amount, string currency) { AdMoney += amount; AdCurrency = currency; }
    }
}
