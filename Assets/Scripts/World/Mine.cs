using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A mine on the mine island: the emerald mine (kind 0) or the gold mine (kind 1). It works on its own, in real time
/// (also while the game is closed), and keeps what it made until it is full. Nothing is carried: when something is
/// waiting, its symbol floats above the mine, and tapping the symbol (or the mine) sends it flying to the farmer.
/// The ring opens the panel, where the mine is upgraded: every level makes more an hour and holds more.
/// </summary>
public class Mine : MonoBehaviour
{
    public int kind;
    public Vector3 ringPos;
    Transform ring, bubble, sign; Material ringFill; float hover, think; bool wasInside;
    Text signT; int shownStock = -1, shownLvl = -1;

    public const int MaxLvl = Balance.MineLevels - 1;
    public bool Gems => kind == 0;
    public int Lvl => Mathf.Clamp(Save.D.mineLvl[kind], 0, MaxLvl);
    public int PerHour => Balance.MinePerHour(kind, Lvl);
    public int Cap => Balance.MineStore(kind, Lvl);
    public bool Maxed => Lvl >= MaxLvl;
    public int UpgradeCost => Maxed ? 0 : Balance.MineCost[kind][Lvl + 1];
    /// <summary>Where the symbol floats (and where what is collected flies from).</summary>
    public Vector3 BubblePos => transform.position + new Vector3(0, 3.0f, -0.4f);

    /// <summary>What is waiting to be collected right now.</summary>
    public int Stock
    {
        get
        {
            var d = Save.D;
            if (d.mineFrom[kind] <= 0) return Mathf.Min(Cap, d.mineHeld[kind]);
            double made = Math.Floor(Math.Max(0, Offline.Now - d.mineFrom[kind]) * (double)PerHour / 3600.0);
            return (int)Math.Min(Cap, d.mineHeld[kind] + made);
        }
    }
    /// <summary>Seconds until the mine is full (0 when it is).</summary>
    public int SecondsToFull
    {
        get
        {
            var d = Save.D;
            int missing = Cap - d.mineHeld[kind];
            if (missing <= 0 || d.mineFrom[kind] <= 0) return 0;
            long fullAt = d.mineFrom[kind] + (long)Math.Ceiling(missing * 3600.0 / PerHour);
            return (int)Math.Max(0, fullAt - Offline.Now);
        }
    }

    public static Mine Create(Transform parent, int kind, Vector3 pos)
    {
        var go = Models.Make("Mine" + kind, Models.MineEntrance(kind, Mathf.Clamp(Save.D.mineLvl[kind], 0, MaxLvl)), Mats.Toon, parent);
        go.transform.position = pos;
        var m = go.AddComponent<Mine>();
        m.kind = kind;
        m.ringPos = pos + new Vector3(1.55f, 0, -2.75f);
        if (Save.D.mineFrom[kind] <= 0) { Save.D.mineFrom[kind] = Offline.Now; Save.Dirty(); }       // it starts working the moment it is opened
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = m.ringPos + Vector3.up * 0.035f;
        m.ring = ringGo.transform;
        m.ringFill = new Material(Mats.Flat);
        m.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, m.ringFill, ringGo.transform, false);
        // the symbol that floats above the mine while something is waiting
        m.bubble = Models.Make("ready", kind == 0 ? Models.Gem : Models.Coin, kind == 0 ? Mats.Gem : Mats.Shiny, parent, false).transform;
        m.bubble.localScale = Vector3.zero;
        // the sign above the entrance: how much is waiting, of how much it holds
        var cvGo = new GameObject("stock");
        cvGo.transform.SetParent(parent, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace; cv.sortingOrder = 5;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(420, 140);
        rt.localScale = Vector3.one * 0.0052f;
        rt.position = pos + new Vector3(0, 2.05f, -0.9f);
        m.sign = rt;
        var bg = UIKit.Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 104), UIKit.Cream, 52);
        UIKit.Icon("i", bg.transform, Icons.Get(kind == 0 ? "gem" : "coin"), new Vector2(-92, 0), 84);
        m.signT = UIKit.Label("t", bg.transform, "0", 54, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(52, 2), new Vector2(200, 90));
        return m;
    }

    /// <summary>One more level, paid in coins. What is waiting is kept. False if it is at the top or too dear.</summary>
    public bool Upgrade()
    {
        if (Maxed || !Game.I.Spend(Cur.Coin, UpgradeCost)) return false;
        var d = Save.D;
        d.mineHeld[kind] = Stock; d.mineFrom[kind] = Offline.Now;
        d.mineLvl[kind] = Lvl + 1;
        Save.Dirty();
        GetComponent<MeshFilter>().sharedMesh = Models.MineEntrance(kind, Lvl);
        Tw.Punch(transform, 0.12f, 0.45f); Fx.Confetti(transform.position + Vector3.up * 2.2f, 44); Sfx.Unlock();
        return true;
    }

    /// <summary>Hands over everything that is waiting: it flies to the farmer and is counted when it lands. Returns how much.</summary>
    public int Collect()
    {
        int n = Stock;
        if (n <= 0) return 0;
        var d = Save.D;
        bool wasFull = n >= Cap;
        // the part of an hour already worked towards the next one is kept, unless the mine stood full
        long used = (long)Math.Ceiling((n - d.mineHeld[kind]) * 3600.0 / PerHour);
        d.mineFrom[kind] = wasFull || d.mineHeld[kind] >= n ? Offline.Now : Math.Min(Offline.Now, d.mineFrom[kind] + used);
        d.mineHeld[kind] = 0;
        Save.Dirty();
        var g = Game.I; var pl = g.player;
        int pieces = Mathf.Clamp(Gems ? n : n / Mathf.Max(1, Balance.MineHourly[kind] / 5), 1, 14);
        Vector3 from = BubblePos;
        for (int i = 0; i < pieces; i++)
        {
            bool last = i == pieces - 1;
            Fx.Fly(Gems ? Models.Gem : Models.Coin, Gems ? Mats.Gem : Mats.Shiny, from + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(-0.2f, 0.2f), 0), () => pl.Chest, 0.5f, 1.8f, Gems ? 1.3f : 1.1f,
                () => { if (Gems) Sfx.Gem(); else Sfx.Coin(); if (last) { if (Gems) g.AddGems(n, false); else g.AddCoins(n); } }, i * 0.07f);
        }
        Fx.Sparkle(from, Gems ? Mats.Hex(0x35E0A0) : Mats.Hex(0xFFD23F), 10, 0.5f);
        Fx.Float(from + Vector3.up * 0.4f, "+" + Loc.Num(n), Gems ? Mats.Hex(0x1FB57A) : Mats.Hex(0xF2A81F), 1.2f);
        Tw.Punch(transform, 0.08f, 0.3f);
        Haptics.Medium();
        return n;
    }

    void Update()
    {
        var g = Game.I;
        float dt = Time.deltaTime;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && GameEvents.Panel(this, inside)) wasInside = inside;
        if (g.rig != null) sign.rotation = g.rig.cam.transform.rotation;

        think -= dt;
        if (think <= 0) { think = 0.5f; int st = Stock; if (st != shownStock || Lvl != shownLvl) { shownStock = st; shownLvl = Lvl; signT.text = st + "/" + Loc.Num(Cap); } }
        // the symbol: there while something waits, bobbing and turning
        bool ready = shownStock > 0;
        float bs = Mathf.MoveTowards(bubble.localScale.x, ready ? (Gems ? 2.6f : 2.2f) : 0f, dt * 9f);
        bubble.localScale = Vector3.one * bs;
        bubble.position = BubblePos + new Vector3(0, Mathf.Sin(Time.time * 3f) * 0.12f, 0);
        bubble.rotation = Gems ? Quaternion.Euler(-12, Time.time * 90f, 0) : Quaternion.Euler(-70, Time.time * 90f, 0);

        // a tap on the symbol or on the mine collects
        if (ready && InputCtl.Pressed && g.state == Game.State.Playing && !g.PopupOpen && g.rig != null && Tapped(g.rig.cam, InputCtl.PressPos)) { Collect(); think = 0; }
    }

    /// <summary>Whether a press at this point of the screen landed on the symbol or on the mine below it.</summary>
    public bool Tapped(Camera cam, Vector2 press)
    {
        float reach = Screen.height * 0.055f;
        for (int i = 0; i < 3; i++)
        {
            Vector3 sp = cam.WorldToScreenPoint(i == 0 ? BubblePos : transform.position + new Vector3(0, i == 1 ? 1.8f : 0.7f, i == 1 ? -0.2f : -0.4f));
            if (sp.z > 0 && ((Vector2)sp - press).magnitude < reach * (i == 0 ? 1.25f : 1f)) return true;
        }
        return false;
    }
}
