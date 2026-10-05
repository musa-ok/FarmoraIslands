using System.Collections.Generic;
using UnityEngine;

/// <summary>A tap-fast mini-game (shake a tree, milk a cow) that Game runs with a close-up camera.</summary>
public interface IMiniGame
{
    string Title { get; }
    float Progress { get; }
    Vector3 StandPos { get; }      // where the player stands
    Vector3 FocusPos { get; }      // what the player faces / the camera looks at
    Vector3 CamOffset(float aspect);
    void Begin(int capacity);
    void Tap();
    bool Tick(float dt);           // true once finished
    void Finish(Player pl);
}

/// <summary>Fruit tree (orange tree or coconut palm) with the "shake the tree" mini-game.</summary>
public class FruitTree : MonoBehaviour, IMiniGame
{
    public bool ripe;
    public bool shaking;
    public Item item;
    public bool palm;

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
    public Vector3 FocusPos => transform.position + new Vector3(-0.15f, palm ? 1.9f : 1.75f, 0);
    public Vector3 CamOffset(float aspect) { return new Vector3(-0.7f, 2.9f, -Mathf.Clamp(4.3f / aspect, 7.2f, 12f)); }

    /// <summary>Count, minutes to regrow, leaf colour and whether it grows on a palm. Better-paying fruit takes longer.</summary>
    static void Kind(Item fruit, out int n, out float minutes, out uint leaf, out bool palm)
    {
        palm = false;
        switch (fruit)
        {
            case Item.Orange: n = 12; minutes = 5f; leaf = 0x4FBF5B; break;
            case Item.Apple: n = 12; minutes = 5f; leaf = 0x58B84A; break;
            case Item.Plum: n = 10; minutes = 6f; leaf = 0x6FB86A; break;
            case Item.Pear: n = 10; minutes = 6.5f; leaf = 0x8BCB5A; break;
            case Item.Lemon: n = 10; minutes = 7f; leaf = 0x5FCF7A; break;
            case Item.Peach: n = 10; minutes = 7.5f; leaf = 0x7AD08A; break;
            case Item.Fig: n = 10; minutes = 7.5f; leaf = 0x6FA84A; break;
            case Item.Blueberry: n = 12; minutes = 8f; leaf = 0xDDEBFF; break;
            case Item.Cherry: n = 12; minutes = 8.5f; leaf = 0xF79AC0; break;
            case Item.Banana: n = 7; minutes = 9f; leaf = 0; palm = true; break;
            case Item.Pomegranate: n = 9; minutes = 9.5f; leaf = 0x7FBF4A; break;
            case Item.Coconut: n = 7; minutes = 10f; leaf = 0; palm = true; break;
            default: n = 8; minutes = 11f; leaf = 0x4A9A6A; break;      // dragon fruit
        }
    }

    public static FruitTree Create(Transform parent, Vector3 pos, int seed, Item fruit)
    {
        int n; float minutes; uint leaf; bool palm;
        Kind(fruit, out n, out minutes, out leaf, out palm);
        var go = new GameObject("Tree_" + fruit);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var t = go.AddComponent<FruitTree>();
        t.palm = palm;
        t.item = fruit;
        t.n = n;
        t.regrowTime = minutes * 60f;
        t.timer = UIKit.WorldTag(parent, pos + new Vector3(palm ? 0.45f : 0, palm ? 3.5f : 3.25f, 0), out t.timerRoot);
        t.timerRoot.gameObject.SetActive(false);
        t.model = Models.Make("tree", palm ? Models.Palm(seed) : Models.Tree(seed, true, leaf), Mats.Canopy, go.transform).transform;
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
                p = Models.TreeSurface(seed, true, dir) + dir * 0.03f;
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
