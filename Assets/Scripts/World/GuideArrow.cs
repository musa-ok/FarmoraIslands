using System.Collections.Generic;
using UnityEngine;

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

        // a destination chosen on the world map comes first
        if (wantedPad != null)
        {
            wantedT -= 0.4f;
            Pad wp = w.PadFor(wantedPad);
            if (wp == null || wantedT <= 0 || !Tutorial.PadAllowed(wantedPad)) wantedPad = null;
            else { Set(wp.Pos, 1.3f); hint = string.Format(Loc.T("hint_buy"), wp.title); return; }
        }
        // standing on a field that needs hands: explain the button, no arrow needed
        Field on = pl.OnField;
        if (on != null && on.phase != Field.Phase.Grow && !(on.phase == Field.Phase.Harvest && !pl.inv.HasSpace))
        {
            string step = on.phase == Field.Phase.Plant ? "seed" : on.phase == Field.Phase.Water ? "water" : "cut";
            hint = Loc.T((pl.toolOn ? "hint_walk_" : "hint_press_") + step);
            return;
        }

        // then the tutorial lesson, when it can be done right now
        if (Tutorial.Guide(this)) return;

        // hands full (or nothing left to pick): go and sell
        Market m = w.NearestMarket(pp);
        if (m != null && pl.inv.SellableCount > 0 && (!pl.inv.HasSpace || pl.inv.SellableCount >= pl.inv.Cap * 0.6f || !anyRipe)) { Set(m.sellPos, 1.5f); hint = Loc.T("hint_sell"); return; }

        // a field with nothing growing at all
        if (plantF != null && plantF.empty == plantF.cells.Length) { Set(plantF.center, 1.2f); hint = Loc.T("hint_go_field"); return; }

        // the barn storage is filling up
        if (w.barn != null && pl.inv.HasSpace && (Barn.Full || Barn.Count >= 12)) { Set(w.barn.storePos, 2.9f); hint = Loc.T("hint_storage"); return; }

        // an affordable purchase
        Pad best = null;
        foreach (var p in w.pads) if (p.Affordable && Tutorial.PadAllowed(p.id) && (best == null || p.cost < best.cost)) best = p;
        if (best != null) { Set(best.Pos, 1.3f); hint = string.Format(Loc.T("hint_buy"), best.title); return; }

        // farm work
        if (anyRipe && pl.inv.HasSpace) { Set(ripeF.center, 1.7f); hint = Loc.T("hint_go_cut"); return; }
        if (waterF != null) { Set(waterF.center, 1.2f); hint = Loc.T("hint_go_water"); return; }
        if (plantF != null) { Set(plantF.center, 1.2f); hint = Loc.T("hint_go_field"); return; }
        foreach (var t in w.trees) if (t.ripe && pl.inv.HasSpace) { Set(t.transform.position, 3.5f); hint = Loc.T("hint_tree"); return; }
        if (anyGrowing) hint = Loc.T("hint_wait");
    }

    void Set(Vector3 p, float top) { target = p; topOffset = top; has = true; }

    /// <summary>Points at a place with a line of advice (used by the tutorial).</summary>
    public void Point(Vector3 p, float top, string text) { Set(p, top); hint = text; }
    /// <summary>Advice without a place to go (the thing to press is on the HUD).</summary>
    public void Say(string text) { has = false; hint = text; }

    string wantedPad; float wantedT;
    /// <summary>The player chose "go" on the world map: lead there until it is bought (or two minutes pass).</summary>
    public void LeadTo(string padId) { wantedPad = padId; wantedT = 120f; think = 0; }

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
