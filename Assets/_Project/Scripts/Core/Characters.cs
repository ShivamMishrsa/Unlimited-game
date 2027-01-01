using UnityEngine;

namespace Slidventure.Core
{
    public enum CharacterKind { Kai, Luna, Max, Zuri, Pip, Bolt, Yuki, Coco }

    /// <summary>What one character can do, and what it takes to get it: a goal, and coins for most of them.</summary>
    public sealed class Character
    {
        public string Name, Power;
        public int Price;           // 0 = no coins needed
        public string Goal;         // {0} is the target
        public int Target;
        public bool IsSpecial => Price == 0 && Target > 0;      // joins by itself when the goal is reached
        public string GoalText => string.Format(Goal, Target.ToString("N0"));
    }

    public static class Characters
    {
        public const int Count = 8;

        // In the order of CharacterKind. Prices are a first guess from simulated runs: a player who rides
        // half an hour a day earns about 2,400 coins. Luna stays cheap on purpose: the first new rider should not be far away.
        static readonly Character[] All =
        {
            new Character { Name = "Kai", Power = "Starts with a shield" },
            new Character { Name = "Luna", Price = 25000, Goal = "Do {0} tricks", Target = 200, Power = "Tricks give 20% more points" },
            new Character { Name = "Max", Price = 130000, Goal = "Pick up {0} power-ups", Target = 500, Power = "Power-ups last 20% longer" },
            new Character { Name = "Zuri", Price = 220000, Goal = "Collect {0} gems", Target = 1000, Power = "Finds more gems and shortcuts" },
            new Character { Name = "Pip", Price = 75000, Goal = "Ride {0} m on the tube", Target = 50000, Power = "Steers better on ice and water" },
            new Character { Name = "Bolt", Price = 350000, Goal = "Score {0} in one run", Target = 50000, Power = "Always pulls in close coins" },
            new Character { Name = "Yuki", Goal = "Ride {0} m in the snow", Target = 75000, Power = "Danger starts further behind" },
            new Character { Name = "Coco", Goal = "Do {0} tricks", Target = 3000, Power = "Falls slowly after jumps" },
        };

        public static Character Of(CharacterKind kind) => All[(int)kind];
    }

    /// <summary>Everything the player brings into a run: the power of the character, upgrades and the score bonus.</summary>
    public sealed class Kit
    {
        public bool StartShield, Treasure, Grip, Reach;
        public float TrickScale = 1f, PowerScale = 1f, ScoreScale = 1f, DangerExtra, FallScale = 1f;
        /// <summary>Whose big power can be used; nobody's in the daily challenge.</summary>
        public CharacterKind? Big;
        public readonly int[] Levels = new int[Powers.Count];
        /// <summary>The chosen look of each ride; its small bonus counts only while that ride is used.</summary>
        public readonly Skin[] Rides = new Skin[3];
        static readonly Skin NoBonus = new Skin();

        public Skin On(RideKind ride) => Rides[(int)ride] ?? NoBonus;

        /// <summary>Nothing special. The daily challenge uses it, so it is the same for everyone.</summary>
        public static readonly Kit Plain = new Kit();

        public static Kit For(CharacterKind who)
        {
            var kit = new Kit { Big = who };
            switch (who)
            {
                case CharacterKind.Kai: kit.StartShield = true; break;
                case CharacterKind.Luna: kit.TrickScale = 1.2f; break;
                case CharacterKind.Max: kit.PowerScale = 1.2f; break;
                case CharacterKind.Zuri: kit.Treasure = true; break;
                case CharacterKind.Pip: kit.Grip = true; break;
                case CharacterKind.Bolt: kit.Reach = true; break;
                case CharacterKind.Yuki: kit.DangerExtra = 8f; break;
                case CharacterKind.Coco: kit.FallScale = 0.8f; break;
            }
            return kit;
        }

        /// <summary>How long a power-up lasts. The shield has no time; upgrades make it protect longer after a save.</summary>
        public float SecondsOf(PowerKind kind) => Powers.SecondsOf(kind) * (1f + Powers.UpgradeStep * Levels[(int)kind]) * PowerScale;

        public float SafeAfterRescue => Tuning.SafeAfterPower + Powers.ShieldStep * Levels[(int)PowerKind.Shield];
    }
}
