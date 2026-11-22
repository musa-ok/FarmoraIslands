using System.Collections.Generic;
using UnityEngine;

/// <summary>Hired farm hand: empties the farm's nests / crates and carries the goods to the barn storage; with
/// nothing to carry he walks about the place. The bee garden's keeper is one too: his source is the comb rack (tree).</summary>
public class Carrier : MonoBehaviour
{
    static int Cap => Balance.CarrierCap + Balance.CarryPerLevel * Save.D.carryLvl;
    const float Speed = Balance.CarrierSpeed;
    public List<Producer> sources;
    public BeeTree tree;            // the beekeeper's: the rack of honeycombs beside the bee tree
    public Vector3 home;
    Character ch; StackView stack;
    readonly List<Item> carry = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int pi, state;                  // 0 idle at home, 1 to a source, 2 loading, 3 to the barn, 4 unloading, 5 back home, 6 strolling about
    float strollT;
    /// <summary>A hand sets out as soon as a nest, crate or shelf holds this many (or is full).</summary>
    const int TripMin = 3;
    float timer;
    Producer src;

    public static Carrier Create(Transform parent, Vector3 home, List<Producer> sources, Look look, bool fx)
    {
        var ch = Character.Create("Carrier", look, 0.92f);
        ch.transform.SetParent(parent, false);
        ch.transform.position = home;
        var c = ch.gameObject.AddComponent<Carrier>();
        c.ch = ch; c.home = home; c.sources = sources;
        c.stack = ch.back.gameObject.AddComponent<StackView>();
        if (fx) { Tw.Pop(ch.transform, 0.92f, 0.45f); Fx.Confetti(home + Vector3.up, 24); Sfx.Hire(); }
        return c;
    }

    bool Go(Vector3 to) { pi = 0; return Game.I.world.island.FindPath(transform.position, to, path); }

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

    Producer FullOne()
    {
        foreach (var p in sources) if (p.Full) return p;
        return null;
    }

    Producer Fullest(int min)
    {
        Producer best = null;
        foreach (var p in sources) if (p.Count >= min && (best == null || p.Count > best.Count)) best = p;
        return best;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var barn = Game.I.world.barn;
        ch.move01 = Mathf.MoveTowards(ch.move01, (state == 1 || state == 3 || state == 5) ? 0.7f : state == 6 ? 0.45f : 0f, dt * 6f);
        timer -= dt;
        switch (state)
        {
            case 0:
                if (timer > 0) break;
                timer = 0.8f;
                // a trip starts once a nest / crate / shelf is full, or holds a few things already
                src = FullOne() ?? Fullest(TripMin);
                if (src != null && barn != null && !Barn.Full && Go(src.center + new Vector3(0, 0, -0.7f))) { state = 1; break; }
                if (tree != null && tree.ReadyForTrip(TripMin) && barn != null && !Barn.Full && Go(tree.PickPos)) { state = 1; break; }
                // nothing to carry yet: look after the place instead of standing still
                strollT -= 0.8f;
                if (strollT <= 0)
                {
                    strollT = Random.Range(2.5f, 5f);
                    Vector3 spot = sources.Count > 0 && Random.value < 0.6f ? sources[Random.Range(0, sources.Count)].center + new Vector3(Random.Range(-0.9f, 0.9f), 0, -0.8f) : home + new Vector3(Random.Range(-1.2f, 1.2f), 0, Random.Range(-1.0f, 1.0f));
                    if (Game.I.world.island.CanStand(spot.x, spot.z, 0.3f) && Go(spot)) state = 6;
                }
                break;
            case 6:
                if (Follow(dt)) { state = 0; timer = Random.Range(1.2f, 2.5f); ch.workT = 0.5f; }
                break;
            case 1:
                if (Follow(dt)) { state = 2; timer = 0.1f; }
                break;
            case 2:
                if (timer > 0) break;
                Item it; Vector3 from;
                if (src == null && tree != null)
                {
                    // the beekeeper at the rack: one comb at a time
                    if (carry.Count < Cap && tree.TakeComb(out from)) { carry.Add(Item.Honeycomb); stack.Sync(carry); ch.workT = 0.2f; timer = 0.12f; break; }
                    if (barn != null && Go(barn.dropPos)) state = 3; else { state = 0; timer = 2f; }
                    break;
                }
                if (carry.Count < Cap && src.Take(out it, out from))
                {
                    carry.Add(it); stack.Sync(carry); ch.workT = 0.2f;
                    timer = 0.12f;
                    break;
                }
                src = carry.Count < Cap ? Fullest(1) : null;
                if (src != null && Go(src.center + new Vector3(0, 0, -0.7f))) { state = 1; break; }
                if (barn != null && Go(barn.dropPos)) state = 3; else { state = 0; timer = 2f; }
                break;
            case 3:
                if (Follow(dt)) { state = 4; timer = 0f; }
                break;
            case 4:
                if (timer > 0) break;
                if (carry.Count == 0) { state = Go(home) ? 5 : 0; break; }
                if (Barn.Full) { timer = 1f; break; }
                Item drop = carry[carry.Count - 1];
                carry.RemoveAt(carry.Count - 1);
                stack.Sync(carry);
                barn.Deposit(drop);
                Fx.Fly(Models.ItemMesh(drop), Mats.Toon, stack.TopWorld, () => barn.BinTop, 0.26f, 0.9f, 1f, null);
                timer = 0.07f;
                break;
            case 5:
                if (Follow(dt)) { state = 0; timer = 0.5f; }
                break;
        }
    }
}

/// <summary>Lets a staff character carry a full shelf to the barn storage and walk back to his post.</summary>
public class Hauler
{
    readonly Character ch; readonly StackView stack; readonly Vector3 home;
    readonly List<Item> load = new List<Item>();
    readonly List<Vector3> path = new List<Vector3>();
    int state, pi; float timer;

    public bool Busy => state != 0;

    public Hauler(Character ch, Vector3 home)
    {
        this.ch = ch; this.home = home;
        stack = ch.back.gameObject.AddComponent<StackView>();
    }

    bool Go(Vector3 to) { pi = 0; return Game.I.world.island.FindPath(ch.transform.position, to, path); }

    /// <summary>Starts a trip if the shelf is full and the barn storage has room.</summary>
    public bool TryStart(Producer shelf)
    {
        var barn = Game.I.world.barn;
        if (state != 0 || !shelf.Full || barn == null || Barn.Full || !Go(barn.dropPos)) return false;
        Item it; Vector3 from;
        while (load.Count < 14 && shelf.Take(out it, out from)) load.Add(it);
        stack.Sync(load);
        state = 1;
        return true;
    }

    bool Follow(float dt)
    {
        if (pi >= path.Count) return true;
        Vector3 to = path[pi]; to.y = 0;
        Vector3 pos = ch.transform.position;
        Vector3 d = to - new Vector3(pos.x, 0, pos.z);
        float dist = d.magnitude, step = 2.5f * dt;
        if (dist <= step) { pos.x = to.x; pos.z = to.z; pi++; }
        else { d /= dist; pos += d * step; ch.transform.rotation = Quaternion.Slerp(ch.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt)); }
        pos.y = Game.I.world.GroundY(pos);
        ch.transform.position = pos;
        return pi >= path.Count;
    }

    public void Tick(float dt)
    {
        var barn = Game.I.world.barn;
        ch.move01 = Mathf.MoveTowards(ch.move01, state == 2 ? 0f : 0.65f, dt * 6f);
        timer -= dt;
        switch (state)
        {
            case 1:
                if (Follow(dt)) { state = 2; timer = 0; }
                break;
            case 2:
                if (timer > 0) break;
                if (load.Count == 0) { state = Go(home) ? 3 : 0; break; }
                if (Barn.Full) { timer = 1f; break; }
                Item it = load[load.Count - 1];
                load.RemoveAt(load.Count - 1);
                stack.Sync(load);
                barn.Deposit(it);
                Fx.Fly(Models.ItemMesh(it), Mats.Toon, stack.TopWorld, () => barn.BinTop, 0.26f, 0.9f, 1f, null);
                timer = 0.07f;
                break;
            case 3:
                if (Follow(dt)) state = 0;
                break;
        }
    }
}
