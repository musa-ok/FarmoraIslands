using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The tutorial chip at the top of the screen (which lesson, how far), the nudges that go with a lesson, and the hand
/// that leads: when a lesson needs a button pressed (the first press of the action button, the upgrades button and
/// the upgrade to buy, the worker to hire, the map and its "go"), everything else goes dark and cannot be touched, and
/// an arrow and a line of text point at that one button until it is pressed.
/// </summary>
public partial class Hud
{
    RectTransform tutRoot, tutFill, shopBtn, mapBtn;
    Text tutStepT, tutT, tutProgT;
    const float TutBarW = 300f;
    /// <summary>The name a window gives the button its lesson wants pressed.</summary>
    const string TutTarget = "tut_target";
    RectTransform focusRoot, focusRing, focusHand, focusBubble, focusOn;
    readonly RectTransform[] focusDim = new RectTransform[4];
    Text focusText; float focusLook, focusT; bool tutMapUsed;

    /// <summary>For the test bot: what the tutorial points at now (the button's name), or null.</summary>
    public string FocusName => focusRoot != null && focusRoot.gameObject.activeSelf && focusOn != null ? focusOn.name : null;

    static bool HasTutTarget(Transform t) { return FindTut(t) != null; }
    static RectTransform FindTut(Transform t)
    {
        if (t == null) return null;
        foreach (var c in t.GetComponentsInChildren<RectTransform>()) if (c.name == TutTarget) return c;
        return null;
    }

    static Sprite focusSpot, focusHandFill, focusHandEdge;

    /// <summary>A white picture of the given size whose transparency comes from a function of the place (pixels from its middle, y up).</summary>
    static Sprite ShapeSprite(int n, System.Func<float, float, float> alpha)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f)) * 255f));
        t.SetPixels32(px); t.Apply(false, true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100);
    }
    static float SdCapsule(float px, float py, float ax, float ay, float bx, float by, float r)
    {
        float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }
    static float SdRound(float px, float py, float cx, float cy, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(px - cx) - (hx - r), qy = Mathf.Abs(py - cy) - (hy - r);
        return Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }
    /// <summary>A hand pointing down with its forefinger (in a 128-pixel square).</summary>
    static float SdHand(float x, float y)
    {
        float d = SdRound(x, y, 8, 14, 27, 24, 13);                     // the palm and the folded fingers
        d = Mathf.Min(d, SdCapsule(x, y, -9, 6, -9, -54, 11));            // the forefinger
        d = Mathf.Min(d, SdCapsule(x, y, 26, 14, 36, -10, 9));            // the thumb
        d = Mathf.Min(d, SdRound(x, y, 8, 46, 27, 10, 4));                // the cuff
        return d;
    }

    void BuildFocus()
    {
        if (focusSpot == null)
        {
            // a round light in the dark (dark at its edges, so that it joins the dark around it)
            focusSpot = ShapeSprite(256, (x, y) => { float r = Mathf.Sqrt(x * x + y * y) / 128f; return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.6f) / 0.24f)); });
            focusHandFill = ShapeSprite(128, (x, y) => 0.5f - SdHand(x, y) * 1.2f);
            focusHandEdge = ShapeSprite(128, (x, y) => 0.5f - (SdHand(x, y) - 6f) * 1.2f);
        }
        focusRoot = UIKit.Fill("tutfocus", safe);
        Color dark = new Color(0.02f, 0.04f, 0.12f, 0.74f);
        for (int i = 0; i < 4; i++) focusDim[i] = UIKit.Img(UIKit.Rect("dim" + i, focusRoot, MC, MC, Vector2.zero, Vector2.zero), null, dark, true).rectTransform;
        focusSpotRt = UIKit.Img(UIKit.Rect("spot", focusRoot, MC, MC, Vector2.zero, Vector2.zero), focusSpot, dark).rectTransform;
        focusRipple = UIKit.Icon("ripple", focusRoot, UIKit.RingSp, Vector2.zero, 100, new Color(1f, 0.9f, 0.4f, 0f)).rectTransform;
        focusRing = UIKit.Icon("ring", focusRoot, UIKit.RingSp, Vector2.zero, 100, new Color(1f, 0.86f, 0.25f, 1f)).rectTransform;
        // the hand: a white glove with a dark edge, a little shadow under it
        focusHand = UIKit.Rect("hand", focusRoot, MC, new Vector2(0.43f, 0.08f), Vector2.zero, new Vector2(150, 150));
        UIKit.Img(UIKit.Rect("shadow", focusHand, MC, MC, new Vector2(6, -8), new Vector2(150, 150)), focusHandEdge, new Color(0f, 0f, 0f, 0.3f));
        UIKit.Img(UIKit.Rect("edge", focusHand, MC, MC, Vector2.zero, new Vector2(150, 150)), focusHandEdge, new Color32(0x1E, 0x2A, 0x4A, 255));
        UIKit.Img(UIKit.Rect("fill", focusHand, MC, MC, Vector2.zero, new Vector2(150, 150)), focusHandFill, Color.white);
        // the words: white bubble, gold edge, a tail towards the button
        var bub = UIKit.Panel("bubble", focusRoot, MC, MC, Vector2.zero, new Vector2(560, 96), new Color32(0xF2, 0xA8, 0x1E, 255), 48);
        focusBubble = bub.rectTransform;
        UIKit.Panel("in", focusBubble, MC, MC, new Vector2(0, 2), new Vector2(548, 84), Color.white, 42).rectTransform.anchorMin = Vector2.zero;
        var inner = focusBubble.Find("in") as RectTransform; inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one; inner.offsetMin = new Vector2(6, 6); inner.offsetMax = new Vector2(-6, -4);
        focusTail = UIKit.Icon("tail", focusRoot, UIKit.Pointer, Vector2.zero, 44, new Color32(0xF2, 0xA8, 0x1E, 255)).rectTransform;
        focusText = UIKit.Label("t", focusBubble, "", 40, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(540, 80));
        focusRoot.gameObject.SetActive(false);
        focusOn = null; focusLook = 0f; guidedShown = -1;
    }
    RectTransform focusSpotRt, focusRipple, focusTail;

    // ---- the first part of the game, led by the hand: the side buttons stay hidden until the first worker is hired
    // (all but the ones that sell for real money: the store, the offers, the new player offer, the piggy bank and the "+" by the counters show
    // from the very start, so that the purchases can always be found; App Review could not find them in build 40)
    static readonly string[] GuidedHide = { "map", "wheel", "daily", "income", "goals", "season", "costume", "shop", "bike", "cards" };
    int guidedShown = -1;
    void TickGuided()
    {
        // 2: the worker lesson once the barn stands: the upgrades button shows (workers are hired in its window)
        var gw = Game.I != null ? Game.I.world : null;
        int want = !Tutorial.Guided ? 0 : Tutorial.Step == Tutorial.Worker && gw != null && gw.barn != null ? 2 : 1;
        if (want == guidedShown || main == null) return;
        guidedShown = want;
        System.Action<Transform, bool> set = (tr, hide) =>
        {
            if (tr == null) return;
            var cg = tr.GetComponent<CanvasGroup>(); if (cg == null) cg = tr.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = hide ? 0f : 1f; cg.blocksRaycasts = !hide; cg.interactable = !hide;
        };
        foreach (string n in GuidedHide) set(main.Find(n), want != 0 && !(want == 2 && n == "shop"));
    }

    /// <summary>What the lesson wants pressed right now, and what to say about it (null: nothing to lead to).</summary>
    RectTransform PickFocus(out string msg)
    {
        msg = null;
        var g = Game.I;
        if (Tutorial.Done || g == null || g.state != Game.State.Playing || AdShowing || StudioShowing) return null;
        int step = Tutorial.Step;
        if (popup != null)
        {
            // inside the window the lesson is about: the one button
            if (((step == Tutorial.Upgrade || step == Tutorial.Worker) && popupKind == "shop") || (step == Tutorial.NewArea && popupKind == "map"))
            {
                var t = FindTut(popup.transform);
                if (t != null) { msg = Loc.T(step == Tutorial.Upgrade ? "tut_f_up" : step == Tutorial.Worker ? "tut_f_hire" : "tut_f_go"); return t; }
            }
            return null;
        }
        // nothing open: the button that opens what the lesson needs (workers are hired in the upgrades window since build 42)
        if (step == Tutorial.Worker && shopBtn != null && g.world.barn != null && Tutorial.FirstWorkerCost() > 0 && Save.D.coins >= Tutorial.FirstWorkerCost())
        { msg = Loc.T("tut_f_workers"); return shopBtn; }
        if (step == Tutorial.Upgrade && shopBtn != null)
        {
            int u = Tutorial.CheapestUpgrade();
            if (u >= 0 && Save.D.coins >= Upgrades.Cost((Up)u)) { msg = Loc.T("tut_f_shop"); return shopBtn; }
        }
        if (step == Tutorial.NewArea && mapBtn != null && !tutMapUsed)
            foreach (var p in g.world.pads) if (p.Affordable) { msg = Loc.T("tut_f_map"); return mapBtn; }
        // the very first time on a field: the action button
        if (step == Tutorial.Harvest && Stats.Get(Stat.Harvested) == 0 && !g.player.toolOn && g.player.OnField != null && action != null && action.localScale.x > 0.9f)
        { msg = Loc.T("tut_f_press"); return action; }
        return null;
    }

    /// <summary>Every frame: darkens all but the button the lesson wants pressed, with a ring, an arrow and a line of text on it.</summary>
    void TickFocus(float dt)
    {
        if (focusRoot == null) return;
        focusLook -= dt;
        if (focusLook <= 0f) { focusLook = 0.2f; string msg; var t = PickFocus(out msg); if (t != focusOn) focusT = 0f; focusOn = t; if (msg != null) focusText.text = msg; }
        bool on = focusOn != null && focusOn.gameObject.activeInHierarchy;
        if (focusRoot.gameObject.activeSelf != on) { focusRoot.gameObject.SetActive(on); if (on) focusRoot.SetAsLastSibling(); }
        if (!on) return;
        if (popupKind == "map") tutMapUsed = true;
        focusT += dt;
        // the hole: the button's corners in the overlay's own space
        var wc = new Vector3[4]; focusOn.GetWorldCorners(wc);
        Vector2 a = focusRoot.InverseTransformPoint(wc[0]), b = focusRoot.InverseTransformPoint(wc[2]);
        a -= new Vector2(10, 10); b += new Vector2(10, 10);
        Rect r = focusRoot.rect;
        System.Action<RectTransform, float, float, float, float> box = (rt, x0, y0, x1, y1) => { rt.anchoredPosition = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f); rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0)); };
        Vector2 c = (a + b) * 0.5f, hs = (b - a);
        // the light: round, a good deal larger than the button, soft at its edge; the dark fills the rest of the screen
        Vector2 spot = new Vector2(Mathf.Max(hs.x, hs.y * 0.8f), Mathf.Max(hs.y, hs.x * 0.45f)) * 1.9f;
        focusSpotRt.anchoredPosition = c; focusSpotRt.sizeDelta = spot;
        a = c - spot * 0.5f; b = c + spot * 0.5f;
        box(focusDim[0], r.xMin, b.y, r.xMax, r.yMax);
        box(focusDim[1], r.xMin, r.yMin, r.xMax, a.y);
        box(focusDim[2], r.xMin, a.y, a.x, b.y);
        box(focusDim[3], b.x, a.y, r.xMax, b.y);
        float size = Mathf.Max(hs.x, hs.y);
        focusRing.anchoredPosition = c;
        focusRing.sizeDelta = Vector2.one * (size + 26f + 8f * Mathf.Sin(focusT * 6f));
        // a ripple goes out from the button now and then, as if it were tapped
        float rip = Mathf.Repeat(focusT, 1.2f) / 1.2f;
        focusRipple.anchoredPosition = c; focusRipple.sizeDelta = Vector2.one * (size + 20f + 90f * rip);
        focusRipple.GetComponent<Image>().color = new Color(1f, 0.92f, 0.5f, 0.8f * (1f - rip));
        // the hand comes down onto the button and presses it, over and over
        bool below = c.y > r.yMax - 360f;
        float press = Mathf.Repeat(focusT, 1.2f), down = press < 0.25f ? press / 0.25f : press < 0.45f ? 1f : 1f - Mathf.Clamp01((press - 0.45f) / 0.4f);
        float lift = 70f - 46f * Tw.InOut(down);
        focusHand.localRotation = Quaternion.Euler(0, 0, below ? 180f + 12f : -12f);
        focusHand.anchoredPosition = new Vector2(c.x + 10f, below ? c.y - hs.y * 0.3f - lift : c.y + hs.y * 0.3f + lift);
        focusHand.localScale = Vector3.one * (1f - 0.08f * down);
        // the words, above (or below) the hand
        float bw = Mathf.Min(r.width - 40f, focusText.preferredWidth + 80f);
        focusBubble.sizeDelta = new Vector2(bw, 96);
        float by = below ? c.y - hs.y * 0.5f - 250f : c.y + hs.y * 0.5f + 250f;
        float bx = Mathf.Clamp(c.x, r.xMin + bw * 0.5f + 20f, r.xMax - bw * 0.5f - 20f);
        focusBubble.anchoredPosition = new Vector2(bx, by + Mathf.Sin(focusT * 2.5f) * 4f);
        focusTail.anchoredPosition = new Vector2(Mathf.Clamp(c.x, bx - bw * 0.5f + 50f, bx + bw * 0.5f - 50f), by + (below ? 58f : -58f));
        focusTail.localRotation = Quaternion.Euler(0, 0, below ? 180f : 0f);
    }

    void BuildTutorialChip()
    {
        var p = UIKit.Panel("tutorial", main, TC, TC, new Vector2(0, -46), new Vector2(440, 96), new Color(0.06f, 0.16f, 0.36f, 0.86f), 34);
        tutRoot = (RectTransform)p.transform;
        var num = UIKit.Icon("n", tutRoot, UIKit.Dot, new Vector2(-170, 0), 70, Gold);
        tutStepT = UIKit.Label("t", num.transform, "1", 34, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -1), new Vector2(70, 50));
        tutT = UIKit.Label("text", tutRoot, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(40, 20), new Vector2(330, 44));
        var track = UIKit.Panel("bar", tutRoot, MC, MC, new Vector2(10, -24), new Vector2(TutBarW - 50, 16), new Color(1, 1, 1, 0.25f), 8);
        tutFill = UIKit.Panel("f", track.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(16, 16), UIKit.Green, 8).rectTransform;
        tutProgT = UIKit.Label("p", tutRoot, "", 24, new Color(1, 1, 1, 0.85f), TextAnchor.MiddleRight, new Vector2(176, -24), new Vector2(80, 30));
        RefreshTutorial();
    }

    void ListenTutorial()
    {
        GameEvents.TutorialStep += step =>
        {
            int done = step - 1;
            if (Tutorial.Done) Banner(Loc.T("tut_all"), "+" + Balance.TutorialGems + " " + Loc.T("gems_word"), Gold, UIKit.OrangeDark, true, () => { Sfx.LevelUp(); Fx.Confetti(Game.I.player.Chest + Vector3.up, 60); });
            else Banner(Loc.T("tut_done"), Tutorial.Name(done) + "   +" + Balance.TutorialCoins[done] + " " + Loc.T("coins_word"), UIKit.Teal, UIKit.TealDark, false, () => Sfx.Unlock());
            RefreshTutorial();
            if (tutRoot != null && tutRoot.gameObject.activeSelf) Tw.Punch(tutRoot, 0.12f, 0.4f);
        };
    }

    /// <summary>Once a second: the chip's progress, and a nudge on the button the lesson is about.</summary>
    void TickTutorial()
    {
        RefreshTutorial();
        if (Tutorial.Done || PopupOpen) return;
        if (Tutorial.Step == Tutorial.Upgrade && shopBtn != null && FocusName == null) Tw.Punch(shopBtn, 0.12f, 0.5f);
        if (Tutorial.Step == Tutorial.NewArea && mapBtn != null) Tw.Punch(mapBtn, 0.14f, 0.5f);
    }

    void RefreshTutorial()
    {
        if (tutRoot == null) return;
        bool on = !Tutorial.Done;
        if (tutRoot.gameObject.activeSelf != on) tutRoot.gameObject.SetActive(on);
        if (!on) return;
        int step = Tutorial.Step, have = Tutorial.Progress(step), want = Tutorial.Target(step);
        tutStepT.text = (step + 1).ToString();
        tutT.text = Tutorial.Text(step);
        tutProgT.text = want > 1 ? have + "/" + want : (step + 1) + "/" + Tutorial.Steps;
        float k = want > 1 ? have / (float)want : 0f;
        if (step == Tutorial.Worker && Game.I != null && Game.I.world != null)
        {
            if (Game.I.world.barn == null)
            {
                // saving up for the barn: the coins in hand against what it (and the land before it) costs
                int need = Mathf.Max(1, Tutorial.BarnNeed());
                tutT.text = Loc.T("tut_barn");
                tutProgT.text = Loc.Num(Mathf.Min(Save.D.coins, need)) + "/" + Loc.Num(need);
                k = Mathf.Clamp01(Save.D.coins / (float)need);
            }
            else tutT.text = Loc.T("tut_hire");
        }
        tutFill.gameObject.SetActive(k > 0.01f);
        tutFill.sizeDelta = new Vector2(Mathf.Max(16f, (TutBarW - 50) * k), 16);
    }
}
