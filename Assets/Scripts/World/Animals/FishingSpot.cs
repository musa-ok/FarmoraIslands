using System.Collections.Generic;
using UnityEngine;

/// <summary>Fishing pier: cast, wait for the bite, press again in time.</summary>
public class FishingSpot : MonoBehaviour
{
    public Vector3 standPos, castPos;
    public float goldBonus;
    public int state;            // 0 idle, 1 waiting for a bite, 2 bite!
    float t, castT;
    Transform bobber, line, rod;
    Player angler;
    public const int MaxRod = Balance.RodMaxLevel;
    public static int RodCost => Balance.RodCost(Save.D.rodLvl);

    public static FishingSpot Create(Transform parent, Vector3 standPos, Vector3 castPos)
    {
        var go = new GameObject("FishingSpot");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<FishingSpot>();
        f.standPos = standPos; f.castPos = castPos;
        f.bobber = Models.Make("bobber", Models.Bobber, Mats.Toon, go.transform, false).transform;
        f.bobber.gameObject.SetActive(false);
        f.line = Models.Make("line", Models.Get("fishline", b => { b.C(0xFFFFFF); b.Cyl(Vector3.zero, 0.008f, 0.008f, 1f, 4, false); }), Mats.Toon, go.transform, false).transform;
        f.line.gameObject.SetActive(false);
        return f;
    }

    public bool Near(Vector3 p) { p -= standPos; p.y = 0; return p.magnitude < 0.9f; }

    public void Press(Player pl)
    {
        if (state == 0)
        {
            if (!pl.inv.HasSpace) { pl.SayFull(); return; }
            angler = pl;
            if (rod == null)
            {
                rod = Models.Make("rod", Models.Rod, Mats.Toon, pl.ch.hand).transform;
                rod.localRotation = Quaternion.Euler(-150f, 0, 0);
            }
            rod.gameObject.SetActive(true);
            pl.transform.rotation = Quaternion.LookRotation(new Vector3(castPos.x - standPos.x, 0, castPos.z - standPos.z));
            pl.ch.Kick();
            Vector3 from = pl.Chest + Vector3.up * 0.6f, to = castPos + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.4f, 0.4f));
            to.y = Island.WaterY + 0.02f;
            bobber.gameObject.SetActive(true); line.gameObject.SetActive(true);
            Tw.Run(0.45f, k => { Vector3 p = Vector3.Lerp(from, to, k); p.y += Mathf.Sin(k * Mathf.PI) * 1.4f; bobber.position = p; }, () => { Fx.Water(to + Vector3.down * 0.4f, 6); Sfx.Splash(); }, 0, null, bobber);
            state = 1; castT = 0.5f;
            t = 0.45f + Random.Range(1.4f, 4.2f) / (1f + 0.2f * Save.D.rodLvl);
        }
        else if (state == 2)
        {
            bool gold = Random.value < Balance.GoldFishChance(Save.D.rodLvl) + goldBonus;
            Item it = gold ? Item.GoldFish : Item.Fish;
            GameEvents.Fished(it);
            Vector3 from = bobber.position;
            Fx.Water(from + Vector3.down * 0.4f, 10);
            pl.inv.pending++;
            Fx.Fly(Models.ItemMesh(it), Mats.Toon, from, () => pl.stack.TopWorld, 0.5f, 2.2f, 1.3f, () => { pl.inv.pending--; pl.inv.Add(it); Sfx.Pop(1.2f); if (gold) { Sfx.Gem(); Fx.Sparkle(pl.Chest, new Color(1f, 0.85f, 0.3f), 10, 0.5f); } });
            pl.ch.Kick();
            Stop();
        }
        else
        {
            Fx.Float(pl.Chest + Vector3.up * 0.9f, Loc.T("too_early"), Mats.Hex(0xFFE04A), 0.75f);
            Stop();
        }
    }

    void Stop()
    {
        state = 0;
        bobber.gameObject.SetActive(false); line.gameObject.SetActive(false);
        if (rod != null) rod.gameObject.SetActive(false);
    }

    void Update()
    {
        if (state == 0) return;
        float dt = Time.deltaTime;
        if (angler == null || !Near(angler.transform.position) || angler.Moving || Game.I.state != Game.State.Playing) { Stop(); return; }
        t -= dt;
        if (state == 1 && t <= 0)
        {
            state = 2; t = 0.9f + 0.1f * Save.D.rodLvl;
            Sfx.Splash(); Sfx.Pop(1.5f);
            Fx.Water(bobber.position + Vector3.down * 0.4f, 8);
            Fx.Float(bobber.position + Vector3.up * 0.3f, "!", Mats.Hex(0xFF5A5A), 1.5f);
        }
        else if (state == 2 && t <= 0)
        {
            Fx.Float(bobber.position + Vector3.up * 0.3f, Loc.T("got_away"), Color.white, 0.75f);
            Stop();
            return;
        }
        // bobber bobs; it ducks under during a bite
        Vector3 bp = bobber.position;
        if (state == 2) bp.y = Island.WaterY - 0.06f + Mathf.Sin(Time.time * 30f) * 0.04f;
        else if ((castT -= dt) <= 0) bp.y = Mathf.Lerp(bp.y, Island.WaterY + 0.03f + Mathf.Sin(Time.time * 3f) * 0.02f, dt * 6f);
        bobber.position = bp;
        Vector3 tip = rod.TransformPoint(new Vector3(0, 1.5f, 0));
        Vector3 dir = bobber.position - tip;
        line.position = tip;
        line.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        line.localScale = new Vector3(1, dir.magnitude, 1);
    }
}
