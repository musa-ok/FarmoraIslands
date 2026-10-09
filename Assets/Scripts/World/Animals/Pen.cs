using System.Collections.Generic;
using UnityEngine;

/// <summary>Hen house, duck or goose house, sheep meadow: animals are bought one by one and each adds to what the pen makes.</summary>
public class Pen : MonoBehaviour
{
    public int kind;                 // 0 hens, 1 ducks, 2 geese, 3 sheep
    public bool ducks => kind == 1;
    public bool sheep => kind == Balance.Sheep;
    public Rect area;
    public Producer nest;
    public Vector3 ringPos;
    readonly List<Critter> animals = new List<Critter>();
    Transform ring; Material ringFill; float hover; bool wasInside;
    static Material henMat;
    public static Look ShepherdLook => new Look("", "", 0xFFF6E0, 0xF2C94C, 0x4B2C16, 0, 1);
    Carrier worker;
    /// <summary>The hens and the sheep have a hand of their own; ducks and geese share the farm's.</summary>
    public int WorkerCost => sheep ? Balance.ShepherdCost : Balance.HenWorkerCost;
    public bool Hired => kind == 0 ? Save.D.henWorker : sheep && Save.D.sheepWorker;
    public void HireWorker() { if (sheep) Save.D.sheepWorker = true; else Save.D.henWorker = true; Save.Dirty(); Sync(true); }

    public int Count => kind == 0 ? Save.D.chickens : kind == 1 ? Save.D.ducks : sheep ? Save.D.sheep : Save.D.geese;
    public int Max => Balance.PenMax[kind];
    public int BuyCost => Balance.PenBuyCost(kind, Count);
    public const int MaxFeed = Balance.FeedMaxLevel;
    public static int FeedCost => Balance.FeedCost[Mathf.Min(Save.D.feedLvl, Balance.FeedCost.Length - 1)];

    /// <summary>With ownRing the pen has its own ring and panel; otherwise a Farm shows it in its panel.</summary>
    public static Pen Create(Transform parent, int kind, Rect area, Producer nest, Vector3 ringPos, bool ownRing = true)
    {
        var go = new GameObject("Pen" + kind);
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<Pen>();
        p.kind = kind; p.area = area; p.nest = nest; p.ringPos = ringPos;
        if (ownRing)
        {
            var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
            ringGo.transform.position = ringPos + Vector3.up * 0.035f;
            p.ring = ringGo.transform;
            p.ringFill = new Material(Mats.Flat);
            p.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
            Models.Make("fill", Models.CircleFill, p.ringFill, ringGo.transform, false);
        }
        p.Sync(false);
        return p;
    }

    public void Buy()
    {
        if (kind == 0) Save.D.chickens++; else if (kind == 1) Save.D.ducks++; else if (sheep) Save.D.sheep++; else Save.D.geese++;
        Save.Dirty();
        Sync(true);
    }

    public void Sync(bool fx)
    {
        if (henMat == null) henMat = Mats.Char(Color.white, 0.014f);
        while (animals.Count < Count)
        {
            var c = Critter.Create(transform, area, kind, henMat);
            animals.Add(c);
            if (fx) { Tw.Pop(c.transform, 1f, 0.4f); Fx.Confetti(c.transform.position + Vector3.up * 0.5f, 16); Sfx.Hire(); }
        }
        if (ring != null && Hired && worker == null)
            worker = Carrier.Create(transform, ringPos + new Vector3(1.1f, 0, 0.2f), new List<Producer> { nest }, sheep ? ShepherdLook : new Look("", "", 0xF2554D, 0x8A5A34, 0x4B2C16, 0, 0), fx);
        nest.interval = Balance.PenInterval(kind, Count, Save.D.feedLvl) / Boosts.ProductionMul;
        nest.cap = Balance.NestCap(Count);
    }

    void Update()
    {
        if (ring == null) return;
        var g = Game.I;
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, Time.deltaTime * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside) { wasInside = inside; GameEvents.Panel(this, inside); }
    }
}
