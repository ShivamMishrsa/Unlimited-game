using System;
using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    public enum Page { None, Riders, Rides, Powers, Coins, Missions, Daily }

    /// <summary>The pages behind the title screen: shop, missions and daily things.</summary>
    public sealed partial class Hud
    {
        static readonly Color Paper = new Color(0.97f, 0.99f, 1f), PaleBlue = new Color(0.88f, 0.94f, 1f), Soft = new Color(0.35f, 0.47f, 0.65f),
            Green = new Color(0.16f, 0.68f, 0.4f), Blue = new Color(0.2f, 0.5f, 0.88f), Grey = new Color(0.6f, 0.68f, 0.78f), Hot = new Color(0.91f, 0.33f, 0.16f);
        static readonly Vector2 Mid = Vector2.one * 0.5f, Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f), Left = new Vector2(0f, 0.5f), Right = new Vector2(1f, 0.5f);

        sealed class Row { public Text Name, Count; public RectTransform Fill; public Image FillColor; public float Width; }

        GameObject _pages, _purse, _tabs, _show, _powersCard, _missionsCard, _dailyCard, _rideTabs, _dailyDot;
        public Page Page { get; private set; }
        public bool PageOpen => Page != Page.None;

        // What the shop shows right now; it is not chosen or bought until the button is pressed.
        public CharacterKind ShownRider { get; private set; }
        public RideKind ShownRide { get; private set; }
        readonly int[] _shownSkin = new int[3];
        public int ShownSkin(RideKind ride) => _shownSkin[(int)ride];

        readonly List<Image> _tabFaces = new List<Image>(), _rideFaces = new List<Image>(), _dots = new List<Image>();
        Text _showName, _showPower, _showThen, _showButtonText, _missionsBonus, _missionsPrize, _stampsHead, _giftText, _dailyBest;
        Image _showButton, _giftButton;
        Row _showSpecial;
        readonly Row[] _missionRows = new Row[Missions.PerSet], _specialRows = new Row[2], _overRows = new Row[Missions.PerSet];
        Row _dailyRow;
        readonly Image[] _stampFaces = new Image[Places.Count], _giftFaces = new Image[7];
        readonly Text[] _giftMarks = new Text[7];
        readonly Image[,] _pips = new Image[Powers.Count, Powers.MaxLevel];
        readonly Image[] _upgradeButtons = new Image[Powers.Count];
        readonly Text[] _upgradePrices = new Text[Powers.Count];
        List<string> _news;
        string _plainNote;

        static int Today => Profile.DayOf(DateTime.Now);

        /// <summary>The challenge changes at the same moment everywhere, so it uses world time.</summary>
        public static int ChallengeDay => Profile.DayOf(DateTime.UtcNow);

        // ---- Building ----

        Image Card(string label, float height)
        {
            var card = Box(label, _pages.transform, _round, Paper, Bottom, Bottom, new Vector2(0, 36), new Vector2(1010, height));
            card.rectTransform.pivot = Bottom;
            return card;
        }

        Image TextButton(string label, Transform parent, Vector2 pos, Vector2 size, Color color, int font, Tap does, Func<bool> act = null)
        {
            var b = MakeButton(label, parent, Top, pos, size, color, does);
            b.Try = act;
            Label("Text", b.R, font, Color.white, Mid, Vector2.zero, size).text = label;
            return b.R.GetComponent<Image>();
        }

        Text Words(Transform parent, int size, Color color, float x, float y, float width, TextAnchor align = TextAnchor.MiddleCenter) =>
            Label("Words", parent, size, color, Top, new Vector2(x, y), new Vector2(width, size * 1.3f), align, false);

        /// <summary>A line of text with a count at the right and a bar under it.</summary>
        Row MakeRow(Transform parent, float y, float width, int font = 44)
        {
            var row = new Row { Width = width };
            row.Name = Words(parent, font, Ink, -90, y, width - 180, TextAnchor.MiddleLeft);
            row.Count = Words(parent, font, Soft, width * 0.5f - 150, y, 300, TextAnchor.MiddleRight);
            var back = Box("Bar", parent, _round, PaleBlue, Top, Top, new Vector2(0, y - font * 1.3f - 6f), new Vector2(width, 30));
            row.FillColor = Box("Fill", back.transform, _round, Blue, Left, Left, Vector2.zero, new Vector2(30, 30));
            row.Fill = row.FillColor.rectTransform;
            row.Fill.pivot = Left;
            return row;
        }

        static void Fill(Row row, string text, int now, int target)
        {
            bool done = now >= target;
            row.Name.text = text;
            row.Count.text = done ? "Done!" : now.ToString("N0") + "/" + target.ToString("N0");
            row.Count.color = done ? Green : Soft;
            row.FillColor.color = done ? Green : Blue;
            row.FillColor.enabled = now > 0;
            row.Fill.sizeDelta = new Vector2(Mathf.Max(30f, row.Width * now / target), 30);
        }

        Text _showBig;

        void BuildPages()
        {
            _pages = Group("Pages", _safe).gameObject;
            IconButton("back", _pages.transform, new Vector2(0, 1), new Vector2(44, -44), 124, Tap.Back);

            // Rider and ride: one card under the 3D view.
            var show = Card("Show", 700);
            _show = show.gameObject;
            _showName = Words(show.transform, 96, Ink, 0, -160, 800);
            _showPower = Words(show.transform, 50, Soft, 0, -290, 940);
            _showBig = Words(show.transform, 41, Hot, 0, -312, 960);
            for (int i = 0; i < 10; i++) _dots.Add(Box("Dot", show.transform, _dot, Grey, Top, Top, new Vector2((i - 3.5f) * 44f, -400), new Vector2(26, 26)));
            _showButton = TextButton("Choose", show.transform, new Vector2(0, -470), new Vector2(760, 170), Green, 80, Tap.Bought, UseShown);
            _showButtonText = _showButton.GetComponentInChildren<Text>();
            _showSpecial = MakeRow(show.transform, -466, 880, 46);
            _showThen = Words(show.transform, 52, Ink, 0, -590, 900);
            _rideTabs = Group("Ride tabs", show.transform).gameObject;
            for (int i = 0; i < 3; i++)
            {
                var ride = (RideKind)i;
                _rideFaces.Add(TextButton(ride.ToString(), _rideTabs.transform, new Vector2((i - 1) * 270f, -276), new Vector2(250, 96), Blue, 50, Tap.Changed, () => { ShownRide = ride; return true; }));
            }
            for (int k = -1; k <= 1; k += 2)
            {
                int step = k;
                var b = IconButton(k < 0 ? "left" : "right", show.transform, Top, new Vector2(k * 420f, 330), 140, Tap.Changed);
                b.Try = () => { Turn(step); return true; };
            }

            BuildPowers();
            BuildMissions();
            BuildDaily();

            _tabs = Group("Tabs", _pages.transform).gameObject;
            string[] names = { "Riders", "Rides", "Powers", "Coins" };
            for (int i = 0; i < 4; i++)
            {
                var page = Page.Riders + i;
                var face = TextButton(names[i], _tabs.transform, Vector2.zero, new Vector2(242, 104), Blue, 52, Tap.Changed, () => { OpenPage(page); return true; });
                face.rectTransform.anchorMin = face.rectTransform.anchorMax = Bottom;
                _tabFaces.Add(face);
            }

            _purse = Box("Purse", _safe, _round, Panel, Vector2.one, Vector2.one, new Vector2(-44, -54), new Vector2(330, 104)).gameObject;
            var coin = Box("Coin", _purse.transform, _dot, new Color(0.93f, 0.58f, 0f), Right, Right, new Vector2(-20, 0), new Vector2(68, 68));
            Box("Shine", coin.transform, _dot, Sun, Mid, Mid, Vector2.zero, new Vector2(50, 50));
            _titleCoins = Label("Coins", _purse.transform, 62, Color.white, Right, new Vector2(-104, 0), new Vector2(210, 84), TextAnchor.MiddleRight, false);

            // Title screen buttons, and the progress of the missions after a run.
            string[] icons = { "shop", "list", "gift" }, words = { "Shop", "Missions", "Daily" };
            Page[] pages = { Page.Riders, Page.Missions, Page.Daily };
            for (int i = 0; i < 3; i++)
            {
                var page = pages[i];
                var b = MakeButton(words[i], _title.transform, Bottom, new Vector2((i - 1) * 330f, 44), new Vector2(306, 190), Panel, Tap.Changed);
                b.Try = () => { OpenPage(page); return true; };
                Box("Icon", b.R, PowerIcons.ButtonSprite(icons[i]), Color.white, Mid, Mid, new Vector2(0, 28), new Vector2(92, 92));
                Label("Text", b.R, 46, Color.white, Bottom, new Vector2(0, 10), new Vector2(300, 60), TextAnchor.MiddleCenter, false).text = words[i];
                if (page != Page.Daily) continue;
                var dot = Box("New", b.R, _dot, Hot, Vector2.one, Vector2.one, new Vector2(-6, -6), new Vector2(46, 46));
                dot.rectTransform.pivot = Mid;
                _dailyDot = dot.gameObject;
            }
            var strip = Box("Missions", _over.transform, _round, new Color(0.97f, 0.99f, 1f, 0.97f), OverPlace, OverPlace, new Vector2(0, -430), new Vector2(820, 330));
            strip.rectTransform.pivot = Top;
            for (int i = 0; i < _overRows.Length; i++) _overRows[i] = MakeRow(strip.transform, -16 - i * 102, 740, 38);
            _pages.SetActive(false);
        }

        void BuildPowers()
        {
            var card = Card("Powers", 1500);
            _powersCard = card.gameObject;
            for (int i = 0; i < Powers.Count; i++)
            {
                var kind = (PowerKind)i;
                float y = -96 - i * 173;
                var face = Box("Face", card.transform, _dot, PowerIcons.ColorOf(kind), Top, Top, new Vector2(-420, y), new Vector2(130, 130));
                face.type = Image.Type.Simple;
                Box("Icon", face.transform, PowerIcons.ToSprite(kind), Color.white, Mid, Mid, Vector2.zero, new Vector2(94, 94));
                Words(card.transform, 52, Ink, -90, y - 4, 480, TextAnchor.MiddleLeft).text = PowerIcons.Names[i].TrimEnd('!');
                for (int k = 0; k < Powers.MaxLevel; k++)
                    _pips[i, k] = Box("Level", card.transform, _round, Grey, Top, Top, new Vector2(-296 + k * 78, y - 86), new Vector2(68, 30));
                _upgradeButtons[i] = TextButton("Up " + kind, card.transform, new Vector2(345, y - 6), new Vector2(270, 118), Green, 54, Tap.Bought, () => SaveData.Now.Upgrade(kind));
                _upgradePrices[i] = _upgradeButtons[i].GetComponentInChildren<Text>();
            }
        }

        void BuildMissions()
        {
            var card = Card("Missions card", 1560);
            _missionsCard = card.gameObject;
            var t = card.transform;
            Label("Head", t, 104, Sun, Top, new Vector2(0, 60), new Vector2(900, 130)).text = "Missions";
            _missionsBonus = Words(t, 56, Hot, 0, -76, 900);
            for (int i = 0; i < 3; i++) _missionRows[i] = MakeRow(t, -168 - i * 124, 900);
            _missionsPrize = Words(t, 42, Soft, 0, -540, 900);
            Words(t, 60, Ink, 0, -640, 900).text = "Special riders";
            for (int i = 0; i < 2; i++) _specialRows[i] = MakeRow(t, -734 - i * 124, 900);
            _stampsHead = Words(t, 60, Ink, 0, -1002, 900);
            for (int i = 0; i < Places.Count; i++)
            {
                int row = i / 5, n = row == 0 ? 5 : 4;
                float x = (i % 5 - (n - 1) * 0.5f) * 192f, y = -1096 - row * 172;
                _stampFaces[i] = Box("Stamp", t, _dot, Color.white, Top, Top, new Vector2(x, y), new Vector2(104, 104));
                _stampFaces[i].type = Image.Type.Simple;
                Box("Tick", _stampFaces[i].transform, PowerIcons.ButtonSprite("tick"), Color.white, Mid, Mid, Vector2.zero, new Vector2(64, 64));
                Words(t, 27, Ink, x, y - 110, 190).text = Worlds.Of((PlaceKind)i).Name;
            }
            Words(t, 34, Soft, 0, -1468, 940).text = $"Ride {Profile.StampMetres:0} m in a world for its stamp. All 9 give Rainbow rides!";
        }

        void BuildDaily()
        {
            var card = Card("Daily card", 1470);
            _dailyCard = card.gameObject;
            var t = card.transform;
            Label("Head", t, 104, Sun, Top, new Vector2(0, 60), new Vector2(900, 130)).text = "Daily gift";
            for (int i = 0; i < 7; i++)
            {
                bool last = i == 6;
                float x = i < 4 ? (i - 1.5f) * 236f : last ? 118f + 118f : (i - 4 - 1.5f) * 236f, y = i < 4 ? -96 : -306;
                _giftFaces[i] = Box("Day", t, _round, PaleBlue, Top, Top, new Vector2(x, y), new Vector2(last ? 456 : 220, 194));
                Words(_giftFaces[i].transform, 36, Soft, 0, -14, 210).text = "Day " + (i + 1);
                Words(_giftFaces[i].transform, last ? 72 : 62, Ink, 0, last ? -62 : -66, 300).text = Profile.Gifts[i].ToString("N0");
                _giftMarks[i] = Words(_giftFaces[i].transform, 32, Green, 0, -146, 210);
            }
            _giftButton = TextButton("Take gift", t, new Vector2(0, -530), new Vector2(760, 150), Green, 70, Tap.Bought, () => SaveData.Now.TakeGift(Today) > 0);
            _giftText = _giftButton.GetComponentInChildren<Text>();
            Label("Head", t, 90, Sun, Top, new Vector2(0, -748), new Vector2(900, 120)).text = "Daily challenge";
            Words(t, 44, Soft, 0, -890, 940).text = "Today everyone gets the same slope.";
            Words(t, 44, Soft, 0, -950, 940).text = "Rider powers and upgrades are off.";
            _dailyRow = MakeRow(t, -1040, 880, 46);
            _dailyBest = Words(t, 52, Ink, 0, -1170, 900);
            TextButton("Ride it", t, new Vector2(0, -1264), new Vector2(760, 170), Blue, 84, Tap.RideDaily);
        }

        // ---- Showing ----

        public void OpenPage(Page page)
        {
            // The shop opens on what the player uses now.
            if (Page < Page.Riders || Page > Page.Coins)
            {
                ShownRider = SaveData.Now.Who;
                for (int i = 0; i < 3; i++) _shownSkin[i] = SaveData.Now.Skin[i];
            }
            Page = page;
            bool open = page != Page.None;
            _pages.SetActive(open);
            _title.SetActive(!open);
            _purse.SetActive(true);
            RefreshPage();
        }

        /// <summary>Riders or skins, one step to the left or right.</summary>
        void Turn(int step)
        {
            if (Page == Page.Riders) ShownRider = (CharacterKind)(((int)ShownRider + step + Characters.Count) % Characters.Count);
            else { int i = (int)ShownRide; _shownSkin[i] = (_shownSkin[i] + step + Skins.CountOf(ShownRide)) % Skins.CountOf(ShownRide); }
        }

        /// <summary>The big button: choose what is owned, or buy it.</summary>
        bool UseShown()
        {
            var me = SaveData.Now;
            if (Page == Page.Riders) return me.Owns(ShownRider) ? me.Choose(ShownRider) : me.Buy(ShownRider);
            int skin = _shownSkin[(int)ShownRide];
            return me.OwnsSkin(ShownRide, skin) ? me.ChooseSkin(ShownRide, skin) : me.BuySkin(ShownRide, skin);
        }

        void RefreshPage()
        {
            var me = SaveData.Now;
            _titleCoins.text = me.Coins.ToString("N0");
            _titleCoins.fontSize = me.Coins < 100000 ? 62 : me.Coins < 1000000 ? 50 : 38;
            _dailyDot.SetActive(me.GiftReady(Today));
            bool riders = Page == Page.Riders, rides = Page == Page.Rides, shop = riders || rides || Page == Page.Powers || Page == Page.Coins;
            _show.SetActive(riders || rides);
            _powersCard.SetActive(Page == Page.Powers);
            _missionsCard.SetActive(Page == Page.Missions);
            _dailyCard.SetActive(Page == Page.Daily);
            _tabs.SetActive(shop);
            RefreshMoney();
            RefreshBoosters();
            if (!PageOpen) return;

            if (shop)
            {
                float top = 36f + (Page == Page.Powers ? 1500f : Page == Page.Coins ? 1390f : 700f);
                int tabs = _mayBuy ? 4 : 3;
                _tabFaces[3].gameObject.SetActive(_mayBuy);
                for (int i = 0; i < 4; i++)
                {
                    bool on = Page == Page.Riders + i;
                    _tabFaces[i].color = on ? Sun : Blue;
                    _tabFaces[i].rectTransform.anchoredPosition = new Vector2((i - (tabs - 1) * 0.5f) * 256f, top + 30f);
                }
            }
            if (riders)
            {
                var c = Characters.Of(ShownRider);
                _showName.text = c.Name;
                _showPower.text = c.Power;
                var big = BigPowers.Of(ShownRider);
                _showBig.text = "Double-tap: " + big.About.ToLowerInvariant();
                bool open = me.GoalDone(ShownRider);
                ShowButton(me.Owns(ShownRider), me.Who == ShownRider, c.Price, !open);
                if (!open) Fill(_showSpecial, c.GoalText, me.GoalProgress(ShownRider), c.Target);
                _showThen.text = c.IsSpecial ? "Then free!" : "Then " + c.Price.ToString("N0") + " coins";
            }
            else if (rides)
            {
                int skin = _shownSkin[(int)ShownRide];
                bool prize = skin == Skins.Prize;
                var look = Skins.Of(ShownRide, skin);
                _showName.text = look.Name;
                _showPower.text = look.About;
                for (int i = 0; i < 3; i++) _rideFaces[i].color = i == (int)ShownRide ? Sun : Blue;
                ShowButton(me.OwnsSkin(ShownRide, skin), me.Skin[(int)ShownRide] == skin, look.Price, prize);
                if (prize) Fill(_showSpecial, "Get all 9 world stamps", me.StampCount, Places.Count);
            }
            // The buttons for the three rides need some room.
            _showName.rectTransform.anchoredPosition = new Vector2(0, riders ? -100 : -72);
            _showPower.rectTransform.anchoredPosition = new Vector2(0, riders ? -232 : -194);
            _showBig.enabled = riders;
            if (rides) _showThen.text = "";
            _rideTabs.SetActive(rides);
            int count = riders ? Characters.Count : Skins.CountOf(ShownRide), at = riders ? (int)ShownRider : _shownSkin[(int)ShownRide];
            for (int i = 0; i < _dots.Count; i++)
            {
                _dots[i].enabled = i < count;
                _dots[i].color = i == at ? Hot : Grey;
                _dots[i].rectTransform.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * 44f, -400);
            }

            if (Page == Page.Powers)
                for (int i = 0; i < Powers.Count; i++)
                {
                    int level = me.Levels[i], price = Powers.UpgradePrice(level);
                    for (int k = 0; k < Powers.MaxLevel; k++) _pips[i, k].color = k < level ? Green : new Color(0.8f, 0.86f, 0.93f);
                    _upgradePrices[i].text = price > 0 ? price.ToString("N0") : "Max";
                    _upgradeButtons[i].color = price > 0 && me.Coins >= price ? Green : Grey;
                }

            if (Page == Page.Missions)
            {
                _missionsBonus.text = $"All your points x{me.ScoreScale:0.0}";
                for (int i = 0; i < 3; i++) Fill(_missionRows[i], Missions.Text(me.Set, i), me.MissionProgress[i], Missions.Target(me.Set, i));
                _missionsPrize.text = me.Set < Missions.MaxBonusSets ? $"Finish all 3: points x{me.ScoreScale + Missions.BonusPerSet:0.0} for ever" : $"Finish all 3: +{Missions.CoinsAfterLimit} coins";
                for (int i = 0; i < 2; i++)
                {
                    var who = i == 0 ? CharacterKind.Yuki : CharacterKind.Coco;
                    var c = Characters.Of(who);
                    Fill(_specialRows[i], c.Name + ": " + c.GoalText.ToLowerInvariant(), me.Owns(who) ? c.Target : me.GoalProgress(who), c.Target);
                }
                _stampsHead.text = $"World stamps {me.StampCount}/{Places.Count}";
                for (int i = 0; i < Places.Count; i++)
                {
                    bool got = me.HasStamp((PlaceKind)i);
                    var c = Color.Lerp(Worlds.Of((PlaceKind)i).SkyTop, Worlds.Of((PlaceKind)i).Haze, 0.35f);
                    _stampFaces[i].color = got ? new Color(c.r, c.g, c.b, 1f) : new Color(0.84f, 0.89f, 0.95f);
                    _stampFaces[i].transform.GetChild(0).gameObject.SetActive(got);
                }
            }

            if (Page == Page.Daily)
            {
                bool ready = me.GiftReady(Today);
                // After the seventh gift is taken the full row stays until the next day.
                int taken = !ready && me.GiftsTaken > 0 && me.NextGift == 0 ? 7 : me.NextGift;
                for (int i = 0; i < 7; i++)
                {
                    bool now = ready && i == taken;
                    _giftFaces[i].color = now ? Sun : i < taken ? new Color(0.8f, 0.94f, 0.86f) : PaleBlue;
                    _giftMarks[i].text = i < taken ? "Taken" : now ? "Today" : "";
                    _giftMarks[i].color = now ? Hot : Green;
                }
                _giftText.text = ready ? "Take gift" : "More tomorrow";
                _giftButton.color = ready ? Green : Grey;
                bool today = me.DailyDay == ChallengeDay;
                Fill(_dailyRow, $"Ride {Profile.DailyGoal:0} m: +{Profile.DailyCoins} coins", today ? me.DailyPaid ? (int)Profile.DailyGoal : (int)me.DailyDistance : 0, (int)Profile.DailyGoal);
                _dailyBest.text = today && me.DailyScore > 0 ? "Today's best: " + me.DailyScore.ToString("N0") : "No ride yet today";
            }
        }

        void ShowButton(bool owned, bool used, int price, bool special)
        {
            bool locked = special && !owned;
            _showButton.gameObject.SetActive(!locked);
            ShowRow(_showSpecial, locked);
            _showThen.enabled = locked;
            if (locked) return;
            _showButtonText.text = used ? "Riding now" : owned ? "Choose" : price.ToString("N0") + " coins";
            _showButton.color = used ? Grey : owned || SaveData.Now.Coins >= price ? Green : Grey;
        }

        static void ShowRow(Row row, bool on)
        {
            row.Name.enabled = row.Count.enabled = on;
            row.Fill.parent.gameObject.SetActive(on);
        }

        /// <summary>The missions as they were during this run, and what is new, one line after the other.</summary>
        public void ShowReport(RunReport report)
        {
            for (int i = 0; i < Missions.PerSet; i++) Fill(_overRows[i], Missions.Text(report.Set, i), report.Progress[i], Missions.Target(report.Set, i));
            _news = report.News;
            _plainNote = _overNote.text;
        }

        void CycleNews()
        {
            if (_news == null || _news.Count == 0) return;
            int n = (int)(_overAge / 1.8f) % (_news.Count + 1);
            string text = n < _news.Count ? _news[n] : _plainNote;
            if (_overNote.text != text) _overNote.text = text;
        }
    }
}
