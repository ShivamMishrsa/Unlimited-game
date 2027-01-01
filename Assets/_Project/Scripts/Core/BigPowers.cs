namespace Slidventure.Core
{
    /// <summary>The big power of each rider. Collected coins fill it up, and a double-tap uses it.</summary>
    public sealed class BigPower
    {
        public string Name, About;
        public float Seconds;
    }

    public static class BigPowers
    {
        /// <summary>Coins for one use; a gem counts as five.</summary>
        public const int Coins = 30;

        public const int SuperTrickPoints = 500;
        public const int GoldTimes = 3;
        public const float DashSpeed = 1.4f, FloatHeight = 3.6f, SuperHeight = 3.2f;
        public const float PullFrom = 38f;            // metres ahead from which Bolt pulls coins
        public const float PullSpeed = 46f;           // how fast they come

        // In the order of CharacterKind.
        static readonly BigPower[] All =
        {
            new BigPower { Name = "Hero shield", About = "Smash through everything", Seconds = 6f },
            new BigPower { Name = "Super trick", About = "Fly up for 500 points", Seconds = 1.5f },
            new BigPower { Name = "Power party", About = "Magnet, shield and double score", Seconds = 8f },
            new BigPower { Name = "Gold rush", About = "Every coin counts three times", Seconds = 8f },
            new BigPower { Name = "Ice dash", About = "A fast slide through everything", Seconds = 4.5f },
            new BigPower { Name = "Lightning", About = "Pulls in all coins far ahead", Seconds = 9f },
            new BigPower { Name = "Deep freeze", About = "Stops the danger and all that moves", Seconds = 10f },
            new BigPower { Name = "Leaf glider", About = "Float over everything", Seconds = 5.5f },
        };

        public static BigPower Of(CharacterKind who) => All[(int)who];
    }
}
