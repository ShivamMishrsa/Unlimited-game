using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    public enum RunEnd { None, Crashed, Fell, Caught }

    public enum RunEventKind { RideChanged, Rise, Bounce, Jump, Dive, Tuck, RampLaunch, Land, SmallHit, TrickStart, TrickDone, TrickFailed, NearMiss, Coin, Orb, MultiplierUp, NewBest, Ended }

    public struct RunEvent
    {
        public RunEventKind Kind;
        public int Points;
        public TrackItem Item;
    }

    /// <summary>One run from start to crash. It knows nothing about scenes, so tests can play it at full speed.</summary>
    public sealed class RunSimulation
    {
        public readonly CourseGenerator Course = new CourseGenerator();
        public readonly List<RunEvent> Events = new List<RunEvent>();

        // Rider
        public float S { get; private set; }
        public float X { get; private set; }
        public float H { get; private set; }
        public float SideSpeed { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float Speed { get; private set; }
        public float Time { get; private set; }
        public bool Grounded { get; private set; }
        public bool Tucked => _tuck > 0f && Grounded;
        public float TrickProgress => _trick < 0f ? 0f : _trick / Tuning.TrickTime;
        public bool InTrick => _trick >= 0f;

        // Where the rider is
        public Span Span { get; private set; }
        public RideKind Ride => Span.Ride;
        public bool Gliding => Span.Ride == RideKind.Kite;

        // Danger
        public float DangerDistance { get; private set; }
        public float DangerCloseness => 1f - Mathf.Clamp01(DangerDistance / Tuning.DangerNear);

        // Score
        public int Score => (int)_score;
        public int Coins { get; private set; }
        public int Multiplier { get; private set; }
        public int SmallHits { get; private set; }
        public int Tricks { get; private set; }
        public int NearMisses { get; private set; }
        public RunEnd End { get; private set; }
        public bool Over => End != RunEnd.None;

        public float TargetX { get => _targetX; set => _targetX = Mathf.Clamp(value, -Tuning.HalfWidth, Tuning.HalfWidth); }

        /// <summary>The height the kite flies to. It stays there until it is told to go somewhere else.</summary>
        public float TargetH { get => _targetH; set => SetHeight(value); }

        TrackItem _ramp;
        float _targetH, _overGap;
        int _level;                 // 1 = high enough for a wall, -1 = low enough for an arch
        RideFeel _feel;
        float _targetX, _jumpBuffer, _tuck, _trick, _stumble, _grace, _clean, _dangerGoal;
        double _score;
        int _oldBest;
        bool _bestAnnounced, _tuckOnLand, _glideTrick;

        public void Reset(int seed, int bestScore = 0, PlaceKind? firstPlace = null)
        {
            Course.Reset(seed, firstPlace);
            Course.ExtendTo(Tuning.ViewAhead);
            Span = Course.SpanAt(0f);
            _feel = RideFeel.Of(Span.Ride);
            _targetH = Tuning.KiteCruise;
            _overGap = 0f;
            _level = 0;
            _glideTrick = false;
            Events.Clear();
            S = X = H = SideSpeed = VerticalSpeed = Time = 0f;
            Speed = Tuning.StartSpeed;
            Grounded = true;
            DangerDistance = _dangerGoal = Tuning.DangerStart;
            Coins = SmallHits = Tricks = NearMisses = 0;
            Multiplier = 1;
            End = RunEnd.None;
            _score = 0;
            _oldBest = bestScore;
            _bestAnnounced = _tuckOnLand = false;
            _targetX = _tuck = _stumble = _grace = _clean = 0f;
            _jumpBuffer = -1f;
            _trick = -1f;
            _ramp = null;
        }

        // ---- Controls ----

        public void Jump()
        {
            if (Over) return;
            if (Gliding) TargetH = Tuning.KiteHigh;
            else _jumpBuffer = Tuning.JumpBuffer;
        }

        void SetHeight(float h)
        {
            if (Over || !Gliding) return;
            _targetH = Mathf.Clamp(h, Tuning.KiteLow, Tuning.KiteHigh);
            int level = _targetH > Tuning.WallTop + 0.2f ? 1 : _targetH + Tuning.StandHeight < Tuning.ArchBottom - 0.2f ? -1 : 0;
            if (level == _level) return;
            _level = level;
            if (level > 0) { _glideTrick = true; Emit(RunEventKind.Rise); }
            else if (level < 0) Emit(RunEventKind.Dive);
        }

        public void Tuck()
        {
            if (Over) return;
            if (Gliding) TargetH = Tuning.KiteLow;
            else if (Grounded) { _tuck = Tuning.TuckTime; Emit(RunEventKind.Tuck); }
            else { VerticalSpeed = Mathf.Min(VerticalSpeed, -Tuning.DiveSpeed); _tuckOnLand = true; Emit(RunEventKind.Dive); }
        }

        public void Trick()
        {
            if (Over || Grounded || _trick >= 0f) return;
            if (Gliding)
            {
                // One trick for each rise, and none that could not be finished before landing.
                if (!_glideTrick || S > Span.End - Speed * (Tuning.TrickTime + 0.1f)) return;
                _glideTrick = false;
            }
            _trick = 0f;
            Emit(RunEventKind.TrickStart);
        }

        // ---- Simulation ----

        public void Step(float dt)
        {
            if (Over) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90f));
            for (int i = 0; i < n && !Over; i++) SubStep(dt / n);
            Course.ExtendTo(S + Tuning.ViewAhead);
            Course.ForgetBefore(S - Tuning.KeepBehind);
        }

        void SubStep(float dt)
        {
            Time += dt;
            _grace = Mathf.Max(0f, _grace - dt);
            _stumble = Mathf.Max(0f, _stumble - dt / Tuning.StumbleRecover);
            Speed = Tuning.SpeedAt(S) * Mathf.Lerp(1f, Tuning.StumbleSlow, _stumble);
            float ds = Speed * dt;
            S += ds;
            if (S >= Span.End) EnterNextSpan();

            Steer(dt);
            MoveVertically(dt);
            if (Over) return;
            Touch();
            if (Over) return;
            UpdateTrick(dt);
            UpdateScore(dt, ds);
            UpdateDanger(dt);
        }

        void Steer(float dt)
        {
            float max = _feel.SteerSpeed * (Grounded ? 1f : _feel.AirSteer);
            float want = Mathf.Clamp((_targetX - X) * _feel.SteerGain, -max, max);
            SideSpeed = Mathf.Lerp(SideSpeed, want, 1f - Mathf.Exp(-_feel.SteerSmooth * dt));
            X += SideSpeed * dt;
            if (Mathf.Abs(X) <= Tuning.HalfWidth) return;
            X = Mathf.Clamp(X, -Tuning.HalfWidth, Tuning.HalfWidth);
            if (_feel.Bouncy && Mathf.Abs(SideSpeed) > 2f)
            {
                SideSpeed *= -0.6f;
                Emit(RunEventKind.Bounce);
            }
        }

        void EnterNextSpan()
        {
            bool wasGliding = Gliding;
            Span = Course.SpanAt(S);
            _feel = RideFeel.Of(Span.Ride);
            _tuck = 0f;
            if (Gliding)
            {
                Grounded = false;
                VerticalSpeed = Tuning.LaunchSpeed * 0.75f;
                _targetH = Tuning.KiteCruise;
                _level = 0;
                _jumpBuffer = -1f;
                _glideTrick = true;
                _tuckOnLand = false;
                Emit(RunEventKind.RampLaunch);
            }
            else if (wasGliding) VerticalSpeed = Mathf.Min(VerticalSpeed, 0f);
            Emit(RunEventKind.RideChanged);
        }

        /// <summary>The kite flies to the chosen height and stays there.</summary>
        void Glide(float dt)
        {
            const float w = Tuning.KiteSpring;
            VerticalSpeed += ((_targetH - H) * w * w - 1.8f * w * VerticalSpeed) * dt;
            H += VerticalSpeed * dt;
        }

        /// <summary>Height of the surface under the rider; NaN over a gap.</summary>
        float GroundHeight()
        {
            float ground = 0f;
            var items = Course.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.S > S + 40f) break;
                float along = S - (it.S - it.HalfLength);
                if (along < 0f || along > it.HalfLength * 2f) continue;
                if (it.Kind == ItemKind.Gap && along > 0.3f && along < it.HalfLength * 2f - 0.3f) return float.NaN;
                if ((it.Kind == ItemKind.Ramp || it.Kind == ItemKind.Launch) && Mathf.Abs(X - it.X) < it.HalfWidth + 0.2f)
                {
                    ground = it.Top * along / (it.HalfLength * 2f);
                    _ramp = it;
                }
            }
            return ground;
        }

        void MoveVertically(float dt)
        {
            if (Gliding) { Glide(dt); return; }
            _jumpBuffer -= dt;
            if (_tuck > 0f) _tuck -= dt;
            float ground = GroundHeight();
            bool hole = float.IsNaN(ground);

            if (Grounded)
            {
                _overGap = hole ? _overGap + dt : 0f;
                if (_jumpBuffer > 0f)
                {
                    _jumpBuffer = -1f;
                    _tuck = 0f;
                    Grounded = false;
                    VerticalSpeed = _feel.JumpSpeed;
                    Emit(RunEventKind.Jump);
                }
                else if (!hole && H - ground > 0.5f)
                {
                    // Off the top of a ramp is a launch; off its side is only a small drop.
                    bool top = _ramp != null && S >= _ramp.S + _ramp.HalfLength;
                    Grounded = false;
                    _tuck = 0f;
                    VerticalSpeed = !top ? 0f : _ramp.Kind == ItemKind.Launch ? Tuning.LaunchSpeed : Tuning.RampLaunch;
                    if (top) Emit(RunEventKind.RampLaunch);
                }
                else if (hole)
                {
                    if (_overGap < Tuning.LateJump) return;
                    Finish(RunEnd.Fell);
                    return;
                }
                else { H = ground; return; }
            }

            VerticalSpeed -= Tuning.Gravity * dt;
            H += VerticalSpeed * dt;
            if (hole)
            {
                if (H < -0.35f) Finish(RunEnd.Fell);
                return;
            }
            if (H <= ground && VerticalSpeed <= 0f)
            {
                H = ground;
                VerticalSpeed = 0f;
                Grounded = true;
                Emit(RunEventKind.Land);
                if (_trick >= 0f)
                {
                    _trick = -1f;
                    Emit(RunEventKind.TrickFailed);
                    SmallHit(null);
                }
                if (_tuckOnLand) { _tuck = Tuning.TuckTime * 0.6f; _tuckOnLand = false; }
            }
        }

        void Touch()
        {
            var items = Course.Items;
            float height = Tucked ? Tuning.TuckHeight : Tuning.StandHeight;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.S > S + 40f) break;
                if (it.Used || it.Passed || it.Kind == ItemKind.Gap || it.Kind == ItemKind.Ramp || it.Kind == ItemKind.Launch) continue;

                float reach = it.HalfLength + Tuning.RiderHalfLength;
                float ds = S - it.S;
                if (ds < -reach) continue;
                float dx = X - it.XAt(Time);
                float overlap = it.HalfWidth + Tuning.RiderHalfWidth - Mathf.Abs(dx);

                if (ds > reach)
                {
                    it.Passed = true;
                    if ((it.Kind == ItemKind.Block || it.Kind == ItemKind.Moving) && overlap > -Tuning.NearMissGap && H < it.Top)
                    {
                        NearMisses++;
                        Emit(RunEventKind.NearMiss, AddPoints(Tuning.NearMissPoints), it);
                    }
                    continue;
                }
                if (overlap <= 0f) continue;

                if (it.Kind == ItemKind.Coin || it.Kind == ItemKind.Orb)
                {
                    float reachH = Gliding ? 1.5f : it.Kind == ItemKind.Orb ? 1.2f : 1f;
                    if (Mathf.Abs(H + height * 0.5f - it.H) > reachH) continue;
                    it.Used = true;
                    if (it.Kind == ItemKind.Coin) { Coins++; Emit(RunEventKind.Coin, AddPoints(Tuning.CoinPoints), it); }
                    else { _dangerGoal = Mathf.Min(Tuning.DangerMax, _dangerGoal + Tuning.DangerOrb); Emit(RunEventKind.Orb, 0, it); }
                    continue;
                }

                if (H >= it.Top || H + height <= it.Bottom) continue;

                if (it.IsBig && overlap > _feel.ClipDepth) { it.Used = true; Finish(RunEnd.Crashed, it); return; }

                it.Used = true;
                if (it.IsBig)
                {
                    // A side scrape: bounce off instead of ending the run.
                    float away = dx >= 0f ? 1f : -1f;
                    SideSpeed = away * (_feel.Bouncy ? 8.5f : 6f);
                    TargetX = X + away * (_feel.Bouncy ? 1.1f : 0.7f);
                    // Rubber does not mind a scrape.
                    if (_feel.Bouncy) { Emit(RunEventKind.Bounce, 0, it); continue; }
                }
                SmallHit(it);
            }

            // Items are in rough order along the slope, so old ones are cleared from the front.
            int drop = 0;
            while (drop < items.Count && items[drop].S + items[drop].HalfLength < S - Tuning.KeepBehind) drop++;
            if (drop > 0) items.RemoveRange(0, drop);
        }

        void SmallHit(TrackItem item)
        {
            if (_grace > 0f) return;
            _grace = Tuning.HitGrace;
            _stumble = 1f;
            _clean = 0f;
            Multiplier = 1;
            SmallHits++;
            _dangerGoal -= Tuning.DangerHit;
            Emit(RunEventKind.SmallHit, 0, item);
        }

        void UpdateTrick(float dt)
        {
            if (_trick < 0f) return;
            _trick += dt;
            if (_trick < Tuning.TrickTime) return;
            _trick = -1f;
            Tricks++;
            Emit(RunEventKind.TrickDone, AddPoints(Tuning.TrickPoints));
        }

        int AddPoints(int points)
        {
            points *= Multiplier;
            _score += points;
            return points;
        }

        void UpdateScore(float dt, float ds)
        {
            _score += ds * Multiplier;
            _clean += dt;
            int m = Mathf.Min(Tuning.MultiplierMax, 1 + (int)(_clean / Tuning.MultiplierStep));
            if (m > Multiplier) { Multiplier = m; Emit(RunEventKind.MultiplierUp); }
            if (!_bestAnnounced && _oldBest > 0 && Score > _oldBest) { _bestAnnounced = true; Emit(RunEventKind.NewBest); }
        }

        void UpdateDanger(float dt)
        {
            if (_clean > Tuning.DangerCleanDelay)
            {
                float rate = Mathf.Lerp(Tuning.DangerRecoverEasy, Tuning.DangerRecoverHard, Tuning.DifficultyAt(S));
                _dangerGoal = Mathf.Min(Tuning.DangerMax, _dangerGoal + rate * dt);
            }
            // Heading a little past zero makes sure the danger really arrives.
            float goal = _dangerGoal <= 0f ? -2f : _dangerGoal;
            DangerDistance = Mathf.Lerp(DangerDistance, goal, 1f - Mathf.Exp(-Tuning.DangerFollow * dt));
            if (DangerDistance <= 0f) Finish(RunEnd.Caught);
        }

        void Finish(RunEnd end, TrackItem item = null)
        {
            End = end;
            Emit(RunEventKind.Ended, 0, item);
        }

        void Emit(RunEventKind kind, int points = 0, TrackItem item = null) =>
            Events.Add(new RunEvent { Kind = kind, Points = points, Item = item });
    }
}
