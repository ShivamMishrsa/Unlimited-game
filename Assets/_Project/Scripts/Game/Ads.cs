using System;
using System.Collections.Concurrent;
using Slidventure.Core;
using UnityEngine;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

namespace Slidventure.Game
{
    /// <summary>
    /// What is real in this build. Without the private release settings everything is a test: Google's test ads
    /// and a pretend shop. The release build puts a small file in, which never goes into the repo.
    /// </summary>
    [Serializable]
    public sealed class LiveSettings
    {
        public bool realShop, realAds;
        public string rewardUnit = "", fullUnit = "", policyAddress = "";

        static LiveSettings _now;
        public static LiveSettings Now
        {
            get
            {
                if (_now != null) return _now;
                var file = Resources.Load<TextAsset>("live-settings");
                return _now = file == null ? new LiveSettings() : JsonUtility.FromJson<LiveSettings>(file.text);
            }
        }

        /// <summary>For the small line in the settings.</summary>
        public string Note => realAds && realShop ? "" : realShop ? " (test ads)" : realAds ? " (test shop)" : " (test ads, test shop)";
    }

    /// <summary>Where ads come from. Without internet or consent it is simply never ready, and the game goes on.</summary>
    public interface IAds
    {
        /// <summary>Called once the age is known. Nothing is loaded or sent before.</summary>
        void Begin(int birthYear);
        /// <param name="quiet">True on the title screen, where a consent question does not disturb.</param>
        void Tick(bool quiet);
        bool RewardReady { get; }
        bool FullReady { get; }
        /// <summary>Tells whether the reward was earned.</summary>
        void ShowReward(Action<bool> done);
        void ShowFull(Action done);
        bool HasChoices { get; }
        void ShowChoices();
        /// <summary>One line for the test page.</summary>
        string Report { get; }
        Action<double, string> Earned { get; set; }
    }

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
    /// <summary>Google's ads, and Google's consent question for Europe and the UK.</summary>
    public sealed class GoogleAds : IAds
    {
        // Google's own units for testing. They never earn money and are safe to press.
#if UNITY_ANDROID
        const string TestReward = "ca-app-pub-3940256099942544/5224354917", TestFull = "ca-app-pub-3940256099942544/1033173712";
#else
        const string TestReward = "ca-app-pub-3940256099942544/1712485313", TestFull = "ca-app-pub-3940256099942544/4411468910";
#endif
        static string RewardUnit => LiveSettings.Now.realAds ? LiveSettings.Now.rewardUnit : TestReward;
        static string FullUnit => LiveSettings.Now.realAds ? LiveSettings.Now.fullUnit : TestFull;
        const float Fresh = 55 * 60f;           // Google's ads are good for one hour
        const float FirstWait = 15f, LongestWait = 240f, AskAgain = 60f;

        /// <summary>When to load the next ad of one kind.</summary>
        sealed class Slot
        {
            public bool Loading;
            public float LoadedAt, Next, Wait = FirstWait;
            public bool Old => Time.realtimeSinceStartup - LoadedAt > Fresh;
            public void Got() { Loading = false; LoadedAt = Time.realtimeSinceStartup; Wait = FirstWait; }
            public void Failed() { Loading = false; Next = Time.realtimeSinceStartup + Wait; Wait = Mathf.Min(LongestWait, Wait * 2f); }
        }

        // Google calls back on other threads; everything of the game happens in Tick.
        readonly ConcurrentQueue<Action> _calls = new ConcurrentQueue<Action>();
        readonly Slot _rewardSlot = new Slot(), _fullSlot = new Slot();
        RewardedAd _reward;
        InterstitialAd _full;
        AgeGroup _group;
        bool _mayConsent, _asking, _started, _ready;
        float _nextAsk;
        string _state = "off";

        public Action<double, string> Earned { get; set; }
        public bool RewardReady => _reward != null && !_rewardSlot.Old && _reward.CanShowAd();
        public bool FullReady => _full != null && !_fullSlot.Old && _full.CanShowAd();
        public bool HasChoices => _group != AgeGroup.Unknown && ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
        public string Report => $"{_state}, reward {(RewardReady ? "ready" : "not ready")}, full {(FullReady ? "ready" : "not ready")}";

        void Later(Action act) => _calls.Enqueue(act);

        public void Begin(int birthYear)
        {
            int year = DateTime.Now.Year;
            _group = Ages.GroupOf(birthYear, year);
            _mayConsent = Ages.MayConsent(birthYear, year);
            if (_group == AgeGroup.Unknown) return;
            // Must be set before the ads start, so that not even the first request is wrong.
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                AgeRestrictedTreatment = _group == AgeGroup.Child ? AgeRestrictedTreatment.Child : _group == AgeGroup.Teen ? AgeRestrictedTreatment.Teen : AgeRestrictedTreatment.Unspecified,
                MaxAdContentRating = _group == AgeGroup.Child ? MaxAdContentRating.G : MaxAdContentRating.PG
            });
            _nextAsk = 0f;
        }

        public void Tick(bool quiet)
        {
            while (_calls.TryDequeue(out var call)) call();
            if (_group == AgeGroup.Unknown) return;
            float now = Time.realtimeSinceStartup;
            if (!_started && !_asking && quiet && now >= _nextAsk) AskConsent();
            if (!_ready) return;
            if (_reward != null && _rewardSlot.Old) { _reward.Destroy(); _reward = null; }
            if (_full != null && _fullSlot.Old) { _full.Destroy(); _full = null; }
            if (_reward == null && !_rewardSlot.Loading && now >= _rewardSlot.Next) LoadReward();
            if (_full == null && !_fullSlot.Loading && now >= _fullSlot.Next && Ages.MaySeeForcedAds(_group) && !SaveData.Now.NoAds) LoadFull();
        }

        void AskConsent()
        {
            _asking = true;
            _state = "asking for consent";
            ConsentInformation.Update(new ConsentRequestParameters { TagForUnderAgeOfConsent = !_mayConsent }, error => Later(() =>
            {
                if (error != null) { Asked("consent check failed: " + error.Message); return; }
                // Shows nothing outside Europe and the UK.
                ConsentForm.LoadAndShowConsentFormIfRequired(wrong => Later(() => Asked(wrong == null ? null : "consent form failed: " + wrong.Message)));
            }));
        }

        void Asked(string problem)
        {
            _asking = false;
            _nextAsk = Time.realtimeSinceStartup + AskAgain;
            if (problem != null) Debug.LogWarning("[Ads] " + problem);
            // An answer from an earlier day still counts when the check fails today.
            if (!ConsentInformation.CanRequestAds()) { _state = problem ?? "no consent"; return; }
            _started = true;
            _state = "starting";
            MobileAds.Initialize(status => Later(() => { _ready = true; _state = "on, " + _group; }));
        }

        void LoadReward()
        {
            _rewardSlot.Loading = true;
            RewardedAd.Load(RewardUnit, new AdRequest(), (ad, error) => Later(() =>
            {
                if (error != null || ad == null) { _rewardSlot.Failed(); Debug.LogWarning("[Ads] no reward ad: " + error); return; }
                _rewardSlot.Got();
                _reward = ad;
                ad.OnAdPaid += value => Later(() => Earned?.Invoke(value.Value / 1000000.0, value.CurrencyCode));
            }));
        }

        void LoadFull()
        {
            _fullSlot.Loading = true;
            InterstitialAd.Load(FullUnit, new AdRequest(), (ad, error) => Later(() =>
            {
                if (error != null || ad == null) { _fullSlot.Failed(); Debug.LogWarning("[Ads] no full-screen ad: " + error); return; }
                _fullSlot.Got();
                _full = ad;
                ad.OnAdPaid += value => Later(() => Earned?.Invoke(value.Value / 1000000.0, value.CurrencyCode));
            }));
        }

        public void ShowReward(Action<bool> done)
        {
            if (!RewardReady) { done(false); return; }
            var ad = _reward;
            _reward = null;
            bool earned = false, told = false;
            // The reward may be reported just after the ad closes, so the answer waits one more turn.
            ad.OnAdFullScreenContentClosed += () => Later(() => Later(Tell));
            ad.OnAdFullScreenContentFailed += error => Later(Tell);
            ad.Show(reward => Later(() => earned = true));

            void Tell()
            {
                if (told) return;
                told = true;
                ad.Destroy();
                done(earned);
            }
        }

        public void ShowFull(Action done)
        {
            if (!FullReady) { done(); return; }
            var ad = _full;
            _full = null;
            bool told = false;
            ad.OnAdFullScreenContentClosed += () => Later(Tell);
            ad.OnAdFullScreenContentFailed += error => Later(Tell);
            ad.Show();

            void Tell()
            {
                if (told) return;
                told = true;
                ad.Destroy();
                done();
            }
        }

        public void ShowChoices() => ConsentForm.ShowPrivacyOptionsForm(error => { if (error != null) Debug.LogWarning("[Ads] " + error.Message); });
    }
#endif

    /// <summary>Pretend ads for the computer, where Google's do not run. They follow the same steps.</summary>
    public sealed class PretendAds : IAds
    {
        readonly Hud _hud;
        AgeGroup _group;
        float _next;
        public bool Offline;            // for tests
        public int Shown { get; private set; }

        public PretendAds(Hud hud) { _hud = hud; }

        public Action<double, string> Earned { get; set; }
        public bool RewardReady => _group != AgeGroup.Unknown && !Offline && Time.realtimeSinceStartup >= _next;
        public bool FullReady => RewardReady && Ages.MaySeeForcedAds(_group);
        public bool HasChoices => false;
        public string Report => "pretend ads, " + _group;
        public void Begin(int birthYear) { _group = Ages.GroupOf(birthYear, DateTime.Now.Year); _next = Time.realtimeSinceStartup + 0.5f; }
        public void Tick(bool quiet) { }
        public void ShowChoices() { }

        public void ShowReward(Action<bool> done)
        {
            Used();
            _hud.ShowPretendAd(3f, true, done);
        }

        public void ShowFull(Action done)
        {
            Used();
            _hud.ShowPretendAd(1.5f, false, _ => done());
        }

        void Used() { Shown++; _next = Time.realtimeSinceStartup + 1f; Earned?.Invoke(0.002, "USD"); }
    }
}
