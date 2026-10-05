#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Development bot: when the FARM_AUTOSHOT environment variable names a folder, it plays through
/// the game on its own and writes screenshots there. Never active in a normal run.
/// </summary>
public class AutoShot : MonoBehaviour
{
    const int W = 540, H = 1170;
    static string dir;
    RenderTexture rt;
    Game g;
    int shotIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        dir = Environment.GetEnvironmentVariable("FARM_AUTOSHOT");
        if (string.IsNullOrEmpty(dir)) return;
        Save.Disabled = true;
        Game.SkipIntro = Environment.GetEnvironmentVariable("FARM_QUICK") != "4";
        Ads.Enabled = false;
        var go = new GameObject("AutoShot");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoShot>();
    }

    IEnumerator Shot(string name)
    {
        yield return null;
        g.rig.cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(dir, (shotIndex++).ToString("00") + "_" + name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        Debug.Log("[AutoShot] " + name);
    }

    IEnumerator Wait(float seconds)
    {
        float t = 0;
        while (t < seconds) { t += Time.deltaTime; yield return null; }
    }

    IEnumerator Goto(float x, float z, float timeout = 8f)
    {
        float t = 0;
        while (t < timeout)
        {
            Vector3 d = new Vector3(x, 0, z) - g.player.transform.position; d.y = 0;
            if (d.magnitude < 0.2f) break;
            InputCtl.Override = new Vector2(d.x, d.z).normalized * Mathf.Clamp01(d.magnitude * 2f + 0.3f);
            t += Time.deltaTime;
            yield return null;
        }
        InputCtl.Override = Vector2.zero;
    }

    IEnumerator Sweep(Field f)
    {
        float x0 = f.center.x - f.w * 0.5f + 0.4f, x1 = f.center.x + f.w * 0.5f - 0.4f;
        int rows = Mathf.Max(2, Mathf.CeilToInt(f.h / 1.2f));
        for (int i = 0; i < rows; i++)
        {
            float z = Mathf.Lerp(f.center.z - f.h * 0.5f + 0.5f, f.center.z + f.h * 0.5f - 0.5f, i / (float)(rows - 1));
            yield return Goto(i % 2 == 0 ? x0 : x1, z);
            yield return Goto(i % 2 == 0 ? x1 : x0, z);
        }
    }

    void Teleport(float x, float z)
    {
        g.player.transform.position = new Vector3(x, g.world.GroundY(new Vector3(x, 0, z)), z);
        g.rig.Snap();
    }

    // ------------------------------------------------------------------ economy play-through
    static string Clock(float t) { return ((int)t / 60).ToString("00") + ":" + ((int)t % 60).ToString("00"); }

    IEnumerator Walk(Vector3 to)
    {
        var path = new System.Collections.Generic.List<Vector3>();
        if (!g.world.island.FindPath(g.player.transform.position, to, path)) { yield return Goto(to.x, to.z, 3f); yield break; }
        foreach (var p in path) yield return Goto(p.x, p.z, 6f);
    }

    bool StandNear(Vector3 target, float rMin, float rMax, out Vector3 best)
    {
        best = target; float bd = float.MaxValue;
        Vector3 me = g.player.transform.position;
        for (float r = rMin; r <= rMax + 0.01f; r += 0.25f)
            for (int a = 0; a < 360; a += 15)
            {
                Vector3 p = target + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r, 0, Mathf.Sin(a * Mathf.Deg2Rad) * r);
                if (!g.world.island.CanStand(p.x, p.z, 0.32f)) continue;
                if ((g.world.Move(p, p, 0.3f) - new Vector3(p.x, g.world.GroundY(p), p.z)).sqrMagnitude > 0.001f) continue;
                float d = (p - me).sqrMagnitude;
                if (d < bd) { bd = d; best = p; }
            }
        return bd < float.MaxValue;
    }

    /// <summary>
    /// Plays the game from a fresh save with a simple "sensible player" policy and logs when each
    /// thing gets unlocked, so the pacing can be judged from numbers instead of guesses.
    /// </summary>
    IEnumerator Econ(float minutes)
    {
        float t0 = Time.time, limit = minutes * 60f, lastReport = 0;
        int lastEarned = 0;
        var owned = new System.Collections.Generic.HashSet<string>();
        System.Action<string> log = m => Debug.Log("[Econ] " + Clock(Time.time - t0) + "  " + m + "   (coins " + Save.D.coins + ", blocks " + Save.D.blocks + ")");
        while (Time.time - t0 < limit)
        {
            float now = Time.time - t0;
            foreach (string id in Save.D.unlocked) if (owned.Add(id)) log("UNLOCK " + id);
            if (now - lastReport >= 60f)
            {
                lastReport = now;
                log("income last minute: " + (Game.TotalEarned - lastEarned) + "   workers " + Save.D.workers.Count + "  bag " + g.player.inv.Cap);
                lastEarned = Game.TotalEarned;
            }
            var pl = g.player;

            // spend: workers, storage, a bigger backpack
            if (g.world.barn != null)
            {
                for (int i = 0; i < Barn.Crops.Length; i++)
                    if (!Save.D.workers.Contains(i) && g.world.WorkerUnlocked(i) && g.Spend(Cur.Coin, Barn.Costs[i])) { Save.D.workers.Add(i); g.world.SpawnWorker(i, false); log("HIRE worker " + (i + 1)); }
                if (Barn.Full && Save.D.storeLvl < 3 && g.Spend(Cur.Coin, Barn.StoreUpgradeCost)) { Save.D.storeLvl++; log("storage lvl " + Save.D.storeLvl); }
            }
            if (g.UpgradeLevel(0) < 3 && Save.D.coins >= g.UpgradeCost(0) * 2 && g.BuyUpgrade(0)) log("backpack lvl " + Save.D.capLvl);

            // sell when loaded
            bool anyRipe = false; foreach (var f in g.world.fields) if (f.phase == Field.Phase.Harvest && !g.world.HasWorker(f.crop)) anyRipe = true;
            Market m = g.world.NearestMarket(pl.transform.position);
            if (m != null && pl.inv.SellableCount > 0 && (!pl.inv.HasSpace || pl.inv.SellableCount >= pl.inv.Cap * 0.7f || !anyRipe))
            {
                yield return Walk(m.sellPos);
                float w = 0; while (pl.inv.SellableCount > 0 && w < 6f) { w += Time.deltaTime; yield return null; }
                yield return Wait(0.5f);
                continue;
            }

            // buy the cheapest pad that is affordable
            Pad best = null;
            foreach (var p in g.world.pads) if (p.Affordable && (best == null || p.cost < best.cost)) best = p;
            if (best != null)
            {
                Vector3 spot;
                if (StandNear(best.Pos, 1.4f, 1.9f, out spot))
                {
                    yield return Walk(spot);
                    float w = 0; while (best != null && g.world.pads.Contains(best) && w < 8f) { w += Time.deltaTime; yield return null; }
                    yield return Wait(1.2f);
                    continue;
                }
            }

            // empty the barn storage
            if (g.world.barn != null && Barn.Count >= 10 && pl.inv.HasSpace)
            {
                Vector3 spot;
                if (StandNear(g.world.barn.storePos, 1.2f, 1.7f, out spot)) { yield return Walk(spot); yield return Wait(1.5f); continue; }
            }

            // farm: nearest field that needs hands and has no worker
            Field todo = null; float bd = float.MaxValue;
            foreach (var f in g.world.fields)
            {
                if (g.world.HasWorker(f.crop)) continue;
                if (f.phase == Field.Phase.Grow) continue;
                if (f.phase == Field.Phase.Harvest && !pl.inv.HasSpace) continue;
                float d = (f.center - pl.transform.position).sqrMagnitude;
                if (d < bd) { bd = d; todo = f; }
            }
            if (todo != null)
            {
                yield return Walk(todo.center + new Vector3(-todo.w * 0.5f + 0.4f, 0, -todo.h * 0.5f + 0.5f));
                pl.autoAct = true;
                yield return Sweep(todo);
                pl.autoAct = false;
                continue;
            }

            // fruit trees while the crops grow
            FruitTree tree = null;
            foreach (var t in g.world.trees) if (t.ripe && pl.inv.Free >= 4) tree = t;
            if (tree != null)
            {
                Vector3 spot;
                if (StandNear(tree.transform.position, 0.9f, 1.4f, out spot))
                {
                    yield return Walk(spot);
                    g.StartMini(tree);
                    float w = 0;
                    while (g.state == Game.State.Mini && w < 10f) { g.TapMini(); w += 0.14f; yield return Wait(0.14f); }
                    yield return Wait(0.8f);
                    continue;
                }
            }
            // eggs and milk stands
            Producer prod = null;
            foreach (var p in g.world.producers) if (p.Count >= 3 && pl.inv.HasSpace) prod = p;
            if (prod != null)
            {
                Vector3 spot;
                if (StandNear(prod.center, 0.8f, 1.3f, out spot)) { yield return Walk(spot); yield return Wait(1f); continue; }
            }
            yield return Wait(0.5f);
        }
        Debug.Log("[Econ] END  earned " + Game.TotalEarned + "  unlocked " + Save.D.unlocked.Count + "  workers " + Save.D.workers.Count + "  coins " + Save.D.coins + "  blocks " + Save.D.blocks);
    }

    /// <summary>Teleports to a free spot close to something and lets the camera settle.</summary>
    IEnumerator Near(Vector3 target, float rMin, float rMax)
    {
        Vector3 spot;
        if (StandNear(target, rMin, rMax, out spot)) Teleport(spot.x, spot.z); else Teleport(target.x, target.z);
        yield return Wait(0.5f);
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        Time.captureFramerate = 30;
        while (Game.I == null || Game.I.hud == null) yield return null;
        g = Game.I;
        // every announcement on the event hub is counted, to show at the end that the systems really talk through it
        ev = new int[12];
        GameEvents.ItemSold += (it, c) => { ev[0]++; ev[1] += c; };
        GameEvents.CropHarvested += (it, n, byPlayer) => ev[byPlayer ? 2 : 3] += n;
        GameEvents.ItemProduced += it => ev[4]++;
        GameEvents.FishCaught += it => ev[5]++;
        GameEvents.TreeHarvested += (it, n) => ev[6] += n;
        GameEvents.Unlocked += (id, land) => ev[7]++;
        GameEvents.CropLevelUp += (it, l) => ev[8]++;
        GameEvents.PiggyChanged += () => ev[9]++;
        GameEvents.AdRewarded += p => ev[10]++;
        GameEvents.ToastRequested += t => ev[11]++;
        Icons.Dump(dir);
        string iconPath = Environment.GetEnvironmentVariable("FARM_APPICON");
        if (!string.IsNullOrEmpty(iconPath))
        {
            yield return null;
            Directory.CreateDirectory(Path.GetDirectoryName(iconPath));
            File.WriteAllBytes(iconPath, Icons.AppIcon(1024).EncodeToPNG());
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_ICONS_ONLY") == "1") { Quit(); yield break; }
        string econ = Environment.GetEnvironmentVariable("FARM_ECON");
        if (!string.IsNullOrEmpty(econ)) { g.rig.cam.enabled = false; Time.captureFramerate = 15; yield return Econ(float.Parse(econ, System.Globalization.CultureInfo.InvariantCulture)); Quit(); yield break; }
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        g.rig.cam.targetTexture = rt;
        g.hud.SetCamera(g.rig.cam, W);
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "4")
        {
            // the opening: title, swoop, first hint
            yield return Wait(1.1f); yield return Shot("intro_title");
            yield return Wait(1.2f); yield return Shot("intro_swoop");
            yield return Wait(1.6f); yield return Shot("intro_end");
            yield return Goto(g.world.fields[0].center.x - 1.2f, g.world.fields[0].center.z - 0.6f);
            yield return Wait(0.6f); yield return Shot("hint_press");
            g.ActionDown(); g.ActionUp();
            yield return Wait(0.5f); yield return Shot("hint_walk");
            Quit(); yield break;
        }
        yield return Wait(0.5f);
        g.rig.Snap();
        yield return Shot("start");

        Field f = g.world.fields[0];
        yield return Goto(f.center.x - 1.2f, f.center.z - 0.6f);
        yield return Shot("seed_button");
        // the real flow: one press switches the tool on, walking does the work, one step at a time for the whole field
        Debug.Log("[FieldTest] start: phase=" + f.phase + " button=" + g.player.action);
        g.ActionDown(); g.ActionUp();
        yield return Goto(f.center.x - 0.4f, f.center.z - 0.4f);
        Debug.Log("[FieldTest] part planted: phase=" + f.phase + " button=" + g.player.action + " toolOn=" + g.player.toolOn + " empty=" + f.empty + " dry=" + f.dry);
        yield return Shot("seeding");
        yield return Sweep(f);
        yield return null;
        Debug.Log("[FieldTest] all planted: phase=" + f.phase + " button=" + g.player.action + " toolOn=" + g.player.toolOn + " empty=" + f.empty);
        yield return Shot("planted_dry");
        g.ActionDown(); g.ActionUp();
        yield return Goto(f.center.x - 0.4f, f.center.z - 0.4f);
        yield return Shot("watering");
        yield return Sweep(f);
        yield return null;
        Debug.Log("[FieldTest] all watered: phase=" + f.phase + " button=" + g.player.action + " toolOn=" + g.player.toolOn + " dry=" + f.dry);
        yield return Wait(1.5f);
        if (f.phase == Field.Phase.Grow) { g.ActionDown(); g.ActionUp(); }      // crops ripen in 2 s, so it may already be harvest time
        Debug.Log("[FieldTest] pressing while it grows: toolOn=" + g.player.toolOn + " ripe=" + f.ripe + "/" + f.cells.Length);
        yield return Shot("watered");
        float waited = 0;
        while (f.phase != Field.Phase.Harvest && waited < 20f) { waited += Time.deltaTime; yield return null; }
        // stand exactly between four cells: one press must cut exactly those four
        Vector3 c4 = (f.cells[0].pos + f.cells[1].pos) * 0.5f; c4.z += f.cell * 0.5f;
        Teleport(c4.x, c4.z);
        yield return Wait(0.4f);
        Debug.Log("[FieldTest] ripe: phase=" + f.phase + " button=" + g.player.action + " ripe=" + f.ripe);
        yield return Shot("ripe");
        if (!g.player.toolOn) { g.ActionDown(); g.ActionUp(); }
        yield return Wait(0.5f);
        Debug.Log("[FieldTest] between four cells, tool on, not moved: cut=" + (f.cells.Length - f.ripe) + " toolOn=" + g.player.toolOn);
        yield return Shot("four_cells");
        yield return Goto(f.center.x - 0.4f, f.center.z - 0.4f);
        yield return Shot("harvesting");
        yield return Sweep(f);
        yield return Wait(0.6f);
        Debug.Log("[FieldTest] all cut: phase=" + f.phase + " button=" + g.player.action + " toolOn=" + g.player.toolOn + " bag=" + g.player.inv.Count);
        yield return Shot("harvested");
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "3") { Quit(); yield break; }

        // first purchase
        yield return Goto(3f, 4f);
        yield return Goto(2.7f, 6.6f);
        yield return Wait(1.4f);
        yield return Shot("unlocking");
        yield return Wait(1.3f);
        yield return Shot("market");
        yield return Goto(3f, 7.6f);
        yield return Goto(1.9f, 8.2f);
        yield return Wait(0.7f);
        yield return Shot("selling");
        yield return Wait(2.5f);
        yield return Shot("sold");

        // land first, then the field on it
        g.AddCoins(300);
        yield return Goto(3f, 7.6f);
        yield return Goto(7.0f, 6.6f);            // beside the "north" pad
        yield return Wait(2.5f);
        yield return Goto(9.2f, 8.2f);
        yield return Goto(10.3f, 7.4f);           // beside the "east" land pad
        yield return Wait(3.5f);
        yield return Shot("land_bought");
        yield return Goto(11.5f, 4.4f);           // onto the field pad
        yield return Wait(3.5f);
        yield return Shot("field_bought");
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "8")
        {
            // wheel, daily reward, packs, piggy, 2x income and the test ad
            Save.D.unlocked.Add("market"); Save.D.piggy = 12340;
            yield return Wait(0.4f); yield return Shot("hud_buttons");
            g.hud.OpenWheel(); yield return Wait(0.6f); yield return Shot("wheel");
            int mc0 = Save.D.coins, mg0 = Save.D.gems;
            g.hud.SpinWheel(false); yield return Wait(1.6f); yield return Shot("wheel_spinning");
            yield return Wait(3.4f); yield return Shot("wheel_prize");
            Debug.Log("[MonetTest] free spin: coins +" + (Save.D.coins - mc0) + " gems +" + (Save.D.gems - mg0) + " free left=" + Daily.FreeSpin);
            g.hud.SpinWheel(true); yield return Wait(1.0f); yield return Shot("test_ad");
            yield return Wait(2.6f); yield return Shot("test_ad_done");
            g.hud.FinishTestAd(); yield return Wait(4.6f);
            Debug.Log("[MonetTest] ad spin: coins +" + (Save.D.coins - mc0) + " gems +" + (Save.D.gems - mg0) + " ad spins left=" + Daily.AdSpinsLeft);
            g.hud.OpenDaily(); yield return Wait(0.8f); yield return Shot("daily");
            mc0 = Save.D.coins;
            g.hud.ClaimDaily(1); yield return Wait(0.8f); yield return Shot("daily_claimed");
            Debug.Log("[MonetTest] daily: coins +" + (Save.D.coins - mc0) + " available=" + Daily.Available + " next=" + Daily.Index);
            g.hud.OpenPacks(); yield return Wait(0.6f); yield return Shot("packs");
            mg0 = Save.D.gems;
            Store.Buy(Store.Packs[0], ok => Debug.Log("[MonetTest] starter bought=" + ok + " gems +" + (Save.D.gems - mg0) + " king costume=" + Save.D.costumes.Contains(5)));
            g.hud.OpenPacks(); yield return Wait(0.6f); yield return Shot("packs_owned");
            g.hud.OpenPiggy(); yield return Wait(0.6f); yield return Shot("piggy");
            mc0 = Save.D.coins; mg0 = Save.D.gems;
            int pig = Store.OpenPiggy();
            Debug.Log("[MonetTest] piggy opened: got " + pig + " coins +" + (Save.D.coins - mc0) + " gems " + (Save.D.gems - mg0) + " left in piggy=" + Save.D.piggy);
            Save.D.piggy = 900; Save.D.gems = 40;
            g.hud.OpenPiggy(); yield return Wait(0.6f); yield return Shot("piggy_low");
            Debug.Log("[MonetTest] piggy below minimum: got " + Store.OpenPiggy());
            g.hud.OpenBoost(); yield return Wait(0.6f); yield return Shot("income");
            int mp0 = g.PriceOf(Item.Carrot); g.incomeBoostT = 180; g.hud.Close();
            yield return Wait(0.5f); yield return Shot("income_on");
            Debug.Log("[MonetTest] carrot price " + mp0 + " -> " + g.PriceOf(Item.Carrot));
            // saves from older versions are converted and repaired, never thrown away
            var old = new SaveData { version = 1, piggy = 120, cows = 99, vehicle = 7, coins = 4321 };
            old.unlocked.Add("market"); old.unlocked.Add("ghost_island"); old.costumes.Add(999); old.workers.Add(42);
            bool mig; var conv = Save.Parse(JsonUtility.ToJson(old), out mig);
            Debug.Log("[SaveTest] v1 save: migrated=" + mig + " version=" + conv.version + " piggy 120 emeralds -> " + conv.piggy + " coins, cows 99 -> " + conv.cows + ", vehicle 7 -> " + conv.vehicle
                + ", coins kept=" + conv.coins + ", costumes=" + conv.costumes.Count + ", workers=" + conv.workers.Count + ", unlocked kept=" + conv.unlocked.Count);
            var part = Save.Parse("{\"version\":2,\"coins\":77,\"someFutureField\":5}", out mig);
            Debug.Log("[SaveTest] save with missing and unknown fields: migrated=" + mig + " coins=" + part.coins + " gems=" + part.gems + " cows=" + part.cows + " lists ok=" + (part.unlocked != null && part.store != null && part.costumes.Count == 1));
            Debug.Log("[SaveTest] unreadable text: " + (Save.Parse("not json at all", out mig) == null ? "rejected (kept aside, new game)" : "ACCEPTED?"));
            int un0 = Save.D.unlocked.Count; Save.D.unlocked.Add("ghost_island"); Save.D.pads.Add(new PadSave { id = "ghost_pad", paid = 5 });
            Debug.Log("[SaveTest] ids no longer on the map: pruned=" + g.world.PruneSave() + " unlocked " + un0 + " -> " + Save.D.unlocked.Count);
            // the interstitial that comes by itself after a while of play
            g.incomeBoostT = 0; Ads.Enabled = true; Ads.FirstAfter = 0; Ads.SinceAd = Ads.AutoGap - 3.6f;
            yield return Wait(1.4f); yield return Shot("ad_warning");
            Debug.Log("[MonetTest] before auto ad: showing=" + g.hud.AdShowing);
            yield return Wait(3f); yield return Shot("auto_ad");
            Debug.Log("[MonetTest] auto ad: showing=" + g.hud.AdShowing);
            yield return Wait(2.6f); g.hud.FinishTestAd(); yield return Wait(0.5f);
            Debug.Log("[MonetTest] after auto ad: showing=" + g.hud.AdShowing + " sinceAd=" + Ads.SinceAd.ToString("0.0"));
            Save.D.noAds = true; Ads.SinceAd = Ads.AutoGap - 1f; yield return Wait(2.5f);
            Debug.Log("[MonetTest] with remove-ads owned: showing=" + g.hud.AdShowing);
            Ads.Enabled = false;
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "6")
        {
            // shake every fruit tree with an empty bag: each must give all of its fruit
            g.AddCoins(42000); g.world.UnlockAll();
            Save.D.capLvl = 8;
            yield return Wait(0.5f);
            foreach (var t in g.world.trees)
            {
                while (g.player.inv.Count > 0) g.player.inv.Pop();
                yield return Near(t.transform.position, 1.0f, 1.6f);
                g.StartMini(t);
                for (int i = 0; i < 30 && g.state == Game.State.Mini; i++) { g.TapMini(); yield return Wait(0.12f); }
                yield return Wait(2.2f);
                Debug.Log("[TreeTest] " + t.item + ": got " + g.player.inv.CountOf(t.item));
            }
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "2")
        {
            // barn tiers only
            g.AddCoins(42000); g.world.UnlockAll();
            yield return Wait(0.5f);
            Teleport(g.world.barn.hirePos.x + 1.5f, g.world.barn.hirePos.z - 1.2f);
            yield return Wait(0.6f);
            yield return Shot("barn_lvl0");
            foreach (int lv in new[] { 1, 3, 5, 6, 8 }) { Save.D.storeLvl = lv; g.world.barn.Refresh(); yield return Wait(0.9f); yield return Shot("barn_lvl" + lv); }
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "1") { yield return Goto(9.4f, 9.6f); yield return Wait(0.6f); yield return Shot("signs"); Quit(); yield break; }

        yield return Goto(9.4f, 9.6f);
        yield return Wait(0.6f);
        yield return Shot("signs");

        // jump ahead: own everything
        g.AddCoins(42000); g.AddBlocks(157); g.AddGems(170);
        g.world.UnlockAll();
        foreach (var fl in g.world.fields) fl.ForceRipe();
        g.world.SpawnPickup(false); g.world.SpawnPickup(true);
        yield return Wait(0.6f);
        Teleport(6.4f, 2.2f);
        yield return Wait(0.5f);
        yield return Shot("main_island");

        // fruit trees
        FruitTree orange = null, peach = null, palm = null;
        foreach (var t in g.world.trees) { if (t.item == Item.Coconut) palm = t; else if (t.item == Item.Peach) peach = t; else if (t.item == Item.Orange) orange = t; }
        yield return Near(peach.transform.position, 1.3f, 2.0f);
        yield return Shot("peach_tree");
        yield return Near(orange.transform.position, 1.0f, 1.6f);
        g.StartMini(orange);
        for (int i = 0; i < 26; i++) { g.TapMini(); yield return Wait(0.12f); if (i == 9) yield return Shot("tree_shake"); }
        yield return Wait(1.6f);
        yield return Shot("tree_timer");

        // barn, workers, storage
        Vector3 hp = g.world.barn.hirePos;
        Teleport(hp.x, hp.z);
        yield return Wait(0.8f);
        yield return Shot("barn_panel");
        for (int i = 0; i < Barn.Crops.Length; i++) { Save.D.workers.Add(i); g.world.SpawnWorker(i, i == 0); }
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        Teleport(9f, 14.8f);
        yield return Wait(30f);
        Debug.Log("[WorkerTest] after 30 s: storage=" + Barn.Count + "/" + Barn.Cap + " carrot field phase=" + g.world.fields[0].phase + " empty=" + g.world.fields[0].empty + " dry=" + g.world.fields[0].dry);
        yield return Near(g.world.barn.storePos, 1.3f, 1.8f);
        yield return Wait(1.2f);
        yield return Shot("storage");
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        g.hud.Close();
        Teleport(g.world.barn.hirePos.x + 1.5f, g.world.barn.hirePos.z - 1.2f);
        foreach (int lv in new[] { 2, 4, 6, 8 })
        {
            Save.D.storeLvl = lv; g.world.barn.Refresh();
            yield return Wait(0.9f);
            yield return Shot("storage_lvl" + lv);
        }

        // beehives: by hand, then with the beekeeper
        var ap = g.world.apiary;
        while (g.player.inv.Count > 0) g.player.inv.Pop();      // the storage shots above fill the bag
        foreach (var h in ap.hives) h.ready = true;
        yield return Near(ap.hives[1].transform.position, 1.0f, 1.3f);
        yield return Wait(0.5f);
        yield return Shot("hive_ready");
        g.ActionDown(); g.ActionUp();
        yield return Wait(1.2f);
        Debug.Log("[HiveTest] by hand: honey in bag=" + g.player.inv.CountOf(Item.Honey));
        Teleport(ap.ringPos.x, ap.ringPos.z);
        yield return Wait(0.8f);
        yield return Shot("apiary_panel");
        ap.Hire();
        g.hud.Close();
        foreach (var h in ap.hives) h.ready = true;
        yield return Wait(9f);
        Debug.Log("[HiveTest] beekeeper: jars on table=" + ap.table.Count);
        yield return Shot("beekeeper");
        // a full table sends him to the barn
        int before = Barn.Count;
        ap.table.Fill();
        yield return Wait(5f);
        yield return Shot("beekeeper_carrying");
        yield return Wait(22f);
        Debug.Log("[HiveTest] full table: jars on table=" + ap.table.Count + " storage +" + (Barn.Count - before));
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "5") { Quit(); yield break; }
        while (g.player.inv.Count > 0) g.player.inv.Pop();

        // every crop field
        foreach (var fl in g.world.fields)
        {
            if (fl.crop == Item.Carrot || fl.crop == Item.Strawberry) continue;
            fl.ForceRipe();
            Teleport(fl.center.x - fl.w * 0.5f + 0.4f, fl.center.z - fl.h * 0.5f - 0.5f);
            yield return Wait(0.6f);
            yield return Shot("field_" + fl.crop);
        }

        // drink factories: panel first, then running with a hired island worker
        foreach (var fac in g.world.factories)
        {
            Teleport(fac.ringPos.x, fac.ringPos.z);
            yield return Wait(0.8f);
            yield return Shot("factory" + fac.index + "_panel");
            fac.Stock = 12; Save.D.factoryLvl[fac.index] = fac.index; fac.Rebuild(false);
            g.hud.Close();
            Teleport(fac.ringPos.x + 3.6f, fac.ringPos.z - 0.6f);
            yield return Wait(9f);
            Debug.Log("[FactoryTest] " + fac.index + ": bottles on shelf=" + fac.shelf.Count + " stock=" + fac.Stock);
            yield return Shot("factory" + fac.index);
        }

        // one fruit tree per island
        foreach (var t in g.world.trees)
        {
            if (t.item == Item.Orange || t.item == Item.Peach) continue;
            yield return Near(t.transform.position, 1.3f, 2.0f);
            yield return Shot("tree_" + t.item);
        }

        // hens
        foreach (var pen in g.world.pens)
        {
            if (pen.kind != 0) continue;
            Teleport(pen.ringPos.x, pen.ringPos.z);
            yield return Wait(0.8f);
            yield return Shot("coop_panel");
            while (pen.Count < pen.Max) pen.Buy();
        }
        // duck & goose farm, fish farm: panel, then everything bought and a farm hand hired
        foreach (var farm in g.world.farms)
        {
            Teleport(farm.ringPos.x, farm.ringPos.z);
            yield return Wait(0.8f);
            yield return Shot("farm" + farm.kind + "_panel");
            foreach (var pen in farm.pens) while (pen.Count < pen.Max) pen.Buy();
            if (farm.kind == 1) { Save.D.salmon = 4; }
            farm.Hire();
            foreach (var src in farm.sources) src.Fill();
            g.hud.Close();
            Teleport(farm.ringPos.x + 1.2f, farm.ringPos.z + 0.2f);
            yield return Wait(4.5f);
            yield return Shot("farm" + farm.kind);
        }
        // rod fishing at the ice pool
        Vector3 fs = g.world.fishings[0].standPos;
        Teleport(fs.x, fs.z);
        yield return Wait(0.5f);
        g.ActionDown(); g.ActionUp();
        yield return Wait(0.9f);
        for (int tries = 0; tries < 2; tries++)
        {
            float w = 0;
            while (g.world.fishings[0].state != 2 && w < 7f) { w += Time.deltaTime; yield return null; }
            if (tries == 0) yield return Shot("fishing_bite");
            g.ActionDown(); g.ActionUp();
            yield return Wait(1.2f);
            g.ActionDown(); g.ActionUp();
            yield return Wait(0.6f);
        }
        yield return Wait(14f);
        Teleport(11.6f, 18.6f);
        yield return Wait(1.0f);
        yield return Shot("farmhand_at_barn");

        // cows and the milking machine
        Vector3 cr = g.world.cowPen.ringPos;
        Teleport(cr.x, cr.z);
        yield return Wait(0.7f);
        yield return Shot("cow_panel");
        // with the single starting cow: milk by hand, then by machine, and log what came out
        g.hud.Close();
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        var c0 = g.world.cowPen.cows[0];
        c0.ready = true;
        Teleport(c0.transform.position.x - 0.3f, c0.transform.position.z + 1.3f);
        yield return Wait(0.6f);
        Debug.Log("[CowTest] cows=" + g.world.cowPen.cows.Count + " action=" + g.player.action + " near=" + (g.player.nearCow != null) + " popup=" + g.hud.PopupOpen);
        yield return Shot("first_cow");
        g.ActionDown(); g.ActionUp();
        yield return null;
        Debug.Log("[CowTest] state after press=" + g.state);
        for (int i = 0; i < 24; i++) { g.TapMini(); yield return Wait(0.12f); }
        yield return Wait(2.2f);
        Debug.Log("[CowTest] by hand: milk in bag=" + g.player.inv.CountOf(Item.Milk));
        c0.ready = true;
        yield return Wait(0.5f);
        Debug.Log("[CowTest] second time action=" + g.player.action);
        Debug.Log("[CowTest] machine owned=" + CowPen.HasMachine + " (second button hidden until it is bought)");
        Teleport(cr.x, cr.z);
        yield return Wait(0.7f);
        yield return Shot("cow_panel_nomachine");
        Save.D.machineLvl = 1; g.world.cowPen.Sync(true);
        g.hud.Close();
        Teleport(c0.transform.position.x - 0.3f, c0.transform.position.z + 1.3f);
        yield return Wait(0.6f);
        g.ActionAlt();
        yield return Wait(9f);
        Debug.Log("[CowTest] by machine: milking=" + c0.milking + " ready=" + c0.ready + " bag=" + g.player.inv.CountOf(Item.Milk));
        Teleport(cr.x, cr.z);
        yield return Wait(0.5f);
        Save.D.cows = 3; g.world.cowPen.Sync(true);
        yield return Wait(0.5f);
        foreach (var c in g.world.cowPen.cows) c.ready = true;
        Vector3 cow = g.world.cowPen.cows[1].transform.position;
        Teleport(cow.x - 0.3f, cow.z + 1.3f);
        yield return Wait(0.6f);
        yield return Shot("milk_buttons");
        g.ActionAlt();
        yield return Wait(1.8f);
        yield return Shot("milking_machine");
        yield return Wait(5f);
        cow = g.world.cowPen.cows[0].transform.position;
        Teleport(cow.x - 0.3f, cow.z + 1.3f);
        yield return Wait(0.5f);
        g.ActionDown(); g.ActionUp();
        for (int i = 0; i < 24; i++) { g.TapMini(); yield return Wait(0.12f); if (i == 8) yield return Shot("milking_hand"); }
        yield return Wait(1.6f);
        Save.D.milker = true; Save.D.machineLvl = 1; g.world.cowPen.Sync(true);
        foreach (var c in g.world.cowPen.cows) c.ready = true;
        yield return Wait(5f);
        yield return Shot("milker");
        while (g.player.inv.Count > 0) g.player.inv.Pop();

        // wheat: the field as bought, then fully expanded; drive the tractor, unload, then the upgrade panel
        Teleport(26.2f, 20.6f);
        yield return Wait(0.5f);
        yield return Shot("wheat_start");
        Vector3 tp0 = g.world.tractor.transform.position;
        Save.D.wheatLvl = 2; g.world.wheat.SetLevel(true);
        Teleport(33.6f, 16.2f);
        yield return Wait(0.6f);
        yield return Shot("wheat_expanded");
        Teleport(tp0.x - 0.9f, tp0.z - 0.6f);
        g.world.wheat.ForceRipe();
        Vector3 tp = g.world.tractor.transform.position;
        Teleport(tp.x - 0.9f, tp.z - 0.6f);
        yield return Wait(0.5f);
        yield return Shot("wheat_island");
        g.ActionDown(); g.ActionUp();
        yield return Wait(0.3f);
        for (int row = 0; row < 3; row++)
        {
            yield return Goto(row % 2 == 0 ? 34.4f : 27.6f, 19.2f + row * 2.2f, 6f);
            if (row == 0) yield return Shot("tractor_mowing");
            yield return Goto(row % 2 == 0 ? 34.4f : 27.6f, 21.4f + row * 2.2f, 3f);
        }
        yield return Goto(26.6f, 23.6f, 6f);
        yield return Wait(2.5f);
        g.ActionDown(); g.ActionUp();
        yield return Wait(0.3f);
        yield return Goto(26.2f, 24.6f, 3f);
        yield return Wait(2.2f);
        Teleport(23.95f, 22.3f);
        yield return Wait(0.8f);
        yield return Shot("wheat_panel");

        // bakery: bread only; a hired helper carries a full shelf to the barn
        Vector3 br = g.world.bakery.ringPos;
        Teleport(br.x, br.z);
        yield return Wait(4f);
        yield return Shot("bakery_panel");
        g.hud.Close();
        Teleport(br.x + 2.2f, br.z - 0.2f);
        yield return Wait(1.6f);
        yield return Shot("bakery_bar");
        // every kind of staff takes a full shelf to the barn storage
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        Teleport(9f, 14.6f);
        yield return Wait(0.5f);
        g.world.bakery.Hire();
        foreach (var pen in g.world.pens) if (pen.kind == 0) pen.HireWorker();
        Save.D.milker = true; if (Save.D.machineLvl == 0) Save.D.machineLvl = 1; g.world.cowPen.Sync(true);
        int honey0 = 0, c0n = Barn.Count;
        foreach (var pr in g.world.producers) if (pr.interval <= 0 || pr.item == Item.Egg) pr.Fill();
        yield return Wait(45f);
        var seen = new System.Collections.Generic.Dictionary<Item, int>();
        foreach (int it in Save.D.store) { int n; seen.TryGetValue((Item)it, out n); seen[(Item)it] = n + 1; }
        string got = "";
        foreach (var kv in seen) got += kv.Key + "=" + kv.Value + " ";
        Debug.Log("[HaulTest] storage " + c0n + " -> " + Barn.Count + " : " + got + (honey0 == 0 ? "" : ""));
        yield return Shot("haul_barn");
        // offline earnings: everything is hired by now
        g.hud.Close(); Teleport(3.2f, 2.6f); yield return Wait(0.6f); g.hud.Close();
        Debug.Log("[OfflineTest] staff produce " + Offline.RatePerMinute().ToString("0") + " coins a minute while playing");
        Offline.Simulate(60); Debug.Log("[OfflineTest] 1 min away: pending=" + Offline.PendingCoins);
        Offline.Simulate(30 * 60); Debug.Log("[OfflineTest] 30 min away: pending=" + Offline.PendingCoins);
        int oc0 = Save.D.coins;
        yield return Wait(0.8f); yield return Shot("offline");
        Debug.Log("[OfflineTest] window open=" + g.hud.PopupOpen + " pending now=" + Offline.PendingCoins);
        g.hud.Close(); yield return Wait(0.5f);
        Debug.Log("[OfflineTest] claimed: coins +" + (Save.D.coins - oc0));
        Offline.Simulate(9 * 3600); int capped = Offline.PendingCoins; yield return Wait(0.8f); yield return Shot("offline_max");
        Debug.Log("[OfflineTest] 9 h away (capped at " + (Offline.MaxSeconds / 3600f) + " h): pending=" + capped);
        g.hud.Close(); yield return Wait(0.4f);
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "7") { Quit(); yield break; }
        while (g.player.inv.Count > 0) g.player.inv.Pop();

        // animal island overview, palm on the sand
        Teleport(21.6f, 4.2f);
        foreach (var p in g.world.producers) if (p.interval > 0) p.Fill();
        yield return Wait(1.0f);
        yield return Shot("animal_island");
        yield return Near(palm.transform.position, 1.3f, 2.0f);
        yield return Shot("palm_sand");

        g.StartRain(20f);
        Teleport(6f, 2.6f);
        yield return Wait(2.5f);
        yield return Shot("rain");
        g.raining = false;
        Save.D.vehicles.AddRange(new[] { 0, 1, 2, 3 });
        for (int v = 1; v <= 3; v++)
        {
            g.player.SetVehicle(v);
            yield return Goto(v % 2 == 1 ? 3.2f : 6.0f, 1.9f);
            yield return Shot("vehicle" + v);
        }
        g.hud.OpenBike();
        yield return Wait(0.6f);
        yield return Shot("garage");
        g.hud.Close();
        g.player.SetVehicle(-1);

        g.ToggleMap();
        yield return Wait(2.4f);
        yield return Shot("map");
        g.ToggleMap();
        yield return Wait(1.2f);

        g.hud.OpenShop();
        yield return Wait(0.6f);
        yield return Shot("shop");
        g.hud.OpenSettings();
        yield return Wait(0.6f);
        yield return Shot("settings");
        Save.D.costumes.AddRange(new[] { 1, 4, 5, 9, 10 });
        g.hud.OpenCostumes();
        yield return Wait(0.6f);
        yield return Shot("costumes");
        g.hud.Close();

        Debug.Log("[AutoShot] done");
        Quit();
    }

    static int[] ev;

    static void Quit()
    {
        if (ev != null) Debug.Log("[EventTest] sold=" + ev[0] + " (for " + ev[1] + " coins) harvested by player=" + ev[2] + " by workers=" + ev[3] + " produced=" + ev[4] + " fish=" + ev[5]
            + " tree fruit=" + ev[6] + " unlocked=" + ev[7] + " crop level-ups=" + ev[8] + " piggy changes=" + ev[9] + " rewarded ads=" + ev[10] + " toasts=" + ev[11]);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(0);
#else
        Application.Quit();
#endif
    }
}
#endif
