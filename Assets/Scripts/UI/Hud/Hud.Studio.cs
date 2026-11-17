using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What is seen as the game opens, in two parts.
/// First the studio's splash (as in Sushi Panda), all drawn here with no pictures or recordings: a warm cream backdrop,
/// a coral badge that drops in and lands with a jelly squash and a burst of little stars, "NexVory" popping in letter
/// by letter with a soft marimba note each (rising pentatonic), "GAMES" opening out with a small bell chord, and one
/// light passing over the badge. About three seconds.
/// Then it fades into the game's loading page (the designer's picture in Resources/Studio): the farm with its bar, which
/// fills in pulls while the percent counts up. When the bar is full the page goes on by itself after a moment (or at a
/// tap), and the game's own title comes over the sea as the camera flies down to the farmer. While the splash runs, its
/// clock moves at most a thirtieth of a second a frame, so that a slow start pauses it instead of swallowing part of it;
/// the music starts only when it is all over.
/// </summary>
public partial class Hud
{
    RectTransform studio; System.Action studioDone; float studioAt;
    public bool StudioShowing => studioDone != null;
    /// <summary>0: nothing, 1: the splash or the loading page is running, 2: the bar is full (a tap, or a moment, and the game begins).</summary>
    public int StudioStage { get; private set; }
    /// <summary>Whether the opening already showed the game's name (it does not: the title over the sea follows it).</summary>
    public bool OpeningHadTitle => false;

    /// <summary>The opening's clock: real time, whatever the frame rate; when a film is being recorded frame by frame,
    /// the film's own time.</summary>
    static float OpenNow => Time.captureFramerate > 0 ? Time.time : Time.unscaledTime;

    static Sprite stGlow, stSpark, stStar, stBadge, stBadgeShape; static Texture2D stCream;
    const float PicW = 768f, PicH = 1376f;          // the loading picture
    const float LoadSeconds = 3.0f, TapWait = 0.9f;  // how long the bar takes; how long the full bar stays before the page goes on by itself
    // the studio's splash: when each part of it comes (seconds on its own clock)
    const float SplashSeconds = 2.75f, SplashFade = 0.45f, DropT = 0.1f, LandT = 0.55f, WordT = 0.78f, LetterStep = 0.075f, GamesT = WordT + 7 * LetterStep + 0.1f, ShineT = 1.55f;
    const string StudioWord = "NexVory", StudioGames = "GAMES";
    static readonly Color StudioInk = new Color32(0x1F, 0x2A, 0x44, 255), StudioCoral = new Color32(0xFF, 0x5A, 0x5F, 255), StudioGrey = new Color32(0x8A, 0x6D, 0x5A, 255);
    static readonly Color[] StudioCols = { new Color32(0xFF, 0xC2, 0x3D, 255), new Color32(0x5A, 0xD1, 0xB3, 255), new Color32(0x5B, 0x8D, 0xEF, 255), new Color32(0xFF, 0x80, 0xAB, 255), new Color32(0xFF, 0x9F, 0x43, 255) };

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
        stStar = StudioSprite(128, (u, v) =>                                                                                          // eight corners, long and short by turns
        {
            const float step = Mathf.PI / 4f;
            int s = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(v, u), 2f * Mathf.PI) / step);
            Vector2 p0 = new Vector2(Mathf.Cos(s * step), Mathf.Sin(s * step)) * (s % 2 == 0 ? 1f : 0.38f);
            Vector2 p1 = new Vector2(Mathf.Cos((s + 1) * step), Mathf.Sin((s + 1) * step)) * (s % 2 == 0 ? 0.38f : 1f);
            Vector2 e = p1 - p0, p = new Vector2(u, v) - p0;
            return 0.5f + (e.x * p.y - e.y * p.x) / e.magnitude * 64f;                                                               // (inside the edge, softened over a pixel)
        });
        // the backdrop: warm cream, a little deeper at the bottom
        stCream = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < 64; y++) stCream.SetPixel(0, y, Color.Lerp(new Color32(0xFF, 0xE2, 0xC6, 255), new Color32(0xFF, 0xF8, 0xEC, 255), y / 63f));
        stCream.Apply(false, true);
        // the badge: its rounded square (white: for the lip under it, and to keep the passing light inside it) and its face
        // (orange into coral from the top down, with a soft white gleam at its top left)
        const int n = 256; const float rr = 0.28f;
        var shape = new Color32[n * n]; var face = new Color32[n * n];
        Color top = new Color32(0xFF, 0x9A, 0x5C, 255), bottom = new Color32(0xFF, 0x4F, 0x6D, 255);
        float ca = Mathf.Cos(-0.5f), sa = Mathf.Sin(-0.5f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float X = (x + 0.5f) / n, Y = 1f - (y + 0.5f) / n;                  // from its top left, in the badge's own size
                float qx = Mathf.Abs(X - 0.5f) - (0.5f - rr), qy = Mathf.Abs(Y - 0.5f) - (0.5f - rr), ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
                byte a = (byte)(Mathf.Clamp01(0.5f - sd * n) * 255f);
                shape[y * n + x] = new Color32(255, 255, 255, a);
                float dx = X - 0.3f, dy = Y - 0.2f, lx = (dx * ca + dy * sa) / 0.36f, ly = (-dx * sa + dy * ca) / 0.16f;
                float gleam = Mathf.Clamp01((1f - Mathf.Sqrt(lx * lx + ly * ly)) * n * 0.16f + 0.5f);
                Color c = Color.Lerp(Color.Lerp(top, bottom, Y), Color.white, 0.22f * gleam);
                face[y * n + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), a);
            }
        stBadgeShape = StudioPicture(n, shape); stBadge = StudioPicture(n, face);
    }

    static Sprite StudioPicture(int n, Color32[] px)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        t.SetPixels32(px); t.Apply(false, true);
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100);
    }

    /// <summary>A place given in the picture's own pixels (from its top left) as a position from the picture's middle.</summary>
    static Vector2 PicAt(float px, float py) { return new Vector2(px - PicW * 0.5f, PicH * 0.5f - py); }

    static void OpeningLog(string what) { Debug.Log("[Opening] " + what + " | real " + Time.realtimeSinceStartup.ToString("0.00") + "s, frame " + Time.frameCount); }

    /// <summary>Keeps a picture's own space (768 x 1376) as tall as the screen, times `zoom`. On a phone taller than the
    /// picture its sides are cut off instead of leaving bands above and below it, but never more than 12% a side (so
    /// that the bar and the title stay whole); on a wider screen (a tablet) it is shown whole.</summary>
    void FitPicture(RectTransform pic, System.Func<float> zoom = null)
    {
        var root = (RectTransform)transform;
        Tw.Run(600f, k => { if (pic == null) return; Vector2 size = root.rect.size; pic.localScale = Vector3.one * Mathf.Min(size.y / PicH, size.x / (PicW * 0.76f)) * (zoom != null ? zoom() : 1f); }, null, 0, null, pic);
    }

    public void PlayStudio(System.Action done)
    {
        StudioSprites();
        Texture2D tLoad = Resources.Load<Texture2D>("Studio/loading"), tLoadBg = Resources.Load<Texture2D>("Studio/loading_bg");
        studioDone = done; StudioStage = 1; studioAt = OpenNow;
        Sfx.HoldMusic = true;                           // the music comes with the game
        studio = UIKit.Fill("studio", transform);
        studio.gameObject.AddComponent<CanvasGroup>();
        // a sheet under everything that takes the tap wherever it lands
        var sheet = UIKit.Img(UIKit.Fill("sheet", studio), null, Color.black, true);
        var tapAll = sheet.gameObject.AddComponent<Button>(); tapAll.transition = Selectable.Transition.None;
        tapAll.onClick.AddListener(SkipStudio);
        bool pictures = tLoad != null && tLoadBg != null;
        OpeningLog("start: pictures " + pictures + ", sound on " + Sfx.Enabled);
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
        StudioSplash(startLoading);
    }
    float fullAt;

    /// <summary>An overshooting ease for the letters' pop (a little more than Tw.OutBack).</summary>
    static float StudioPop(float k) { const float c = 1.9f; k -= 1f; return 1f + (c + 1f) * k * k * k + c * k * k; }

    /// <summary>The studio's splash over the loading page; `fading` is called as it starts to fade away.</summary>
    void StudioSplash(System.Action fading)
    {
        var root = (RectTransform)transform;
        var splash = UIKit.Fill("splash", studio);
        var cg = splash.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
        var cream = UIKit.Fill("cream", splash).gameObject.AddComponent<RawImage>(); cream.texture = stCream; cream.raycastTarget = false;
        // a soft glow behind the badge, which blooms when it lands
        var glow = UIKit.Img(UIKit.Rect("glow", splash, MC, MC, Vector2.zero, Vector2.zero), stGlow, Color.clear);
        // pastel dots drifting up (seeded, so that they fall the same way every time)
        var rnd = new System.Random(11);
        System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        const int nd = 18;
        var dots = new Image[nd]; float[] dx = new float[nd], dy = new float[nd], dr = new float[nd], dsp = new float[nd], dph = new float[nd]; int[] dcol = new int[nd];
        for (int i = 0; i < nd; i++)
        {
            dx[i] = R(0f, 1f); dy[i] = R(0f, 1f); dr[i] = R(3f, 9f); dsp[i] = R(0.02f, 0.06f); dph[i] = R(0f, 6.28f); dcol[i] = Mathf.Min(StudioCols.Length - 1, (int)R(0f, StudioCols.Length));
            dots[i] = UIKit.Img(UIKit.Rect("dot", splash, MC, MC, Vector2.zero, Vector2.zero), UIKit.Dot, Color.clear);
        }
        // the badge's shadow on the "floor", and the badge (squashed from its bottom edge): its darker lip, its face, the
        // light that passes over it, the "N", and a twinkle on its corner
        var shadow = UIKit.Img(UIKit.Rect("shadow", splash, MC, MC, Vector2.zero, Vector2.zero), UIKit.Dot, Color.clear);
        var badge = UIKit.Rect("badge", splash, MC, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
        var lip = UIKit.Img(UIKit.Fill("lip", badge), stBadgeShape, new Color32(0xD9, 0x3E, 0x5C, 255)).rectTransform;
        UIKit.Img(UIKit.Fill("face", badge), stBadge, Color.white);
        var lightWin = UIKit.Img(UIKit.Fill("light", badge), stBadgeShape, Color.white);
        lightWin.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var band = UIKit.Img(UIKit.Rect("band", lightWin.transform, MC, MC, Vector2.zero, Vector2.zero), null, new Color(1f, 1f, 1f, 0.45f));
        band.rectTransform.localRotation = Quaternion.Euler(0, 0, -24f);
        var letterN = UIKit.Label("N", badge, "N", 10, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
        var nShadow = letterN.gameObject.AddComponent<Shadow>(); nShadow.effectColor = new Color32(150, 30, 60, 89);
        var twinkle = UIKit.Img(UIKit.Rect("twinkle", badge, MC, MC, Vector2.zero, Vector2.zero), stStar, new Color32(0xFF, 0xD3, 0x4D, 255)).rectTransform;
        badge.gameObject.SetActive(false);
        // the little stars that burst out as it lands
        const int nb = 12;
        var burst = new Image[nb]; float[] ba = new float[nb], bsp = new float[nb], br = new float[nb], bspin = new float[nb];
        for (int i = 0; i < nb; i++)
        {
            ba[i] = i / (float)nb * Mathf.PI * 2f + R(-0.2f, 0.2f); bsp[i] = R(1.6f, 2.6f); br[i] = R(0.05f, 0.09f); bspin[i] = R(-6f, 6f);
            burst[i] = UIKit.Img(UIKit.Rect("star", splash, MC, MC, Vector2.zero, Vector2.zero), stStar, Color.clear);
            burst[i].enabled = false;
        }
        // "NexVory" and "GAMES", a letter at a time
        var word = new Text[StudioWord.Length]; var games = new Text[StudioGames.Length];
        for (int i = 0; i < word.Length; i++) { word[i] = UIKit.Label("w", splash, StudioWord[i].ToString(), 10, Color.clear, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero); word[i].enabled = false; }
        for (int i = 0; i < games.Length; i++) { games[i] = UIKit.Label("g", splash, StudioGames[i].ToString(), 10, Color.clear, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero); games[i].enabled = false; }
        float[] lw = new float[word.Length], gw = new float[games.Length];

        float t = 0f; bool landed = false, chord = false, faded = false; int letters = 0, sized = 0;
        Tw.Run(600f, k =>
        {
            if (splash == null) return;
            t += Mathf.Min(1f / 30f, Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime);
            Vector2 sz = root.rect.size; float w = sz.x, h = sz.y;
            // sizes: the badge is about a third of the screen's width (less on a tablet); S turns the web page's pixels into ours
            float B = Mathf.Min(Mathf.Min(w, h) * 0.32f, Mathf.Max(w, h) * 0.17f), S = B / 125f, F = B * 0.44f;
            float cy = h * 0.5f - h * 0.42f;                                            // the badge's middle: 42% down the screen
            if (Mathf.RoundToInt(B) != sized)
            {
                sized = Mathf.RoundToInt(B);
                letterN.fontSize = Mathf.RoundToInt(B * 0.66f); nShadow.effectDistance = new Vector2(0f, -B * 0.03f);
                for (int i = 0; i < word.Length; i++) { word[i].fontSize = Mathf.RoundToInt(F); lw[i] = word[i].preferredWidth; }
                for (int i = 0; i < games.Length; i++) { games[i].fontSize = Mathf.RoundToInt(F * 0.4f); gw[i] = games[i].preferredWidth; }
            }

            // backdrop: the glow and the dots
            float bloom = Mathf.Clamp01((t - LandT) / 0.6f), gd = 2f * B * (1.6f + bloom * 0.6f);
            glow.rectTransform.anchoredPosition = new Vector2(0f, cy); glow.rectTransform.sizeDelta = new Vector2(gd, gd);
            glow.color = new Color(1f, 0.745f, 0.55f, 0.35f + 0.25f * bloom);
            for (int i = 0; i < nd; i++)
            {
                float y = Mathf.Repeat(dy[i] - t * dsp[i], 1f);
                dots[i].rectTransform.anchoredPosition = new Vector2((dx[i] - 0.5f) * w + Mathf.Sin(t * 1.3f + dph[i]) * 10f * S, h * 0.5f - y * h);
                dots[i].rectTransform.sizeDelta = Vector2.one * dr[i] * 2f * S;
                Color c = StudioCols[dcol[i]]; c.a = 0.22f * Mathf.Clamp01(t / 0.5f); dots[i].color = c;
            }

            // the badge: falls in, lands with a jelly squash, then breathes
            float fall = Mathf.Clamp01((t - DropT) / (LandT - DropT)), u = t - LandT;
            if (!landed && u >= 0f) { landed = true; Sfx.StudioLand(); }
            float fromTop = u < 0f ? -B + (h * 0.42f + B) * fall * fall : h * 0.42f;   // its middle, from the top of the screen
            float wob = u < 0f ? 0f : Mathf.Exp(-5.5f * u) * Mathf.Cos(15f * u), breathe = u > 1f ? 0.012f * Mathf.Sin(u * 3f) : 0f;
            float sx = (u < 0f ? 0.9f : 1f + 0.2f * wob) + breathe, sy = (u < 0f ? 1.12f : 1f - 0.24f * wob) + breathe;
            float near = u < 0f ? fall * fall : 1f;                                    // its shadow grows as it comes down
            shadow.rectTransform.anchoredPosition = new Vector2(0f, cy - B * 0.62f);
            shadow.rectTransform.sizeDelta = new Vector2(2f * B * 0.42f * sx * (0.5f + 0.5f * near), 2f * B * 0.07f);
            shadow.color = new Color(150f / 255f, 80f / 255f, 40f / 255f, 0.16f * near);
            if (badge.gameObject.activeSelf != t > DropT) badge.gameObject.SetActive(t > DropT);
            badge.anchoredPosition = new Vector2(0f, h * 0.5f - fromTop - B * 0.5f); badge.sizeDelta = new Vector2(B, B); badge.localScale = new Vector3(sx, sy, 1f);
            lip.offsetMin = lip.offsetMax = new Vector2(0f, -B * 0.07f);
            float sk = (t - ShineT) / 0.6f;                                             // one light passing over it
            band.enabled = sk > 0f && sk < 1f;
            band.rectTransform.sizeDelta = new Vector2(B * 0.2f, B * 2f);
            band.rectTransform.anchoredPosition = new Vector2(-1.3f * B + sk * 2.2f * B, 0f);
            letterN.rectTransform.anchoredPosition = new Vector2(0f, -B * 0.03f);
            twinkle.anchoredPosition = new Vector2(B * 0.36f, B * 0.35f);
            twinkle.sizeDelta = Vector2.one * 2f * B * 0.1f * (1f + 0.25f * Mathf.Sin(t * 7f));
            twinkle.localRotation = Quaternion.Euler(0f, 0f, -t * 1.5f * Mathf.Rad2Deg);
            // the stars burst out as it lands
            for (int i = 0; i < nb; i++)
            {
                bool on = u > 0f && u < 1.1f;
                burst[i].enabled = on; if (!on) continue;
                float q = Tw.OutCubic(Mathf.Clamp01(u / 1.1f)), dist = B * (0.55f + bsp[i] * 0.55f * q);
                var rt = burst[i].rectTransform;
                rt.anchoredPosition = new Vector2(Mathf.Cos(ba[i]) * dist, cy - Mathf.Sin(ba[i]) * dist * 0.85f);
                rt.sizeDelta = Vector2.one * 2f * B * br[i] * (1f - q * 0.4f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -bspin[i] * u * Mathf.Rad2Deg);
                Color c = StudioCols[i % StudioCols.Length]; c.a = 1f - Mathf.Clamp01((u - 0.45f) / 0.65f); burst[i].color = c;
            }

            // "NexVory": each letter pops up with a note ("Nex" in ink, "Vory" in coral)
            float total = 0f; for (int i = 0; i < word.Length; i++) total += lw[i];
            float wy = cy - B * 0.62f - F * 1.25f, x = -total * 0.5f;                  // the word's baseline
            for (int i = 0; i < word.Length; i++)
            {
                float q = Mathf.Clamp01((t - (WordT + i * LetterStep)) / 0.32f);
                if (q > 0f && letters <= i) { letters = i + 1; Sfx.StudioNote(i); }
                word[i].enabled = q > 0f;
                if (q > 0f)
                {
                    var rt = word[i].rectTransform;
                    rt.anchoredPosition = new Vector2(x + lw[i] * 0.5f, wy + F * 0.3f - (1f - q) * F * 0.3f);
                    rt.localScale = Vector3.one * StudioPop(q);
                    Color c = i < 3 ? StudioInk : StudioCoral; c.a = Mathf.Clamp01(q * 2f); word[i].color = c;
                }
                x += lw[i];
            }
            // "GAMES" opens out under it with a little chord
            float gk = Mathf.Clamp01((t - GamesT) / 0.5f);
            if (gk > 0f && !chord) { chord = true; Sfx.StudioChord(); }
            float gs = F * 0.4f, track = gs * (0.15f + 0.5f * Tw.OutCubic(gk)), gt = track * (games.Length - 1);
            for (int i = 0; i < games.Length; i++) gt += gw[i];
            float gx2 = -gt * 0.5f;
            for (int i = 0; i < games.Length; i++)
            {
                games[i].enabled = gk > 0f;
                games[i].rectTransform.anchoredPosition = new Vector2(gx2 + gw[i] * 0.5f, wy - gs * 1.55f + gs * 0.3f);
                Color c = StudioGrey; c.a = gk; games[i].color = c;
                gx2 += gw[i] + track;
            }

            // then it fades away to the loading page under it
            if (t >= SplashSeconds)
            {
                if (!faded) { faded = true; fading(); }
                cg.alpha = 1f - Mathf.Clamp01((t - SplashSeconds) / SplashFade);
                if (t >= SplashSeconds + SplashFade) Destroy(splash.gameObject);
            }
        }, null, 0, null, splash);
    }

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
