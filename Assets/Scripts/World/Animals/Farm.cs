using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A farm with one ring and one panel: the duck & goose farm (kind 0) or the fish farm (kind 1; its panel opens at
/// the ring of the fishing pier, where the rod is also cast).
/// Goods pile up in nests / the fish crate for you to pick up by hand; a hired farm hand carries them to the barn.
/// </summary>
public class Farm : MonoBehaviour
{
    public const int MaxSalmon = Balance.SalmonMax;
    public int kind;
    public Vector3 ringPos, home;
    public readonly List<Producer> sources = new List<Producer>();
    public readonly List<Pen> pens = new List<Pen>();
    public Producer crate;
    public Rect pool;
    Carrier worker;
    Transform ring; Material ringFill; float hover, splashT; bool wasInside;

    public bool Hired => kind == 0 ? Save.D.fowlWorker : Save.D.fishWorker;
    public int WorkerCost => kind == 0 ? Balance.FowlWorkerCost : Balance.FishWorkerCost;
    public static int SalmonCost => Balance.SalmonCost(Save.D.salmon);
    public static float SalmonTime => Balance.SalmonTime(Save.D.salmon) / Boosts.ProductionMul;

    /// <param name="ownRing">False when the ring is already there (the fish farm's panel opens at the fishing pier's ring).</param>
    public static Farm Create(Transform parent, int kind, Vector3 ringPos, Vector3 home, bool ownRing = true)
    {
        var go = new GameObject(kind == 0 ? "FowlFarm" : "FishFarm");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<Farm>();
        f.kind = kind; f.ringPos = ringPos; f.home = home;
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        f.ring = ringGo.transform;
        ringGo.SetActive(ownRing);
        f.ringFill = new Material(Mats.Flat);
        f.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, f.ringFill, ringGo.transform, false);
        return f;
    }

    public void Hire() { if (kind == 0) Save.D.fowlWorker = true; else Save.D.fishWorker = true; Save.Dirty(); Sync(true); }

    public void Sync(bool fx)
    {
        if (crate != null) { crate.interval = SalmonTime; crate.cap = Balance.SalmonCrateCap(Save.D.salmon); }
        if (Hired && worker == null)
            worker = Carrier.Create(transform, home, sources, kind == 0 ? new Look("", "", 0x7BD957, 0x8A5A34, 0x4B2C16, 0, 0) : new Look("", "", 0xFFB830, 0x2B4FA8, 0x2B2B38, 8, 3), fx);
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

        // fish jumping in the pool
        if (kind == 1)
        {
            splashT -= dt;
            if (splashT <= 0)
            {
                splashT = Random.Range(0.8f, 2.4f) / Mathf.Max(1, Save.D.salmon);
                Fx.Water(new Vector3(Random.Range(pool.xMin, pool.xMax), Island.WaterY - 0.4f, Random.Range(pool.yMin, pool.yMax)), 5);
            }
        }
    }
}
