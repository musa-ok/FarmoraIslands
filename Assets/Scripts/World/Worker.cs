using System.Collections.Generic;
using UnityEngine;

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
                if (Follow(dt)) { state = 2; timer = Balance.WorkerActTime(Save.D.workerLvl[index]); ch.workT = timer; }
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
                            GameEvents.Harvested(crop, 1, false);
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
