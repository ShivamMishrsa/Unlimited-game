using System;
using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    /// <summary>The coin page, and the buttons that offer something for watching an ad.</summary>
    public sealed partial class Hud
    {
        /// <summary>What the coin page should show; set by the game.</summary>
        public Func<string, string> PriceOf = id => null;
        public string WantedProduct { get; private set; }

        GameObject _coinsCard, _doubleButton, _freeButton, _extraButton;
        Image _doubleFace, _freeFace;
        Text _doubleText, _freeText, _coinsNote;
        readonly Image[] _productButtons = new Image[Products.All.Length];
        readonly Text[] _productPrices = new Text[Products.All.Length];
        bool _adReady, _mayBuy;
        int _ranCoins;                  // of the finished run; 0 when they were already doubled

        const int WorthDoubling = 15;
        bool OffersCoins => _ranCoins >= WorthDoubling;

        void BuildMoney()
        {
            var card = Card("Coins card", 1390);
            _coinsCard = card.gameObject;
            _tabFaces[3].name = "Coins tab";
            card.transform.SetAsFirstSibling();      // the tabs lie on top of it
            for (int i = 0; i < Products.All.Length; i++)
            {
                var p = Products.All[i];
                float y = -100 - i * 206;
                var row = Box("Product", card.transform, _round, PaleBlue, Top, Top, new Vector2(0, y), new Vector2(940, 188));
                row.rectTransform.pivot = Top;
                Words(row.transform, 58, Ink, -140, -22, 600, TextAnchor.MiddleLeft).text = p.Name;
                Words(row.transform, 38, Soft, -140, -108, 600, TextAnchor.MiddleLeft).text = p.About;
                _productButtons[i] = TextButton("Get " + p.Id, row.transform, new Vector2(300, -32), new Vector2(300, 124), Green, 54, Tap.BuyReal, () =>
                {
                    if (PriceOf(p.Id) == null || SaveData.Now.HasProduct(p)) return false;
                    WantedProduct = p.Id;
                    return true;
                });
                _productPrices[i] = _productButtons[i].GetComponentInChildren<Text>();
            }
            _coinsNote = Words(card.transform, 38, Soft, 0, -1146, 940);
            TextButton("Restore purchases", card.transform, new Vector2(0, -1230), new Vector2(620, 116), Blue, 54, Tap.Restore);

            _freeFace = TextButton("Free power-up", _title.transform, Vector2.zero, new Vector2(330, 120), Green, 44, Tap.FreePower);
            Pin(_freeFace, Vector2.one, new Vector2(-44, -182));
            _freeButton = _freeFace.gameObject;
            _freeText = _freeFace.GetComponentInChildren<Text>();

            _doubleFace = TextButton("Double coins", _over.transform, Vector2.zero, new Vector2(820, 128), Green, 58, Tap.Double);
            Pin(_doubleFace, OverPlace, new Vector2(0, -786));
            _doubleFace.rectTransform.pivot = Top;
            _doubleButton = _doubleFace.gameObject;
            _doubleText = _doubleFace.GetComponentInChildren<Text>();

            _extraButton = TextButton("Extra gift", _dailyCard.transform, new Vector2(0, -530), new Vector2(760, 150), Green, 62, Tap.Extra).gameObject;
            _extraButton.GetComponentInChildren<Text>().text = $"Watch ad: +{Profile.ExtraGift} coins";
        }

        static void Pin(Image face, Vector2 corner, Vector2 pos)
        {
            var r = face.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = corner;
            r.anchoredPosition = pos;
        }

        /// <summary>Called every frame, because ads and the shop come and go with the internet.</summary>
        public void FollowMoney(bool adReady, bool mayBuy)
        {
            if (adReady == _adReady && mayBuy == _mayBuy) return;
            _adReady = adReady;
            _mayBuy = mayBuy;
            RefreshPage();
        }

        public void RefreshMoney()
        {
            var me = SaveData.Now;
            bool waiting = me.NextPower >= 0;
            _freeButton.SetActive(waiting || _adReady);
            _freeText.text = waiting ? PowerIcons.Names[me.NextPower].TrimEnd('!') + "\nis ready" : "Watch ad:\nfree power-up";
            _freeFace.color = waiting ? Blue : Green;

            // After a run: its coins again, or a power-up for the next ride.
            _doubleButton.SetActive(_adReady && (OffersCoins || !waiting));
            _doubleText.text = OffersCoins ? $"Watch ad: +{_ranCoins:N0} coins" : "Watch ad: free power-up";
            if (waiting && !OffersCoins && _over.activeSelf)
            {
                _doubleButton.SetActive(true);
                _doubleText.text = PowerIcons.Names[me.NextPower].TrimEnd('!') + " is ready!";
            }
            _doubleFace.color = OffersCoins || !waiting ? Green : Blue;

            bool extra = _adReady && me.ExtraReady(Today);
            _extraButton.SetActive(extra);
            _giftButton.gameObject.SetActive(!extra);

            _coinsCard.SetActive(Page == Page.Coins);
            if (Page != Page.Coins) return;
            bool open = false;
            for (int i = 0; i < Products.All.Length; i++)
            {
                var p = Products.All[i];
                string price = PriceOf(p.Id);
                bool has = me.HasProduct(p);
                open |= price != null;
                _productPrices[i].text = has ? "Yours" : price ?? "...";
                _productButtons[i].color = has || price == null ? Grey : Green;
            }
            _coinsNote.text = open ? !LiveSettings.Now.realShop ? "Test shop: no real money is used." : "These cost real money." : "The shop needs the internet.";
        }

        public void RefreshAll() => RefreshPage();
        public void SetRunCoins(int coins) { _ranCoins = coins; RefreshPage(); }
        public bool DoublesCoins => OffersCoins;
    }
}
