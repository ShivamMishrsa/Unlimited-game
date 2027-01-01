namespace Slidventure.Core
{
    /// <summary>One look of a sled, tube or kite. The special ones have their own shape and a very small bonus while they are ridden.</summary>
    public sealed class Skin
    {
        public string Name, About = "";
        public int Price;
        public float Score, Coins, Tricks;          // the share that is added, 0.05 = 5% more
    }

    /// <summary>
    /// What can be bought for each ride: first the colours, which are the same for all rides, then the special rides.
    /// The number of a look is saved, so new ones only ever go to the end. Prices are a first guess from simulated runs.
    /// </summary>
    public static class Skins
    {
        /// <summary>The last colour cannot be bought: it is the prize for all nine stamps.</summary>
        public const int Colours = 5, Prize = Colours - 1;

        static readonly Skin[] Colour =
        {
            new Skin { Name = "Classic" }, new Skin { Name = "Ocean", Price = 5000 }, new Skin { Name = "Candy", Price = 12000 }, new Skin { Name = "Night", Price = 25000 }, new Skin { Name = "Rainbow" },
        };

        static readonly Skin[][] Special =
        {
            new[]
            {
                new Skin { Name = "Race Sled", Price = 15000, Score = 0.05f, About = "5% more points" },
                new Skin { Name = "Snow Scooter", Price = 40000, Tricks = 0.15f, About = "Tricks give 15% more points" },
                new Skin { Name = "Dragon Sled", Price = 70000, Coins = 0.05f, About = "5% more coins" },
                new Skin { Name = "Rocket Sled", Price = 120000, Coins = 0.1f, About = "10% more coins" },
                new Skin { Name = "Banana Sled", Price = 160000, Tricks = 0.25f, About = "Tricks give 25% more points" },
                new Skin { Name = "Royal Sleigh", Price = 250000, Coins = 0.1f, Score = 0.1f, About = "10% more coins and points" },
            },
            new[]
            {
                new Skin { Name = "Duck", Price = 12000, Score = 0.05f, About = "5% more points" },
                new Skin { Name = "Donut", Price = 35000, Coins = 0.05f, About = "5% more coins" },
                new Skin { Name = "Shark", Price = 80000, Coins = 0.1f, About = "10% more coins" },
                new Skin { Name = "Turtle", Price = 120000, Score = 0.1f, About = "10% more points" },
                new Skin { Name = "Unicorn", Price = 200000, Coins = 0.1f, Score = 0.1f, About = "10% more coins and points" },
            },
            new[]
            {
                new Skin { Name = "Eagle Wings", Price = 25000, Score = 0.05f, About = "5% more points" },
                new Skin { Name = "Paper Plane", Price = 55000, Coins = 0.05f, About = "5% more coins" },
                new Skin { Name = "Dragon Wings", Price = 130000, Coins = 0.1f, Score = 0.1f, About = "10% more coins and points" },
                new Skin { Name = "Butterfly", Price = 180000, Tricks = 0.25f, Score = 0.05f, About = "25% more for tricks, 5% more points" },
                new Skin { Name = "Phoenix", Price = 300000, Coins = 0.1f, Score = 0.1f, Tricks = 0.1f, About = "10% more of everything" },
            },
        };

        public static int CountOf(RideKind ride) => Colours + Special[(int)ride].Length;
        public static Skin Of(RideKind ride, int skin) => skin < Colours ? Colour[skin] : Special[(int)ride][skin - Colours];
    }
}
