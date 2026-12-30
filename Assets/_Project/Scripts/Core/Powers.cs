namespace Slidventure.Core
{
    public enum PowerKind { Magnet, Shield, Rocket, DoubleScore, Giant, Ghost, SlowMotion, Freeze }

    public static class Powers
    {
        public const int Count = 8;

        /// <summary>Seconds each one lasts. The shield has no time limit: it waits for a crash.</summary>
        static readonly float[] Seconds = { 10f, 0f, 3.5f, 12f, 7f, 7f, 6f, 9f };

        public static float SecondsOf(PowerKind kind) => Seconds[(int)kind];
    }
}
