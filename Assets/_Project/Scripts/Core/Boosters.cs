namespace Slidventure.Core
{
    public enum BoosterKind { Rocket, Magnet, Score }

    /// <summary>Things that are bought with coins, chosen before a ride, and used up at its start.</summary>
    public static class Boosters
    {
        public const int Count = 3;
        /// <summary>Every player begins with this many rocket launchers.</summary>
        public const int FreeRockets = 2;

        public const float LaunchMetres = 300f;       // how far the rocket launcher carries
        public const float LaunchFast = 2.3f;         // times the normal speed
        public const float MagnetSeconds = 30f, ScoreSeconds = 45f;
        public const float SkyCoinsFrom = 28f, SkyCoinsTo = 222f, SkyCoinsEvery = 5.5f;

        static readonly int[] Prices = { 500, 300, 400 };
        public static readonly string[] Names = { "Rocket", "Magnet", "x2 score" };

        public static int PriceOf(BoosterKind kind) => Prices[(int)kind];

        /// <summary>The power-up that each one starts with.</summary>
        public static PowerKind PowerOf(BoosterKind kind) => kind == BoosterKind.Rocket ? PowerKind.Rocket : kind == BoosterKind.Magnet ? PowerKind.Magnet : PowerKind.DoubleScore;
    }

    /// <summary>Gates on the way, close together at first, so there is always something to reach.</summary>
    public static class Milestones
    {
        static readonly float[] First = { 100f, 250f, 500f, 750f, 1000f };

        public static float After(float s)
        {
            foreach (float m in First) if (m > s) return m;
            return (UnityEngine.Mathf.Floor(s / 500f) + 1f) * 500f;
        }

        public static int PointsAt(float s) => s < 200f ? 50 : s < 900f ? 100 : 200;
    }
}
