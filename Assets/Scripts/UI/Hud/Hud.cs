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
    readonly List<float> introY = new List<float>();        // each title letter's own height: the wave moves it about this
    RectTransform coinIcon, gemIcon, blockIcon, piggyBadge, piggyDot, boostBadge;
    float shownCoins;
    int lastCoins = -1, lastGems = -1, lastBlocks = -1;

    RectTransform invRoot, valuePill, invView, invContent, invMore, invArrow;
    ScrollRect invScroll; Image invCatch; Text invMoreT; bool invOpen;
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
    bool quiet, forced;
    Rect lastSafe;
    Vector2Int lastScreen;

    static readonly Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1), BR = new Vector2(1, 0), BC = new Vector2(0.5f, 0), TC = new Vector2(0.5f, 1), MC = new Vector2(0.5f, 0.5f);

    public bool PopupOpen => popup != null;
    /// <summary>Which window is on screen ("" for none): for the test bot.</summary>
    public string PopupKind => popup != null ? popupKind : "";
    /// <summary>Closes the window of this kind, if that is the one on screen.</summary>
    public void CloseKind(string kind) { if (popup != null && popupKind == kind) Close(); }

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
        h.Listen();
        return h;
    }

    /// <summary>The HUD hears about the game through GameEvents; nothing in the world code calls it directly.</summary>
    void Listen()
    {
        GameEvents.ToastRequested += Toast;
        GameEvents.PiggyChanged += PiggyChanged;
        GameEvents.KeysChanged += OnKeys;
        GameEvents.CropLevelUp += (crop, level) => RefreshInventory();
        GameEvents.PanelHandler = OnPanel;
        ListenFeedback();
        ListenGoals();
        ListenTutorial();
    }

    /// <summary>The player stepped into or out of a building's ring: open or close that building's panel.</summary>
    /// <summary>How long the farmer must have stood in a ring before its window opens (seconds).</summary>
    const float RingStand = 0.3f;

    bool OnPanel(object owner, bool inside)
    {
        // A full window (a farm, a factory, the bee tree, a mine, the harbour, the kennel) opens only for a farmer who
        // has stopped in the ring: walking or riding through one on the way somewhere else opens nothing. The ring
        // asks again every frame, so the window comes as soon as the farmer stands.
        if (inside && (owner is Farm || owner is Factory || owner is BeeTree || owner is Mine || owner is Harbor || owner is Kennel))
        {
            var pl = Game.I != null ? Game.I.player : null;
            if (pl != null && pl.stillFor < RingStand) return false;
        }
        if (owner is Barn) { ShowBarn(inside); return true; }
        if (owner is Pen) { ShowPen((Pen)owner, inside); return true; }
        if (owner is CowPen) { ShowCowPen((CowPen)owner, inside); return true; }
        if (owner is Silo) { ShowWheatFarm(inside); return true; }
        if (owner is Bakery) { ShowBakery(inside); return true; }
        if (owner is Farm) return ShowFarm((Farm)owner, inside);
        if (owner is Factory) return ShowFactory((Factory)owner, inside);
        if (owner is BeeTree) return ShowBeeTree((BeeTree)owner, inside);
        if (owner is Mine) return ShowMine((Mine)owner, inside);
        if (owner is Harbor) return ShowHarbor(inside);
        if (owner is Kennel) return ShowPets(inside);
        return true;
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
        coinT = Pill(new Vector2(-50, -150), 410, Icons.Get("coin"), out coinIcon);
        gemT = Pill(new Vector2(-50, -254), 370, Icons.Get("gem"), out gemIcon);
        blockT = Pill(new Vector2(-50, -358), 250, Icons.Get("block"), out blockIcon);
        blockT.transform.parent.gameObject.SetActive(false);      // land blocks are gone: everything is bought with coins
        BuildLevel();
        BuildTutorialChip();

        // ---- left buttons
        var pig = UIKit.Panel("piggy", main, TL, TL, new Vector2(24, -366), new Vector2(104, 104), Color.white, 52, true);
        UIKit.Shadow(pig.transform, new Vector2(104, 104), 52);
        UIKit.Icon("i", pig.transform, Icons.Get("piggy"), new Vector2(0, 0), 92);
        var pb = pig.gameObject.AddComponent<Button>(); pb.transition = Selectable.Transition.None;
        pb.onClick.AddListener(() => { Sfx.Tap(); OpenPiggy(); });
        var badge = UIKit.Panel("badge", pig.transform, new Vector2(0.5f, 0), MC, new Vector2(0, -6), new Vector2(96, 36), UIKit.Pink, 18);
        piggyBadge = (RectTransform)badge.transform;
        piggyT = UIKit.Label("t", badge.transform, "0", 26, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(96, 36));
        // a red dot, as if something were waiting there, while it holds emeralds
        piggyDot = UIKit.Icon("dot", pig.transform, UIKit.Dot, new Vector2(40, 40), 32, new Color(1f, 0.22f, 0.28f)).rectTransform;
        var pd = piggyDot; Loop(pd, t => pd.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 3f))));

        RectTransform face;
        UIKit.Button("settings", main, TL, TL, new Vector2(26, -502), new Vector2(98, 98), UIKit.Grey, UIKit.GreyDark, 24, OpenSettings, out face);
        UIKit.Icon("i", face, UIKit.Gear, Vector2.zero, 64);
        mapBtn = (RectTransform)UIKit.Button("map", main, TL, TL, new Vector2(26, -616), new Vector2(98, 98), UIKit.Orange, UIKit.OrangeDark, 24, OpenMap, out face).transform;
        UIKit.Icon("i", face, UIKit.Map, Vector2.zero, 66);
        BuildExtraButtons();

        // ---- right buttons
        // the store (everything bought with real money) on top, where it is seen first
        UIKit.Button("store", main, BR, BR, new Vector2(18, 768), new Vector2(160, 150), UIKit.Pink, UIKit.PinkDark, 30, OpenPacks, out face);
        UIKit.Icon("i", face, Icons.Get("cart"), new Vector2(-6, 0), 132);
        UIKit.Button("costume", main, BR, BR, new Vector2(18, 600), new Vector2(160, 150), UIKit.Teal, UIKit.TealDark, 30, OpenCostumes, out face);
        UIKit.Icon("i", face, Icons.Get("wardrobe"), new Vector2(-6, 0), 124);
        shopBtn = (RectTransform)UIKit.Button("shop", main, BR, BR, new Vector2(18, 432), new Vector2(160, 150), UIKit.Orange, UIKit.OrangeDark, 30, OpenShop, out face).transform;
        UIKit.Icon("i", face, Icons.Get("upgrade"), new Vector2(-6, 2), 126);
        UIKit.Button("bike", main, BR, BR, new Vector2(18, 264), new Vector2(160, 150), UIKit.Blue, UIKit.BlueDark, 30, OpenBike, out face);
        UIKit.Icon("i", face, Icons.Get("veh3"), new Vector2(-6, 0), 130);
        var bb = UIKit.Panel("badge", face, new Vector2(0.5f, 0), MC, new Vector2(-6, 8), new Vector2(104, 38), new Color(0.1f, 0.1f, 0.2f, 0.75f), 19);
        boostBadge = (RectTransform)bb.transform;
        boostT = UIKit.Label("t", bb.transform, "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(104, 38));
        boostBadge.gameObject.SetActive(false);

        // ---- carried items (top right): a few rows are shown; the "+N" pill under them opens the whole list, which scrolls
        invRoot = UIKit.Rect("inv", main, TR, TR, new Vector2(0, -70), new Vector2(300, 900));
        var vp = UIKit.Panel("value", invRoot, TR, TR, new Vector2(46, 0), new Vector2(236, 64), UIKit.Cream, 32);
        UIKit.Shadow(vp.transform, new Vector2(236, 64), 32, 0.16f);
        valuePill = (RectTransform)vp.transform;
        UIKit.Icon("i", vp.transform, Icons.Get("coin"), new Vector2(-74, 0), 52);
        valueT = UIKit.Label("t", vp.transform, "0", 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(12, 1), new Vector2(130, 64));
        invView = UIKit.Rect("view", invRoot, TR, TR, new Vector2(46, -70), new Vector2(360, 500));
        invCatch = UIKit.Img(invView, null, new Color(0, 0, 0, 0), true);      // takes the finger while the list is open, so it scrolls instead of steering
        invView.gameObject.AddComponent<RectMask2D>();
        invContent = UIKit.Rect("content", invView, TR, TR, Vector2.zero, new Vector2(360, 500));
        invScroll = invView.gameObject.AddComponent<ScrollRect>();
        invScroll.viewport = invView; invScroll.content = invContent; invScroll.horizontal = false;
        invScroll.movementType = ScrollRect.MovementType.Clamped; invScroll.scrollSensitivity = 40;
        invOpen = false;
        for (int i = 0; i < Balance.ItemCount; i++)
        {
            var row = UIKit.Panel("row" + i, invContent, TR, TR, new Vector2(0, -6 - i * InvPitch), new Vector2(270, 88), UIKit.Cream, 44);
            UIKit.Shadow(row.transform, new Vector2(270, 88), 44, 0.16f);
            invIcons.Add(UIKit.Icon("i", row.transform, Icons.Of((Item)i), new Vector2(-78, 0), 76));
            invTexts.Add(UIKit.Label("t", row.transform, "0", 52, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(18, 1), new Vector2(130, 88)));
            invRows.Add((RectTransform)row.transform);
            row.gameObject.SetActive(false);
        }
        RectTransform mf;
        invMore = (RectTransform)UIKit.Button("more", invRoot, TR, TR, new Vector2(46, -76), new Vector2(226, 70), UIKit.Blue, UIKit.BlueDark, 35, ToggleInventory, out mf).transform;
        invMoreT = UIKit.Label("t", mf, "", 42, Color.white, TextAnchor.MiddleCenter, new Vector2(-44, 1), new Vector2(110, 60));
        invArrow = UIKit.Icon("a", mf, UIKit.Pointer, new Vector2(34, 0), 34).rectTransform;
        invMore.gameObject.SetActive(false);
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
        feedbackLayer = UIKit.Fill("feedback", safe);
        BuildFocus();
        bannerQueue.Clear(); bannerNow = null; coinPool.Clear(); coinFlyWaiting = 0; xpShown = -1f; levelQueued = false; levelGems = levelCoins = 0; levelNew.Clear();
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
    public void SetCamera(Camera cam, int width, int height = 0)
    {
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1.5f;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = height > 0 && width / (float)height > 0.62f ? height / 1920f : width / 1080f;
        forced = true;
    }

    // ================================================================== per frame
    void Update()
    {
        var g = Game.I;
        float dt = Game.RealDt;

        if (!forced && (Screen.width != lastScreen.x || Screen.height != lastScreen.y || Screen.safeArea != lastSafe))
        {
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            lastSafe = Screen.safeArea;
            invDirty = true;
            float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height);
            scaler.matchWidthOrHeight = w / h > 0.62f ? 1f : 0f;
            safe.anchorMin = new Vector2(lastSafe.xMin / w, lastSafe.yMin / h);
            safe.anchorMax = new Vector2(lastSafe.xMax / w, lastSafe.yMax / h);
        }

        TickExtra(g, dt);
        TickCine(dt);
        TickLevel(dt);
        TickCoinFly(dt);
        bool hide = g.state == Game.State.Mini || g.state == Game.State.Intro || g.state == Game.State.Cine;
        mainGroup.alpha = Mathf.MoveTowards(mainGroup.alpha, hide ? 0f : 1f, dt * 6f);
        mainGroup.blocksRaycasts = !hide;
        TickFocus(dt);
        TickGuided();

        // currencies
        shownCoins = Mathf.Abs(shownCoins - Save.D.coins) < 1f ? Save.D.coins : Mathf.Lerp(shownCoins, Save.D.coins, 1 - Mathf.Exp(-14f * dt));
        int sc = Mathf.RoundToInt(shownCoins);
        if (sc != lastCoins) { if (lastCoins >= 0 && sc > lastCoins) Bump(coinIcon); lastCoins = sc; coinT.text = Paradise.On ? "∞" : Loc.Num(sc); }
        if (Save.D.gems != lastGems) { if (lastGems >= 0) Bump(gemIcon); lastGems = Save.D.gems; gemT.text = Paradise.On ? "∞" : lastGems.ToString(); }
        if (Save.D.blocks != lastBlocks) { if (lastBlocks >= 0) Bump(blockIcon); lastBlocks = Save.D.blocks; blockT.text = Paradise.On ? "∞" : lastBlocks.ToString(); }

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
        // (the fish farm's panel opens on the fishing pier: the rod button stays in reach beside it)
        ActionKind want = g.state == Game.State.Playing && (!PopupOpen || popupKind == "farm1") ? g.player.action : ActionKind.None;
        if (want != ActionKind.None && (want != shownAction || g.player.actionItem != shownItem))
        {
            shownAction = want; shownItem = g.player.actionItem;
            actionIcon.sprite = Icons.Get(want == ActionKind.Seed ? "seed" : want == ActionKind.Scythe ? "scythe" : want == ActionKind.Water ? "drop" : want == ActionKind.Milk ? "bucket" : want == ActionKind.Fish ? "rod" : want == ActionKind.Tractor ? "tractor" : "tree");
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
        string hint = (g.state == Game.State.Playing && !PopupOpen && g.world.guide != null && (Save.D.unlocked.Count < TutorialUnlocks || !Tutorial.Done) && FocusName == null) ? g.world.guide.hint : "";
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
            if (introLetters[i] != null) introLetters[i].anchoredPosition = new Vector2(introLetters[i].anchoredPosition.x, introY[i] + Mathf.Sin(Time.unscaledTime * 4f + i * 0.7f) * 14f);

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
        // the name, a word a line: the first word big, what follows smaller under it
        string[] words = Application.productName.ToUpperInvariant().Split(' ');
        introLetters.Clear(); introY.Clear();
        float y = 600f; int n = 0;
        for (int w = 0; w < words.Length; w++)
        {
            string word = words[w];
            int size = w == 0 ? 170 : 116;
            float step = Mathf.Min(w == 0 ? 118f : 84f, 960f / word.Length), x0 = -(word.Length - 1) * step * 0.5f;
            if (w > 0) y -= w == 1 ? 158f : 124f;
            for (int i = 0; i < word.Length; i++, n++)
            {
                var t = UIKit.Label("l" + n, root, word[i].ToString(), size, (n + w) % 2 == 0 ? new Color(1f, 0.86f, 0.25f) : Color.white, TextAnchor.MiddleCenter, new Vector2(x0 + i * step, y), new Vector2(200, 220));
                var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.05f, 0.2f, 0.45f, 1f); ol.effectDistance = w == 0 ? new Vector2(6, -6) : new Vector2(5, -5);
                RectTransform lr = t.rectTransform;
                lr.localScale = Vector3.zero;
                Tw.Run(0.5f, k => lr.localScale = Vector3.one * k, null, 0.15f + n * 0.06f, Tw.OutBack, lr);
                introLetters.Add(lr); introY.Add(y);
            }
        }
        var sub = UIKit.Label("tag", root, Loc.T("tagline"), 64, Color.white, TextAnchor.MiddleCenter, new Vector2(0, y - (words.Length > 1 ? 118f : 150f)), new Vector2(900, 90));
        var so = sub.gameObject.AddComponent<Outline>(); so.effectColor = new Color(0.05f, 0.2f, 0.45f, 0.9f); so.effectDistance = new Vector2(4, -4);
        sub.rectTransform.localScale = Vector3.zero;
        Tw.Run(0.45f, k => sub.rectTransform.localScale = Vector3.one * k, null, 0.9f, Tw.OutBack, sub);
        Tw.Run(0.6f, k => cg.alpha = 1 - k, () => { introLetters.Clear(); introY.Clear(); Destroy(root.gameObject); }, 2.4f, null, root);
    }

    public void Toast(string msg)
    {
        toastT.text = msg; toastT0 = 0; toastT.color = Color.white;
        toastT.gameObject.SetActive(true);
    }

    bool invDirty;
    int[] invCount;
    /// <summary>Asks for the carried-items list to be redrawn; however often this is called, it happens once, at the end of the frame.</summary>
    // carried items list: where it starts below the top edge, what it must stay clear of at the bottom (the costume button's top + a gap),
    // the height of everything but the rows (value pill + the "12/40" line), one row's step, and the "+N" pill's step.
    // With more kinds than InvFew (+1), only InvFew rows are shown and the pill opens the rest as a list that scrolls.
    const float InvTop = 70f, InvBottom = 934f, InvExtra = 130f, InvPitch = 98f, InvMoreStep = 84f;
    const int InvFew = 5;

    public void ToggleInventory() { invOpen = !invOpen; invDirty = true; }

    public void RefreshInventory() { invDirty = true; }

    void LateUpdate() { if (invDirty) { invDirty = false; DrawInventory(); } }

    void DrawInventory()
    {
        var inv = Game.I != null && Game.I.player != null ? Game.I.player.inv : null;
        if (invCount == null || invCount.Length != invRows.Count) invCount = new int[invRows.Count];
        System.Array.Clear(invCount, 0, invCount.Length);
        if (inv != null) for (int k = 0; k < inv.items.Count; k++) { int id = (int)inv.items[k]; if (id < invCount.Length) invCount[id]++; }
        int shown = 0, value = 0;
        for (int i = 0; i < invRows.Count; i++)
        {
            int n = invCount[i];
            bool on = n > 0;
            if (invRows[i].gameObject.activeSelf != on) { invRows[i].gameObject.SetActive(on); if (on) Tw.Pop(invRows[i], 1f, 0.25f); }
            if (!on) continue;
            invTexts[i].text = n.ToString();
            value += n * Game.I.PriceOf((Item)i);
            shown++;
        }

        // a few rows are shown; with more kinds than that the "+N" pill opens the whole list, which ends above the buttons
        // on the right and scrolls if it is longer than that
        float room = Mathf.Max(300f, main.rect.height - InvTop - InvBottom);
        int fitAll = Mathf.Max(1, Mathf.FloorToInt((room - InvExtra) / InvPitch));
        int fitOpen = Mathf.Max(1, Mathf.FloorToInt((room - InvExtra - InvMoreStep) / InvPitch));
        int few = Mathf.Min(InvFew, fitOpen);
        bool more = shown > Mathf.Min(few + 1, fitAll);
        if (!more) invOpen = false;
        int kinds = shown;
        shown = !more ? kinds : invOpen ? Mathf.Min(kinds, fitOpen) : few;       // rows in view
        for (int i = 0, k = 0; i < invRows.Count; i++)
        {
            if (invCount[i] <= 0) continue;
            invRows[i].anchoredPosition = new Vector2(0, -6 - k * InvPitch);
            k++;
        }
        invView.sizeDelta = new Vector2(360, shown * InvPitch + 6);
        invContent.sizeDelta = new Vector2(360, kinds * InvPitch + 6);
        bool scrolls = invOpen && kinds > shown;
        invScroll.vertical = scrolls; invCatch.raycastTarget = invOpen;
        if (!scrolls) { invScroll.StopMovement(); invContent.anchoredPosition = Vector2.zero; }
        invMore.gameObject.SetActive(more);
        if (more)
        {
            invMore.anchoredPosition = new Vector2(46, -76 - shown * InvPitch - 2);
            invMoreT.text = invOpen ? "" : "+" + (kinds - few);
            invArrow.anchoredPosition = new Vector2(invOpen ? -22 : 34, 0);
            invArrow.localRotation = Quaternion.Euler(0, 0, invOpen ? 180 : 0);
        }
        float under = more ? InvMoreStep : 0f;
        valuePill.gameObject.SetActive(shown > 0);
        valueT.text = Loc.Num(value);
        capT.gameObject.SetActive(shown > 0);
        if (inv != null)
        {
            capT.text = inv.Count + "/" + inv.Cap;
            capT.color = inv.Count >= inv.Cap ? new Color(1f, 0.45f, 0.4f) : Color.white;
            capT.rectTransform.anchoredPosition = new Vector2(-24, -80 - shown * InvPitch - under);
        }
    }

    public void PiggyChanged()
    {
        piggyT.text = Loc.Num(Save.D.piggy);
        piggyBadge.gameObject.SetActive(Save.D.piggy > 0);
        piggyDot.gameObject.SetActive(Save.D.piggy > 0);
    }

    public void ShowShake(bool on, string title)
    {
        if (title != null) shakeTitle.text = title;
        shakePanel.gameObject.SetActive(on);
        if (on) { Tw.Pop(shakePanel, 1f, 0.3f); SetShake(0); }
    }

    public void SetShake(float k) { shakeFill.sizeDelta = new Vector2(Mathf.Lerp(32f, 640f, Mathf.Clamp01(k)), 44); }
}
