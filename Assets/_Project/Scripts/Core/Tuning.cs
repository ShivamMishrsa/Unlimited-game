using UnityEngine;

namespace Slidventure.Core
{
    /// <summary>Every number that decides how the ride feels. Distances in metres, times in seconds.</summary>
    public static class Tuning
    {
        // Track
        public const float HalfWidth = 4.6f;          // how far the rider can steer from the centre
        public const float ViewAhead = 230f;
        public const float KeepBehind = 40f;

        // Speed
        public const float StartSpeed = 14f;
        public const float TopSpeed = 34f;
        public const float SpeedDistance = 1700f;     // bigger = speeds up more slowly
        public const float StumbleSlow = 0.75f;
        public const float StumbleRecover = 0.8f;     // seconds to get back to full speed

        // Jump and tuck (steering and jumping per ride are in RideFeel)
        public const float Gravity = 26f;
        public const float DiveSpeed = 22f;
        public const float JumpBuffer = 0.25f;          // a swipe this early still counts
        public const float LateJump = 0.13f;           // a jump this late, already over the gap, still counts
        public const float TuckTime = 1f;
        public const float TuckHold = 0.45f;          // a tuck does not end this close to a low bar
        public const float TrickEnough = 0.6f;        // landing with this much of a trick done still counts
        public const float GapEdge = 0.9f;            // landing this close to the far side of a gap still counts
        public const float StandHeight = 1.5f;
        public const float TuckHeight = 0.7f;
        public const float RampLength = 4.5f;
        public const float RampHeight = 1.1f;
        public const float RampLaunch = 11f;
        public const float TrickTime = 0.5f;

        // Places and the launches between them
        public const float PlaceSeconds = 40f;        // how long one place lasts
        public const float FirstPlaceSeconds = 28f;   // the first one is shorter, so a second one is seen within a minute
        public const float GlideSeconds = 12f;
        public const float MesaSeconds = 9f;          // sliding between two glides
        public const float LaunchLength = 6.4f;
        public const float LaunchHeight = 1.6f;
        public const float LaunchSpeed = 12.5f;

        // Kite. Heights are of the rider's feet above the track line.
        public const float KiteCruise = 2.7f;
        public const float KiteHigh = 5.1f;
        public const float KiteLow = 0.6f;
        public const float KiteSpring = 12f;
        public const float ArchBottom = 3.6f;        // dive under it
        public const float WallTop = 3.5f;            // rise over it

        // Rider hit box
        public const float RiderHalfWidth = 0.32f;
        public const float RiderHalfLength = 0.5f;
        // Obstacles are kinder than they look, things to collect are not.
        public const float HitSide = 0.08f;           // this much of the rider never touches an obstacle
        public const float HitFront = 0.35f;          // half length of the rider for obstacles
        public const float HitBar = 0.05f;            // and for low bars, so a late swipe still works
        public const float GrazeDepth = 0.12f;        // touching less than this is only a push
        public const float GrazeSpeed = 5f;           // unless the rider steers hard into it
        public const float ScrapeSeconds = 0.4f;      // after touching a long wall, its next pieces cannot end the run
        public const float WindTarget = 0.35f;        // how much the wind moves the place the player chose

        // Power-ups
        public const float PowerFirst = 60f;          // metres before the first one
        public const float PowerEvery = 13f;          // seconds between two, at least
        public const float PowerExtra = 7f;           // and up to this much more
        public const float RocketSpeed = 1.6f;
        public const float RocketHeight = 3.6f;
        public const float SlowScale = 0.6f;
        public const float GiantReach = 0.55f;        // extra half width
        public const float SafeAfterRocket = 1.7f;    // nothing can hurt while landing
        public const float SafeAfterPower = 0.8f;
        public const float SafeAfterRevive = 2.5f;
        public const float ReviveFrom = 100f;         // shorter runs are quicker to start again
        public const int SmashPoints = 50;

        // Frozen lakes and tunnels
        public const float IceSpeed = 1.12f;
        public const float IceGain = 6f, IceSmooth = 7f;
        public const float TunnelRail = 1.55f;        // from the middle of the tunnel to the middle of its wall
        public const int GemCoins = 3;

        // Powers of the characters
        public const float GripGain = 1.4f, GripSmooth = 2.4f, GripSpeed = 1.3f;
        public const float ReachWidth = 2.4f;         // coins this far to the side come by themselves

        // Special features of the other worlds
        public const float HillLength = 9f, HillHeight = 1.3f;      // dunes and waterfalls: a jump across the whole slope
        public const float DeckTop = 1.6f, DeckHalfWidth = 1.7f;    // rooftops
        public const float MudSlow = 0.62f, MudDanger = 2f;
        public const float BounceSpeed = 12f;
        public const float WindSpeed = 1.25f;
        public const float BankFrom = 3.4f, BankMid = 5.6f, BankMidHeight = 1.5f, BankSlope = 0.95f;
        public const float BankExtra = 1.3f;                         // how much further the walls of the cave let the rider go

        // Weather
        public const float WeatherFirst = 200f;       // no storm before this distance
        public const float WeatherWarning = 2.4f;     // seconds between the first signs and the storm
        public const float WeatherSeconds = 9.5f;
        public const float StrikeWarning = 1.9f;      // how long a mark is seen before something lands on it
        public const float StrikeBurns = 0.45f;       // it can still hurt this long after landing
        public const float StrikeRadius = 1.05f;

        // Sudden obstacles: nothing is seen until the rider is this many seconds away
        public const float SuddenFrom = 260f;         // none before this distance
        public const float SuddenEasy = 1.5f, SuddenHard = 1f;
        public const float SuddenArrives = 0.45f;     // seconds until it lies in the way
        public const float SuddenOften = 0.15f, SuddenVeryOften = 0.6f;

        // Sharp bends push the rider to the outside
        public const float BendPush = 2.6f;
        public const float FastPush = 1.45f;          // gusts push this much harder at top speed
        public const float BendWarning = 1f;          // seconds before the bend

        // Danger
        public const float DangerStart = 17f;         // two early hits are survivable, a third is not
        public const float DangerNear = 14f;          // closer than this it can be seen on screen
        public const float DangerMax = 24f;
        public const float DangerHit = 8f;
        public const float DangerOrb = 8f;
        public const float DangerCleanDelay = 2.5f;
        public const float DangerRecoverEasy = 0.9f;
        public const float DangerRecoverHard = 0.5f;
        public const float DangerFollow = 3.2f;       // how quickly the danger moves to its new distance
        public const float HitGrace = 1.1f;

        // Score
        public const float MultiplierStep = 10f;      // clean seconds for each extra multiplier
        public const int MultiplierMax = 5;
        public const int CoinPoints = 10;
        public const int NearMissPoints = 25;
        public const int TrickPoints = 100;
        public const float NearMissGap = 0.55f;

        /// <summary>Cruising speed depends only on distance, so obstacles can be spaced for it in advance.</summary>
        public static float SpeedAt(float s) =>
            StartSpeed + (TopSpeed - StartSpeed) * (1f - Mathf.Exp(-Mathf.Max(0f, s) / SpeedDistance));

        public static float DifficultyAt(float s) => Mathf.Clamp01(s / 2200f);

        /// <summary>How many of the possible lines of coins are really there. Long rides are for the score, not for getting rich.</summary>
        public static float CoinShareAt(float s) => Mathf.Lerp(1f, 0.4f, Mathf.InverseLerp(300f, 1800f, s));
    }
}
