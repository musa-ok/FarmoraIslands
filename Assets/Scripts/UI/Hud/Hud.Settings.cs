using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- settings: music, sound effects, language, reset (with a confirmation window)
    public void OpenSettings() { BuildSettings(); }

    /// <summary>Switches to a language (stepping past the last one starts again at the first) and redraws the HUD in it.</summary>
    public void SetLanguage(int lang)
    {
        Loc.Lang = ((lang % Loc.Count) + Loc.Count) % Loc.Count; Save.D.lang = Loc.Lang; Save.Dirty();
        Build();
    }

    /// <summary>The list of languages: tap one to switch to it (opened from the Language row of Settings).</summary>
    public void OpenLanguages()
    {
        var win = Open("language", Loc.T("lang_pick"), 190 + Loc.Count * 132);
        for (int i = 0; i < Loc.Count; i++)
        {
            int lang = i; bool now = i == Loc.Lang;
            RectTransform f;
            UIKit.Button("lang" + i, win, TC, TC, new Vector2(0, -150 - i * 132), new Vector2(700, 112), now ? UIKit.Green : UIKit.Blue, now ? UIKit.GreenDark : UIKit.BlueDark, 30, () => { SetLanguage(lang); BuildSettings(); }, out f);
            UIKit.Label("t", f, Loc.Names[i], 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(560, 64));
            if (now) UIKit.Icon("ok", f, UIKit.Check, new Vector2(-280, 0), 60);
        }
    }

    void BuildSettings()
    {
        bool test = Game.TestTools;
        var cfg = Services.C;
        var win = Open("settings", Loc.T("settings"), 150 + 6 * 166 + 70 + 110 + (test ? 140 : 0));
        Toggle(win, -214, -110, UIKit.Play, UIKit.Pink, Loc.T("music"), Save.D.music, () => { Save.D.music = !Save.D.music; Sfx.SetMusic(Save.D.music); });
        Toggle(win, 214, -110, UIKit.Bolt, UIKit.Orange, Loc.T("sound"), Save.D.sound, () => { Save.D.sound = !Save.D.sound; Sfx.SetEnabled(Save.D.sound); });
        Toggle(win, -214, -276, UIKit.Dot, UIKit.Teal, Loc.T("haptics"), Save.D.haptics, () => { Save.D.haptics = !Save.D.haptics; Haptics.Medium(); });
        Toggle(win, 214, -276, UIKit.Clock, UIKit.Blue, Loc.T("notify"), Save.D.notify, () => { Save.D.notify = !Save.D.notify; if (Save.D.notify) Notify.Ask(); else Notify.Cancel(); });
        Row(win, -442, Icons.Get("worker0"), Loc.T("language"), null, null, Loc.T("lang_name"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
        {
            OpenLanguages();
        });
        Row(win, -608, Icons.Get("gift"), Loc.T("restore"), null, null, Loc.T("restore_btn"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
            Store.Restore(n => { if (n > 0) { Sfx.Unlock(); Toast(Loc.T("restore_done")); } else { Sfx.Tap(); Toast(Loc.T(n == 0 ? "restore_none" : "store_soon")); } }));
        var rt0 = win.GetChild(win.childCount - 1).Find("t"); if (rt0 != null) rt0.GetComponent<Text>().fontSize = 38;
        // rebirth: start the farm over for a lasting bonus (from a certain level on)
        {
            string title = Loc.T("prestige") + (Prestige.Count > 0 ? "  ★" + Prestige.Count : "");
            string sub = Prestige.Maxed ? Loc.T("max") + "  +%" + Mathf.RoundToInt(Prestige.Bonus * 100f) : Prestige.CanDo ? string.Format(Loc.T("prestige_info"), Mathf.RoundToInt(Balance.PrestigeBonus * 100f)) : string.Format(Loc.T("needs_level"), Balance.PrestigeLevel);
            bool can = Prestige.CanDo;
            Row(win, -774, Icons.Get("gift"), title, sub, null, Prestige.Maxed ? null : Loc.T("prestige_go"), null, can ? UIKit.Orange : UIKit.Grey, can ? UIKit.OrangeDark : UIKit.GreyDark, true, () => { if (Prestige.CanDo) ConfirmPrestige(); else { Sfx.Error(); Toast(string.Format(Loc.T("needs_level"), Balance.PrestigeLevel)); } });
            RowIcon(win.GetChild(win.childCount - 1), UIKit.Star, UIKit.Orange, 76);
        }
        Row(win, -940, Icons.Get("block"), Loc.T("reset"), Loc.T("reset_info"), null, Loc.T("reset_btn"), null, UIKit.Pink, UIKit.PinkDark, true, ConfirmReset);
        RowIcon(win.GetChild(win.childCount - 1), UIKit.Cross, UIKit.Pink, 70);
        float fy = -150 - 6 * 166 + 20;
        {
            // rating, privacy, terms and support open outside the game; the last three show only if they are filled in services.json
            string[] keys = { "rate", "privacy", "terms", "support" };
            string[] urls = { Rating.StoreUrl, cfg.privacyUrl, cfg.termsUrl, string.IsNullOrEmpty(cfg.supportEmail) ? "" : "mailto:" + cfg.supportEmail };
            int shown = 0; foreach (string u in urls) if (!string.IsNullOrEmpty(u)) shown++;
            float step = shown > 3 ? 214 : 270, wide = shown > 3 ? 200 : 250;
            int k = 0;
            for (int i = 0; i < urls.Length; i++)
            {
                if (string.IsNullOrEmpty(urls[i])) continue;
                string url = urls[i]; bool rate = i == 0;
                RectTransform lf;
                UIKit.Button("link" + i, win, TC, MC, new Vector2((k - (shown - 1) * 0.5f) * step, fy - 34), new Vector2(wide, 84), rate ? UIKit.Orange : UIKit.Grey, rate ? UIKit.OrangeDark : UIKit.GreyDark, 22,
                    () => { if (rate) Rating.Open(); else Application.OpenURL(url); }, out lf);
                UIKit.Label("t", lf, Loc.T(keys[i]), shown > 3 ? 30 : 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(wide - 10, 50));
                k++;
            }
            fy -= 110;
        }
        Top(UIKit.Label("ver", win, "Farmland  v" + Application.version + (test ? "  •  TEST  •  " + SystemInfo.graphicsDeviceType + "  •  ikon " + (Icons.LooksBlank() ? "BOŞ" : "ok") + " " + Game.iconRedraws : ""), 28, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(600, 40)).rectTransform, 0, fy);
        if (!test) return;
        RectTransform tf;
        UIKit.Button("test", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(620, 110), UIKit.Orange, UIKit.OrangeDark, 28, () =>
        {
            Game.I.AddCoins(1000000); Game.I.AddGems(100, false);
            Save.D.piggy = Mathf.Min(Store.PiggyMax, Save.D.piggy + 100); PiggyChanged();
            Sfx.Unlock();
            Toast("+1.000.000  +100");
        }, out tf);
        UIKit.Icon("c", tf, Icons.Get("coin"), new Vector2(-190, 0), 52); UIKit.Label("c1", tf, "+1M", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(-82, 2), new Vector2(150, 60));
        UIKit.Icon("g", tf, Icons.Get("gem"), new Vector2(60, 0), 52); UIKit.Label("g1", tf, "+100", 38, Color.white, TextAnchor.MiddleLeft, new Vector2(158, 2), new Vector2(130, 60));
    }

    /// <summary>Half a settings row: an icon, a name and an on / off button. Two of them stand side by side.</summary>
    void Toggle(Transform win, float x, float y, Sprite icon, Color tint, string title, bool on, Action toggle)
    {
        var row = UIKit.Panel("toggle", win, TC, TC, new Vector2(x, y), new Vector2(400, 150), new Color32(0xFF, 0xE9, 0xC4, 255), 30);
        UIKit.Icon("i", row.transform, icon, new Vector2(-150, 0), 68, tint);
        UIKit.Label("t", row.transform, title, title.Length > 9 ? 32 : 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-18, 2), new Vector2(190, 60));
        RectTransform f;
        UIKit.Button("b", row.transform, MC, MC, new Vector2(128, 0), new Vector2(124, 92), on ? UIKit.Green : UIKit.Grey, on ? UIKit.GreenDark : UIKit.GreyDark, 26, () => { toggle(); Save.Dirty(); Reopen(BuildSettings); }, out f);
        UIKit.Label("t", f, on ? Loc.T("on") : Loc.T("off"), 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(120, 50));
    }

    /// <summary>"Are you enjoying the farm?" with a button to the store page (Android; iOS shows the system's own sheet instead).</summary>
    public void OpenRate()
    {
        Rating.Pending = false;
        var win = Open("rate", Loc.T("rate_title"), 620);
        for (int i = 0; i < 5; i++) UIKit.Icon("s" + i, win, UIKit.Star, new Vector2((i - 2) * 118, 110), 104, UIKit.Orange);
        UIKit.Label("q", win, Loc.T("rate_q"), 42, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -30), new Vector2(800, 120));
        RectTransform f;
        UIKit.Button("no", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Grey, UIKit.GreyDark, 30, Close, out f);
        UIKit.Label("t", f, Loc.T("later"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
        UIKit.Button("yes", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Green, UIKit.GreenDark, 30, () => { Rating.Open(); Close(); }, out f);
        UIKit.Label("t", f, Loc.T("rate"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
    }

    static void RowIcon(Transform row, Sprite sprite, Color tint, float size)
    {
        var img = row.Find("i").GetComponent<Image>();
        img.sprite = sprite; img.color = tint;
        img.rectTransform.sizeDelta = new Vector2(size, size);
    }

    /// <summary>Resetting wipes everything, so it is asked a second time in a window of its own.</summary>
    public void AskReset() { ConfirmReset(); }

    void ConfirmReset()
    {
        var win = Open("confirm", Loc.T("reset"), 560);
        Top(UIKit.Label("q", win, Loc.T("reset_q"), 44, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(800, 180)).rectTransform, 0, -230);
        RectTransform f;
        UIKit.Button("no", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-212, 56), new Vector2(400, 124), UIKit.Green, UIKit.GreenDark, 30, BuildSettings, out f);
        UIKit.Label("t", f, Loc.T("cancel"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
        UIKit.Button("yes", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(212, 56), new Vector2(400, 124), UIKit.Pink, UIKit.PinkDark, 30, () => Game.I.ResetProgress(), out f);
        UIKit.Label("t", f, Loc.T("delete"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(390, 60));
    }
}
