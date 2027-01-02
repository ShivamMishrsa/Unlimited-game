using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Slidventure.Game
{
    /// <summary>Watches the frame time while riding, and draws a little less when the phone cannot keep up.</summary>
    public sealed class Quality
    {
        const int Frames = 90;
        const float Late = 1.5f;              // a picture that takes this much longer than planned was shown too late
        const int MostLate = 9;               // more of them in a row of 90 pictures can be seen

        static readonly float[] Scale = { 1f, 1f, 0.85f, 0.75f, 0.65f, 0.56f };
        static readonly float[] Shadows = { 95f, 62f, 48f, 36f, 26f, 20f };

        readonly UniversalRenderPipelineAsset _pipeline;
        // A new name when the levels change, so every phone is measured again.
        const string Key = "quality_level_21";
        const string RateKey = "frame_rate_21";
        int _late, _veryLate, _count, _skip = 60, _settled = -1;
        public int Level { get; private set; }
        /// <summary>Recording is slow, but that says nothing about the phone.</summary>
        public static bool Locked;

        public Quality()
        {
            // A copy, so playing in the editor never changes the saved settings.
            _pipeline = Object.Instantiate((UniversalRenderPipelineAsset)QualitySettings.renderPipeline);
            QualitySettings.renderPipeline = _pipeline;
            int first = LevelFor(SystemInfo.graphicsDeviceName);
            Set(PlayerPrefs.GetInt(Key, first));
            int screen = FastestScreen();
            // A phone that has to draw less anyway gets a steady 60 instead of a fast start that it cannot keep.
            Rate = first >= 2 || PlayerPrefs.GetInt(RateKey, 0) == 60 ? 60 : RateFor(screen);
            SetRate(screen);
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

        void SetRate(int screen)
        {
            Application.targetFrameRate = Rate;
#if UNITY_ANDROID && !UNITY_EDITOR
            // 60 pictures on a screen that changes 90 times a second stay there for different times. The screen has to slow down too.
            if (Rate == 60 && screen > 61 && screen % 60 != 0) Screen.SetResolution(Screen.width, Screen.height, FullScreenMode.FullScreenWindow, new RefreshRate { numerator = 60, denominator = 1 });
#endif
        }

        /// <summary>
        /// Where to begin, by the name of the graphics chip: 0 for the fastest, 4 for very old ones. Without this, every slow phone
        /// would show a stuttering first minute. What is measured later only makes it lower.
        /// </summary>
        public static int LevelFor(string chip)
        {
            chip = chip ?? "";
            int Number(string after) { var m = Regex.Match(chip, after + @"\D*?(\d+)", RegexOptions.IgnoreCase); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }
            if (chip.IndexOf("Adreno", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int n = Number("Adreno");
                return n >= 800 ? 0 : n >= 725 ? 0 : n >= 720 ? 1 : n >= 700 ? 2 : n >= 650 ? 1 : n >= 630 ? 2 : n >= 600 ? 3 : 4;
            }
            if (chip.IndexOf("Immortalis", System.StringComparison.OrdinalIgnoreCase) >= 0) return 0;
            if (chip.IndexOf("Mali-G", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int n = Number("Mali-G");
                return n >= 700 ? 1 : n >= 600 ? 2 : n >= 300 ? 3 : n >= 77 ? 1 : n >= 76 ? 2 : 3;
            }
            if (chip.IndexOf("Mali", System.StringComparison.OrdinalIgnoreCase) >= 0) return 4;
            if (chip.IndexOf("PowerVR", System.StringComparison.OrdinalIgnoreCase) >= 0) return 3;
            return 0;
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
            // Real reflections are the first thing to go.
            MirrorView.Allowed = Level < 1;
            Wildlife.Most = Level < 2 ? 24 : Level == 2 ? 16 : 10;
        }

        /// <summary>
        /// The part of a new level for which the phone must prepare everything again. That takes a moment, so it waits for the next
        /// start of a run. True when something changed.
        /// </summary>
        public bool Settle(Light sun)
        {
            if (_settled == Level) return false;
            _settled = Level;
            _pipeline.msaaSampleCount = Level < 3 ? 4 : 2;
            _pipeline.shadowCascadeCount = Level < 1 ? 2 : 1;
            _pipeline.cascade2Split = 0.2f;
            _pipeline.mainLightShadowmapResolution = Level < 2 ? 2048 : 1024;
            sun.shadows = Level < 3 ? LightShadows.Soft : LightShadows.Hard;
            sun.GetUniversalAdditionalLightData().softShadowQuality = Level < 1 ? SoftShadowQuality.Medium : SoftShadowQuality.Low;
            // The slowest phones get plain surfaces.
            if (Level >= 3) Shader.EnableKeyword("_SLIDE_SIMPLE"); else Shader.DisableKeyword("_SLIDE_SIMPLE");
            return true;
        }

        public void Measure(float seconds)
        {
            if (Locked) return;
            if (_skip > 0) { _skip--; return; }
            if (seconds > 0.25f) return;      // a phone call or a loading pause says nothing about speed
            if (seconds * Rate > Late) _late++;
            if (seconds * Rate > 2.2f) _veryLate++;
            if (++_count < Frames) return;
            // Many late pictures mean the phone cannot keep up; one long one does not.
            bool slow = _late > MostLate, far = _veryLate > Frames / 3;
            _late = _veryLate = _count = 0;
            if (slow && Rate > 60)
            {
                // First back to the normal speed; only then does it get simpler to look at.
                Rate = 60; SetRate(FastestScreen());
                _skip = 60;
                if (!SaveData.ReadOnly) PlayerPrefs.SetInt(RateKey, 60);
                return;
            }
            if (!slow || Level == Scale.Length - 1) return;
            Set(Level + (far ? 2 : 1));
            _skip = 60;
            if (!SaveData.ReadOnly) PlayerPrefs.SetInt(Key, Level);
        }
    }
}
