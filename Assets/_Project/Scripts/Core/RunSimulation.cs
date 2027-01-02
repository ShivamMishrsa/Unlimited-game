using System.Collections.Generic;
using UnityEngine;

namespace Slidventure.Core
{
    public enum RunEnd { None, Crashed, Fell, Caught }

    public enum RunEventKind { RideChanged, Rise, Bounce, Jump, Dive, Tuck, RampLaunch, Land, SmallHit, TrickStart, TrickDone, TrickFailed, NearMiss, Coin, Orb, PowerUp, PowerEnded, Mud, Smash, Rescue, MultiplierUp, NewBest, Ended, Revived, StormComing, StrikeLanded, BigReady, BigUsed, BigEnded, Boosted, Milestone, Sudden, SharpBend }

    public struct RunEvent
    {
        public RunEventKind Kind;
        public int Points;
        public PowerKind Power;
        public TrackItem Item;
    }

    /// <summary>One run from start to crash. It knows nothing about scenes, so tests can play it at full speed.</summary>
    public sealed class RunSimulation
    {
        public readonly CourseGenerator Course = new CourseGenerator();
        public readonly List<RunEvent> Events = new List<RunEvent>();
        public readonly RunStats Stats = new RunStats();
        public readonly Weather Weather = new Weather();
        /// <summary>The powers and upgrades of this run.</summary>
        public Kit Kit { get; private set; } = Kit.Plain;

        // Rider
        public float S { get; private set; }
        public float X { get; private set; }
        public float H { get; private set; }
        public float SideSpeed { get; private set; }
        public float VerticalSpeed { get; private set; }
        public float Speed { get; private set; }
        /// <summary>Height of what is under the rider; NaN over a gap.</summary>
        public float GroundBelow { get; private set; }
        public float Time { get; private set; }
        public bool Grounded { get; private set; }
        public bool Tucked => _tuck > 0f && Grounded;
        public float TrickProgress => _trick < 0f ? 0f : _trick / Tuning.TrickTime;
        public bool InTrick => _trick >= 0f;

        // Where the rider is
        public Span Span { get; private set; }
        public RideKind Ride => Span.Ride;
        public bool Gliding => Span.Ride == RideKind.Kite;

        // Power-ups
        public bool HasShield { get; private set; }
        public bool Has(PowerKind kind) => kind == PowerKind.Shield ? HasShield : _power[(int)kind] > 0f;
        /// <summary>1 = just picked up, 0 = not active.</summary>
        public float PowerLeft(PowerKind kind) => kind == PowerKind.Rocket && Launching ? Mathf.Clamp01(1f - S / _launchTo) : kind == PowerKind.Shield ? (HasShield ? 1f : 0f) : Mathf.Clamp01(_power[(int)kind] / Kit.SecondsOf(kind));
        public bool Flying => _power[(int)PowerKind.Rocket] > 0f;
        /// <summary>Shot into the ride by the rocket launcher.</summary>
        public bool Launching => _launchTo > 0f;
        float _launchTo;
        /// <summary>Metres of the next gate.</summary>
        public float NextMilestone { get; private set; }
        /// <summary>How fast time passes: below 1 while Slow Motion is active.</summary>
        public float TimeScale { get; private set; }
        /// <summary>Just rescued, or landing after a power-up: nothing can hurt the rider.</summary>
        public bool Safe => _safe > 0f;

        // The big power of the rider
        /// <summary>0 to 1: how full it is.</summary>
        public float BigCharge { get; private set; }
        public bool BigOn => _big > 0f;
        public bool BigReady => Kit.Big.HasValue && BigCharge >= 1f && !BigOn;
        /// <summary>1 = just started, 0 = not active.</summary>
        public float BigLeft => BigOn ? Mathf.Clamp01(_big / BigPowers.Of(Kit.Big.Value).Seconds) : 0f;
        public bool IsBig(CharacterKind who) => _big > 0f && Kit.Big == who;
        /// <summary>Everything in the way breaks, and gaps are crossed.</summary>
        public bool Smashing => IsBig(CharacterKind.Kai) || IsBig(CharacterKind.Pip);
        /// <summary>Above everything: Coco's leaf, or Luna's super trick.</summary>
        public bool Floating => IsBig(CharacterKind.Coco) || IsBig(CharacterKind.Luna);
        /// <summary>The danger stands still.</summary>
        public bool DangerFrozen => Has(PowerKind.Freeze) || IsBig(CharacterKind.Yuki);
        /// <summary>The clock of everything that moves on the slope. Yuki can stop it.</summary>
        public float MoveTime { get; private set; }
        float _big;

        int _seed, _nextBend;
        float _woke;
        /// <summary>In a sharp bend: 1 = to the right, -1 = to the left.</summary>
        public float Bend { get; private set; }

        public bool OnIce { get; private set; }
        public bool InWind { get; private set; }
        public bool InMud => _mud > 0f;
        /// <summary>On something that leads upwards, not on a flat roof or a cave wall.</summary>
        public bool OnRamp { get; private set; }
        /// <summary>How steep the ground is sideways, for leaning; 0 except on the walls of the ice cave.</summary>
        public float BankTilt { get; private set; }
        /// <summary>How far the rider can steer from the middle here.</summary>
        public float SideLimit => Tuning.HalfWidth + Tuning.BankExtra * _bank;

        // Danger
        public float DangerDistance { get; private set; }
        public float DangerCloseness => 1f - Mathf.Clamp01(DangerDistance / Tuning.DangerNear);

        // Score
        public int Score => (int)_score;
        public int Coins { get; private set; }
        float _coinRest;
        public int Multiplier { get; private set; }
        public int SmallHits { get; private set; }
        public int Tricks { get; private set; }
        public int NearMisses { get; private set; }
        public RunEnd End { get; private set; }
        public bool Over => End != RunEnd.None;
        /// <summary>One second chance per run, and only for a ride that was worth something.</summary>
        public bool CanRevive => Over && !_revived && S >= Tuning.ReviveFrom;

        public float TargetX { get => _targetX; set => _targetX = Mathf.Clamp(value, -SideLimit, SideLimit); }

        /// <summary>The height the kite flies to. It stays there until it is told to go somewhere else.</summary>
        public float TargetH { get => _targetH; set => SetHeight(value); }

        TrackItem _ramp;
        readonly float[] _power = new float[Powers.Count];
        float _safe, _boost, _mud, _bank, _wind;
        bool _hole;
        float _targetH, _overGap;
        int _level;                 // 1 = high enough for a wall, -1 = low enough for an arch
        RideFeel _feel;
        float _targetX, _jumpBuffer, _tuck, _trick, _stumble, _grace, _scrape, _clean, _dangerGoal, _dangerMax;
        double _score;
        int _oldBest;
        bool _bestAnnounced, _tuckOnLand, _glideTrick, _revived;

        public void Reset(int seed, int bestScore = 0, PlaceKind? firstPlace = null, Kit kit = null)
        {
            Kit = kit ?? Kit.Plain;
            _dangerMax = Tuning.DangerMax + Kit.DangerExtra;
            Stats.Reset();
            Weather.Reset(seed);
            _seed = seed;
            _nextBend = 0;
            _woke = Bend = 0f;
            Course.Reset(seed, firstPlace, Kit.Treasure);
            Course.ExtendTo(Tuning.ViewAhead);
            Span = Course.SpanAt(0f);
            _feel = RideFeel.Of(Span.Ride);
            System.Array.Clear(_power, 0, _power.Length);
            OnIce = InWind = _hole = false;
            HasShield = Kit.StartShield;
            _mud = _bank = _wind = BankTilt = 0f;
            _safe = _big = BigCharge = MoveTime = _launchTo = 0f;
            NextMilestone = Milestones.After(0f);
            _boost = TimeScale = 1f;
            _targetH = Tuning.KiteCruise;
            _overGap = 0f;
            _level = 0;
            _glideTrick = _revived = false;
            Events.Clear();
            GroundBelow = 0f;
            S = X = H = SideSpeed = VerticalSpeed = Time = 0f;
            Speed = Tuning.StartSpeed;
            Grounded = true;
            DangerDistance = _dangerGoal = Tuning.DangerStart + Kit.DangerExtra;
            _coinRest = 0f;
            Coins = SmallHits = Tricks = NearMisses = 0;
            Multiplier = 1;
            End = RunEnd.None;
            _score = 0;
            _oldBest = bestScore;
            _bestAnnounced = _tuckOnLand = false;
            _targetX = _tuck = _stumble = _grace = _scrape = _clean = 0f;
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

        public void Give(PowerKind kind)
        {
            if (Over) return;
            if (kind == PowerKind.Shield) HasShield = true;
            else _power[(int)kind] = Kit.SecondsOf(kind);
            if (kind == PowerKind.Rocket) { _tuck = 0f; _tuckOnLand = false; _trick = -1f; }
            Emit(RunEventKind.PowerUp, 0, null, kind);
        }

        /// <summary>Uses a booster at the start of the ride. It was not picked up, so it does not count for goals.</summary>
        public void Boost(BoosterKind kind)
        {
            if (Over) return;
            var power = Boosters.PowerOf(kind);
            if (kind == BoosterKind.Rocket)
            {
                _launchTo = Boosters.LaunchMetres;
                _boost = Tuning.RocketSpeed;
                Course.AddSkyCoins();
            }
            float seconds = kind == BoosterKind.Magnet ? Boosters.MagnetSeconds : kind == BoosterKind.Score ? Boosters.ScoreSeconds : 1f;
            _power[(int)power] = Mathf.Max(_power[(int)power], seconds);
            Emit(RunEventKind.Boosted, 0, null, power);
        }

        /// <summary>The double-tap. False if it is not full yet.</summary>
        public bool UseBig()
        {
            if (Over || !BigReady) return false;
            var who = Kit.Big.Value;
            BigCharge = 0f;
            _big = BigPowers.Of(who).Seconds;
            // The first tap of the two may have started a trick, which nobody wanted.
            if (_trick >= 0f) { _trick = -1f; if (Gliding) _glideTrick = true; }
            if (Floating) { _tuck = 0f; _tuckOnLand = false; }
            if (who == CharacterKind.Max)
            {
                // Given quietly: these were not picked up, so they do not count for goals.
                HasShield = true;
                foreach (var kind in new[] { PowerKind.Magnet, PowerKind.DoubleScore }) _power[(int)kind] = Mathf.Max(_power[(int)kind], _big);
            }
            Emit(RunEventKind.BigUsed);
            return true;
        }

        void TickBig(float dt)
        {
            if (_big <= 0f) return;
            bool smashing = Smashing, floating = Floating;
            _big -= dt;
            if (_big > 0f) return;
            // The bridge over a gap holds until the other side.
            if (smashing && _hole) { _big = 0.02f; return; }
            _big = 0f;
            if (floating) _safe = Mathf.Max(_safe, Tuning.SafeAfterRocket);
            else if (smashing) _safe = Mathf.Max(_safe, Tuning.SafeAfterPower);
            if (Kit.Big == CharacterKind.Luna)
            {
                Tricks++;
                Emit(RunEventKind.TrickDone, AddPoints(Mathf.RoundToInt(BigPowers.SuperTrickPoints * Kit.TrickScale * (1f + Kit.On(Ride).Tricks))));
            }
            Emit(RunEventKind.BigEnded);
        }

        public void Tuck()
        {
            if (Over || ((Flying || Floating) && !Gliding)) return;
            if (Gliding) TargetH = Tuning.KiteLow;
            else if (Grounded) { _tuck = Tuning.TuckTime; Emit(RunEventKind.Tuck); }
            else { VerticalSpeed = Mathf.Min(VerticalSpeed, -Tuning.DiveSpeed); _tuckOnLand = true; Emit(RunEventKind.Dive); }
        }

        public void Trick()
        {
            if (Over || Grounded || _trick >= 0f || IsBig(CharacterKind.Luna)) return;
            if (Floating && !Gliding && _big < Tuning.TrickTime + 0.1f) return;
            if (Flying && _power[(int)PowerKind.Rocket] < Tuning.TrickTime + 0.1f) return;
            if (Gliding)
            {
                // One trick for each rise, and none that could not be finished before landing.
                if (!_glideTrick || S > Span.End - Speed * (Tuning.TrickTime + 0.1f)) return;
                _glideTrick = false;
            }
            // Too close to the ground: the tap does nothing, instead of ending in a fall.
            else if (!Flying && !Floating && SecondsToLand() < Tuning.TrickTime * Tuning.TrickEnough + 0.03f) return;
            _trick = 0f;
            Emit(RunEventKind.TrickStart);
        }

        float SecondsToLand()
        {
            float h = Mathf.Max(0f, H - (float.IsNaN(GroundBelow) ? 0f : GroundBelow));
            return (VerticalSpeed + Mathf.Sqrt(VerticalSpeed * VerticalSpeed + 2f * Tuning.Gravity * h)) / Tuning.Gravity;
        }

        /// <summary>Goes on from the place of the crash. For a moment nothing can hurt, so the obstacle is passed.</summary>
        public bool Revive()
        {
            if (!CanRevive) return false;
            _revived = true;
            End = RunEnd.None;
            _safe = Tuning.SafeAfterRevive;
            _big = 0f;
            _stumble = _tuck = _mud = _clean = _overGap = SideSpeed = 0f;
            _trick = _jumpBuffer = -1f;
            _tuckOnLand = false;
            _targetX = X;
            Multiplier = 1;
            DangerDistance = _dangerGoal = Tuning.DangerStart + Kit.DangerExtra;
            if (!Gliding)
            {
                // A small hop, which also brings the rider out of a gap.
                H = Mathf.Max(H, 0f);
                Grounded = false;
                VerticalSpeed = Tuning.RampLaunch;
            }
            Emit(RunEventKind.Revived);
            return true;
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

        void TickPowers(float dt)
        {
            if (Launching)
            {
                // The launcher counts metres, not seconds.
                bool there = S >= _launchTo;
                _power[(int)PowerKind.Rocket] = there ? dt * 0.5f : 1f;
                if (there) _launchTo = 0f;
            }
            for (int i = 0; i < _power.Length; i++)
            {
                if (_power[i] <= 0f) continue;
                _power[i] -= dt;
                if (_power[i] > 0f) continue;
                var kind = (PowerKind)i;
                // A ghost never becomes solid over a gap.
                if (kind == PowerKind.Ghost && _hole) { _power[i] = 0.02f; continue; }
                _power[i] = 0f;
                if (kind == PowerKind.Rocket) _safe = Tuning.SafeAfterRocket;
                else if (kind == PowerKind.Giant || kind == PowerKind.Ghost) _safe = Mathf.Max(_safe, Tuning.SafeAfterPower);
                Emit(RunEventKind.PowerEnded, 0, null, kind);
            }
            TimeScale = Mathf.MoveTowards(TimeScale, Has(PowerKind.SlowMotion) ? Tuning.SlowScale : 1f, dt * 1.5f);
            _boost = Mathf.MoveTowards(_boost, Launching ? Boosters.LaunchFast : Flying ? Tuning.RocketSpeed : IsBig(CharacterKind.Pip) ? BigPowers.DashSpeed : 1f, dt * 1.4f);
        }

        void SubStep(float dt)
        {
            float real = dt;
            TickPowers(real);
            TickBig(real);
            dt *= TimeScale;
            _safe = Mathf.Max(0f, _safe - dt);
            Time += dt;
            if (!IsBig(CharacterKind.Yuki)) MoveTime += dt;
            _grace = Mathf.Max(0f, _grace - dt);
            _scrape = Mathf.Max(0f, _scrape - dt);
            _stumble = Mathf.Max(0f, _stumble - dt / Tuning.StumbleRecover);
            Speed = Tuning.SpeedAt(S) * Mathf.Lerp(1f, Tuning.StumbleSlow, _stumble) * _boost * (OnIce ? Tuning.IceSpeed : 1f) * (_mud > 0f ? Tuning.MudSlow : 1f) * Mathf.Lerp(1f, Tuning.WindSpeed, _wind) * Weather.SpeedScale;
            float ds = Speed * dt;
            S += ds;
            if (S >= Span.End) EnterNextSpan();

            _mud = Mathf.Max(0f, _mud - dt);
            _bank = Course.BankAmount(S);
            InWind = Gliding && Course.IsWind(S);
            _wind = Mathf.MoveTowards(_wind, InWind ? 1f : 0f, dt * 2.5f);
            OnIce = Grounded && Course.IsIce(S);
            if (Weather.Step(dt, S, Speed, Time, Span, Course)) Emit(RunEventKind.StormComing);
            NoticeAhead();
            Steer(real);        // steering keeps its normal speed in slow motion, which is the point of it
            MoveVertically(dt);
            if (Over) return;
            Touch(dt);
            if (Over) return;
            FeelStrikes();
            UpdateTrick(dt);
            UpdateScore(dt, ds);
            UpdateDanger(dt);
        }

        /// <summary>Tells once about each sudden row and each sharp bend, at the moment the player can see it.</summary>
        void NoticeAhead()
        {
            Bend = Bends.Amount(_seed, S);
            if (S > Bends.StartOf(_seed, _nextBend) - Speed * Tuning.BendWarning) { _nextBend++; Emit(RunEventKind.SharpBend); }
            var rows = Course.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].S > S + 90f) break;
                if (rows[i].WakeS <= _woke || S < rows[i].WakeS) continue;
                _woke = rows[i].WakeS;
                Emit(RunEventKind.Sudden);
            }
        }

        /// <summary>0 at the speed of the start, 1 at top speed.</summary>
        public float Fast => Mathf.InverseLerp(Tuning.StartSpeed, Tuning.TopSpeed, Speed);

        /// <summary>The faster the ride, the further a gust carries the rider.</summary>
        public static float Hardness(float speed) => Mathf.Lerp(1f, Tuning.FastPush, Mathf.InverseLerp(Tuning.StartSpeed, Tuning.TopSpeed, speed));

        void Steer(float dt)
        {
            float max = _feel.SteerSpeed * (Grounded ? 1f : _feel.AirSteer);
            float gain = OnIce ? Tuning.IceGain : _feel.SteerGain, smooth = OnIce ? Tuning.IceSmooth : _feel.SteerSmooth;
            if (Kit.Grip && (OnIce || Ride == RideKind.Tube)) { gain *= Tuning.GripGain; smooth *= Tuning.GripSmooth; max *= Tuning.GripSpeed; }
            float want = Mathf.Clamp((_targetX - X) * gain, -max, max);
            SideSpeed = Mathf.Lerp(SideSpeed, want, 1f - Mathf.Exp(-smooth * dt));
            X += SideSpeed * dt;
            // The wind leans on the rider, but the place the player chose moves only a little.
            // A sharp bend pushes to the outside in the same way; the two never add up.
            float outside = -Bend * Tuning.BendPush * Weather.Open, wind = Weather.Push * Hardness(Speed), push = Mathf.Abs(outside) > Mathf.Abs(wind) ? outside : wind;
            if (push != 0f && !Flying && !Floating) { float carried = push * TimeScale * dt; X += carried; _targetX += carried * Tuning.WindTarget; }
            float limit = SideLimit, edge = Mathf.Abs(X);
            _targetX = Mathf.Clamp(_targetX, -limit, limit);
            BankTilt = Grounded && _bank > 0f && edge > Tuning.BankFrom ? Mathf.Sign(X) * _bank * Mathf.InverseLerp(Tuning.BankFrom, Tuning.BankFrom + 0.8f, edge) : 0f;
            if (edge <= limit) return;
            X = Mathf.Clamp(X, -limit, limit);
            // Only a rider who moves against the bank bounces. Somebody who steers away from it must get away, also in strong wind.
            if (_feel.Bouncy && Mathf.Abs(SideSpeed) > 2f && SideSpeed * X > 0f)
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
            float bank = CourseGenerator.Bank(X, _bank), ground = bank;
            OnRamp = false;
            var items = Course.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.S > S + 40f) break;
                float along = S - (it.S - it.HalfLength);
                float extra = it.Kind == ItemKind.Deck ? 0.05f : 0f;      // no hair-thin cracks between two roofs
                if (along < -extra || along > it.HalfLength * 2f + extra) continue;
                if (it.Kind == ItemKind.Gap && along > 0.3f && along < it.HalfLength * 2f - Tuning.GapEdge) return float.NaN;
                if ((it.Kind == ItemKind.Ramp || it.Kind == ItemKind.Launch || it.Kind == ItemKind.Hill) && Mathf.Abs(X - it.X) < it.HalfWidth + 0.2f)
                {
                    ground = Mathf.Max(ground, bank + it.Top * along / (it.HalfLength * 2f));
                    OnRamp = true;
                    _ramp = it;
                }
                // A roof carries only a rider who is already up there.
                else if (it.Kind == ItemKind.Deck && !it.Smashed && H > it.Top - 0.5f && Mathf.Abs(X - it.X) < it.HalfWidth + 0.2f)
                {
                    ground = Mathf.Max(ground, it.Top);
                    _ramp = it;
                }
            }
            return ground;
        }

        void MoveVertically(float dt)
        {
            if (Gliding) { Glide(dt); return; }
            _jumpBuffer -= dt;
            if (_tuck > 0f)
            {
                _tuck -= dt;
                // Swiped early: stay down until the bar is behind.
                if (_tuck <= 0f && Grounded && LowBarNear()) _tuck = 0.03f;
            }
            float ground = GroundHeight();
            bool hole = _hole = float.IsNaN(ground);
            GroundBelow = ground;
            if (Flying || Floating)
            {
                const float w = 6f;
                Grounded = false;
                _jumpBuffer = -1f;
                VerticalSpeed += (((Flying ? Tuning.RocketHeight : IsBig(CharacterKind.Luna) ? BigPowers.SuperHeight : BigPowers.FloatHeight) - H) * w * w - 2f * w * VerticalSpeed) * dt;
                H += VerticalSpeed * dt;
                return;
            }
            if (hole && (Has(PowerKind.Ghost) || Smashing)) { hole = false; ground = 0f; }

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
                    VerticalSpeed = !top ? 0f : _ramp.Kind == ItemKind.Launch ? Tuning.LaunchSpeed : _ramp.Kind == ItemKind.Deck ? 5f : Tuning.RampLaunch;
                    if (top) Emit(RunEventKind.RampLaunch);
                }
                else if (hole)
                {
                    if (_overGap < Tuning.LateJump) return;
                    Fall();
                    return;
                }
                else { H = ground; return; }
            }

            VerticalSpeed -= Tuning.Gravity * (VerticalSpeed < 0f && !_tuckOnLand ? Kit.FallScale : 1f) * dt;
            H += VerticalSpeed * dt;
            if (hole)
            {
                if (H < -0.35f) Fall();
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
                    if (TrickProgress >= Tuning.TrickEnough) FinishTrick();
                    else
                    {
                        _trick = -1f;
                        Emit(RunEventKind.TrickFailed);
                        SmallHit(null);
                    }
                }
                if (_tuckOnLand) { _tuck = Tuning.TuckTime * 0.6f; _tuckOnLand = false; }
            }
        }

        bool LowBarNear()
        {
            var items = Course.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.S > S + 40f) break;
                if (it.Kind == ItemKind.LowBar && !it.Used && it.S - S < Speed * Tuning.TuckHold && S - it.S < it.HalfLength + Tuning.HitBar) return true;
            }
            return false;
        }

        /// <summary>Into the gap, unless a shield throws the rider back out.</summary>
        void Fall()
        {
            if (!Rescued()) { Finish(RunEnd.Fell); return; }
            H = 0f;
            Grounded = false;
            _overGap = 0f;
            VerticalSpeed = Tuning.RampLaunch;
        }

        bool Rescued()
        {
            if (_safe > 0f || Smashing) return true;
            if (!HasShield) return false;
            HasShield = false;
            _safe = Kit.SafeAfterRescue;
            Emit(RunEventKind.Rescue, 0, null, PowerKind.Shield);
            return true;
        }

        void Smash(TrackItem it, int points)
        {
            it.Used = it.Smashed = true;
            Emit(RunEventKind.Smash, points > 0 ? AddPoints(points) : 0, it);
        }

        void Touch(float dt)
        {
            var items = Course.Items;
            float height = Tucked ? Tuning.TuckHeight : Tuning.StandHeight;
            // Height above the ground right here, which is not flat inside the ice cave.
            float rise = H - CourseGenerator.Bank(X, _bank);
            bool giant = Has(PowerKind.Giant), smash = giant || Smashing, storm = IsBig(CharacterKind.Bolt), pull = Has(PowerKind.Magnet) || Flying || IsBig(CharacterKind.Coco), untouchable = Flying || Floating || _safe > 0f || Has(PowerKind.Ghost);
            float halfWidth = Tuning.RiderHalfWidth + (giant ? Tuning.GiantReach : 0f), pulling = 1f - Mathf.Exp(-9f * dt);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.S > S + 40f) break;
                if (it.Used || it.Passed || it.Kind == ItemKind.Gap || it.Kind == ItemKind.Ramp || it.Kind == ItemKind.Launch || it.Kind == ItemKind.Hill || it.Kind == ItemKind.Hoop) continue;

                float reach = it.HalfLength + (!it.IsObstacle ? Tuning.RiderHalfLength : it.Kind == ItemKind.LowBar ? Tuning.HitBar : Tuning.HitFront);
                float ds = S - it.S;
                bool near = Kit.Reach && ds > -5f && Mathf.Abs(X - it.X) < Tuning.ReachWidth;
                if ((pull || near) && it.Kind == ItemKind.Coin && ds > -14f)
                {
                    it.X = Mathf.Lerp(it.X, X, pulling);
                    it.H = Mathf.Lerp(it.H, rise + 0.75f, pulling);
                }
                // Lightning brings every coin in sight to the rider.
                if (storm && it.Kind == ItemKind.Coin && ds > -BigPowers.PullFrom && ds < 0f)
                {
                    it.S -= Mathf.Min(BigPowers.PullSpeed * dt, -ds);
                    ds = S - it.S;
                    float line = Mathf.Clamp01(1f + ds / BigPowers.PullFrom) * pulling;
                    it.X = Mathf.Lerp(it.X, X, line);
                    it.H = Mathf.Lerp(it.H, rise + 0.75f, line);
                }
                if (ds < -reach) continue;
                float dx = X - it.XAt(MoveTime);
                float overlap = it.HalfWidth + halfWidth - (it.IsObstacle && !smash ? Tuning.HitSide : 0f) - Mathf.Abs(dx);

                if (ds > reach)
                {
                    it.Passed = true;
                    if ((it.Kind == ItemKind.Block || it.Kind == ItemKind.Moving) && overlap > -Tuning.NearMissGap && rise < it.Top)
                    {
                        NearMisses++;
                        Emit(RunEventKind.NearMiss, AddPoints(Tuning.NearMissPoints), it);
                    }
                    continue;
                }
                if (overlap <= 0f) continue;

                if (it.Kind == ItemKind.Coin || it.Kind == ItemKind.Orb || it.Kind == ItemKind.Power)
                {
                    float reachH = Gliding || giant ? 1.7f : it.Kind == ItemKind.Coin ? 1f : 1.4f;
                    if (Mathf.Abs(rise + height * 0.5f - it.H) > reachH) continue;
                    it.Used = true;
                    if (it.Kind == ItemKind.Coin)
                    {
                        Coins += it.Coins;
                        if (IsBig(CharacterKind.Zuri)) { int more = it.Coins * (BigPowers.GoldTimes - 1); Coins += more; Stats.Add(StatKind.Coins, more); }
                        // The bonus of the ride adds up until it is a whole coin.
                        _coinRest += it.Coins * Kit.On(Ride).Coins;
                        int extra = (int)(_coinRest + 0.0001f);
                        if (extra > 0) { _coinRest -= extra; Coins += extra; Stats.Add(StatKind.Coins, extra); }
                        Emit(RunEventKind.Coin, AddPoints(Tuning.CoinPoints * it.Coins), it);
                        if (Kit.Big.HasValue && !BigOn && BigCharge < 1f)
                        {
                            BigCharge = Mathf.Min(1f, BigCharge + (it.Coins + 0.001f) / BigPowers.Coins);
                            if (BigReady) Emit(RunEventKind.BigReady);
                        }
                    }
                    else if (it.Kind == ItemKind.Power) Give((PowerKind)it.Variant);
                    else { _dangerGoal = Mathf.Min(_dangerMax, _dangerGoal + Tuning.DangerOrb); Emit(RunEventKind.Orb, 0, it); }
                    continue;
                }

                if (it.Kind == ItemKind.Bouncer)
                {
                    if (rise > 0.6f || Flying || Floating || Smashing) continue;
                    it.Passed = true;
                    Grounded = false;
                    _tuck = 0f;
                    VerticalSpeed = Tuning.BounceSpeed;
                    Emit(RunEventKind.RampLaunch, 0, it);
                    continue;
                }
                if (rise >= it.Top - (it.Kind == ItemKind.Deck ? 0.3f : 0f) || rise + height <= it.Bottom) continue;
                if (it.Kind == ItemKind.Mud)
                {
                    if (untouchable || smash) continue;
                    if (_mud <= 0f) { if (!DangerFrozen) _dangerGoal -= Tuning.MudDanger; Emit(RunEventKind.Mud, 0, it); }
                    _mud = 0.12f;
                    continue;
                }

                if (untouchable && !Smashing) { it.Passed = true; continue; }
                if (smash) { Smash(it, Tuning.SmashPoints); continue; }
                bool longWall = it.Kind == ItemKind.Rail || it.Kind == ItemKind.Deck;
                if (it.IsBig && overlap > _feel.ClipDepth && !(longWall && _scrape > 0f))
                {
                    if (Rescued()) { Smash(it, 0); untouchable = true; continue; }
                    it.Used = true;
                    Finish(RunEnd.Crashed, it);
                    return;
                }

                it.Used = true;
                if (it.IsBig)
                {
                    // A side scrape: bounce off instead of ending the run.
                    float away = dx >= 0f ? 1f : -1f, into = -SideSpeed * away;
                    SideSpeed = away * (_feel.Bouncy ? 8.5f : 6f);
                    TargetX = X + away * (_feel.Bouncy ? 1.1f : 0.7f);
                    if (longWall) _scrape = Tuning.ScrapeSeconds;
                    // Rubber does not mind a scrape, and nobody minds the lightest touch.
                    if (_feel.Bouncy || (overlap <= Tuning.GrazeDepth && into < Tuning.GrazeSpeed)) { Emit(RunEventKind.Bounce, 0, it); continue; }
                }
                SmallHit(it);
            }

            // Items are in rough order along the slope, so old ones are cleared from the front.
            int drop = 0;
            while (drop < items.Count && items[drop].S + items[drop].HalfLength < S - Tuning.KeepBehind) drop++;
            if (drop > 0) items.RemoveRange(0, drop);
        }

        /// <summary>A strike costs as much as a small hit and never ends the run by itself.</summary>
        void FeelStrikes()
        {
            var strikes = Weather.Strikes;
            for (int i = 0; i < strikes.Count; i++)
            {
                var k = strikes[i];
                if (Time < k.Lands) continue;
                if (!k.Landed) { k.Landed = true; Emit(RunEventKind.StrikeLanded); }
                if (k.Gone || Time > k.Lands + Tuning.StrikeBurns) continue;
                if (Mathf.Abs(S - k.S) > Tuning.StrikeRadius || Mathf.Abs(X - k.X) > Tuning.StrikeRadius || (!Gliding && H > 2f)) continue;
                k.Gone = true;
                if (Flying || Floating || _safe > 0f || Has(PowerKind.Ghost) || Has(PowerKind.Giant)) continue;
                SmallHit(null);
            }
        }

        void SmallHit(TrackItem item)
        {
            if (_grace > 0f || Smashing) return;
            _grace = Tuning.HitGrace;
            _stumble = 1f;
            _clean = 0f;
            Multiplier = 1;
            SmallHits++;
            if (!DangerFrozen) _dangerGoal -= Tuning.DangerHit;
            Emit(RunEventKind.SmallHit, 0, item);
        }

        void UpdateTrick(float dt)
        {
            if (_trick < 0f) return;
            _trick += dt;
            if (_trick >= Tuning.TrickTime) FinishTrick();
        }

        void FinishTrick()
        {
            _trick = -1f;
            Tricks++;
            Emit(RunEventKind.TrickDone, AddPoints(Mathf.RoundToInt(Tuning.TrickPoints * Kit.TrickScale * (1f + Kit.On(Ride).Tricks))));
        }

        int AddPoints(int points)
        {
            points = Mathf.RoundToInt(points * Multiplier * (Has(PowerKind.DoubleScore) ? 2 : 1) * Kit.ScoreScale * (1f + Kit.On(Ride).Score));
            _score += points;
            return points;
        }

        void UpdateScore(float dt, float ds)
        {
            _score += ds * Multiplier * (Has(PowerKind.DoubleScore) ? 2 : 1) * Kit.ScoreScale * (1f + Kit.On(Ride).Score);
            if (S >= NextMilestone)
            {
                Emit(RunEventKind.Milestone, AddPoints(Milestones.PointsAt(NextMilestone)));
                NextMilestone = Milestones.After(NextMilestone);
            }
            Stats.Move(Span.Place, Gliding, ds, Score);
            _clean += dt;
            int m = Mathf.Min(Tuning.MultiplierMax, 1 + (int)(_clean / Tuning.MultiplierStep));
            if (m > Multiplier) { Multiplier = m; Emit(RunEventKind.MultiplierUp); }
            if (!_bestAnnounced && _oldBest > 0 && Score > _oldBest) { _bestAnnounced = true; Emit(RunEventKind.NewBest); }
        }

        void UpdateDanger(float dt)
        {
            // Frozen or outrun, the danger falls far behind.
            if (DangerFrozen || Flying) _dangerGoal = _dangerMax;
            if (_clean > Tuning.DangerCleanDelay)
            {
                float rate = Mathf.Lerp(Tuning.DangerRecoverEasy, Tuning.DangerRecoverHard, Tuning.DifficultyAt(S));
                _dangerGoal = Mathf.Min(_dangerMax, _dangerGoal + rate * dt);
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

        void Emit(RunEventKind kind, int points = 0, TrackItem item = null, PowerKind power = default)
        {
            Events.Add(new RunEvent { Kind = kind, Points = points, Item = item, Power = power });
            switch (kind)
            {
                case RunEventKind.Coin: Stats.Add(StatKind.Coins, item.Coins); if (item.Coins > 1) Stats.Add(StatKind.Gems); break;
                case RunEventKind.Jump: Stats.Add(StatKind.Jumps); break;
                case RunEventKind.TrickDone: Stats.Add(StatKind.Tricks); break;
                case RunEventKind.NearMiss: Stats.Add(StatKind.NearMisses); break;
                case RunEventKind.Orb: Stats.Add(StatKind.Orbs); break;
                case RunEventKind.PowerUp: Stats.Add(StatKind.Powers); break;
                case RunEventKind.SmallHit: Stats.Hit(); break;
            }
        }
    }
}
