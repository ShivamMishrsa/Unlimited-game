using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    /// <summary>Score, danger meter, pop-up messages, title and game over screen.</summary>
    public sealed class Hud : MonoBehaviour
    {
        sealed class Popup { public Text Text; public float Age = 9f, Lift; public Color Color; }

        static readonly Color Ink = new Color(0.07f, 0.16f, 0.32f), Panel = new Color(0.05f, 0.13f, 0.28f, 0.62f), Sun = new Color(1f, 0.8f, 0.16f);

        Font _font;
        Sprite _round, _dot, _edge;
        RectTransform _safe;
        GameObject _play, _title, _over, _paused;
        Text _score, _multiplier, _coins, _distance, _overHead, _overScore, _overBest, _overNote, _overStats, _again, _start;
        RectTransform _dangerBall, _multiplierChip, _overCard;
        Image _dangerFill, _frost;
        readonly Popup[] _popups = new Popup[4];
        int _nextPopup, _shownScore = -1, _shownCoins = -1, _shownMetres = -1;
        float _overAge, _chipPop, _frostFlash, _hintAge;
        GameObject _hint;
        RectTransform _hand, _handRing;
        Image _hintTrail;
        Text _hintWord;
        Hint _hintShown;
        Image _dangerIcon, _dangerIconInner;
        static readonly Color[] DangerIcon = { Color.white, new Color(0.3f, 0.8f, 0.95f), new Color(0.36f, 0.38f, 0.52f) };

        public void Init()
        {
            _font = Resources.Load<Font>("GameFont");
            _round = MakeSprite(64, 24, false);
            _dot = MakeSprite(64, 32, false);
            _edge = MakeSprite(128, 0, true);

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            _frost = Box("Frost", transform, _edge, new Color(1, 1, 1, 0), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _safe = Group("Safe area", transform);
            BuildPlay();
            BuildHint();
            BuildTitle();
            BuildOver();
            _paused = Group("Paused", _safe).gameObject;
            Label("Text", _paused.transform, 130, Color.white, new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(900, 150)).text = "Paused";
            Label("Hint", _paused.transform, 76, Sun, new Vector2(0.5f, 0.47f), Vector2.zero, new Vector2(900, 100)).text = "Tap to go on";
            _paused.SetActive(false);
        }

        // ---- Building blocks ----

        static Sprite MakeSprite(int size, int radius, bool edge)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float a;
                    if (edge)
                    {
                        float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f), v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                        a = Mathf.SmoothStep(0f, 1f, (Mathf.Pow(Mathf.Pow(u, 4) + Mathf.Pow(v, 4), 0.25f) - 0.68f) / 0.4f);
                    }
                    else
                    {
                        float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                        a = Mathf.Clamp01(radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) + 0.5f);
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            float b = edge ? 0 : radius - 1;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static RectTransform Group(string label, Transform parent)
        {
            var r = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        Image Box(string label, Transform parent, Sprite sprite, Color color, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            var img = new GameObject(label, typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            img.type = sprite == _round || sprite == _dot ? Image.Type.Sliced : Image.Type.Simple;
            var r = img.rectTransform;
            r.anchorMin = min; r.anchorMax = max; r.pivot = (min + max) * 0.5f;
            r.anchoredPosition = pos; r.sizeDelta = size;
            return img;
        }

        Text Label(string label, Transform parent, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter, bool outline = true)
        {
            var t = new GameObject(label, typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = _font; t.fontSize = size; t.color = color; t.alignment = align; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos; r.sizeDelta = box;
            if (outline)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = Ink; o.effectDistance = new Vector2(size * 0.045f, -size * 0.045f);
                var s = t.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.07f, 0.16f, 0.32f, 0.55f); s.effectDistance = new Vector2(0, -size * 0.1f);
            }
            return t;
        }

        void BuildPlay()
        {
            _play = Group("Play", _safe).gameObject;
            var t = _play.transform;
            Vector2 tl = new Vector2(0, 1), tr = new Vector2(1, 1), tc = new Vector2(0.5f, 1);

            _score = Label("Score", t, 104, Color.white, tl, new Vector2(48, -44), new Vector2(500, 110), TextAnchor.MiddleLeft);
            var chip = Box("Multiplier", t, _round, Sun, tl, tl, new Vector2(48, -166), new Vector2(122, 70));
            _multiplierChip = chip.rectTransform;
            _multiplierChip.pivot = tl;
            _multiplier = Label("x", chip.transform, 50, Ink, Vector2.one * 0.5f, Vector2.zero, new Vector2(122, 70), TextAnchor.MiddleCenter, false);

            var coin = Box("Coin", t, _dot, new Color(0.93f, 0.58f, 0f), tr, tr, new Vector2(-48, -56), new Vector2(68, 68));
            Box("Shine", coin.transform, _dot, Sun, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(50, 50));
            _coins = Label("Coins", t, 72, Color.white, tr, new Vector2(-134, -48), new Vector2(300, 84), TextAnchor.MiddleRight);
            _distance = Label("Distance", t, 48, Color.white, tr, new Vector2(-48, -146), new Vector2(300, 60), TextAnchor.MiddleRight);

            var bar = Box("Danger", t, _round, Panel, tc, tc, new Vector2(0, -262), new Vector2(560, 44));
            _dangerFill = Box("Fill", bar.transform, _round, Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(32, 32));
            _dangerFill.rectTransform.pivot = new Vector2(0, 0.5f);
            var goal = Box("Rider", bar.transform, _dot, new Color(0.91f, 0.25f, 0.23f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(8, 0), new Vector2(50, 50));
            Box("Hat", goal.transform, _dot, new Color(1f, 0.54f, 0.12f), Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0, 0), new Vector2(28, 28));
            var ball = Box("Ball", bar.transform, _dot, new Color(0.55f, 0.72f, 0.92f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(72, 72));
            _dangerIcon = ball;
            _dangerIconInner = Box("Snow", ball.transform, _dot, Color.white, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(-3, 4), new Vector2(58, 58));
            _dangerBall = ball.rectTransform;
            _dangerBall.pivot = Vector2.one * 0.5f;

            for (int i = 0; i < _popups.Length; i++)
                _popups[i] = new Popup { Text = Label("Popup", t, 74, Color.white, new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(900, 100)) };
        }

        /// <summary>A hand that shows the gesture, with one word under it.</summary>
        void BuildHint()
        {
            Vector2 mid = Vector2.one * 0.5f, at = new Vector2(0.5f, 0.67f);
            var card = Box("Hint", _play.transform, _round, new Color(0.05f, 0.13f, 0.28f, 0.72f), at, at, Vector2.zero, new Vector2(400, 440));
            _hint = card.gameObject;
            _hintTrail = Box("Trail", card.transform, _dot, new Color(1f, 0.8f, 0.16f, 0.85f), mid, mid, new Vector2(0, 45), new Vector2(36, 220));
            _handRing = Box("Ring", card.transform, _dot, new Color(1f, 0.8f, 0.16f, 0.5f), mid, mid, new Vector2(0, 45), new Vector2(120, 120)).rectTransform;
            _hand = Group("Hand", card.transform);
            _hand.anchorMin = _hand.anchorMax = mid;
            _hand.sizeDelta = Vector2.zero;
            // The fingertip is at the origin of the hand.
            Color skin = Color.white, line = Ink;
            Piece(line, new Vector2(0, -52), new Vector2(66, 150)); Piece(line, new Vector2(26, -128), new Vector2(142, 126));
            Piece(line, new Vector2(-46, -118), new Vector2(62, 88));
            Piece(skin, new Vector2(0, -52), new Vector2(50, 134)); Piece(skin, new Vector2(26, -128), new Vector2(126, 110));
            Piece(skin, new Vector2(-46, -118), new Vector2(46, 72));
            for (int i = 0; i < 2; i++) Piece(new Color(0.78f, 0.85f, 0.94f), new Vector2(38 + i * 28, -96), new Vector2(6, 40));
            _hintWord = Label("Word", card.transform, 74, Color.white, new Vector2(0.5f, 1f), new Vector2(0, 58), new Vector2(380, 90));
            _hint.SetActive(false);

            void Piece(Color c, Vector2 pos, Vector2 size)
            {
                var img = Box("Piece", _hand, _round, c, mid, mid, pos, size);
                img.pixelsPerUnitMultiplier = 1f;
            }
        }

        public void ShowHint(Hint hint, RideKind ride)
        {
            if (hint == _hintShown) return;
            _hintShown = hint;
            _hintAge = 0f;
            _hint.SetActive(hint != Hint.None);
            _hintWord.text = Coach.Word(ride, hint);
        }

        void AnimateHint()
        {
            if (_hintShown == Hint.None) return;
            _hintAge += Time.unscaledDeltaTime;
            _hint.transform.localScale = Vector3.one * Mathf.Min(1f, 0.7f + _hintAge * 3f);
            const float y0 = 70f, reach = 80f;
            float loop = Mathf.Repeat(_hintAge, 0.85f) / 0.85f, move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(loop * 1.7f));
            bool side = _hintShown == Hint.Steer, tap = _hintShown == Hint.Tap;
            _hintTrail.enabled = !tap;
            _handRing.gameObject.SetActive(tap);
            Vector2 tip;
            if (side)
            {
                tip = new Vector2(Mathf.Sin(_hintAge * 4.2f) * 115f, y0);
                _hintTrail.rectTransform.sizeDelta = new Vector2(270, 34);
                _hintTrail.rectTransform.anchoredPosition = new Vector2(0, y0);
            }
            else if (tap)
            {
                float press = Mathf.Abs(Mathf.Sin(_hintAge * 6f));
                tip = new Vector2(0, y0 + press * 26f);
                _hand.localScale = Vector3.one * (1f + press * 0.08f);
                _handRing.localScale = Vector3.one * (1.5f - press * 0.8f);
            }
            else
            {
                float k = _hintShown == Hint.Up ? 1f : -1f, from = y0 - reach * k, to = y0 + reach * k;
                tip = new Vector2(0, Mathf.Lerp(from, to, move));
                _hintTrail.rectTransform.sizeDelta = new Vector2(34, Mathf.Abs(tip.y - from) + 34f);
                _hintTrail.rectTransform.anchoredPosition = new Vector2(0, (tip.y + from) * 0.5f);
            }
            _hand.anchoredPosition = tip;
        }

        void BuildTitle()
        {
            _title = Group("Title", _safe).gameObject;
            var name = Label("Name", _title.transform, 168, Color.white, new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(1000, 190));
            name.text = Application.productName;
            name.transform.localRotation = Quaternion.Euler(0, 0, 3f);
            _start = Label("Start", _title.transform, 86, Sun, new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(900, 110));
            _start.text = "Tap to ride";
            var help = Box("Help", _title.transform, _round, Panel, new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f), new Vector2(0, 40), new Vector2(940, 150));
            var h = Label("Text", help.transform, 41, Color.white, Vector2.one * 0.5f, Vector2.zero, new Vector2(900, 140), TextAnchor.MiddleCenter, false);
            h.text = "Drag to steer    Swipe up to jump\nSwipe down to duck    Tap in the air for a trick";
            h.lineSpacing = 1.15f;
        }

        void BuildOver()
        {
            _over = Group("Game over", _safe).gameObject;
            Vector2 mid = new Vector2(0.5f, 0.56f), top = new Vector2(0.5f, 1f);
            var card = Box("Card", _over.transform, _round, new Color(0.97f, 0.99f, 1f, 0.97f), mid, mid, Vector2.zero, new Vector2(820, 740));
            _overCard = card.rectTransform;
            _overHead = Label("Head", card.transform, 128, Sun, top, new Vector2(0, 74), new Vector2(900, 150));
            _overHead.transform.localRotation = Quaternion.Euler(0, 0, 2.5f);
            _overScore = Label("Score", card.transform, 190, Ink, top, new Vector2(0, -110), new Vector2(800, 200), TextAnchor.MiddleCenter, false);
            _overBest = Label("Best", card.transform, 54, new Color(0.35f, 0.47f, 0.65f), top, new Vector2(0, -308), new Vector2(800, 64), TextAnchor.MiddleCenter, false);
            var strip = Box("Note", card.transform, _round, new Color(0.88f, 0.94f, 1f), top, top, new Vector2(0, -398), new Vector2(720, 104));
            strip.rectTransform.pivot = top;
            _overNote = Label("Text", strip.transform, 58, new Color(0.91f, 0.33f, 0.16f), Vector2.one * 0.5f, Vector2.zero, new Vector2(700, 100), TextAnchor.MiddleCenter, false);
            _overStats = Label("Stats", card.transform, 48, Ink, top, new Vector2(0, -540), new Vector2(760, 150), TextAnchor.MiddleCenter, false);
            _overStats.lineSpacing = 1.25f;
            _again = Label("Again", _over.transform, 88, Color.white, new Vector2(0.5f, 0.17f), Vector2.zero, new Vector2(900, 110));
            _again.text = "Tap to ride again";
        }

        // ---- Screens ----

        public void ShowTitle() { _title.SetActive(true); _play.SetActive(false); _over.SetActive(false); }

        public void ShowPlay()
        {
            _title.SetActive(false); _play.SetActive(true); _over.SetActive(false);
            foreach (var p in _popups) { p.Age = 9f; p.Text.enabled = false; }
            _frostFlash = 0f;
            _hintShown = Hint.Tap;
            ShowHint(Hint.None, RideKind.Sled);
        }

        public void ShowPaused(bool on) => _paused.SetActive(on);

        public void ShowOver(RunSimulation sim, int oldBestScore, float oldBestDistance)
        {
            _over.SetActive(true);
            _play.SetActive(false);
            _overAge = 0f;
            _overHead.text = EndText(sim);
            _overScore.text = sim.Score.ToString("N0");
            bool best = sim.Score > oldBestScore;
            _overBest.text = best ? "New best score!" : "Best " + oldBestScore.ToString("N0");
            float missing = oldBestDistance - sim.S;
            if (oldBestDistance < 1f) _overNote.text = "First run done!";
            else if (missing <= 0f) _overNote.text = "Your longest ride yet!";
            else _overNote.text = $"Only {Mathf.CeilToInt(missing):N0} m short!";
            if (missing > 600f) _overNote.text = $"Longest ride: {oldBestDistance:N0} m";
            _overStats.text = $"{sim.S:N0} m    {sim.Coins} coins\n{sim.Tricks} tricks    {sim.NearMisses} near misses";
            Update();
        }

        static string EndText(RunSimulation sim)
        {
            var place = sim.Span.Place;
            if (sim.End == RunEnd.Caught) return place == PlaceKind.Snow ? "Snowballed!" : place == PlaceKind.River ? "Washed away!" : "Stormed!";
            if (sim.End == RunEnd.Fell) return place == PlaceKind.Snow ? "Into the ice!" : place == PlaceKind.River ? "Over the falls!" : "Long way down!";
            return "Wipeout!";
        }

        public void Say(string text, Color color)
        {
            var p = _popups[_nextPopup];
            _nextPopup = (_nextPopup + 1) % _popups.Length;
            // Older messages move up to make room.
            foreach (var old in _popups) old.Lift += 92f;
            p.Age = 0f; p.Lift = 0f; p.Color = color;
            p.Text.text = text;
            p.Text.enabled = true;
            p.Text.transform.SetAsLastSibling();
        }

        public void PopMultiplier() => _chipPop = 1f;
        public void Hit() => _frostFlash = 1f;

        public void Follow(RunSimulation sim, bool riding)
        {
            // Text is only rebuilt when the number changes.
            if (sim.Score != _shownScore) { _shownScore = sim.Score; _score.text = sim.Score.ToString("N0"); }
            if (sim.Coins != _shownCoins) { _shownCoins = sim.Coins; _coins.text = sim.Coins.ToString(); }
            int metres = (int)sim.S;
            if (metres != _shownMetres) { _shownMetres = metres; _distance.text = metres.ToString("N0") + " m"; }
            _multiplier.text = sim.Multiplier == 1 ? "x1" : sim.Multiplier == 2 ? "x2" : sim.Multiplier == 3 ? "x3" : sim.Multiplier == 4 ? "x4" : "x5";

            float close = 1f - Mathf.Clamp01(sim.DangerDistance / Tuning.DangerMax);
            float w = Mathf.Lerp(20f, 520f, close);
            _dangerBall.anchoredPosition = new Vector2(w, 0);
            _dangerBall.localRotation = Quaternion.Euler(0, 0, -sim.S * 60f);
            _dangerIconInner.color = DangerIcon[(int)sim.Span.Place];
            _dangerFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(32f, w), 32f);
            _dangerFill.color = Color.Lerp(new Color(0.45f, 0.82f, 1f), new Color(1f, 0.27f, 0.2f), Mathf.InverseLerp(0.4f, 0.8f, close));

            _frostFlash = Mathf.Max(0f, _frostFlash - Time.deltaTime * 2.2f);
            float near = riding ? sim.DangerCloseness : 0f;
            _frost.color = new Color(1f, 1f, 1f, Mathf.Clamp01(_frostFlash * 0.75f + near * (0.62f + 0.12f * Mathf.Sin(Time.time * 9f))));
        }

        void Update()
        {
            var area = Screen.safeArea;
            _safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);

            _chipPop = Mathf.Max(0f, _chipPop - Time.deltaTime * 3f);
            _multiplierChip.localScale = Vector3.one * (1f + _chipPop * 0.45f);
            float pulse = 1f + 0.045f * Mathf.Sin(Time.time * 5f);
            _start.transform.localScale = _again.transform.localScale = Vector3.one * pulse;

            if (_over.activeSelf)
            {
                _overAge += Time.deltaTime;
                float k = Mathf.Clamp01(_overAge / 0.28f), back = 1f + 1.7f * Mathf.Pow(k - 1f, 3) + 0.7f * Mathf.Pow(k - 1f, 2);
                _overCard.localScale = Vector3.one * Mathf.Max(0.01f, back);
            }
            AnimateHint();
            for (int i = 0; i < _popups.Length; i++)
            {
                var p = _popups[i];
                if (p.Age > 1f) { if (p.Text.enabled) p.Text.enabled = false; continue; }
                p.Age += Time.deltaTime;
                float pop = Mathf.Min(1f, p.Age / 0.12f);
                p.Text.transform.localScale = Vector3.one * (0.6f + 0.4f * pop);
                p.Text.rectTransform.anchoredPosition = new Vector2(0, p.Lift + p.Age * 60f);
                p.Text.enabled = _hintShown == Hint.None;   // the hint card uses the same place
                p.Text.color = new Color(p.Color.r, p.Color.g, p.Color.b, Mathf.Clamp01((1f - p.Age) * 3f));
            }
        }
    }
}
