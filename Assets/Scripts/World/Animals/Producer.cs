using System.Collections.Generic;
using UnityEngine;

/// <summary>A little stock of items waiting to be picked up (eggs in a nest, milk cans on a stand, baked goods on a shelf).</summary>
public class Producer : MonoBehaviour
{
    public Item item;
    public float interval = 6f;      // seconds per item; <= 0 means it only fills through Push()
    public int cap;
    public Vector3[] slots;
    public Vector3 center;
    readonly List<GameObject> ready = new List<GameObject>();
    readonly List<Item> kinds = new List<Item>();
    float t, pickT;

    public int Count => ready.Count;
    public bool Full => ready.Count >= Mathf.Min(cap, slots.Length);

    public static Producer Create(Transform parent, Item item, float interval, Vector3 center, Vector3[] slots, int cap)
    {
        var go = new GameObject("Producer_" + item);
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<Producer>();
        p.item = item; p.interval = interval; p.center = center; p.slots = slots; p.cap = cap;
        return p;
    }

    public void Fill() { while (!Full) Push(); }

    /// <summary>Removes the top item (used by farm hands). False when empty.</summary>
    public bool Take(out Item it, out Vector3 from)
    {
        it = item; from = center;
        if (ready.Count == 0) return false;
        int last = ready.Count - 1;
        it = kinds[last]; from = ready[last].transform.position;
        Pool.Release(ready[last]);
        ready.RemoveAt(last); kinds.RemoveAt(last);
        return true;
    }
    public bool Push() { return Push(item); }

    public bool Push(Item it)
    {
        if (Full) return false;
        var go = Pool.Get("item", Models.ItemMesh(it), Mats.Toon, transform);
        go.transform.position = slots[ready.Count] + Vector3.up * 0.12f;
        Tw.Pop(go.transform, 1.25f, 0.35f);
        ready.Add(go); kinds.Add(it);
        GameEvents.Produced(it);
        return true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (interval > 0 && !Full)
        {
            t += dt;
            if (t >= interval) { t = 0; Push(); Sfx.Pop(1.4f); }
        }
        pickT -= dt;
        var pl = Game.I.player;
        if (ready.Count > 0 && pickT <= 0 && Game.I.state == Game.State.Playing && pl.riding == null)
        {
            Vector3 d = pl.transform.position - center; d.y = 0;
            if (d.magnitude < 1.5f)
            {
                if (!pl.inv.HasSpace) { pl.SayFull(); return; }
                pickT = 0.09f;
                int last = ready.Count - 1;
                GameObject go = ready[last];
                Item it = kinds[last];
                ready.RemoveAt(last); kinds.RemoveAt(last);
                Vector3 from = go.transform.position;
                Pool.Release(go);
                pl.inv.pending++;
                Fx.Fly(Models.ItemMesh(it), Mats.Toon, from, () => pl.stack.TopWorld, 0.3f, 1.2f, 1.2f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); });
            }
        }
    }
}
