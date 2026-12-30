using UnityEngine;

namespace Slidventure.Core
{
    public sealed class Mission
    {
        public StatKind Stat;
        public bool OneRun;         // must happen in a single run; otherwise it adds up over many
        public string Text;         // {0} is the target
        public float Start, Most;   // target in the first set, and the highest it ever gets
        public float Growth;        // added in each later set, as a share of Start
        public int Round;           // targets are multiples of this
    }

    /// <summary>Three missions at a time. Which ones, and how hard, depends only on how many sets are done.</summary>
    public static class Missions
    {
        public const int PerSet = 3;
        public const int MaxBonusSets = 20;         // sets that raise the score multiplier
        public const float BonusPerSet = 0.1f;
        public const int CoinsAfterLimit = 500;     // for each set after that

        // Every set takes the next three, so nothing returns for four sets.
        static readonly Mission[] All =
        {
            new Mission { Stat = StatKind.Coins, Text = "Collect {0} coins", Start = 100, Growth = 0.5f, Most = 1000, Round = 50 },
            new Mission { Stat = StatKind.Jumps, Text = "Jump {0} times", Start = 10, Growth = 0.4f, Most = 80, Round = 5 },
            new Mission { Stat = StatKind.Metres, OneRun = true, Text = "Ride {0} m in one run", Start = 400, Growth = 0.25f, Most = 2500, Round = 100 },
            new Mission { Stat = StatKind.NearMisses, Text = "Get {0} near misses", Start = 8, Growth = 0.4f, Most = 60, Round = 1 },
            new Mission { Stat = StatKind.Powers, Text = "Pick up {0} power-ups", Start = 5, Growth = 0.35f, Most = 30, Round = 1 },
            new Mission { Stat = StatKind.Worlds, OneRun = true, Text = "Visit {0} worlds in one run", Start = 2, Growth = 0.12f, Most = 5, Round = 1 },
            new Mission { Stat = StatKind.Tricks, Text = "Do {0} tricks", Start = 5, Growth = 0.4f, Most = 50, Round = 1 },
            new Mission { Stat = StatKind.CleanMetres, OneRun = true, Text = "Ride {0} m without a hit", Start = 400, Growth = 0.2f, Most = 1500, Round = 50 },
            new Mission { Stat = StatKind.Coins, OneRun = true, Text = "Collect {0} coins in one run", Start = 60, Growth = 0.2f, Most = 300, Round = 10 },
            new Mission { Stat = StatKind.Score, OneRun = true, Text = "Score {0} in one run", Start = 4000, Growth = 0.4f, Most = 40000, Round = 500 },
            new Mission { Stat = StatKind.GlideMetres, Text = "Fly {0} m with the kite", Start = 800, Growth = 0.35f, Most = 6000, Round = 100 },
            new Mission { Stat = StatKind.Orbs, Text = "Take {0} boost orbs", Start = 6, Growth = 0.35f, Most = 40, Round = 1 },
            new Mission { Stat = StatKind.Gems, Text = "Collect {0} gems", Start = 6, Growth = 0.35f, Most = 40, Round = 1 },
        };

        public static int KindCount => All.Length;
        public static Mission Of(int set, int slot) => All[(set * PerSet + slot) % All.Length];

        public static int Target(int set, int slot)
        {
            var m = Of(set, slot);
            float t = Mathf.Min(m.Most, m.Start * (1f + m.Growth * set));
            return Mathf.Max(1, Mathf.RoundToInt(t / m.Round) * m.Round);
        }

        public static string Text(int set, int slot) => string.Format(Of(set, slot).Text, Target(set, slot).ToString("N0"));

        /// <summary>Progress so far together with a run that is still going on or has just ended.</summary>
        public static int Progress(int set, int slot, int saved, RunStats run)
        {
            int now = run == null ? 0 : run.Get(Of(set, slot).Stat);
            return Mathf.Min(Target(set, slot), Of(set, slot).OneRun ? Mathf.Max(saved, now) : saved + now);
        }
    }
}
