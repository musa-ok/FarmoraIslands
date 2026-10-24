#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// The App Store screenshots. With FARM_STORESHOTS=1 (and FARM_AUTOSHOT the folder, FARM_SIZE the picture's size,
/// FARM_LANG the language 0..4) the bot sets up a farm that has grown for a while and takes the same eight scenes:
/// farming, selling, the islands from the air, the animals, the factories, a chest, the pets and vehicles, the lighthouse.
/// The pictures are the game alone; Store/Screenshots/mkshots.py lays the captions and the frame over them.
/// </summary>
public partial class AutoShot
{
    /// <summary>A store picture: banners (new find, achievement...) are cleared first, they would cover the scene. With
    /// FARM_STOREFULL=1 (the full-screen pictures, a caption is laid over the top of them) the HUD's buttons and counters
    /// are hidden too; open windows (the chest) stay.</summary>
    IEnumerator StoreShot(string name)
    {
        bool bare = Bare;
        yield return Shot(name, () =>
        {
            g.hud.ClearBanners();
            if (!bare) return;
            var safe = g.hud.transform.Find("safe");
            if (safe == null) return;
            foreach (Transform ch in safe)
            {
                if (ch.name == "popups") continue;
                var cg = ch.GetComponent<CanvasGroup>(); if (cg == null) cg = ch.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
            }
        });
        if (!bare) yield break;
        var s2 = g.hud.transform.Find("safe");
        if (s2 != null) foreach (Transform ch in s2) { var cg = ch.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = 1f; }
    }

    /// <summary>A random seed with which a chest of the kind holds emeralds, boosts and a ticket (the draws of Chests.Open, in its order).</summary>
    static int RichChestSeed(ChestKind k)
    {
        int[] t = Balance.ChestLoot[(int)k];
        for (int s = 1; s < 20000; s++)
        {
            UnityEngine.Random.InitState(s);
            UnityEngine.Random.Range((float)t[0], t[1]);
            int gems = UnityEngine.Random.Range(t[2], t[3] + 1), boosts = 0, kinds = 0;
            for (int i = 0; i < t[5]; i++) if (UnityEngine.Random.Range(0, 100) < (i == 0 ? t[4] : t[4] / 2)) { boosts++; kinds |= 1 << UnityEngine.Random.Range(0, Balance.BoostSeconds.Length); }
            bool ticket = UnityEngine.Random.Range(0, 100) < Balance.ChestTicketChance[(int)k];
            bool twoKinds = boosts < 2 || (kinds & (kinds - 1)) != 0;       // (two boosts of two different kinds, not the same line twice)
            if (gems >= Mathf.Max(1, t[3]) && boosts >= Mathf.Min(2, t[5]) && twoKinds && ticket) return s;      // (the most emeralds the kind can hold: "+2", never a lonely "+1")
        }
        return 1;
    }

    static bool Bare => Environment.GetEnvironmentVariable("FARM_STOREFULL") == "1";

    /// <summary>The camera for a scene. For the full-screen pictures it stands a little further back and looks a little
    /// higher, so that the scene sits under the caption laid over the top of the picture.</summary>
    void Frame(Vector3 at, Vector3 look, float fov)
    {
        if (Bare)
        {
            Vector3 off = at - look;
            at = look + off * 1.2f;
            look += Vector3.up * off.magnitude * 0.14f;
        }
        g.rig.Cine(at, look, fov);
    }

    /// <summary>Scene 6: a golden chest opened beside the first field, its loot a real draw (a seed with emeralds, boosts and a ticket).</summary>
    IEnumerator ChestShot(Field f)
    {
        g.rig.EndCine(); g.state = Game.State.Playing; ShowHud(true);
        Teleport(f.center.x - f.w * 0.5f - 0.8f, f.center.z);
        Chests.Give(ChestKind.Gold, 1);
        yield return Wait(0.6f);
        UnityEngine.Random.InitState(RichChestSeed(ChestKind.Gold));
        g.hud.OpenChest(ChestKind.Gold);
        yield return Wait(4f);          // (every line of the loot has flown in)
        if (Bare)
        {
            // the window a little lower: the caption covers the top of the picture
            var pops = g.hud.transform.Find("safe/popups");
            if (pops != null) foreach (Transform p in pops) { var win = p.Find("win") as RectTransform; if (win != null) win.anchoredPosition += new Vector2(0, H < W * 1.9f ? -420 : H < W * 2.1f ? -330 : -240); }      // (more on shorter screens, where the caption takes more of the height)
        }
        yield return StoreShot("chest");
        g.hud.Close();
    }

    IEnumerator StoreShots()
    {
        string lang = Environment.GetEnvironmentVariable("FARM_LANG");
        if (!string.IsNullOrEmpty(lang)) g.hud.SetLanguage(int.Parse(lang));
        var w = g.world;
        g.hud.HoldDeals();
        g.rig.cam.farClipPlane = Mathf.Max(g.rig.cam.farClipPlane, 400f);

        // ---- a farm some hours in: every island, workers on every field, animals, a pet and some money
        Save.D.tutStep = Tutorial.Steps;
        w.UnlockAll();
        for (int i = 0; i < Balance.Crops.Length; i++) if (!Save.D.workers.Contains(i)) { Save.D.workers.Add(i); w.SpawnWorker(i, false); }
        Save.D.henWorker = Save.D.sheepWorker = Save.D.fowlWorker = Save.D.fishWorker = Save.D.bakeryWorker = true;
        Save.D.level = 24; Save.D.xp = Balance.XpForLevel(24) * 6 / 10;
        Save.D.coins = 248650; Save.D.gems = 385;
        if (!Save.D.pets.Contains(1)) Save.D.pets.Add(1);
        Save.D.pet = 1; w.SyncPet(false);
        if (w.cowPen != null) { Save.D.cows = CowPen.MaxCows; Save.D.milker = true; w.cowPen.Sync(false); }
        foreach (var pen in w.pens) while (pen.Count < 5) pen.Buy();
        foreach (var fd in w.fields) fd.ForceRipe();
        yield return Wait(4f);
        g.hud.Close(); g.hud.ClearBanners();
        g.hud.SetLanguage(Loc.Lang);          // (draws the HUD again with the new numbers)
        foreach (var fd in w.fields) fd.ForceRipe();
        yield return Wait(1f);

        // (FARM_STOREPAGE=1: only the in-game store, for the review screenshot of the in-app purchases)
        if (Environment.GetEnvironmentVariable("FARM_STOREPAGE") == "1")
        {
            g.hud.OpenPacks();
            yield return Wait(1.2f);
            yield return StoreShot("store");
            yield break;
        }

        // (FARM_STOREONLY=chest: only the chest, to take that one picture again)
        if (Environment.GetEnvironmentVariable("FARM_STOREONLY") == "chest") { yield return ChestShot(w.fields[0]); yield break; }

        // ---- 1. harvesting a ripe field
        Field f = w.fields[0];
        Teleport(f.center.x - f.w * 0.5f + 0.5f, f.center.z - f.h * 0.5f + 0.6f);
        yield return Wait(0.3f);
        if (!g.player.toolOn) { g.ActionDown(); g.ActionUp(); }
        var run = StartCoroutine(Sweep(f));
        yield return Wait(1.6f);
        yield return StoreShot("farm");
        StopCoroutine(run); InputCtl.Override = Vector2.zero;
        if (g.player.toolOn) { g.ActionDown(); g.ActionUp(); }

        // ---- 2. selling at the market: the coins fly
        var m = w.markets[0];
        while (g.player.inv.HasSpace) g.player.inv.Add(f.crop);
        Vector3 from;
        if (!StandNear(m.sellPos, 2.4f, 3.2f, out from)) from = m.sellPos + new Vector3(0, 0, -2.6f);
        Teleport(from.x, from.z);
        yield return Wait(0.5f);
        int carried = g.player.inv.Count;
        run = StartCoroutine(Goto(m.sellPos.x, m.sellPos.z));
        float t0 = 0;
        while (g.player.inv.Count > carried - 4 && t0 < 5f) { t0 += Time.deltaTime; yield return null; }      // in the middle of selling: the coins are in the air
        yield return StoreShot("sell");
        StopCoroutine(run); InputCtl.Override = Vector2.zero;

        // ---- 3. the islands from the air
        g.hud.Close();
        g.state = Game.State.Cine; ShowHud(false);
        foreach (var fd in w.fields) fd.ForceRipe();
        Bounds ob = w.ownedBounds; Vector3 c = new Vector3(ob.center.x, 0, ob.center.z - 6f);
        float rad = Mathf.Max(ob.size.x, ob.size.z) * 0.62f;
        Frame(c + new Vector3(-rad * 0.25f, rad * 0.66f, -rad * 0.72f), c + new Vector3(-1.5f, 0, 3f), 44f);
        yield return Wait(1f);
        yield return StoreShot("islands");

        // ---- 4. the animals
        Vector3 herd = w.pens.Count > 0 ? w.pens[0].transform.position : f.center;
        if (w.cowPen != null && w.cowPen.cows.Count > 0) { herd = Vector3.zero; foreach (var cow in w.cowPen.cows) herd += cow.transform.position; herd /= w.cowPen.cows.Count; herd.y = 0; }
        Frame(herd + new Vector3(-6.5f, 9.5f, -12f), herd + new Vector3(1f, 0, 1.5f), 40f);
        yield return Wait(1f);
        yield return StoreShot("animals");

        // ---- 5. the factories
        Vector3 fac = herd;
        if (w.factories.Count > 0) { fac = Vector3.zero; int nf = Mathf.Min(3, w.factories.Count); for (int i = 0; i < nf; i++) fac += w.factories[i].transform.position; fac /= nf; }
        Frame(fac + new Vector3(-6.5f, 9.5f, -12f), fac + new Vector3(0, 0.5f, 1f), 40f);
        yield return Wait(1f);
        yield return StoreShot("factories");

        // ---- 6. a golden chest
        yield return ChestShot(f);

        // ---- 7. the farmer on a quad bike with the cat, close up
        while (g.player.inv.Count > 0) g.player.inv.Remove(g.player.inv.items[0]);       // (nothing on the back: the leftovers of the market)
        g.player.SetVehicle(2);
        Teleport(f.center.x - f.w * 0.5f - 1.6f, f.center.z - 1f);
        yield return Wait(0.4f);
        run = StartCoroutine(Goto(f.center.x - f.w * 0.5f - 1.6f, f.center.z + 3f));
        yield return Wait(1.4f);
        StopCoroutine(run); InputCtl.Override = Vector2.zero;
        yield return Wait(0.8f);            // (the cat catches up)
        g.state = Game.State.Cine; ShowHud(false);
        // from behind, at the middle of the farmer and the cat that follows
        Vector3 me = g.player.transform.position;
        if (w.pet != null)          // (it does not always catch up in time: it is put beside the farmer)
        {
            Vector3 at = me + new Vector3(1.1f, 0, -0.6f);
            w.pet.transform.position = new Vector3(at.x, w.GroundY(at), at.z);
        }
        Vector3 mid = w.pet != null ? (me + w.pet.transform.position) * 0.5f : me;
        Frame(mid + new Vector3(-3.2f, 3.6f, -5f), mid + new Vector3(0, 0.45f, 0.3f), 40f);
        yield return Wait(0.6f);
        yield return StoreShot("pets");
        g.rig.EndCine(); g.state = Game.State.Playing; ShowHud(true);

        // ---- 8. the lighthouse
        g.hud.Close();
        g.state = Game.State.Cine; ShowHud(false);
        Vector3 lh = w.lighthouse.transform.position;
        Frame(lh + new Vector3(-7f, 5.5f, -15f), lh + new Vector3(0, 3.2f, 0), 40f);
        yield return Wait(1f);
        yield return StoreShot("lighthouse");
    }
}
#endif
