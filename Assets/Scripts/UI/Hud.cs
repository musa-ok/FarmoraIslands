using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Everything on screen: currency pills, side buttons, action indicator, joystick and popups.</summary>
public partial class Hud : MonoBehaviour
{
    public Canvas canvas;
    CanvasScaler scaler;
    RectTransform safe, main, popupLayer;
    CanvasGroup mainGroup;
    Text coinT, gemT, blockT, valueT, capT, toastT, piggyT, boostT, shakeTitle;
    bool workerTab, actionRiding;
    const int TutorialUnlocks = 8;      // the hint banner explains things until this many purchases were made
    RectTransform hintRoot; Text hintT; string shownHint; float hintPop;
    readonly List<RectTransform> introLetters = new List<RectTransform>();
    RectTransform coinIcon, gemIcon, blockIcon, piggyBadge, boostBadge;
    float shownCoins;
    int lastCoins = -1, lastGems = -1, lastBlocks = -1;

    RectTransform invRoot, valuePill;
    readonly List<RectTransform> invRows = new List<RectTransform>();
    readonly List<Image> invIcons = new List<Image>();
    readonly List<Text> invTexts = new List<Text>();

    RectTransform action, action2;
    float action2Scale;
    Image actionIcon, actionSub, actionBg;
    ActionKind shownAction = ActionKind.None;
    Item shownItem;
    float actionScale;

    RectTransform joyRing, joyKnob;
    CanvasGroup joyGroup;
    RectTransform shakePanel, shakeFill, shakeHint;
    float toastT0;

    GameObject popup;
    string popupKind;
    bool resetArmed, quiet, forced;
    Rect lastSafe;
    Vector2Int lastScreen;

    static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), BR = new Vector2(1, 0), BC = new Vector2(0.5f, 0), TC = new Vector2(0.5f, 1), MC = new Vector2(0.5f, 0.5f);

    public bool PopupOpen => popup != null;

    public static Hud Create(Transform parent)
    {
        var go = new GameObject("Hud", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var h = go.AddComponent<Hud>();
        h.canvas = go.AddComponent<Canvas>();
        h.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        h.canvas.sortingOrder = 10;
        h.scaler = go.AddComponent<CanvasScaler>();
        h.scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        h.scaler.referenceResolution = new Vector2(1080, 1920);
        h.scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        go.AddComponent<GraphicRaycaster>();
        h.Build();
        return h;
    }

    // ================================================================== construction
    void Build()
    {
        if (safe != null) Destroy(safe.gameObject);
        invRows.Clear(); invIcons.Clear(); invTexts.Clear();
        shownAction = ActionKind.None; actionScale = 0; popup = null; lastCoins = lastGems = lastBlocks = -1;
        safe = UIKit.Fill("safe", transform);
        lastSafe = new Rect();

        // joystick (drawn first so everything else sits above it)
        var joy = UIKit.Rect("joy", safe, Vector2.zero, MC, Vector2.zero, Vector2.zero);
        joyGroup = joy.gameObject.AddComponent<CanvasGroup>();
        joyGroup.alpha = 0; joyGroup.blocksRaycasts = false;
        joyRing = UIKit.Icon("ring", joy, UIKit.RingSp, Vector2.zero, 290, new Color(1, 1, 1, 0.5f)).rectTransform;
        joyKnob = UIKit.Icon("knob", joy, UIKit.Dot, Vector2.zero, 120, new Color(1, 1, 1, 0.75f)).rectTransform;

        main = UIKit.Fill("main", safe);
        mainGroup = main.gameObject.AddComponent<CanvasGroup>();

        // ---- currencies
        coinT = Pill(new Vector2(-50, -150), 310, Icons.Get("coin"), out coinIcon);
        gemT = Pill(new Vector2(-50, -254), 370, Icons.Get("gem"), out gemIcon);
        blockT = Pill(new Vector2(-50, -358), 250, Icons.Get("block"), out blockIcon);
        blockT.transform.parent.gameObject.SetActive(false);      // land blocks are gone: everything is bought with coins

        // ---- left buttons
        var pig = UIKit.Panel("piggy", main, TL, TL, new Vector2(24, -366), new Vector2(104, 104), Color.white, 52, true);
        UIKit.Shadow(pig.transform, new Vector2(104, 104), 52);
        UIKit.Icon("i", pig.transform, Icons.Get("piggy"), new Vector2(0, 0), 92);
        var pb = pig.gameObject.AddComponent<Button>(); pb.transition = Selectable.Transition.None;
        pb.onClick.AddListener(() => { Sfx.Tap(); OpenPiggy(); });
        var badge = UIKit.Panel("badge", pig.transform, new Vector2(0.5f, 0), MC, new Vector2(0, -6), new Vector2(96, 36), UIKit.Pink, 18);
        piggyBadge = (RectTransform)badge.transform;
        piggyT = UIKit.Label("t", badge.transform, "0", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(96, 36));

        RectTransform face;
        UIKit.Button("settings", main, TL, TL, new Vector2(26, -502), new Vector2(98, 98), UIKit.Grey, UIKit.GreyDark, 24, OpenSettings, out face);
        UIKit.Icon("i", face, UIKit.Gear, Vector2.zero, 64);
        UIKit.Button("map", main, TL, TL, new Vector2(26, -616), new Vector2(98, 98), UIKit.Orange, UIKit.OrangeDark, 24, () => Game.I.ToggleMap(), out face);
        UIKit.Icon("i", face, UIKit.Map, Vector2.zero, 66);
        BuildExtraButtons();

        // ---- right buttons
        UIKit.Button("costume", main, BR, BR, new Vector2(18, 768), new Vector2(160, 150), UIKit.Teal, UIKit.TealDark, 30, OpenCostumes, out face);
        UIKit.Icon("i", face, Icons.Get("wardrobe"), new Vector2(-6, 0), 124);
        UIKit.Button("shop", main, BR, BR, new Vector2(18, 600), new Vector2(160, 150), UIKit.Orange, UIKit.OrangeDark, 30, OpenShop, out face);
        UIKit.Icon("i", face, Icons.Get("basket"), new Vector2(-6, 0), 122);
        UIKit.Button("bike", main, BR, BR, new Vector2(18, 432), new Vector2(160, 150), UIKit.Blue, UIKit.BlueDark, 30, OpenBike, out face);
        UIKit.Icon("i", face, Icons.Get("veh3"), new Vector2(-6, 0), 130);
        var bb = UIKit.Panel("badge", face, new Vector2(0.5f, 0), MC, new Vector2(-6, 8), new Vector2(104, 38), new Color(0.1f, 0.1f, 0.2f, 0.75f), 19);
        boostBadge = (RectTransform)bb.transform;
        boostT = UIKit.Label("t", bb.transform, "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(104, 38));
        boostBadge.gameObject.SetActive(false);

        // ---- carried items (top right)
        invRoot = UIKit.Rect("inv", main, TR, TR, new Vector2(0, -70), new Vector2(300, 900));
        var vp = UIKit.Panel("value", invRoot, TR, TR, new Vector2(46, 0), new Vector2(236, 64), UIKit.Cream, 32);
        UIKit.Shadow(vp.transform, new Vector2(236, 64), 32, 0.16f);
        valuePill = (RectTransform)vp.transform;
        UIKit.Icon("i", vp.transform, Icons.Get("coin"), new Vector2(-74, 0), 52);
        valueT = UIKit.Label("t", vp.transform, "0", 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(12, 1), new Vector2(130, 64));
        for (int i = 0; i < Models.ItemCount; i++)
        {
            var row = UIKit.Panel("row" + i, invRoot, TR, TR, new Vector2(46, -76 - i * 98), new Vector2(270, 88), UIKit.Cream, 44);
            UIKit.Shadow(row.transform, new Vector2(270, 88), 44, 0.16f);
            invIcons.Add(UIKit.Icon("i", row.transform, Icons.Of((Item)i), new Vector2(-78, 0), 76));
            invTexts.Add(UIKit.Label("t", row.transform, "0", 52, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(18, 1), new Vector2(130, 88)));
            invRows.Add((RectTransform)row.transform);
            row.gameObject.SetActive(false);
        }
        capT = UIKit.Label("cap", invRoot, "", 34, Color.white, TextAnchor.MiddleRight, Vector2.zero, new Vector2(220, 50));
        capT.rectTransform.anchorMin = capT.rectTransform.anchorMax = TR; capT.rectTransform.pivot = TR;
        var co = capT.gameObject.AddComponent<Outline>(); co.effectColor = new Color(0.05f, 0.25f, 0.5f, 0.7f); co.effectDistance = new Vector2(2, -2);

        // ---- action indicator
        var act = UIKit.Rect("action", main, BC, MC, new Vector2(0, 300), new Vector2(236, 236));
        action = act;
        actionBg = UIKit.Img(act, UIKit.Dot, Color.white, true);
        UIKit.Shadow(act, new Vector2(220, 220), 110, 0.25f);
        UIKit.Icon("ring", act, UIKit.RingSp, Vector2.zero, 262, new Color(0.62f, 0.64f, 0.7f, 1));
        actionIcon = UIKit.Icon("icon", act, Icons.Get("seed"), new Vector2(-6, 6), 170);
        actionSub = UIKit.Icon("sub", act, Icons.Of(Item.Carrot), new Vector2(52, -52), 108);
        var hb = act.gameObject.AddComponent<HoldButton>();
        hb.down = () => Game.I.ActionDown();
        hb.up = () => Game.I.ActionUp();
        act.localScale = Vector3.zero;

        // second, smaller action button (milking machine) to the left of the main one
        var act2 = UIKit.Rect("action2", main, BC, MC, new Vector2(-232, 262), new Vector2(170, 170));
        action2 = act2;
        UIKit.Img(act2, UIKit.Dot, Color.white, true);
        UIKit.Icon("ring", act2, UIKit.RingSp, Vector2.zero, 190, new Color(0.62f, 0.64f, 0.7f, 1));
        UIKit.Icon("icon", act2, Icons.Get("machine"), new Vector2(-2, 2), 128);
        var b2 = act2.gameObject.AddComponent<Button>(); b2.transition = Selectable.Transition.None;
        b2.onClick.AddListener(() => Game.I.ActionAlt());
        act2.localScale = Vector3.zero;

        // ---- tree shake panel
        var sp = UIKit.Panel("shake", safe, TC, TC, new Vector2(0, -380), new Vector2(700, 150), Color.white, 36);
        UIKit.Shadow(sp.transform, new Vector2(700, 150), 36);
        shakePanel = (RectTransform)sp.transform;
        shakeTitle = UIKit.Label("t", sp.transform, Loc.T("shake"), 54, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 32), new Vector2(680, 70));
        var bar = UIKit.Panel("bar", sp.transform, MC, MC, new Vector2(0, -34), new Vector2(640, 44), new Color32(0x84, 0x86, 0x90, 255), 16);
        var fill = UIKit.Panel("fill", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(32, 44), UIKit.Orange, 16);
        shakeFill = (RectTransform)fill.transform;
        var hint = UIKit.Label("hint", sp.transform, Loc.T("shake_hint"), 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0, -140), new Vector2(700, 80));
        var ho = hint.gameObject.AddComponent<Outline>(); ho.effectColor = new Color(0.1f, 0.2f, 0.5f, 0.8f); ho.effectDistance = new Vector2(3, -3);
        shakeHint = hint.rectTransform;
        shakePanel.gameObject.SetActive(false);

        // ---- toast
        toastT = UIKit.Label("toast", safe, "", 74, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 120));
        toastT.rectTransform.anchorMin = toastT.rectTransform.anchorMax = TC; toastT.rectTransform.anchoredPosition = new Vector2(0, -560);
        var to = toastT.gameObject.AddComponent<Outline>(); to.effectColor = new Color(0.08f, 0.2f, 0.5f, 0.9f); to.effectDistance = new Vector2(4, -4);
        toastT.gameObject.SetActive(false);

        // ---- tutorial hint banner (above the action button)
        var hintBg = UIKit.Panel("hint", main, BC, MC, new Vector2(0, 500), new Vector2(700, 84), new Color(0.06f, 0.16f, 0.36f, 0.8f), 42);
        hintRoot = (RectTransform)hintBg.transform;
        hintT = UIKit.Label("t", hintBg.transform, "", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(680, 84));
        hintRoot.gameObject.SetActive(false);
        shownHint = null;

        popupLayer = UIKit.Fill("popups", safe);
        RefreshInventory();
        PiggyChanged();
    }

    Text Pill(Vector2 pos, float width, Sprite icon, out RectTransform iconRt)
    {
        var p = UIKit.Panel("pill", main, TL, TL, pos, new Vector2(width, 90), UIKit.Cream, 45);
        UIKit.Shadow(p.transform, new Vector2(width, 90), 45, 0.16f);
        var ic = UIKit.Icon("i", p.transform, icon, new Vector2(-width * 0.5f + 108, 0), 74);
        iconRt = ic.rectTransform;
        return UIKit.Label("t", p.transform, "0", 52, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(74, 1), new Vector2(width - 160, 90));
    }

    /// <summary>Renders the HUD through a camera at a fixed size (used when capturing screenshots off-screen).</summary>
    public void SetCamera(Camera cam, int width)
    {
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1.5f;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = width / 1080f;
        forced = true;
    }

    // ================================================================== per frame
    void Update()
    {
        var g = Game.I;
        float dt = Time.unscaledDeltaTime;

        if (!forced && (Screen.width != lastScreen.x || Screen.height != lastScreen.y || Screen.safeArea != lastSafe))
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            scaler.matchWidthOrHeight = w / h > 0.62f ? 1f : 0f;
            safe.anchorMin = new Vector2(lastSafe.xMin / w, lastSafe.yMin / h);
            safe.anchorMax = new Vector2(lastSafe.xMax / w, lastSafe.yMax / h);
        }

        TickExtra(g, dt);
        bool hide = g.state == Game.State.Mini || g.state == Game.State.Intro;
        mainGroup.alpha = Mathf.MoveTowards(mainGroup.alpha, hide ? 0f : 1f, dt * 6f);
        mainGroup.blocksRaycasts = !hide;

        // currencies
        shownCoins = Mathf.Abs(shownCoins - Save.D.coins) < 1f ? Save.D.coins : Mathf.Lerp(shownCoins, Save.D.coins, 1 - Mathf.Exp(-14f * dt));
        int sc = Mathf.RoundToInt(shownCoins);
        if (sc != lastCoins) { if (lastCoins >= 0 && sc > lastCoins) Bump(coinIcon); lastCoins = sc; coinT.text = Loc.Num(sc); }
        if (Save.D.gems != lastGems) { if (lastGems >= 0) Bump(gemIcon); lastGems = Save.D.gems; gemT.text = lastGems.ToString(); }
        if (Save.D.blocks != lastBlocks) { if (lastBlocks >= 0) Bump(blockIcon); lastBlocks = Save.D.blocks; blockT.text = lastBlocks.ToString(); }

        // joystick
        bool showJoy = InputCtl.Held && g.state == Game.State.Playing;
        joyGroup.alpha = Mathf.MoveTowards(joyGroup.alpha, showJoy ? 1 : 0, dt * 8f);
        if (showJoy)
        {
            Vector2 a, b;
            Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, InputCtl.Origin, uiCam, out a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, InputCtl.Knob, uiCam, out b);
            joyRing.anchoredPosition = a - safe.rect.position; joyKnob.anchoredPosition = b - safe.rect.position;
        }

        // action indicator
        ActionKind want = g.state == Game.State.Playing && !PopupOpen ? g.player.action : ActionKind.None;
        if (want != ActionKind.None && (want != shownAction || g.player.actionItem != shownItem))
        {
            shownAction = want; shownItem = g.player.actionItem;
            actionIcon.sprite = Icons.Get(want == ActionKind.Seed ? "seed" : want == ActionKind.Scythe ? "scythe" : want == ActionKind.Water ? "drop" : want == ActionKind.Milk ? "bucket" : want == ActionKind.Honey ? "item" + (int)Item.Honey : want == ActionKind.Fish ? "rod" : want == ActionKind.Tractor ? "tractor" : "tree");
            actionSub.sprite = Icons.Of(shownItem);
            actionSub.gameObject.SetActive(want == ActionKind.Seed || want == ActionKind.Tree);
            actionRiding = false;
            actionScale = Mathf.Min(actionScale, 0.6f);
        }
        // on the tractor the same button means "get off": show it greyed
        bool ridingNow = g.player.riding != null;
        if (ridingNow != actionRiding && want == ActionKind.Tractor) { actionRiding = ridingNow; actionIcon.color = ridingNow ? new Color(1, 1, 1, 0.55f) : Color.white; }
        if (want != ActionKind.Tractor && actionIcon.color.a < 1f) actionIcon.color = Color.white;
        actionBg.raycastTarget = want != ActionKind.None;
        float target = want != ActionKind.None ? 1f : 0f;
        actionScale = Mathf.MoveTowards(actionScale, target, dt * 7f);
        bool bite = g.player.nearFishing != null && g.player.nearFishing.state == 2;
        bool toolOn = g.player.toolOn;
        actionBg.color = bite ? new Color(1f, 0.55f, 0.5f) : toolOn ? new Color(0.62f, 0.95f, 0.6f) : Color.white;
        float pulse = toolOn ? 0.92f + Mathf.Sin(Time.unscaledTime * 10f) * 0.03f : bite ? 1.12f + Mathf.Sin(Time.unscaledTime * 26f) * 0.06f : 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.035f;
        action.localScale = Vector3.one * (Tw.OutBack(Mathf.Clamp01(actionScale)) * pulse);
        action2Scale = Mathf.MoveTowards(action2Scale, want == ActionKind.Milk && CowPen.HasMachine ? 1f : 0f, dt * 7f);
        action2.localScale = Vector3.one * Tw.OutBack(Mathf.Clamp01(action2Scale));

        // shake hint pulse
        if (shakePanel.gameObject.activeSelf) shakeHint.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 9f) * 0.07f);


        // tutorial hint: pops in whenever the advice changes, then breathes and bobs
        string hint = (g.state == Game.State.Playing && !PopupOpen && g.world.guide != null && Save.D.unlocked.Count < TutorialUnlocks) ? g.world.guide.hint : "";
        if (hint != shownHint)
        {
            shownHint = hint;
            if (hint.Length > 0)
            {
                hintT.text = hint;
                hintRoot.sizeDelta = new Vector2(Mathf.Min(720f, hintT.preferredWidth + 84f), 84);
                hintRoot.gameObject.SetActive(true);
                hintPop = 0;
            }
        }
        if (hintRoot.gameObject.activeSelf)
        {
            hintPop = Mathf.MoveTowards(hintPop, shownHint.Length > 0 ? 1f : 0f, dt * (shownHint.Length > 0 ? 3.5f : 6f));
            float hs = shownHint.Length > 0 ? Tw.OutBack(hintPop) : hintPop;
            hintRoot.localScale = Vector3.one * (hs * (1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.03f));
            hintRoot.anchoredPosition = new Vector2(0, 500 + Mathf.Sin(Time.unscaledTime * 2.5f) * 7f);
            hintT.color = Color.Lerp(Color.white, new Color(1f, 0.93f, 0.5f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
            if (hintPop <= 0f && shownHint.Length == 0) hintRoot.gameObject.SetActive(false);
        }
        for (int i = 0; i < introLetters.Count; i++)
            if (introLetters[i] != null) introLetters[i].anchoredPosition = new Vector2(introLetters[i].anchoredPosition.x, 470 + Mathf.Sin(Time.unscaledTime * 4f + i * 0.7f) * 14f);

        if (toastT.gameObject.activeSelf)
        {
            toastT0 += dt;
            float k = toastT0 / 1.8f;
            toastT.rectTransform.localScale = Vector3.one * (k < 0.12f ? Tw.OutBack(k / 0.12f) : 1f);
            Color c = toastT.color; c.a = k > 0.75f ? 1 - (k - 0.75f) / 0.25f : 1f; toastT.color = c;
            if (k >= 1f) toastT.gameObject.SetActive(false);
        }
    }

    void Bump(RectTransform rt) { Tw.Run(0.22f, k => rt.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.28f), () => rt.localScale = Vector3.one, 0, null, rt); }

    /// <summary>Opening title: the letters bounce in one by one, wave, and fade as the camera comes down.</summary>
    public void PlayIntro()
    {
        var root = UIKit.Fill("intro", transform);
        var cg = root.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        string title = Application.productName.ToUpperInvariant();
        float step = Mathf.Min(118f, 960f / title.Length), x0 = -(title.Length - 1) * step * 0.5f;
        introLetters.Clear();
        for (int i = 0; i < title.Length; i++)
        {
            var t = UIKit.Label("l" + i, root, title[i].ToString(), 170, i % 2 == 0 ? new Color(1f, 0.86f, 0.25f) : Color.white, TextAnchor.MiddleCenter, new Vector2(x0 + i * step, 470), new Vector2(200, 220));
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.05f, 0.2f, 0.45f, 1f); ol.effectDistance = new Vector2(6, -6);
            RectTransform lr = t.rectTransform;
            lr.localScale = Vector3.zero;
            Tw.Run(0.5f, k => lr.localScale = Vector3.one * k, null, 0.15f + i * 0.08f, Tw.OutBack, lr);
            introLetters.Add(lr);
        }
        var sub = UIKit.Label("tag", root, Loc.T("tagline"), 64, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 320), new Vector2(900, 90));
        var so = sub.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0.05f, 0.2f, 0.45f, 0.9f); so.effectDistance = new Vector2(4, -4);
        sub.rectTransform.localScale = Vector3.zero;
        Tw.Run(0.45f, k => sub.rectTransform.localScale = Vector3.one * k, null, 0.9f, Tw.OutBack, sub);
        Tw.Run(0.6f, k => cg.alpha = 1 - k, () => { introLetters.Clear(); Destroy(root.gameObject); }, 2.4f, null, root);
    }

    public void Toast(string msg)
    {
        toastT.text = msg; toastT0 = 0; toastT.color = Color.white;
        toastT.gameObject.SetActive(true);
    }

    public void RefreshInventory()
    {
        var inv = Game.I != null && Game.I.player != null ? Game.I.player.inv : null;
        int shown = 0, value = 0;
        for (int i = 0; i < invRows.Count; i++)
        {
            int n = inv != null ? inv.CountOf((Item)i) : 0;
            bool on = n > 0;
            if (invRows[i].gameObject.activeSelf != on) { invRows[i].gameObject.SetActive(on); if (on) Tw.Pop(invRows[i], 1f, 0.25f); }
            if (!on) continue;
            invRows[i].anchoredPosition = new Vector2(46, -76 - shown * 98);
            invTexts[i].text = n.ToString();
            value += n * Game.I.PriceOf((Item)i);
            shown++;
        }
        valuePill.gameObject.SetActive(shown > 0);
        valueT.text = Loc.Num(value);
        capT.gameObject.SetActive(shown > 0);
        if (inv != null)
        {
            capT.text = inv.Count + "/" + inv.Cap;
            capT.color = inv.Count >= inv.Cap ? new Color(1f, 0.45f, 0.4f) : Color.white;
            capT.rectTransform.anchoredPosition = new Vector2(-24, -80 - shown * 98);
        }
    }

    public void PiggyChanged()
    {
        piggyT.text = Loc.Num(Save.D.piggy);
        piggyBadge.gameObject.SetActive(Save.D.piggy > 0);
    }

    public void ShowShake(bool on, string title)
    {
        if (title != null) shakeTitle.text = title;
        shakePanel.gameObject.SetActive(on);
        if (on) { Tw.Pop(shakePanel, 1f, 0.3f); SetShake(0); }
    }

    public void SetShake(float k) { shakeFill.sizeDelta = new Vector2(Mathf.Lerp(32f, 640f, Mathf.Clamp01(k)), 44); }

    // ================================================================== popups
    RectTransform Open(string kind, string title, float height, bool dim = true, float y = 0)
    {
        Close();
        popupKind = kind;
        var root = UIKit.Fill("popup_" + kind, popupLayer);
        popup = root.gameObject;
        if (dim)
        {
            var d = UIKit.Img(UIKit.Fill("dim", root), null, new Color(0.03f, 0.08f, 0.2f, 0.55f), true);
            d.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            d.GetComponent<Button>().transition = Selectable.Transition.None;
            InputCtl.Locked = true;
        }
        var win = UIKit.Panel("win", root, MC, MC, new Vector2(0, y), new Vector2(900, height), UIKit.Cream, 48, true);
        UIKit.Shadow(win.transform, new Vector2(900, height), 48, 0.3f);
        if (title != null)
        {
            var head = UIKit.Panel("head", win.transform, TC, TC, new Vector2(0, 26), new Vector2(560, 104), UIKit.Teal, 52);
            UIKit.Label("t", head.transform, title, title.Length > 17 ? 40 : title.Length > 13 ? 48 : 58, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(540, 104));
        }
        RectTransform face;
        UIKit.Button("x", win.transform, TR, MC, new Vector2(-18, -18), new Vector2(92, 92), UIKit.Pink, UIKit.PinkDark, 46, Close, out face);
        UIKit.Icon("i", face, UIKit.Cross, Vector2.zero, 56);
        if (!quiet) Tw.Pop(win.transform, 1f, 0.3f);
        return (RectTransform)win.transform;
    }

    public void Close()
    {
        if (popup != null) Destroy(popup);
        popup = null; popupKind = null;
        // a wheel prize that was still spinning is paid out all the same
        spinning = false;
        if (pendingGrant != null) { var pg = pendingGrant; pendingGrant = null; pg(); }
        if (Game.I != null && Game.I.state == Game.State.Playing && adOverlay == null) InputCtl.Locked = false;
    }

    /// <summary>Rebuilds the open popup in place (after a purchase) without replaying its pop-in.</summary>
    void Reopen(Action open)
    {
        if (popup != null) { popup.SetActive(false); Destroy(popup); popup = null; }
        quiet = true;
        open();
        quiet = false;
    }

    /// <summary>One list row: icon, two text lines and an action button on the right.</summary>
    void Row(Transform parent, float y, Sprite icon, string title, string sub, Sprite subIcon, string btnText, Sprite btnIcon, Color face, Color lip, bool enabled, Action onClick, Color? tint = null)
    {
        var row = UIKit.Panel("row", parent, TC, TC, new Vector2(0, y), new Vector2(820, 150), enabled ? new Color32(0xFF, 0xE9, 0xC4, 255) : new Color32(0xE4, 0xE0, 0xD8, 255), 30);
        var av = UIKit.Icon("avatar", row.transform, UIKit.Dot, new Vector2(-330, 0), 122, tint ?? new Color32(0xFF, 0xD9, 0xA6, 255));
        var ic = UIKit.Icon("i", row.transform, icon, new Vector2(-330, 2), 108);
        if (!enabled) ic.color = new Color(1, 1, 1, 0.5f);
        UIKit.Label("t", row.transform, title, 46, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-60, sub != null || subIcon != null ? 26 : 0), new Vector2(380, 60));
        if (subIcon != null) UIKit.Icon("si", row.transform, subIcon, new Vector2(-222, -30), 58);
        if (sub != null) UIKit.Label("s", row.transform, sub, 32, new Color32(0x6A, 0x6A, 0x7A, 255), TextAnchor.MiddleLeft, new Vector2(subIcon != null ? 14 : -60, -30), new Vector2(380, 44));
        if (btnText == null) return;
        if (!enabled && onClick == null) return;
        RectTransform f;
        UIKit.Button("b", row.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-22, 0), new Vector2(230, 108), face, lip, 26, onClick, out f);
        if (btnIcon != null)
        {
            UIKit.Label("t", f, btnText, 38, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 22), new Vector2(220, 46));
            UIKit.Icon("ci", f, btnIcon, new Vector2(-48, -22), 44);
        }
        else UIKit.Label("t", f, btnText, 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(220, 60));
    }

    static void Price(Transform row, string amount)
    {
        var f = row.GetChild(row.childCount - 1).Find("face");
        UIKit.Label("p", f, amount, 36, Color.white, TextAnchor.MiddleLeft, new Vector2(34, -22), new Vector2(120, 44));
    }

    // ---- workers
    public void ShowHire(bool on)
    {
        if (!on) { if (popupKind == "hire") Close(); return; }
        if (popup != null && popupKind != "hire") return;
        BuildHire();
    }

    void BuildHire()
    {
        var g = Game.I;
        // workers of factory islands are hired at their factory, not here
        int listed = 1;
        for (int i = 0; i < Barn.Crops.Length; i++) if (Factory.IndexFor(Barn.Crops[i]) < 0) listed++;
        var win = Open("hire", Loc.T("barn"), 150 + listed * 132, false, -30);

        // storage bin
        {
            bool maxed = Save.D.storeLvl >= Barn.MaxStoreLvl;
            string title = Loc.T("storage") + "  " + Loc.T("lvl") + (Save.D.storeLvl + 1);
            string sub = Loc.T("capacity_word") + " " + Barn.Cap + (maxed ? "  " + Loc.T("max") : " → " + Barn.CapAt(Save.D.storeLvl + 1));
            if (maxed) Row(win, -110, Icons.Get("crate"), title, sub, null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, -110, Icons.Get("crate"), title, sub, null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.StoreUpgradeCost)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.storeLvl++; Save.Dirty();
                    g.world.barn.Refresh();
                    Sfx.Unlock();
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.StoreUpgradeCost));
            }
        }

        for (int i = 0; i < Barn.Crops.Length; i++)
        {
            if (Factory.IndexFor(Barn.Crops[i]) >= 0) continue;
            int idx = i;
            bool hired = Save.D.workers.Contains(i), unlocked = g.world.WorkerUnlocked(i);
            int lvl = Save.D.workerLvl[i];
            string name = Loc.T("worker") + " " + (i + 1);
            Sprite crop = Icons.Of(Barn.Crops[i]);
            float y = -110 - (i + 1) * 166;
            if (hired)
            {
                bool maxed = lvl >= Barn.MaxWorkerLvl;
                string title = name + "  " + Loc.T("lvl") + (lvl + 1);
                string sub = Loc.T("fast") + " +" + (lvl * 18) + "%" + (maxed ? "  " + Loc.T("max") : " → +" + ((lvl + 1) * 18) + "%");
                if (maxed) Row(win, y, Icons.Get("worker" + i), title, sub, crop, null, null, Color.white, Color.white, true, null);
                else
                {
                    Row(win, y, Icons.Get("worker" + i), title, sub, crop, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                    {
                        if (!g.Spend(Cur.Coin, Barn.WorkerUpgradeCost(idx))) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                        Save.D.workerLvl[idx]++; Save.Dirty();
                        Sfx.Hire();
                        Reopen(BuildHire);
                    });
                    Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.WorkerUpgradeCost(i)));
                }
            }
            else if (!unlocked) Row(win, y, Icons.Get("worker" + i), name, Loc.T("need_field"), crop, null, null, Color.white, Color.white, false, null);
            else
            {
                Row(win, y, Icons.Get("worker" + i), name, null, crop, Loc.T("hire"), Icons.Get("coin"), UIKit.Orange, UIKit.OrangeDark, true, () =>
                {
                    if (!g.Spend(Cur.Coin, Barn.Costs[idx])) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Save.D.workers.Add(idx); Save.Dirty();
                    g.world.SpawnWorker(idx, true);
                    Reopen(BuildHire);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(Barn.Costs[i]));
            }
        }
        // ten rows: shrink them a little so the list fits on one screen
        int k = 0;
        foreach (Transform ch in win)
        {
            if (ch.name != "row") continue;
            ch.localScale = Vector3.one * 0.86f;
            ((RectTransform)ch).anchoredPosition = new Vector2(0, -100 - k * 132);
            k++;
        }
    }


    // ---- shop
    public void OpenShop() { BuildShop(); }

    void BuildShop()
    {
        var g = Game.I;
        bool rod = g.world.fishing != null;        // the rod only matters once the lake is open
        int count = rod ? 4 : 3;
        var win = Open("shop", Loc.T("shop"), 136 + count * 166);
        string[] keys = { "capacity", "speed", "income", "rod" };
        Sprite[] icons = { Icons.Get("basket"), Icons.Get("scooter"), Icons.Get("coin"), Icons.Get("rod") };
        string[] desc =
        {
            (20 + Save.D.capLvl * 10) + " → " + (30 + Save.D.capLvl * 10),
            "+" + (Save.D.speedLvl * 7) + "% → +" + ((Save.D.speedLvl + 1) * 7) + "%",
            "+" + (Save.D.priceLvl * 15) + "% → +" + ((Save.D.priceLvl + 1) * 15) + "%",
            Loc.T("lvl") + (Save.D.rodLvl + 1) + " → " + Loc.T("lvl") + (Save.D.rodLvl + 2),
        };
        for (int i = 0; i < count; i++)
        {
            int idx = i;
            int lvl = g.UpgradeLevel(i), cost = g.UpgradeCost(i);
            bool maxed = lvl >= g.UpgradeMax(i);
            string title = Loc.T(keys[i]) + "  " + Loc.T("lvl") + (lvl + 1);
            float y = -110 - i * 166;
            if (maxed) Row(win, y, icons[i], title, Loc.T("max"), null, null, null, Color.white, Color.white, true, null);
            else
            {
                Row(win, y, icons[i], title, desc[i], null, Loc.T("upgrade"), Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.BuyUpgrade(idx)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
                    Sfx.Hire();
                    Reopen(BuildShop);
                });
                Price(win.GetChild(win.childCount - 1), Loc.Num(cost));
            }
        }
    }

    // ---- costumes
    public void OpenCostumes() { BuildCostumes(); }
    public void ShowWorkerTab() { workerTab = true; BuildCostumes(); }

    void BuildCostumes()
    {
        var g = Game.I;
        // the player's costumes and the workers' outfits are two separate collections
        Look[] set = workerTab ? Character.WorkerOutfits : Character.Costumes;
        List<int> ownedList = workerTab ? Save.D.workerOutfits : Save.D.costumes;
        string icon = workerTab ? "outfit" : "costume";
        int price = workerTab ? Game.OutfitCost : Game.CostumeCost;
        int n = set.Length, rows = (n + 3) / 4;
        var win = Open("costumes", Loc.T("costumes"), 430 + rows * 222);
        for (int t = 0; t < 2; t++)
        {
            bool tab = t == 1, on = tab == workerTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 96), on ? UIKit.Orange : UIKit.Grey, on ? UIKit.OrangeDark : UIKit.GreyDark, 28, () => { workerTab = tab; Reopen(BuildCostumes); }, out tf);
            UIKit.Label("t", tf, Loc.T(tab ? "workers" : "me"), 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
        }
        int current = workerTab ? Save.D.workerCostume : Save.D.costume;
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            bool owned = ownedList.Contains(i), worn = current == i;
            var tile = UIKit.Panel("c" + i, win, TC, TC, new Vector2(-306 + (i % 4) * 204, -216 - (i / 4) * 222), new Vector2(190, 208), worn ? new Color32(0xBF, 0xF0, 0xD2, 255) : new Color32(0xFF, 0xE9, 0xC4, 255), 30, true);
            var ic = UIKit.Icon("i", tile.transform, Icons.Get(icon + i), new Vector2(0, 18), 158);
            if (!owned) ic.color = new Color(0.12f, 0.1f, 0.15f, 0.45f);
            UIKit.Label("n", tile.transform, owned ? (Loc.Lang == 0 ? set[i].tr : set[i].en) : "?", 28, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -82), new Vector2(186, 36));
            if (worn) UIKit.Icon("ok", tile.transform, UIKit.Check, new Vector2(66, 72), 44, UIKit.GreenDark);
            var btn = tile.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (!ownedList.Contains(idx)) { Sfx.Error(); return; }
                Sfx.Tap();
                if (workerTab) { Save.D.workerCostume = Save.D.workerCostume == idx ? -1 : idx; foreach (var w in g.world.workers) w.Redress(); }
                else { Save.D.costume = idx; g.player.ch.Dress(Character.Costumes[idx]); }
                Save.Dirty();
                Reopen(BuildCostumes);
            });
        }
        bool all = ownedList.Count >= n;
        RectTransform f;
        UIKit.Button("unlock", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(620, 120), all ? UIKit.Grey : UIKit.Green, all ? UIKit.GreyDark : UIKit.GreenDark, 30, () =>
        {
            if (ownedList.Count >= n) return;
            if (!g.SpendGems(price)) { Sfx.Error(); Toast(Loc.T("no_gems")); return; }
            var locked = new List<int>();
            for (int i = 0; i < n; i++) if (!ownedList.Contains(i)) locked.Add(i);
            int pick = locked[UnityEngine.Random.Range(0, locked.Count)];
            ownedList.Add(pick); Save.Dirty();
            Sfx.Unlock();
            Toast(Loc.Lang == 0 ? set[pick].tr : set[pick].en);
            Reopen(BuildCostumes);
        }, out f);
        if (all) UIKit.Label("t", f, Loc.T("all_unlocked"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 60));
        else
        {
            UIKit.Label("t", f, Loc.T("random_unlock"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(-70, 2), new Vector2(420, 60));
            UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(170, 0), 62);
            UIKit.Label("n", f, price.ToString(), 46, Color.white, TextAnchor.MiddleLeft, new Vector2(262, 2), new Vector2(110, 60));
        }
    }

    // ---- animal pens
    /// <summary>Row whose button buys something for coins and then rebuilds the panel.</summary>
    void BuyRow(Transform win, float y, Sprite icon, string title, string sub, int cost, bool maxed, string btn, Action bought, Action rebuild)
    {
        if (maxed) { Row(win, y, icon, title, sub + "  " + Loc.T("max"), null, null, null, Color.white, Color.white, true, null); return; }
        Row(win, y, icon, title, sub, null, btn, Icons.Get("coin"), UIKit.Green, UIKit.GreenDark, true, () =>
        {
            if (!Game.I.Spend(Cur.Coin, cost)) { Sfx.Error(); Toast(Loc.T("no_coins")); return; }
            bought();
            Save.Dirty();
            Reopen(rebuild);
        });
        Price(win.GetChild(win.childCount - 1), Loc.Num(cost));
    }

    public void ShowPen(Pen pen, bool on)
    {
        string kind = pen.ducks ? "ducks" : "hens";
        if (!on) { if (popupKind == kind) Close(); return; }
        if (popup != null && popupKind != kind) return;
        BuildPen(pen);
    }

    void BuildPen(Pen pen)
    {
        string kind = pen.ducks ? "ducks" : "hens";
        var win = Open(kind, Loc.T(pen.ducks ? "duck_house" : "coop"), pen.ducks ? 330 : 666, false, -380);
        string rate = Mathf.RoundToInt(pen.nest.interval) + " " + Loc.T("egg_rate");
        BuyRow(win, -110, Icons.Get(pen.ducks ? "duck" : "hen"), Loc.T(pen.ducks ? "duck" : "hen") + "  " + pen.Count + "/" + pen.Max, rate, pen.BuyCost, pen.Count >= pen.Max, Loc.T("buy"), pen.Buy, () => BuildPen(pen));
        if (!pen.ducks)
            BuyRow(win, -276, Icons.Get("feed"), Loc.T("feed") + "  " + Loc.T("lvl") + (Save.D.feedLvl + 1), Loc.T("feed_info"), Pen.FeedCost, Save.D.feedLvl >= Pen.MaxFeed, Loc.T("upgrade"), () => { Save.D.feedLvl++; pen.Sync(false); Sfx.Hire(); }, () => BuildPen(pen));
        if (!pen.ducks)
        {
            if (Save.D.henWorker) Row(win, -442, Icons.Get("farmhand0"), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
            else BuyRow(win, -442, Icons.Get("farmhand0"), Loc.T("farm_worker"), Loc.T("farm_worker_info"), Pen.WorkerCost, false, Loc.T("hire"), pen.HireWorker, () => BuildPen(pen));
        }
    }

    // ---- wheat farm: tractor and silo upgrades
    public void ShowWheatFarm(bool on)
    {
        if (!on) { if (popupKind == "wheat") Close(); return; }
        if (popup != null && popupKind != "wheat") return;
        BuildWheatFarm();
    }

    void BuildWheatFarm()
    {
        var win = Open("wheat", Loc.T("wheat_farm"), 666, false, -360);
        BuyRow(win, -442, Icons.Of(Item.Wheat), Loc.T("field") + "  " + Loc.T("lvl") + (Save.D.wheatLvl + 1),
            Save.D.wheatLvl >= WheatField.MaxLvl ? WheatField.Rows + " " + Loc.T("cells") : WheatField.Rows + " → " + (WheatField.Rows + 2) + " " + Loc.T("cells"),
            WheatField.ExpandCost, Save.D.wheatLvl >= WheatField.MaxLvl, Loc.T("buy"), () =>
            {
                // the island grows southwards first, then the field fills the new land
                Save.D.wheatLvl++;
                var w = Game.I.world;
                w.Unlock("wheat_x" + Save.D.wheatLvl, w.wheat.transform.position);
                w.wheat.SetLevel(true);
            }, BuildWheatFarm);
        BuyRow(win, -110, Icons.Get("tractor"), Loc.T("tractor") + "  " + Loc.T("lvl") + (Save.D.tractorLvl + 1),
            Loc.T("load") + " " + Tractor.Cap + " → " + (Tractor.Cap + 20) + ",  " + Loc.T("fast") + " +8%",
            Tractor.UpgradeCost, Save.D.tractorLvl >= Tractor.MaxLvl, Loc.T("upgrade"), () => { Save.D.tractorLvl++; Sfx.Hire(); }, BuildWheatFarm);
        BuyRow(win, -276, Icons.Get("silo"), Loc.T("silo") + "  " + Loc.T("lvl") + (Save.D.siloLvl + 1),
            Loc.T("capacity_word") + " " + Silo.Cap + " → " + (Silo.Cap + 100),
            Silo.UpgradeCost, Save.D.siloLvl >= Silo.MaxLvl, Loc.T("upgrade"), () => { Save.D.siloLvl++; Sfx.Hire(); }, BuildWheatFarm);
    }

    // ---- bakery: oven level and what to bake
    public void ShowBakery(bool on)
    {
        if (!on) { if (popupKind == "bakery") Close(); return; }
        if (popup != null && popupKind != "bakery") return;
        BuildBakery();
    }

    void BuildBakery()
    {
        var g = Game.I;
        var win = Open("bakery", Loc.T("bakery"), 668, false, -360);
        int lvl = Save.D.bakeryLvl;
        Row(win, -110, Icons.Of(Item.Bread), Loc.T("prod0"), Bakery.Need + " " + Loc.T("wheat_word") + " → " + g.PriceOf(Item.Bread), null, null, null, Color.white, Color.white, true, null);
        BuyRow(win, -276, Icons.Get("oven"), Loc.T("oven") + "  " + Loc.T("lvl") + (lvl + 1),
            Loc.T("fast") + " +" + (lvl * 50) + "%" + (lvl >= Bakery.MaxLvl ? "" : " → +" + ((lvl + 1) * 50) + "%"),
            Bakery.UpgradeCost, lvl >= Bakery.MaxLvl, Loc.T("upgrade"), () => { Save.D.bakeryLvl++; Sfx.Unlock(); Fx.Confetti(g.player.Chest + Vector3.up, 24); }, BuildBakery);
        if (Save.D.bakeryWorker) Row(win, -442, Icons.Get("farmhand1"), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, -442, Icons.Get("farmhand1"), Loc.T("farm_worker"), Loc.T("farm_worker_info"), Bakery.WorkerCost, false, Loc.T("hire"), g.world.bakery.Hire, BuildBakery);
    }

    // ---- duck & goose farm / fish farm
    /// <summary>Returns false when another panel is in the way, so the farm can try again.</summary>
    public bool ShowFarm(Farm farm, bool on)
    {
        string kind = "farm" + farm.kind;
        if (!on) { if (popupKind == kind) Close(); return true; }
        if (popup != null && popupKind != kind) return false;
        BuildFarm(farm);
        return true;
    }

    void BuildFarm(Farm farm)
    {
        int rows = farm.kind == 0 ? 3 : 2;
        var win = Open("farm" + farm.kind, Loc.T(farm.kind == 0 ? "fowl_farm" : "fish_farm"), 170 + rows * 166, false, farm.kind == 0 ? -360 : -420);
        float y = -110;
        if (farm.kind == 0)
            foreach (var pen in farm.pens)
            {
                Pen p = pen;
                BuyRow(win, y, Icons.Get(p.kind == 1 ? "duck" : "goose"), Loc.T(p.kind == 1 ? "duck" : "goose") + "  " + p.Count + "/" + p.Max,
                    Mathf.RoundToInt(p.nest.interval) + " " + Loc.T("egg_rate"), p.BuyCost, p.Count >= p.Max, Loc.T("buy"), p.Buy, () => BuildFarm(farm));
                y -= 166;
            }
        else
        {
            BuyRow(win, y, Icons.Of(Item.Salmon), Loc.T("salmon") + "  " + Save.D.salmon + "/" + Farm.MaxSalmon,
                Mathf.RoundToInt(Farm.SalmonTime) + " " + Loc.T("fish_rate"), Farm.SalmonCost, Save.D.salmon >= Farm.MaxSalmon, Loc.T("buy"),
                () => { Save.D.salmon++; farm.Sync(false); Sfx.Hire(); }, () => BuildFarm(farm));
            y -= 166;
        }
        if (farm.Hired) Row(win, y, Icons.Get("farmhand" + farm.kind), Loc.T("farm_worker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, y, Icons.Get("farmhand" + farm.kind), Loc.T("farm_worker"), Loc.T("farm_worker_info"), farm.WorkerCost, false, Loc.T("hire"), farm.Hire, () => BuildFarm(farm));
    }

    public void ShowCowPen(CowPen pen, bool on)
    {
        if (!on) { if (popupKind == "cows") Close(); return; }
        if (popup != null && popupKind != "cows") return;
        BuildCowPen(pen);
    }

    void BuildCowPen(CowPen pen)
    {
        var win = Open("cows", Loc.T("cow_pen"), 660, false, -400);
        BuyRow(win, -110, Icons.Get("cow"), Loc.T("cow_name") + "  " + Save.D.cows + "/" + CowPen.MaxCows, Mathf.RoundToInt(CowPen.Refill) + " sn  x" + CowPen.HandYield, CowPen.CowCost, Save.D.cows >= CowPen.MaxCows, Loc.T("buy"), () => { Save.D.cows++; pen.Sync(true); }, () => BuildCowPen(pen));
        // the milking machine is bought first, then upgraded; without it cows are milked by hand only
        int ml = Save.D.machineLvl;
        if (ml == 0) BuyRow(win, -276, Icons.Get("machine"), Loc.T("machine"), Loc.T("machine_buy_info"), CowPen.MachineCost, false, Loc.T("buy"), () => { Save.D.machineLvl = 1; pen.Sync(true); }, () => BuildCowPen(pen));
        else BuyRow(win, -276, Icons.Get("machine"), Loc.T("machine") + "  " + Loc.T("lvl") + ml, Mathf.RoundToInt(CowPen.MilkTime) + " sn  x" + CowPen.Yield, CowPen.MachineCost, ml >= CowPen.MaxMachine, Loc.T("upgrade"), () => { Save.D.machineLvl++; pen.Sync(true); Sfx.Hire(); }, () => BuildCowPen(pen));
        if (Save.D.milker) Row(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else if (ml == 0) Row(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("need_machine"), null, null, null, Color.white, Color.white, false, null);
        else BuyRow(win, -442, Icons.Get("milker"), Loc.T("milker"), Loc.T("milker_info"), CowPen.MilkerCost, false, Loc.T("hire"), () => { Save.D.milker = true; pen.Sync(true); }, () => BuildCowPen(pen));
    }

    // ---- drink factories: upgrade the factory and hire / upgrade the island's worker right here
    public bool ShowFactory(Factory f, bool on)
    {
        string kind = "factory" + f.index;
        if (!on) { if (popupKind == kind) Close(); return true; }
        if (popup != null && popupKind != kind) return false;
        BuildFactory(f);
        return true;
    }

    void BuildFactory(Factory f)
    {
        var g = Game.I;
        int ci = f.CropIndex;
        Item outp = Factory.Outputs[f.index];
        var win = Open("factory" + f.index, Loc.T("fac" + f.index), 668, false, -360);
        Row(win, -110, Icons.Of(outp), Loc.T("drink" + f.index), Factory.Need + " " + Loc.Crop(Factory.Inputs[f.index]) + " → " + g.PriceOf(outp), null, null, null, Color.white, Color.white, true, null);
        BuyRow(win, -276, Icons.Get("fac" + f.index), Loc.T("factory_word") + "  " + Loc.T("lvl") + (f.Lvl + 1),
            Loc.T("fast") + " +" + (f.Lvl * 50) + "%" + (f.Lvl >= Factory.MaxLvl ? "" : " → +" + ((f.Lvl + 1) * 50) + "%"),
            f.UpgradeCost, f.Lvl >= Factory.MaxLvl, Loc.T("upgrade"), () => { Save.D.factoryLvl[f.index]++; f.Rebuild(true); }, () => BuildFactory(f));
        bool hired = Save.D.workers.Contains(ci);
        int wl = Save.D.workerLvl[ci];
        if (hired)
            BuyRow(win, -442, Icons.Get("worker" + ci), Loc.T("worker") + "  " + Loc.T("lvl") + (wl + 1),
                Loc.T("fast") + " +" + (wl * 18) + "%" + (wl >= Barn.MaxWorkerLvl ? "" : " → +" + ((wl + 1) * 18) + "%"),
                Barn.WorkerUpgradeCost(ci), wl >= Barn.MaxWorkerLvl, Loc.T("upgrade"), () => { Save.D.workerLvl[ci]++; Sfx.Hire(); }, () => BuildFactory(f));
        else if (!g.world.WorkerUnlocked(ci)) Row(win, -442, Icons.Get("worker" + ci), Loc.T("worker"), Loc.T("need_field"), null, null, null, Color.white, Color.white, false, null);
        else BuyRow(win, -442, Icons.Get("worker" + ci), Loc.T("worker"), Loc.T("fac_worker_info"), Barn.Costs[ci], false, Loc.T("hire"), () => { Save.D.workers.Add(ci); g.world.SpawnWorker(ci, true); }, () => BuildFactory(f));
    }

    // ---- beehives
    public bool ShowApiary(Apiary a, bool on)
    {
        if (!on) { if (popupKind == "apiary") Close(); return true; }
        if (popup != null && popupKind != "apiary") return false;
        BuildApiary(a);
        return true;
    }

    void BuildApiary(Apiary a)
    {
        var win = Open("apiary", Loc.T("apiary"), 500, false, -420);
        Row(win, -110, Icons.Of(Item.Honey), Loc.T("prod_honey"), Loc.T("honey_info"), null, null, null, Color.white, Color.white, true, null);
        if (Save.D.beekeeper) Row(win, -276, Icons.Get("beekeeper"), Loc.T("beekeeper"), Loc.T("hired"), null, null, null, Color.white, Color.white, true, null);
        else BuyRow(win, -276, Icons.Get("beekeeper"), Loc.T("beekeeper"), Loc.T("beekeeper_info"), Apiary.KeeperCost, false, Loc.T("hire"), a.Hire, () => BuildApiary(a));
    }

    // ---- settings
    public void OpenSettings() { resetArmed = false; BuildSettings(); }

    void BuildSettings()
    {
        var win = Open("settings", Loc.T("settings"), Game.TestTools ? 870 : 720);
        if (Game.TestTools)
        {
            RectTransform tf;
            UIKit.Button("test", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 210), new Vector2(620, 110), UIKit.Orange, UIKit.OrangeDark, 28, () =>
            {
                Game.I.AddCoins(5000); Game.I.AddGems(100);
                Save.D.piggy = Mathf.Min(Store.PiggyMax, Save.D.piggy + 5000); PiggyChanged();
                Sfx.Unlock();
                Toast("+5000  +100");
            }, out tf);
            UIKit.Icon("c", tf, Icons.Get("coin"), new Vector2(-190, 0), 52); UIKit.Label("c1", tf, "+5000", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(-82, 2), new Vector2(150, 60));
            UIKit.Icon("g", tf, Icons.Get("gem"), new Vector2(60, 0), 52); UIKit.Label("g1", tf, "+100", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(158, 2), new Vector2(130, 60));
        }
        Row(win, -120, Icons.Get("drop"), Loc.T("sound"), null, null, Save.D.sound ? Loc.T("on") : Loc.T("off"), null, Save.D.sound ? UIKit.Green : UIKit.Grey, Save.D.sound ? UIKit.GreenDark : UIKit.GreyDark, true, () =>
        {
            Save.D.sound = !Save.D.sound; Save.Dirty();
            Sfx.SetEnabled(Save.D.sound);
            Reopen(BuildSettings);
        });
        win.GetChild(win.childCount - 1).Find("i").GetComponent<Image>().sprite = UIKit.Bolt;
        win.GetChild(win.childCount - 1).Find("i").GetComponent<Image>().color = UIKit.Orange;
        ((RectTransform)win.GetChild(win.childCount - 1).Find("i")).sizeDelta = new Vector2(76, 76);
        Row(win, -290, Icons.Get("worker0"), Loc.T("language"), null, null, Loc.T("lang_name"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
        {
            Loc.Lang = 1 - Loc.Lang; Save.D.lang = Loc.Lang; Save.Dirty();
            Build();
            BuildSettings();
        });
        RectTransform f;
        UIKit.Button("reset", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(620, 110), resetArmed ? UIKit.Pink : UIKit.Grey, resetArmed ? UIKit.PinkDark : UIKit.GreyDark, 28, () =>
        {
            if (!resetArmed) { resetArmed = true; Reopen(BuildSettings); return; }
            Game.I.ResetProgress();
        }, out f);
        UIKit.Label("t", f, resetArmed ? Loc.T("reset_sure") : Loc.T("reset"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 60));
    }

    // ---- garage: vehicles are bought once with emeralds and then ridden for free
    public void OpenBike() { BuildGarage(); }

    void BuildGarage()
    {
        var g = Game.I;
        int n = Models.VehicleCount;
        bool riding = Save.D.vehicle >= 0;
        var win = Open("garage", Loc.T("garage"), 136 + n * 166 + (riding ? 150 : 0));
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            bool owned = Save.D.vehicles.Contains(i), current = Save.D.vehicle == i;
            float y = -110 - i * 166;
            string sub = Loc.T("fast") + " +" + Mathf.RoundToInt((Player.VehicleSpeed(i) - 1f) * 100f) + "%";
            if (current) Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub + "   •  " + Loc.T("riding"), null, null, null, Color.white, Color.white, true, null, new Color32(0xBF, 0xF0, 0xD2, 255));
            else if (owned) Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub, null, Loc.T("ride"), null, UIKit.Blue, UIKit.BlueDark, true, () => { g.player.SetVehicle(idx); Sfx.Hire(); Close(); });
            else
            {
                Row(win, y, Icons.Get("veh" + i), Loc.T("veh" + i), sub, null, Loc.T("buy"), Icons.Get("gem"), UIKit.Green, UIKit.GreenDark, true, () =>
                {
                    if (!g.SpendGems(Player.VehCost[idx])) { Sfx.Error(); Toast(Loc.T("no_gems")); return; }
                    Save.D.vehicles.Add(idx); Save.Dirty();
                    g.player.SetVehicle(idx);
                    Sfx.Unlock();
                    Close();
                });
                Price(win.GetChild(win.childCount - 1), Player.VehCost[i].ToString());
            }
        }
        if (riding)
        {
            RectTransform f;
            UIKit.Button("walk", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(460, 110), UIKit.Grey, UIKit.GreyDark, 28, () => { g.player.SetVehicle(-1); Close(); }, out f);
            UIKit.Label("t", f, Loc.T("walk"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(440, 60));
        }
    }
}
