using System.Collections.Generic;
using UnityEngine;

/// <summary>Fruit tree with the "shake the tree" mini-game. A tree stands on its land from the start, but it has to be
/// bought (at the pad beside it) before it can be shaken; until then it is "locked": darkened, with a padlock over it.</summary>
public class FruitTree : MonoBehaviour, IMiniGame
{
    public bool ripe;
    public bool shaking;
    public bool locked;
    public Item item;
    public bool palm, bush;

    Transform model;
    readonly List<Transform> fruits = new List<Transform>();
    readonly List<Vector3> homes = new List<Vector3>();
    readonly List<bool> onTree = new List<bool>();
    float regrow, wobble, wobT, progress, regrowTime;
    UnityEngine.UI.Text timer;
    Transform timerRoot;
    int shownSec = -1;
    int dropped, toDrop, n;

    public string Title => Loc.T("shake");
    public float Progress => progress;
    public Vector3 StandPos => transform.position + new Vector3(-0.72f, 0, -0.38f);
    public Vector3 FocusPos => transform.position + new Vector3(-0.15f, palm ? 1.9f : bush ? 0.95f : 1.75f, 0);
    public Vector3 CamOffset(float aspect) { return new Vector3(-0.7f, 2.9f, -Mathf.Clamp(4.3f / aspect, 7.2f, 12f)); }

    /// <summary>Leaf colour and whether it grows on a palm. How many fruits and how long they take is in Balance.Tree.</summary>
    static void Kind(Item fruit, out int n, out float minutes, out uint leaf, out bool palm, out bool bush)
    {
        Balance.Tree(fruit, out n, out minutes);
        palm = false;
        bush = fruit == Item.Blueberry || fruit == Item.Blackberry || fruit == Item.Raspberry || fruit == Item.Currant;      // berries grow on a big bush, not on a tree
        switch (fruit)
        {
            case Item.Orange: leaf = 0x4FBF5B; break;
            case Item.Apple: leaf = 0x58B84A; break;
            case Item.Plum: leaf = 0x6FB86A; break;
            case Item.Pear: leaf = 0x8BCB5A; break;
            case Item.Lemon: leaf = 0x5FCF7A; break;
            case Item.Peach: leaf = 0x7AD08A; break;
            case Item.Fig: leaf = 0x6FA84A; break;
            case Item.Blueberry: leaf = 0x5FA862; break;
            case Item.Cherry: leaf = 0xF79AC0; break;
            case Item.Banana: leaf = 0; palm = true; break;
            case Item.Pomegranate: leaf = 0x7FBF4A; break;
            case Item.Coconut: leaf = 0; palm = true; break;
            case Item.Blackberry: leaf = 0x4F9A5A; break;
            case Item.Raspberry: leaf = 0x58AE52; break;
            case Item.Currant: leaf = 0x6DB84E; break;
            case Item.Cocoa: leaf = 0x3E9C56; break;
            case Item.Mango: leaf = 0x3FA85E; break;
            case Item.Avocado: leaf = 0x5AA356; break;
            default: leaf = 0x4A9A6A; break;      // dragon fruit
        }
    }

    public static FruitTree Create(Transform parent, Vector3 pos, int seed, Item fruit)
    {
        int n; float minutes; uint leaf; bool palm, bush;
        Kind(fruit, out n, out minutes, out leaf, out palm, out bush);
        var go = new GameObject("Tree_" + fruit);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var t = go.AddComponent<FruitTree>();
        t.palm = palm; t.bush = bush;
        t.item = fruit;
        t.n = n;
        t.regrowTime = minutes * 60f;
        t.timer = UIKit.WorldTag(parent, pos + new Vector3(palm ? 0.45f : 0, palm ? 3.5f : bush ? 2.0f : 3.25f, 0), out t.timerRoot);
        t.timerRoot.gameObject.SetActive(false);
        t.model = Models.Make("tree", palm ? Models.Palm(seed) : bush ? Models.BerryBush(seed, leaf) : Models.Tree(seed, true, leaf), Mats.Canopy, go.transform).transform;
        for (int i = 0; i < t.n; i++)
        {
            Vector3 p;
            if (palm)
            {
                float a = i * Mathf.PI * 2f / t.n;
                p = new Vector3(0.45f + Mathf.Cos(a) * 0.24f, Models.PalmTop - 0.22f - (i % 2) * 0.12f, Mathf.Sin(a) * 0.24f);
            }
            else
            {
                // fibonacci spread over the camera-facing upper part of the canopy
                float y = 0.75f - (i + 0.5f) / t.n * 1.15f;
                float a = i * 2.39996f + 0.6f;
                float r = Mathf.Sqrt(1 - y * y);
                Vector3 dir = new Vector3(Mathf.Cos(a) * r, y, -Mathf.Abs(Mathf.Sin(a) * r) * 0.9f - 0.1f).normalized;
                p = bush ? Models.BushCentre + Vector3.Scale(dir, Models.BushRadii) * 1.03f : Models.TreeSurface(seed, true, dir) + dir * 0.03f;
            }
            var fr = Models.Make("fruit", Models.ItemMesh(t.item), Mats.Toon, t.model);
            fr.transform.localPosition = p;
            fr.transform.localScale = Vector3.one * 1.25f;
            fr.transform.localRotation = Quaternion.Euler(Random.Range(-20f, 20f), Random.Range(0, 360f), Random.Range(-20f, 20f));
            t.fruits.Add(fr.transform); t.homes.Add(p); t.onTree.Add(true);
        }
        t.ripe = true;
        return t;
    }

    static readonly Color Dim = new Color(0.36f, 0.4f, 0.5f, 1f);       // a locked tree is this much darker
    Transform padlock; Material dimLeaves, dimFruit; Vector3 padlockAt;

    void Paint(Material leaves, Material fruit)
    {
        model.GetComponent<MeshRenderer>().sharedMaterial = leaves;
        foreach (var fr in fruits) fr.GetComponent<MeshRenderer>().sharedMaterial = fruit;
    }

    /// <summary>
    /// Locked: the tree stands there darkened, with a padlock floating over it, and cannot be shaken.
    /// Unlocked: its colours come back, the padlock bursts and the fruit is ripe. fx plays that as a little show.
    /// </summary>
    public void SetLocked(bool on, bool fx = false)
    {
        locked = on;
        ripe = !on;
        if (on)
        {
            if (dimLeaves == null)
            {
                dimLeaves = new Material(Mats.Canopy); dimLeaves.SetColor("_Tint", Dim);
                dimFruit = new Material(Mats.Toon); dimFruit.SetColor("_Tint", Dim);
            }
            Paint(dimLeaves, dimFruit);
            if (padlock == null)
            {
                padlock = Models.Make("lock", Models.Padlock, Mats.Shiny, transform, false).transform;
                padlockAt = new Vector3(palm ? 0.4f : 0f, palm ? 3.7f : bush ? 2.15f : 3.45f, -0.25f);
                padlock.localPosition = padlockAt;
                padlock.localScale = Vector3.one * 1.7f;
            }
            return;
        }
        if (padlock != null)
        {
            Transform p = padlock; padlock = null;
            if (fx) { Fx.Sparkle(p.position, Mats.Hex(0xFFD23F), 14, 0.6f); Tw.Punch(p, 0.5f, 0.25f, 1.7f); Tw.Run(0.3f, k => { if (p != null) p.localScale = Vector3.one * 1.7f * (1f - k); }, () => { if (p != null) Destroy(p.gameObject); }, 0.22f, null, p); }
            else Destroy(p.gameObject);
        }
        if (dimLeaves == null) return;
        if (!fx) { Paint(Mats.Canopy, Mats.Toon); return; }
        // the colours come back, the tree shakes itself and the fruit pops out one by one
        Material dl = dimLeaves, df = dimFruit;
        Tw.Run(0.8f, k => { Color c = Color.Lerp(Dim, Color.white, k); dl.SetColor("_Tint", c); df.SetColor("_Tint", c); }, () => Paint(Mats.Canopy, Mats.Toon), 0.15f, null, this);
        Tw.Punch(transform, 0.16f, 0.5f);
        wobble = 1.3f;
        for (int i = 0; i < fruits.Count; i++) Tw.Pop(fruits[i], 1.25f, 0.4f, 0.3f + i * 0.06f);
        Fx.Confetti(transform.position + Vector3.up * 2.2f, 40);
    }

    public void Begin(int capacity)
    {
        shaking = true; progress = 0; dropped = 0;
        toDrop = Mathf.Min(n, capacity);
    }

    public void Tap()
    {
        if (!shaking) return;
        progress = Mathf.Min(1f, progress + 0.075f);
        wobble = Mathf.Min(wobble + 0.55f, 1.4f);
        Sfx.Rustle();
        Fx.Bits(transform.position + new Vector3(Random.Range(-0.8f, 0.8f), 2.2f + Random.Range(-0.5f, 0.5f), Random.Range(-0.9f, -0.3f)), Mats.Hex(0x4FD99A), 3, 1.4f, 0.12f);
    }

    void Drop(int i)
    {
        onTree[i] = false;
        Transform fr = fruits[i];
        fr.SetParent(transform, true);
        Vector3 from = fr.position;
        float a = Random.Range(Mathf.PI * 1.05f, Mathf.PI * 1.95f);
        Vector3 to = transform.position + new Vector3(Mathf.Cos(a) * Random.Range(1.2f, 1.9f), 0.13f, Mathf.Sin(a) * Random.Range(0.6f, 1.5f));
        Tw.Run(0.55f, k =>
        {
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y = Mathf.Lerp(from.y, to.y, Tw.OutBounce(k));
            fr.position = p;
            fr.Rotate(200f * Time.deltaTime, 90f * Time.deltaTime, 0);
        }, () => Sfx.Pop(0.7f), 0, null, fr);
    }

    public bool Tick(float dt)
    {
        if (progress < 1f) progress = Mathf.Max(0, progress - dt * 0.1f);
        int should = Mathf.FloorToInt(progress * toDrop + 0.001f);
        while (dropped < should && dropped < toDrop)
        {
            // 11 shares no factor with any fruit count, so this visits every fruit in a scattered order
            // (the old step of 5 only ever reached two fruits on trees that carry ten)
            for (int i = 0; i < n; i++) { int k = (i * 11 + 3) % n; if (onTree[k]) { Drop(k); break; } }
            dropped++;
        }
        return progress >= 1f;
    }

    public void Finish(Player pl)
    {
        shaking = false;
        int k = 0;
        Item it = item;
        for (int i = 0; i < n; i++)
        {
            if (onTree[i]) continue;
            Transform fr = fruits[i];
            Vector3 from = fr.position;
            fr.gameObject.SetActive(false);
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, from, () => pl.stack.TopWorld, 0.35f, 1.4f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.1f); }, 0.25f + k * 0.05f);
            k++;
        }
        GameEvents.TreeDone(it, k);
        ripe = false;
        regrow = regrowTime;
        progress = 0;
    }

    public void ForceRipe() { if (!ripe) regrow = 0.01f; }

    void Update()
    {
        float dt = Time.deltaTime;
        wobble = Mathf.Max(0, wobble - dt * 2.4f);
        wobT += dt * 34f;
        model.localRotation = Quaternion.Euler(Mathf.Sin(wobT) * wobble * 3.2f, 0, Mathf.Cos(wobT * 0.83f) * wobble * 3.2f);

        if (locked)
        {
            // the padlock bobs and turns a little over the tree
            if (padlock != null) { padlock.localPosition = padlockAt + new Vector3(0, Mathf.Sin(Time.time * 2.4f) * 0.09f, 0); padlock.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.6f) * 16f, 0); }
            return;
        }
        // countdown bubble while the fruit grows back
        bool counting = !ripe && !shaking;
        if (timerRoot.gameObject.activeSelf != counting) timerRoot.gameObject.SetActive(counting);
        if (counting)
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0, regrow));
            if (sec != shownSec) { shownSec = sec; timer.text = (sec / 60) + ":" + (sec % 60).ToString("00"); }
            if (Game.I.rig != null) timerRoot.rotation = Game.I.rig.cam.transform.rotation;
        }

        if (!ripe && !shaking)
        {
            regrow -= dt;
            if (regrow <= 0)
            {
                ripe = true;
                for (int i = 0; i < n; i++)
                {
                    Transform fr = fruits[i];
                    fr.SetParent(model, false);
                    fr.localPosition = homes[i];
                    fr.gameObject.SetActive(true);
                    onTree[i] = true;
                    Tw.Pop(fr, 1.25f, 0.4f, i * 0.06f);
                }
            }
        }
    }
}
