using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Sky, haze and light of each place, with a soft change from one to the next.</summary>
    public sealed class Mood
    {
        struct Look { public Color Haze, SkyMiddle, SkyTop, Up, Down, Sun, Far, Disc; public float Stars, Clouds, Aurora, Rainbow; }

        readonly Light _sun;
        readonly Material _far;
        Look _now, _from;
        PlaceKind _place;
        float _k, _flash, _t = 1f;
        Storm _storm = Worlds.All[0].Storm;

        public Mood(Light sun, Material far) { _sun = sun; _far = far; }

        public void Set(PlaceKind place) { _now = LookOf(place); _place = place; _t = 1f; _k = _flash = 0f; Apply(); }

        /// <summary>Darker, closer and greyer while a storm is on. The flash is lightning.</summary>
        public void Weather(PlaceKind place, float strength, float flash) { _storm = Worlds.Of(place).Storm; _k = Mathf.SmoothStep(0f, 1f, strength); _flash = flash; }

        static Look LookOf(PlaceKind place)
        {
            var w = Worlds.Of(place);
            return new Look { Haze = w.Haze, SkyMiddle = w.SkyMiddle, SkyTop = w.SkyTop, Up = w.Up, Down = w.Down, Sun = w.Sun, Far = w.Far, Disc = w.Disc, Stars = w.Stars, Clouds = w.Clouds, Aurora = w.Aurora, Rainbow = w.Rainbow };
        }

        public void Follow(PlaceKind place, float dt)
        {
            if (place != _place) { _place = place; _from = _now; _t = 0f; }
            if (_t < 1f)
            {
                // It starts slowly and ends slowly, so nobody sees when a new world begins.
                _t = Mathf.Min(1f, _t + dt / 2.6f);
                Mix(_from, LookOf(place), Mathf.SmoothStep(0f, 1f, _t));
            }
            Apply();
        }

        void Mix(in Look a, in Look to, float k)
        {
            _now = a;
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
            _now.Aurora = Mathf.Lerp(_now.Aurora, to.Aurora, k);
            _now.Rainbow = Mathf.Lerp(_now.Rainbow, to.Rainbow, k);
        }

        static readonly int Haze = Shader.PropertyToID("_SlideHaze"), Mid = Shader.PropertyToID("_SlideSkyMiddle"), Top = Shader.PropertyToID("_SlideSkyTop"),
            Up = Shader.PropertyToID("_SlideAmbientUp"), Down = Shader.PropertyToID("_SlideAmbientDown"), Tint = Shader.PropertyToID("_Tint"), Disc = Shader.PropertyToID("_SlideDisc"), Stars = Shader.PropertyToID("_SlideStars"), Clouds = Shader.PropertyToID("_SlideClouds"), Show = Shader.PropertyToID("_SlideShow");

        static readonly int Range = Shader.PropertyToID("_SlideHazeRange");

        void Apply()
        {
            float light = Mathf.Lerp(1f, _storm.Light, _k);
            var flash = new Color(0.75f, 0.82f, 1f) * (_flash * 0.38f);
            Color Dark(Color c) => c * light + flash;
            Shader.SetGlobalVector(Range, new Vector4(Mathf.Lerp(45f, _storm.Near, _k), 1f / Mathf.Lerp(165f, _storm.Deep, _k)));
            Shader.SetGlobalColor(Haze, (Color.Lerp(_now.Haze, _storm.Haze, _k) + flash * 0.4f).linear);
            Shader.SetGlobalColor(Mid, (Color.Lerp(_now.SkyMiddle, _storm.SkyMiddle, _k) + flash * 0.8f).linear);
            Shader.SetGlobalColor(Top, (Color.Lerp(_now.SkyTop, _storm.SkyTop, _k) + flash * 0.6f).linear);
            Shader.SetGlobalColor(Up, Dark(_now.Up).linear);
            Shader.SetGlobalColor(Down, Dark(_now.Down).linear);
            Shader.SetGlobalColor(Disc, (_now.Disc * (1f - 0.9f * _k)).linear);
            Shader.SetGlobalFloat(Stars, _now.Stars * (1f - _k));
            Shader.SetGlobalFloat(Clouds, Mathf.Lerp(_now.Clouds, _storm.Clouds, _k));
            Shader.SetGlobalVector(Show, new Vector4(_now.Aurora * (1f - _k), _now.Rainbow * (1f - _k), 0f, 0f));
            _sun.color = Color.Lerp(_now.Sun, _now.Sun * (_storm.Light * 0.6f), _k);
            // The mountains sink into the storm.
            _far.SetColor(Tint, Color.Lerp(_now.Far, _storm.Haze, _k * 0.6f));
            _far.SetFloat("_HazeAmount", Mathf.Lerp(0.46f, 0.88f, _k));
        }
    }
}
