using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Chests: the tab that lists them (with what each kind can hold) and the window that shows what came out.</summary>
public partial class Hud
{
    Text chestFreeT;

    void BuildChests(RectTransform win)
    {
        for (int i = 0; i < 3; i++)
        {
            ChestKind k = (ChestKind)i;
            int owned = Chests.Owned(k);
            // each kind in its own colour: wood brown, silver blue-grey, gold yellow (grey while none is owned)
            Color kc = i == 0 ? new Color32(0xC8, 0x86, 0x48, 255) : i == 1 ? new Color32(0x8A, 0xA8, 0xD8, 255) : new Color32(0xFF, 0xC4, 0x2E, 255);
            if (owned > 0) UIKit.Panel("rim", win, TC, TC, new Vector2(0, -210 - i * 214), new Vector2(828, 206), kc, 36);
            var card = UIKit.Panel("chest", win, TC, TC, new Vector2(0, -214 - i * 214), new Vector2(820, 198), owned > 0 ? Color.Lerp(Color.white, kc, 0.22f) : CardOff, 32).transform;
            UIKit.Icon("i", card, Icons.Get("chest" + i), new Vector2(-316, 0), 176);
            UIKit.Label("n", card, ChestName(k), 42, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 56), new Vector2(380, 54));
            var cnt = UIKit.Panel("cnt", card, MC, MC, new Vector2(-316, -76), new Vector2(84, 42), UIKit.Ink, 21);
            UIKit.Label("t", cnt.transform, "× " + owned, 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(84, 42));
            // what it can hold, shown before opening
            UIKit.Icon("c", card, Icons.Get("coin"), new Vector2(-180, 4), 40);
            UIKit.Label("cp", card, Loc.Num(Chests.CoinsMin(k)) + " – " + Loc.Num(Chests.CoinsMax(k)), 28, Soil, TextAnchor.MiddleLeft, new Vector2(-40, 5), new Vector2(230, 40));
            UIKit.Icon("g", card, Icons.Get("gem"), new Vector2(64, 4), 38);
            UIKit.Label("gp", card, Chests.GemsMin(k) + " – " + Chests.GemsMax(k), 28, Soil, TextAnchor.MiddleLeft, new Vector2(140, 5), new Vector2(100, 40));
            UIKit.Label("bp", card, Loc.T("chest_boost") + " %" + Chests.BoostChance(k) + (Chests.BoostMax(k) > 1 ? ", " + Loc.T("chest_upto") + " " + Chests.BoostMax(k) : "") + "   •   " + Loc.T("ticket_word") + " %" + Chests.TicketChance(k), 26, Soil, TextAnchor.MiddleLeft, new Vector2(-10, -42), new Vector2(380, 40));
            if (owned <= 0) continue;
            RectTransform f;
            UIKit.Button("open", card, MC, MC, new Vector2(292, 0), new Vector2(200, 110), UIKit.Green, UIKit.GreenDark, 28, () => OpenChest(k), out f);
            UIKit.Label("t", f, Loc.T("break_it"), 50, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(190, 60));
        }
        // a wooden chest for an ad, every few hours
        var free = UIKit.Panel("free", win, TC, TC, new Vector2(0, -214 - 3 * 214), new Vector2(820, 150), new Color32(0xFF, 0xD9, 0x5A, 255), 32).transform;
        UIKit.Icon("i", free, Icons.Get("chest0"), new Vector2(-326, 0), 120);
        UIKit.Label("n", free, Loc.T("chest_free"), 38, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(-10, 0), new Vector2(480, 50));
        if (Chests.FreeReady)
        {
            RectTransform f;
            UIKit.Button("watch", free, MC, MC, new Vector2(292, 0), new Vector2(200, 100), UIKit.Blue, UIKit.BlueDark, 26, () =>
                Ads.ShowRewarded("chest", () => { Chests.ClaimFree(); Cheer(); if (popupKind == "daily") Reopen(BuildRewards); }), out f);
            UIKit.Icon("ad", f, UIKit.Play, new Vector2(-62, 0), 40);
            UIKit.Label("t", f, Loc.T("watch"), 40, Color.white, TextAnchor.MiddleCenter, new Vector2(22, 2), new Vector2(150, 60));
        }
        else chestFreeT = UIKit.Label("t", free, Duration(Chests.SecondsToFree), 40, Soil, TextAnchor.MiddleCenter, new Vector2(292, 0), new Vector2(220, 60));
    }

    void TickChests()
    {
        if (popupKind != "daily" || rewardTab != 1 || chestFreeT == null) return;
        if (Chests.FreeReady) Reopen(BuildRewards);
        else chestFreeT.text = Duration(Chests.SecondsToFree);
    }

    // the open chest's picture is taller than the shut one's: drawn this much bigger and this far off, its box stays where it was
    const float ChestSize = 260f, ChestOpenScale = 1.43f, ChestY = -270f, LootTop = -480f, LootStep = 120f;
    static readonly Vector2 ChestOpenShift = new Vector2(12, 52);
    static readonly Color[] ChestGlow = { new Color(1f, 0.66f, 0.22f), new Color(0.45f, 0.74f, 1f), new Color(1f, 0.76f, 0.08f) };

    /// <summary>Opens one chest and shows what was inside: it drops in, rattles three times, bursts open in a flash,
    /// and what it held flies out into the list one by one. The loot is the player's before the show starts.</summary>
    public void OpenChest(ChestKind k)
    {
        Loot loot = Chests.Open(k);
        if (loot == null) { Sfx.Error(); return; }
        int kind = (int)k, lines = 1 + (loot.gems > 0 ? 1 : 0) + loot.boosts.Count + loot.tickets;
        var win = Open("chestopen", ChestName(k), 720 + lines * LootStep);
        // behind the chest: turning rays and a soft light, both hidden until it opens
        var rays = UIKit.Rect("rays", win, TC, MC, new Vector2(0, ChestY + 30), new Vector2(10, 10));
        for (int i = 0; i < 12; i++)
        {
            var ray = UIKit.Img(UIKit.Rect("r", rays, MC, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(i % 2 == 0 ? 74 : 40, i % 2 == 0 ? 330 : 270)), UIKit.Grad, new Color(ChestGlow[kind].r, ChestGlow[kind].g, ChestGlow[kind].b, 0.85f));
            ray.rectTransform.localRotation = Quaternion.Euler(0, 0, i * 30f);
        }
        rays.localScale = Vector3.zero;
        var chest = UIKit.Icon("i", win, Icons.Get("chest" + kind), Vector2.zero, ChestSize);
        var crt = chest.rectTransform;
        Top(crt, 0, ChestY + 190);
        // it drops in and lands with a bounce
        Tw.Run(0.38f, q => { if (crt != null) crt.anchoredPosition = new Vector2(0, ChestY + 190 * (1 - q)); }, () => { Sfx.Pop(0.7f); Haptics.Light(); Tw.Punch(crt, 0.14f, 0.22f); }, 0, Tw.OutBounce, win);
        Tw.Pop(crt, 1f, 0.25f);
        // three rattles, each harder than the last
        float[] amp = { 7f, 11f, 17f };
        for (int r = 0; r < 3; r++)
        {
            int step = r;
            Tw.Run(0.24f, q =>
            {
                if (crt == null) return;
                crt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(q * Mathf.PI * 4f) * amp[step] * (1f - q));
                float s = 1f + Mathf.Sin(q * Mathf.PI) * 0.05f * (step + 1);
                crt.localScale = new Vector3(s, 2f - s, 1f);
            }, () => { if (crt != null) { crt.localRotation = Quaternion.identity; crt.localScale = Vector3.one; } }, 0.52f + step * 0.3f, null, win);
            Tw.After(0.52f + step * 0.3f, () => { Sfx.Pop(0.9f + step * 0.18f); Haptics.Light(); }, win);
        }
        // it bursts open: a flash, the lid is up, the rays come out and stars fly
        const float burst = 1.48f;
        Tw.After(burst, () =>
        {
            if (crt == null) return;
            chest.sprite = Icons.Get("chestopen" + kind);
            crt.sizeDelta = Vector2.one * ChestSize * ChestOpenScale;
            crt.anchoredPosition = new Vector2(0, ChestY) + ChestOpenShift;
            Tw.Punch(crt, 0.2f, 0.4f);
            Sfx.Chest(); Haptics.Success();
            Fx.Confetti(Game.I.player.Chest + Vector3.up, 50);
            var flash = UIKit.Icon("flash", win, UIKit.Dot, Vector2.zero, 240, Color.white);
            var frt = flash.rectTransform; Top(frt, 0, ChestY + 30);
            Tw.Run(0.4f, q => { if (frt == null) return; frt.localScale = Vector3.one * (0.5f + 3.2f * q); flash.color = new Color(1, 1, 1, 0.95f * (1 - q) * (1 - q)); }, () => { if (frt != null) Destroy(frt.gameObject); }, 0, Tw.OutCubic, win);
            Tw.Pop(rays, 1f, 0.45f);
            Tw.Run(600f, q => { if (rays != null) rays.localRotation = Quaternion.Euler(0, 0, q * 600f * -22f); }, null, 0, null, rays);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7f + Random.Range(-0.2f, 0.2f), far = Random.Range(190f, 330f);
                var star = UIKit.Icon("star", win, UIKit.Star, Vector2.zero, Random.Range(34f, 62f), i % 2 == 0 ? new Color(1f, 0.85f, 0.25f) : Color.white);
                var srt = star.rectTransform; Top(srt, 0, ChestY + 30); Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Tw.Run(0.75f, q => { if (srt == null) return; srt.anchoredPosition = new Vector2(0, ChestY + 30) + dir * far * Tw.OutCubic(q); srt.localRotation = Quaternion.Euler(0, 0, q * 240f); srt.localScale = Vector3.one * (1f - q * q); }, () => { if (srt != null) Destroy(srt.gameObject); }, 0, null, win);
            }
        }, win);
        int n = 0; float first = burst + 0.3f;
        LootLine(win, n++, Icons.Get("coin"), "+" + loot.coins.ToString("N0", Loc.Culture) + " " + Loc.T("coins_word"), false, first);
        if (loot.gems > 0) LootLine(win, n++, Icons.Get("gem"), "+" + loot.gems + " " + Loc.T("gems_word"), false, first);
        foreach (var b in loot.boosts) LootLine(win, n++, BoostIcon(b), BoostName(b) + "  " + Minutes(Boosts.Seconds(b)), true, first);
        if (loot.tickets > 0) LootLine(win, n++, UIKit.Ticket, "+" + loot.tickets + " " + Loc.T("ticket_word"), false, first);
        RectTransform f;
        var ok = UIKit.Button("ok", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(420, 124), UIKit.Green, UIKit.GreenDark, 30, () => { rewardTab = 1; BuildRewards(); }, out f);
        UIKit.Label("t", f, Loc.T("ok"), 52, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(400, 60));
        Tw.Pop(ok.transform, 1f, 0.35f, first + n * 0.26f + 0.2f);
    }

    /// <summary>One thing that came out: its picture flies up out of the chest and down to its line, which pops in as it lands.</summary>
    void LootLine(RectTransform win, int index, Sprite icon, string text, bool boost, float first)
    {
        Vector2 at = new Vector2(0, LootTop - index * LootStep);
        var row = UIKit.Panel("loot", win, TC, TC, at, new Vector2(680, 106), CardOn, 30).transform;
        UIKit.Icon("i", row, icon, new Vector2(-270, 0), 86);
        if (boost) Badge2x(row, new Vector2(-232, 28));
        UIKit.Label("t", row, text, 44, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, 1), new Vector2(520, 60));
        row.localScale = Vector3.zero;
        float start = first + index * 0.26f;
        var fly = UIKit.Icon("fly", win, icon, Vector2.zero, 86).rectTransform;
        Vector2 from = new Vector2(0, ChestY + 40), to = at + new Vector2(-270, -53);
        Top(fly, from.x, from.y); fly.localScale = Vector3.zero;
        Tw.Run(0.36f, q =>
        {
            if (fly == null) return;
            fly.anchoredPosition = Vector2.Lerp(from, to, q) + Vector2.up * Mathf.Sin(q * Mathf.PI) * 150f;
            fly.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, q);
            fly.localRotation = Quaternion.Euler(0, 0, (1 - q) * 200f);
        }, () => { if (fly != null) Destroy(fly.gameObject); }, start, Tw.InOut, win);
        Tw.Run(0.3f, k => { if (row != null) row.localScale = Vector3.one * k; }, () => Sfx.Pop(1f + index * 0.12f), start + 0.3f, Tw.OutBack, row);
    }
}
