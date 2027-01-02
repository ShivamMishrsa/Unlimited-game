using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>
    /// The waves of the rivers. The shader lifts the water with the same numbers (RiverWave in Slide.hlsl), so the ride
    /// and everything that floats goes up and down with the water that is drawn. Only to look at: the rules stay flat.
    /// </summary>
    public static class Waves
    {
        // The pieces of the slope are 40 m long, so every wave has to fit into 40 m.
        const float Part = Mathf.PI * 2f / 40f;
        const float Calm = 0.16f, Stormy = 0.27f;

        static readonly int Id = Shader.PropertyToID("_SlideWave");

        /// <summary>How high the biggest waves are now, in metres.</summary>
        public static float High { get; private set; } = Calm;
        /// <summary>What the shader knows.</summary>
        public static Vector4 Now { get; private set; }
        static float _time;

        public static bool IsRiver(PlaceKind place) => place == PlaceKind.Town || place == PlaceKind.Jungle;

        public static void Follow(float storm)
        {
            High = Mathf.Lerp(Calm, Stormy, storm);
            _time = Time.time % 3600f;
            Shader.SetGlobalVector(Id, Now = new Vector4(High, _time, 0f, 0f));
        }

        /// <summary>From 0 to 1: flat at the ends of a river and at the edge of a waterfall.</summary>
        public static float Amount(CourseGenerator course, float s)
        {
            var span = course.SpanAt(s);
            if (!IsRiver(span.Place) || span.Ride == RideKind.Kite) return 0f;
            float k = Mathf.Clamp01(Mathf.Min(s - span.Start, span.End - s) / 12f);
            var items = course.Items;
            for (int i = 0; i < items.Count && k > 0f; i++)
            {
                var it = items[i];
                if (it.Kind == ItemKind.Gap) k = Mathf.Min(k, Mathf.Clamp01((Mathf.Abs(s - it.S) - it.HalfLength) / 4f));
                if (it.S > s + 60f) break;
            }
            return k * (span.Place == PlaceKind.Jungle ? 1f : 0.8f);
        }

        /// <summary>The height of the water, in metres above or below the still river.</summary>
        public static float Height(float amount, float x, float s)
        {
            if (amount <= 0f) return 0f;
            float a = 5f * Part * s + 0.25f * x - 2.6f * _time, b = 8f * Part * s - 0.6f * x - 3.7f * _time, c = 3f * Part * s + 0.8f * x - 1.9f * _time;
            float side = Mathf.Clamp01((5.6f - Mathf.Abs(x)) / 1.6f);
            return High * amount * side * side * (3f - 2f * side) * (0.48f * Mathf.Sin(a) + 0.24f * Mathf.Sin(b) + 0.28f * Mathf.Sin(c));
        }

        public static float At(CourseGenerator course, float x, float s) => Height(Amount(course, s), x, s);
    }
}
