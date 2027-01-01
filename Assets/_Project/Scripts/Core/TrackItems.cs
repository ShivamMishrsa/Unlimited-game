using UnityEngine;

namespace Slidventure.Core
{
    public enum ItemKind { Bump, Block, LowBar, Wall, Rail, Deck, Gap, Moving, Ramp, Launch, Hill, Mud, Bouncer, Hoop, Coin, Orb, Power }

    /// <summary>Anything placed on the slope, in track space.</summary>
    public sealed class TrackItem
    {
        public ItemKind Kind;
        public PlaceKind Place;
        public RideKind Ride;
        public float S, X, H;               // centre; H is only used by things to collect
        public float HalfWidth, HalfLength;
        public float Bottom, Top;
        public int Variant;
        public float SweepCentre, SweepHalf, SweepRate, SweepPhase;   // moving obstacles only
        public bool Used, Passed;
        public bool Smashed;                // broken by the giant or the shield, so no longer shown
        /// <summary>A sudden obstacle: it starts to move into the way at WakeS and is there WakeLength metres later. 0 = always there.</summary>
        public float WakeS, WakeLength;
        public float FromX;                 // where a thing that rolls in starts
        public bool IsSudden => WakeLength > 0f;
        /// <summary>0 = not seen yet, 1 = in place. Long before the rider reaches it, so the rules only need to know the end.</summary>
        public float Arrived(float riderS) => WakeLength <= 0f ? 1f : Mathf.Clamp01((riderS - WakeS) / WakeLength);
        public int Coins = 1;               // what a coin is worth; gems are worth more

        public float XAt(float time) =>
            Kind == ItemKind.Moving ? SweepCentre + SweepHalf * Mathf.Sin(SweepRate * time + SweepPhase) : X;

        public bool IsBig => Kind == ItemKind.Block || Kind == ItemKind.LowBar || Kind == ItemKind.Wall || Kind == ItemKind.Rail || Kind == ItemKind.Deck || Kind == ItemKind.Moving;
        public bool IsObstacle => Kind <= ItemKind.Moving;
    }

    public enum RowKind { Blocks, Bumps, LowBar, Wall, Gap, RampGap, Moving, Calm, Launch, Tunnel, Hill, Deck }

    /// <summary>One line of obstacles and the path through it that is guaranteed to be clear.</summary>
    public struct Row
    {
        public RowKind Kind;
        public float S, SafeX, HalfLength;
        public float WakeS;                 // where a sudden row is seen for the first time; 0 = always visible
    }
}
