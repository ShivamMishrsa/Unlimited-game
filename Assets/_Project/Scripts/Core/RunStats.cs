using UnityEngine;

namespace Slidventure.Core
{
    public enum StatKind { Coins, Gems, Metres, CleanMetres, GlideMetres, Score, Worlds, Jumps, Tricks, NearMisses, Orbs, Powers }

    /// <summary>What happened in one run, for missions, stamps and the special characters.</summary>
    public sealed class RunStats
    {
        readonly float[] _values = new float[System.Enum.GetValues(typeof(StatKind)).Length];
        /// <summary>Metres ridden in each world.</summary>
        public readonly float[] PlaceMetres = new float[Places.Count];
        float _clean;

        public int Get(StatKind kind) => (int)_values[(int)kind];

        public void Reset()
        {
            System.Array.Clear(_values, 0, _values.Length);
            System.Array.Clear(PlaceMetres, 0, PlaceMetres.Length);
            _clean = 0f;
        }

        public void Add(StatKind kind, float amount = 1f) => _values[(int)kind] += amount;

        public void Move(PlaceKind place, bool gliding, float metres, int score)
        {
            Add(StatKind.Metres, metres);
            if (gliding) Add(StatKind.GlideMetres, metres);
            _clean += metres;
            _values[(int)StatKind.CleanMetres] = Mathf.Max(_values[(int)StatKind.CleanMetres], _clean);
            _values[(int)StatKind.Score] = score;
            // Just touching the next world does not count as a visit.
            float before = PlaceMetres[(int)place];
            PlaceMetres[(int)place] = before + metres;
            if (before < 20f && before + metres >= 20f) Add(StatKind.Worlds);
        }

        public void Hit() => _clean = 0f;
    }
}
