namespace Slidventure.Core
{
    public enum RideKind { Sled, Tube, Kite }

    /// <summary>The nine worlds: three for the sled, three for the tube, three for the kite.</summary>
    public enum PlaceKind { Snow, Dunes, Volcano, Town, Jungle, IceCave, Canyon, Sky, City }

    public static class Places
    {
        public const int Count = 9;
        public static RideKind RideOf(PlaceKind place) => (RideKind)((int)place / 3);
        public static bool IsAir(PlaceKind place) => RideOf(place) == RideKind.Kite;
    }

    /// <summary>A stretch of track with one ride and one place. A new stretch always starts with a safe part.</summary>
    public sealed class Span
    {
        public float Start, End;
        public RideKind Ride;
        public PlaceKind Place;
        public bool NewPlace;       // false when a kite world only switches between gliding and sliding
    }

    /// <summary>How one ride handles.</summary>
    public readonly struct RideFeel
    {
        public readonly float SteerSpeed, SteerGain, SteerSmooth, AirSteer, JumpSpeed, ClipDepth;
        public readonly bool Bouncy;

        RideFeel(float speed, float gain, float smooth, float air, float jump, float clip, bool bouncy)
        {
            SteerSpeed = speed; SteerGain = gain; SteerSmooth = smooth; AirSteer = air; JumpSpeed = jump; ClipDepth = clip; Bouncy = bouncy;
        }

        // Quick and sharp.
        static readonly RideFeel Sled = new RideFeel(12f, 13f, 18f, 0.85f, 9.9f, 0.28f, false);
        // Slippery: slow to answer, slides a little too far, and bounces off things.
        static readonly RideFeel Tube = new RideFeel(12f, 7f, 7f, 0.9f, 9.4f, 0.45f, true);
        // Follows the finger in both directions, a little softer than the sled.
        static readonly RideFeel Kite = new RideFeel(12f, 9f, 14f, 1f, 0f, 0.28f, false);

        public static RideFeel Of(RideKind ride) => ride == RideKind.Tube ? Tube : ride == RideKind.Kite ? Kite : Sled;

        public float JumpAirTime => 2f * JumpSpeed / Tuning.Gravity;
    }
}
