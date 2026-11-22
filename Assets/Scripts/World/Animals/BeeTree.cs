using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The big tree of the bee garden. It comes with the island and is upgraded at the ring in front of it: every
/// upgrade hangs one more hive on it (up to three) and the tree itself grows, the way the barn changes with its
/// storage. Every hive finishes one honeycomb every five minutes and keeps a few until they are collected: the
/// combs hang on the rack beside the tree, one column per hive.
/// The clock is real time and is saved, so combs keep piling up (to each hive's limit) while the game is closed.
/// A beekeeper can be hired at the ring: like the farms' hands he carries the combs from the rack to the barn.
/// </summary>
public class BeeTree : MonoBehaviour
{
    public const int MaxHives = Balance.BeeHiveCount, Cap = Balance.HoneycombRack;
    /// <summary>Seconds for one comb; the production upgrade and boost shorten it.</summary>
    public static float Interval => Balance.HoneycombSeconds / Boosts.ProductionMul;
    public static int Hives => Mathf.Clamp(Save.D.beeHives, 0, MaxHives);
    /// <summary>What the next hive costs (0 when all are bought).</summary>
    public static int HiveCost => Hives < MaxHives ? Balance.BeeHiveCost[Hives] : 0;

    public Vector3 ringPos, rackPos;
    // where each hive hangs: the first in front, then left, then right (each on the branch that grows with it)
    static readonly Vector3[] Hang = { new Vector3(0.2f, 2.1f, -1.2f), new Vector3(-1.2f, 2.3f, -0.4f), new Vector3(1.25f, 2.35f, -0.35f) };
    int shownLevel = -1;
    readonly GameObject[] hiveObj = new GameObject[MaxHives];
    readonly List<GameObject>[] shown = new List<GameObject>[MaxHives];
    Transform ring; Material ringFill; float hover, think, pickT; bool wasInside;
    Text timer; Transform timerRoot; int shownSec = -1;
    Carrier keeper;
    /// <summary>The beekeeper: a honey-yellow shirt, light trousers and a straw hat.</summary>
    public static readonly Look KeeperLook = new Look("", "", 0xFFC72E, 0xF2EBDA, 0x5A3A1E, 0, 0);
    public static bool KeeperHired => Save.D.beeWorker;
    /// <summary>Where the keeper stands to take combs off the rack.</summary>
    public Vector3 PickPos => rackPos + new Vector3(0, 0, -0.9f);

    public static int Combs(int hive) { return Save.D.beeCombs[hive]; }
    static void SetCombs(int hive, int n) { Save.D.beeCombs[hive] = Mathf.Clamp(n, 0, Cap); Save.Dirty(); }
    static long NextAt(int hive) { return Save.D.beeNext[hive]; }
    static void SetNext(int hive, long t) { Save.D.beeNext[hive] = t; Save.Dirty(); }
    public static int TotalCombs { get { int n = 0; for (int i = 0; i < Hives; i++) n += Combs(i); return n; } }
    /// <summary>Seconds until this hive's comb is done; 0 while it is full.</summary>
    public static int SecondsLeft(int hive) { return Combs(hive) >= Cap || NextAt(hive) == 0 ? 0 : (int)Mathf.Max(0, NextAt(hive) - Offline.Now); }

    /// <summary>A trip to the rack is worth making: a hive is full, or the rack holds at least this many combs.</summary>
    public bool ReadyForTrip(int min)
    {
        if (TotalCombs >= min) return true;
        for (int i = 0; i < Hives; i++) if (Combs(i) >= Cap) return true;
        return false;
    }

    /// <summary>Takes one comb off the rack (from the fullest hive); a hive that was full starts again. False when there is none.</summary>
    public bool TakeComb(out Vector3 from)
    {
        from = rackPos;
        int h = -1;
        for (int i = 0; i < Hives; i++) if (Combs(i) > 0 && (h < 0 || Combs(i) > Combs(h))) h = i;
        if (h < 0) return false;
        from = Slot(h, Combs(h) - 1);
        SetCombs(h, Combs(h) - 1);
        if (NextAt(h) == 0) SetNext(h, Offline.Now + (long)Interval);       // the hive was full: its bees start again
        Sync(false);
        return true;
    }

    /// <summary>Hires the beekeeper (the panel has already taken the coins).</summary>
    public void HireKeeper() { Save.D.beeWorker = true; Save.Dirty(); SyncKeeper(true); }

    void SyncKeeper(bool fx)
    {
        if (!KeeperHired || keeper != null) return;
        keeper = Carrier.Create(transform.parent, ringPos + new Vector3(1.4f, 0, -0.2f), new List<Producer>(), KeeperLook, fx);
        keeper.tree = this;
    }

    public static BeeTree Create(Transform parent, Vector3 pos)
    {
        var go = Models.Make("BeeTree", Models.BeeOak(Hives), Mats.Canopy, parent);
        go.transform.position = pos;
        var t = go.AddComponent<BeeTree>();
        t.ringPos = pos + new Vector3(0, 0, -2.3f);
        t.rackPos = pos + new Vector3(2.2f, 0, -0.9f);
        var rack = Models.Make("rack", Models.CombRack, Mats.Toon, parent);
        rack.transform.position = t.rackPos;
        for (int i = 0; i < MaxHives; i++) t.shown[i] = new List<GameObject>();
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = t.ringPos + Vector3.up * 0.035f;
        t.ring = ringGo.transform;
        t.ringFill = new Material(Mats.Flat);
        t.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, t.ringFill, ringGo.transform, false);
        t.timer = UIKit.WorldTag(parent, t.rackPos + new Vector3(0, 2.0f, 0), out t.timerRoot);
        t.CatchUp(true);
        t.Sync(false);
        t.SyncKeeper(false);
        return t;
    }

    Vector3 Slot(int hive, int k) { return rackPos + new Vector3((hive - 1) * 0.45f, 0.38f + k * 0.36f, -0.02f); }

    /// <summary>Upgrades the tree: one more hive (the panel has already taken the coins).</summary>
    public void AddHive()
    {
        if (Hives >= MaxHives) return;
        int i = Hives;
        Save.D.beeHives = i + 1;
        SetCombs(i, 0); SetNext(i, Offline.Now + (long)Interval);
        Sync(true);
    }

    /// <summary>
    /// Brings every hive up to date with the clock: each interval that has passed (also while the game was closed)
    /// is one more comb, until the hive is full. Silent on load; during play each new comb is announced.
    /// </summary>
    public void CatchUp(bool silent)
    {
        long now = Offline.Now, step = (long)Interval;
        for (int i = 0; i < Hives; i++)
        {
            if (Combs(i) < Cap && NextAt(i) == 0) SetNext(i, now + step);       // room for a comb and none being built: start one
            int guard = 0;
            while (Combs(i) < Cap && NextAt(i) > 0 && now >= NextAt(i) && guard++ < Cap)
            {
                SetCombs(i, Combs(i) + 1);
                SetNext(i, Combs(i) < Cap ? NextAt(i) + step : 0);
                if (!silent) { GameEvents.Produced(Item.Honeycomb); Sfx.Pop(1.3f); }
            }
            if (Combs(i) >= Cap) SetNext(i, 0);
            else if (NextAt(i) < now) SetNext(i, now + step);                     // the rest of a long absence does not carry over
        }
    }

    /// <summary>Hangs the bought hives on the tree and the waiting combs on the rack.</summary>
    void Sync(bool fx)
    {
        // the tree itself changes with the number of hives
        if (shownLevel != Hives)
        {
            bool grew = shownLevel >= 0 && Hives > shownLevel;
            shownLevel = Hives;
            GetComponent<MeshFilter>().sharedMesh = Models.BeeOak(Hives);
            if (grew && fx) { Tw.Punch(transform, 0.12f, 0.45f); Fx.Confetti(transform.position + Vector3.up * 3f, 44); Fx.Dust(transform.position, 8, 0.5f); }
        }
        for (int i = 0; i < MaxHives; i++)
        {
            bool owned = i < Hives;
            if (owned && hiveObj[i] == null)
            {
                hiveObj[i] = Models.Make("hive" + i, Models.SkepHive, Mats.Toon, transform.parent);
                hiveObj[i].transform.position = transform.position + Hang[i];
                hiveObj[i].transform.localScale = Vector3.one * 1.3f;
                Bees.Create(transform.parent, transform.position + Hang[i] + new Vector3(0, -1.5f, 0), 3);
                if (fx) Tw.Pop(hiveObj[i].transform, 1.3f, 0.5f);
            }
            int want = owned ? Combs(i) : 0;
            var list = shown[i];
            while (list.Count > want) { Pool.Release(list[list.Count - 1]); list.RemoveAt(list.Count - 1); }
            for (int k = list.Count; k < want; k++)
            {
                var go = Pool.Get("comb", Models.ItemMesh(Item.Honeycomb), Mats.Toon, transform.parent);
                go.transform.position = Slot(i, k);
                go.transform.rotation = Quaternion.Euler(90, 0, 0);              // hanging upright on the rack
                go.transform.localScale = Vector3.one * 1.3f;
                if (fx) Tw.Run(0.3f, s => go.transform.localScale = Vector3.one * 1.3f * s, null, 0, Tw.OutBack, go.transform);
                list.Add(go);
            }
        }
    }

    bool RackMatches() { for (int i = 0; i < MaxHives; i++) if (shown[i].Count != (i < Hives ? Combs(i) : 0)) return false; return true; }

    void Update()
    {
        float dt = Time.deltaTime;
        var g = Game.I; var pl = g.player;

        // the ring in front of the tree opens the panel where hives are bought
        Vector3 dr = pl.transform.position - ringPos; dr.y = 0;
        bool inside = g.state == Game.State.Playing && dr.magnitude < 1.0f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float sc = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(sc, 1, sc);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && GameEvents.Panel(this, inside)) wasInside = inside;

        think -= dt;
        if (think <= 0)
        {
            think = 0.5f;
            CatchUp(false);
            if (!RackMatches()) Sync(true);
        }

        // countdown to the next comb of any hive; nothing while there are no hives or all are full
        int soonest = int.MaxValue;
        for (int i = 0; i < Hives; i++) { int s = SecondsLeft(i); if (Combs(i) < Cap && s < soonest) soonest = s; }
        bool counting = soonest != int.MaxValue;
        if (timerRoot.gameObject.activeSelf != counting) timerRoot.gameObject.SetActive(counting);
        if (counting)
        {
            if (soonest != shownSec) { shownSec = soonest; timer.text = (soonest / 60) + ":" + (soonest % 60).ToString("00"); }
            if (g.rig != null) timerRoot.rotation = g.rig.cam.transform.rotation;
        }

        // standing by the rack collects the combs, one at a time
        pickT -= dt;
        if (pickT > 0 || g.state != Game.State.Playing || pl.riding != null || TotalCombs <= 0) return;
        Vector3 d = pl.transform.position - rackPos; d.y = 0;
        if (d.magnitude > 1.5f) return;
        if (!pl.inv.HasSpace) { pl.SayFull(); return; }
        Vector3 at;
        if (!TakeComb(out at)) return;
        pickT = 0.12f;
        pl.inv.pending++;
        Fx.Fly(Models.ItemMesh(Item.Honeycomb), Mats.Toon, at, () => pl.stack.TopWorld, 0.3f, 1.2f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(Item.Honeycomb); Sfx.Pop(1.2f); });
    }
}
