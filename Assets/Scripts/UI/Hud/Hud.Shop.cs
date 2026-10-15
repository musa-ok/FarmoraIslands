using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public partial class Hud
{
    // ---- costumes
    public void OpenCostumes() { BuildCostumes(); }
    public void ShowWorkerTab() { workerTab = true; BuildCostumes(); }

    bool costumeBusy;       // a costume is being drawn: nothing in the window answers until it has been shown
    /// <summary>What the last draw gave (the costume's index), and whether it was one already owned (for the tests).</summary>
    public int LastDraw = -1; public bool LastDrawDup;

    /// <summary>
    /// The player's costumes (and, on the other tab, the workers' outfits). Costumes come in three rarities, shown by
    /// the colour of their frame and a label: rare, epic, legendary. They are not chosen but drawn by luck for
    /// emeralds; the chances are written under the button (Balance.CostumeOdds). The draw first settles the rarity,
    /// then gives a costume of it that is not owned yet; when every costume of that rarity is owned it gives one of
    /// them again and part of the price comes back. After Balance.CostumePity draws without a legendary one the next
    /// is certain to be legendary. The costume (or the emeralds) is the player's the moment the button is pressed;
    /// the hopping light and the reveal are the show.
    /// </summary>
    void BuildCostumes()
    {
        var g = Game.I;
        costumeBusy = false;
        // the player's costumes and the workers' outfits are two separate collections
        Look[] set = workerTab ? Character.WorkerOutfits : Character.Costumes;
        List<int> ownedList = workerTab ? Save.D.workerOutfits : Save.D.costumes;
        string icon = workerTab ? "outfit" : "costume";
        int price = workerTab ? Balance.OutfitCost : Balance.CostumeCost;
        int n = set.Length, rows = (n + 3) / 4;
        var win = Open("costumes", Loc.T("costumes"), (workerTab ? 430 : 486) + rows * 222);
        for (int t = 0; t < 2; t++)
        {
            bool tab = t == 1, on = tab == workerTab;
            RectTransform tf;
            UIKit.Button("tab" + t, win, TC, TC, new Vector2(-205 + t * 410, -96), new Vector2(390, 96), on ? UIKit.Orange : UIKit.Grey, on ? UIKit.OrangeDark : UIKit.GreyDark, 28, () => { workerTab = tab; Reopen(BuildCostumes); }, out tf);
            UIKit.Label("t", tf, Loc.T(tab ? "workers" : "me"), 42, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(380, 60));
        }
        int current = workerTab ? Save.D.workerCostume : Save.D.costume;
        // shown in the order of their rarity: the plain one, the rare, the epic, the legendary
        var order = new List<int>();
        for (int rar = 0; rar <= 3; rar++) for (int i = 0; i < n; i++) if (set[i].rarity == rar) order.Add(i);
        var tiles = new Image[n]; var faces = new Image[n]; var names = new Text[n]; var frames = new Image[n];
        for (int slot = 0; slot < n; slot++)
        {
            int i = order[slot], idx = i, rar = set[i].rarity;
            bool owned = ownedList.Contains(i), worn = current == i;
            Color edge = Character.RarityColor(rar);
            var frame = UIKit.Panel("c" + i, win, TC, TC, new Vector2(-306 + (slot % 4) * 204, -216 - (slot / 4) * 222), new Vector2(190, 208), rar > 0 ? edge : (Color)new Color32(0xE6, 0xCF, 0xA6, 255), 30, true);
            var tile = UIKit.Panel("face", frame.transform, MC, MC, Vector2.zero, new Vector2(rar > 0 ? 174 : 182, rar > 0 ? 192 : 200), worn ? new Color32(0xBF, 0xF0, 0xD2, 255) : new Color32(0xFF, 0xF1, 0xD6, 255), 24);
            if (rar > 0)
            {
                // a wash of its colour behind the picture, stronger the rarer it is
                var glow = UIKit.Panel("wash", frame.transform, MC, MC, new Vector2(0, 14), new Vector2(166, 150), new Color(edge.r, edge.g, edge.b, rar == 3 ? 0.34f : rar == 2 ? 0.24f : 0.15f), 20);
                glow.sprite = UIKit.Grad; glow.type = Image.Type.Simple;
            }
            var ic = UIKit.Icon("i", frame.transform, Icons.Get(icon + i), new Vector2(0, 14), 152);
            if (!owned) ic.color = new Color(0.12f, 0.1f, 0.15f, 0.45f);
            names[i] = UIKit.Label("n", frame.transform, owned ? Character.NameOf(set[i]) : "?", 27, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, -80), new Vector2(170, 34));
            if (rar > 0)
            {
                var tag = UIKit.Panel("rar", frame.transform, TC, MC, new Vector2(0, -6), new Vector2(40, 32), edge, 16);
                var tl = UIKit.Label("t", tag.transform, Loc.T("rarity" + rar), 19, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 1), new Vector2(180, 32));
                tag.rectTransform.sizeDelta = new Vector2(tl.preferredWidth + 26f, 32);
                if (rar == 3) for (int s = -1; s <= 1; s += 2) UIKit.Icon("st", frame.transform, UIKit.Star, new Vector2(s * 72, 78), 26, new Color(1f, 0.93f, 0.5f));
            }
            tiles[i] = tile; faces[i] = ic; frames[i] = frame;
            if (worn) UIKit.Icon("ok", frame.transform, UIKit.Check, new Vector2(62, 56), 44, UIKit.GreenDark);
            var btn = frame.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (costumeBusy) return;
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
        UIKit.Button("unlock", win, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, workerTab ? 44 : 96), new Vector2(620, 120), all ? UIKit.Grey : UIKit.Green, all ? UIKit.GreyDark : UIKit.GreenDark, 30, () =>
        {
            if (costumeBusy || ownedList.Count >= n) return;
            if (!g.SpendGems(price)) { Sfx.Error(); Toast(Loc.T("no_gems")); return; }
            // ---- what the draw gives (it is the player's from this moment; what follows is only the show)
            int pick, refund = 0; bool dup = false;
            if (workerTab)
            {
                var lockedW = new List<int>();
                for (int i = 0; i < n; i++) if (!ownedList.Contains(i)) lockedW.Add(i);
                pick = lockedW[UnityEngine.Random.Range(0, lockedW.Count)];
                ownedList.Add(pick);
            }
            else
            {
                int roll = UnityEngine.Random.Range(0, 100);
                int rar = roll < Balance.CostumeOdds[2] ? 3 : roll < Balance.CostumeOdds[2] + Balance.CostumeOdds[1] ? 2 : 1;
                Save.D.costumeDraws++;
                if (Save.D.costumeDraws >= Balance.CostumePity) rar = 3;
                if (rar == 3) Save.D.costumeDraws = 0;
                var fresh = new List<int>(); var same = new List<int>();
                for (int i = 0; i < n; i++) if (set[i].rarity == rar) { same.Add(i); if (!ownedList.Contains(i)) fresh.Add(i); }
                if (fresh.Count > 0) { pick = fresh[UnityEngine.Random.Range(0, fresh.Count)]; ownedList.Add(pick); }
                else { pick = same[UnityEngine.Random.Range(0, same.Count)]; dup = true; refund = Balance.CostumeDupGems[rar - 1]; g.AddGems(refund, false); }
            }
            Save.Dirty();
            LastDraw = pick; LastDrawDup = dup;
            costumeBusy = true;
            // ---- the show: a golden light hops over the costumes, slower and slower, and stops on the one that was drawn
            var hops = new List<int>();
            int count = 15;
            for (int h = 0; h < count - 1; h++)
            {
                int c = UnityEngine.Random.Range(0, n);
                if (hops.Count > 0 && c == hops[hops.Count - 1]) c = (c + 1) % n;
                hops.Add(c);
            }
            if (hops[hops.Count - 1] == pick) hops[hops.Count - 1] = (pick + 1) % n;
            hops.Add(pick);
            Color plain = new Color32(0xFF, 0xF1, 0xD6, 255), lit = new Color32(0xFF, 0xD2, 0x3F, 255);
            int pickRar = set[pick].rarity;
            float at = 0.05f; int before = -1;
            for (int h = 0; h < hops.Count; h++)
            {
                int c = hops[h], was = before, step = h; bool last = h == hops.Count - 1;
                Tw.After(at, () =>
                {
                    if (win == null || tiles[c] == null) return;
                    if (was >= 0 && tiles[was] != null) tiles[was].color = plain;
                    tiles[c].color = lit;
                    Tw.Punch(frames[c].transform, 0.07f, 0.12f);
                    Sfx.Pop(0.85f + step * 0.035f);
                    if (!last) return;
                    // it is shown: the dark shape takes its colours and jumps out, stars in its rarity's colour fly, its name appears
                    Color col = pickRar > 0 ? Character.RarityColor(pickRar) : new Color(1f, 0.85f, 0.25f);
                    string name = Character.NameOf(set[c]);
                    faces[c].color = Color.white;
                    Tw.Pop(faces[c].transform, 1f, 0.55f);
                    tiles[c].color = Color.Lerp(Color.white, col, 0.28f);
                    names[c].text = name;
                    Tw.Pop(names[c].transform, 1f, 0.4f, 0.15f);
                    int stars = pickRar == 3 ? 26 : pickRar == 2 ? 18 : 12;
                    for (int k = 0; k < stars; k++)
                    {
                        float a = k * Mathf.PI * 2f / stars + UnityEngine.Random.Range(-0.2f, 0.2f), far = UnityEngine.Random.Range(120f, pickRar == 3 ? 380f : 230f);
                        var star = UIKit.Icon("star", frames[c].transform, UIKit.Star, Vector2.zero, UnityEngine.Random.Range(34f, pickRar == 3 ? 76f : 58f), k % 2 == 0 ? col : Color.white);
                        var srt = star.rectTransform; Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Tw.Run(pickRar == 3 ? 1.0f : 0.7f, q => { if (srt == null) return; srt.anchoredPosition = dir * far * Tw.OutCubic(q); srt.localRotation = Quaternion.Euler(0, 0, q * 220f); srt.localScale = Vector3.one * (1f - q * q); }, () => { if (srt != null) Destroy(srt.gameObject); }, 0, null, srt);
                    }
                    if (pickRar == 3)
                    {
                        // a legendary one: the whole window flashes gold, and it gets the fanfare
                        Sfx.Chest(); Sfx.Unlock(); Haptics.Success();
                        var flash = UIKit.Panel("flash", win, MC, MC, Vector2.zero, new Vector2(880, 2000), new Color(1f, 0.82f, 0.25f, 0.6f), 40);
                        Tw.Run(0.7f, q => { if (flash != null) flash.color = new Color(1f, 0.82f, 0.25f, 0.6f * (1f - q) * (1f - q)); }, () => { if (flash != null) Destroy(flash.gameObject); }, 0, null, flash);
                        Tw.Punch(frames[c].transform, 0.22f, 0.5f);
                        Fx.Confetti(g.player.Chest + Vector3.up, 90);
                    }
                    else { Sfx.Unlock(); Haptics.Light(); Fx.Confetti(g.player.Chest + Vector3.up, pickRar == 2 ? 60 : 40); }
                    Toast(dup ? string.Format(Loc.T("costume_dup"), name, refund) : pickRar > 0 ? Loc.T("rarity" + pickRar) + ": " + name + "!" : name);
                    Tw.After(pickRar == 3 ? 1.9f : 1.35f, () => { costumeBusy = false; if (popupKind == "costumes") Reopen(BuildCostumes); }, win);
                }, win);
                before = c;
                at += Mathf.Lerp(0.07f, 0.34f, Mathf.Pow(h / (float)Mathf.Max(1, hops.Count - 1), 2.2f));
            }
        }, out f);
        if (all) UIKit.Label("t", f, Loc.T("all_unlocked"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(600, 60));
        else
        {
            UIKit.Label("t", f, Loc.T("random_unlock"), 44, Color.white, TextAnchor.MiddleCenter, new Vector2(-70, 2), new Vector2(420, 60));
            UIKit.Icon("g", f, Icons.Get("gem"), new Vector2(170, 0), 62);
            UIKit.Label("n", f, price.ToString(), 46, Color.white, TextAnchor.MiddleLeft, new Vector2(262, 2), new Vector2(110, 60));
        }
        // the chances, written out before the draw
        if (!workerTab)
        {
            var odds = UIKit.Label("odds", win, string.Format(Loc.T("costume_odds"), Balance.CostumeOdds[0], Balance.CostumeOdds[1], Balance.CostumeOdds[2]), 28, Soil, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(840, 40));
            odds.rectTransform.anchorMin = odds.rectTransform.anchorMax = new Vector2(0.5f, 0f); odds.rectTransform.anchoredPosition = new Vector2(0, 62);
        }
    }
}
