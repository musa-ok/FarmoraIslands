using System.Collections.Generic;
using UnityEngine;

/// <summary>Big wheat field. It grows back on its own and can only be harvested by the tractor.</summary>
public class WheatField : MonoBehaviour
{
    public const float GrowTime = 40f, Cell = 0.8f;
    public const int MaxLvl = 2;
    public static int Rows => 8 + 2 * Mathf.Clamp(Save.D.wheatLvl, 0, MaxLvl);       // the field spans the island; each purchase adds land and two rows to the south
    public static int ExpandCost => new[] { 2000, 3600 }[Mathf.Clamp(Save.D.wheatLvl, 0, 1)];
    public Rect area;
    Vector3[] pos; float[] t; Transform[] plants; MeshFilter[] mf; bool[] gold;
    public int ripe;
    int nx, nz, rows;
    bool On(int i) { return i / nx >= nz - rows; }
    Transform ground; Material soil;

    public static WheatField Create(Transform parent, Rect area)
    {
        var go = new GameObject("WheatField");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<WheatField>();
        f.area = area;
        Vector3 center = new Vector3(area.center.x, 0, area.center.y);
        go.transform.position = center;
        int nx = Mathf.FloorToInt(area.width / Cell + 0.01f), nz = Mathf.FloorToInt(area.height / Cell + 0.01f);
        f.nx = nx; f.nz = nz;
        // darker soil than the other fields so the golden wheat stands out
        f.soil = new Material(Mats.ToonSh);
        f.soil.SetColor("_Tint", Mats.Hex(0xB07A52));
        int n = nx * nz;
        f.pos = new Vector3[n]; f.t = new float[n]; f.plants = new Transform[n]; f.mf = new MeshFilter[n]; f.gold = new bool[n];
        float x0 = -(nx - 1) * Cell * 0.5f, z0 = -(nz - 1) * Cell * 0.5f;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * nx + i;
                f.pos[k] = center + new Vector3(x0 + i * Cell, 0, z0 + j * Cell);
                var p = Models.Make("wheat", Models.WheatPlant(false), Mats.Plant, go.transform, false);
                p.transform.position = f.pos[k] + new Vector3(Random.Range(-0.08f, 0.08f), 0.03f, Random.Range(-0.08f, 0.08f));
                p.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                f.plants[k] = p.transform; f.mf[k] = p.GetComponent<MeshFilter>();
                f.t[k] = Random.Range(0.3f, 0.9f);
            }
        f.SetLevel(false);
        return f;
    }

    /// <summary>Shows as many rows as have been bought (counted from the north edge) and rebuilds the tilled ground under them.</summary>
    public void SetLevel(bool fx)
    {
        rows = Mathf.Min(nz, Rows);
        if (ground != null) Destroy(ground.gameObject);
        ground = Models.Make("base", Models.FieldBase(nx * Cell, rows * Cell, nx, rows, Cell), soil, transform, false).transform;
        ground.position = new Vector3(area.center.x, 0, area.yMax - rows * Cell * 0.5f);
        for (int i = 0; i < plants.Length; i++)
        {
            bool on = On(i);
            if (plants[i].gameObject.activeSelf != on) { plants[i].gameObject.SetActive(on); if (on) t[i] = 0.05f; }
        }
        if (fx) { Fx.Confetti(ground.position + Vector3.up, 30); Sfx.Unlock(); }
    }

    public void ForceRipe() { for (int i = 0; i < t.Length; i++) t[i] = 1f; }

    /// <summary>Cuts up to max ripe plants within r of p; returns how many.</summary>
    public int Harvest(Vector3 p, float r, int max)
    {
        int n = 0;
        for (int i = 0; i < pos.Length && n < max; i++)
        {
            if (t[i] < 1f || !On(i)) continue;
            float dx = pos[i].x - p.x, dz = pos[i].z - p.z;
            if (dx * dx + dz * dz > r * r) continue;
            t[i] = 0; gold[i] = false;
            mf[i].sharedMesh = Models.WheatPlant(false);
            Fx.Bits(pos[i] + Vector3.up * 0.4f, Mats.Hex(0xF7CE46), 3, 2.2f, 0.09f);
            n++;
        }
        return n;
    }

    void Update()
    {
        float dt = Time.deltaTime * (Game.I != null && Game.I.raining ? 2f : 1f);
        int r = 0;
        for (int i = 0; i < t.Length; i++)
        {
            if (!On(i)) continue;
            if (t[i] < 1f)
            {
                t[i] = Mathf.Min(1f, t[i] + dt / GrowTime);
                if (t[i] >= 1f && !gold[i]) { gold[i] = true; mf[i].sharedMesh = Models.WheatPlant(true); }
            }
            else { r++; if (!gold[i]) { gold[i] = true; mf[i].sharedMesh = Models.WheatPlant(true); } }
            float s = Mathf.Lerp(0.3f, 1.6f, t[i]);
            plants[i].localScale = new Vector3(s, s, s);
        }
        ripe = r;
    }
}

/// <summary>Drivable tractor. It stays on the wheat island, mows ripe wheat it drives over and unloads at the silo.</summary>
public class Tractor : MonoBehaviour
{
    public const int MaxLvl = 4;
    public static int Cap => 60 + 20 * Save.D.tractorLvl;
    public static float Speed => 5.2f * (1f + 0.08f * Save.D.tractorLvl);
    public static float Reach => 1.25f + 0.1f * Save.D.tractorLvl;
    public static int UpgradeCost => Mathf.RoundToInt(1200f * Mathf.Pow(1.8f, Save.D.tractorLvl) / 10f) * 10;
    public bool driven;
    public int load;
    public Rect zone;
    public WheatField field;
    public Silo silo;
    Transform reel;
    readonly List<GameObject> bales = new List<GameObject>();
    float cutT, unloadT, fullT;
    Vector3 last;
    Player rider;

    public static Tractor Create(Transform parent, Vector3 pos, Rect zone, WheatField field, Silo silo)
    {
        var go = Models.Make("Tractor", Models.TractorBody, Mats.Toon, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, 90, 0);
        var t = go.AddComponent<Tractor>();
        t.zone = zone; t.field = field; t.silo = silo;
        t.reel = Models.Make("reel", Models.TractorReel, Mats.Toon, go.transform).transform;
        t.reel.localPosition = new Vector3(0, 0.5f, 1.55f);
        t.last = pos;
        return t;
    }

    public bool Near(Vector3 p) { p -= transform.position; p.y = 0; return p.magnitude < 2.0f; }

    public void Mount(Player pl)
    {
        driven = true; rider = pl;
        pl.riding = this;
        pl.transform.SetPositionAndRotation(transform.position, transform.rotation);
        Sfx.Hire();
        Fx.Dust(transform.position, 6, 0.4f);
    }

    public void Dismount()
    {
        if (rider == null) return;
        var w = Game.I.world;
        Vector3 p = transform.position;
        Vector3[] tries = { transform.right * 1.4f, -transform.right * 1.4f, -transform.forward * 1.6f, transform.forward * 2.2f };
        Vector3 spot = p;
        foreach (var o in tries) { Vector3 c = p + o; if (w.island.CanStand(c.x, c.z)) { spot = c; break; } }
        rider.riding = null;
        rider.ch.seat = Vector3.zero;
        rider.transform.position = new Vector3(spot.x, 0, spot.z);
        rider = null; driven = false;
        Sfx.Tap();
    }

    /// <summary>Keeps the tractor inside its island.</summary>
    public Vector3 Clamp(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, zone.xMin + 1.0f, zone.xMax - 1.0f);
        p.z = Mathf.Clamp(p.z, zone.yMin + 1.0f, zone.yMax - 1.0f);
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (driven && rider != null)
        {
            transform.SetPositionAndRotation(rider.transform.position, rider.transform.rotation);
            float speed = (transform.position - last).magnitude / Mathf.Max(dt, 1e-4f);
            last = transform.position;
            reel.Rotate(-speed * 80f * dt - 60f * dt, 0, 0, Space.Self);
            if (speed > 0.5f && Random.value < dt * 8f) Fx.Dust(transform.position - transform.forward * 0.9f, 1, 0.35f);

            // mow whatever ripe wheat is under the header
            fullT -= dt;
            if (load < Cap)
            {
                int n = field.Harvest(transform.position + transform.forward * 1.45f, Reach, Cap - load);
                if (n > 0)
                {
                    load += n;
                    Game.I.rig.Shake(0.02f);
                    cutT -= dt; if (cutT <= 0) { cutT = 0.12f; Sfx.Cut(); }
                    SyncBales();
                }
            }
            else if (fullT <= 0 && field.ripe > 0) { fullT = 2.5f; Fx.Float(transform.position + Vector3.up * 2.4f, Loc.T("tractor_full"), Mats.Hex(0xFF5A5A), 0.8f); }

            // tip the load into the silo when parked beside it
            unloadT -= dt;
            Vector3 d = silo.transform.position - transform.position; d.y = 0;
            if (load > 0 && d.magnitude < 3.0f && unloadT <= 0)
            {
                if (Silo.Count >= Silo.Cap) { if (fullT <= 0) { fullT = 2.5f; Fx.Float(silo.transform.position + Vector3.up * 3.4f, Loc.T("silo_full"), Mats.Hex(0xFF5A5A), 0.8f); } }
                else
                {
                    unloadT = 0.035f; load--;
                    silo.Add(1);
                    Fx.Fly(Models.ItemMesh(Item.Wheat), Mats.Toon, transform.position + Vector3.up * 1.0f - transform.forward * 0.5f, () => silo.transform.position + Vector3.up * 2.4f, 0.3f, 1.2f, 1.1f, null);
                    if (load % 4 == 0) Sfx.Pop(1.2f);
                    SyncBales();
                }
            }
        }
    }

    void SyncBales()
    {
        int want = Mathf.Min(12, Mathf.CeilToInt(load / 5f));
        while (bales.Count > want) { Destroy(bales[bales.Count - 1]); bales.RemoveAt(bales.Count - 1); }
        for (int i = bales.Count; i < want; i++)
        {
            var g = Models.Make("bale", Models.ItemMesh(Item.Wheat), Mats.Toon, transform, false);
            g.transform.localPosition = new Vector3((i % 3 - 1) * 0.26f, 0.84f + (i / 6) * 0.2f, -0.86f - ((i / 3) % 2) * 0.24f);
            g.transform.localRotation = Quaternion.Euler(0, 90 + (i * 37) % 40, 0);
            g.transform.localScale = Vector3.one * 1.25f;
            bales.Add(g);
        }
    }
}

/// <summary>Grain silo: the tractor fills it, the player (on foot) takes wheat from it.</summary>
public class Silo : MonoBehaviour
{
    public const int MaxLvl = 4;
    public static int Cap => 200 + 100 * Save.D.siloLvl;
    public static int UpgradeCost => Mathf.RoundToInt(800f * Mathf.Pow(1.8f, Save.D.siloLvl) / 10f) * 10;
    public static int Count => Save.D.silo;
    public Vector3 ringPos;
    UnityEngine.UI.Text label; Transform labelRoot;
    float pickT, hover; int shown = -1, shownCap = -1;
    Transform ring; Material ringFill; bool wasInside;

    public static Silo Create(Transform parent, Vector3 pos)
    {
        var go = Models.Make("Silo", Models.Silo, Mats.Toon, parent);
        go.transform.position = pos;
        var s = go.AddComponent<Silo>();
        s.label = UIKit.WorldTag(parent, pos + new Vector3(0, 3.7f, 0), out s.labelRoot);
        // ring that opens the tractor / silo upgrade panel
        s.ringPos = pos + new Vector3(-0.75f, 0, -2.0f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = s.ringPos + Vector3.up * 0.035f;
        s.ring = ringGo.transform;
        s.ringFill = new Material(Mats.Flat);
        s.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, s.ringFill, ringGo.transform, false);
        return s;
    }

    public void Add(int n) { Save.D.silo = Mathf.Min(Cap, Save.D.silo + n); Save.Dirty(); }

    void Update()
    {
        var g = Game.I; var pl = g.player;
        if (Count != shown || Cap != shownCap) { shown = Count; shownCap = Cap; label.text = Count + "/" + Cap; label.color = Count >= Cap ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink; }
        if (g.rig != null) labelRoot.rotation = g.rig.cam.transform.rotation;
        Vector3 rd = pl.transform.position - ringPos; rd.y = 0;
        bool inside = g.state == Game.State.Playing && pl.riding == null && rd.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, Time.deltaTime * 6f);
        float rs = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(rs, 1, rs);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; g.hud.ShowWheatFarm(inside); }
        pickT -= Time.deltaTime;
        if (pl.riding != null || g.state != Game.State.Playing || Count <= 0 || pickT > 0) return;
        Vector3 d = pl.transform.position - transform.position; d.y = 0;
        if (d.magnitude > 2.1f) return;
        if (!pl.inv.HasSpace) { pl.SayFull(); pickT = 0.5f; return; }
        pickT = 0.045f;
        Save.D.silo--; Save.Dirty();
        pl.inv.pending++;
        Fx.Fly(Models.ItemMesh(Item.Wheat), Mats.Toon, transform.position + Vector3.up * 1.2f, () => pl.stack.TopWorld, 0.28f, 1.1f, 1.15f, () => { pl.inv.pending--; pl.inv.Add(Item.Wheat); Sfx.Pop(1.2f); });
    }
}

/// <summary>
/// Bakery: stand in the ring to hand over wheat and to open its panel. The oven bakes bread
/// (three sheaves a loaf); upgrading it bakes faster. A hired helper carries a full shelf to the barn storage.
/// </summary>
public class Bakery : MonoBehaviour
{
    public const int Need = 3, MaxLvl = 2, WorkerCost = 2000;
    public static int UpgradeCost => Save.D.bakeryLvl == 0 ? 2500 : 6000;
    public static float BakeTime => 3f / (1f + 0.5f * Save.D.bakeryLvl);

    public Vector3 ringPos, chimney;
    public Producer shelf;
    Transform ring; Material ringFill; float hover, giveT, bakeT, smokeT;
    UnityEngine.UI.Text wheatT; Transform barRoot; int shownW = -1;
    bool wasInside;
    Carrier helper;

    public static Bakery Create(Transform parent, Vector3 pos, Vector3 ringPos, Producer shelf)
    {
        var go = Models.Make("Bakery", Models.Bakery, Mats.Toon, parent);
        go.transform.position = pos;
        var b = go.AddComponent<Bakery>();
        b.ringPos = ringPos; b.shelf = shelf;
        b.chimney = pos + new Vector3(0.85f, 3.3f, 0.3f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        b.ring = ringGo.transform;
        b.ringFill = new Material(Mats.Flat);
        b.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, b.ringFill, ringGo.transform, false);
        // stock sign above the roof: how much wheat is waiting inside
        var cvGo = new GameObject("stock");
        cvGo.transform.SetParent(parent, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace; cv.sortingOrder = 5;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(500, 140);
        rt.localScale = Vector3.one * 0.0052f;
        rt.position = pos + new Vector3(-0.2f, 3.75f, 0);
        b.barRoot = rt;
        var bg = UIKit.Panel("bg", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 112), UIKit.Cream, 56);
        UIKit.Icon("w", bg.transform, Icons.Of(Item.Wheat), new Vector2(-82, 0), 92);
        b.wheatT = UIKit.Label("wt", bg.transform, "0", 66, UIKit.Ink, TextAnchor.MiddleLeft, new Vector2(60, 2), new Vector2(160, 100));
        b.Sync(false);
        return b;
    }

    public void Hire() { Save.D.bakeryWorker = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (Save.D.bakeryWorker && helper == null)
            helper = Carrier.Create(transform.parent, ringPos + new Vector3(1.3f, 0, 0.3f), new List<Producer> { shelf }, new Look("", "", 0xFFFFFF, 0x8A5A34, 0x4B2C16, 4, 0), fx);
    }

    void Update()
    {
        var g = Game.I; var pl = g.player;
        float dt = Time.deltaTime;
        Vector3 d = pl.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 1.0f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; g.hud.ShowBakery(inside); }
        if (g.rig != null) barRoot.rotation = g.rig.cam.transform.rotation;
        if (Save.D.bakeryWheat != shownW)
        {
            shownW = Save.D.bakeryWheat; wheatT.text = shownW.ToString();
            wheatT.color = shownW < Need ? new Color32(0xE8, 0x38, 0x3C, 255) : (Color)UIKit.Ink;
        }

        // standing in the ring hands over wheat from the backpack
        giveT -= dt;
        if (inside && giveT <= 0 && pl.inv.Remove(Item.Wheat))
        {
            giveT = 0.05f;
            Fx.Fly(Models.ItemMesh(Item.Wheat), Mats.Toon, pl.stack.TopWorld, () => transform.position + new Vector3(0.55f, 0.7f, -1.2f), 0.26f, 1.0f, 1.1f, () => { Save.D.bakeryWheat++; Save.Dirty(); });
        }

        if (Save.D.bakeryWheat >= Need && !shelf.Full)
        {
            bakeT += dt;
            smokeT -= dt;
            if (smokeT <= 0) { smokeT = 0.18f; Fx.Dust(chimney, 1, 0.5f); }
            if (bakeT >= BakeTime)
            {
                bakeT = 0;
                Save.D.bakeryWheat -= Need; Save.Dirty();
                shelf.Push(Item.Bread);
                Sfx.Pop(0.9f);
            }
        }
    }
}
