using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    /// <summary>The first screen: name, next goals, the big ride button and four doors to the other pages.</summary>
    public sealed partial class Hud
    {
        static readonly Color Purple = new Color(0.55f, 0.34f, 0.91f), Glass = new Color(0.04f, 0.1f, 0.25f, 0.72f);

        sealed class Goal { public Text Name, Count; public RectTransform Fill; public Image Color; }

        const float GoalWidth = 800f;
        readonly Goal[] _goals = new Goal[2];
        RectTransform _rideLook;
        Text _bestText;
        GameObject _bestCup;

        void BuildTitle()
        {
            _title = Group("Title", _safe).gameObject;
            var t = _title.transform;
            var name = Label("Name", t, 184, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -196), new Vector2(1060, 210));
            name.text = Application.productName;
            name.resizeTextForBestFit = true; name.resizeTextMaxSize = 184; name.resizeTextMinSize = 60;      // the name may still change
            name.horizontalOverflow = HorizontalWrapMode.Wrap; name.verticalOverflow = VerticalWrapMode.Truncate;
            name.transform.localRotation = Quaternion.Euler(0, 0, 4f);
            IconButton("gear", t, new Vector2(0, 1), new Vector2(44, -44), 124, Tap.Settings);

            // The next goals; a tap shows all of them.
            var goals = MakeButton("Next goals", t, Bottom, new Vector2(0, 462), new Vector2(900, 296), Glass, Tap.Changed);
            goals.Try = () => { OpenPage(Page.Missions); return true; };
            Line(goals.R, 50, Color.white, TextAnchor.MiddleLeft, -14).text = "Next goals";
            _bestText = Line(goals.R, 50, Sun, TextAnchor.MiddleRight, -14);
            _bestCup = Box("Cup", goals.R, PowerIcons.ButtonSprite("cup"), Color.white, Top, Top, new Vector2(0, -20), new Vector2(54, 54)).gameObject;
            for (int i = 0; i < _goals.Length; i++)
            {
                float y = -86 - i * 98;
                var g = _goals[i] = new Goal { Name = Line(goals.R, 42, Color.white, TextAnchor.MiddleLeft, y), Count = Line(goals.R, 42, Sun, TextAnchor.MiddleRight, y) };
                var back = Box("Bar", goals.R, _round, new Color(1f, 1f, 1f, 0.2f), Top, Top, new Vector2(0, y - 60), new Vector2(GoalWidth, 24));
                g.Color = Box("Fill", back.transform, _round, Sun, Left, Left, Vector2.zero, new Vector2(24, 24));
                back.pixelsPerUnitMultiplier = g.Color.pixelsPerUnitMultiplier = 2f;
                g.Fill = g.Color.rectTransform;
                g.Fill.pivot = Left;
            }

            // The big button has a dark edge below and a light one above, so it looks thick.
            var ride = MakeButton("Ride", t, Bottom, new Vector2(0, 244), new Vector2(720, 190), Color.clear, Tap.Ride);
            _rideLook = Group("Look", ride.R);
            Box("Edge", _rideLook, _round, new Color(0.06f, 0.42f, 0.2f), Mid, Mid, new Vector2(0, -12), new Vector2(720, 184));
            Box("Shine", _rideLook, _round, new Color(0.56f, 0.95f, 0.6f), Mid, Mid, new Vector2(0, 8), new Vector2(720, 172));
            Box("Face", _rideLook, _round, new Color(0.17f, 0.73f, 0.36f), Mid, Mid, new Vector2(0, 2), new Vector2(720, 160));
            Box("Icon", _rideLook, PowerIcons.ButtonSprite("play"), Color.white, Mid, Mid, new Vector2(-190, 4), new Vector2(104, 104));
            foreach (var img in _rideLook.GetComponentsInChildren<Image>()) img.pixelsPerUnitMultiplier = 0.42f;       // rounder corners
            goals.R.GetComponent<Image>().pixelsPerUnitMultiplier = 0.6f;
            Label("Text", _rideLook, 128, Color.white, Mid, new Vector2(60, 4), new Vector2(400, 150)).text = "RIDE";

            string[] icons = { "shop", "rider", "list", "gift" }, words = { "Shop", "Riders", "Missions", "Daily" };
            Page[] pages = { Page.Rides, Page.Riders, Page.Missions, Page.Daily };
            Color[] colors = { Blue, Purple, Green, new Color(0.94f, 0.38f, 0.24f) };
            for (int i = 0; i < 4; i++)
            {
                var page = pages[i];
                var b = MakeButton(words[i], t, Bottom, new Vector2((i - 1.5f) * 232f, 24), new Vector2(190, 196), Color.clear, Tap.Changed);
                b.Try = () => { OpenPage(page); return true; };
                Box("Edge", b.R, _round, Color.Lerp(colors[i], Color.black, 0.35f), Top, Top, new Vector2(0, -10), new Vector2(136, 132));
                var face = Box("Face", b.R, _round, colors[i], Top, Top, Vector2.zero, new Vector2(136, 132));
                foreach (var img in b.R.GetComponentsInChildren<Image>()) img.pixelsPerUnitMultiplier = 0.6f;
                Box("Icon", face.transform, PowerIcons.ButtonSprite(icons[i]), Color.white, Mid, Mid, Vector2.zero, new Vector2(88, 88));
                Label("Text", b.R, 42, Color.white, Bottom, new Vector2(0, -6), new Vector2(230, 56)).text = words[i];
                if (page != Page.Daily) continue;
                var dot = Box("New", face.transform, _dot, Hot, Vector2.one, Vector2.one, new Vector2(-4, -4), new Vector2(46, 46));
                dot.rectTransform.pivot = Mid;
                Box("Middle", dot.transform, _dot, Color.white, Mid, Mid, Vector2.zero, new Vector2(18, 18));
                _dailyDot = dot.gameObject;
            }
        }

        Text Line(Transform parent, int size, Color color, TextAnchor side, float y) =>
            Label("Line", parent, size, color, Top, new Vector2(0, y), new Vector2(GoalWidth, size * 1.3f), side, false);

        void RefreshHome()
        {
            var me = SaveData.Now;
            _bestCup.SetActive(me.BestScore > 0);
            _bestText.text = me.BestScore > 0 ? me.BestScore.ToString("N0") : "";
            if (me.BestScore > 0) _bestCup.GetComponent<RectTransform>().anchoredPosition = new Vector2(GoalWidth * 0.5f - _bestText.preferredWidth - 44f, -20);
            // What is still open comes first.
            int row = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < Missions.PerSet && row < _goals.Length; i++)
                {
                    int now = me.MissionProgress[i], target = Missions.Target(me.Set, i);
                    bool done = now >= target;
                    if (done != (pass == 1)) continue;
                    var g = _goals[row++];
                    g.Name.text = Missions.Text(me.Set, i);
                    g.Count.text = done ? "Done!" : now.ToString("N0") + "/" + target.ToString("N0");
                    g.Color.enabled = now > 0;
                    g.Color.color = g.Count.color = done ? new Color(0.45f, 0.95f, 0.6f) : row == 1 ? Sun : new Color(0.35f, 0.9f, 1f);
                    g.Fill.sizeDelta = new Vector2(Mathf.Max(24f, GoalWidth * Mathf.Min(1f, now / (float)target)), 24);
                }
        }
    }
}
