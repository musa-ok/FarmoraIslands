using System.Collections.Generic;
using UnityEngine;

/// <summary>Cow paddock: buy cows, upgrade the milking machine, hire a milker who fits the machine for you.</summary>
public class CowPen : MonoBehaviour
{
    public const int MaxCows = Balance.CowMax, MaxMachine = Balance.MachineMaxLevel, MilkerCost = Balance.MilkerCost;
    // machineLvl 0 = no machine yet (hand milking only); 1..3 once bought and upgraded
    public static float Refill => Balance.CowRefill(Save.D.machineLvl) / Boosts.ProductionMul;
    public const int HandYield = Balance.HandMilkYield;
    public static bool HasMachine => Save.D.machineLvl > 0;
    public static float MilkTime => Balance.MachineMilkTime(Save.D.machineLvl);
    public const int Yield = Balance.MachineMilkYield;      // one can per milking; a better machine milks faster and the cows refill sooner
    public static int CowCost => Balance.CowCost(Save.D.cows);
    public static int MachineCost => Balance.MachineCost[Mathf.Min(Save.D.machineLvl, Balance.MachineCost.Length - 1)];

    public readonly List<Cow> cows = new List<Cow>();
    public Producer stand;
    public Vector3 ringPos, origin, machinePos, restPos;
    float spacing = 2.4f;            // how far apart the cows stand
    Transform ring; Material ringFill; float hover; bool wasInside;
    Character milker; GameObject machine;
    Hauler hauler;
    static Material cowMat;

    // milker state: 0 looking, 1 walking to a cow, 2 fitting the unit, 3 walking back
    int mState; float mTimer; Cow mCow; Vector3 mTarget;

    public static CowPen Create(Transform parent, Vector3 origin, Producer stand, Vector3 ringPos, Vector3 machinePos, float spacing = 2.4f)
    {
        var go = new GameObject("CowPen");
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<CowPen>();
        p.origin = origin; p.stand = stand; p.ringPos = ringPos; p.machinePos = machinePos; p.spacing = spacing;
        p.restPos = stand.center + new Vector3(-1.4f, 0, 0.1f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, go.transform, false);
        ringGo.transform.position = ringPos + Vector3.up * 0.035f;
        p.ring = ringGo.transform;
        p.ringFill = new Material(Mats.Flat);
        p.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, p.ringFill, ringGo.transform, false);
        p.Sync(false);
        return p;
    }

    public void Sync(bool fx)
    {
        if (cowMat == null) cowMat = Mats.Char(Color.white, 0.02f);
        while (cows.Count < Mathf.Min(Save.D.cows, MaxCows))
        {
            Vector3 pos = origin + new Vector3((cows.Count - 1) * spacing, 0, 0);
            cows.Add(Cow.Create(transform, pos, cowMat, stand, fx));
            Game.I.world.AddObstacle(pos.x, pos.z, 0.75f);
        }
        if (Save.D.milker && milker == null)
        {
            milker = Character.Create("Milker", new Look("", "", 0xFFFFFF, 0x4AA8F5, 0x7A4A24, 4, 0), 0.92f);
            milker.transform.SetParent(transform, false);
            milker.transform.position = restPos;
            hauler = new Hauler(milker, restPos);
            if (fx) { Tw.Pop(milker.transform, 0.92f, 0.45f); Fx.Confetti(restPos + Vector3.up, 24); Sfx.Hire(); }
        }
        if (HasMachine && machine == null)
        {
            machine = Models.Make("MilkMachine", Models.MilkMachine, Mats.Toon, transform);
            machine.transform.position = machinePos;
            Game.I.world.AddObstacle(machinePos.x, machinePos.z, 0.6f);
            if (fx) { Tw.Pop(machine.transform, 1f, 0.45f); Fx.Confetti(machinePos + Vector3.up, 24); Sfx.Unlock(); }
        }
        else if (fx && machine != null) Tw.Punch(machine.transform, 0.2f, 0.35f);
    }

    bool MoveMilker(Vector3 to, float dt)
    {
        Vector3 pos = milker.transform.position;
        Vector3 d = to - pos; d.y = 0;
        float dist = d.magnitude, step = 2.4f * dt;
        if (dist <= step) { milker.transform.position = new Vector3(to.x, 0, to.z); return true; }
        d /= dist;
        milker.transform.position = pos + d * step;
        milker.transform.rotation = Quaternion.Slerp(milker.transform.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-12f * dt));
        return false;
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
        if (inside != wasInside) { wasInside = inside; GameEvents.Panel(this, inside); }

        bool anyMilking = false; foreach (var c in cows) if (c.milking) anyMilking = true;
        float k = anyMilking ? Mathf.Sin(Time.time * 12f) * 0.02f : 0f;
        if (machine != null && machine.transform.localScale.x > 0.9f) machine.transform.localScale = new Vector3(1 + k, 1 - k, 1 + k);

        if (milker == null) return;
        if (hauler.Busy) { hauler.Tick(dt); return; }      // on the way to the barn with a full stand of milk
        milker.move01 = Mathf.MoveTowards(milker.move01, (mState == 1 || mState == 3) ? 0.6f : 0f, dt * 6f);
        switch (mState)
        {
            case 0:
                mTimer -= dt;
                if (mTimer > 0) break;
                mTimer = 0.5f;
                if (hauler.TryStart(stand)) break;
                foreach (var c in cows) if (c.ready && !c.milking) { mCow = c; mTarget = c.transform.position + new Vector3(0.4f, 0, 1.2f); mState = 1; break; }
                break;
            case 1:
                if (mCow == null || !mCow.ready || mCow.milking) { mState = 3; break; }
                if (MoveMilker(mTarget, dt)) { mState = 2; mTimer = 0.6f; }
                break;
            case 2:
                mTimer -= dt;
                milker.workT = 0.2f;
                milker.transform.rotation = Quaternion.Slerp(milker.transform.rotation, Quaternion.LookRotation(Vector3.back), 1 - Mathf.Exp(-10f * dt));
                if (mTimer <= 0) { if (mCow != null) mCow.Attach(); mState = 0; mTimer = 0.4f; bool more = false; foreach (var c in cows) if (c.ready && !c.milking) more = true; if (!more) mState = 3; }
                break;
            case 3:
                if (MoveMilker(restPos, dt)) { mState = 0; mTimer = 0.5f; }
                break;
        }
    }
}
