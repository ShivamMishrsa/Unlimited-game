namespace Slidventure.Core
{
    public enum PowerKind { Magnet, Shield, Rocket, DoubleScore, Giant, Ghost, SlowMotion, Freeze }

    public static class Powers
    {
        public const int Count = 8;
        public const int MaxLevel = 5;
        public const float UpgradeStep = 0.1f;      // each upgrade adds this share of the time
        public const float ShieldStep = 0.4f;       // each shield upgrade adds this many safe seconds after a save

        /// <summary>Seconds each one lasts. The shield has no time limit: it waits for a crash.</summary>
        static readonly float[] Seconds = { 10f, 0f, 3.5f, 12f, 7f, 7f, 6f, 9f };
        static readonly int[] Prices = { 1500, 4000, 9000, 18000, 35000 };

        public static float SecondsOf(PowerKind kind) => Seconds[(int)kind];

        /// <summary>Price of the next upgrade; 0 when there is none left.</summary>
        public static int UpgradePrice(int level) => level < MaxLevel ? Prices[level] : 0;
    }
}
