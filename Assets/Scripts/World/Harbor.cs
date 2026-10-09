using UnityEngine;

/// <summary>
/// The harbour on the home island: a pier with a ring at its end and the cargo ship moored beyond it.
/// The ship's cargo list, its reward and its timetable are in Shipping; this is what is seen of it. A ship comes
/// in from the west along the shore, slows down and stops at the pier; when it is sent off (or its time is up) it
/// pulls away, turns out to sea and sails off to the south-east, with the loaded crates on its deck.
/// Standing in the ring opens the panel.
/// </summary>
public class Harbor : MonoBehaviour
{
    public Vector3 ringPos, berth;
    Transform ring, ship; Material ringFill; float hover, tick, wakeT; bool wasInside;
    readonly GameObject[] crates = new GameObject[Balance.ShipCrates];
    static readonly Vector3[] Deck = { new Vector3(-0.3f, 0.74f, -0.3f), new Vector3(0.35f, 0.74f, -0.3f), new Vector3(1.0f, 0.74f, -0.3f), new Vector3(0.0f, 0.74f, 0.32f), new Vector3(0.68f, 0.74f, 0.32f) };

    public enum Phase { Away, Arriving, Docked, Leaving }
    public Phase phase;
    float u;                    // how far through coming in or sailing off, 0..1
    long shownAt;               // which ship (by the time it came in) is the one being shown
    readonly bool[] aboard = new bool[Balance.ShipCrates];      // the crates on the deck of the ship being shown

    /// <summary>pos: where the pier leaves the shore; it runs len towards -Z and the ship lies across its end.</summary>
    public static Harbor Create(Transform parent, Vector3 pos, float len)
    {
        var go = Models.Make("Harbor", Models.Dock(len), Mats.Toon, parent);
        go.transform.position = pos;
        var h = go.AddComponent<Harbor>();
        h.ringPos = pos + new Vector3(0, 0.1f, -(len - 0.9f));
        h.berth = new Vector3(pos.x + 0.3f, Island.WaterY + 0.08f, pos.z - len - 1.25f);
        var ringGo = Models.Make("ring", Models.Circle, Mats.Flat, parent, false);
        ringGo.transform.position = h.ringPos + Vector3.up * 0.04f;
        h.ring = ringGo.transform;
        h.ringFill = new Material(Mats.Flat);
        h.ringFill.SetColor("_Tint", new Color(1, 1, 1, 0));
        Models.Make("fill", Models.CircleFill, h.ringFill, ringGo.transform, false);
        h.ship = Models.Make("Ship", Models.Ship, Mats.Toon, parent).transform;
        for (int i = 0; i < h.crates.Length; i++)
        {
            h.crates[i] = Models.Make("crate" + i, Models.CargoCrate, Mats.Toon, h.ship, false);
            h.crates[i].transform.localPosition = Deck[i];
            h.crates[i].transform.localRotation = Quaternion.Euler(0, i * 23, 0);
            h.crates[i].SetActive(false);
        }
        bool fresh = Save.D.shipAt <= 0;            // the harbour was just built: its first ship is seen coming in
        Shipping.Tick();
        h.shownAt = Save.D.shipAt;
        h.phase = !Shipping.Docked ? Phase.Away : fresh ? Phase.Arriving : Phase.Docked;
        h.u = 0;
        h.Place();
        return h;
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    /// <summary>Puts the ship where its phase says, and shows the crates that are aboard.</summary>
    void Place()
    {
        ship.gameObject.SetActive(phase != Phase.Away);
        Vector3 off = Vector3.zero; float yaw = 0f;
        if (phase == Phase.Arriving) { float k = 1f - u; off = new Vector3(-30f * k * k, 0, 0); }                           // from the west, slowing down
        else if (phase == Phase.Leaving) { float k = u * u; off = new Vector3(20f * k, 0, -18f * k * Smooth(u * 1.6f)); yaw = 42f * Smooth(u * 1.8f); }   // out to the south-east
        float sway = phase == Phase.Docked ? 1f : 1.6f;
        ship.position = berth + off + new Vector3(0, Mathf.Sin(Time.time * 1.3f) * 0.035f * sway, 0);
        ship.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 1.2f * sway, yaw, Mathf.Sin(Time.time * 0.9f) * 1.5f * sway);
        // the deck: a ship that is leaving keeps what it was given; one that comes in is empty until it is loaded
        if (phase == Phase.Docked) for (int i = 0; i < aboard.Length; i++) aboard[i] = Save.D.shipAt == shownAt && i < Shipping.Crates.Count && Shipping.Crates[i].done;
        else if (phase == Phase.Arriving) for (int i = 0; i < aboard.Length; i++) aboard[i] = false;
        for (int i = 0; i < crates.Length; i++)
            if (crates[i].activeSelf != aboard[i]) { crates[i].SetActive(aboard[i]); if (aboard[i]) Tw.Pop(crates[i].transform, 1f, 0.35f); }
    }

    void Update()
    {
        var g = Game.I;
        float dt = Time.deltaTime;
        tick -= dt;
        if (tick <= 0)
        {
            tick = 1f;
            Shipping.Tick();
            if (Shipping.LastPartial > 0) { GameEvents.Toast(string.Format(Loc.T("ship_partial"), Loc.Num(Shipping.LastPartial))); Shipping.LastPartial = 0; }
        }
        // what should be seen: the ship that is in now, or none
        bool here = Shipping.Docked;
        switch (phase)
        {
            case Phase.Docked:
                if (!here || Save.D.shipAt != shownAt) { phase = Phase.Leaving; u = 0; Sfx.Splash(); }
                break;
            case Phase.Leaving:
                u += dt / Balance.ShipSailSeconds;
                if (u >= 1f) { phase = Phase.Away; u = 0; }
                break;
            case Phase.Away:
                if (here) { phase = Phase.Arriving; u = 0; shownAt = Save.D.shipAt; }
                break;
            case Phase.Arriving:
                u += dt / Balance.ShipSailSeconds;
                if (u >= 1f) { phase = Phase.Docked; u = 0; Sfx.Splash(); if (g.state == Game.State.Playing) GameEvents.Toast(Loc.T("ship_in")); }
                break;
        }
        Place();
        // spray at the bow while it moves
        if (phase == Phase.Arriving || phase == Phase.Leaving)
        {
            wakeT -= dt;
            if (wakeT <= 0) { wakeT = 0.18f; Fx.Water(ship.position + ship.rotation * new Vector3(2.3f, 0.1f, 0) , 2); Fx.Water(ship.position + ship.rotation * new Vector3(-2.2f, 0.1f, 0), 2); }
        }
        Vector3 d = g.player.transform.position - ringPos; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < 0.95f;
        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float s = 1f + hover * 0.12f + Mathf.Sin(Time.time * 3f) * 0.02f;
        ring.localScale = new Vector3(s, 1, s);
        ringFill.SetColor("_Tint", new Color(1, 1, 1, hover * 0.25f));
        if (inside != wasInside && GameEvents.Panel(this, inside)) wasInside = inside;
    }
}
