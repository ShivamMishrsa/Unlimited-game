using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>
    /// Builds the endless slope. Places follow each other in random order, joined by safe links. Inside a place,
    /// a hard part of several rows is followed by a calm part.
    /// Every row keeps a clear corridor, and the next corridor is always close enough to reach in time.
    /// </summary>
    public sealed class CourseGenerator
    {
        public const float Corridor = 1.3f;           // clear space on each side of the safe line
        const float SafeLimit = 3.5f;
        public const float RailHalf = 1.5f;
        const float BumpHalf = 0.5f, PostHalf = 0.55f;

        public readonly List<TrackItem> Items = new List<TrackItem>(256);
        public readonly List<Row> Rows = new List<Row>(64);

        /// <summary>Stretches in order; the first one always covers the rider or is just behind.</summary>
        public readonly List<Span> Spans = new List<Span>(8);

        /// <summary>Frozen lakes: x is where one starts, y where it ends.</summary>
        public readonly List<Vector2> Lakes = new List<Vector2>(4);

        public bool IsIce(float s)
        {
            for (int i = 0; i < Lakes.Count; i++) if (s > Lakes[i].x && s < Lakes[i].y) return true;
            return false;
        }

        /// <summary>Wind tunnels between the sky islands, stored like the lakes.</summary>
        public readonly List<Vector2> Winds = new List<Vector2>(4);

        public bool IsWind(float s)
        {
            for (int i = 0; i < Winds.Count; i++) if (s > Winds[i].x && s < Winds[i].y) return true;
            return false;
        }

        /// <summary>0 on flat ground, 1 where the walls of the ice cave can be ridden.</summary>
        public float BankAmount(float s)
        {
            var span = SpanAt(s);
            if (span.Place != PlaceKind.IceCave || span.Ride != RideKind.Tube) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min((s - Mathf.Max(0f, span.Start) - 25f) / 20f, (span.End - 30f - s) / 20f));
        }

        /// <summary>Height of the curved cave wall. The drawn slope uses the same corners, so both always match.</summary>
        public static float Bank(float x, float amount)
        {
            float ax = Mathf.Abs(x);
            if (amount <= 0f || ax <= Tuning.BankFrom) return 0f;
            float h = ax < Tuning.BankMid ? (ax - Tuning.BankFrom) / (Tuning.BankMid - Tuning.BankFrom) * Tuning.BankMidHeight : Tuning.BankMidHeight + (ax - Tuning.BankMid) * Tuning.BankSlope;
            return h * amount;
        }

        struct Plan { public RideKind Ride; public PlaceKind Place; public float Seconds; public bool NewPlace; }

        readonly Queue<Plan> _plans = new Queue<Plan>();
        System.Random _rng;
        Span _span;
        readonly List<PlaceKind> _recent = new List<PlaceKind>(4);
        float _nextS, _safeX, _lastS, _nextPowerS;
        int _lastPower;
        int _rowsLeft, _rowsInSpan;
        RowKind _lastKind;

        bool _treasure;
        int _seed;
        float _wakeS, _wakeLength;      // for the sudden row that is being made

        /// <param name="first">Forces the first place. Players always get a random one.</param>
        /// <param name="treasure">More shortcuts, and gems at the edges of calm parts.</param>
        public void Reset(int seed, PlaceKind? first = null, bool treasure = false)
        {
            _treasure = treasure;
            _seed = seed;
            _wakeS = _wakeLength = 0f;
            _rng = new System.Random(seed);
            Items.Clear();
            Rows.Clear();
            Spans.Clear();
            Lakes.Clear();
            Winds.Clear();
            _recent.Clear();
            _lastPower = -1;
            _nextPowerS = Tuning.PowerFirst;
            _plans.Clear();
            var place = first ?? (PlaceKind)_rng.Next(Places.Count);
            // A run always starts on the ground, so a kite world begins with a short run-up.
            if (Places.IsAir(place)) _plans.Enqueue(new Plan { Ride = RideKind.Sled, Place = place, Seconds = 5f, NewPlace = true });
            _span = null;
            PlanPlace(place);
            OpenSpan(-200f, 200f);
            if (!Places.IsAir(place)) AddOpening();
            _safeX = 0f;
            _lastS = 25f;
            _nextS = 75f;
            _rowsLeft = 3;
        }

        /// <summary>Something to do from the first second: a few coins that lead over a ramp.</summary>
        void AddOpening()
        {
            const float ramp = 40f;
            Rows.Add(new Row { Kind = RowKind.Calm, S = ramp, SafeX = 0f, HalfLength = 12f });
            for (int i = 0; i < 4; i++) AddCoin(20f + i * 4.5f, 0f, 0.55f);
            Add(new TrackItem { Kind = ItemKind.Ramp, S = ramp, X = 0f, HalfWidth = 1.35f, HalfLength = Tuning.RampLength * 0.5f, Top = Tuning.RampHeight });
            for (int i = 1; i <= 6; i++)
            {
                float t = i * 0.12f;
                AddCoin(ramp + Tuning.RampLength * 0.5f + Tuning.SpeedAt(ramp) * t, 0f, Tuning.RampHeight + Tuning.RampLaunch * t - 0.5f * Tuning.Gravity * t * t + 0.7f);
            }
        }

        /// <summary>A winding line of coins in the air for the rocket launcher. Items stay in order along the slope.</summary>
        public void AddSkyCoins()
        {
            int at = 0;
            for (float s = Boosters.SkyCoinsFrom; s <= Boosters.SkyCoinsTo; s += Boosters.SkyCoinsEvery)
            {
                while (at < Items.Count && Items[at].S < s) at++;
                var span = SpanAt(s);
                Items.Insert(at, new TrackItem
                {
                    Kind = ItemKind.Coin, S = s, X = 2.7f * Mathf.Sin((s - Boosters.SkyCoinsFrom) * 0.045f), H = Tuning.RocketHeight + 0.7f,
                    HalfWidth = 0.55f, HalfLength = 0.5f, Place = span.Place, Ride = span.Ride
                });
            }
        }

        public Span SpanAt(float s)
        {
            for (int i = 0; i < Spans.Count; i++) if (s < Spans[i].End) return Spans[i];
            return Spans[Spans.Count - 1];
        }

        void PlanPlace(PlaceKind place)
        {
            _recent.Add(place);
            if (_recent.Count > 3) _recent.RemoveAt(0);
            if (!Places.IsAir(place))
            {
                _plans.Enqueue(new Plan { Ride = Places.RideOf(place), Place = place, Seconds = _span == null ? Tuning.FirstPlaceSeconds : Tuning.PlaceSeconds, NewPlace = true });
                return;
            }
            // Half gliding, half sliding. It ends with a glide that lands in the next place.
            bool runUp = _plans.Count > 0;
            for (int i = 0; i < 2; i++)
            {
                _plans.Enqueue(new Plan { Ride = RideKind.Kite, Place = place, Seconds = Tuning.GlideSeconds, NewPlace = i == 0 && !runUp });
                if (i == 0) _plans.Enqueue(new Plan { Ride = RideKind.Sled, Place = place, Seconds = Tuning.MesaSeconds });
            }
        }

        void OpenSpan(float start, float before)
        {
            if (_plans.Count == 0)
            {
                // Any world except the last few, so a run always feels new.
                PlaceKind next;
                do next = (PlaceKind)_rng.Next(Places.Count); while (_recent.Contains(next));
                // From one kite world to another, the rider first lands and slides for a while.
                if (Places.IsAir(next) && _span.Ride == RideKind.Kite) _plans.Enqueue(new Plan { Ride = RideKind.Sled, Place = next, Seconds = Tuning.MesaSeconds, NewPlace = true });
                PlanPlace(next);
            }
            var p = _plans.Dequeue();
            float from = start + before;
            _span = new Span { Start = start, End = from + Tuning.SpeedAt(from) * p.Seconds, Ride = p.Ride, Place = p.Place, NewPlace = p.NewPlace };
            Spans.Add(_span);
            _rowsInSpan = 0;
            _lastKind = RowKind.Calm;
        }

        void Add(TrackItem item)
        {
            item.Place = _span.Place;
            item.Ride = _span.Ride;
            if (item.IsObstacle && _wakeLength > 0f) { item.WakeS = _wakeS; item.WakeLength = _wakeLength; }
            Items.Add(item);
        }

        float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        bool Chance(float p) => _rng.NextDouble() < p;

        public void ExtendTo(float s)
        {
            while (_nextS < s)
            {
                float left = _span.End - _nextS, v = Tuning.SpeedAt(_nextS);
                if (left < v * 1.7f + 8f) CloseSpan(v);
                else if (_rowsLeft > 0) AddRow();
                else if (left > v * 4.2f) AddCalm();
                else CloseSpan(v);
            }
        }

        public void ForgetBefore(float s)
        {
            int n = 0;
            while (n < Rows.Count && Rows[n].S + Rows[n].HalfLength < s) n++;
            if (n > 0) Rows.RemoveRange(0, n);
            while (Winds.Count > 0 && Winds[0].y < s - 60f) Winds.RemoveAt(0);
            while (Lakes.Count > 0 && Lakes[0].y < s - 60f) Lakes.RemoveAt(0);
            while (Spans.Count > 1 && Spans[0].End < s - 60f) Spans.RemoveAt(0);
        }

        /// <summary>The safe link to the next ride: clear track, a launch across the full width, then more clear track.</summary>
        void CloseSpan(float v)
        {
            float end = _span.End;
            bool launch = _span.Ride != RideKind.Kite;
            TrackItem ramp = null;
            if (launch)
            {
                float half = Tuning.LaunchLength * 0.5f;
                ramp = new TrackItem { Kind = ItemKind.Launch, S = end - half, HalfWidth = 20f, HalfLength = half, Top = Tuning.LaunchHeight };
                Add(ramp);
                bool line = Rich(end);
                for (int i = 0; i < 5; i++) if (line) AddCoin(end - Tuning.LaunchLength - 3f - i * 2.6f, _safeX, 0.55f);
                Rows.Add(new Row { Kind = RowKind.Launch, S = end - half, SafeX = _safeX, HalfLength = half });
            }
            OpenSpan(end, 0f);
            if (launch) ramp.Variant = (int)_span.Ride;   // the sign shows what comes next
            float clear = v * 1.7f;
            if (launch && _span.Ride != RideKind.Kite)
            {
                // Coins along the big jump.
                bool line = Rich(end);
                for (int i = 1; i <= 8 && line; i++)
                {
                    float t = i * 0.115f;
                    AddCoin(end + v * t, _safeX, Tuning.LaunchHeight + Tuning.LaunchSpeed * t - 0.5f * Tuning.Gravity * t * t + 0.7f);
                }
                clear = v * 2.1f;
            }
            _lastS = end + clear * 0.6f;
            _nextS = end + clear;
            _rowsLeft = _span.Place == PlaceKind.Sky && _span.Ride == RideKind.Kite ? 2 : 4;
        }

        void AddRow()
        {
            float s = _nextS, d = Tuning.DifficultyAt(s), v = Tuning.SpeedAt(s);
            float reaction = Mathf.Lerp(1.3f, 0.76f, d) * (_span.Ride == RideKind.Tube ? 1.3f : _span.Ride == RideKind.Kite ? 1.08f : 1f);
            bool kite = _span.Ride == RideKind.Kite;
            float seen = Mathf.Lerp(Tuning.SuddenEasy, Tuning.SuddenHard, d) * (_span.Ride == RideKind.Tube ? 1.3f : kite ? 1.1f : 1f);
            bool sudden = IsSudden(ref s, v, d, seen - reaction + 0.25f);
            var kind = sudden ? PickSudden(kite) : PickKind(kite);
            float half = 1.5f, oldSafeX = _safeX;
            if (sudden) { _wakeS = s - 1.5f - v * seen; _wakeLength = v * Tuning.SuddenArrives; }

            switch (kind)
            {
                case RowKind.Blocks: MoveSafeLine(reaction); AddScatter(s, d, false, sudden); break;
                case RowKind.Bumps: MoveSafeLine(reaction); AddScatter(s, d, true, false); break;
                case RowKind.Moving: MoveSafeLine(reaction); if (sudden) AddRush(s, d, oldSafeX); else AddMoving(s); half = 1.3f; break;
                case RowKind.LowBar:
                    half = 0.35f;
                    Add(new TrackItem { Kind = ItemKind.LowBar, S = s, HalfWidth = kite ? 20f : 6f, HalfLength = half, Bottom = kite ? Tuning.ArchBottom : 0.95f, Top = kite ? 99f : 2.5f });
                    break;
                case RowKind.Wall:
                    half = 0.5f;
                    Add(new TrackItem { Kind = ItemKind.Wall, S = s, HalfWidth = 20f, HalfLength = half, Bottom = -99f, Top = Tuning.WallTop });
                    break;
                case RowKind.Tunnel:
                    half = Mathf.Round(v * 0.42f / RailHalf) * RailHalf;
                    AddTunnel(s, half);
                    break;
                case RowKind.Deck:
                    half = Mathf.Round(v * 0.5f / RailHalf) * RailHalf;
                    AddDeck(s, half);
                    break;
                case RowKind.Hill:
                    half = Tuning.HillLength * 0.5f;
                    Add(new TrackItem { Kind = ItemKind.Hill, S = s, HalfWidth = 20f, HalfLength = half, Top = Tuning.HillHeight });
                    bool line = Rich(s);
                    for (int i = 1; i <= 7 && line; i++)
                    {
                        float t = i * 0.115f;
                        AddCoin(s + half + v * t, _safeX, Tuning.HillHeight + Tuning.RampLaunch * t - 0.5f * Tuning.Gravity * t * t + 0.7f);
                    }
                    break;
                case RowKind.Gap:
                    half = Mathf.Clamp(v * 0.32f, 4.5f, 10f) * 0.5f;
                    AddGap(s, half);
                    break;
                case RowKind.RampGap:
                    MoveSafeLine(reaction);
                    half = v * 0.25f;
                    AddGap(s, half);
                    if (_span.Place == PlaceKind.Sky)
                    {
                        Add(new TrackItem { Kind = ItemKind.Bouncer, S = s - half - 1.6f, X = _safeX, HalfWidth = 1.6f, HalfLength = 0.9f });
                        break;
                    }
                    Add(new TrackItem
                    {
                        Kind = ItemKind.Ramp, S = s - half - 0.6f - Tuning.RampLength * 0.5f, X = _safeX,
                        HalfWidth = 1.35f, HalfLength = Tuning.RampLength * 0.5f, Top = Tuning.RampHeight
                    });
                    break;
            }

            // Coins would give away where it is safe.
            if (!sudden) AddCoins(kind, s, half, v);
            if (s > _nextPowerS && (kind == RowKind.Blocks || kind == RowKind.Bumps || kind == RowKind.Moving)) AddPower((_lastS + s - half) * 0.5f, (oldSafeX + _safeX) * 0.5f, v);
            Rows.Add(new Row { Kind = kind, S = s, SafeX = _safeX, HalfLength = half, WakeS = sudden ? _wakeS : 0f });
            _wakeS = _wakeLength = 0f;

            _rowsLeft--;
            _rowsInSpan++;
            _lastKind = kind;
            _lastS = s + half;
            bool aerial = kind == RowKind.Gap || kind == RowKind.RampGap || kind == RowKind.Hill;
            _nextS = s + half + v * (reaction + (aerial ? 0.6f : 0f));
        }

        /// <summary>Is this line of coins there? Fewer and fewer are, the longer the ride.</summary>
        bool Rich(float s) => Chance(Tuning.CoinShareAt(s));

        /// <summary>Some rows are not seen until the last moment. They get more empty slope in front of them, and wait behind most sharp bends.</summary>
        bool IsSudden(ref float s, float v, float d, float extra)
        {
            float at = s + v * Mathf.Max(0f, extra);
            if (s < Tuning.SuddenFrom || _rowsInSpan < 1 || at + v * 1.7f + 10f > _span.End) return false;
            if (!Chance(Bends.IsBehind(_seed, at) ? 0.85f : Mathf.Lerp(Tuning.SuddenOften, Tuning.SuddenVeryOften, d))) return false;
            s = at;
            return true;
        }

        /// <summary>Things that roll in from the side, fall from above, or a bar that drops (in the air: a wall that rises).</summary>
        RowKind PickSudden(bool kite)
        {
            float r = (float)_rng.NextDouble();
            return r < 0.42f ? RowKind.Moving : r < 0.76f ? RowKind.Blocks : kite && r < 0.88f ? RowKind.Wall : RowKind.LowBar;
        }

        /// <summary>One to three things roll in from the side and stop right where the rider was going.</summary>
        void AddRush(float s, float d, float oldSafeX)
        {
            bool kite = _span.Ride == RideKind.Kite;
            float hw = kite ? 0.95f : 0.65f, side = oldSafeX < _safeX ? -1f : 1f;
            int most = Chance(d) ? 3 : 2;
            for (int i = 0; i < most; i++)
            {
                float x = _safeX + side * (Corridor + hw + i * (hw * 2f + 0.1f));
                if (Mathf.Abs(x) > 4.7f) break;
                Add(new TrackItem
                {
                    Kind = ItemKind.Moving, S = s, X = x, SweepCentre = x, FromX = x + side * 9f, HalfWidth = hw, HalfLength = kite ? 0.95f : 1.3f, Bottom = kite ? -99f : 0f, Top = kite ? 99f : 1.3f, Variant = _rng.Next(2)
                });
            }
        }

        void AddPower(float s, float x, float v)
        {
            int kind = _rng.Next(Powers.Count - (_lastPower < 0 ? 0 : 1));
            if (_lastPower >= 0 && kind >= _lastPower) kind++;      // never the same twice in a row
            _lastPower = kind;
            _nextPowerS = s + v * (Tuning.PowerEvery + Rand(0f, Tuning.PowerExtra));
            Add(new TrackItem { Kind = ItemKind.Power, Variant = kind, S = s, X = x, H = CoinHeight + 0.45f, HalfWidth = 0.8f, HalfLength = 0.6f });
        }

        /// <summary>A narrow tunnel full of gems on one side; the safe path is the open slope beside it.</summary>
        void AddTunnel(float s, float half)
        {
            float side = _safeX >= 0f ? 1f : -1f;
            _safeX = side * Mathf.Clamp(Mathf.Abs(_safeX), 1.5f, 3.2f);
            float middle = -side * 2.9f;
            // Short pieces, so the walls follow the bends.
            for (int i = 0; i < Mathf.RoundToInt(half / RailHalf); i++)
                for (int k = 0; k < 2; k++)
                    Add(new TrackItem
                    {
                        Kind = ItemKind.Rail, Variant = k, S = s - half + RailHalf * (2 * i + 1), X = middle + (k == 0 ? -1f : 1f) * Tuning.TunnelRail,
                        HalfWidth = 0.3f, HalfLength = RailHalf, Top = 2.6f
                    });
            for (int i = 0; i < 6; i++)
                Add(new TrackItem { Kind = ItemKind.Coin, Variant = 1, Coins = Tuning.GemCoins, S = s + half * (i / 2.5f - 1f) * 0.85f, X = middle, H = 0.6f, HalfWidth = 0.55f, HalfLength = 0.5f });
            // A few coins show the way in.
            for (int i = 0; i < 3; i++) AddCoin(s - half - 3f - i * 2.4f, middle, 0.55f);
        }

        /// <summary>A row of roofs with a ramp in front and gems on top; the safe path is the street beside it.</summary>
        void AddDeck(float s, float half)
        {
            float side = _safeX >= 0f ? 1f : -1f;
            _safeX = side * Mathf.Clamp(Mathf.Abs(_safeX), 1.5f, 3.2f);
            float middle = -side * 2.7f;
            Add(new TrackItem { Kind = ItemKind.Ramp, Variant = 1, S = s - half - Tuning.RampLength * 0.5f, X = middle, HalfWidth = Tuning.DeckHalfWidth, HalfLength = Tuning.RampLength * 0.5f, Top = Tuning.DeckTop });
            int n = Mathf.RoundToInt(half / RailHalf);
            for (int i = 0; i < n; i++)
                Add(new TrackItem { Kind = ItemKind.Deck, Variant = i % 2, S = s - half + RailHalf * (2 * i + 1), X = middle, HalfWidth = Tuning.DeckHalfWidth, HalfLength = RailHalf, Top = Tuning.DeckTop });
            for (int i = 0; i < 6; i++)
                Add(new TrackItem { Kind = ItemKind.Coin, Variant = 1, Coins = Tuning.GemCoins, S = s + half * (i / 2.5f - 1f) * 0.85f, X = middle, H = Tuning.DeckTop + 0.6f, HalfWidth = 0.55f, HalfLength = 0.5f });
            for (int i = 0; i < 3; i++) AddCoin(s - half - Tuning.RampLength - 2f - i * 2.4f, middle, 0.55f);
        }

        RowKind PickKind(bool kite)
        {
            // Each world has its own special row.
            RowKind? own = null;
            if (_span.Place == PlaceKind.Snow) own = RowKind.Tunnel;
            else if (_span.Place == PlaceKind.Town) own = RowKind.Deck;
            else if (_span.Place == PlaceKind.Dunes || _span.Place == PlaceKind.Jungle) own = RowKind.Hill;
            else if (_span.Place == PlaceKind.Sky && !kite) own = RowKind.RampGap;
            if (own.HasValue && _rowsInSpan > (_span.Place == PlaceKind.Sky ? 1 : 2) && _lastKind != own.Value && Chance(_span.Place == PlaceKind.Sky ? 0.4f : _treasure && (own == RowKind.Tunnel || own == RowKind.Deck) ? 0.32f : 0.14f)) return own.Value;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float r = (float)_rng.NextDouble();
                RowKind k;
                if (r < 0.36f) k = RowKind.Blocks;
                else if (r < 0.52f) k = RowKind.Bumps;
                else if (r < 0.67f) k = RowKind.LowBar;
                else if (r < 0.80f) k = kite ? RowKind.Wall : RowKind.Gap;
                else if (r < 0.89f) k = kite ? RowKind.Wall : RowKind.RampGap;
                else k = RowKind.Moving;

                // Every stretch starts easy, and obstacle types arrive one at a time.
                if ((k == RowKind.Gap || k == RowKind.Wall) && _rowsInSpan < 2) continue;
                if (k == RowKind.LowBar && _rowsInSpan < 3) continue;
                if (k == RowKind.RampGap && _rowsInSpan < 5) continue;
                if (k == RowKind.Moving && _rowsInSpan < 4) continue;
                if (k == _lastKind && k != RowKind.Blocks) continue;
                return k;
            }
            return RowKind.Blocks;
        }

        void MoveSafeLine(float reaction)
        {
            float reach = (_span.Ride == RideKind.Tube ? 3.1f : _span.Ride == RideKind.Kite ? 3.7f : 4.6f) * reaction;
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Clamp(_safeX + Rand(-reach, reach), -SafeLimit, SafeLimit);
                if (Mathf.Abs(x - _safeX) > 1.4f || i == 5) { _safeX = x; return; }
            }
        }

        void AddScatter(float s, float d, bool bumps, bool sudden)
        {
            bool kite = _span.Ride == RideKind.Kite;
            float density = Mathf.Lerp(0.6f, 0.92f, d) * (kite ? 0.95f : 1f);
            int placed = 0;
            for (float x = -4.3f; x <= 4.4f; x += kite ? 2.1f : 1.72f)
            {
                bool bump = bumps ? Chance(0.8f) : Chance(0.15f) && !sudden;
                float hw = bump ? 0.62f : kite ? 0.8f : 0.72f;
                float px = x + Rand(-0.2f, 0.2f);
                if (Mathf.Abs(px - _safeX) < hw + Corridor) continue;
                if (placed > 0 && !Chance(density)) continue;
                placed++;
                // Sinking sand lies flat between the bumps of the desert.
                if (bump && !kite && _span.Place == PlaceKind.Dunes && Chance(0.5f))
                {
                    Add(new TrackItem { Kind = ItemKind.Mud, S = s, X = px, HalfWidth = 0.75f, HalfLength = 1.3f, Top = 0.3f });
                    continue;
                }
                // Some rocks of the volcano fall from the sky while the rider comes closer.
                bool falls = !bump && !kite && !sudden && _span.Place == PlaceKind.Volcano && Chance(0.4f);
                var item = new TrackItem
                {
                    Kind = bump ? ItemKind.Bump : ItemKind.Block,
                    S = s + Rand(-0.7f, 0.7f), X = px, HalfWidth = hw, HalfLength = bump ? 0.5f : 0.6f,
                    // In the air, small things float at the height of the rider and big ones reach all the way up.
                    Bottom = !kite ? 0f : bump ? 2.5f : -99f,
                    Top = kite ? (bump ? 4.1f : 99f) : bump ? 0.45f : 2.3f,
                    Variant = falls ? 4 : _rng.Next(4)
                };
                // The corridor is planned for the widest shapes; what can be hit is never wider than what is seen.
                if (!kite) item.HalfWidth = bump ? BumpHalf : _span.Place == PlaceKind.Town && item.Variant == 1 ? PostHalf : hw;
                Add(item);
            }
        }

        void AddMoving(float s)
        {
            bool kite = _span.Ride == RideKind.Kite;
            float hw = kite ? 0.95f : 0.65f;
            bool left = _safeX > 0f;
            float near = left ? _safeX - Corridor - hw : _safeX + Corridor + hw;
            float far = left ? -4.6f : 4.6f;
            float half = Mathf.Abs(far - near) * 0.5f;
            Add(new TrackItem
            {
                Kind = ItemKind.Moving, S = s, HalfWidth = hw, HalfLength = kite ? 0.95f : 1.3f, Bottom = kite ? -99f : 0f, Top = kite ? 99f : 1.3f,
                SweepCentre = (near + far) * 0.5f, SweepHalf = half,
                SweepRate = 3.4f / Mathf.Max(0.6f, half), SweepPhase = Rand(0f, 6.28f)
            });
        }

        void AddGap(float s, float half) =>
            Add(new TrackItem { Kind = ItemKind.Gap, S = s, HalfWidth = 20f, HalfLength = half });

        void AddCoins(RowKind kind, float s, float half, float v)
        {
            if (kind == RowKind.Gap || kind == RowKind.RampGap)
            {
                // An arc of coins that matches the jump.
                if (!Rich(s)) return;
                bool ramp = kind == RowKind.RampGap;
                float air = v * RideFeel.Of(_span.Ride).JumpAirTime * 0.42f;
                float top = ramp ? 3.1f : 2.1f, low = ramp ? 1.9f : 0.9f;
                for (int i = -3; i <= 3; i++)
                {
                    float k = i / 3f;
                    AddCoin(s + k * air, _safeX, Mathf.Lerp(top, low, k * k));
                }
                return;
            }
            if (kind == RowKind.Wall || (kind == RowKind.LowBar && _span.Ride == RideKind.Kite))
            {
                // Show the way over or under.
                float turn = (kind == RowKind.Wall ? Tuning.KiteHigh : Tuning.KiteLow) + 0.7f;
                for (int i = -4; i <= 4; i += 2)
                    AddCoin(s + i * v * 0.095f, _safeX, Mathf.Lerp(turn, CoinHeight, Mathf.Clamp01(Mathf.Abs(i) / 2f - 1f)));
                return;
            }
            if (kind == RowKind.Tunnel || kind == RowKind.Deck || kind == RowKind.Hill || !Chance(0.7f) || !Rich(s)) return;
            // A line from the last clear path to this one.
            float from = Mathf.Max(_lastS + 5f, s - v * 0.75f), to = s + half * 0.5f;
            int n = Mathf.Clamp((int)((to - from) / 2.3f), 3, 9);
            for (int i = 0; i < n; i++) AddCoin(Mathf.Lerp(from, to, i / (n - 1f)), _safeX, CoinHeight);
        }

        void AddLake(float start, float length)
        {
            Lakes.Add(new Vector2(start - 4f, start + length - 2f));
            // Broken ice near the banks, always clear of the line of coins.
            for (int i = 0; i < 4; i++)
            {
                float s = start + length * (0.2f + 0.2f * i), x = (i % 2 == 0 ? -1f : 1f) * Rand(2.6f, 4.2f);
                bool clear = Mathf.Abs(x - _safeX) > 0.62f + Corridor;
                foreach (var it in Items) if (it.Kind >= ItemKind.Coin && Mathf.Abs(it.S - s) < 5f && Mathf.Abs(it.X - x) < 1.5f) clear = false;
                if (clear) Add(new TrackItem { Kind = ItemKind.Bump, Variant = 4, S = s, X = x, HalfWidth = BumpHalf, HalfLength = 0.5f, Top = 0.45f });
            }
        }

        float CoinHeight => _span.Ride == RideKind.Kite ? Tuning.KiteCruise + 0.7f : 0.55f;

        void AddCoin(float s, float x, float h) =>
            Add(new TrackItem { Kind = ItemKind.Coin, S = s, X = x, H = h, HalfWidth = 0.55f, HalfLength = 0.5f });

        void AddCalm()
        {
            float v = Tuning.SpeedAt(_nextS), d = Tuning.DifficultyAt(_nextS);
            bool lake = _span.Place == PlaceKind.Snow && _span.Ride == RideKind.Sled && _span.End - _nextS > v * 5.5f && Chance(0.75f);
            float length = v * (lake ? 3.4f : 2.4f), start = _nextS;
            float phase = Rand(0f, 6.28f), swing = Rand(0.8f, 2f);
            int n = (int)(length / 2.6f);
            bool before = Rich(start), after = Rich(start);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float x = Mathf.Clamp(_safeX + swing * (Mathf.Sin(phase + k * 5f) - Mathf.Sin(phase)), -3.8f, 3.8f);
                if (i == n / 2)
                    Add(new TrackItem { Kind = ItemKind.Orb, S = start + i * 2.6f, X = x, H = CoinHeight + 0.2f, HalfWidth = 0.75f, HalfLength = 0.6f });
                else if (i % 7 != 6 && (i < n / 2 ? before : after)) AddCoin(start + i * 2.6f, x, CoinHeight);
            }
            if (_treasure && _span.Place != PlaceKind.IceCave)
                for (int i = 0; i < 4; i++)
                    Add(new TrackItem { Kind = ItemKind.Coin, Variant = 1, Coins = Tuning.GemCoins, S = start + length * (0.3f + 0.13f * i), X = _safeX >= 0f ? -4.3f : 4.3f, H = CoinHeight + 0.05f, HalfWidth = 0.55f, HalfLength = 0.5f });
            if (lake) AddLake(start, length);
            if (_span.Place == PlaceKind.Sky && _span.Ride == RideKind.Kite)
            {
                Winds.Add(new Vector2(start, start + length - v * 0.3f));
                for (int i = 0; i < 6; i++)
                {
                    float at = start + length * (i + 0.3f) / 6.5f, k = (at - start) / length;
                    Add(new TrackItem { Kind = ItemKind.Hoop, S = at, X = Mathf.Clamp(_safeX + swing * (Mathf.Sin(phase + k * 5f) - Mathf.Sin(phase)), -3.8f, 3.8f), H = CoinHeight });
                }
            }
            // Gems high on the walls of the ice cave, first on one side and then on the other.
            if (_span.Place == PlaceKind.IceCave)
                for (int i = 0; i < 4; i++)
                    Add(new TrackItem { Kind = ItemKind.Coin, Variant = 1, Coins = Tuning.GemCoins, S = start + length * (0.14f + 0.2f * i), X = (i < 2 ? 1f : -1f) * (_safeX >= 0f ? 5.6f : -5.6f), H = 0.6f, HalfWidth = 0.55f, HalfLength = 0.5f });
            Rows.Add(new Row { Kind = RowKind.Calm, S = start + length * 0.5f, SafeX = _safeX, HalfLength = length * 0.5f });
            _lastS = start + length;
            _nextS = _lastS + v * 0.9f;
            _rowsLeft = _rng.Next(3, 6) + Mathf.RoundToInt(d * 3f);
            _lastKind = RowKind.Calm;
        }
    }
}
