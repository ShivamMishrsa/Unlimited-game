using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>
    /// Builds the endless slope: a hard part of several rows, then a calm part, for ever.
    /// Every row keeps a clear corridor, and the next corridor is always close enough to reach in time.
    /// </summary>
    public sealed class CourseGenerator
    {
        public const float Corridor = 1.15f;          // clear space on each side of the safe line
        const float SafeLimit = 3.5f;

        public readonly List<TrackItem> Items = new List<TrackItem>(256);
        public readonly List<Row> Rows = new List<Row>(64);

        System.Random _rng;
        float _nextS, _safeX, _lastS;
        int _rowsLeft;
        RowKind _lastKind;

        public void Reset(int seed)
        {
            _rng = new System.Random(seed);
            Items.Clear();
            Rows.Clear();
            _safeX = 0f;
            _lastS = 25f;
            _nextS = 75f;
            _rowsLeft = 3;
            _lastKind = RowKind.Calm;
        }

        float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        bool Chance(float p) => _rng.NextDouble() < p;

        public void ExtendTo(float s)
        {
            while (_nextS < s)
            {
                if (_rowsLeft <= 0) AddCalm(); else AddRow();
            }
        }

        public void ForgetBefore(float s)
        {
            int n = 0;
            while (n < Rows.Count && Rows[n].S < s) n++;
            if (n > 0) Rows.RemoveRange(0, n);
        }

        void AddRow()
        {
            float s = _nextS, d = Tuning.DifficultyAt(s), v = Tuning.SpeedAt(s);
            float reaction = Mathf.Lerp(1.35f, 0.82f, d);
            var kind = PickKind(s, d);
            float half = 1.5f;

            switch (kind)
            {
                case RowKind.Blocks: MoveSafeLine(reaction); AddScatter(s, d, false); break;
                case RowKind.Bumps: MoveSafeLine(reaction); AddScatter(s, d, true); break;
                case RowKind.Moving: MoveSafeLine(reaction); AddMoving(s); half = 1.3f; break;
                case RowKind.LowBar:
                    half = 0.35f;
                    Items.Add(new TrackItem { Kind = ItemKind.LowBar, S = s, HalfWidth = 6f, HalfLength = half, Bottom = 0.95f, Top = 2.5f });
                    break;
                case RowKind.Gap:
                    half = Mathf.Clamp(v * 0.32f, 4.5f, 10f) * 0.5f;
                    AddGap(s, half);
                    break;
                case RowKind.RampGap:
                    MoveSafeLine(reaction);
                    half = v * 0.25f;
                    AddGap(s, half);
                    Items.Add(new TrackItem
                    {
                        Kind = ItemKind.Ramp, S = s - half - 0.6f - Tuning.RampLength * 0.5f, X = _safeX,
                        HalfWidth = 1.35f, HalfLength = Tuning.RampLength * 0.5f, Top = Tuning.RampHeight
                    });
                    break;
            }

            AddCoins(kind, s, half, v);
            Rows.Add(new Row { Kind = kind, S = s, SafeX = _safeX, HalfLength = half });

            _rowsLeft--;
            _lastKind = kind;
            _lastS = s + half;
            bool aerial = kind == RowKind.Gap || kind == RowKind.RampGap;
            _nextS = s + half + v * (reaction + (aerial ? 0.6f : 0f));
        }

        RowKind PickKind(float s, float d)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float r = (float)_rng.NextDouble();
                RowKind k;
                if (r < 0.36f) k = RowKind.Blocks;
                else if (r < 0.54f) k = RowKind.Bumps;
                else if (r < 0.68f) k = RowKind.LowBar;
                else if (r < 0.80f) k = RowKind.Gap;
                else if (r < 0.89f) k = RowKind.RampGap;
                else k = RowKind.Moving;

                // New obstacle types arrive one at a time, so a new player can learn each of them.
                if (k == RowKind.Gap && s < 220f) continue;
                if (k == RowKind.LowBar && s < 340f) continue;
                if (k == RowKind.RampGap && s < 450f) continue;
                if (k == RowKind.Moving && s < 600f) continue;
                if (k == _lastKind && k != RowKind.Blocks) continue;
                return k;
            }
            return RowKind.Blocks;
        }

        void MoveSafeLine(float reaction)
        {
            float reach = 4.6f * reaction;
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Clamp(_safeX + Rand(-reach, reach), -SafeLimit, SafeLimit);
                if (Mathf.Abs(x - _safeX) > 1.4f || i == 5) { _safeX = x; return; }
            }
        }

        void AddScatter(float s, float d, bool bumps)
        {
            float density = Mathf.Lerp(0.6f, 0.92f, d);
            int placed = 0;
            for (float x = -4.3f; x <= 4.4f; x += 1.72f)
            {
                bool bump = bumps ? Chance(0.8f) : Chance(0.15f);
                float hw = bump ? 0.62f : 0.72f;
                float px = x + Rand(-0.2f, 0.2f);
                if (Mathf.Abs(px - _safeX) < hw + Corridor) continue;
                if (placed > 0 && !Chance(density)) continue;
                placed++;
                Items.Add(new TrackItem
                {
                    Kind = bump ? ItemKind.Bump : ItemKind.Block,
                    S = s + Rand(-0.7f, 0.7f), X = px, HalfWidth = hw, HalfLength = bump ? 0.5f : 0.6f,
                    Top = bump ? 0.45f : 2.3f, Variant = _rng.Next(4)
                });
            }
        }

        void AddMoving(float s)
        {
            const float hw = 0.65f;
            bool left = _safeX > 0f;
            float near = left ? _safeX - Corridor - hw : _safeX + Corridor + hw;
            float far = left ? -4.6f : 4.6f;
            float half = Mathf.Abs(far - near) * 0.5f;
            Items.Add(new TrackItem
            {
                Kind = ItemKind.Moving, S = s, HalfWidth = hw, HalfLength = 1.3f, Top = 1.3f,
                SweepCentre = (near + far) * 0.5f, SweepHalf = half,
                SweepRate = 3.4f / Mathf.Max(0.6f, half), SweepPhase = Rand(0f, 6.28f)
            });
        }

        void AddGap(float s, float half) =>
            Items.Add(new TrackItem { Kind = ItemKind.Gap, S = s, HalfWidth = 20f, HalfLength = half });

        void AddCoins(RowKind kind, float s, float half, float v)
        {
            if (kind == RowKind.Gap || kind == RowKind.RampGap)
            {
                // An arc of coins that matches the jump.
                bool ramp = kind == RowKind.RampGap;
                float air = v * Tuning.JumpAirTime * 0.42f;
                float top = ramp ? 3.1f : 2.1f, low = ramp ? 1.9f : 0.9f;
                for (int i = -3; i <= 3; i++)
                {
                    float k = i / 3f;
                    AddCoin(s + k * air, _safeX, Mathf.Lerp(top, low, k * k));
                }
                return;
            }
            if (!Chance(0.75f)) return;
            // A line from the last clear path to this one.
            float from = Mathf.Max(_lastS + 5f, s - v * 0.75f), to = s + half * 0.5f;
            int n = Mathf.Clamp((int)((to - from) / 2.3f), 3, 9);
            for (int i = 0; i < n; i++) AddCoin(Mathf.Lerp(from, to, i / (n - 1f)), _safeX, 0.55f);
        }

        void AddCoin(float s, float x, float h) =>
            Items.Add(new TrackItem { Kind = ItemKind.Coin, S = s, X = x, H = h, HalfWidth = 0.55f, HalfLength = 0.5f });

        void AddCalm()
        {
            float v = Tuning.SpeedAt(_nextS), d = Tuning.DifficultyAt(_nextS);
            float length = v * 2.4f, start = _nextS;
            float phase = Rand(0f, 6.28f), swing = Rand(0.8f, 2f);
            int n = (int)(length / 2.6f);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float x = Mathf.Clamp(_safeX + swing * (Mathf.Sin(phase + k * 5f) - Mathf.Sin(phase)), -3.8f, 3.8f);
                if (i == n / 2)
                    Items.Add(new TrackItem { Kind = ItemKind.Orb, S = start + i * 2.6f, X = x, H = 0.8f, HalfWidth = 0.75f, HalfLength = 0.6f });
                else if (i % 7 != 6) AddCoin(start + i * 2.6f, x, 0.55f);
            }
            Rows.Add(new Row { Kind = RowKind.Calm, S = start + length * 0.5f, SafeX = _safeX, HalfLength = length * 0.5f });
            _lastS = start + length;
            _nextS = _lastS + v * 0.9f;
            _rowsLeft = _rng.Next(3, 6) + Mathf.RoundToInt(d * 3f);
            _lastKind = RowKind.Calm;
        }
    }
}
