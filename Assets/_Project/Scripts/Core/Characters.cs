using UnityEngine;

namespace Slidventure.Core
{
    public enum CharacterKind { Kai, Luna, Max, Zuri, Pip, Bolt, Yuki, Coco }

    /// <summary>What one character costs and can do. Prices are a first guess from simulated runs; see Prices in Profile.</summary>
    public sealed class Character
    {
        public string Name, Power;
        public int Price;           // 0 = free, or earned with a special mission
        public string Special;      // the special mission, with {0} for its target
        public int SpecialTarget;
        public bool IsSpecial => Special != null;
    }

    public static class Characters
    {
        public const int Count = 8;

        // In the order of CharacterKind.
        static readonly Character[] All =
        {
            new Character { Name = "Kai", Power = "Starts with a shield" },
            new Character { Name = "Luna", Price = 1000, Power = "Tricks give 20% more points" },
            new Character { Name = "Max", Price = 3000, Power = "Power-ups last 20% longer" },
            new Character { Name = "Zuri", Price = 4000, Power = "Finds more gems and shortcuts" },
            new Character { Name = "Pip", Price = 2000, Power = "Steers better on ice and water" },
            new Character { Name = "Bolt", Price = 6000, Power = "Always pulls in close coins" },
            new Character { Name = "Yuki", Special = "Ride {0} m in the snow", SpecialTarget = 3000, Power = "Danger starts further behind" },
            new Character { Name = "Coco", Special = "Do {0} tricks", SpecialTarget = 100, Power = "Falls slowly after jumps" },
        };

        public static Character Of(CharacterKind kind) => All[(int)kind];
    }

    /// <summary>Everything the player brings into a run: the power of the character, upgrades and the score bonus.</summary>
    public sealed class Kit
    {
        public bool StartShield, Treasure, Grip, Reach;
        public float TrickScale = 1f, PowerScale = 1f, ScoreScale = 1f, DangerExtra, FallScale = 1f;
        public readonly int[] Levels = new int[Powers.Count];

        /// <summary>Nothing special. The daily challenge uses it, so it is the same for everyone.</summary>
        public static readonly Kit Plain = new Kit();

        public static Kit For(CharacterKind who)
        {
            var kit = new Kit();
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
