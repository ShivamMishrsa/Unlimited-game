using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Sky, haze and light of each place, with a soft change from one to the next.</summary>
    public sealed class Mood
    {
        struct Look { public Color Haze, SkyMiddle, SkyTop, Up, Down, Sun, Far; }

        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

        static readonly Look[] Looks =
        {
            new Look { Haze = Hex(0xC4E3F7), SkyMiddle = Hex(0x6BB8F2), SkyTop = Hex(0x2166C7), Up = Hex(0xB2CCF7), Down = Hex(0x8099D1), Sun = new Color(1f, 0.93f, 0.8f), Far = Color.white },
            new Look { Haze = Hex(0xD6F0E4), SkyMiddle = Hex(0x74CDEB), SkyTop = Hex(0x2A8AD0), Up = Hex(0xBFE0E0), Down = Hex(0x7FA08C), Sun = new Color(1f, 0.95f, 0.76f), Far = new Color(0.62f, 0.86f, 0.72f) },
            new Look { Haze = Hex(0xFFD9A8), SkyMiddle = Hex(0xFBB878), SkyTop = Hex(0x5E86C9), Up = Hex(0xE8CDB8), Down = Hex(0xA87A6C), Sun = new Color(1f, 0.86f, 0.62f), Far = new Color(1f, 0.6f, 0.4f) }
        };

        readonly Light _sun;
        readonly Material _far;
        Look _now;

        public Mood(Light sun, Material far) { _sun = sun; _far = far; }

        public void Set(PlaceKind place) { _now = Looks[(int)place]; Apply(); }

        public void Follow(PlaceKind place, float dt)
        {
            var to = Looks[(int)place];
            float k = 1f - Mathf.Exp(-2.2f * dt);
            _now.Haze = Color.Lerp(_now.Haze, to.Haze, k);
            _now.SkyMiddle = Color.Lerp(_now.SkyMiddle, to.SkyMiddle, k);
            _now.SkyTop = Color.Lerp(_now.SkyTop, to.SkyTop, k);
            _now.Up = Color.Lerp(_now.Up, to.Up, k);
            _now.Down = Color.Lerp(_now.Down, to.Down, k);
            _now.Sun = Color.Lerp(_now.Sun, to.Sun, k);
            _now.Far = Color.Lerp(_now.Far, to.Far, k);
            Apply();
        }

        static readonly int Haze = Shader.PropertyToID("_SlideHaze"), Mid = Shader.PropertyToID("_SlideSkyMiddle"), Top = Shader.PropertyToID("_SlideSkyTop"),
            Up = Shader.PropertyToID("_SlideAmbientUp"), Down = Shader.PropertyToID("_SlideAmbientDown"), Tint = Shader.PropertyToID("_Tint");

        void Apply()
        {
            Shader.SetGlobalColor(Haze, _now.Haze.linear);
            Shader.SetGlobalColor(Mid, _now.SkyMiddle.linear);
            Shader.SetGlobalColor(Top, _now.SkyTop.linear);
            Shader.SetGlobalColor(Up, _now.Up.linear);
            Shader.SetGlobalColor(Down, _now.Down.linear);
            _sun.color = _now.Sun;
            _far.SetColor(Tint, _now.Far);
        }
    }
}
