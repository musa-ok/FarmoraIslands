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
        // the world's own writing too: signposts, the name plates over the islands still to be bought
        if (Game.I != null && Game.I.world != null) Game.I.world.Relabel();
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
        var win = Open("settings", Loc.T("settings"), 150 + 7 * 166 + 70 + 110);
        Toggle(win, -214, -110, UIKit.Play, UIKit.Pink, Loc.T("music"), Save.D.music, () => { Save.D.music = !Save.D.music; Sfx.SetMusic(Save.D.music); });
        Toggle(win, 214, -110, UIKit.Bolt, UIKit.Orange, Loc.T("sound"), Save.D.sound, () => { Save.D.sound = !Save.D.sound; Sfx.SetEnabled(Save.D.sound); });
        Toggle(win, -214, -276, UIKit.Dot, UIKit.Teal, Loc.T("haptics"), Save.D.haptics, () => { Save.D.haptics = !Save.D.haptics; Haptics.Medium(); });
        Toggle(win, 214, -276, UIKit.Clock, UIKit.Blue, Loc.T("notify"), Save.D.notify, () => { Save.D.notify = !Save.D.notify; if (Save.D.notify) Notify.Ask(); else Notify.Cancel(); });
        HalfRow(win, -214, -442, UIKit.Star, UIKit.Orange, Loc.T("gfx"), Loc.T("gfx" + Gfx.Level), UIKit.Blue, UIKit.BlueDark, () => { Gfx.Set((Gfx.Level + 1) % 3); Reopen(BuildSettings); });
        HalfRow(win, 214, -442, Icons.Get("gift"), Color.white, Loc.T("promo_row"), Loc.T("promo_btn"), UIKit.Orange, UIKit.OrangeDark, OpenPromo);
        Row(win, -608, Icons.Get("worker0"), Loc.T("language"), null, null, Loc.T("lang_name"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
        {
            OpenLanguages();
        });
        Row(win, -774, Icons.Get("gift"), Loc.T("restore"), null, null, Loc.T("restore_btn"), null, UIKit.Blue, UIKit.BlueDark, true, () =>
            Store.Restore(n => { if (n > 0) { Sfx.Unlock(); Toast(Loc.T("restore_done")); } else { Sfx.Tap(); Toast(Loc.T(n == 0 ? "restore_none" : "store_soon")); } }));
        var rt0 = win.GetChild(win.childCount - 1).Find("t"); if (rt0 != null) rt0.GetComponent<Text>().fontSize = 38;
        // rebirth: start the farm over for a lasting bonus (from a certain level on)
        {
            string title = Loc.T("prestige") + (Prestige.Count > 0 ? "  ★" + Prestige.Count : "");
            string sub = Prestige.Maxed ? Loc.T("max") + "  +%" + Mathf.RoundToInt(Prestige.Bonus * 100f) : Prestige.CanDo ? string.Format(Loc.T("prestige_info"), Mathf.RoundToInt(Balance.PrestigeBonus * 100f)) : string.Format(Loc.T("needs_level"), Balance.PrestigeLevel);
            bool can = Prestige.CanDo;
            Row(win, -940, Icons.Get("gift"), title, sub, null, Prestige.Maxed ? null : Loc.T("prestige_go"), null, can ? UIKit.Orange : UIKit.Grey, can ? UIKit.OrangeDark : UIKit.GreyDark, true, () => { if (Prestige.CanDo) ConfirmPrestige(); else { Sfx.Error(); Toast(string.Format(Loc.T("needs_level"), Balance.PrestigeLevel)); } });
            RowIcon(win.GetChild(win.childCount - 1), UIKit.Star, UIKit.Orange, 76);
        }
        Row(win, -1106, Icons.Get("block"), Loc.T("reset"), Loc.T("reset_info"), null, Loc.T("reset_btn"), null, UIKit.Pink, UIKit.PinkDark, true, ConfirmReset);
        RowIcon(win.GetChild(win.childCount - 1), UIKit.Cross, UIKit.Pink, 70);
        float fy = -150 - 7 * 166 + 20;
        {
            // rating, privacy, terms and support open outside the game; the last three show only if they are filled in services.json.
            // The leaderboard (Game Center, iOS only) opens over the game.
            string[] keys = { "rate", "leaderboard", "privacy", "terms", "support" };
            string[] urls = { Rating.StoreUrl, Leaderboard.Available ? "gamecenter" : "", cfg.privacyUrl, cfg.termsUrl, string.IsNullOrEmpty(cfg.supportEmail) ? "" : "mailto:" + cfg.supportEmail };
            int shown = 0; foreach (string u in urls) if (!string.IsNullOrEmpty(u)) shown++;
            float step = shown > 4 ? 172 : shown > 3 ? 214 : 270, wide = shown > 4 ? 162 : shown > 3 ? 200 : 250;
            int k = 0;
            for (int i = 0; i < urls.Length; i++)
            {
                if (string.IsNullOrEmpty(urls[i])) continue;
                string url = urls[i]; bool rate = i == 0, board = i == 1;
                RectTransform lf;
                UIKit.Button("link" + i, win, TC, MC, new Vector2((k - (shown - 1) * 0.5f) * step, fy - 34), new Vector2(wide, 84), rate ? UIKit.Orange : board ? UIKit.Blue : UIKit.Grey, rate ? UIKit.OrangeDark : board ? UIKit.BlueDark : UIKit.GreyDark, 22,
                    () => { if (rate) OpenRate(); else if (board) Leaderboard.Show(); else Application.OpenURL(url); }, out lf);
                UIKit.Label("t", lf, Loc.T(keys[i]), shown > 4 ? 26 : shown > 3 ? 30 : 34, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(wide - 10, 50));
                k++;
            }
            fy -= 110;
        }
        Top(UIKit.Label("ver", win, Application.productName + "  v" + Application.version + (test ? "  •  TEST  •  " + SystemInfo.graphicsDeviceType + "  •  ikon " + (Icons.LooksBlank() ? "BOŞ" : "ok") + " " + Game.iconRedraws + "\naçılış sesi: " + Hud.VoiceReport : ""), 28, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(860, 80)).rectTransform, 0, fy - 14);
    }

    /// <summary>A box to type a promo code in (Promo), and a button that uses it.</summary>
    public void OpenPromo()
    {
        var win = Open("promo", Loc.T("promo"), 640);
        UIKit.Label("q", win, Loc.T("promo_q"), 40, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 160), new Vector2(820, 100));
        var box = UIKit.Panel("box", win, MC, MC, new Vector2(0, 30), new Vector2(720, 124), Color.white, 30, true);
        var text = UIKit.Label("t", box.transform, "", 56, UIKit.Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(680, 104));
        text.supportRichText = false;
        var hint = UIKit.Label("h", box.transform, Loc.T("promo_hint"), 46, new Color32(0xB0, 0xA0, 0x8C, 255), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(680, 104));
        var input = box.gameObject.AddComponent<InputField>();
        input.textComponent = text; input.placeholder = hint; input.targetGraphic = box;
        input.characterLimit = 24; input.lineType = InputField.LineType.SingleLine;
        input.onValidateInput = (s, i, c) => char.ToUpperInvariant(c);
        RectTransform f;
        UIKit.Button("use", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(520, 124), UIKit.Green, UIKit.GreenDark, 30, () =>
        {
            var r = Promo.Redeem(input.text);
            if (r != Promo.Result.Ok) { Sfx.Error(); Toast(Loc.T(r == Promo.Result.Used ? "promo_used" : "promo_bad")); return; }
            Sfx.Unlock(); Haptics.Success();
            Fx.Confetti(Game.I.player.Chest + Vector3.up, 40);
            Toast("+" + Loc.Num(Promo.LastGems) + " " + Loc.T("gems_word") + (Promo.LastCoins > 0 ? "  +" + Loc.Num(Promo.LastCoins) + " " + Loc.T("coins_word") : ""));
            Close();
        }, out f);
        UIKit.Label("t", f, Loc.T("promo_use"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(500, 64));
    }

    /// <summary>Half a settings row with a button of its own (as Toggle, with any word on the button).</summary>
    void HalfRow(Transform win, float x, float y, Sprite icon, Color tint, string title, string button, Color face, Color lip, Action onClick)
    {
        var row = UIKit.Panel("half", win, TC, TC, new Vector2(x, y), new Vector2(400, 150), new Color32(0xFF, 0xE9, 0xC4, 255), 30);
        UIKit.Icon("i", row.transform, icon, new Vector2(-150, 0), 68, tint);
        Fit(UIKit.Label("t", row.transform, title, title.Length > 9 ? 32 : 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-30, 2), new Vector2(170, 60)), 166f);
        RectTransform f;
        UIKit.Button("b", row.transform, MC, MC, new Vector2(118, 0), new Vector2(144, 92), face, lip, 26, onClick, out f);
        var t = UIKit.Label("t", f, button, 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(140, 50));
        Fit(t, 130f);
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

    /// <summary>"Are you enjoying the farm?" in a show window: the farmer under turning light, five golden stars that pop
    /// in one by one, a golden button to the store page, a green one that writes to us, "maybe later" and "never" (it comes up by
    /// itself on Android, where iOS shows the system's own sheet instead; on both it opens from the Rate button in Settings).</summary>
    public void OpenRate()
    {
        Rating.Pending = false;
        string mail = Services.C.supportEmail;
        bool canMail = !string.IsNullOrEmpty(mail);
        string[] q = Loc.T("rate_q").Split('\n');
        float w = 900, h = canMail ? 1400 : 1240, top = h * 0.5f, bot = -h * 0.5f;
        RectTransform scene;
        var win = OpenShow("rate", w, h, new Color32(0x8E, 0xDC, 0xFF, 255), new Color32(0xFF, 0x8C, 0xC4, 255), new Color32(0xFF, 0xD8, 0x4A, 255), out scene);
        Rays(scene, new Vector2(0, 250), 12, 700f, new Color(1, 1, 1, 0.26f), 8f);
        Cloud(scene, new Vector2(-300, 430), 200); Cloud(scene, new Vector2(320, 360), 160, 0.7f);
        Sparkles(scene, new Vector2(0, 160), new Vector2(820, 760), 12, new Color(1, 1, 1, 0.9f));
        var farmer = UIKit.Icon("farmer", win, Icons.Get("big_farmer"), new Vector2(0, top - 300), 380).rectTransform;
        float fy = top - 300;
        Loop(farmer, t => { farmer.anchoredPosition = new Vector2(0, fy + Mathf.Abs(Mathf.Sin(t * 3f)) * 14f); farmer.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f) * 3f); });
        Floater(scene, Icons.Get("big_gem"), new Vector2(-330, 120), 90, 12); Floater(scene, Icons.Get("big_coin"), new Vector2(340, 170), 84, -14);
        // five stars on a gentle arc, popping in one after the other, then twinkling
        for (int i = 0; i < 5; i++)
        {
            float d = 0.25f + i * 0.12f, x = (i - 2) * 150f, y = top - 590 + (2 - Mathf.Abs(i - 2)) * 26f;
            UIKit.Icon("sl" + i, win, UIKit.Star, new Vector2(x, y - 8), 150, new Color32(0xC2, 0x6A, 0x00, 255)).rectTransform.localScale = Vector3.zero;
            var lip = (RectTransform)win.Find("sl" + i);
            var st = UIKit.Icon("s" + i, win, UIKit.Star, new Vector2(x, y), 150, new Color32(0xFF, 0xD2, 0x2E, 255)).rectTransform;
            st.localScale = Vector3.zero;
            Loop(st, t =>
            {
                float k = Mathf.Clamp01((t - d) / 0.3f);
                float sc = k < 1f ? Mathf.Sin(k * Mathf.PI * 0.5f) * (1f + 0.3f * Mathf.Sin(k * Mathf.PI)) : 1f + 0.06f * Mathf.Sin((t - d) * 4f + x);
                st.localScale = Vector3.one * sc; lip.localScale = st.localScale;
            });
        }
        Fit(Chunky("q0", win, Upper(q[0]), 70, Color.white, new Color32(0x8A, 0x14, 0x6A, 255), new Vector2(0, top - 740), new Vector2(880, 90), new Color32(0xFF, 0xF0, 0x9A, 255)), 800f);
        if (q.Length > 1) Fit(Chunky("q1", win, q[1], 40, Color.white, new Color32(0x7A, 0x1E, 0x5A, 255), new Vector2(0, top - 830), new Vector2(860, 60)), 800f);
        float by = top - 990;        // (under the two lines of text, never over them)
        var rate = Pill("yes", win, new Vector2(0, by), new Vector2(660, 150), Loc.T("rate"), () => { Rating.Open(); Close(); }, true);
        var rrt = (RectTransform)rate.transform; Loop(rrt, t => rrt.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(t * 4.5f)));
        if (canMail)
        {
            // "send a comment": an e-mail to us, with the game's version in it
            Pill("comment", win, new Vector2(0, by - 168), new Vector2(600, 124), Loc.T("rate_comment"), () =>
            {
                string subject = System.Uri.EscapeDataString(Application.productName + " v" + Application.version + " - " + Loc.T("rate_comment"));
                Application.OpenURL("mailto:" + mail + "?subject=" + subject);
                Close();
            });
        }
        // "maybe later" (asked again at a later level) and "never" (the game stops asking by itself)
        RectTransform f;
        UIKit.Button("no", win, MC, MC, new Vector2(-170, bot + 76), new Vector2(310, 84), new Color32(0xB8, 0x4A, 0x8C, 255), new Color32(0x7A, 0x1E, 0x5A, 255), 42, Close, out f);
        Fit(UIKit.Label("t", f, Loc.T("rate_later"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(300, 60)), 280f);
        UIKit.Button("never", win, MC, MC, new Vector2(170, bot + 76), new Vector2(310, 84), new Color32(0x9A, 0x8A, 0xA8, 255), new Color32(0x5E, 0x50, 0x6A, 255), 42, () => { Save.D.rated = true; Save.Dirty(); Close(); }, out f);
        Fit(UIKit.Label("t", f, Loc.T("rate_never"), 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(300, 60)), 280f);
        FrontX(win);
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
