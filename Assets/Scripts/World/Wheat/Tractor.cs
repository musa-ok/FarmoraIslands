using System.Collections.Generic;
using UnityEngine;

/// <summary>Drivable tractor. It stays on the wheat island, mows ripe wheat it drives over and unloads at the silo.</summary>
public class Tractor : MonoBehaviour
{
    public const int MaxLvl = Balance.TractorMaxLevel;
    public static int Cap => Balance.TractorCap(Save.D.tractorLvl);
    public static float Speed => Balance.TractorSpeed(Save.D.tractorLvl);
    public static float Reach => Balance.TractorReach(Save.D.tractorLvl);
    public static int UpgradeCost => Balance.TractorUpgradeCost(Save.D.tractorLvl);
    public bool driven;
    public int load;
    public Rect zone;
    public WheatField field;
    public Silo silo;
    Transform reel;
    readonly List<GameObject> bales = new List<GameObject>();
    float cutT, unloadT, fullT;
    Vector3 last;
    Player rider;

    public static Tractor Create(Transform parent, Vector3 pos, Rect zone, WheatField field, Silo silo)
    {
        var go = Models.Make("Tractor", Models.TractorBody, Mats.Toon, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0, 90, 0);
        var t = go.AddComponent<Tractor>();
        t.zone = zone; t.field = field; t.silo = silo;
        t.reel = Models.Make("reel", Models.TractorReel, Mats.Toon, go.transform).transform;
        t.reel.localPosition = new Vector3(0, 0.5f, 1.55f);
        t.last = pos;
        return t;
    }

    public bool Near(Vector3 p) { p -= transform.position; p.y = 0; return p.magnitude < 2.0f; }

    public void Mount(Player pl)
    {
        driven = true; rider = pl;
        pl.riding = this;
        pl.transform.SetPositionAndRotation(transform.position, transform.rotation);
        Sfx.Hire();
        Fx.Dust(transform.position, 6, 0.4f);
    }

    public void Dismount()
    {
        if (rider == null) return;
        var w = Game.I.world;
        Vector3 p = transform.position;
        Vector3[] tries = { transform.right * 1.4f, -transform.right * 1.4f, -transform.forward * 1.6f, transform.forward * 2.2f };
        Vector3 spot = p;
        foreach (var o in tries) { Vector3 c = p + o; if (w.island.CanStand(c.x, c.z)) { spot = c; break; } }
        rider.riding = null;
        rider.ch.seat = Vector3.zero;
        rider.transform.position = new Vector3(spot.x, 0, spot.z);
        rider = null; driven = false;
        Sfx.Tap();
    }

    /// <summary>Keeps the tractor inside its island.</summary>
    public Vector3 Clamp(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, zone.xMin + 1.0f, zone.xMax - 1.0f);
        p.z = Mathf.Clamp(p.z, zone.yMin + 1.0f, zone.yMax - 1.0f);
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (driven && rider != null)
        {
            transform.SetPositionAndRotation(rider.transform.position, rider.transform.rotation);
            float speed = (transform.position - last).magnitude / Mathf.Max(dt, 1e-4f);
            last = transform.position;
            reel.Rotate(-speed * 80f * dt - 60f * dt, 0, 0, Space.Self);
            if (speed > 0.5f && Random.value < dt * 8f) Fx.Dust(transform.position - transform.forward * 0.9f, 1, 0.35f);

            // mow whatever ripe wheat is under the header
            fullT -= dt;
            if (load < Cap)
            {
                int n = field.Harvest(transform.position + transform.forward * 1.45f, Reach, Cap - load);
                if (n > 0)
                {
                    load += n;
                    GameEvents.Harvested(Item.Wheat, n, true);
                    Game.I.rig.Shake(0.02f);
                    cutT -= dt; if (cutT <= 0) { cutT = 0.12f; Sfx.Cut(); }
                    SyncBales();
                }
            }
            else if (fullT <= 0 && field.ripe > 0) { fullT = 2.5f; Fx.Float(transform.position + Vector3.up * 2.4f, Loc.T("tractor_full"), Mats.Hex(0xFF5A5A), 0.8f); }

            // tip the load into the silo when parked beside it
            unloadT -= dt;
            Vector3 d = silo.transform.position - transform.position; d.y = 0;
            if (load > 0 && d.magnitude < 3.0f && unloadT <= 0)
            {
                if (Silo.Count >= Silo.Cap) { if (fullT <= 0) { fullT = 2.5f; Fx.Float(silo.transform.position + Vector3.up * 3.4f, Loc.T("silo_full"), Mats.Hex(0xFF5A5A), 0.8f); } }
                else
                {
                    unloadT = 0.035f; load--;
                    silo.Add(1);
                    Fx.Fly(Models.ItemMesh(Item.Wheat), Mats.Toon, transform.position + Vector3.up * 1.0f - transform.forward * 0.5f, () => silo.transform.position + Vector3.up * 2.4f, 0.3f, 1.2f, 1.1f, null);
                    if (load % 4 == 0) Sfx.Pop(1.2f);
                    SyncBales();
                }
            }
        }
    }

    void SyncBales()
    {
        int want = Mathf.Min(12, Mathf.CeilToInt(load / 5f));
        while (bales.Count > want) { Pool.Release(bales[bales.Count - 1]); bales.RemoveAt(bales.Count - 1); }
        for (int i = bales.Count; i < want; i++)
        {
            var g = Pool.Get("bale", Models.ItemMesh(Item.Wheat), Mats.Toon, transform, false);
            g.transform.localPosition = new Vector3((i % 3 - 1) * 0.26f, 0.84f + (i / 6) * 0.2f, -0.86f - ((i / 3) % 2) * 0.24f);
            g.transform.localRotation = Quaternion.Euler(0, 90 + (i * 37) % 40, 0);
            g.transform.localScale = Vector3.one * 1.25f;
            bales.Add(g);
        }
    }
}
