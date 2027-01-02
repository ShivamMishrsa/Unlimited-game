using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    public enum WeatherPhase { Calm, Warning, Storm, Fading }

    /// <summary>Something that comes down on a marked spot: a burning rock, an icicle or lightning.</summary>
    public sealed class Strike
    {
        public float S, X, Born, Lands;
        public bool Landed, Gone;
        public int Variant;
        /// <summary>0 when the mark appears, 1 when it hits.</summary>
        public float Progress(float time) => Mathf.Clamp01((time - Born) / Mathf.Max(0.01f, Lands - Born));
    }

    /// <summary>
    /// One big weather event for each world on the way: a warning, a storm, and calm again. It depends only on the seed and
    /// the ride, so the daily challenge is the same for everyone. Wind can always be steered against, and strikes never
    /// come down on the safe path.
    /// </summary>
    public sealed class Weather
    {
        public WeatherPhase Phase { get; private set; }
        public PlaceKind Place { get; private set; }
        /// <summary>How strong it is to look at, from 0 to 1. Rises a little during the warning.</summary>
        public float Strength { get; private set; }
        /// <summary>The wind right now, in metres a second to the right.</summary>
        public float Push { get; private set; }
        /// <summary>0 between narrow walls, where nothing pushes the rider; 1 everywhere else.</summary>
        public float Open => _open;
        /// <summary>Where the wind blows to: 1 right, -1 left.</summary>
        public float Side { get; private set; } = 1f;
        public readonly List<Strike> Strikes = new List<Strike>();

        const int QuakeJolts = 10;
        System.Random _rng = new System.Random(0);
        Span _seen;
        float _startS, _clock, _nextStrike, _open = 1f;
        bool _planned, _forced;

        public void Reset(int seed)
        {
            _rng = new System.Random(seed ^ 0x5EED);
            Phase = WeatherPhase.Calm;
            Strength = Push = _clock = _nextStrike = 0f;
            _seen = null;
            _planned = _forced = false;
            Strikes.Clear();
        }

        float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        /// <summary>No wind, but the ground shakes the rider from side to side.</summary>
        public static bool Quakes(PlaceKind place) => place == PlaceKind.Volcano || place == PlaceKind.IceCave;

        /// <summary>How hard the storm of a world pushes, in metres a second.</summary>
        public static float WindOf(PlaceKind place)
        {
            switch (place)
            {
                case PlaceKind.Dunes: return 2f;
                case PlaceKind.Snow: return 1.8f;
                case PlaceKind.Canyon: return 2.2f;
                case PlaceKind.Town: return 1.5f;
                case PlaceKind.Sky: return 1.5f;
                case PlaceKind.City: return 1.6f;
                case PlaceKind.Jungle: return 1.4f;
                default: return 2.2f;      // short jolts
            }
        }

        public static bool HasStrikes(PlaceKind place) => place == PlaceKind.Volcano || place == PlaceKind.IceCave || place == PlaceKind.Sky;

        /// <summary>The river of the jungle gets faster in the rain.</summary>
        public float SpeedScale => Place == PlaceKind.Jungle ? 1f + 0.07f * Strength : 1f;

        /// <summary>For tests and pictures: starts now, whatever the plan was.</summary>
        public void Force(PlaceKind place) { _forced = true; Place = place; Begin(); }

        void Begin()
        {
            Phase = WeatherPhase.Warning;
            _clock = 0f;
            Side = _rng.Next(2) == 0 ? -1f : 1f;
            _nextStrike = Tuning.WeatherWarning * 0.6f;
        }

        /// <returns>True at the moment the warning starts.</returns>
        public bool Step(float dt, float s, float speed, float time, Span span, CourseGenerator course)
        {
            bool warned = false;
            if (_seen == null || (span != _seen && span.NewPlace))
            {
                // Every world gets one storm, somewhere in the middle of the visit.
                _seen = span;
                float wait = Places.IsAir(span.Place) ? Rand(5f, 9f) : Rand(8f, 17f);
                _startS = Mathf.Max(Tuning.WeatherFirst + Rand(0f, 40f), span.Start + speed * wait);
                _planned = true;
            }
            switch (Phase)
            {
                case WeatherPhase.Calm:
                    if (!_planned || s < _startS) break;
                    _planned = false;
                    // Too late in this world: a storm of one second would only look broken.
                    if (!Places.IsAir(span.Place) && span.End - s < speed * 7f) break;
                    Place = span.Place;
                    Begin();
                    warned = true;
                    break;
                case WeatherPhase.Warning:
                    if (_forced) { _forced = false; warned = true; }
                    _clock += dt;
                    if (_clock >= Tuning.WeatherWarning) { Phase = WeatherPhase.Storm; _clock = 0f; }
                    break;
                case WeatherPhase.Storm:
                    _clock += dt;
                    if (_clock >= Tuning.WeatherSeconds) Phase = WeatherPhase.Fading;
                    break;
                case WeatherPhase.Fading:
                    if (Strength <= 0f) Phase = WeatherPhase.Calm;
                    break;
            }
            if (Phase != WeatherPhase.Calm && span.Place != Place) Phase = WeatherPhase.Fading;

            float goal = Phase == WeatherPhase.Storm ? 1f : Phase == WeatherPhase.Warning ? 0.35f : 0f;
            Strength = Mathf.MoveTowards(Strength, goal, dt * (Phase == WeatherPhase.Storm ? 0.7f : Phase == WeatherPhase.Warning ? 0.2f : 0.55f));
            // Three gusts, each one rising and falling softly.
            float gust = Phase == WeatherPhase.Storm ? Mathf.Sin(Mathf.PI * Mathf.Repeat(_clock / (Tuning.WeatherSeconds / 3f), 1f)) : 0f;
            gust *= gust;
            if (gust > 0f && Quakes(Place))
            {
                // Jolts that come from the left and the right in turn.
                float beat = _clock / (Tuning.WeatherSeconds / QuakeJolts);
                gust = Mathf.Sin(Mathf.PI * Mathf.Repeat(beat, 1f));
                gust *= gust * (((int)beat & 1) == 0 ? 1f : -1f);
            }
            // Tunnels and rows of roofs are narrow, so there the wind drops.
            bool narrow = false;
            foreach (var row in course.Rows)
                if ((row.Kind == RowKind.Tunnel || row.Kind == RowKind.Deck) && s > row.S - row.HalfLength - speed && s < row.S + row.HalfLength + 3f) narrow = true;
            _open = Mathf.MoveTowards(_open, narrow ? 0f : 1f, dt * 3f);
            Push = WindOf(Place) * Side * gust * _open;

            MoveStrikes(dt, s, speed, time, span, course);
            return warned;
        }

        void MoveStrikes(float dt, float s, float speed, float time, Span span, CourseGenerator course)
        {
            for (int i = Strikes.Count - 1; i >= 0; i--)
                if (time > Strikes[i].Lands + Tuning.StrikeBurns + 0.6f || Strikes[i].S < s - 12f) Strikes.RemoveAt(i);
            bool on = HasStrikes(Place) && (Phase == WeatherPhase.Storm && _clock < Tuning.WeatherSeconds - 1f || Phase == WeatherPhase.Warning && _clock > Tuning.WeatherWarning * 0.6f);
            if (!on) return;
            _nextStrike -= dt;
            if (_nextStrike > 0f) return;
            _nextStrike = Rand(0.65f, 1.05f);
            float at = s + speed * Tuning.StrikeWarning;
            if (at > span.End - 4f || course.SpanAt(at) != span) return;
            if (!FreeSpot(at, course, out float x)) return;
            // It lands just before the rider gets there, so what it hits can be seen.
            Strikes.Add(new Strike { S = at, X = x, Born = time, Lands = time + Tuning.StrikeWarning - 0.22f, Variant = _rng.Next(100) });
        }

        /// <summary>A place beside the safe path, and not where other things already are.</summary>
        bool FreeSpot(float at, CourseGenerator course, out float x)
        {
            x = 0f;
            float low = 99f, high = -99f, margin = Tuning.StrikeRadius + Tuning.RiderHalfWidth + 0.45f;
            for (int i = 0; i < course.Rows.Count; i++)
            {
                var row = course.Rows[i];
                bool before = row.S < at;
                // The last row before the spot and the first one after it: between them the rider crosses over.
                if (before && i + 1 < course.Rows.Count && course.Rows[i + 1].S < at) continue;
                low = Mathf.Min(low, row.SafeX); high = Mathf.Max(high, row.SafeX);
                if (Mathf.Abs(row.S - at) < row.HalfLength + 2.5f) return false;
                // One surprise at a time.
                if (row.WakeS > 0f && at > row.WakeS - 8f && at < row.S) return false;
                if (!before) break;
            }
            if (low > high) return false;
            float left = low - margin, right = high + margin, edge = Tuning.HalfWidth;
            bool canLeft = left > -edge, canRight = right < edge;
            if (!canLeft && !canRight) return false;
            bool goRight = canRight && (!canLeft || _rng.Next(2) == 0);
            x = goRight ? Rand(right, edge) : Rand(-edge, left);
            return true;
        }
    }
}
