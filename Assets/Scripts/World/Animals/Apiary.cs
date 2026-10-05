using System.Collections.Generic;
using UnityEngine;

/// <summary>A few bees circling the hives.</summary>
public class Bees : MonoBehaviour
{
    Transform[] bees; Vector3 center; float[] ph;
    public static Bees Create(Transform parent, Vector3 center, int n)
    {
        var go = new GameObject("Bees");
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<Bees>();
        b.center = center; b.bees = new Transform[n]; b.ph = new float[n];
        for (int i = 0; i < n; i++) { b.bees[i] = Models.Make("bee", Models.Bee, Mats.Toon, go.transform, false).transform; b.ph[i] = Random.value * 20f; }
        return b;
    }
    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < bees.Length; i++)
        {
            float a = t * (1.1f + i * 0.17f) + ph[i];
            Vector3 p = center + new Vector3(Mathf.Cos(a) * (1.2f + 0.5f * Mathf.Sin(a * 0.37f + i)), 0.9f + 0.3f * Mathf.Sin(a * 1.7f + i), Mathf.Sin(a * 0.83f) * 0.7f);
            Vector3 d = p - bees[i].position;
            if (d.sqrMagnitude > 1e-6f) bees[i].rotation = Quaternion.LookRotation(d);
            bees[i].position = p;
        }
    }
}

/// <summary>A beehive fills with honey over time; a jar floats above it when it can be harvested.</summary>
public class Hive : MonoBehaviour
{
    public const float FillTime = Balance.HiveFillTime;
    public const int Yield = Balance.HiveYield;
    public bool ready;
    float t;
    Transform jar;

    public static Hive Create(Transform parent, Vector3 pos, int seed)
    {
        var go = Models.Make("Hive", Models.Hive(seed), Mats.Toon, parent);
        go.transform.position = pos;
        var h = go.AddComponent<Hive>();
        h.jar = Models.Make("ready", Models.ItemMesh(Item.Honey), Mats.Toon, parent, false).transform;
        h.jar.localScale = Vector3.zero;
        h.t = Random.Range(FillTime * 0.4f, FillTime * 0.9f);
        return h;
    }

    public bool Near(Vector3 p) { p -= transform.position; p.y = 0; return p.magnitude < 1.5f; }

    /// <summary>Empties the hive. Returns how many jars came out (0 if it was not ready).</summary>
    public int Take()
    {
        if (!ready) return 0;
        ready = false; t = 0;
        Tw.Punch(transform, 0.12f, 0.3f);
        Fx.Bits(transform.position + Vector3.up * 0.8f, Mats.Hex(0xFFD24A), 8, 2.2f, 0.1f);
        return Yield;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!ready) { t += dt; if (t >= FillTime) ready = true; }
        float s = Mathf.MoveTowards(jar.localScale.x, ready ? 1.3f : 0f, dt * 6f);
        jar.localScale = Vector3.one * s;
        jar.position = transform.position + new Vector3(0, 1.45f + Mathf.Sin(Time.time * 3f + transform.position.x) * 0.07f, 0);
        jar.rotation = Quaternion.Euler(0, Time.time * 60f, 0);
    }
}

/// <summary>The hives of one island: harvested by hand with the action button, or by a hired beekeeper who fills the honey table.</summary>
public class Apiary : MonoBehaviour
{
    public const int KeeperCost = Balance.BeekeeperCost;
    public readonly List<Hive> hives = new List<Hive>();
    public Producer table;
    public Vector3 ringPos;
    Transform ring; Material ringFill; float hover; bool wasInside;
    Character keeper; int kState; float kTimer; Hive kHive; int kCarry;
    // trip to the barn: when the honey table is full the beekeeper carries the jars to the storage
    StackView kStack; int kPi;
    readonly List<Item> kLoad = new List<Item>();
    readonly List<Vector3> kPath = new List<Vector3>();

    public static Apiary Create(Transform parent, Producer table, Vector3 ringPos)
    {
        var go = new GameObject("Apiary");
        go.transform.SetParent(parent, false);
        var a = go.AddComponent<Apiary>();
        a.table = table; a.ringPos = ringPos;
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        a.ring = ringGo.transform;
        a.ringFill = new Material(Mats.Flat);
        a.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, a.ringFill, ringGo.transform, false);
        return a;
    }

    public void Hire() { Save.D.beekeeper = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (!Save.D.beekeeper || keeper != null) return;
        keeper = Character.Create("Beekeeper", new Look("", "", 0xFFF6E0, 0xF2C94C, 0x4B2C16, 0, 1), 0.92f);
        keeper.transform.SetParent(transform, false);
        keeper.transform.position = Rest;
        kStack = keeper.back.gameObject.AddComponent<StackView>();
        if (fx) { Tw.Pop(keeper.transform, 0.92f, 0.45f); Fx.Confetti(Rest + Vector3.up, 24); Sfx.Hire(); }
    }

    Vector3 Rest => table.center + new Vector3(0, 0, -0.75f);

    /// <summary>The player harvests a hive by hand: jars fly into the backpack.</summary>
    public void Harvest(Hive h, Player pl)
    {
        if (!pl.inv.HasSpace) { pl.SayFull(); return; }
        int n = Mathf.Min(h.Take(), pl.inv.Free);
        if (n <= 0) return;
        pl.ch.workT = 0.4f;
        Sfx.Pop(1.1f);
        Vector3 from = h.transform.position + Vector3.up * 0.9f;
        for (int i = 0; i < n; i++)
        {
            GameEvents.Produced(Item.Honey);
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(Item.Honey), Mats.Toon, from, () => pl.stack.TopWorld, 0.32f, 1.2f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(Item.Honey); Sfx.Pop(1.2f); }, i * 0.1f);
        }
    }

    bool MoveKeeper(Vector3 to, float dt)
    {
        Vector3 pos = keeper.transform.position;
        Vector3 d = to - pos; d.y = 0;
        float dist = d.magnitude, step = 2.3f * dt;
        if (dist <= step) { keeper.transform.position = new Vector3(to.x, 0, to.z); return true; }
        d /= dist;
        keeper.transform.position = pos + d * step;
        keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt));
        return false;
    }

    bool KeeperGo(Vector3 to) { kPi = 0; return Game.I.world.island.FindPath(keeper.transform.position, to, kPath); }

    bool KeeperFollow(float dt)
    {
        if (kPi >= kPath.Count) return true;
        Vector3 to = kPath[kPi]; to.y = 0;
        Vector3 pos = keeper.transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = 2.5f * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; kPi++; }
        else { d /= dist; pos += d * step; keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        keeper.transform.position = pos;
        return kPi >= kPath.Count;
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

        if (keeper == null) return;
        keeper.move01 = Mathf.MoveTowards(keeper.move01, (kState == 1 || kState == 3 || kState == 4 || kState == 6) ? 0.6f : 0f, dt * 6f);
        kTimer -= dt;
        switch (kState)
        {
            case 0:     // wait by the table for a full hive
                if (kTimer > 0) break;
                kTimer = 0.6f;
                if (table.Full)
                {
                    // the table is full: load everything up and take it to the barn storage
                    var barn = g.world.barn;
                    if (barn == null || Barn.Full || !KeeperGo(barn.dropPos)) break;
                    Item it; Vector3 from;
                    while (table.Take(out it, out from)) kLoad.Add(it);
                    kStack.Sync(kLoad);
                    keeper.workT = 0.3f;
                    kState = 4;
                    break;
                }
                foreach (var h in hives) if (h.ready) { kHive = h; kState = 1; break; }
                break;
            case 1:     // walk to the front of the hive
                if (!kHive.ready) { kState = kCarry > 0 ? 3 : 0; break; }
                if (MoveKeeper(kHive.transform.position + new Vector3(0, 0, -0.85f), dt)) { kState = 2; kTimer = 1.6f; }
                break;
            case 2:     // work on it
                keeper.workT = 0.2f;
                keeper.transform.rotation = Quaternion.Slerp(keeper.transform.rotation, Quaternion.LookRotation(Vector3.forward), 1 - Mathf.Exp(-10f * dt));
                if (kTimer > 0) break;
                kCarry += kHive.Take();
                kHive = null;
                foreach (var h in hives) if (h.ready) { kHive = h; break; }
                kState = kHive != null ? 1 : 3;
                break;
            case 3:     // carry the jars to the table
                if (!MoveKeeper(Rest, dt)) break;
                while (kCarry > 0 && table.Push()) kCarry--;
                kCarry = 0;
                Sfx.Pop(1.3f);
                kState = 0; kTimer = 0.5f;
                break;
            case 4:     // walk to the barn
                if (KeeperFollow(dt)) { kState = 5; kTimer = 0f; }
                break;
            case 5:     // put the jars into the storage one by one
                if (kTimer > 0) break;
                if (kLoad.Count == 0) { kState = KeeperGo(Rest) ? 6 : 0; break; }
                if (Barn.Full) { kTimer = 1f; break; }
                Item jar = kLoad[kLoad.Count - 1];
                kLoad.RemoveAt(kLoad.Count - 1);
                kStack.Sync(kLoad);
                g.world.barn.Deposit(jar);
                Fx.Fly(Models.ItemMesh(jar), Mats.Toon, kStack.TopWorld, () => g.world.barn.BinTop, 0.26f, 0.9f, 1f, null);
                kTimer = 0.07f;
                break;
            case 6:     // and back to the hives
                if (KeeperFollow(dt)) { kState = 0; kTimer = 0.3f; }
                break;
        }
    }
}
