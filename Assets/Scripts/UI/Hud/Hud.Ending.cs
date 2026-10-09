using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>What the HUD shows for the keys and during the ending: the key banner, the black bars with the caption
/// and the skip button, and the card at the end.</summary>
public partial class Hud
{
    RectTransform cineRoot, cineTop, cineBottom, cineCard, cineSkip;
    Image cineVeil; Text cineCap; float cineBars, cineBarsWant, cineCapPop, cineSkipT;
    Action cineContinue;

    public bool CineCardUp => cineCard != null;

    void OnKeys(int have, int total)
    {
        bool all = have >= total;
        Banner(Loc.T(all ? "keys_all" : "key_found"), string.Format(Loc.T("key_count"), have, total), Gold, UIKit.OrangeDark, false, () => Sfx.Quest());
    }

    /// <summary>The ending begins: black bars slide in, and a little later a skip button appears.</summary>
    public void CineOpen(Action onSkip)
    {
        CineClose();
        cineRoot = UIKit.Fill("cine", transform);
        cineVeil = UIKit.Img(UIKit.Fill("veil", cineRoot), null, new Color(0.03f, 0.04f, 0.1f, 0f));
        cineTop = CineBar("top", 1f); cineBottom = CineBar("bottom", 0f);
        cineCap = UIKit.Label("cap", cineRoot, "", 58, Color.white, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 160));
        cineCap.rectTransform.anchorMin = cineCap.rectTransform.anchorMax = BC; cineCap.rectTransform.anchoredPosition = new Vector2(0, 330);
        var co = cineCap.gameObject.AddComponent<Outline>(); co.effectColor = new Color(0.05f, 0.08f, 0.2f, 0.9f); co.effectDistance = new Vector2(3, -3);
        RectTransform f;
        cineSkip = (RectTransform)UIKit.Button("skip", cineRoot, BR, BR, new Vector2(-40, 70), new Vector2(230, 96), new Color(1, 1, 1, 0.22f), new Color(0, 0, 0, 0.25f), 40, () => { if (onSkip != null) onSkip(); }, out f).transform;
        UIKit.Label("t", f, Loc.T("skip"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(-18, 1), new Vector2(170, 60));
        UIKit.Icon("a", f, UIKit.Play, new Vector2(78, 0), 34);
        cineSkip.gameObject.SetActive(false);
        cineBars = 0; cineBarsWant = 1; cineSkipT = 2.5f; cineCapPop = 0;
        CineFeedback(0f);           // banners (a level-up, a new find) wait out of sight until the ending is over
    }

    RectTransform CineBar(string name, float edge)
    {
        var rt = UIKit.Rect(name, cineRoot, new Vector2(0.5f, edge), new Vector2(0.5f, edge), Vector2.zero, Vector2.zero);
        rt.anchorMin = new Vector2(0, edge); rt.anchorMax = new Vector2(1, edge);
        UIKit.Img(rt, null, Color.black);
        return rt;
    }

    public void CineCaption(string text)
    {
        if (cineCap == null) return;
        cineCap.text = text ?? "";
        cineCapPop = 0;
    }

    /// <summary>How dark the picture is, 0..1.</summary>
    public void CineVeil(float a) { if (cineVeil != null) cineVeil.color = new Color(0.03f, 0.04f, 0.1f, Mathf.Clamp01(a)); }

    /// <summary>The card at the end: the title, a thank-you, the reward (if any) and the way back to the farm.</summary>
    public void CineCard(int gems, Action onContinue)
    {
        if (cineRoot == null || cineCard != null) return;
        cineContinue = onContinue;
        if (cineSkip != null) cineSkip.gameObject.SetActive(false);
        cineSkipT = 9999f;
        CineCaption("");
        var card = UIKit.Panel("card", cineRoot, MC, MC, new Vector2(0, 40), new Vector2(900, gems > 0 ? 640 : 520), UIKit.Cream, 60, true);
        UIKit.Shadow(card.transform, new Vector2(900, gems > 0 ? 640 : 520), 60);
        cineCard = (RectTransform)card.transform;
        float y = gems > 0 ? 210 : 150;
        UIKit.Icon("h1", cineCard, Icons.Get("key"), new Vector2(-330, y), 110);
        UIKit.Icon("h2", cineCard, Icons.Get("key"), new Vector2(330, y), 110).rectTransform.localScale = new Vector3(-1, 1, 1);
        var title = UIKit.Label("title", cineCard, Loc.T("end_title"), 92, Gold, TextAnchor.MiddleCenter, new Vector2(0, y), new Vector2(560, 120));
        var to = title.gameObject.AddComponent<Outline>(); to.effectColor = UIKit.OrangeDark; to.effectDistance = new Vector2(3, -3);
        UIKit.Label("sub", cineCard, Loc.T("end_sub"), 42, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, y - 130), new Vector2(800, 120));
        if (gems > 0)
        {
            var pill = UIKit.Panel("gems", cineCard, MC, MC, new Vector2(0, -50), new Vector2(340, 100), new Color32(0xEA, 0xF7, 0xEC, 255), 50);
            UIKit.Icon("g", pill.transform, Icons.Get("gem"), new Vector2(-90, 0), 84);
            UIKit.Label("n", pill.transform, "+" + gems, 62, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, 1), new Vector2(200, 80));
        }
        RectTransform f;
        UIKit.Button("back", cineCard, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 64), new Vector2(560, 130), UIKit.Green, UIKit.GreenDark, 32, CineContinue, out f);
        UIKit.Label("t", f, Loc.T("end_back"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(540, 64));
        Tw.Pop(cineCard, 1f, 0.45f);
        Sfx.LevelUp();
    }

    /// <summary>The button on the end card (the test bot presses it this way).</summary>
    public void CineContinue()
    {
        var done = cineContinue; cineContinue = null;
        if (done != null) done();
    }

    public void CineClose()
    {
        if (cineRoot != null) Destroy(cineRoot.gameObject);
        cineRoot = null; cineCard = null; cineVeil = null; cineCap = null; cineSkip = null; cineContinue = null;
        CineFeedback(1f);
    }

    void CineFeedback(float a)
    {
        if (feedbackLayer == null) return;
        var cg = feedbackLayer.GetComponent<CanvasGroup>();
        if (cg == null) cg = feedbackLayer.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = a; cg.blocksRaycasts = a > 0.5f;
    }

    void TickCine(float dt)
    {
        if (cineRoot == null) return;
        cineBars = Mathf.MoveTowards(cineBars, cineBarsWant, dt * 2.2f);
        float h = 150f * Tw.OutCubic(cineBars);
        cineTop.sizeDelta = new Vector2(0, h); cineTop.pivot = new Vector2(0.5f, 1f);
        cineBottom.sizeDelta = new Vector2(0, h); cineBottom.pivot = new Vector2(0.5f, 0f);
        cineCapPop = Mathf.MoveTowards(cineCapPop, 1f, dt * 3.5f);
        cineCap.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Tw.OutBack(cineCapPop));
        cineCap.color = new Color(1, 1, 1, Mathf.Clamp01(cineCapPop * 2f));
        if (cineSkipT < 9000f)
        {
            cineSkipT -= dt;
            if (cineSkipT <= 0 && !cineSkip.gameObject.activeSelf) { cineSkip.gameObject.SetActive(true); Tw.Pop(cineSkip, 1f, 0.3f); }
        }
    }
}
