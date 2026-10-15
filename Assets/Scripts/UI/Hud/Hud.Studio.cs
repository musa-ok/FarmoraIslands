using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What is seen as the game opens, in two parts (both made from the designer's pictures in Resources/Studio).
/// First the studio's splash, dark with gold: the "N" mark swells in and lands, a light runs over its metal again
/// and again, a glint flares on it, gold dust drifts up; "NEXVORY GAMES" opens out from its middle, the motto and
/// the small print fade in; a voice calls the name out (Resources/Studio/voice) and the mark beats with each word.
/// Then it fades into the game's loading page: the picture of the farm with its bar, which fills in pulls while the
/// percent counts up. When the bar is full the page goes on by itself after a moment (or at a tap), and the game's
/// own title comes over the sea as the camera flies down to the farmer. While all this runs, time moves at most a
/// thirtieth of a second a frame, so that a slow start cannot swallow it; the music starts only when it is over.
/// </summary>
public partial class Hud
{
    RectTransform studio; System.Action studioDone; float studioAt;
    public bool StudioShowing => studioDone != null;
    /// <summary>0: nothing, 1: the splash or the loading page is running, 2: the bar is full (a tap, or a moment, and the game begins).</summary>
    public int StudioStage { get; private set; }
    /// <summary>Whether the opening already showed the game's name (it does not: the title over the sea follows it).</summary>
    public bool OpeningHadTitle => false;

    /// <summary>The opening's clock: real time, so that the voice and what moves with it stay together whatever the frame
    /// rate; when a film is being recorded frame by frame, the film's own time.</summary>
    static float OpenNow => Time.captureFramerate > 0 ? Time.time : Time.unscaledTime;

    static Sprite stGlow, stSpark, stFlare;
    const float PicW = 768f, PicH = 1376f;          // the splash picture
    const float SplashSeconds = 4.1f, LoadSeconds = 3.0f, TapWait = 0.9f;   // the studio's splash; how long the bar takes; how long the full bar stays before the page goes on by itself
    static readonly Color SplashGold = new Color(1f, 0.8f, 0.42f, 1f), SplashLight = new Color(1f, 0.96f, 0.84f, 1f);

    /// <summary>A square white picture whose transparency is given by a function of the place (-1..1 both ways).</summary>
    static Sprite StudioSprite(int n, System.Func<float, float, float> alpha)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)) * 255f));
        t.SetPixels32(px); t.Apply(false, true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100);
    }

    static void StudioSprites()
    {
        if (stGlow != null) return;
        stGlow = StudioSprite(128, (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 2.2f));                       // a soft light
        stSpark = StudioSprite(128, (u, v) =>                                                                                         // a four-pointed glint
        {
            float s = Mathf.Sqrt(Mathf.Abs(u)) + Mathf.Sqrt(Mathf.Abs(v)), r = Mathf.Sqrt(u * u + v * v);
            return Mathf.Max(Mathf.Clamp01((1f - s) * 5f), Mathf.Pow(Mathf.Clamp01(1f - r * 3.2f), 1.5f));
        });
    }

    static Sprite Flare()
    {
        // a glint with four long thin arms and a small bright heart
        if (stFlare == null) stFlare = StudioSprite(256, (u, v) =>
        {
            float s = Mathf.Pow(Mathf.Abs(u), 0.36f) + Mathf.Pow(Mathf.Abs(v), 0.36f), rr = Mathf.Sqrt(u * u + v * v);
            return Mathf.Max(Mathf.Clamp01((1f - s) * 3.2f) * Mathf.Clamp01(1.15f - rr), Mathf.Pow(Mathf.Clamp01(1f - rr * 5.5f), 1.6f));
        });
        return stFlare;
    }

    /// <summary>A place given in the picture's own pixels (from its top left) as a position from the picture's middle.</summary>
    static Vector2 PicAt(float px, float py) { return new Vector2(px - PicW * 0.5f, PicH * 0.5f - py); }

    /// <summary>What the opening's voice did the last time (shown in Settings in test mode: a phone has no log to read).</summary>
    public static string VoiceReport = "-";
    static void OpeningLog(string what) { Debug.Log("[Opening] " + what + " | real " + Time.realtimeSinceStartup.ToString("0.00") + "s, frame " + Time.frameCount); }

    /// <summary>One piece of a picture (the mark, a line of words), put where it belongs in the picture's own pixels
    /// (x0,y0 – x1,y1 from its top left), so that it can be moved and faded by itself.</summary>
    static RawImage Piece(Transform pic, Texture tex, string name, float x0, float y0, float x1, float y1)
    {
        var rt = UIKit.Rect(name, pic, MC, MC, PicAt((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), new Vector2(x1 - x0, y1 - y0));
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.texture = tex; raw.raycastTarget = false;
        return raw;
    }

    /// <summary>Keeps a picture's own space (768 x 1376) as large as fits the screen whole, times `zoom`.</summary>
    void FitPicture(RectTransform pic, System.Func<float> zoom = null)
    {
        var root = (RectTransform)transform;
        Tw.Run(600f, k => { if (pic == null) return; Vector2 size = root.rect.size; pic.localScale = Vector3.one * Mathf.Min(size.x / PicW, size.y / PicH) * (zoom != null ? zoom() : 1f); }, null, 0, null, pic);
    }

    /// <summary>A band of light that runs once across what `mask` shows (its transparent parts stay dark).</summary>
    static void Sweep(RectTransform over, Texture mask, bool showMask, float width, float delay, float dur, float alpha)
    {
        var win = UIKit.Rect("shine", over, MC, MC, Vector2.zero, over.sizeDelta);
        var mi = win.gameObject.AddComponent<RawImage>(); mi.texture = mask; mi.raycastTarget = false;
        win.gameObject.AddComponent<Mask>().showMaskGraphic = showMask;
        float far = over.sizeDelta.x * 0.5f + width;
        var band = UIKit.Img(UIKit.Rect("band", win, MC, MC, new Vector2(-far, 0), new Vector2(width, over.sizeDelta.y * 2.6f)), stGlow, new Color(SplashLight.r, SplashLight.g, SplashLight.b, alpha)).rectTransform;
        band.localRotation = Quaternion.Euler(0, 0, -24f);
        Tw.Run(dur, k => { if (band != null) band.anchoredPosition = new Vector2(Mathf.Lerp(-far, far, k), 0); }, () => { if (win != null) Destroy(win.gameObject); }, delay, Tw.InOut, band);
    }

    public void PlayStudio(System.Action done)
    {
        StudioSprites();
        Texture2D tBg = Resources.Load<Texture2D>("Studio/nex_bg"), tMark = Resources.Load<Texture2D>("Studio/nex_mark"), tMask = Resources.Load<Texture2D>("Studio/nex_markmask"),
            tTitle = Resources.Load<Texture2D>("Studio/nex_title"), tTag = Resources.Load<Texture2D>("Studio/nex_tag"), tFoot = Resources.Load<Texture2D>("Studio/nex_foot"),
            tLoad = Resources.Load<Texture2D>("Studio/loading"), tLoadBg = Resources.Load<Texture2D>("Studio/loading_bg");
        var voice = Resources.Load<AudioClip>("Studio/voice");
        if (voice != null && voice.loadState != AudioDataLoadState.Loaded) voice.LoadAudioData();      // (it must be in memory before it is asked to play)
        studioDone = done; StudioStage = 1; studioAt = OpenNow;
        Sfx.HoldMusic = true;                           // nothing plays under the voice; the music comes with the game
        studio = UIKit.Fill("studio", transform);
        studio.gameObject.AddComponent<CanvasGroup>();
        // a sheet under everything that takes the tap wherever it lands
        var sheet = UIKit.Img(UIKit.Fill("sheet", studio), null, Color.black, true);
        var tapAll = sheet.gameObject.AddComponent<Button>(); tapAll.transition = Selectable.Transition.None;
        tapAll.onClick.AddListener(SkipStudio);
        bool pictures = tBg != null && tMark != null && tMask != null && tTitle != null && tTag != null && tFoot != null && tLoad != null && tLoadBg != null;
        OpeningLog("start: pictures " + pictures + ", voice " + (voice != null ? voice.loadState.ToString() : "MISSING") + ", sound on " + Sfx.Enabled);
        if (!pictures) { Tw.After(0.05f, EndStudio, studio); return; }

        // ================================================================ the loading page (under the splash until that fades)
        var load = UIKit.Fill("load", studio);
        var blur = UIKit.Fill("around", load).gameObject.AddComponent<RawImage>(); blur.texture = tLoadBg; blur.raycastTarget = false;
        var lpic = UIKit.Rect("pic", load, MC, MC, Vector2.zero, new Vector2(PicW, PicH));
        float progress = 0f; bool loading = false, full = false; float loadAt = 0f;
        FitPicture(lpic, () => 1.05f - 0.05f * Tw.OutCubic(Mathf.Clamp01(loading ? (OpenNow - loadAt) / 1.2f : 0f)));      // (it settles back a little as it comes up)
        var limg = UIKit.Fill("img", lpic).gameObject.AddComponent<RawImage>(); limg.texture = tLoad; limg.raycastTarget = false;
        // the bar's filling: the picture's own greens, light over dark, growing from the left
        const float bx0 = 122f, bx1 = 647f, by0 = 1226f, by1 = 1277f, bh = by1 - by0;
        var fill = UIKit.Panel("fill", lpic, MC, new Vector2(0f, 0.5f), PicAt(bx0, (by0 + by1) * 0.5f), new Vector2(bh, bh), new Color32(0x8E, 0xD1, 0x05, 255), 12).rectTransform;
        fill.gameObject.AddComponent<RectMask2D>();
        var fhi = UIKit.Rect("hi", fill, MC, MC, Vector2.zero, Vector2.zero);
        fhi.anchorMin = new Vector2(0f, 0.48f); fhi.anchorMax = Vector2.one; fhi.offsetMin = new Vector2(3, 0); fhi.offsetMax = new Vector2(-3, -3);
        var fhiImg = UIKit.Img(fhi, UIKit.Round, new Color32(0xEE, 0xF8, 0x4C, 255)); fhiImg.type = Image.Type.Sliced; fhiImg.pixelsPerUnitMultiplier = 4f;
        var run = UIKit.Img(UIKit.Rect("run", fill, new Vector2(0f, 0.5f), MC, Vector2.zero, new Vector2(90, 150)), stGlow, new Color(1, 1, 1, 0.35f)).rectTransform;
        run.localRotation = Quaternion.Euler(0, 0, -20f);
        fill.gameObject.SetActive(false);
        var tip = UIKit.Img(UIKit.Rect("tip", lpic, MC, MC, PicAt(bx0, (by0 + by1) * 0.5f), new Vector2(86, 86)), stSpark, new Color(1, 1, 1, 0f)).rectTransform;
        var pct = UIKit.Label("pct", lpic, "", 64, Color.white, TextAnchor.MiddleCenter, PicAt((bx0 + bx1) * 0.5f, (by0 + by1) * 0.5f + 1f), new Vector2(400, 90));
        pct.rectTransform.localScale = Vector3.one * 0.5f;      // (drawn large and shown at half size, so that it stays sharp when the page is scaled up)
        var po = pct.gameObject.AddComponent<Outline>(); po.effectColor = new Color32(0x6A, 0x2C, 0x08, 255); po.effectDistance = new Vector2(4, -4);
        var po2 = pct.gameObject.AddComponent<Shadow>(); po2.effectColor = new Color32(0x6A, 0x2C, 0x08, 255); po2.effectDistance = new Vector2(0, -6);
        // a few glints on the page's shiny things (the coins, the gem, the title's stars)
        float[] gx = { 660, 708, 624, 708, 598, 634, 120, 665 }, gy = { 62, 96, 1112, 1142, 96, 262, 118, 150 };
        for (int i = 0; i < gx.Length; i++)
        {
            var gl = UIKit.Img(UIKit.Rect("glint", lpic, MC, MC, PicAt(gx[i], gy[i]), new Vector2(64, 64)), stSpark, Color.clear);
            var grt = gl.rectTransform; float ph = i * 1.7f, sp = 2.2f + (i % 3) * 0.6f;
            Tw.Run(600f, k => { if (grt == null) return; float t = OpenNow - studioAt, s = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * sp + ph)), 3f); grt.localScale = Vector3.one * (0.4f + s); grt.localRotation = Quaternion.Euler(0, 0, t * 50f); gl.color = new Color(1, 1, 1, s); }, null, 0, null, grt);
        }
        System.Action startLoading = () =>
        {
            if (fill == null) return;
            loading = true; loadAt = OpenNow;
            fill.gameObject.SetActive(true);
            OpeningLog("loading page");
            Tw.Run(LoadSeconds, k =>
            {
                // three pulls with rests between them, the way loading goes
                progress = 0.34f * Tw.InOut(Mathf.Clamp01(k / 0.26f)) + 0.36f * Tw.InOut(Mathf.Clamp01((k - 0.34f) / 0.26f)) + 0.30f * Tw.InOut(Mathf.Clamp01((k - 0.7f) / 0.28f));
            }, () => { progress = 1f; full = true; }, 0.35f, null, fill);
        };
        Tw.Run(600f, k =>
        {
            if (fill == null) return;
            float t = OpenNow - studioAt, w = Mathf.Lerp(bh, bx1 - bx0, progress);
            fill.sizeDelta = new Vector2(w, bh);
            run.anchoredPosition = new Vector2(Mathf.Repeat(t * 260f, (bx1 - bx0) + 240f) - 120f, 0);
            int shown = Mathf.RoundToInt(progress * 100f);
            pct.text = loading ? (Loc.Lang == 0 ? "%" + shown : shown + "%") : "";
            tip.anchoredPosition = PicAt(bx0 + w - 6f, (by0 + by1) * 0.5f);
            tip.localRotation = Quaternion.Euler(0, 0, t * 140f);
            float moving = loading && !full ? 1f : 0f;
            tip.GetComponent<Image>().color = new Color(1, 1, 1, moving * (0.65f + 0.35f * Mathf.Sin(t * 14f)));
            if (StudioStage == 1 && full)
            {
                // loaded: the bar gives a flash; a tap, or a moment, and the game begins
                StudioStage = 2; fullAt = OpenNow;
                OpeningLog("loaded");
                Sfx.Quest(); Haptics.Light();
                var flash = UIKit.Img(UIKit.Rect("barFlash", lpic, MC, MC, PicAt((bx0 + bx1) * 0.5f, (by0 + by1) * 0.5f), new Vector2(bx1 - bx0 + 160, 190)), stGlow, new Color(1f, 1f, 0.7f, 0.6f));
                Tw.Run(0.55f, q => { if (flash != null) flash.color = new Color(1f, 1f, 0.7f, 0.55f * (1f - q)); }, () => { if (flash != null) Destroy(flash.gameObject); }, 0, null, flash);
                Tw.Punch(pct.transform, 0.3f, 0.35f, 0.5f);
            }
            else if (StudioStage == 2 && OpenNow - fullAt > TapWait) { OpeningLog("going on"); EndStudio(); }
        }, null, 0, null, fill);

        // ================================================================ the studio's splash, over it
        var dark = UIKit.Fill("dark", studio);
        var darkCg = dark.gameObject.AddComponent<CanvasGroup>(); darkCg.blocksRaycasts = false;
        UIKit.Img(UIKit.Fill("black", dark), null, Color.black);
        var back = UIKit.Fill("bg", dark).gameObject.AddComponent<RawImage>(); back.texture = tBg; back.raycastTarget = false; back.color = new Color(1, 1, 1, 0);
        Tw.Run(0.6f, k => { if (back != null) back.color = new Color(1, 1, 1, k); }, null, 0.05f, null, back);
        var pic = UIKit.Rect("pic", dark, MC, MC, Vector2.zero, new Vector2(PicW, PicH));
        FitPicture(pic);

        // ---- gold dust drifting up, all through
        var rnd = new System.Random(7);
        System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 26; i++)
        {
            float x = R(60f, 708f), y0 = R(380f, 1100f), size = R(5f, 15f), speed = R(14f, 44f), ph = R(0f, 6.28f), sway = R(8f, 26f), life = R(4f, 7f);
            var d = UIKit.Img(UIKit.Rect("dust", pic, MC, MC, PicAt(x, y0), Vector2.one * size), stGlow, Color.clear);
            var drt = d.rectTransform;
            Tw.Run(600f, k =>
            {
                if (drt == null) return;
                float t = OpenNow - studioAt, u = Mathf.Repeat(t / life + ph, 1f);
                drt.anchoredPosition = PicAt(x + Mathf.Sin(t * 0.9f + ph) * sway, y0 - u * speed * life);
                d.color = new Color(SplashGold.r, SplashGold.g, SplashGold.b, Mathf.Sin(u * Mathf.PI) * (0.35f + 0.25f * Mathf.Sin(t * 5f + ph)) * Mathf.Clamp01(t - 0.4f));
            }, null, 0, null, drt);
        }

        // ---- the mark: it swells in out of the dark and lands; from then on it breathes, and jumps with the voice
        const float markAtT = 0.3f;
        Vector2 markAt = PicAt(386f, 604.5f);
        var aura = UIKit.Img(UIKit.Rect("aura", pic, MC, MC, markAt, new Vector2(640, 640)), stGlow, Color.clear);
        var mark = Piece(pic, tMark, "mark", 236, 478, 536, 731);
        var mrt = mark.rectTransform;
        float kick = 0f; bool landed = false;
        mrt.localScale = Vector3.one * 0.55f; mark.color = new Color(1, 1, 1, 0);
        Tw.Run(0.8f, k => { if (mrt == null) return; mrt.localScale = Vector3.one * Mathf.LerpUnclamped(0.55f, 1f, Tw.OutBack(k)); mark.color = new Color(1, 1, 1, Mathf.Clamp01(k * 2.2f)); }, () => landed = true, markAtT, null, mrt);
        Tw.Run(600f, k =>
        {
            if (mrt == null) return;
            float t = OpenNow - studioAt;
            if (landed) mrt.localScale = Vector3.one * (1f + 0.012f * Mathf.Sin(t * 2.4f) + kick);
            // the light behind it comes up with it and then breathes
            aura.color = new Color(SplashGold.r, SplashGold.g, SplashGold.b, Mathf.Clamp01((t - markAtT) / 0.9f) * (0.03f + 0.012f * Mathf.Sin(t * 2.4f) + kick * 0.3f));
        }, null, 0, null, mrt);
        Tw.After(markAtT + 0.25f, () => Sfx.Pop(0.8f), studio);
        // a ring of light spreads from behind it as it lands
        var ring = UIKit.Img(UIKit.Rect("ring", pic, MC, MC, markAt, new Vector2(460, 460)), stGlow, Color.clear);
        ring.transform.SetSiblingIndex(aura.transform.GetSiblingIndex());
        Tw.Run(1.0f, k => { if (ring == null) return; ring.rectTransform.localScale = Vector3.one * (0.5f + 1.9f * Tw.OutCubic(k)); ring.color = new Color(SplashGold.r, SplashGold.g, SplashGold.b, 0.09f * (1f - k)); }, () => { if (ring != null) Destroy(ring.gameObject); }, markAtT + 0.35f, null, ring);
        // a light runs over its metal, again and again
        float[] sweeps = { markAtT + 0.7f, markAtT + 1.95f, markAtT + 3.1f };
        foreach (float at in sweeps) Sweep(mrt, tMask, false, 150f, at, 0.8f, 0.9f);
        // the glint on its top flares as it lands and with every pass of the light, and never quite goes out
        Vector2 glintAt = PicAt(354f, 555f) - markAt;
        var streak = UIKit.Img(UIKit.Rect("streak", mrt, MC, MC, glintAt, new Vector2(420, 16)), stGlow, Color.clear);
        var glint = UIKit.Img(UIKit.Rect("glint", mrt, MC, MC, glintAt, new Vector2(230, 230)), Flare(), Color.clear);
        Tw.Run(600f, k =>
        {
            if (glint == null) return;
            float t = OpenNow - studioAt, flare = 0f;
            foreach (float at in sweeps) { float u = (t - at - 0.1f) / 0.7f; if (u > 0f && u < 1f) flare = Mathf.Max(flare, Mathf.Sin(u * Mathf.PI)); }
            float on = Mathf.Clamp01((t - markAtT - 0.3f) / 0.4f), s = on * (0.42f + 0.06f * Mathf.Sin(t * 6f) + flare * 0.62f);
            glint.rectTransform.localScale = Vector3.one * s; glint.rectTransform.localRotation = Quaternion.Euler(0, 0, 8f + flare * 30f);
            glint.color = new Color(SplashLight.r, SplashLight.g, SplashLight.b, Mathf.Clamp01(on * (0.5f + 0.5f * flare)));
            streak.rectTransform.localScale = new Vector3(0.25f + flare * 0.8f, 0.7f + flare * 0.5f, 1f);
            streak.color = new Color(SplashLight.r, SplashLight.g, SplashLight.b, on * (0.12f + 0.4f * flare));
        }, null, 0, null, glint);
        // small sparks about it
        for (int i = 0; i < 9; i++)
        {
            float ang = R(0f, 6.28f), far = R(120f, 190f), size = R(22f, 46f), ph = R(0f, 6.28f), sp = R(2.4f, 4.2f);
            var gl = UIKit.Img(UIKit.Rect("spark", pic, MC, MC, markAt + new Vector2(Mathf.Cos(ang) * far, Mathf.Sin(ang) * far * 0.8f), Vector2.one * size), stSpark, Color.clear);
            var grt = gl.rectTransform;
            Tw.Run(600f, k => { if (grt == null) return; float t = OpenNow - studioAt, s = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * sp + ph)), 4f) * Mathf.Clamp01(t - markAtT - 0.6f); grt.localScale = Vector3.one * s; gl.color = new Color(SplashGold.r, SplashGold.g, SplashGold.b, s); }, null, 0, null, grt);
        }

        // ---- the name opens out from its middle, and a light runs along it
        const float nameAt = 1.15f;
        var wipe = UIKit.Rect("name", pic, MC, MC, PicAt(384f, 760f), new Vector2(0, 68));
        wipe.gameObject.AddComponent<RectMask2D>();
        var title = UIKit.Rect("title", wipe, MC, MC, Vector2.zero, new Vector2(552, 68));
        var ti = title.gameObject.AddComponent<RawImage>(); ti.texture = tTitle; ti.raycastTarget = false;
        Tw.Run(0.85f, k => { if (wipe != null) wipe.sizeDelta = new Vector2(Mathf.Lerp(0f, 560f, Tw.OutCubic(k)), 68); }, null, nameAt, null, wipe);
        Sweep(title, tTitle, true, 110f, nameAt + 0.75f, 0.9f, 0.85f);
        Sweep(title, tTitle, true, 110f, nameAt + 2.3f, 0.9f, 0.7f);
        // the motto under it settles in from a little wider; the small print fades in
        var tag = Piece(pic, tTag, "motto", 165, 796, 602, 830);
        var tgr = tag.rectTransform; tag.color = new Color(1, 1, 1, 0);
        Tw.Run(0.8f, k => { if (tgr == null) return; tag.color = new Color(1, 1, 1, k); tgr.localScale = new Vector3(Mathf.Lerp(1.14f, 1f, Tw.OutCubic(k)), 1f, 1f); }, null, nameAt + 0.6f, null, tgr);
        var foot = Piece(pic, tFoot, "foot", 262, 1303, 504, 1335);
        foot.color = new Color(1, 1, 1, 0);
        Tw.Run(0.7f, k => { if (foot != null) foot.color = new Color(1, 1, 1, k); }, null, nameAt + 1.1f, null, foot);

        // ---- then it gives way to the loading page
        Tw.After(SplashSeconds, () =>
        {
            if (dark == null) return;
            startLoading();
            Tw.Run(0.6f, k => { if (darkCg != null) darkCg.alpha = 1f - k; }, () => { if (dark != null) Destroy(dark.gameObject); }, 0, Tw.InOut, dark);
        }, studio);

        // ---- the voice, and the mark's jump on each of its words. It starts a little after the mark has landed, and
        // only once the sound output is really running (on a phone that can take a moment after the app opens: a voice
        // started before that is never heard). Then it is checked: if it did not take, it is started again.
        const float voiceAt = 0.95f;
        float[] beatFor = { 0.38f, 0.4f, 1.05f }, beatBy = { 0.07f, 0.09f, 0.13f }, beatOff = { 0.02f, 0.47f, 0.98f };
        double clock0 = AudioSettings.dspTime; float began = 0f; bool spoken = false; int tries = 0;
        VoiceReport = voice == null ? "dosya yok" : !Sfx.Enabled ? "ses kapalı" : "bekliyor";
        System.Action speak = null;
        speak = () =>
        {
            if (studio == null) return;
            tries++;
            if (voice != null) Sfx.Say(voice, 1f); else Sfx.Quest();
            OpeningLog("voice try " + tries + ": " + (voice != null ? voice.length.ToString("0.00") + "s " + voice.loadState : "MISSING") + ", " + Sfx.Probe());
            float t0 = OpenNow;
            Tw.Run(4f, k =>
            {
                if (t0 < 0f || OpenNow - t0 < 0.3f) return;
                t0 = -1f;
                float at = Sfx.SayTime;
                VoiceReport = (at > 0.05f ? "çaldı" : "ÇALMADI") + " (deneme " + tries + ", " + at.ToString("0.00") + "s, saat " + (AudioSettings.dspTime - clock0).ToString("0.0") + ")";
                OpeningLog("voice check: " + VoiceReport + ", " + Sfx.Probe());
                if (at <= 0.05f && tries < 4 && voice != null && Sfx.Enabled) speak();
            }, null, 0, null, studio);
        };
        for (int b = 0; b < 3; b++)
        {
            float by2 = beatBy[b], off = beatOff[b], len = beatFor[b]; int n = b; bool hit = false; float hitAt = 0f;
            Tw.Run(60f, k =>
            {
                if (!spoken || mrt == null) return;
                if (OpenNow - began < off) return;
                if (!hit) { hit = true; hitAt = OpenNow; Haptics.Light(); }
                float u = (OpenNow - hitAt) / len;
                if (u >= 1f) { if (u < 1.5f && n == 2) kick = 0f; return; }
                kick = by2 * (n == 2 ? Mathf.Sin(Mathf.Min(1f, u * 3.5f) * Mathf.PI * 0.5f) * (1f - Mathf.Clamp01((u - 0.55f) / 0.45f)) : Mathf.Sin(u * Mathf.PI));
            }, null, 0, null, studio);
        }
        Tw.Run(60f, k =>
        {
            if (spoken || studio == null) return;
            float waited = k * 60f;                     // (the show's own clock: the first frames after the app opens are long ones)
            if (waited < voiceAt) return;
            // the sound clock has moved on since the opening began: the output is running (or two seconds have gone by: say it anyway)
            if (AudioSettings.dspTime - clock0 < 0.2 && waited < voiceAt + 2f) return;
            spoken = true; began = OpenNow;
            speak();
        }, null, 0, null, studio);
    }
    float fullAt;

    /// <summary>A tap: when the splash has loaded and is waiting, it moves on (while it is still loading a tap does nothing).</summary>
    public void SkipStudio() { if (StudioShowing && StudioStage == 2 && OpenNow - fullAt > 0.15f) { OpeningLog("tapped"); EndStudio(); } }

    void EndStudio()
    {
        if (studioDone == null) return;
        OpeningLog("end");
        Sfx.HoldMusic = false;
        var done = studioDone; studioDone = null; StudioStage = 0;
        var root = studio; studio = null;
        Sfx.Unlock();
        done();
        if (root == null) return;
        var cg = root.GetComponent<CanvasGroup>(); cg.blocksRaycasts = false;
        Tw.Run(0.55f, k => { if (cg != null) cg.alpha = 1f - k; }, () => { if (root != null) Destroy(root.gameObject); }, 0, Tw.InOut, root);
    }
}
