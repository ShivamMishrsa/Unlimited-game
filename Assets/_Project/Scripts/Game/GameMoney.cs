using System;
using Slidventure.Core;
using UnityEngine;

namespace Slidventure.Game
{
    /// <summary>Ads, purchases and privacy: when they come, and what the player gets.</summary>
    public sealed partial class GameBootstrap
    {
        /// <summary>The page for the stores and for players. It must move to a public place before the repo becomes private.</summary>
        const string DraftPolicy = "https://github.com/ShivamMishrsa/Unlimited-game/blob/main/Docs/privacy-policy.md";

        /// <summary>Lets a test skip the waiting time between two ads.</summary>
        public float ClockShift;
        float Clock => Time.realtimeSinceStartup + ClockShift;

        static int Today => Profile.DayOf(DateTime.Now);

        void SetUpMoney()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Ads = new GoogleAds();
#else
            Ads = new PretendAds(_hud);
#endif
            Ads.Earned = (amount, currency) => SaveData.Now.Usage.Earned(amount, currency);
            _hud.PriceOf = Shop.PriceOf;
            Shop.Grant = (id, receipt) => SaveData.Now.Grant(id, receipt) && SaveNow();
            Shop.Bought = p =>
            {
                _hud.RefreshAll();
                _audio.Play("rescue", 0.8f);
                if (_state != State.Riding && _state != State.Counting) _hud.Tell("Thank you!", "You got: " + p.Name);
            };
            Shop.Failed = text => _hud.Tell("Sorry", text);
        }

        /// <summary>The run that is still open belongs to the progress too.</summary>
        bool SaveNow() => _counts && _state != State.Title && Sim.S >= 1f ? SaveData.SaveWith(Sim, _daily) : SaveData.Save();

        void FollowMoney()
        {
            if (NoMoney) return;
            if (!_asked && _state == State.Title && !_hud.DialogOpen)
            {
                _asked = true;
                SaveData.Now.Usage.Open(Today);
                if (Group == AgeGroup.Unknown) _hud.AskAge(year => { SaveData.Now.BirthYear = year; SaveNow(); BeginMoney(); }, () => ShowPrivacy(false));
                else BeginMoney();
            }
            Ads.Tick(_state == State.Title && !_hud.DialogOpen && !_adOpen);
            _hud.FollowMoney(Ads.RewardReady && !_adOpen, Ages.MayBuy(Group));
        }

        void BeginMoney()
        {
            Ads.Begin(SaveData.Now.BirthYear);
            if (Ages.MayBuy(Group)) Shop.Begin();
        }

        // ---- Ads that the player asks for ----

        void Watch(Action earned, Action not = null)
        {
            if (_adOpen || !Ads.RewardReady) { not?.Invoke(); return; }
            _adOpen = true;
            AudioListener.pause = true;
            Ads.ShowReward(ok =>
            {
                CloseAd();
                _adRules.Rewarded(SaveData.Now, Clock);
                if (ok) earned(); else not?.Invoke();
                SaveNow();
                _hud.RefreshAll();
            });
        }

        void CloseAd()
        {
            _adOpen = false;
            AudioListener.pause = false;
            _input.Reset();
        }

        /// <summary>Not in the daily challenge, where everyone has the same chance.</summary>
        bool MayRevive => !NoMoney && _daily < 0 && Sim.CanRevive && Ads.RewardReady;

        void OfferRevive()
        {
            if (!Ads.RewardReady) { Bank(); return; }
            _hud.OfferRevive(Hud.EndText(Sim), Sim.Score, yes =>
            {
                if (yes) Watch(Revive, Bank); else Bank();
            });
        }

        void Revive()
        {
            if (!Sim.Revive()) { Bank(); return; }
            Sim.Events.RemoveAll(e => e.Kind == RunEventKind.Ended);
            _rider.Revive();
            _revived = true;
            _state = State.Counting;
            _stateTime = 0f;
            _counted = 0;
        }

        void DoubleCoins()
        {
            int coins = Sim.Coins;
            Watch(() =>
            {
                SaveData.Now.Coins += coins;
                _hud.SetRunCoins(0);
                _audio.Play("rescue", 0.8f);
                _hud.Tell("Doubled!", $"+{coins:N0} coins");
            });
        }

        void GetPower()
        {
            if (SaveData.Now.NextPower >= 0) return;
            Watch(() =>
            {
                var kind = SaveData.Now.WinPower(UnityEngine.Random.Range(0, int.MaxValue));
                _audio.Play("power");
                _hud.Tell(PowerIcons.Names[(int)kind], "Your next ride starts with it.");
            });
        }

        void GetExtra()
        {
            if (!SaveData.Now.ExtraReady(Today)) return;
            Watch(() =>
            {
                int coins = SaveData.Now.TakeExtra(Today);
                _audio.Play("rescue", 0.8f);
                _hud.Tell("Extra gift!", $"+{coins} coins");
            });
        }

        // ---- The ad between two runs ----

        /// <summary>Comes after the crash and before the score, never at the start of a ride.</summary>
        bool ShowAdBetweenRuns()
        {
            if (NoMoney || !Ads.FullReady || !_adRules.MayShow(SaveData.Now, Group, Clock)) return false;
            _adOpen = true;
            _hud.AnnounceAd(() =>
            {
                AudioListener.pause = true;
                Ads.ShowFull(() =>
                {
                    CloseAd();
                    _adRules.Shown(SaveData.Now, Clock);
                    SaveNow();
                });
            });
            return true;
        }

        // ---- Shop, privacy, numbers ----

        void BuyReal(string id)
        {
            var p = Products.Of(id);
            if (p == null || Shop.Busy) return;
            if (!LiveSettings.Now.realShop) _hud.AskTestPurchase(p, Shop.PriceOf(id), () => Shop.Buy(id));
            else Shop.Buy(id);
        }

        void Restore() => Shop.Restore(ok => _hud.Tell(ok ? "Done" : "Sorry", ok ? "Everything you bought is here." : "The shop is not reachable now."));

        void ShowPrivacy(bool told) => _hud.ShowPrivacy(told, told && Ads.HasChoices, () => Application.OpenURL(LiveSettings.Now.policyAddress != "" ? LiveSettings.Now.policyAddress : DraftPolicy), Ads.ShowChoices);

        void ShowNumbers()
        {
            var u = SaveData.Now.Usage;
            string text = $"Days played: {u.Days}\nCame back the next day: {(u.NextDay ? "yes" : "no")}\nRuns: {SaveData.Now.Runs}, today {u.RunsToday}, most in a day {u.MostRunsInADay}\nAds chosen: {u.RewardAds}\nAds between runs: {u.FullAds}\nEstimated ad money: {u.AdMoney:0.0000} {u.AdCurrency}\nPurchases: {u.Purchases}\n\nAge group: {Group}\nAds: {Ads.Report}\nShop: {(Shop.Ready ? "open" : "closed")}";
            _hud.ShowNumbers(text, !LiveSettings.Now.realShop ? AskAgain : (Action)null);
        }

        /// <summary>Only in test builds, to try the game as a child, a teenager and an adult.</summary>
        void AskAgain()
        {
            _hud.ShowMenu(false);
            SaveData.Now.BirthYear = 0;
            _asked = false;
        }
    }
}
