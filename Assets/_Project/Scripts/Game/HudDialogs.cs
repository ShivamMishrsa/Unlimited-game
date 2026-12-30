using System;
using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    /// <summary>Questions and messages on top of everything else. Only the topmost one can be pressed.</summary>
    public sealed partial class Hud
    {
        sealed class Dialog
        {
            public GameObject Go;
            public RectTransform Card;
            public Text Body;
            public Action Back;             // the back button of the phone
            public Action<float> Tick;      // with the seconds since it opened
            public float Age;
        }

        struct Choice
        {
            public string Text; public Color Color; public Action Go;
            public Choice(string text, Color color, Action go) { Text = text; Color = color; Go = go; }
        }

        readonly List<Dialog> _dialogs = new List<Dialog>();
        public bool DialogOpen => _dialogs.Count > 0;

        /// <summary>The back button. True when a dialog used it.</summary>
        public bool DialogBack()
        {
            if (!DialogOpen) return false;
            _dialogs[_dialogs.Count - 1].Back?.Invoke();
            return true;
        }

        Dialog Blank(string head, Vector2 size)
        {
            var shade = Box("Dialog", transform, null, new Color(0.03f, 0.1f, 0.24f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var card = Box("Card", shade.transform, _round, Paper, Mid, Mid, Vector2.zero, size);
            Label("Head", card.transform, 108, Sun, Top, new Vector2(0, 62), new Vector2(980, 140)).text = head;
            var d = new Dialog { Go = shade.gameObject, Card = card.rectTransform };
            _dialogs.Add(d);
            return d;
        }

        Text Lines(Transform parent, string text, int size, Color color, float y, Vector2 box, TextAnchor align = TextAnchor.UpperCenter)
        {
            var t = Label("Body", parent, size, color, Top, new Vector2(0, y), box, align, false);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.lineSpacing = 1.12f;
            t.text = text;
            return t;
        }

        /// <summary>A text with buttons under it. Every button closes the dialog first. The last one is also the back button.</summary>
        Dialog Ask(string head, string text, float textHeight, params Choice[] choices)
        {
            var d = Blank(head, new Vector2(880, 130 + textHeight + choices.Length * 172));
            d.Body = Lines(d.Card, text, 52, Ink, -110, new Vector2(780, textHeight));
            for (int i = 0; i < choices.Length; i++)
            {
                var c = choices[i];
                Action go = () => { Shut(d); c.Go?.Invoke(); };
                var b = MakeButton(c.Text, d.Card, Top, new Vector2(0, -120 - textHeight - i * 172), new Vector2(740, 150), c.Color, Tap.Changed, go);
                Label("Text", b.R, 68, Color.white, Mid, Vector2.zero, new Vector2(740, 150)).text = c.Text;
                d.Back = go;
            }
            return d;
        }

        void Shut(Dialog d)
        {
            if (!_dialogs.Remove(d)) return;
            _buttons.RemoveAll(b => b.R.IsChildOf(d.Go.transform));
            d.Go.SetActive(false);
            Destroy(d.Go);
        }

        void TickDialogs()
        {
            // A dialog may close itself while it is ticked.
            for (int i = _dialogs.Count - 1; i >= 0; i--)
            {
                if (i >= _dialogs.Count) continue;
                var d = _dialogs[i];
                d.Age += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(d.Age / 0.18f);
                d.Card.localScale = Vector3.one * (0.82f + 0.18f * k * (2f - k));
                d.Tick?.Invoke(d.Age);
            }
        }

        // ---- The dialogs of the game ----

        public void Tell(string head, string text, Action done = null) => Ask(head, text, 60 + 66 * Mathf.CeilToInt(text.Length / 27f), new Choice("OK", Green, done));

        /// <summary>The second chance after a crash. It goes away by itself.</summary>
        public void OfferRevive(string head, int score, Action<bool> answer)
        {
            const float seconds = 7f;
            var d = Ask(head, $"Watch an ad and ride on\nwith your {score:N0} points?", 300, new Choice("Watch ad", Green, () => answer(true)), new Choice("No thanks", Grey, () => answer(false)));
            var back = Box("Time", d.Card, _round, PaleBlue, Top, Top, new Vector2(0, -330), new Vector2(740, 34));
            back.rectTransform.pivot = Top;
            var fill = Box("Fill", back.transform, _round, Hot, Left, Left, Vector2.zero, new Vector2(740, 34)).rectTransform;
            fill.pivot = Left;
            d.Tick = age =>
            {
                fill.sizeDelta = new Vector2(Mathf.Max(34f, 740f * (1f - age / seconds)), 34);
                if (age > seconds) d.Back();
            };
        }

        /// <summary>A moment of warning, so that nobody presses an ad by accident.</summary>
        public void AnnounceAd(Action done)
        {
            var d = Ask("Short ad", "Your score comes right after it.", 130);
            d.Tick = age => { if (age > 1.1f) { Shut(d); done(); } };
        }

        public void ShowPretendAd(float seconds, bool reward, Action<bool> done)
        {
            bool full = false;
            var d = Ask("TEST AD", "", 330, new Choice("Close", Grey, () => done(full)));
            d.Go.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 1f);
            d.Tick = age =>
            {
                full = age >= seconds;
                int left = Mathf.CeilToInt(seconds - age);
                d.Body.text = "A real ad will be here on a phone.\n\n" + (!reward ? "" : full ? "You get the reward!" : $"Reward in {left} s");
            };
        }

        public void AskTestPurchase(Product p, string price, Action buy) =>
            Ask("Test shop", $"{p.Name}\n{price}\n\nThis is a test. No real money is used.", 370, new Choice("Test buy", Green, buy), new Choice("Cancel", Grey, null));

        // ---- Age ----

        /// <summary>
        /// Asks for the year of birth in a neutral way: nothing is filled in, and nothing hints
        /// that some answer would be better.
        /// </summary>
        public void AskAge(Action<int> done, Action privacy)
        {
            var d = Blank("Hello!", new Vector2(900, 1330));
            Lines(d.Card, "What year were you born?", 62, Ink, -110, new Vector2(840, 90));
            string typed = "";
            var show = Label("Year", d.Card, 150, Ink, Top, new Vector2(0, -200), new Vector2(800, 170), TextAnchor.MiddleCenter, false);
            Image next = null;
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "left", "0", "Next" };
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                var at = new Vector2((i % 3 - 1) * 270f, -400 - i / 3 * 176);
                bool digit = key.Length == 1;
                var b = MakeButton("Key " + key, d.Card, Top, at, new Vector2(250, 156), digit ? PaleBlue : Grey, Tap.Changed);
                b.Try = () => Type(key);
                if (key == "left") Box("Icon", b.R, PowerIcons.ButtonSprite("left"), Color.white, Mid, Mid, Vector2.zero, new Vector2(80, 80));
                else Label("Text", b.R, digit ? 90 : 72, digit ? Ink : Color.white, Mid, Vector2.zero, new Vector2(250, 156), TextAnchor.MiddleCenter, !digit).text = key;
                if (key == "Next") next = b.R.GetComponent<Image>();
            }
            TextButton("Privacy", d.Card, new Vector2(0, -1140), new Vector2(420, 110), Blue, 54, Tap.Changed, () => { privacy(); return true; });
            Show();

            bool Good() => typed.Length == 4 && Ages.IsPossible(int.Parse(typed), DateTime.Now.Year);

            void Show()
            {
                show.text = typed.PadRight(4, '-');
                next.color = Good() ? Green : Grey;
            }

            bool Type(string key)
            {
                if (key == "Next")
                {
                    if (!Good()) return false;
                    Shut(d);
                    done(int.Parse(typed));
                    return true;
                }
                if (key == "left") { if (typed.Length == 0) return false; typed = typed.Substring(0, typed.Length - 1); }
                else if (typed.Length < 4) typed += key;
                else return false;
                Show();
                return true;
            }
        }

        // ---- Privacy and the numbers ----

        /// <param name="told">False before the age is known: then nothing may hint what an answer would change.</param>
        public void ShowPrivacy(bool told, bool choices, Action policy, Action change)
        {
            string text = "Your progress and your year of birth are saved on this phone. We do not send them to anyone.\n\nGoogle shows the ads, and it needs some data for that." + (told ? " Under 13 there are only ads you choose to watch, and they are not based on you." : "") + "\n\nPurchases go through the store of your phone.";
            var list = new List<Choice> { new Choice("Read it all", Blue, policy) };
            if (choices) list.Add(new Choice("Ad choices", Blue, change));
            list.Add(new Choice("OK", Green, null));
            var d = Ask("Privacy", text, 700, list.ToArray());
            d.Body.fontSize = 46;
        }

        public void ShowNumbers(string text, Action again)
        {
            var d = again != null ? Ask("Numbers", text, 900, new Choice("Ask age again", Blue, again), new Choice("OK", Green, null)) : Ask("Numbers", text, 900, new Choice("OK", Green, null));
            d.Body.fontSize = 42;
            d.Body.alignment = TextAnchor.UpperLeft;
        }
    }
}
