using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The kennel on the home island: stand in its ring to buy a pet with emeralds, or to pick which one comes along.
/// </summary>
public class Kennel : MonoBehaviour
{
    public Vector3 ringPos;
    Transform ring; Material ringFill; float hover; bool wasInside;

    public static Kennel Create(Transform parent, Vector3 pos)
    {
        var go = Models.Make("Kennel", Models.Kennel, Mats.Toon, parent);
        go.transform.position = pos;
        var k = go.AddComponent<Kennel>();
        k.ringPos = pos + new Vector3(0, 0, -1.55f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = k.ringPos + Vector3.up * 0.035f;
        k.ring = ringGo.transform;
        k.ringFill = new Material(Mats.Flat);
        k.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, k.ringFill, ringGo.transform, false);
        return k;
    }

    void Update()
    {
        var g = Game.I;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, Time.deltaTime * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && GameEvents.Panel(this, inside)) wasInside = inside;
    }
}

/// <summary>
/// A pet that goes about with the farmer (0 the dog, 1 the cat). It stays close; when something is waiting in a nest,
/// on a stand or on a shelf nearby and the backpack has room, it runs over, takes what it can carry and brings it
/// back. The cat also runs for the emeralds and horseshoes that lie about.
/// </summary>
public class Pet : MonoBehaviour
{
    public int kind;
    /// <summary>What it has fetched so far (for the test bot).</summary>
    public int fetched;
    Transform body, wingL, wingR;       // (the wings: only a pet that flies has them)
    float aloft;
    readonly List<Item> load = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int pi, state;                      // 0 with the farmer, 1 running to something, 2 bringing it back, 3 running for a pickup
    float think, hop, repath;
    Producer src; GemPickup gem;
    static Material[] mats;

    public bool FindsGems => Balance.PetFindsGems(kind);
    float Speed => Balance.PetSpeed[kind];

    /// <summary>The pet that is out with the farmer, -1 for none.</summary>
    public static int Out => Save.D.pets.Contains(Save.D.pet) ? Save.D.pet : -1;
    /// <summary>What the pet that is out adds to the farmer's walking speed and to every sale (1 = nothing).</summary>
    public static float WalkMul => Out >= 0 ? 1f + Balance.PetWalkBonus[Out] : 1f;
    public static float PriceMul => Out >= 0 ? 1f + Balance.PetPriceBonus[Out] : 1f;

    public static bool Owned(int kind) { return Save.D.pets.Contains(kind); }
    /// <summary>Buys a pet with emeralds and takes it along. False if it is owned already or too dear.</summary>
    public static bool Buy(int kind)
    {
        if (Owned(kind) || Balance.PetPack(kind) != null) return false;       // (a pet sold as a pack is bought through the store)
        if (Balance.PetCostsCoins(kind) ? !Game.I.Spend(Cur.Coin, Balance.PetCost[kind]) : !Game.I.SpendGems(Balance.PetCost[kind])) return false;
        Save.D.pets.Add(kind); Save.D.pet = kind; Save.Dirty();
        Game.I.world.SyncPet(true);
        return true;
    }
    /// <summary>Takes this pet along, or leaves it at the kennel (-1).</summary>
    public static void Choose(int kind)
    {
        if (kind >= 0 && !Owned(kind)) return;
        Save.D.pet = kind; Save.Dirty();
        Game.I.world.SyncPet(true);
    }

    public static Pet Create(Transform parent, int kind, Vector3 pos)
    {
        var go = new GameObject("Pet" + kind);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var p = go.AddComponent<Pet>();
        p.kind = kind;
        if (mats == null) mats = new Material[Balance.PetCost.Length];
        if (mats[kind] == null) mats[kind] = Mats.Char(Color.white, 0.014f);
        p.body = Models.Make("body", Models.PetBody(kind), mats[kind], go.transform).transform;
        bool flies = Balance.PetFlies(kind);
        Models.Make("bits", Models.PetBits(kind, flies), Mats.Toon, p.body);
        if (flies)
        {
            p.wingR = Models.Make("wingR", Models.PetWing, Mats.Toon, p.body).transform; p.wingR.localPosition = new Vector3(0.13f, 0.46f, -0.02f);
            p.wingL = Models.Make("wingL", Models.PetWing, Mats.Toon, p.body).transform; p.wingL.localPosition = new Vector3(-0.13f, 0.46f, -0.02f); p.wingL.localScale = new Vector3(-1, 1, 1);
        }
        return p;
    }

    bool Go(Vector3 to) { pi = 0; return Game.I.world.island.FindPath(transform.position, to, path); }

    /// <summary>Runs along the path. True when it is at the end.</summary>
    bool Follow(float dt, float speed)
    {
        if (pi >= path.Count) return true;
        Vector3 to = path[pi]; to.y = 0;
        Vector3 pos = transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = speed * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; pi++; }
        else { d /= dist; pos += d * step; transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-14f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        transform.position = pos;
        return pi >= path.Count;
    }

    void Update()
    {
        var g = Game.I; var pl = g.player; var w = g.world;
        float dt = Time.deltaTime;
        Vector3 pos = transform.position, ppos = pl.transform.position;
        float toPlayer = new Vector2(ppos.x - pos.x, ppos.z - pos.z).magnitude;
        bool moving = false;
        think -= dt; repath -= dt;
        switch (state)
        {
            case 0:
                // stay by the farmer's side
                if (toPlayer > 1.7f)
                {
                    if (repath <= 0 || pi >= path.Count) { repath = 0.35f; if (!Go(ppos)) { transform.position = ppos; break; } }
                    Follow(dt, Speed * (toPlayer > 5f ? 1.5f : 1f)); moving = true;
                }
                if (toPlayer > 16f) { transform.position = ppos + new Vector3(0.8f, 0, -0.6f); path.Clear(); }      // left far behind (a bridge away, a ride): catch up at once
                if (think > 0 || g.state != Game.State.Playing) break;
                think = 0.6f;
                // an emerald or a horseshoe lying about (the cat)
                if (FindsGems)
                {
                    GemPickup best = null; float bd = Balance.PetReach * 1.6f;
                    foreach (var gp in w.gems) { if (gp == null) continue; float d = (gp.transform.position - ppos).magnitude; if (d < bd) { bd = d; best = gp; } }
                    if (best != null && Go(best.transform.position)) { gem = best; state = 3; break; }
                }
                // something waiting on a nest, a stand or a shelf near the farmer
                if (load.Count == 0 && pl.inv.Free >= 1 && pl.riding == null)
                {
                    Producer pick = null; float bd = Balance.PetReach;
                    foreach (var p in w.producers)
                    {
                        if (p == null || p.Count == 0) continue;
                        float d = (p.center - ppos).magnitude;
                        if (d < bd) { bd = d; pick = p; }
                    }
                    if (pick != null && Go(pick.center + new Vector3(0, 0, -0.7f))) { src = pick; state = 1; }
                }
                break;
            case 1:
                moving = true;
                if (src == null || src.Count == 0) { state = 0; break; }
                if (!Follow(dt, Speed * 1.25f)) break;
                Item it; Vector3 from;
                int room = Mathf.Min(Balance.PetCarry[kind], pl.inv.Free);
                while (load.Count < room && src.Take(out it, out from)) load.Add(it);
                Sfx.Pop(1.3f);
                state = load.Count > 0 ? 2 : 0; repath = 0;
                break;
            case 2:
                moving = true;
                if (repath <= 0 || pi >= path.Count) { repath = 0.3f; Go(ppos); }
                Follow(dt, Speed * 1.25f);
                if (toPlayer > 1.6f) break;
                // hand it over: into the backpack while there is room
                while (load.Count > 0 && pl.inv.HasSpace)
                {
                    Item give = load[load.Count - 1]; load.RemoveAt(load.Count - 1);
                    fetched++;
                    pl.inv.pending++;
                    Fx.Fly(Models.ItemMesh(give), Mats.Toon, transform.position + Vector3.up * 0.5f, () => pl.stack.TopWorld, 0.28f, 1.1f, 1.1f, () => { pl.inv.pending--; pl.inv.Add(give); Sfx.Pop(1.2f); }, load.Count * 0.07f);
                }
                if (load.Count == 0) { state = 0; think = 0.8f; }
                break;
            case 3:
                moving = true;
                if (gem == null) { state = 0; break; }
                if (Follow(dt, Speed * 1.3f)) { if (gem != null) gem.Collect(transform.position); gem = null; state = 0; think = 0.5f; }
                break;
        }
        if (wingR != null)
        {
            // it flies: up at shoulder height, leaning into its flight, its wings beating (slower while it hovers)
            hop += dt * (moving ? 30f : 19f);
            aloft = Mathf.MoveTowards(aloft, 1f, dt * 1.6f);
            body.localPosition = new Vector3(0, Tw.OutCubic(aloft) * (1.12f + Mathf.Sin(Time.time * 3.1f) * 0.07f), 0);
            body.localRotation = Quaternion.Euler(moving ? 26f : 4f, moving ? 0f : Mathf.Sin(Time.time * 1.4f) * 12f, 0);
            float beat = Mathf.Sin(hop) * (moving ? 52f : 38f);
            wingR.localRotation = Quaternion.Euler(0, 0, 14f + beat); wingL.localRotation = Quaternion.Euler(0, 0, -14f - beat);
            return;
        }
        // a little bounce while it runs, a wag while it waits
        if (moving) { hop += dt * 18f; body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(hop)) * 0.08f, 0); body.localRotation = Quaternion.Euler(Mathf.Sin(hop * 2f) * 5f, 0, 0); }
        else { body.localPosition = Vector3.zero; body.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 9f) * 5f, 0); }
    }
}
