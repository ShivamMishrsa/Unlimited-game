using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Sky, haze and light of each place, with a soft change from one to the next.</summary>
    public sealed class Mood
    {
        struct Look { public Color Haze, SkyMiddle, SkyTop, Up, Down, Sun, Far, Disc; public float Stars, Clouds; }

        readonly Light _sun;
        readonly Material _far;
        Look _now;

        public Mood(Light sun, Material far) { _sun = sun; _far = far; }

        public void Set(PlaceKind place) { _now = LookOf(place); Apply(); }

        static Look LookOf(PlaceKind place)
        {
            var w = Worlds.Of(place);
            return new Look { Haze = w.Haze, SkyMiddle = w.SkyMiddle, SkyTop = w.SkyTop, Up = w.Up, Down = w.Down, Sun = w.Sun, Far = w.Far, Disc = w.Disc, Stars = w.Stars, Clouds = w.Clouds };
        }

        public void Follow(PlaceKind place, float dt)
        {
            var to = LookOf(place);
            float k = 1f - Mathf.Exp(-2.2f * dt);
            _now.Haze = Color.Lerp(_now.Haze, to.Haze, k);
            _now.SkyMiddle = Color.Lerp(_now.SkyMiddle, to.SkyMiddle, k);
            _now.SkyTop = Color.Lerp(_now.SkyTop, to.SkyTop, k);
            _now.Up = Color.Lerp(_now.Up, to.Up, k);
            _now.Down = Color.Lerp(_now.Down, to.Down, k);
            _now.Sun = Color.Lerp(_now.Sun, to.Sun, k);
            _now.Far = Color.Lerp(_now.Far, to.Far, k);
            _now.Disc = Color.Lerp(_now.Disc, to.Disc, k);
            _now.Stars = Mathf.Lerp(_now.Stars, to.Stars, k);
            _now.Clouds = Mathf.Lerp(_now.Clouds, to.Clouds, k);
            Apply();
        }

        static readonly int Haze = Shader.PropertyToID("_SlideHaze"), Mid = Shader.PropertyToID("_SlideSkyMiddle"), Top = Shader.PropertyToID("_SlideSkyTop"),
            Up = Shader.PropertyToID("_SlideAmbientUp"), Down = Shader.PropertyToID("_SlideAmbientDown"), Tint = Shader.PropertyToID("_Tint"), Disc = Shader.PropertyToID("_SlideDisc"), Stars = Shader.PropertyToID("_SlideStars"), Clouds = Shader.PropertyToID("_SlideClouds");

        void Apply()
        {
            Shader.SetGlobalColor(Haze, _now.Haze.linear);
            Shader.SetGlobalColor(Mid, _now.SkyMiddle.linear);
            Shader.SetGlobalColor(Top, _now.SkyTop.linear);
            Shader.SetGlobalColor(Up, _now.Up.linear);
            Shader.SetGlobalColor(Down, _now.Down.linear);
            Shader.SetGlobalColor(Disc, _now.Disc.linear);
            Shader.SetGlobalFloat(Stars, _now.Stars);
            Shader.SetGlobalFloat(Clouds, _now.Clouds);
            _sun.color = _now.Sun;
            _far.SetColor(Tint, _now.Far);
        }
    }
}
