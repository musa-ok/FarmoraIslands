using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The lucky cards page, the whole screen: a meadow with a road that winds forward and up through the twenty stages
/// (four rows of five, a chest at the end of each row, the big golden chest at the top), the farmer standing on the
/// stage being played and hopping on to the next one; the pot at the top; at the bottom a wooden board with the four
/// cards, or what can be done now (start, take the pot or go on, go on for emeralds after a bomb). Rules: Cards.
/// </summary>
public partial class Hud
{
    bool cardBusy; int cardHopFrom = -1;
    RectTransform cardsDot;
    static readonly Color CardBack = new Color32(0x6A, 0x3C, 0xD8, 255), CardBackDark = new Color32(0x45, 0x22, 0x9A, 255),
        CardRed = new Color32(0xF0, 0x4A, 0x3E, 255), CardRedDark = new Color32(0xA8, 0x22, 0x1E, 255), CardFace = new Color32(0xFF, 0xF4, 0xDA, 255);

    static Text Bold(Text t, Color edge, float d = 3f)
    {
        var o = t.gameObject.AddComponent<Outline>(); o.effectColor = edge; o.effectDistance = new Vector2(d, -d);
        var s = t.gameObject.AddComponent<Shadow>(); s.effectColor = edge; s.effectDistance = new Vector2(0, -d * 1.6f);
        return t;
    }

    /// <summary>The button on the left of the screen: two cards fanned out, a dot while a free run (or a run in progress) waits.</summary>
    void BuildCardsButton()
    {
        RectTransform face;
        UIKit.Button("cards", main, TL, TL, new Vector2(26, -1300), new Vector2(98, 98), CardBack, CardBackDark, 24, OpenCards, out face);
        var c0 = UIKit.Panel("c0", face, MC, MC, new Vector2(-12, 0), new Vector2(42, 58), CardFace, 8).rectTransform; c0.localRotation = Quaternion.Euler(0, 0, 14f);
        var c1 = UIKit.Panel("c1", face, MC, MC, new Vector2(10, 2), new Vector2(42, 58), Gold, 8).rectTransform; c1.localRotation = Quaternion.Euler(0, 0, -12f);
        UIKit.Label("q", c1, "?", 38, CardBackDark, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(42, 50));
        var bd = UIKit.Panel("dot", face, MC, MC, new Vector2(40, 40), new Vector2(48, 40), new Color(1f, 0.22f, 0.28f), 20);
        cardsDot = bd.rectTransform;
        cardsDotT = UIKit.Label("t", cardsDot, "", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(48, 40));
    }
    Text cardsDotT;

    /// <summary>The tickets in hand on the button (a "!" while a run waits to be finished).</summary>
    void TickCardsDot()
    {
        if (cardsDot == null) return;
        bool on = Cards.Tickets > 0 || Cards.Active;
        cardsDot.gameObject.SetActive(on);
        if (on) cardsDotT.text = Cards.Active ? "!" : Cards.Tickets > 99 ? "99+" : Cards.Tickets.ToString();
    }

    public void OpenCards() { cardBusy = false; BuildCards(); }

    /// <summary>A small picture of a bomb: a dark ball with a shine, a fuse and a spark.</summary>
    static void Bomb(Transform parent, Vector2 at, float size)
    {
        var fuse = UIKit.Panel("fuse", parent, MC, MC, at + new Vector2(size * 0.26f, size * 0.36f), new Vector2(size * 0.1f, size * 0.32f), new Color32(0x8A, 0x5A, 0x2A, 255), size * 0.05f).rectTransform;
        fuse.localRotation = Quaternion.Euler(0, 0, -35f);
        UIKit.Icon("cap", parent, UIKit.Dot, at + new Vector2(size * 0.18f, size * 0.26f), size * 0.26f, new Color32(0x55, 0x58, 0x66, 255));
        UIKit.Icon("ball", parent, UIKit.Dot, at, size * 0.78f, new Color32(0x2A, 0x2C, 0x38, 255));
        UIKit.Icon("shine", parent, UIKit.Dot, at + new Vector2(-size * 0.15f, size * 0.15f), size * 0.18f, new Color(1, 1, 1, 0.55f));
        var spark = UIKit.Icon("spark", parent, UIKit.Star, at + new Vector2(size * 0.4f, size * 0.52f), size * 0.3f, new Color32(0xFF, 0xB0, 0x2E, 255)).rectTransform;
        Tw.Run(60f, k => { if (spark != null) { spark.localScale = Vector3.one * (0.8f + 0.3f * Mathf.Sin(k * 60f * 18f)); spark.localRotation = Quaternion.Euler(0, 0, k * 60f * 200f); } }, null, 0, null, spark);
    }

    /// <summary>One card, face down: a violet back in a gold frame with a question mark.</summary>
    RectTransform CardBackFace(Transform win, int i, float x, float y, bool live)
    {
        var root = UIKit.Rect("card" + i, win, MC, MC, new Vector2(x, y), new Vector2(200, 300));
        var back = UIKit.Rect("back", root, MC, MC, Vector2.zero, new Vector2(200, 300));
        UIKit.Panel("lip", back, MC, MC, new Vector2(0, -8), new Vector2(200, 300), CardBackDark, 26);
        UIKit.Panel("rim", back, MC, MC, Vector2.zero, new Vector2(200, 300), Gold, 26, true);
        UIKit.Panel("face", back, MC, MC, Vector2.zero, new Vector2(180, 280), CardBack, 20);
        UIKit.Panel("in", back, MC, MC, Vector2.zero, new Vector2(154, 254), new Color(1, 1, 1, 0.12f), 16);
        Bold(UIKit.Label("q", back, "?", 130, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 4), new Vector2(180, 170)), CardBackDark, 4f);
        for (int s = 0; s < 4; s++) UIKit.Icon("s", back, UIKit.Star, new Vector2(s % 2 == 0 ? -60 : 60, s < 2 ? 106 : -106), 30, Gold);
        if (!live) { foreach (var im in back.GetComponentsInChildren<Graphic>()) im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.55f); return root; }
        var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        var img = UIKit.Img(root, null, new Color(0, 0, 0, 0), true); b.targetGraphic = img;
        b.onClick.AddListener(() => PickCard(i));
        // they hover gently, each a little after the one before
        if (!quiet) { root.localScale = Vector3.zero; Tw.Run(0.3f, k => { if (root != null) root.localScale = Vector3.one * k; }, null, 0.05f + i * 0.07f, Tw.OutBack, root); }
        float ph = i * 0.8f;
        Tw.Run(600f, k => { if (back != null) back.anchoredPosition = new Vector2(0, Mathf.Sin(k * 600f * 2.2f + ph) * 6f); }, null, 0.4f, null, back);
        return root;
    }

    /// <summary>Turns a card over to show what it was: a prize, or the bomb.</summary>
    void FlipCard(RectTransform root, bool bomb, int stage, float delay, bool dim)
    {
        if (root == null) return;
        Tw.Run(0.13f, k => { if (root != null) root.localScale = new Vector3(1f - k, 1f, 1f); }, () =>
        {
            if (root == null) return;
            var back = root.Find("back"); if (back != null) back.gameObject.SetActive(false);
            var front = UIKit.Rect("front", root, MC, MC, Vector2.zero, new Vector2(200, 300));
            UIKit.Panel("lip", front, MC, MC, new Vector2(0, -8), new Vector2(200, 300), bomb ? CardRedDark : UIKit.GreenDark, 26);
            UIKit.Panel("rim", front, MC, MC, Vector2.zero, new Vector2(200, 300), bomb ? CardRed : UIKit.Green, 26);
            UIKit.Panel("face", front, MC, MC, Vector2.zero, new Vector2(180, 280), bomb ? new Color32(0xFF, 0xD6, 0xCC, 255) : CardFace, 20);
            if (bomb) Bomb(front, new Vector2(0, 10), 150);
            else
            {
                int s = Mathf.Clamp(stage - 1, 0, Balance.CardStages - 1);
                UIKit.Icon("coin", front, Icons.Get("coin"), new Vector2(0, 40), 104);
                UIKit.Label("n", front, "+" + Loc.Num(Balance.CardCoins[s] * Mathf.Max(1, Save.D.cardUnit > 0 ? Save.D.cardUnit : Daily.CoinUnit)), 38, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -42), new Vector2(190, 50));
                if (Balance.CardGems[s] > 0) { UIKit.Icon("gem", front, Icons.Get("gem"), new Vector2(-34, -92), 46); UIKit.Label("g", front, "+" + Balance.CardGems[s], 34, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(30, -92), new Vector2(110, 44)); }
            }
            if (dim) foreach (var im in front.GetComponentsInChildren<Graphic>()) im.color = new Color(im.color.r, im.color.g, im.color.b, im.color.a * 0.55f);
            Tw.Run(0.15f, k => { if (root != null) root.localScale = new Vector3(k, 1f, 1f); }, null, 0, Tw.OutBack, root);
        }, delay, null, root);
    }

    void PickCard(int i)
    {
        if (cardBusy || !Cards.Active || Cards.Waiting || Cards.Lost || popup == null) return;
        int bomb = Cards.BombAt, stage = Cards.Stage, unit = Save.D.cardUnit;
        var res = Cards.Pick(i);
        if (res == Cards.Result.None) return;
        cardBusy = true;
        var win = popup.transform.Find("win");
        Haptics.Light(); Sfx.Tap();
        for (int c = 0; c < Balance.CardCount; c++)
        {
            var rt = win != null ? win.Find("card" + c) as RectTransform : null;
            if (rt == null) continue;
            var b = rt.GetComponent<Button>(); if (b != null) b.interactable = false;
            FlipCard(rt, c == bomb, stage, c == i ? 0f : 0.5f, c != i);
        }
        var picked = win != null ? win.Find("card" + i) as RectTransform : null;
        if (res == Cards.Result.Bomb)
        {
            Tw.After(0.3f, () =>
            {
                if (win == null) return;
                Sfx.Error(); Haptics.Medium();
                Tw.Punch(win, 0.06f, 0.45f);
                if (picked != null) for (int n = 0; n < 18; n++)
                {
                    float a = n * 0.35f, far = UnityEngine.Random.Range(140f, 320f);
                    var st = UIKit.Icon("boom", win, UIKit.Star, Vector2.zero, UnityEngine.Random.Range(40f, 80f), n % 2 == 0 ? new Color32(0xFF, 0x8A, 0x1E, 255) : new Color32(0xF0, 0x3A, 0x2E, 255)).rectTransform;
                    Vector2 from = picked.anchoredPosition, dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); st.anchoredPosition = from;
                    Tw.Run(0.7f, q => { if (st == null) return; st.anchoredPosition = from + dir * far * Tw.OutCubic(q); st.localScale = Vector3.one * (1f - q); st.localRotation = Quaternion.Euler(0, 0, q * 300f); }, () => { if (st != null) Destroy(st.gameObject); }, 0, null, st);
                }
            }, win);
        }
        else
        {
            Sfx.Coin();
            cardHopFrom = stage;            // the farmer hops on along the road when the page comes back
            if (picked != null)
            {
                var pop = Bold(UIKit.Label("plus", win, "+" + Loc.Num(Balance.CardCoins[stage - 1] * unit), 54, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(300, 70)), UIKit.GreenDark);
                var prt = pop.rectTransform; Vector2 from = picked.anchoredPosition + new Vector2(0, 120);
                Tw.Run(0.9f, q => { if (prt == null) return; prt.anchoredPosition = from + Vector2.up * 90f * Tw.OutCubic(q); pop.color = new Color(1, 1, 1, 1f - q * q); }, () => { if (prt != null) Destroy(prt.gameObject); }, 0.1f, null, prt);
            }
            if (res == Cards.Result.Checkpoint) Tw.After(0.5f, () => { Sfx.Unlock(); Haptics.Success(); }, win);
        }
        Tw.After(res == Cards.Result.Bomb ? 1.5f : 1.15f, () =>
        {
            cardBusy = false;
            if (popupKind == "cards") Reopen(BuildCards);
            if (res == Cards.Result.Grand)
            {
                Sfx.LevelUp(); Haptics.Success(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 90);
                Banner(Loc.T("cards_won"), "+" + Loc.Num(Cards.PotCoins(Balance.CardStages) + Balance.CardGrandCoins * unit) + " " + Loc.T("coins_word") + "   +" + (Cards.PotGems(Balance.CardStages) + Balance.CardGrandGems) + " " + Loc.T("gems_word") + "   +" + Balance.CardGrandChests + " " + Loc.T("chest2"), Gold, UIKit.OrangeDark, true, null);
            }
        }, win);
    }

    // ---- the page's road: four rows of five stages, the first row at the bottom, going left to right, then back
    float cardRow0, cardRowGap;
    Vector2 StageAt(int stage)
    {
        int r = Mathf.Clamp((stage - 1) / 5, 0, 3), c = (stage - 1) % 5;
        int col = r % 2 == 0 ? c : 4 - c;
        float shrink = 1f - r * 0.07f;          // further up is further away
        return new Vector2((-370f + col * 185f) * shrink, cardRow0 + r * cardRowGap);
    }
    static float StageScale(int stage) { return 1f - ((stage - 1) / 5) * 0.07f; }

    void BuildCards()
    {
        var g = Game.I;
        Shut();
        popupKind = "cards"; popupModal = true;
        var root = UIKit.Fill("popup_cards", popupLayer);
        popup = root.gameObject;
        InputCtl.Locked = true;
        var win = UIKit.Fill("win", root);
        float W = Mathf.Max(1000f, win.rect.width), H = Mathf.Max(1700f, win.rect.height);
        bool active = Cards.Active;
        int cleared = active ? Cards.Cleared : 0, now = active && !Cards.Waiting ? Cards.Stage : -1;
        System.Func<float, float> top = y => H * 0.5f - y;           // y measured down from the top of the page
        System.Func<float, float> bottom = y => -H * 0.5f + y;       // y measured up from the bottom

        // ---- the meadow under a sky, with hills on the horizon and tufts of grass
        // (the sky only behind the name and the pot; the hills sit on the line where it meets the meadow)
        UIKit.Img(UIKit.Fill("bg", win), null, new Color32(0x62, 0xC4, 0x48, 255), true);
        float horizon = top(330);
        var sky = UIKit.Img(UIKit.Rect("sky", win, MC, new Vector2(0.5f, 0f), new Vector2(0, horizon), new Vector2(W + 40, H * 0.5f - horizon + 20)), null, new Color32(0x86, 0xD8, 0xFF, 255));
        var light = UIKit.Img(UIKit.Rect("light", win, MC, new Vector2(0.5f, 1f), new Vector2(0, horizon), new Vector2(W + 40, H * 0.35f)), UIKit.Grad, new Color32(0xA6, 0xE6, 0x7A, 255));     // the meadow lighter far off
        System.Action<float, float, float, float, Color> oval = (x, y, w, h, c) => { var im = UIKit.Icon("hill", win, UIKit.Dot, new Vector2(x, y), 10, c); im.preserveAspect = false; im.rectTransform.sizeDelta = new Vector2(w, h); };
        oval(-380, horizon + 10, 900, 200, new Color32(0x9A, 0xDC, 0x6A, 255)); oval(380, horizon - 4, 1000, 180, new Color32(0x8E, 0xD6, 0x62, 255));
        oval(0, horizon - 40, 1500, 140, new Color32(0xA2, 0xE2, 0x72, 255));
        var rnd = new System.Random(5);
        for (int i = 0; i < 46; i++)
        {
            float x = (float)rnd.NextDouble() * W - W * 0.5f, y = (float)rnd.NextDouble() * (H - 900f) - H * 0.5f + 620f;
            oval(x, y, 40 + (float)rnd.NextDouble() * 40, 14 + (float)rnd.NextDouble() * 8, new Color32(0x4E, 0xAE, 0x3A, 255));
        }
        for (int i = 0; i < 3; i++)
        {
            // clouds drifting slowly
            var cl = UIKit.Rect("cloud", win, MC, MC, new Vector2(-300 + i * 330, top(150 + (i % 2) * 70)), new Vector2(10, 10));
            UIKit.Icon("a", cl, UIKit.Dot, new Vector2(-40, 0), 90, Color.white); UIKit.Icon("b", cl, UIKit.Dot, new Vector2(10, 16), 120, Color.white); UIKit.Icon("c", cl, UIKit.Dot, new Vector2(60, -2), 84, Color.white);
            float x0 = cl.anchoredPosition.x, y0 = cl.anchoredPosition.y, ph = i * 2f;
            Tw.Run(600f, k => { if (cl != null) cl.anchoredPosition = new Vector2(x0 + Mathf.Sin(k * 600f * 0.25f + ph) * 40f, y0); }, null, 0, null, cl);
        }

        // ---- the road, from the first stage at the bottom to the twentieth at the top
        cardRow0 = bottom(720f); cardRowGap = Mathf.Min(320f, (top(400f) - cardRow0) / 3f);
        System.Action<Vector2, Vector2, float> road = (a, b, wide) =>
        {
            Vector2 mid = (a + b) * 0.5f, d = b - a; float len = d.magnitude;
            var lip = UIKit.Panel("road2", win, MC, MC, mid + new Vector2(0, -6), new Vector2(len + wide, wide + 12), new Color32(0xB8, 0x8A, 0x52, 255), (wide + 12) * 0.5f).rectTransform;
            var face = UIKit.Panel("road", win, MC, MC, mid, new Vector2(len + wide, wide), new Color32(0xF4, 0xDD, 0xAA, 255), wide * 0.5f).rectTransform;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; lip.localRotation = face.localRotation = Quaternion.Euler(0, 0, ang);
            // little stones along its middle
            int n = Mathf.FloorToInt(len / 46f);
            for (int k = 1; k < n; k++) UIKit.Icon("dot", win, UIKit.Dot, Vector2.Lerp(a, b, k / (float)n), wide * 0.22f, new Color32(0xE0, 0xC0, 0x86, 255));
        };
        for (int sIdx = 1; sIdx < Balance.CardStages; sIdx++) road(StageAt(sIdx), StageAt(sIdx + 1), 64f * StageScale(sIdx + 1));
        {
            // light turning behind the big prize (under the road's last stages, not over them)
            var rays = UIKit.Rect("rays", win, MC, MC, StageAt(Balance.CardStages) + new Vector2(0, 40 * StageScale(Balance.CardStages)), new Vector2(10, 10));
            for (int rI = 0; rI < 12; rI++) { var ray = UIKit.Img(UIKit.Rect("r", rays, MC, new Vector2(0.5f, 0.125f), Vector2.zero, new Vector2(100, 250)), UIKit.Pointer, new Color(1f, 0.97f, 0.7f, 0.3f)); ray.rectTransform.localRotation = Quaternion.Euler(0, 0, rI * 30f); }
            Tw.Run(600f, q => { if (rays != null) rays.localRotation = Quaternion.Euler(0, 0, q * 600f * 18f); }, null, 0, null, rays);
            rays.SetSiblingIndex(win.Find("road2").GetSiblingIndex());
        }

        // ---- the stages: stone plates, green once passed, golden where the farmer stands; a chest at each row's end
        for (int i = 1; i <= Balance.CardStages; i++)
        {
            Vector2 at = StageAt(i); float k = StageScale(i);
            bool cp = Cards.IsCheckpoint(i), done = i <= cleared, cur = i == now, last = i == Balance.CardStages;
            var node = UIKit.Rect("st" + i, win, MC, MC, at, new Vector2(10, 10));
            node.localScale = Vector3.one * k;
            if (last)
            {
                // the big prize: a golden chest on a golden plate
                UIKit.Icon("base2", node, UIKit.Dot, new Vector2(0, -6), 200, new Color32(0xB8, 0x7A, 0x10, 255));
                UIKit.Icon("base", node, UIKit.Dot, Vector2.zero, 190, done ? UIKit.Green : (Color)Gold);
                var chest = UIKit.Icon("chest", node, Icons.Get(done ? "chestopen2" : "chest2"), new Vector2(0, 46), 220).rectTransform;
                Tw.Run(600f, q => { if (chest != null) chest.anchoredPosition = new Vector2(0, 46 + Mathf.Sin(q * 600f * 2.4f) * 8f); }, null, 0, null, chest);
                var tag = UIKit.Panel("tag", node, MC, MC, new Vector2(0, -122), new Vector2(330, 58), new Color32(0xC8, 0x2A, 0x3A, 255), 29).transform;
                Bold(UIKit.Label("t", tag, Loc.T("cards_won"), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(320, 50)), new Color32(0x6A, 0x0A, 0x14, 255), 2f);
                continue;
            }
            float size = cp ? 124 : 92;
            UIKit.Icon("lip", node, UIKit.Dot, new Vector2(0, -7), size, done ? UIKit.GreenDark : cur ? UIKit.OrangeDark : cp ? new Color32(0xB8, 0x7A, 0x10, 255) : new Color32(0x9A, 0x8C, 0x74, 255));
            UIKit.Icon("face", node, UIKit.Dot, Vector2.zero, size, done ? UIKit.Green : cur ? (Color)Gold : cp ? new Color32(0xFF, 0xD2, 0x5A, 255) : new Color32(0xEE, 0xE3, 0xCC, 255));
            UIKit.Icon("shine", node, UIKit.Dot, new Vector2(-size * 0.16f, size * 0.18f), size * 0.3f, new Color(1, 1, 1, 0.35f));
            if (cp)
            {
                UIKit.Icon("chest", node, Icons.Get(done ? "chestopen1" : "chest1"), new Vector2(0, 26), 130);
                // what the pot holds there
                var tag = UIKit.Panel("tag", node, MC, MC, new Vector2(0, -88), new Vector2(210, 50), new Color(1f, 1f, 1f, 0.92f), 25).transform;
                UIKit.Icon("c", tag, Icons.Get("coin"), new Vector2(-74, 0), 38);
                UIKit.Label("t", tag, Loc.Num(Cards.PotCoins(i)) + (Cards.PotGems(i) > 0 ? "  +" + Cards.PotGems(i) : ""), 28, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(24, 1), new Vector2(160, 44));
                if (Cards.PotGems(i) > 0) { var gt = tag.Find("t") as RectTransform; UIKit.Icon("g", tag, Icons.Get("gem"), new Vector2(84, 0), 30); }
            }
            else if (done) UIKit.Icon("ok", node, UIKit.Check, Vector2.zero, size * 0.6f, Color.white);
            else Bold(UIKit.Label("n", node, i.ToString(), 40, cur ? Color.white : new Color32(0x7A, 0x6A, 0x52, 255), TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(90, 60)), cur ? (Color)UIKit.OrangeDark : new Color(0, 0, 0, 0), cur ? 2f : 0.01f);
            if (cur)
            {
                var glow = UIKit.Icon("glow", node, UIKit.RingSp, Vector2.zero, size + 30, new Color(1f, 0.95f, 0.5f, 1f)).rectTransform;
                glow.SetAsFirstSibling();
                Tw.Run(600f, q => { if (glow != null) glow.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(q * 600f * 5f)); }, null, 0, null, glow);
            }
        }

        // ---- the farmer, on the stage being played (or the chest just reached); he hops on when a stage is passed
        int standOn = !active ? 1 : Cards.Waiting ? Mathf.Max(1, cleared) : Cards.Stage;
        var hero = UIKit.Rect("hero", win, MC, new Vector2(0.5f, 0.1f), StageAt(standOn) + new Vector2(0, 20), new Vector2(130, 150));
        UIKit.Icon("shadow", hero, UIKit.Dot, new Vector2(0, -60), 70, new Color(0, 0, 0, 0.25f)).rectTransform.sizeDelta = new Vector2(80, 26);
        UIKit.Icon("ring", hero, UIKit.Dot, new Vector2(0, 18), 122, Color.white);
        UIKit.Icon("rim", hero, UIKit.RingSp, new Vector2(0, 18), 132, Gold);
        UIKit.Icon("face", hero, Icons.Get("costume" + Mathf.Clamp(Save.D.costume, 0, Character.Costumes.Length - 1)), new Vector2(0, 22), 116);
        hero.localScale = Vector3.one * StageScale(standOn);
        Vector2 heroAt = StageAt(standOn) + new Vector2(0, 20);
        if (cardHopFrom >= 1 && cardHopFrom != standOn)
        {
            Vector2 from = StageAt(cardHopFrom) + new Vector2(0, 20); int fromStage = cardHopFrom;
            hero.anchoredPosition = from;
            Tw.Run(0.55f, q => { if (hero == null) return; hero.anchoredPosition = Vector2.Lerp(from, heroAt, Tw.InOut(q)) + Vector2.up * Mathf.Sin(q * Mathf.PI) * 90f; hero.localScale = Vector3.one * Mathf.Lerp(StageScale(fromStage), StageScale(standOn), q); }, () => { Sfx.Pop(1.1f); }, 0.1f, null, hero);
        }
        else Tw.Run(600f, q => { if (hero != null) hero.anchoredPosition = heroAt + Vector2.up * Mathf.Abs(Mathf.Sin(q * 600f * 2.6f)) * 10f; }, null, 0.7f, null, hero);
        cardHopFrom = -1;

        // ---- the top: the name on a plank, the close button, and the pot
        var plank = UIKit.Panel("head", win, MC, MC, new Vector2(0, top(92)), new Vector2(620, 112), PlankDark, 34).transform;
        UIKit.Panel("plank", plank, MC, MC, new Vector2(0, 6), new Vector2(620, 100), Plank, 32);
        Bold(UIKit.Label("t", plank, Loc.T("cards"), 60, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 8), new Vector2(600, 90)), PlankDark, 3f);
        RectTransform f;
        UIKit.Panel("xRim", win, MC, MC, new Vector2(W * 0.5f - 74, top(92)), new Vector2(108, 110), Color.white, 54);
        UIKit.Button("x", win, MC, MC, new Vector2(W * 0.5f - 74, top(90)), new Vector2(92, 92), UIKit.Pink, UIKit.PinkDark, 46, Close, out f);
        UIKit.Icon("i", f, UIKit.Cross, Vector2.zero, 56);
        var pot = UIKit.Panel("pot", win, MC, MC, new Vector2(-60, top(222)), new Vector2(620, 118), new Color(1f, 0.97f, 0.88f, 0.96f), 40).transform;
        // the tickets in hand, beside the pot
        var tp = UIKit.Panel("tickets", win, MC, MC, new Vector2(W * 0.5f - 118, top(222)), new Vector2(190, 96), new Color32(0x7A, 0x3E, 0xC8, 255), 40).transform;
        UIKit.Icon("i", tp, UIKit.Ticket, new Vector2(-46, 2), 92);
        Bold(UIKit.Label("t", tp, "x" + Cards.Tickets, 42, Color.white, TextAnchor.MiddleLeft, new Vector2(56, 1), new Vector2(110, 60)), new Color32(0x3A, 0x16, 0x6A, 255), 2f);
        int pc = active ? Cards.PotCoins(cleared) : 0, pg = active ? Cards.PotGems(cleared) : 0;
        UIKit.Label("t", pot, Loc.T("cards_pot"), 28, Soil, TextAnchor.MiddleCenter, new Vector2(0, 34), new Vector2(660, 40));
        UIKit.Icon("c", pot, Icons.Get("coin"), new Vector2(-170, -16), 62);
        Bold(UIKit.Label("cn", pot, Loc.Num(pc), 50, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-30, -14), new Vector2(200, 60)), new Color(1, 1, 1, 0.6f), 1.5f);
        UIKit.Icon("g", pot, Icons.Get("gem"), new Vector2(90, -16), 58);
        Bold(UIKit.Label("gn", pot, Loc.Num(pg), 50, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(220, -14), new Vector2(200, 60)), new Color(1, 1, 1, 0.6f), 1.5f);

        // ---- the board at the bottom: the cards, or what can be done now
        float boardY = bottom(318f);
        UIKit.Panel("board2", win, MC, MC, new Vector2(0, boardY - 10), new Vector2(W - 24, 600), PlankDark, 44);
        UIKit.Panel("board", win, MC, MC, new Vector2(0, boardY), new Vector2(W - 24, 590), Plank, 44, true);
        for (int gI = 0; gI < 3; gI++) UIKit.Panel("grain", win, MC, MC, new Vector2((gI - 1) * 40, boardY + 190 - gI * 170), new Vector2(W - 140, 8), new Color(1f, 0.85f, 0.6f, 0.18f), 4);
        var sign = UIKit.Panel("sign", win, MC, MC, new Vector2(0, boardY + 248), new Vector2(760, 76), new Color32(0xFF, 0xF4, 0xDA, 255), 38).transform;
        string msg = !active ? Loc.T("cards_rule1") : Cards.Waiting ? Loc.T("cards_check") : Cards.Lost ? Loc.T("cards_boom") : string.Format(Loc.T("cards_pick"), Cards.Stage);
        var mt = UIKit.Label("msg", sign, msg, 38, Cards.Lost ? new Color32(0xC8, 0x2A, 0x2A, 255) : UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(740, 70));
        if (mt.preferredWidth > 730f) mt.fontSize = Mathf.FloorToInt(38f * 730f / mt.preferredWidth);
        var odds = UIKit.Label("odds", win, Loc.T("cards_odds"), 27, new Color(1f, 0.93f, 0.8f, 1f), TextAnchor.MiddleCenter, new Vector2(0, boardY - 262), new Vector2(W - 60, 40));

        bool live = active && !Cards.Waiting && !Cards.Lost;
        if (live)
        {
            for (int i = 0; i < Balance.CardCount; i++) CardBackFace(win, i, -318 + i * 212, boardY + 14, true);
        }
        else if (!active)
        {
            UIKit.Label("r2", win, Loc.T("cards_rule2"), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, boardY + 150), new Vector2(W - 80, 44));
            UIKit.Label("r3", win, Loc.T("cards_rule3"), 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, boardY + 104), new Vector2(W - 80, 44));
            for (int i = 0; i < Balance.CardCount; i++) { var c = CardBackFace(win, i, -165 + i * 110, boardY - 30, false); c.localScale = Vector3.one * 0.5f; c.localRotation = Quaternion.Euler(0, 0, (i - 1.5f) * -8f); c.name = "deco" + i; }
            // tickets in hand, and the ways to more: buy one, or watch the day's three videos
            int have = Cards.Tickets;
            if (have > 0)
            {
                UIKit.Button("start", win, MC, MC, new Vector2(0, boardY - 170), new Vector2(620, 136), UIKit.Green, UIKit.GreenDark, 34, () =>
                {
                    if (Cards.Start()) { Sfx.Unlock(); Reopen(BuildCards); }
                }, out f);
                Bold(UIKit.Label("t", f, Loc.T("cards_play"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(40, 3), new Vector2(560, 70)), UIKit.GreenDark);
                UIKit.Icon("tk", f, UIKit.Ticket, new Vector2(-200, 2), 92);
                var st = (RectTransform)f.parent;
                Tw.Run(600f, q => { if (st != null) st.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(q * 600f * 4f)); }, null, 0, null, st);
            }
            else
            {
                Pack one = Store.Find("ticket1");
                UIKit.Button("buyticket", win, MC, MC, new Vector2(-216, boardY - 170), new Vector2(400, 136), UIKit.Green, UIKit.GreenDark, 34, () =>
                    Store.Buy(one, ok => { if (!ok) { StoreFailed(); return; } Sfx.Unlock(); Haptics.Success(); if (popupKind == "cards") Reopen(BuildCards); }), out f);
                Bold(UIKit.Label("t", f, Loc.T("cards_buy1"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(30, 24), new Vector2(330, 50)), UIKit.GreenDark);
                Bold(UIKit.Label("p", f, Store.PriceText(one), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(30, -26), new Vector2(330, 54)), UIKit.GreenDark);
                UIKit.Icon("tk", f, UIKit.Ticket, new Vector2(-148, 0), 80);
                bool done = Cards.AdTicketTaken;
                UIKit.Button("watch", win, MC, MC, new Vector2(216, boardY - 170), new Vector2(400, 136), done ? UIKit.Grey : UIKit.Blue, done ? UIKit.GreyDark : UIKit.BlueDark, 34, () =>
                {
                    if (Cards.AdTicketTaken) { Sfx.Error(); Toast(Loc.T("cards_tomorrow")); return; }
                    Ads.ShowRewarded("cards", () =>
                    {
                        bool got = Cards.WatchedAd();
                        if (got) { Sfx.Unlock(); Haptics.Success(); Toast("+1 " + Loc.T("ticket_word")); } else Sfx.Coin();
                        if (popupKind == "cards") Reopen(BuildCards);
                    });
                }, out f);
                if (done) Bold(UIKit.Label("t", f, Loc.T("cards_tomorrow"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(380, 60)), UIKit.GreyDark);
                else
                {
                    UIKit.Icon("ad", f, UIKit.Play, new Vector2(-150, 0), 46);
                    Bold(UIKit.Label("t", f, Loc.T("cards_watch"), 34, Color.white, TextAnchor.MiddleCenter, new Vector2(30, 24), new Vector2(330, 50)), UIKit.BlueDark);
                    // three dots: the videos watched today
                    for (int k = 0; k < Balance.CardAdsPerTicket; k++) UIKit.Icon("v" + k, f, UIKit.Dot, new Vector2(-10 + k * 46, -28), 30, k < Cards.AdsToday ? Color.white : new Color(1f, 1f, 1f, 0.3f));
                }
            }
        }
        else if (Cards.Waiting)
        {
            // a chest reached: take the pot home, or risk it on the next five
            UIKit.Icon("chest", win, Icons.Get("chestopen1"), new Vector2(-300, boardY + 80), 170);
            UIKit.Label("pl", win, Loc.T("cards_pot"), 32, new Color(1f, 0.93f, 0.8f, 1f), TextAnchor.MiddleLeft, new Vector2(60, boardY + 140), new Vector2(520, 44));
            UIKit.Icon("c", win, Icons.Get("coin"), new Vector2(-150, boardY + 76), 64);
            Bold(UIKit.Label("cn", win, Loc.Num(Cards.PotCoins(cleared)), 56, Color.white, TextAnchor.MiddleLeft, new Vector2(10, boardY + 78), new Vector2(250, 70)), PlankDark, 3f);
            UIKit.Icon("g", win, Icons.Get("gem"), new Vector2(190, boardY + 76), 60);
            Bold(UIKit.Label("gn", win, Loc.Num(Cards.PotGems(cleared)), 56, Color.white, TextAnchor.MiddleLeft, new Vector2(330, boardY + 78), new Vector2(200, 70)), PlankDark, 3f);
            UIKit.Label("risk", win, Loc.T("cards_risk"), 30, new Color32(0xFF, 0xD6, 0xC8, 255), TextAnchor.MiddleCenter, new Vector2(0, boardY - 20), new Vector2(W - 80, 44));
            UIKit.Button("take", win, MC, MC, new Vector2(-216, boardY - 160), new Vector2(400, 140), UIKit.Green, UIKit.GreenDark, 34, () =>
            {
                int coins = Cards.PotCoins(Cards.Cleared), gems = Cards.PotGems(Cards.Cleared);
                if (!Cards.CashOut()) return;
                Sfx.Cash(); Haptics.Success(); Fx.Confetti(g.player.Chest + Vector3.up, 50);
                Toast("+" + Loc.Num(coins) + " " + Loc.T("coins_word") + (gems > 0 ? "   +" + gems + " " + Loc.T("gems_word") : ""));
                Reopen(BuildCards);
            }, out f);
            Bold(UIKit.Label("t", f, Loc.T("cards_take"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(390, 70)), UIKit.GreenDark);
            UIKit.Button("goon", win, MC, MC, new Vector2(216, boardY - 160), new Vector2(400, 140), UIKit.Orange, UIKit.OrangeDark, 34, () => { Cards.GoOn(); Sfx.Tap(); Reopen(BuildCards); }, out f);
            Bold(UIKit.Label("t", f, Loc.T("cards_goon"), 48, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(390, 70)), UIKit.OrangeDark);
        }
        else
        {
            // a bomb: go on for emeralds (the same stage again, the pot kept), or give up
            Bomb(win, new Vector2(-300, boardY + 80), 190);
            Bold(UIKit.Label("t", win, Loc.T("cards_bomb"), 78, new Color32(0xFF, 0x6A, 0x4A, 255), TextAnchor.MiddleLeft, new Vector2(60, boardY + 120), new Vector2(560, 100)), new Color32(0x5A, 0x08, 0x08, 255), 4f);
            UIKit.Label("l", win, Loc.T("cards_lose") + "  (" + Loc.Num(Cards.PotCoins(cleared)) + " + " + Cards.PotGems(cleared) + " " + Loc.T("gems_word") + ")", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(60, boardY + 52), new Vector2(560, 40));
            UIKit.Label("l2", win, string.Format(Loc.T("cards_double"), Loc.Num(Cards.ReviveCost * 2)), 26, new Color(1f, 0.85f, 0.75f, 1f), TextAnchor.MiddleLeft, new Vector2(60, boardY + 10), new Vector2(560, 40));
            int cost = Cards.ReviveCost;
            UIKit.Button("revive", win, MC, MC, new Vector2(-216, boardY - 160), new Vector2(400, 140), UIKit.Green, UIKit.GreenDark, 34, () =>
            {
                if (Save.D.gems < Cards.ReviveCost) { Sfx.Error(); Toast(Loc.T("cards_nogems")); OpenPacks(); return; }
                if (!Cards.Revive()) return;
                Sfx.Unlock(); Haptics.Success();
                Reopen(BuildCards);
            }, out f);
            Bold(UIKit.Label("t", f, Loc.T("cards_revive"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 22), new Vector2(390, 60)), UIKit.GreenDark);
            UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(-48, -30), 46);
            UIKit.Label("p", f, Loc.Num(cost), 36, Color.white, TextAnchor.MiddleLeft, new Vector2(52, -30), new Vector2(160, 44));
            UIKit.Button("giveup", win, MC, MC, new Vector2(216, boardY - 160), new Vector2(400, 140), UIKit.Grey, UIKit.GreyDark, 34, () => { Cards.GiveUp(); Sfx.Tap(); Reopen(BuildCards); }, out f);
            Bold(UIKit.Label("t", f, Loc.T("cards_giveup"), 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(390, 70)), UIKit.GreyDark);
        }
        if (!quiet) { var cg = root.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f; Tw.Run(0.25f, q => { if (cg != null) cg.alpha = q; }, null, 0, null, root); }
    }
}
