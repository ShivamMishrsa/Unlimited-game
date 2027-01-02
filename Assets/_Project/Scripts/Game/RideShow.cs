using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>What a special ride leaves behind: ribbons of colour, fire, or dust that glitters.</summary>
    public sealed class RideShow : MonoBehaviour
    {
        sealed class Look
        {
            public int[] Ribbons = { };
            public float Wide = 0.1f, Spread = 0.5f;    // of one ribbon, and from the first to the last
            public int[] Dust = { };
            public float DustRate;
            public float Fire;                          // flames in a second
            public int Glow = -1;
        }

        static readonly int[] Bow = { 0xFF4B4B, 0xFF9A2E, 0xFFE03A, 0x4BD865, 0x3FA8FF, 0xA45CFF };
        static readonly int[] Gold = { 0xFFD24A, 0xFFF0B0, 0xFFB21E };
        static readonly Look Nothing = new Look(), Rainbow = new Look { Ribbons = Bow, Wide = 0.075f, Spread = 0.4f };

        // In the order of Skins.Special.
        static readonly Look[][] Special =
        {
            new[]
            {
                new Look { Ribbons = new[] { 0xFF3B30, 0xFFFFFF, 0xFF3B30 }, Wide = 0.07f, Spread = 0.3f },
                new Look { Ribbons = new[] { 0x3FC8FF, 0x3FC8FF }, Wide = 0.1f, Spread = 0.5f, Dust = new[] { 0xBDEBFF, 0xFFFFFF }, DustRate = 14f },
                new Look { Fire = 34f, Glow = 0xFF8A2A },
                new Look { Fire = 80f, Glow = 0xFFA030, Ribbons = new[] { 0xFF8A2A }, Wide = 0.26f, Spread = 0f },
                new Look { Ribbons = new[] { 0xFFE24A, 0xFFF6B8, 0xFFE24A }, Wide = 0.1f, Spread = 0.34f, Dust = new[] { 0xFFE24A }, DustRate = 8f },
                new Look { Ribbons = new[] { 0xFFC93A, 0xFFF3C0, 0xFFC93A }, Wide = 0.09f, Spread = 0.6f, Dust = Gold, DustRate = 46f, Glow = 0xFFC93A },
            },
            new[]
            {
                new Look { Dust = new[] { 0xFFFFFF, 0xFFE77A, 0xBDEBFF }, DustRate = 22f },
                new Look { Dust = new[] { 0xFF6FB0, 0xFFE24A, 0x5FD8FF, 0x8CF08C, 0xFFFFFF }, DustRate = 34f },
                new Look { Ribbons = new[] { 0x2E7FE0, 0x9AD8FF, 0x2E7FE0 }, Wide = 0.13f, Spread = 0.7f },
                new Look { Ribbons = new[] { 0x37C871, 0xB6F5C0, 0x37C871 }, Wide = 0.12f, Spread = 0.6f, Dust = new[] { 0xB6F5C0, 0xFFFFFF }, DustRate = 14f },
                new Look { Ribbons = Bow, Wide = 0.13f, Spread = 0.65f, Dust = new[] { 0xFFFFFF, 0xFFB8E8, 0xB8E0FF }, DustRate = 30f, Glow = 0xFFA0E8 },
            },
            new[]
            {
                new Look { Ribbons = new[] { 0xFFFFFF, 0xFFD27A, 0xFFFFFF }, Wide = 0.06f, Spread = 1.3f },
                new Look { Ribbons = new[] { 0x7FC8FF, 0x7FC8FF }, Wide = 0.06f, Spread = 1f, Dust = new[] { 0xFFFFFF }, DustRate = 8f },
                new Look { Fire = 46f, Glow = 0xFF6A1E },
                new Look { Ribbons = new[] { 0xFF7AD0, 0x9A7BFF, 0x5FD8FF }, Wide = 0.08f, Spread = 0.8f, Dust = new[] { 0xFF9AE0, 0xB79BFF, 0x8CEBFF, 0xFFF0A0 }, DustRate = 46f, Glow = 0xE08AFF },
                new Look { Ribbons = new[] { 0xFF4A1E, 0xFFC93A, 0xFFF0B0, 0xFFC93A, 0xFF4A1E }, Wide = 0.11f, Spread = 0.8f, Fire = 60f, Glow = 0xFF8A2A },
            },
        };

        static Look Of(RideKind ride, int skin) => skin >= Skins.Colours ? Special[(int)ride][skin - Skins.Colours] : skin == Skins.Prize ? Rainbow : Nothing;

        readonly TrailRenderer[] _ribbons = new TrailRenderer[6];
        Look _look = Nothing;
        RideKind _ride;
        int _skin = -1;
        float _fireDebt, _dustDebt;

        public void Init(Material strip)
        {
            for (int i = 0; i < _ribbons.Length; i++)
            {
                var go = new GameObject("Ribbon");
                go.transform.SetParent(transform, false);
                var t = _ribbons[i] = go.AddComponent<TrailRenderer>();
                t.sharedMaterial = strip;
                t.alignment = LineAlignment.View;
                t.minVertexDistance = 0.3f;
                t.widthCurve = new AnimationCurve(new Keyframe(0, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1, 0f));
                t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                t.emitting = false;
                go.SetActive(false);
            }
        }

        void Set(RideKind ride, int skin)
        {
            if (_ride == ride && _skin == skin) return;
            _ride = ride; _skin = skin;
            _look = Of(ride, skin);
            int n = _look.Ribbons.Length;
            for (int i = 0; i < _ribbons.Length; i++)
            {
                var t = _ribbons[i];
                t.Clear();
                t.gameObject.SetActive(i < n);
                if (i >= n) continue;
                float x = n == 1 ? 0f : (i / (n - 1f) - 0.5f) * 2f * _look.Spread * 0.5f;
                t.transform.localPosition = ride == RideKind.Kite ? new Vector3(x, 0.3f, -1f) : new Vector3(x, ride == RideKind.Tube ? 0.3f : 0.24f, -0.75f);
                t.widthMultiplier = _look.Wide;
                t.time = ride == RideKind.Kite ? 0.75f : 0.5f;
                Color c = Models.C(_look.Ribbons[i]);
                c.a = 0.9f; t.startColor = c;
                c.a = 0f; t.endColor = c;
            }
        }

        /// <param name="on">Riding, and not waiting or crashed.</param>
        /// <param name="shop">Shown in the shop: the dust and the fire can be seen there too.</param>
        public void Follow(RideKind ride, int skin, bool on, bool shop, in TrackFrame f, float speed, Effects effects, Halos halos, float dt)
        {
            Set(ride, skin);
            for (int i = 0; i < _look.Ribbons.Length; i++) _ribbons[i].emitting = on;
            if (!on && !shop) return;
            Vector3 back = transform.TransformPoint(ride == RideKind.Kite ? new Vector3(0, 0.45f, -0.9f) : new Vector3(0, 0.3f, -0.75f)), side = transform.right;
            var away = transform.forward * -1f;
            float wide = ride == RideKind.Kite ? 0.9f : 0.3f, many = Shader.IsKeywordEnabled("_SLIDE_SIMPLE") ? 0.5f : 1f;
            _fireDebt += dt * _look.Fire * many;
            for (; _fireDebt >= 1f; _fireDebt -= 1f)
                effects.Flame(back + side * Random.Range(-0.16f, 0.16f), f.Fwd * (speed * 0.72f) + away * (shop ? 1.6f : 0f) + f.Up * 0.5f, ride == RideKind.Kite ? 0.34f : 0.4f);
            _dustDebt += dt * _look.DustRate * many;
            for (; _dustDebt >= 1f; _dustDebt -= 1f)
                effects.Glitter(back + side * Random.Range(-wide, wide) + f.Up * Random.Range(-0.15f, 0.35f), f.Fwd * (speed * 0.5f) + away * (shop ? 0.7f : 0f) + f.Up * 0.8f, Models.C(_look.Dust[Random.Range(0, _look.Dust.Length)]));
            if (_look.Glow >= 0) { Color c = Models.C(_look.Glow); c.a = _look.Fire > 0f ? 0.42f : 0.24f; halos.Light(back + away * 0.3f, _look.Fire > 0f ? 1.5f : 1.2f, c); }
        }

        public void Clear() { foreach (var t in _ribbons) t.Clear(); }

        public void Shift(Vector3 offset)
        {
            foreach (var t in _ribbons)
                for (int i = 0; i < t.positionCount; i++) t.SetPosition(i, t.GetPosition(i) + offset);
        }
    }
}
