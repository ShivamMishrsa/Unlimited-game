using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>The player's choices, remembered on this phone.</summary>
    public static class Settings
    {
        public static bool Music { get => Get("set_music"); set => Set("set_music", value); }
        public static bool Sound { get => Get("set_sound"); set => Set("set_sound", value); }
        public static bool Vibration { get => Get("set_vibration"); set => Set("set_vibration", value); }

        public static readonly string[] SteeringNames = { "Soft", "Normal", "Fast" };
        // Dragging across this part of the screen crosses the whole slope.
        static readonly float[] FullSlopeDrag = { 0.78f, 0.6f, 0.46f };
        static int _steering = -1;

        /// <summary>How far the ride moves for the same finger movement: 0 soft, 1 normal, 2 fast.</summary>
        public static int Steering
        {
            get { if (_steering < 0) _steering = Mathf.Clamp(PlayerPrefs.GetInt("set_steering", 1), 0, 2); return _steering; }
            set
            {
                _steering = Mathf.Clamp(value, 0, 2);
                if (SaveData.ReadOnly) return;
                PlayerPrefs.SetInt("set_steering", _steering);
                PlayerPrefs.Save();
            }
        }

        public static float SlopeDrag => FullSlopeDrag[Steering];

        static readonly System.Collections.Generic.Dictionary<string, bool> Now = new System.Collections.Generic.Dictionary<string, bool>();

        static bool Get(string key)
        {
            if (!Now.TryGetValue(key, out bool on)) Now[key] = on = PlayerPrefs.GetInt(key, 1) == 1;
            return on;
        }

        static void Set(string key, bool on)
        {
            Now[key] = on;
            if (SaveData.ReadOnly) return;
            PlayerPrefs.SetInt(key, on ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Short vibrations. The normal Unity call is one long buzz, so Android is asked directly.</summary>
    public static class Buzz
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static AndroidJavaClass _effect;
        static int _sdk;

        public static void Play(int milliseconds, int strength)
        {
            if (!Settings.Vibration) return;
            try
            {
                if (_vibrator == null)
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = version.GetStatic<int>("SDK_INT");
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    if (_sdk >= 26) _effect = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (_sdk < 26) { Handheld.Vibrate(); return; }     // also makes Unity ask for the vibration permission
                using (var once = _effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, strength)) _vibrator.Call("vibrate", once);
            }
            catch (AndroidJavaException e) { Debug.LogWarning("No vibration: " + e.Message); }
        }
#else
        public static void Play(int milliseconds, int strength) { }
#endif
    }
}
