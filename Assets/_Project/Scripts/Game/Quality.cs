using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Slidventure.Game
{
    /// <summary>Watches the frame time while riding, and draws a little less when the phone cannot keep up.</summary>
    public sealed class Quality
    {
        const float SlowPart = 0.85f;         // less than this part of the wanted pictures a second is visible
        const int Frames = 100;

        static readonly float[] Scale = { 1f, 1f, 0.85f, 0.75f, 0.65f };
        static readonly float[] Shadows = { 95f, 62f, 48f, 36f, 26f };

        readonly UniversalRenderPipelineAsset _pipeline;
        // A new name when the levels change, so every phone is measured again.
        const string Key = "quality_level_13";
        const string RateKey = "frame_rate_14";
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
            Set(PlayerPrefs.GetInt(Key, 0));
            Rate = PlayerPrefs.GetInt(RateKey, 0) == 60 ? 60 : RateFor(FastestScreen());
            Application.targetFrameRate = Rate;
        }

        /// <summary>Pictures a second the game asks for.</summary>
        public int Rate { get; private set; }

        /// <summary>
        /// Every picture should be shown equally long, or movement stutters. 60 does not fit into a screen of 90,
        /// where some pictures would stay twice as long as others.
        /// </summary>
        public static int RateFor(int screen)
        {
            if (screen < 70 || screen % 60 <= 1 || screen % 60 >= 59) return 60;
            int part = Mathf.CeilToInt(screen / 91f);
            return screen / part;
        }

        static int FastestScreen()
        {
            double best = Screen.currentResolution.refreshRateRatio.value;
#if UNITY_ANDROID && !UNITY_EDITOR
            foreach (var r in Screen.resolutions) best = System.Math.Max(best, r.refreshRateRatio.value);
#endif
            return Mathf.RoundToInt((float)best);
        }

        public void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, Scale.Length - 1);
            // Very sharp screens gain nothing from more than about 1080 pixels across.
            float sharp = Mathf.Min(1f, 1080f / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
            _pipeline.renderScale = sharp * Scale[Level];
            _pipeline.shadowDistance = Shadows[Level];
            _pipeline.msaaSampleCount = Level < 3 ? 4 : 2;
            // Real reflections and the finest shadows are the first things to go.
            _pipeline.shadowCascadeCount = Level < 1 ? 2 : 1;
            _pipeline.cascade2Split = 0.2f;
            MirrorView.Allowed = Level < 1;
            Wildlife.Most = Level < 2 ? 24 : Level == 2 ? 16 : 10;
            // The slowest phones get plain surfaces.
            if (Level >= 3) Shader.EnableKeyword("_SLIDE_SIMPLE"); else Shader.DisableKeyword("_SLIDE_SIMPLE");
        }

        public void Measure(float seconds)
        {
            if (Locked) return;
            if (_skip > 0) { _skip--; return; }
            if (seconds > 0.25f) return;      // a phone call or a loading pause says nothing about speed
            _sum += seconds;
            if (++_count < Frames) return;
            bool slow = _sum / _count > 1f / (Rate * SlowPart);
            _sum = 0f; _count = 0;
            if (slow && Rate > 60)
            {
                // First back to the normal speed; only then does it get simpler to look at.
                Application.targetFrameRate = Rate = 60;
                _skip = 60;
                if (!SaveData.ReadOnly) PlayerPrefs.SetInt(RateKey, 60);
                return;
            }
            if (!slow || Level == Scale.Length - 1) return;
            Set(Level + 1);
            _skip = 60;
            if (!SaveData.ReadOnly) PlayerPrefs.SetInt(Key, Level);
        }
    }
}
