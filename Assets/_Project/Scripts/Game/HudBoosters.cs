using System.Collections.Generic;
using Slidventure.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Slidventure.Game
{
    /// <summary>The boosters for the next ride, on the title screen and after a run. One tap buys and chooses, the next one puts back.</summary>
    public sealed partial class Hud
    {
        sealed class BoosterButton { public BoosterKind Kind; public Button B; public Image Face, Chip; public Text Name, Note; public GameObject Coin; public bool Round; }

        readonly List<BoosterButton> _boosters = new List<BoosterButton>();
        static readonly Vector2 BoosterSize = new Vector2(306, 128);

        void BuildBoosters()
        {
            for (int i = 0; i < Boosters.Count; i++)
            {
                // Round and beside the rider on the title screen, in one row at the bottom after a run.
                MakeRound((BoosterKind)i, new Vector2(30, 290 - i * 200));
                MakeBooster((BoosterKind)i, _over.transform, Bottom, new Vector2((i - 1) * 324f, 36));
            }
        }

        void MakeBooster(BoosterKind kind, Transform parent, Vector2 anchor, Vector2 pos)
        {
            var b = MakeButton("Booster " + kind, parent, anchor, pos, BoosterSize, Panel, Tap.Changed);
            var power = Boosters.PowerOf(kind);
            var face = Box("Face", b.R, _dot, PowerIcons.ColorOf(power), Left, Left, new Vector2(12, 0), new Vector2(100, 100));
            face.type = Image.Type.Simple;
            Box("Icon", face.transform, PowerIcons.ToSprite(power), Color.white, Mid, Mid, Vector2.zero, new Vector2(74, 74));
            var it = new BoosterButton
            {
                Kind = kind, B = b, Face = b.R.GetComponent<Image>(),
                Name = Label("Name", b.R, 44, Color.white, Left, new Vector2(122, 24), new Vector2(180, 56), TextAnchor.MiddleLeft, false),
                Note = Label("Note", b.R, 38, Sun, Left, new Vector2(122, -28), new Vector2(180, 50), TextAnchor.MiddleLeft, false)
            };
            it.Name.text = Boosters.Names[(int)kind];
            var coin = Box("Coin", b.R, _dot, new Color(0.93f, 0.58f, 0f), Left, Left, new Vector2(122, -28), new Vector2(40, 40));
            Box("Shine", coin.transform, _dot, Sun, Mid, Mid, Vector2.zero, new Vector2(29, 29));
            it.Coin = coin.gameObject;
            b.Try = () => PressBooster(it);
            _boosters.Add(it);
        }

        void MakeRound(BoosterKind kind, Vector2 pos)
        {
            var b = MakeButton("Booster " + kind, _title.transform, Left, pos, new Vector2(150, 186), Color.clear, Tap.Changed);
            var power = Boosters.PowerOf(kind);
            var ring = Box("Ring", b.R, _dot, Color.white, Top, Top, Vector2.zero, new Vector2(144, 144));
            var face = Box("Face", ring.transform, _dot, PowerIcons.ColorOf(power), Mid, Mid, Vector2.zero, new Vector2(124, 124));
            ring.type = face.type = Image.Type.Simple;
            Box("Icon", face.transform, PowerIcons.ToSprite(power), Color.white, Mid, Mid, Vector2.zero, new Vector2(88, 88));
            var chip = Box("Chip", b.R, _dot, Ink, Bottom, Bottom, Vector2.zero, new Vector2(150, 54));
            var coin = Box("Coin", chip.transform, _dot, new Color(0.93f, 0.58f, 0f), Left, Left, new Vector2(12, 0), new Vector2(36, 36));
            Box("Shine", coin.transform, _dot, Sun, Mid, Mid, Vector2.zero, new Vector2(26, 26));
            var it = new BoosterButton { Kind = kind, B = b, Face = ring, Chip = chip, Round = true, Coin = coin.gameObject,
                Note = Label("Note", chip.transform, 36, Sun, Mid, Vector2.zero, new Vector2(150, 50), TextAnchor.MiddleCenter, false) };
            b.Try = () => PressBooster(it);
            _boosters.Add(it);
        }

        bool PressBooster(BoosterButton it)
        {
            var me = SaveData.Now;
            it.B.Does = Tap.Changed;
            if (me.BoosterReady(it.Kind)) return me.ChooseBooster(it.Kind, false);
            if (me.BoostersOf(it.Kind) == 0)
            {
                if (!me.BuyBooster(it.Kind)) return false;
                it.B.Does = Tap.Bought;
            }
            return me.ChooseBooster(it.Kind, true);
        }

        void RefreshBoosters()
        {
            var me = SaveData.Now;
            foreach (var it in _boosters)
            {
                int has = me.BoostersOf(it.Kind), price = Boosters.PriceOf(it.Kind);
                bool ready = me.BoosterReady(it.Kind), buy = has == 0;
                if (it.Round)
                {
                    it.Face.color = ready ? new Color(0.35f, 0.95f, 0.5f) : Color.white;
                    it.Chip.color = ready ? Green : Ink;
                    it.Note.text = ready ? "Ready!" : buy ? price.ToString("N0") : "Have " + has;
                    it.Note.color = ready ? Color.white : !buy || me.Coins >= price ? Sun : new Color(1f, 0.62f, 0.55f);
                    it.Coin.SetActive(buy && !ready);
                    it.Note.rectTransform.anchoredPosition = new Vector2(buy && !ready ? 20 : 0, 0);
                    continue;
                }
                it.Face.color = ready ? Green : Panel;
                it.Name.color = Color.white;
                it.Note.text = ready ? "Ready!" : buy ? price.ToString("N0") : "You have " + has;
                it.Note.color = ready ? Color.white : !buy || me.Coins >= price ? Sun : new Color(1f, 0.62f, 0.55f);
                it.Note.fontSize = ready || buy ? 40 : 32;
                it.Coin.SetActive(buy && !ready);
                it.Note.rectTransform.anchoredPosition = new Vector2(buy && !ready ? 170 : 122, -28);
            }
        }
    }
}
