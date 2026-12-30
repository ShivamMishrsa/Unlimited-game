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
        public const float TopSpeed = 32f;
        public const float SpeedDistance = 2200f;     // bigger = speeds up more slowly
        public const float StumbleSlow = 0.75f;
        public const float StumbleRecover = 0.8f;     // seconds to get back to full speed

        // Steering
        public const float SteerSpeed = 10f;
        public const float SteerGain = 12f;
        public const float SteerSmooth = 14f;
        public const float AirSteer = 0.7f;

        // Jump and tuck
        public const float Gravity = 26f;
        public const float JumpSpeed = 9.9f;
        public const float DiveSpeed = 22f;
        public const float JumpBuffer = 0.14f;
        public const float TuckTime = 0.8f;
        public const float StandHeight = 1.5f;
        public const float TuckHeight = 0.7f;
        public const float RampLength = 4.5f;
        public const float RampHeight = 1.1f;
        public const float RampLaunch = 11f;
        public const float TrickTime = 0.5f;

        // Rider hit box
        public const float RiderHalfWidth = 0.38f;
        public const float RiderHalfLength = 0.5f;
        public const float ClipDepth = 0.28f;         // a side scrape thinner than this is only a small hit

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
        public const float HitGrace = 0.8f;

        // Score
        public const float MultiplierStep = 10f;      // clean seconds for each extra multiplier
        public const int MultiplierMax = 5;
        public const int CoinPoints = 10;
        public const int NearMissPoints = 25;
        public const int TrickPoints = 100;
        public const float NearMissGap = 0.55f;

        public static float JumpAirTime => 2f * JumpSpeed / Gravity;

        /// <summary>Cruising speed depends only on distance, so obstacles can be spaced for it in advance.</summary>
        public static float SpeedAt(float s) =>
            StartSpeed + (TopSpeed - StartSpeed) * (1f - Mathf.Exp(-Mathf.Max(0f, s) / SpeedDistance));

        public static float DifficultyAt(float s) => Mathf.Clamp01(s / 3000f);
    }
}
