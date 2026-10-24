using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Barn: standing in its ring opens the barn panel: what is in the storage, to take into the backpack or sell (one
/// kind or everything), and the storage upgrade. Beside it is the storage bin, where workers drop the harvest.
/// (Workers are hired and trained in the upgrades window since build 42.)
/// </summary>
public class Barn : MonoBehaviour
{
    public static Item[] Crops => Balance.Crops;
    public static int[] Costs => Balance.WorkerHireCost;
    public static readonly uint[] Colors = { 0xF2C21C, 0xF2304A, 0x4AA8F5, 0x9B6BF2, 0xF2B21C, 0x2FB86A, 0x7B3FD6, 0xE8281E, 0xC9A26B, 0xE86A9A };

    static readonly uint[] Hairs = { 0x4B2C16, 0x2B2B38, 0xE8721A, 0xF2C94C, 0x7A4A24 };
    /// <summary>Workers wear their crop colour; the chosen worker uniform dresses them all alike (shirt, trousers, hat,
    /// accessory), each keeping a hair colour of their own.</summary>
    public static Look WorkerLook(int i)
    {
        var l = new Look("", "", Colors[i], 0x4A5568, Hairs[i % Hairs.Length], -1, 0);
        int c = Save.D.workerCostume;
        if (c >= 0 && c < Character.WorkerOutfits.Length) { var o = Character.WorkerOutfits[c]; l.shirt = o.shirt; l.hat = o.hat; l.acc = o.acc; l.pants = o.pants; }
        return l;
    }
    public const int MaxWorkerLvl = Balance.WorkerMaxLevel, MaxStoreLvl = Balance.StorageMaxLevel;

    public Vector3 hirePos, door, storePos, dropPos;
    public MeshFilter bin;
    int binLvl = -1;
    Transform ring;
    Material ringFill;
    float hover;
    Transform blades;
    bool wasInside;
    readonly List<GameObject> shown = new List<GameObject>();
    UnityEngine.UI.Text label;
    Transform labelRoot;
    int shownCount = -1, shownCap = -1;

    public static int CapAt(int lvl) { return Balance.StorageCap[Mathf.Clamp(lvl, 0, Balance.StorageCap.Length - 1)]; }
    public static int Cap => CapAt(Save.D.storeLvl);
    public static int Count => Save.D.store.Count;
    public static bool Full => Count >= Cap;
    public static int StoreUpgradeCost => Balance.StorageUpgradeCost(Save.D.storeLvl);
    public static int WorkerUpgradeCost(int i) { return Balance.WorkerUpgradeCost(i, Save.D.workerLvl[i]); }
    public static float WorkerSpeed(int i) { return Balance.WorkerSpeed(Save.D.workerLvl[i]) * Balance.HarvestMul(Save.D.harvestLvl) * Balance.TraitMul(i, Trait.Walk) * Boosts.WorkerMul; }
    /// <summary>Seconds a worker spends on one cell.</summary>
    public static float WorkerActTime(int i) { return Balance.WorkerActTime(Save.D.workerLvl[i]) / Balance.HarvestMul(Save.D.harvestLvl) / Balance.TraitMul(i, Trait.Harvest) / Boosts.WorkerMul; }
    public static int WorkerCap(int i) { return Mathf.CeilToInt((Balance.WorkerCarry(Save.D.workerLvl[i]) + Balance.CarryPerLevel * Save.D.carryLvl) * Balance.TraitMul(i, Trait.Carry)); }
    /// <summary>The worker's talent as text: its name, and what it gives.</summary>
    public static string TraitName(int i) { return Loc.T("trait" + (int)Balance.WorkerTrait[i]); }
    public static string TraitText(int i) { Trait t = Balance.WorkerTrait[i]; return "+%" + Mathf.RoundToInt(Balance.TraitBonus[(int)t] * 100f) + " " + Loc.T("trait_fx" + (int)t); }

    public static Barn Create(Transform parent, Vector3 pos, Vector3 storePos)
    {
        var go = Models.Make("Barn", Models.Barn(Save.D.storeLvl), Mats.Toon, parent);
        go.transform.position = pos;
        var b = go.AddComponent<Barn>();
        b.blades = Models.Make("blades", Models.Blades, Mats.Toon, go.transform).transform;
        b.blades.localPosition = new Vector3(0, 2.62f, -1.62f);
        b.door = pos + new Vector3(0, 0, -2.1f);
        b.hirePos = pos + new Vector3(0, 0, -3.0f);
        b.storePos = storePos;
        b.dropPos = storePos + new Vector3(-1.45f, 0, -0.15f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, null, false);
        ringGo.transform.SetParent(parent, false);
        ringGo.transform.position = b.hirePos + Vector3.up * 0.035f;
        b.ring = ringGo.transform;
        b.ringFill = new Material(Mats.Flat);
        b.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, b.ringFill, ringGo.transform, false);

        // floating "12/30" counter above the bin
        var cvGo = new GameObject("storeLabel");
        cvGo.transform.SetParent(parent, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        cv.sortingOrder = 5;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(500, 150);
        rt.localScale = Vector3.one * 0.0058f;
        rt.position = storePos + new Vector3(0, 2.35f, 0);
        b.labelRoot = rt;
        var bg = UIKit.Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 120), Color.white, 60);
        b.label = UIKit.Label("t", bg.transform, "", 78, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(0, 2), new Vector2(330, 120));
        b.Refresh();
        return b;
    }

    public bool Deposit(Item it)
    {
        if (Full) return false;
        Save.D.store.Add((int)it);
        Save.Dirty();
        Refresh();
        return true;
    }

    /// <summary>Bin top where flying items land / take off.</summary>
    public Vector3 BinTop => storePos + new Vector3(0, 0.75f, 0);

    /// <summary>What everything in the storage would bring at the market right now.</summary>
    public static int StoreValue { get { int v = 0; var g = Game.I; foreach (int it in Save.D.store) v += g.PriceOf((Item)it); return v; } }

    /// <summary>Sells everything in the storage on the spot, at market prices. Returns the coins paid.</summary>
    public int SellAll()
    {
        var g = Game.I;
        var store = Save.D.store;
        if (store.Count == 0) return 0;
        int total = 0;
        foreach (int id in store)
        {
            int value = g.PriceOf((Item)id);
            total += value;
            Save.D.sold++;
            GameEvents.Sold((Item)id, value);
        }
        store.Clear();
        g.AddCoins(total);
        Save.Dirty();
        Refresh();
        return total;
    }

    /// <summary>How many of one kind of item the storage holds.</summary>
    public static int CountOf(Item it) { int n = 0; foreach (int id in Save.D.store) if (id == (int)it) n++; return n; }
    /// <summary>The kinds of item in the storage, in the order they first came in.</summary>
    public static List<Item> Kinds { get { var l = new List<Item>(); foreach (int id in Save.D.store) if (!l.Contains((Item)id)) l.Add((Item)id); return l; } }

    /// <summary>Sells every item of one kind in the storage on the spot, at market prices. Returns the coins paid.</summary>
    public int SellKind(Item it)
    {
        var g = Game.I;
        var store = Save.D.store;
        int total = 0;
        for (int i = store.Count - 1; i >= 0; i--)
        {
            if (store[i] != (int)it) continue;
            int value = g.PriceOf(it);
            total += value;
            Save.D.sold++;
            GameEvents.Sold(it, value);
            store.RemoveAt(i);
        }
        if (total <= 0) return 0;
        g.AddCoins(total);
        Save.Dirty();
        Refresh();
        return total;
    }

    /// <summary>Puts as many items of one kind into the backpack as it has room for (they fly over from the bin).
    /// Returns how many; 0 when the bag is full or there is none.</summary>
    public int Take(Item it)
    {
        var pl = Game.I.player;
        var store = Save.D.store;
        int n = 0;
        for (int i = store.Count - 1; i >= 0 && pl.inv.HasSpace; i--)
        {
            if (store[i] != (int)it) continue;
            store.RemoveAt(i);
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, BinTop, () => pl.stack.TopWorld, 0.28f, 1.1f, 1.15f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); }, n * 0.04f);
            n++;
        }
        if (n > 0) { Save.Dirty(); Refresh(); }
        return n;
    }

    public void Refresh()
    {
        int n = Count, cap = Cap;
        if (n == shownCount && cap == shownCap && (bin == null || binLvl == Save.D.storeLvl)) return;
        shownCount = n; shownCap = cap;
        // the storage building is rebuilt whenever its level changes
        if (bin != null && binLvl != Save.D.storeLvl)
        {
            bool grew = binLvl >= 0;
            binLvl = Save.D.storeLvl;
            bin.sharedMesh = Models.Storage(binLvl);
            GetComponent<MeshFilter>().sharedMesh = Models.Barn(binLvl);        // the barn itself is rebuilt too
            if (grew) { Tw.Punch(transform, 0.12f, 0.4f); Fx.Confetti(transform.position + Vector3.up * 2.5f, 40); }
            labelRoot.position = storePos + new Vector3(0, 2.35f + 0.09f * binLvl, 0);
            if (grew) { Tw.Pop(bin.transform, 1f, 0.45f); Fx.Confetti(storePos + Vector3.up * 1.2f, 30); Fx.Dust(storePos, 8, 0.5f); }
        }
        label.text = n + "/" + cap;
        label.color = n >= cap ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink;
        const int max = 18;
        int want = Mathf.Min(n, max);
        while (shown.Count > want) { Pool.Release(shown[shown.Count - 1]); shown.RemoveAt(shown.Count - 1); }
        for (int i = shown.Count; i < want; i++)
        {
            Item it = (Item)Save.D.store[Mathf.Min(i, n - 1)];
            var go = Pool.Get("stored", Models.ItemMesh(it), Mats.Toon, transform.parent);
            go.transform.position = storePos + new Vector3((i % 4 - 1.5f) * 0.36f, 0.3f + (i / 12) * 0.2f, ((i / 4) % 3 - 1f) * 0.3f);
            go.transform.rotation = Quaternion.Euler(0, (i * 67) % 360, 0);
            Tw.Pop(go.transform, 1.1f, 0.25f);
            shown.Add(go);
        }
    }

    void Update()
    {
        var g = Game.I;
        var pl = g.player;
        float dt = Time.deltaTime;
        Vector3 d = pl.transform.position - hirePos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside)
        {
            wasInside = inside;
            GameEvents.Panel(this, inside);
        }
        if (g.rig != null) labelRoot.rotation = g.rig.cam.transform.rotation;
        blades.localRotation = Quaternion.Euler(0, 0, Time.time * (g.raining ? 110f : 38f));
        // (the bin no longer empties itself into the backpack: since build 42 the player picks what to take, or sells,
        // in the barn's window: Take, SellKind, SellAll)
    }
}
