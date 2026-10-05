using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Barn: standing in its ring opens the barn panel (hire / upgrade workers, upgrade storage).
/// Beside it is the storage bin: workers drop the harvest there and the player picks it up.
/// </summary>
public class Barn : MonoBehaviour
{
    public static Item[] Crops => Models.CropItems;
    // by CropItems: carrot, strawberry, cotton, lavender, pineapple, watermelon, grape, chili, potato (rising in the order the fields open)
    public static readonly int[] Costs = { 200, 600, 2000, 1400, 3200, 4800, 4000, 5600, 900 };
    public static readonly uint[] Colors = { 0xFF8A2A, 0xF2304A, 0x4AA8F5, 0x9B6BF2, 0xF2B21C, 0x2FB86A, 0x7B3FD6, 0xE8281E, 0xC9A26B };

    /// <summary>Workers wear their crop colour; the chosen worker costume adds hat, accessory and trousers.</summary>
    public static Look WorkerLook(int i)
    {
        var l = new Look("", "", Colors[i], 0x4A5568, 0x4B2C16, -1, 0);
        int c = Save.D.workerCostume;
        if (c >= 0 && c < Character.WorkerOutfits.Length) { var o = Character.WorkerOutfits[c]; l.hat = o.hat; l.acc = o.acc; l.pants = o.pants; l.hair = o.hair; }
        return l;
    }
    public const int MaxWorkerLvl = 5, MaxStoreLvl = 8;

    public Vector3 hirePos, door, storePos, dropPos;
    public MeshFilter bin;
    int binLvl = -1;
    Transform ring;
    Material ringFill;
    float hover, pickT, fullT;
    Transform blades;
    bool wasInside;
    readonly List<GameObject> shown = new List<GameObject>();
    UnityEngine.UI.Text label;
    Transform labelRoot;
    int shownCount = -1, shownCap = -1;

    static readonly int[] Caps = { 60, 120, 220, 380, 650, 1100, 1900, 3200, 5000 };
    public static int CapAt(int lvl) { return Caps[Mathf.Clamp(lvl, 0, Caps.Length - 1)]; }
    public static int Cap => CapAt(Save.D.storeLvl);
    public static int Count => Save.D.store.Count;
    public static bool Full => Count >= Cap;
    public static int StoreUpgradeCost => Mathf.RoundToInt(80f * Mathf.Pow(1.9f, Save.D.storeLvl) / 10f) * 10;
    public static int WorkerUpgradeCost(int i) { return Mathf.RoundToInt(Costs[i] * 0.8f * (Save.D.workerLvl[i] + 1) / 10f) * 10; }
    public static float WorkerSpeed(int i) { return 2.4f * (1f + 0.18f * Save.D.workerLvl[i]); }
    public static int WorkerCap(int i) { return 8 + 3 * Save.D.workerLvl[i]; }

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
        while (shown.Count > want) { Destroy(shown[shown.Count - 1]); shown.RemoveAt(shown.Count - 1); }
        for (int i = shown.Count; i < want; i++)
        {
            Item it = (Item)Save.D.store[Mathf.Min(i, n - 1)];
            var go = Models.Make("stored", Models.ItemMesh(it), Mats.Toon, transform.parent);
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
            g.hud.ShowHire(inside);
        }
        if (g.rig != null) labelRoot.rotation = g.rig.cam.transform.rotation;
        blades.localRotation = Quaternion.Euler(0, 0, Time.time * (g.raining ? 110f : 38f));

        // the player empties the bin into the backpack by standing next to it
        pickT -= dt; fullT -= dt;
        Vector3 sd = pl.transform.position - storePos; sd.y = 0;
        if (g.state == Game.State.Playing && Count > 0 && pickT <= 0 && sd.magnitude < 1.9f)
        {
            if (!pl.inv.HasSpace) { pl.SayFull(); pickT = 0.5f; return; }
            pickT = Count > 20 ? 0.04f : 0.07f;
            Item it = (Item)Save.D.store[Count - 1];
            Save.D.store.RemoveAt(Count - 1);
            Save.Dirty();
            Refresh();
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, BinTop, () => pl.stack.TopWorld, 0.28f, 1.1f, 1.15f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); });
        }
    }
}

/// <summary>Hired hand: plants, waters and harvests one crop, and carries the harvest to the barn storage.</summary>
public class Worker : MonoBehaviour
{
    public Item crop;
    public int index;
    public Factory factory;         // set for the worker of a factory island: the harvest goes there instead of the barn
    bool toBarn;                    // this trip of a factory worker goes to the barn storage (factory full, or carrying bottles)

    Character ch;
    StackView stack;
    readonly List<Item> carry = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int pi;
    int state;                      // 0 think, 1 walk to cell, 2 act, 3 walk to storage, 4 unloading, 5 waiting (storage full)
    float timer;
    Field jobField;
    Field.Cell job;

    float Speed => Barn.WorkerSpeed(index);
    int Cap => Barn.WorkerCap(index);

    public static Worker Create(Transform parent, int index, Vector3 pos)
    {
        var ch = Character.Create("Worker" + index, Barn.WorkerLook(index), 0.92f);
        ch.transform.SetParent(parent, false);
        ch.transform.position = pos;
        var w = ch.gameObject.AddComponent<Worker>();
        w.ch = ch;
        w.index = index;
        w.crop = Barn.Crops[index];
        w.stack = ch.back.gameObject.AddComponent<StackView>();
        w.timer = 0.6f;
        return w;
    }

    public void Redress() { ch.Dress(Barn.WorkerLook(index)); }

    void Release()
    {
        if (job != null && job.reservedBy == this) job.reservedBy = null;
        job = null; jobField = null;
    }

    bool Go(Vector3 to)
    {
        pi = 0;
        return Game.I.world.island.FindPath(transform.position, to, path);
    }

    static bool Workable(Field.Cell c) { return c.state == Field.Ripe || c.state == Field.Dry || (c.state == Field.Empty && c.cool <= 0); }

    void Think()
    {
        var world = Game.I.world;
        bool canCarry = carry.Count < Cap;
        Field bestF = null; Field.Cell best = null;
        bool anyRipe = false;
        // cut what is ripe first, then water, then plant
        int[] order = { Field.Ripe, Field.Dry, Field.Empty };
        for (int pass = 0; pass < order.Length && best == null; pass++)
        {
            float bd = float.MaxValue;
            foreach (var f in world.fields)
            {
                if (f.crop != crop) continue;
                var c = f.Nearest(transform.position, order[pass], this);
                if (c == null) continue;
                if (pass == 0) { anyRipe = true; if (!canCarry) { c = null; continue; } }
                float d = (c.pos - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = c; bestF = f; }
            }
        }
        // factory island: once the drink shelf is full, the bottles are carried to the barn storage
        if (factory != null && carry.Count == 0 && factory.shelf.Full && world.barn != null && !Barn.Full && Go(world.barn.dropPos))
        {
            Item bottle; Vector3 from;
            while (carry.Count < 12 && factory.shelf.Take(out bottle, out from)) carry.Add(bottle);
            stack.Sync(carry);
            toBarn = true; state = 3;
            return;
        }
        // hands full, or nothing left to cut: take the load to the barn (or to this island's factory; if that is full, to the barn after all)
        if (carry.Count > 0 && (!canCarry || !anyRipe) && (factory != null || world.barn != null))
        {
            bool useBarn = factory == null || (factory.StockFull && world.barn != null && !Barn.Full);
            Vector3 drop = useBarn ? world.barn.dropPos : factory.dropPos;
            bool dropFull = useBarn ? Barn.Full : factory.StockFull;
            if (!dropFull) { if (Go(drop)) { toBarn = useBarn && factory != null; state = 3; return; } }
            else if (best == null || !canCarry && best.state == Field.Ripe)
            {
                // it is full and there is nothing else to do: wait beside it
                if ((transform.position - drop).sqrMagnitude > 4f && Go(drop)) { state = 3; return; }
                state = 5; timer = 1f; return;
            }
        }
        if (best != null)
        {
            Vector3 dir = transform.position - best.pos; dir.y = 0;
            Vector3 stand = best.pos + (dir.sqrMagnitude > 0.01f ? dir.normalized * 0.35f : Vector3.zero);
            if (Go(stand) || Go(best.pos))
            {
                job = best; jobField = bestF; best.reservedBy = this; state = 1;
                return;
            }
        }
        timer = 0.7f;
    }

    bool Follow(float dt)
    {
        if (pi >= path.Count) return true;
        Vector3 to = path[pi]; to.y = 0;
        Vector3 pos = transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = Speed * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; pi++; }
        else { d /= dist; pos += d * step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        transform.position = pos;
        return pi >= path.Count;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        ch.move01 = Mathf.MoveTowards(ch.move01, (state == 1 || state == 3) ? Mathf.Clamp01(Speed / 4.4f + 0.15f) : 0f, dt * 6f);
        switch (state)
        {
            case 0:
                timer -= dt;
                if (timer <= 0) Think();
                break;
            case 1:
                if (job == null || !Workable(job) || (job.state == Field.Ripe && carry.Count >= Cap)) { Release(); state = 0; timer = 0.05f; break; }
                if (Follow(dt)) { state = 2; timer = 0.3f / (1f + 0.12f * Save.D.workerLvl[index]); ch.workT = timer; }
                break;
            case 2:
                timer -= dt;
                if (job != null) { Vector3 look = job.pos - transform.position; look.y = 0; if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1 - Mathf.Exp(-14f * dt)); }
                if (timer <= 0)
                {
                    if (job != null)
                    {
                        if (job.state == Field.Ripe && carry.Count < Cap && jobField.Harvest(job))
                        {
                            carry.Add(crop); stack.Sync(carry);
                            Game.I.AddCropXp(crop, 1);
                            Fx.Bits(job.pos + Vector3.up * 0.4f, Mats.Hex(0x6BD653), 4);
                        }
                        else if (job.state == Field.Dry && jobField.Water(job)) Fx.Water(job.pos, 3);
                        else if (job.state == Field.Empty && jobField.Plant(job)) Fx.Dust(job.pos + Vector3.up * 0.1f, 2, 0.25f);
                    }
                    Release(); state = 0; timer = 0.02f;
                }
                break;
            case 3:
                if (Follow(dt)) { state = 4; timer = 0f; }
                break;
            case 4:
            {
                // hand items over one by one for as long as the storage has room
                var barn = Game.I.world.barn;
                timer -= dt;
                if (timer > 0) break;
                bool barnTrip = factory == null || toBarn;
                if (carry.Count == 0 || (barnTrip && barn == null)) { toBarn = false; state = 0; timer = 0.1f; break; }
                if (barnTrip ? Barn.Full : factory.StockFull) { state = 5; timer = 1f; break; }
                Item it = carry[carry.Count - 1];
                carry.RemoveAt(carry.Count - 1);
                stack.Sync(carry);
                Vector3 into = barnTrip ? barn.BinTop : factory.Hopper;
                if (barnTrip) barn.Deposit(it); else factory.Stock++;
                Fx.Fly(Models.ItemMesh(it), Mats.Toon, stack.TopWorld, () => into, 0.26f, 0.9f, 1f, null);
                timer = 0.07f;
                break;
            }
            case 5:
                timer -= dt;
                if (timer <= 0) { state = 0; timer = 0.01f; }
                break;
        }
    }
}

/// <summary>Collectable lying on the ground: a gem, or a lucky horseshoe worth a pile of coins.</summary>
public class GemPickup : MonoBehaviour
{
    public bool lucky;
    float t, sparkT;
    bool taken;
    Transform model;

    public static GemPickup Create(Transform parent, Vector3 pos, bool lucky)
    {
        var go = new GameObject(lucky ? "Horseshoe" : "Gem");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var g = go.AddComponent<GemPickup>();
        g.lucky = lucky;
        g.model = Models.Make("m", lucky ? Models.Horseshoe : Models.Gem, lucky ? Mats.Shiny : Mats.Gem, go.transform).transform;
        g.model.localScale = Vector3.one * (lucky ? 1.5f : 1.25f);
        Tw.Pop(go.transform, 1f, 0.4f);
        g.t = Random.value * 6f;
        return g;
    }

    void Update()
    {
        if (taken) return;
        float dt = Time.deltaTime;
        t += dt;
        model.localPosition = new Vector3(0, 0.3f + Mathf.Sin(t * 2.6f) * 0.06f, 0);
        model.localRotation = Quaternion.Euler(0, t * 90f, 0);
        sparkT -= dt;
        Color glint = lucky ? new Color(1f, 0.9f, 0.4f, 0.9f) : new Color(0.6f, 0.95f, 1f, 0.9f);
        if (sparkT <= 0) { sparkT = Random.Range(0.5f, 1.1f); Fx.Sparkle(transform.position + Vector3.up * 0.35f, glint, 1, 0.25f); }
        var g = Game.I;
        Vector3 d = g.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude < 0.85f && g.state == Game.State.Playing)
        {
            taken = true;
            g.world.gems.Remove(this);
            Vector3 from = model.position;
            Destroy(gameObject);
            if (lucky)
            {
                int amount = Mathf.Clamp(Mathf.RoundToInt(g.world.NextCoinCost() * 0.08f / 5f) * 5, 20, 600);
                for (int i = 0; i < 8; i++)
                    Fx.Fly(Models.Coin, Mats.Shiny, from, () => g.player.Chest, 0.35f, 1.5f, 0.9f, () => Sfx.Coin(), i * 0.04f);
                g.AddCoins(amount);
                Fx.Float(g.player.Chest + Vector3.up * 0.9f, "+" + amount, Mats.Hex(0xFFE04A), 1.2f);
                Fx.Confetti(from, 20);
            }
            else Fx.Fly(Models.Gem, Mats.Gem, from, () => g.player.Chest, 0.3f, 1.2f, 1.2f, () => { g.AddGems(1); Sfx.Gem(); Fx.Sparkle(g.player.Chest, new Color(0.6f, 0.95f, 1f, 1f), 8, 0.4f); });
        }
    }
}

/// <summary>The red chevron that shows where to go next.</summary>
public class GuideArrow : MonoBehaviour
{
    Transform model;
    float scale, think;
    Vector3 target;
    bool has;
    float topOffset = 1.6f;

    public static GuideArrow Create(Transform parent)
    {
        var go = new GameObject("GuideArrow");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<GuideArrow>();
        var mat = new Material(Mats.ToonSh);
        mat.SetColor("_RimColor", new Color(1, 1f, 0.8f, 0.4f));
        mat.SetColor("_Emission", new Color(0.12f, 0.07f, 0.0f, 1));
        a.model = Models.Make("m", Models.Arrow, mat, go.transform).transform;
        a.model.localScale = Vector3.zero;
        return a;
    }

    /// <summary>Short instruction for the tutorial banner; set together with the arrow target.</summary>
    public string hint = "";

    void Pick()
    {
        var g = Game.I; var w = g.world; var pl = g.player;
        has = false; hint = "";
        topOffset = 1.6f;
        Vector3 pp = pl.transform.position;

        bool anyRipe = false, anyGrowing = false;
        Field ripeF = null, plantF = null, waterF = null; float rd = float.MaxValue, pd = float.MaxValue, wd = float.MaxValue;
        foreach (var f in w.fields)
        {
            if (w.HasWorker(f.crop)) continue;     // fields with a worker look after themselves
            float d = (f.center - pp).sqrMagnitude;
            if (f.phase == Field.Phase.Harvest) { anyRipe = true; if (d < rd) { rd = d; ripeF = f; } }
            else if (f.phase == Field.Phase.Plant) { if (d < pd) { pd = d; plantF = f; } }
            else if (f.phase == Field.Phase.Water) { if (d < wd) { wd = d; waterF = f; } }
            else anyGrowing = true;
        }

        // standing on a field that needs hands: explain the button, no arrow needed
        Field on = pl.OnField;
        if (on != null && on.phase != Field.Phase.Grow && !(on.phase == Field.Phase.Harvest && !pl.inv.HasSpace))
        {
            string step = on.phase == Field.Phase.Plant ? "seed" : on.phase == Field.Phase.Water ? "water" : "cut";
            hint = Loc.T((pl.toolOn ? "hint_walk_" : "hint_press_") + step);
            return;
        }

        // hands full (or nothing left to pick): go and sell
        Market m = w.NearestMarket(pp);
        if (m != null && pl.inv.SellableCount > 0 && (!pl.inv.HasSpace || pl.inv.SellableCount >= pl.inv.Cap * 0.6f || !anyRipe)) { Set(m.sellPos, 1.5f); hint = Loc.T("hint_sell"); return; }

        // a field with nothing growing at all
        if (plantF != null && plantF.empty == plantF.cells.Length) { Set(plantF.center, 1.2f); hint = Loc.T("hint_go_field"); return; }

        // the barn storage is filling up
        if (w.barn != null && pl.inv.HasSpace && (Barn.Full || Barn.Count >= 12)) { Set(w.barn.storePos, 2.9f); hint = Loc.T("hint_storage"); return; }

        // an affordable purchase
        Pad best = null;
        foreach (var p in w.pads) if (p.Affordable && (best == null || p.cost < best.cost)) best = p;
        if (best != null) { Set(best.Pos, 1.3f); hint = string.Format(Loc.T("hint_buy"), best.title); return; }

        // farm work
        if (anyRipe && pl.inv.HasSpace) { Set(ripeF.center, 1.7f); hint = Loc.T("hint_go_cut"); return; }
        if (waterF != null) { Set(waterF.center, 1.2f); hint = Loc.T("hint_go_water"); return; }
        if (plantF != null) { Set(plantF.center, 1.2f); hint = Loc.T("hint_go_field"); return; }
        foreach (var t in w.trees) if (t.ripe && pl.inv.HasSpace) { Set(t.transform.position, 3.5f); hint = Loc.T("hint_tree"); return; }
        if (anyGrowing) hint = Loc.T("hint_wait");
    }

    void Set(Vector3 p, float top) { target = p; topOffset = top; has = true; }

    void Update()
    {
        float dt = Time.deltaTime;
        var g = Game.I;
        think -= dt;
        if (think <= 0) { think = 0.4f; Pick(); }
        bool show = has && g.state == Game.State.Playing;
        scale = Mathf.MoveTowards(scale, show ? 1 : 0, dt * 5f);
        model.localScale = Vector3.one * scale;
        if (scale <= 0.001f) return;

        Vector3 pp = g.player.transform.position;
        Vector3 to = target - pp; to.y = 0;
        float dist = to.magnitude;
        Vector3 wantPos; Quaternion wantRot;
        if (dist < 5.5f)
        {
            // hover above the goal, tip down
            wantPos = target + Vector3.up * (topOffset + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.35f);
            wantRot = Quaternion.Euler(-14f, Mathf.Sin(Time.time * 2.5f) * 25f, 0);
        }
        else
        {
            // lie flat beside the player, tip towards the goal
            Vector3 dir = to / dist;
            wantPos = pp + dir * (1.35f + Mathf.Sin(Time.time * 6f) * 0.12f) + Vector3.up * 0.25f;
            wantRot = Quaternion.LookRotation(Vector3.down, -dir);
        }
        float k = 1 - Mathf.Exp(-10f * dt);
        transform.position = Vector3.Lerp(transform.position, wantPos, scale < 0.2f ? 1f : k);
        transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, scale < 0.2f ? 1f : k);
    }
}
