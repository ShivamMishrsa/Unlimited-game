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
    }
}
