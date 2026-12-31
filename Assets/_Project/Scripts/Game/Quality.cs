using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Slidventure.Game
{
    /// <summary>Watches the frame time while riding, and draws a little less when the phone cannot keep up.</summary>
    public sealed class Quality
    {
        const float SlowFrame = 1f / 51f;     // slower than this on average is visible
        const int Frames = 100;

        static readonly float[] Scale = { 1f, 0.85f, 0.75f, 0.65f };
        static readonly float[] Shadows = { 62f, 48f, 36f, 26f };

        readonly UniversalRenderPipelineAsset _pipeline;
        float _sum;
        int _count, _skip = 60;
        public int Level { get; private set; }
        /// <summary>Recording is slow, but that says nothing about the phone.</summary>
        public static bool Locked;

        public Quality()
        {
            // A copy, so playing in the editor never changes the saved settings.
            _pipeline = Object.Instantiate((UniversalRenderPipelineAsset)QualitySettings.renderPipeline);
            QualitySettings.renderPipeline = _pipeline;
            Set(PlayerPrefs.GetInt("quality_level", 0));
        }

        public void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, Scale.Length - 1);
            // Very sharp screens gain nothing from more than about 1080 pixels across.
            float sharp = Mathf.Min(1f, 1080f / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
            _pipeline.renderScale = sharp * Scale[Level];
            _pipeline.shadowDistance = Shadows[Level];
            _pipeline.msaaSampleCount = Level < 2 ? 4 : 2;
            // The slowest phones get plain surfaces.
            if (Level >= 2) Shader.EnableKeyword("_SLIDE_SIMPLE"); else Shader.DisableKeyword("_SLIDE_SIMPLE");
        }

        public void Measure(float seconds)
        {
            if (Locked) return;
            if (_skip > 0) { _skip--; return; }
            if (seconds > 0.25f) return;      // a phone call or a loading pause says nothing about speed
            _sum += seconds;
            if (++_count < Frames) return;
            bool slow = _sum / _count > SlowFrame;
            _sum = 0f; _count = 0;
            if (!slow || Level == Scale.Length - 1) return;
            Set(Level + 1);
            _skip = 60;
            if (!SaveData.ReadOnly) PlayerPrefs.SetInt("quality_level", Level);
        }
    }
}
