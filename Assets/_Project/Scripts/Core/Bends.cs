using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>
    /// The sharp bends of a slope. They depend only on the seed, so the drawn track, the rules and the
    /// obstacles behind each bend always agree without knowing each other.
    /// </summary>
    public static class Bends
    {
        public const float First = 320f, Every = 270f, Spread = 130f, Length = 56f;
        const float Ease = 12f, Full = Length - Ease;      // the turn starts and ends within Ease metres

        /// <summary>A number from 0 to 1 that is always the same for the same bend.</summary>
        static float Pick(int seed, int i, int what)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u + (uint)i * 668265263u + (uint)what * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        public static float StartOf(int seed, int i) => First + Every * i + Spread * Pick(seed, i, 0);

        /// <summary>The last bend that has started before s; -1 if there is none.</summary>
        public static int IndexAt(int seed, float s)
        {
            int i = Mathf.FloorToInt((s - First) / Every);
            if (i < 0) return -1;
            return StartOf(seed, i) <= s ? i : i - 1;
        }

        /// <summary>Degrees to the side after bend i. They take turns, so the slope never runs in a circle.</summary>
        static float Level(int seed, int i) => i < 0 ? 0f : ((i & 1) == 0 == Pick(seed, 0, 1) < 0.5f ? 1f : -1f) * (15f + 6f * Pick(seed, i, 2));

        /// <summary>1 = bend i goes to the right, -1 = to the left.</summary>
        public static float SideOf(int seed, int i) => Mathf.Sign(Level(seed, i) - Level(seed, i - 1));

        public static float Yaw(int seed, float s)
        {
            int i = IndexAt(seed, s);
            if (i < 0) return 0f;
            float t = s - StartOf(seed, i), to = Level(seed, i);
            if (t >= Length) return to;
            float done = t < Ease ? t * t / (2f * Ease) : t < Full ? t - Ease * 0.5f : Full - (Length - t) * (Length - t) / (2f * Ease);
            return Mathf.Lerp(Level(seed, i - 1), to, done / Full);
        }

        /// <summary>0 on a normal part, up to 1 in the middle of a sharp bend to the right, -1 to the left.</summary>
        public static float Amount(int seed, float s)
        {
            int i = IndexAt(seed, s);
            if (i < 0) return 0f;
            float t = s - StartOf(seed, i);
            return t >= Length ? 0f : Mathf.Clamp01(Mathf.Min(t, Length - t) / Ease) * SideOf(seed, i);
        }

        /// <summary>Degrees in each metre.</summary>
        public static float Turning(int seed, float s)
        {
            int i = IndexAt(seed, s);
            return i < 0 ? 0f : Mathf.Abs(Amount(seed, s)) * (Level(seed, i) - Level(seed, i - 1)) / Full;
        }

        /// <summary>The stretch where something waits behind the bend.</summary>
        public static bool IsBehind(int seed, float s)
        {
            int i = IndexAt(seed, s);
            return i >= 0 && s > StartOf(seed, i) + Length * 0.7f && s < StartOf(seed, i) + Length + 45f;
        }
    }
}
