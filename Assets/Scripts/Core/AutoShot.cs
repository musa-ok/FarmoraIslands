#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Development bot: when the FARM_AUTOSHOT environment variable names a folder, it plays through
/// the game on its own and writes screenshots there. Never active in a normal run.
/// </summary>
public partial class AutoShot : MonoBehaviour
{
    static int W = 540, H = 1170;      // FARM_SIZE=WxH renders at another screen shape
    static string dir;
    RenderTexture rt;
    Game g;
    int shotIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        dir = Environment.GetEnvironmentVariable("FARM_AUTOSHOT");
        if (string.IsNullOrEmpty(dir)) return;
        DayNight.Frozen = true;         // the bot keeps the light at noon so that its pictures compare
        Save.Disabled = true;
        Game.SkipIntro = Environment.GetEnvironmentVariable("FARM_QUICK") != "4" && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FARM_TRAILER"));
        Ending.Auto = false;        // the ending plays only where a test asks for it
        Ads.Enabled = false;
        Application.runInBackground = true;        // (a test keeps going while its window is behind others)
        var go = new GameObject("AutoShot");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoShot>();
    }

    IEnumerator Shot(string name, Action before = null)
    {
        yield return null;
        if (before != null) { before(); Canvas.ForceUpdateCanvases(); }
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

    /// <summary>A picture from straight above of a w by h piece of the world around (cx, cz), for looking at the layout.</summary>
    IEnumerator TopShot(string name, float cx, float cz, float w, float h, int px = 40)
    {
        yield return null;
        var cam = g.rig.cam;
        var big = new RenderTexture(Mathf.RoundToInt(w * px), Mathf.RoundToInt(h * px), 24);
        var oldTarget = cam.targetTexture; Vector3 oldPos = cam.transform.position; Quaternion oldRot = cam.transform.rotation; bool oldOrtho = cam.orthographic; float oldSize = cam.orthographicSize;
        cam.targetTexture = big; cam.orthographic = true; cam.orthographicSize = h * 0.5f;
        cam.transform.position = new Vector3(cx, 40f, cz); cam.transform.rotation = Quaternion.Euler(90f, 0, 0);
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = big;
        var tex = new Texture2D(big.width, big.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, big.width, big.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = oldTarget; cam.orthographic = oldOrtho; cam.orthographicSize = oldSize; cam.transform.position = oldPos; cam.transform.rotation = oldRot;
        File.WriteAllBytes(Path.Combine(dir, "top_" + name + ".png"), tex.EncodeToPNG());
        Destroy(tex); big.Release(); Destroy(big);
        Debug.Log("[AutoShot] top " + name);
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
    string econDoing = "-", econAvoid = ""; Vector3 econLast; float econMoved, econAvoidUntil; int econStuck;
    IEnumerator Econ(float minutes)
    {
        float t0 = Time.time, limit = minutes * 60f, lastReport = 0;
        int lastEarned = 0;
        var owned = new System.Collections.Generic.HashSet<string>();
        int orderCoins = 0;
        bool econUpgrades = Environment.GetEnvironmentVariable("FARM_ECON_UP") == "1";
        System.Action<string> log = m => Debug.Log("[Econ] " + Clock(Time.time - t0) + "  " + m + "   (coins " + Save.D.coins + ", blocks " + Save.D.blocks + ")");
        // what was sold and what the workers cut, thing by thing (to see what each island brings in a minute)
        var soldN = new int[Balance.ItemCount]; var soldC = new long[Balance.ItemCount]; var cutN = new int[Balance.ItemCount];
        GameEvents.ItemSold += (it, c) => { soldN[(int)it]++; soldC[(int)it] += c; };
        GameEvents.CropHarvested += (it, n2, byPlayer) => cutN[(int)it] += n2;
        if (Environment.GetEnvironmentVariable("FARM_ECON_ALL") == "1")
        {
            // a farm with everything open and its staff hired and half trained: what does each part of it earn?
            g.world.UnlockAll();
            for (int i = 0; i < Balance.Crops.Length; i++) if (Balance.CropGrown(i) && !Save.D.workers.Contains(i)) { Save.D.workers.Add(i); g.world.SpawnWorker(i, false); }
            Save.D.henWorker = Save.D.sheepWorker = Save.D.fowlWorker = Save.D.fishWorker = Save.D.bakeryWorker = true;
            Save.D.capLvl = 5; Save.D.storeLvl = 6; Save.D.level = 30;
            log("ALL OPEN: " + Save.D.unlocked.Count + " things, " + g.world.workers.Count + " field workers, " + g.world.fields.Count + " fields, " + g.world.factories.Count + " factories, " + g.world.trees.Count + " trees");
            yield return Wait(2f);
        }
        while (Time.time - t0 < limit)
        {
            float now = Time.time - t0;
            // windows that come up by themselves (the starter offer, "rate the game") are closed, as a player would
            if (g.hud.PopupOpen) { g.hud.Close(); yield return null; yield return null; }
            // a bot that has stood on one spot for half a minute is stuck (boxed in by something just built, or sent
            // somewhere it cannot walk to): it is put back at the first field, and the errand it was on is left for a while
            if ((g.player.transform.position - econLast).sqrMagnitude > 0.25f) { econLast = g.player.transform.position; econMoved = now; }
            else if (now - econMoved > 30f)
            {
                var f0 = g.world.fields[0];
                Teleport(f0.center.x - f0.w * 0.5f - 0.8f, f0.center.z);
                econStuck++; econAvoid = econDoing; econAvoidUntil = now + 120f; econMoved = now; econLast = g.player.transform.position;
                log("UNSTUCK (was doing: " + econDoing + ")");
                yield return null;
            }
            foreach (string id in Save.D.unlocked) if (owned.Add(id)) log("UNLOCK " + id);
            if (now - lastReport >= 60f)
            {
                lastReport = now;
                log("income last minute: " + (Game.TotalEarned - lastEarned) + "   workers " + Save.D.workers.Count + "  bag " + g.player.inv.Cap + "  LEVEL " + Progress.Level + "  [" + g.state + (g.hud.PopupOpen ? " popup" : "") + (InputCtl.Locked ? " locked" : "") + ", carrying " + g.player.inv.Count + " (" + g.player.inv.SellableCount + " to sell), at " + g.player.transform.position.x.ToString("0.0") + "," + g.player.transform.position.z.ToString("0.0") + ", doing " + econDoing + "]");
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
            if (Upgrades.Level(Up.Bag) < 3 && Save.D.coins >= Upgrades.Cost(Up.Bag) * 2 && Upgrades.Buy(Up.Bag)) log("backpack lvl " + Save.D.capLvl);

            // orders that can be filled, and anything waiting to be collected
            for (int oi2 = 0; oi2 < Orders.List.Count; oi2++)
                if (Orders.CanDeliver(oi2)) { var od = Orders.List[oi2]; string what = (Item)od.item + " x" + od.count + " for " + od.coins; if (Orders.Deliver(oi2)) { orderCoins += od.coins; log("ORDER " + what); } }
            for (int qi = 0; qi < Quests.List.Count; qi++) if (Quests.Claim(qi)) log("QUEST claimed");
            if (Quests.ClaimBonus()) log("QUEST bonus");
            for (int ai = 0; ai < Balance.Achievements.Length; ai++) while (Achievements.Claim(ai)) log("ACHIEVEMENT " + Balance.Achievements[ai].name);
            if (econUpgrades)
                foreach (Up u in Enum.GetValues(typeof(Up)))
                    if (u != Up.Bag && Upgrades.Locked(u) == null && !Upgrades.Maxed(u) && Save.D.coins >= Upgrades.Cost(u) * 3 && Upgrades.Buy(u)) log("UPGRADE " + u + " " + Upgrades.Level(u));

            // sell when loaded
            bool anyRipe = false; foreach (var f in g.world.fields) if (f.phase == Field.Phase.Harvest && !g.world.HasWorker(f.crop)) anyRipe = true;
            Market m = g.world.NearestMarket(pl.transform.position);
            if (m != null && pl.inv.SellableCount > 0 && (!pl.inv.HasSpace || pl.inv.SellableCount >= pl.inv.Cap * 0.7f || !anyRipe))
            {
                econDoing = "sell";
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
                    econDoing = "buy " + best.id;
                    yield return Walk(spot);
                    float w = 0; while (best != null && g.world.pads.Contains(best) && w < 8f) { w += Time.deltaTime; yield return null; }
                    // (a pad the bot cannot quite stand on, such as one on a bridge: it is paid for and built all the same, as a player would)
                    if (best != null && g.world.pads.Contains(best) && best.Affordable && g.Spend(best.cur, best.cost)) { g.world.CompletePad(best); log("BOUGHT (from beside it) " + best.id); }
                    yield return Wait(1.2f);
                    continue;
                }
                // (no place found to stand beside it, such as a pad on a bridge: a player walks onto it; the bot pays and builds)
                if (g.Spend(best.cur, best.cost)) { g.world.CompletePad(best); log("BOUGHT (pad out of the bot's reach) " + best.id); yield return Wait(1.2f); continue; }
            }

            // empty the barn storage
            if (g.world.barn != null && Barn.Count >= 10 && pl.inv.HasSpace && !(econAvoid == "barn" && now < econAvoidUntil))
            {
                Vector3 spot;
                if (StandNear(g.world.barn.storePos, 1.2f, 1.7f, out spot)) { econDoing = "barn"; yield return Walk(spot); foreach (var bk in Barn.Kinds) g.world.barn.Take(bk); yield return Wait(1.5f); continue; }      // (taken by hand, as from the barn's window)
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
                econDoing = "field " + todo.crop;
                yield return Walk(todo.center + new Vector3(-todo.w * 0.5f + 0.4f, 0, -todo.h * 0.5f + 0.5f));
                pl.autoAct = true;
                yield return Sweep(todo);
                pl.autoAct = false;
                continue;
            }

            // fruit trees while the crops grow
            FruitTree tree = null;
            if (!(econAvoid == "tree" && now < econAvoidUntil)) foreach (var t in g.world.trees) if (t.ripe && pl.inv.Free >= 4) tree = t;
            if (tree != null)
            {
                Vector3 spot;
                if (StandNear(tree.transform.position, 0.9f, 1.4f, out spot))
                {
                    econDoing = "tree";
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
            if (!(econAvoid == "producer" && now < econAvoidUntil)) foreach (var p in g.world.producers) if (p.Count >= 3 && pl.inv.HasSpace) prod = p;
            if (prod != null)
            {
                Vector3 spot;
                if (StandNear(prod.center, 0.8f, 1.3f, out spot)) { econDoing = "producer"; yield return Walk(spot); yield return Wait(1f); continue; }
            }
            yield return Wait(0.5f);
        }
        Debug.Log("[Econ] orders paid " + orderCoins + " of " + Game.TotalEarned + " earned; level " + Progress.Level + " gems " + Save.D.gems);
        {
            float mins = Mathf.Max(1f, (Time.time - t0) / 60f); string per = "";
            for (int i = 0; i < Balance.ItemCount; i++) if (soldN[i] > 0 || cutN[i] > 0) per += (Item)i + " sold " + soldN[i] + " for " + soldC[i] + " (" + (soldC[i] / mins).ToString("0") + "/min, " + (soldN[i] / mins).ToString("0.0") + " a min)" + (cutN[i] > 0 ? " cut " + (cutN[i] / mins).ToString("0.0") + " a min" : "") + "; ";
            Debug.Log("[Econ] BY ITEM over " + mins.ToString("0") + " min: " + per);
        }
        Debug.Log("[Econ] the bot was stuck and put back " + econStuck + " times");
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
        if (!string.IsNullOrEmpty(econ)) { g.rig.cam.enabled = false; Time.captureFramerate = 15; Application.targetFrameRate = 5000; QualitySettings.vSyncCount = 0;       // (as many frames a second as the machine can: hours of play in minutes)
            yield return Econ(float.Parse(econ, System.Globalization.CultureInfo.InvariantCulture)); Quit(); yield break; }
        string size = Environment.GetEnvironmentVariable("FARM_SIZE");
        if (!string.IsNullOrEmpty(size)) { var wh = size.Split('x'); W = int.Parse(wh[0]); H = int.Parse(wh[1]); }
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        g.rig.cam.targetTexture = rt;
        g.hud.SetCamera(g.rig.cam, W, H);
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FARM_TRAILER"))) { yield return Trailer(Environment.GetEnvironmentVariable("FARM_TRAILER")); Quit(); yield break; }
        if (Environment.GetEnvironmentVariable("FARM_STORESHOTS") == "1") { yield return StoreShots(); Quit(); yield break; }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "4")
        {
            // the opening: title, swoop, first hint
            // the opening: the studio's picture, the passage, the game's picture with its loading bar, then the camera comes down
            bool stShown = g.hud.StudioShowing; string stStages = ""; int stN = 0; float stT = 0;
            while (g.hud.StudioShowing && stN < 26)
            {
                yield return Wait(0.42f); stT += 0.42f;
                if (!g.hud.StudioShowing) break;
                stStages += g.hud.StudioStage; yield return Shot("opening_" + (stN++).ToString("00") + "_stage" + g.hud.StudioStage);
            }
            Debug.Log("[StudioTest] opening shown at the start=" + stShown + " (company " + Application.companyName + ", game " + Application.productName + "), stages seen " + stStages + ", it ended by itself after about " + stT.ToString("0.0") + "s, the game still in its opening=" + (g.state == Game.State.Intro));
            yield return Wait(0.3f); yield return Shot("intro_title");
            Debug.Log("[StudioTest] after the fade the opening is gone=" + (g.hud.transform.Find("studio") == null));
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

        // land first, then the field on it (suites that are not about the tutorial play with it finished: it would hold these purchases up)
        { string tq = Environment.GetEnvironmentVariable("FARM_QUICK"); if (tq != "4" && tq != "12" && tq != "30") { Save.D.tutStep = Tutorial.Steps; Save.Dirty(); } }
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
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "31")
        {
            // the special offers: each window, what buying gives, the order of the ladder, the king'wS draws, one plus six, the endless chains, the pop-up rules
            Services.C.testMode = true;         // (the stand-in store sells for free only in test mode; services.json has it off for the stores)
            yield return Wait(3.2f); g.hud.Close();
            System.Action<string> dClick = path => { var tr = g.hud.transform.Find("safe/popups/" + path); if (tr != null) { var bt = tr.GetComponent<UnityEngine.UI.Button>(); if (bt != null) bt.onClick.Invoke(); } else Debug.Log("[DealTest] MISSING " + path); };
            System.Func<string> purse = () => Save.D.coins + " coins, " + Save.D.gems + " gems, " + Cards.Tickets + " tickets, chests " + Chests.Owned(ChestKind.Wood) + "/" + Chests.Owned(ChestKind.Silver) + "/" + Chests.Owned(ChestKind.Gold);
            Debug.Log("[DealTest] a button on the screen=" + (g.hud.transform.Find("safe/main/deals") != null));
            g.hud.OpenDealsHub(); yield return Wait(0.8f); yield return Shot("deals_a_hub");
            // the harvest offer
            g.hud.OpenDeal("harvest"); yield return Wait(1.2f); yield return Shot("deals_b_harvest");
            string wB0 = purse(); dClick("popup_deal_harvest/win/buy"); yield return Wait(1.2f);
            Debug.Log("[DealTest] harvest offer: was on, " + wB0 + " -> " + purse() + " | over=" + !Deals.HarvestOn + ", window closed=" + !g.hud.PopupOpen);
            // the ladder: step 3 cannot come before 1; five bought, the sixth free; then a new week, all at once
            g.hud.OpenDeal("ladder"); yield return Wait(1.0f); yield return Shot("deals_c_ladder");
            Debug.Log("[DealTest] ladder all at once: on=" + Deals.LadderAllOn + ", %" + Deals.LadderAllPercent() + " more, " + Store.Find("ladder_all").price);
            bool wSkip = true; Store.Buy(Deals.LadderPack(3), ok => wSkip = ok);
            string wFree = "";
            for (int wS = 1; wS <= 6; wS++) { wFree += Deals.LadderFree(wS) ? wS + " " : ""; dClick("popup_ladder/win/step" + wS + "/buy"); yield return Wait(0.7f); if (wS == 1) { Debug.Log("[DealTest] after the free first step: all at once still on=" + Deals.LadderAllOn + " (%" + Deals.LadderAllPercent() + ")"); yield return Shot("deals_d0_ladder_after_free"); } if (wS == 2) { Debug.Log("[DealTest] after a paid step: all at once on=" + Deals.LadderAllOn); yield return Shot("deals_d_ladder_two"); } }
            yield return Wait(0.3f); yield return Shot("deals_e_ladder_done");
            Debug.Log("[DealTest] ladder: free steps " + wFree + "| a free step can be bought for money=" + Deals.CanBuy(Deals.LadderPack(1)));
            Debug.Log("[DealTest] ladder: step 3 wFirst allowed=" + wSkip + " | after five bought and the free one: step " + Deals.LadderStep + " | " + purse());
            Save.D.dLadderWeek = -1; g.hud.OpenDeal("ladder"); yield return Wait(0.8f);
            string wB1 = purse(); dClick("popup_ladder/win/all"); yield return Wait(0.9f);
            Debug.Log("[DealTest] ladder all at once: step " + Deals.LadderStep + " | " + wB1 + " -> " + purse());
            g.hud.Close(); yield return Wait(0.4f);
            // the king'wS board: four draws (the fourth pays a bonus)
            g.hud.OpenDeal("king"); yield return Wait(1.0f); yield return Shot("deals_f_king");
            string wB2 = purse();
            bool wKf = Deals.KingFree;
            for (int wD = 0; wD < 4; wD++) { dClick("popup_king/win/draw"); yield return Wait(1.3f); if (wD == 0) yield return Shot("deals_g_king_spin"); yield return Wait(3.0f); }
            Debug.Log("[DealTest] king: a free draw on a new board=" + wKf + ", still free after drawing=" + Deals.KingFree);
            yield return Shot("deals_h_king_after");
            Debug.Log("[DealTest] king: 4 draws, prizes left " + Deals.KingLeft + "/" + Deals.KingTiles + ", picks " + Deals.KingPicks + " | " + wB2 + " -> " + purse());
            { int[] wFirst = new int[Deals.KingTiles]; for (int wR = 0; wR < 6000; wR++) { Save.D.dKingTaken = 0; Save.D.dKingPicks = 1; bool wBo; int wPk = Deals.KingDraw(out wBo); if (wPk >= 0) wFirst[wPk]++; } string wFl = ""; foreach (int wF in wFirst) wFl += (100f * wF / 6000).ToString("0.0") + " "; Debug.Log("[DealTest] king: which prize the wFirst draw gives over 6000 boards (each should be ~8.3%): " + wFl); Save.D.dKingTaken = 0; Save.D.dKingPicks = 0; }
            g.hud.Close(); yield return Wait(0.4f);
            // one plus six
            g.hud.OpenDeal("one6"); yield return Wait(1.0f); yield return Shot("deals_i_one6");
            bool wEarly = Deals.ClaimOne6();
            string wB3 = purse(); dClick("popup_one6/win/buy"); yield return Wait(0.9f);
            for (int wI = 0; wI < 6; wI++) { dClick("popup_one6/win/free" + wI + "/claim" + wI); yield return Wait(0.6f); if (wI == 2) yield return Shot("deals_j_one6_three"); }
            Debug.Log("[DealTest] one plus six: a free one before buying=" + wEarly + " | bought and all six taken: " + Deals.One6Claimed + "/6 | " + wB3 + " -> " + purse());
            g.hud.Close(); yield return Wait(0.4f);
            // the endless chains: the harvest gives two cards a day (free, paid), the offer seven in a row (free cards a quarter of what they were)
            Debug.Log("[DealTest] free cards: harvest first " + Deals.EndCard(0, 0).gems + " gems " + Deals.EndCard(0, 0).coins + " coins | offer card 1 " + Deals.EndCard(1, 1).tickets + " ticket, card 2 " + Deals.EndCard(1, 2).gems + " gems | ladder1 " + Deals.LadderPack(1).gems + " gems " + Deals.LadderPack(1).coins + " coins, ladder4 " + Deals.LadderPack(4).gems + " gems");
            for (int wCh = 0; wCh < 2; wCh++)
            {
                g.hud.OpenDeal("endless" + wCh); yield return Wait(1.0f); yield return Shot("deals_k_endless" + wCh);
                string wB4 = purse(); int wBonusN = 0, wPaidN = 0;
                for (int wN = 0; wN < 7; wN++) { if (Deals.EndPaid(wCh, Deals.EndStep(wCh))) wPaidN++; int wPts0 = Deals.EndPoints(wCh); dClick("popup_endless" + wCh + "/win/card0/go"); yield return Wait(0.7f); if (Deals.EndPoints(wCh) < wPts0) wBonusN++; }
                yield return Shot("deals_l_endless" + wCh + "_after");
                if (wCh == 0) { string pat = ""; for (int pk = 0; pk < 8; pk++) pat += Deals.EndPaid(0, pk) ? "P" : "F"; Debug.Log("[DealTest] endless harvest pattern " + pat + " (first two free, then paid)"); }
                Debug.Log("[DealTest] endless " + wCh + ": cards taken (" + wPaidN + " paid), step " + Deals.EndStep(wCh) + ", points " + Deals.EndPoints(wCh) + "/" + Balance.DealEndlessGoal[wCh] + ", bonus bars " + wBonusN + " | " + wB4 + " -> " + purse());
                g.hud.Close(); yield return Wait(0.4f);
            }
            // how much more each offer gives
            string wPct = ""; foreach (var wPk in Store.Packs) if (wPk.deal && !string.IsNullOrEmpty(wPk.price)) wPct += wPk.id + " %" + Deals.BonusPercent(wPk) + "  ";
            Debug.Log("[DealTest] bonus percents: " + wPct);
            // no ads and the piggy bank as offers: their windows, what buying gives, and that they come up once a day
            {
                Save.D.level = Mathf.Max(Save.D.level, 3); Save.D.piggy = Store.PiggyMax; Save.D.dNoAdsDay = -1; Save.D.dPiggyDay = -1;
                bool nOn = Deals.NoAdsDue, pOn = Deals.PiggyDue;
                var nList = Deals.Active();
                g.hud.OpenDeal("piggy"); yield return Wait(1.2f); yield return Shot("deals_n_piggy");
                int gp0 = Save.D.gems; dClick("popup_deal_piggy/win/buy"); yield return Wait(1.2f);
                g.hud.OpenDeal("noads"); yield return Wait(1.2f); yield return Shot("deals_o_noads");
                dClick("popup_deal_noads/win/buy"); yield return Wait(1.2f);
                Debug.Log("[DealTest] offers due: piggy=" + pOn + " noads=" + nOn + " (chain starts " + string.Join(" ", nList.GetRange(0, Mathf.Min(3, nList.Count)).ToArray()) + ")"
                    + " | piggy bought: emeralds +" + (Save.D.gems - gp0) + ", piggy now " + Save.D.piggy + " | no ads bought=" + Save.D.noAds
                    + " | due again today: piggy=" + Deals.PiggyDue + " noads=" + Deals.NoAdsDue + " | countdown: " + Deals.LadderSeconds + "s to midnight, ladder/king reset daily");
                g.hud.Close(); yield return Wait(0.4f);
            }
            // the unicorn as an offer, the piggy bank's profit, the clocks of the pop-ups, promo codes, chests, settings
            {
                Save.D.pets.Remove(7); Save.D.packs.Remove("unicorn");
                bool uOn = Deals.UnicornOn;
                g.hud.OpenDeal("unicorn"); yield return Wait(1.2f); yield return Shot("deals_p_unicorn");
                dClick("popup_deal_unicorn/win/buy"); yield return Wait(1.2f);
                Debug.Log("[DealTest] unicorn: on=" + uOn + ", bought: owned=" + Save.D.pets.Contains(7) + ", still on=" + Deals.UnicornOn);
                g.hud.Close(); yield return Wait(0.4f);
                string pr = ""; foreach (int pv in new[] { 150, 250, 350, 500 }) { Save.D.piggy = pv; pr += pv + ": %" + Deals.PiggyProfitPercent() + "  "; }
                Debug.Log("[DealTest] piggy profit by emeralds in it: " + pr);
                Save.D.piggy = 300; g.hud.PiggyChanged(); g.hud.OpenDeal("piggy"); yield return Wait(1.2f); yield return Shot("deals_q_piggy_profit"); g.hud.Close(); yield return Wait(0.6f);
                // the clocks: when the game opens all come up in a row (done above); then one at random every 4 minutes, the piggy bank every 5
                Save.D.dLadderWeek = -1; Save.D.dKingRound = -1;
                string rnd = "";
                for (int rN = 0; rN < 4; rN++) { g.hud.DealClock(Balance.DealRandomEvery); yield return Wait(1.5f); string open = ""; foreach (Transform c in g.hud.transform.Find("safe/popups")) open += c.name.Replace("popup_", ""); rnd += open + " "; g.hud.Close(); yield return Wait(0.6f); }
                g.hud.DealClock(Balance.DealPiggyEvery); yield return Wait(1.5f); string pOpen = ""; foreach (Transform c in g.hud.transform.Find("safe/popups")) pOpen += c.name.Replace("popup_", ""); g.hud.Close(); yield return Wait(0.6f);
                Debug.Log("[DealTest] pop-ups: random every " + Balance.DealRandomEvery + "s -> " + rnd + "| piggy every " + Balance.DealPiggyEvery + "s -> " + pOpen + " | pool " + string.Join(" ", Deals.RandomPool().ToArray()));
                // promo codes
                Save.D.promoCodes.Clear();
                int pg0 = Save.D.gems; var r1 = Promo.Redeem(" farm50 "); int pg1 = Save.D.gems; var r2 = Promo.Redeem("FARM50"); var r3 = Promo.Redeem("NOPE");
                Debug.Log("[DealTest] promo: FARM50 " + r1 + " (+" + (pg1 - pg0) + "), again " + r2 + ", other " + r3);
                Save.D.promoCodes.Clear();
                g.hud.OpenPromo(); yield return Wait(0.8f);
                var inp = g.hud.transform.Find("safe/popups/popup_promo/win/box").GetComponent<UnityEngine.UI.InputField>(); inp.text = "FARM50"; yield return Wait(0.3f); yield return Shot("deals_r_promo");
                int pg2 = Save.D.gems; dClick("popup_promo/win/use"); yield return Wait(0.8f);
                Debug.Log("[DealTest] promo window: typed FARM50, emeralds +" + (Save.D.gems - pg2) + ", closed=" + !g.hud.PopupOpen);
                // chests: what fifty of each kind give on average
                string ch = "";
                for (int ck = 0; ck < 3; ck++) { int cc = 0, cgm = 0, ct = 0, cb = 0; Chests.Give((ChestKind)ck, 50); for (int cn = 0; cn < 50; cn++) { var lt = Chests.Open((ChestKind)ck); cc += lt.coins; cgm += lt.gems; ct += lt.tickets; cb += lt.boosts.Count; } ch += (ChestKind)ck + ": coins " + cc / 50 + " (unit " + Daily.CoinUnit + "), gems " + (cgm / 50f).ToString("0.00") + ", tickets " + ct + "/50, boosts " + cb + "/50 | "; }
                Debug.Log("[DealTest] chests: " + ch);
                // settings: graphics levels; the rate window; the HUD with the no-ads button and the piggy bank's dot
                string gf = ""; for (int gl = 0; gl < 3; gl++) { Gfx.Set(gl); gf += Loc.T("gfx" + gl) + " " + Application.targetFrameRate + "fps  "; }
                Gfx.Set(2);
                g.hud.OpenSettings(); yield return Wait(0.8f); yield return Shot("deals_s_settings");
                Debug.Log("[DealTest] graphics: " + gf + "| saved " + Save.D.gfx);
                g.hud.OpenRate(); yield return Wait(0.8f); yield return Shot("deals_t_rate"); g.hud.Close(); yield return Wait(0.6f);
                Save.D.noAds = false; Save.D.packs.Remove("noads");
                for (int ci = 0; ci < 6; ci++) g.player.inv.Add(ci % 2 == 0 ? Item.Carrot : Item.Wheat);
                yield return Wait(1.5f); yield return Shot("deals_u_hud");
                Debug.Log("[DealTest] hud: no-ads button=" + (g.hud.transform.Find("safe/main/noads") != null && g.hud.transform.Find("safe/main/noads").gameObject.activeSelf) + ", piggy dot=" + g.hud.transform.Find("safe/main/piggy/dot").gameObject.activeSelf
                    + " | prices: car " + Store.Find("car").price + ", noads " + Store.Find("noads").price + ", piggy " + Store.Find("piggy").price + ", unicorn " + Store.Find("unicorn").price + " | vehicles " + string.Join(",", System.Array.ConvertAll(Balance.VehicleCost, x => x.ToString())) + " | harbour " + Balance.HarborCost + " | starter offer hours " + Balance.OfferHours);
            }
            // the chain: all the offers that are on, one after the other, the next when one is closed
            {
                var wList = Deals.Active(); string wSeen = "";
                g.hud.StartDealChain(); yield return Wait(1.0f);
                for (int wN = 0; wN < 10 && g.hud.PopupOpen; wN++)
                {
                    foreach (Transform c in g.hud.transform.Find("safe/popups")) wSeen += c.name.Replace("popup_", "") + " ";
                    if (wN == 1) yield return Shot("deals_m_chain_second");
                    dClick(""); var xs = g.hud.transform.Find("safe/popups"); Transform wX = null; foreach (Transform c in xs) wX = c.Find("win/x");
                    if (wX != null) wX.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    yield return Wait(1.0f);
                }
                Debug.Log("[DealTest] chain: " + wList.Count + " offers on (" + string.Join(" ", wList.ToArray()) + ") | shown one after the other: " + wSeen + "| all closed=" + !g.hud.PopupOpen);
            }
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "35")
        {
            // the baker: fetches flour from the mill's shelf (then the barn) and puts it in the bakery
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(200000); g.world.UnlockAll(); yield return Wait(1f); g.hud.Close();
            var kb = g.world.bakery; Factory kmill = null;
            foreach (var kf in g.world.factories) if (kf.index == Balance.Mill) kmill = kf;
            Save.D.bakeryFlour = 0; Save.D.bakeryDough = 0;
            for (int k = 0; k < 6; k++) Save.D.store.Add((int)Item.Flour);
            if (kmill != null) kmill.shelf.Fill();
            int kShelf0 = kmill != null ? kmill.shelf.Count : -1, kBarn0 = Barn.CountOf(Item.Flour);
            Teleport(kb.ringPos.x, kb.ringPos.z); yield return Wait(1.2f); yield return Shot("bakery_panel");
            var kwin = g.hud.transform.Find("safe/popups/popup_bakery/win");
            Transform kbtn = null; if (kwin != null) foreach (var kB in kwin.GetComponentsInChildren<UnityEngine.UI.Button>()) if (kB.transform.parent.name == "row") kbtn = kB.transform;
            int kc = Save.D.coins;
            if (kbtn != null) kbtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(0.8f); yield return Shot("bakery_panel_hired");
            Debug.Log("[BakerTest] baker hired=" + Save.D.baker + " for " + (kc - Save.D.coins) + " (costs " + Balance.BakerCost + "); mill shelf " + kShelf0 + " flour, barn " + kBarn0);
            g.hud.Close(); Teleport(kb.ringPos.x - 1.5f, kb.ringPos.z - 3.5f); yield return Wait(6f); yield return Shot("baker_walking");
            yield return Wait(20f);
            Debug.Log("[BakerTest] 26 s later: mill shelf " + kShelf0 + " -> " + (kmill != null ? kmill.shelf.Count : -1) + ", barn flour " + kBarn0 + " -> " + Barn.CountOf(Item.Flour) + ", bakery flour " + Save.D.bakeryFlour + " dough " + Save.D.bakeryDough + ", bread on the shelf " + kb.shelf.Count);
            yield return Wait(25f);
            Debug.Log("[BakerTest] 51 s later: mill shelf " + (kmill != null ? kmill.shelf.Count : -1) + ", barn flour " + Barn.CountOf(Item.Flour) + ", bakery flour " + Save.D.bakeryFlour + " dough " + Save.D.bakeryDough + ", bread on the shelf " + kb.shelf.Count);
            yield return Shot("baker_later");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "34")
        {
            // the welcome-back window, and the daily calendar after it
            g.hud.HoldDeals(); yield return Wait(3.2f); g.hud.Close();
            Offline.PendingCoins = 119; Offline.PendingSeconds = 29 * 60; int oc = Save.D.coins;
            g.hud.OpenOffline(); yield return Wait(1.2f); yield return Shot("offline_window");
            g.hud.Close(); yield return Wait(0.6f);
            Debug.Log("[OfflineTest34] collected: coins +" + (Save.D.coins - oc));
            g.hud.Close(); g.hud.OpenDaily(); yield return Wait(1.2f); yield return Shot("daily_window");
            // the FarmPass window, without and with the subscription
            g.hud.Close(); Save.D.seasonXp = Balance.SeasonXpPerTier * 3 + 120; g.hud.OpenSeason(); yield return Wait(1.2f); yield return Shot("farmpass");
            g.hud.Close(); Season.GivePass(); g.hud.OpenSeason(); yield return Wait(1.2f); yield return Shot("farmpass_subscribed");
            Season.SubEnded(); g.hud.Close();
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "33")
        {
            // "Unlimited Resource Paradise": everything owned, purses that never run out, no offers; then the automatic graphics
            g.hud.HoldDeals();
            yield return Wait(3.2f); g.hud.Close();
            var xp = Store.Find(Paradise.Id);
            Debug.Log("[ParadiseTest] in the store's list where it is not sold: " + (xp != null) + ", sold here=" + Paradise.Sold + ", owned before=" + Paradise.On);
            string xcode = Environment.GetEnvironmentVariable("FARM_PROMO");     // the secret paradise code (not kept in the sources)
            if (string.IsNullOrEmpty(xcode)) Store.Grant(xp);
            else
            {
                var xr0 = Promo.Redeem("SH7CD-WRONG");
                g.hud.OpenPromo(); yield return Wait(0.8f);
                g.hud.transform.Find("safe/popups/popup_promo/win/box").GetComponent<UnityEngine.UI.InputField>().text = xcode.ToLowerInvariant(); yield return Wait(0.3f);
                g.hud.transform.Find("safe/popups/popup_promo/win/use").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.4f); yield return Shot("paradise_promo"); yield return Wait(0.6f);
                Debug.Log("[ParadiseTest] promo: wrong code " + xr0 + ", typed the code -> owned " + Paradise.On + ", again " + Promo.Redeem(xcode));
            }
            int xc = Save.D.coins, xg = Save.D.gems;
            bool xs1 = g.Spend(Cur.Coin, 500000000), xs2 = g.SpendGems(900000000), xs3 = Boosts.Use(Boost.Coins);
            g.AddCoins(1500000000);
            Debug.Log("[ParadiseTest] coins " + xc + " -> after spending half a billion and earning 1.5 billion " + Save.D.coins + " (spent=" + xs1 + "), emeralds " + xg + " -> " + Save.D.gems + " (spent=" + xs2 + "), boost used=" + xs3 + " still owned " + Boosts.Owned(Boost.Coins) + ", tickets " + Cards.Tickets);
            Debug.Log("[ParadiseTest] costumes " + Save.D.costumes.Count + "/" + Character.Costumes.Length + ", work outfits " + Save.D.workerOutfits.Count + "/" + Character.WorkerOutfits.Length + ", pets " + Save.D.pets.Count + "/" + Balance.PetCost.Length + " (unicorn " + Save.D.pets.Contains(7) + "), vehicles " + Save.D.vehicles.Count + "/" + Balance.VehicleCost.Length + " (car " + Save.D.vehicles.Contains(3) + "), no ads " + Ads.Removed + ", season pass " + Season.HasPass + ", car pack owned " + Store.Owned(Store.Find("car")) + ", noads pack owned " + Store.Owned(Store.Find("noads")) + ", gem pack owned " + Store.Owned(Store.Find("gems1")));
            yield return Wait(0.5f); yield return Shot("paradise_hud");
            g.hud.OpenPacks(); yield return Wait(0.9f); yield return Shot("paradise_store_top");
            foreach (var xsr in g.hud.GetComponentsInChildren<UnityEngine.UI.ScrollRect>()) { xsr.StopMovement(); xsr.content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, xsr.content.rect.height - xsr.viewport.rect.height)); }
            yield return Wait(0.5f); yield return Shot("paradise_store_end");
            // the automatic graphics: a phone that cannot keep up (frames held at 20 a second) is lowered a step, then another
            Gfx.Testing = true; Save.D.gfx = -1; Save.D.gfxAuto = 2; Gfx.Apply(); g.hud.Close();
            float xt = 0f; int xl0 = Gfx.Level;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = 20;
            while (Gfx.Level == 2 && xt < 90f) { xt += Time.unscaledDeltaTime; yield return null; }
            Debug.Log("[GfxTest] at 20 fps: high (" + xl0 + ") -> " + Gfx.Level + " after " + xt.ToString("0") + "s, automatic=" + Gfx.Auto);
            Application.targetFrameRate = 20; xt = 0f;
            while (Gfx.Level == 1 && xt < 90f) { xt += Time.unscaledDeltaTime; yield return null; }
            Debug.Log("[GfxTest] still 20 fps on medium -> " + Gfx.Level + " after " + xt.ToString("0") + "s, saved automatic level " + Save.D.gfxAuto);
            Application.targetFrameRate = 60; Save.D.gfx = -1; Save.D.gfxAuto = 2; Gfx.Apply(); xt = 0f;
            while (xt < 45f) { xt += Time.unscaledDeltaTime; yield return null; }
            Debug.Log("[GfxTest] a phone that keeps up stays on " + Gfx.Level + " after 45s; picking low in Settings: ");
            Gfx.Set(0); Debug.Log("[GfxTest] picked=" + Save.D.gfxPicked + " automatic=" + Gfx.Auto + " level " + Gfx.Level);
            Gfx.Testing = false;
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "32")
        {
            // the windows' look: each one in turn (build 42 gave them colours of their own), the rate window, the new player offer, the workers' uniforms
            Services.C.testMode = true; g.hud.HoldDeals();
            yield return Wait(3.2f); g.hud.Close();
            Save.D.gems += 5000; Save.D.coins += 2000000; Chests.Give(ChestKind.Gold, 2); Chests.Give(ChestKind.Silver, 3);
            g.hud.OpenShop(); yield return Wait(0.9f); yield return Shot("ui_a_upgrades");
            g.hud.OpenPacks(); yield return Wait(0.9f); yield return Shot("ui_b_store");
            g.hud.OpenBike(); yield return Wait(0.9f); yield return Shot("ui_c_garage");
            g.hud.OpenWheel(); yield return Wait(0.9f); yield return Shot("ui_d_wheel");
            g.hud.OpenDaily(); yield return Wait(0.9f); yield return Shot("ui_e_daily");
            g.hud.OpenChests(); yield return Wait(0.9f); yield return Shot("ui_f_chests");
            g.hud.OpenChest(ChestKind.Gold); yield return Wait(2.5f); yield return Shot("ui_g_chest_open");
            g.hud.OpenBoost(); yield return Wait(0.9f); yield return Shot("ui_h_boosts");
            for (int wo = 0; wo < Character.WorkerOutfits.Length; wo++) if (!Save.D.workerOutfits.Contains(wo)) Save.D.workerOutfits.Add(wo);
            g.hud.ShowWorkerTab(); yield return Wait(0.9f); yield return Shot("ui_i_uniforms");
            g.hud.OpenRate(); yield return Wait(1.6f); yield return Shot("ui_j_rate");
            Save.D.firstSeen = Offline.Now; Save.D.packs.Remove("starter"); Save.D.packs.Remove("starter_offer");
            g.hud.OpenOffer(); yield return Wait(1.4f); yield return Shot("ui_k_offer");
            g.hud.Close();
            Save.D.workerCostume = 2; foreach (var w in g.world.workers) w.Redress(); yield return Wait(1.0f); yield return Shot("ui_l_miners");
            for (int gl = 0; gl < 3; gl++) { Gfx.Set(gl); yield return Wait(0.8f); yield return Shot("ui_m_gfx" + gl); }
            // the barn's window (what is in the storage: take, sell, sell all) and the workers' tab of the upgrades window
            foreach (string uBp in new[] { "north", "bridge1" }) { var uPad = g.world.PadFor(uBp); if (uPad != null) { g.world.CompletePad(uPad); yield return Wait(2.5f); g.hud.Close(); } }
            if (g.world.barn != null)
            {
                for (int uQ = 0; uQ < 14; uQ++) Save.D.store.Add((int)Item.Carrot);
                for (int uQ = 0; uQ < 9; uQ++) Save.D.store.Add((int)Item.Corn);
                for (int uQ = 0; uQ < 6; uQ++) Save.D.store.Add((int)Item.Wheat);
                g.world.barn.Refresh();
                while (g.player.inv.Count > 0) g.player.inv.Pop();
                Teleport(g.world.barn.hirePos.x, g.world.barn.hirePos.z); yield return Wait(1.2f); yield return Shot("ui_n_barn");
                System.Action<string> uClick = path => { var tr = g.hud.transform.Find("safe/popups/popup_barn/win/" + path); if (tr != null) tr.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); else Debug.Log("[UiTest] MISSING " + path); };
                int uC0 = Barn.CountOf(Item.Carrot), uBag0 = g.player.inv.Count + g.player.inv.pending;
                var uRows = new System.Collections.Generic.List<Transform>(); foreach (Transform ch in g.hud.transform.Find("safe/popups/popup_barn/win")) if (ch.name == "row") uRows.Add(ch);
                uRows[2].Find("take").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(1.5f);
                int uC1 = Barn.CountOf(Item.Carrot), uBag1 = g.player.inv.Count;
                int uCoins0 = Save.D.coins, uCorn0 = Barn.CountOf(Item.Corn);
                uRows.Clear(); foreach (Transform ch in g.hud.transform.Find("safe/popups/popup_barn/win")) if (ch.name == "row") uRows.Add(ch);
                uRows[uRows.Count - 1].Find("b").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.8f);
                Debug.Log("[UiTest] barn: take carrots " + uC0 + " -> " + uC1 + " in storage, bag " + uBag0 + " -> " + uBag1 + " (cap " + g.player.inv.Cap + ") | sell the last row: coins +" + (Save.D.coins - uCoins0) + ", kinds left " + Barn.Kinds.Count + " | the bin fills the bag by itself? no (removed)");
                yield return Shot("ui_o_barn_after");
                uRows.Clear(); foreach (Transform ch in g.hud.transform.Find("safe/popups/popup_barn/win")) if (ch.name == "row") uRows.Add(ch);
                int uCoins1 = Save.D.coins; uRows[1].Find("b").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.8f);
                Debug.Log("[UiTest] barn: sell all coins +" + (Save.D.coins - uCoins1) + ", storage now " + Barn.Count);
                g.hud.Close(); Teleport(3f, 7.6f); yield return Wait(0.8f);
                g.hud.OpenWorkers(); yield return Wait(0.9f); yield return Shot("ui_p_workers_tab");
                g.hud.Close(); yield return Wait(0.6f); yield return Shot("ui_q_hud_icons");
            }
            else Debug.Log("[UiTest] MISSING barn");
            Debug.Log("[UiTest] graphics: sun shadows " + g.sun.shadows + ", post " + g.rig.cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing);
            Debug.Log("[UiTest] done, workers " + g.world.workers.Count + ", uniforms " + Character.WorkerOutfits.Length);
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "29")
        {
            // lucky cards: five stages played on safe cards (the fifth with no bomb), a bomb on stage 6 (the emeralds gathered
            // are paid), a run played to the end, and the odds measured
            yield return Wait(3.2f); g.hud.Close();
            string cw = "safe/popups/popup_cards/win/";
            System.Action<string> cClick = path => { var tr = g.hud.transform.Find(path); if (tr != null) tr.GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); else Debug.Log("[CardTest] MISSING " + path); };
            System.Func<int> safeCard = () => { for (int c = 0; c < 4; c++) if (Cards.PrizeAt(c) > 0) return c; return 0; };
            Debug.Log("[CardTest] a button on the screen=" + (g.hud.transform.Find("safe/main/cards") != null) + " | tickets at the start " + Cards.Tickets);
            g.hud.OpenCards(); yield return Wait(0.7f); yield return Shot("cards_a_start");
            cClick(cw + "start"); yield return Wait(0.7f); yield return Shot("cards_b_stage1");
            string deal1 = Cards.PrizeAt(0) + "," + Cards.PrizeAt(1) + "," + Cards.PrizeAt(2) + "," + Cards.PrizeAt(3);
            int kg0 = Save.D.gems, sum = 0;
            for (int s = 1; s <= 5; s++)
            {
                if (s == 5) yield return Shot("cards_c2_golden");
                if (s == 5) Debug.Log("[CardTest] stage 5 cards: " + Cards.PrizeAt(0) + "," + Cards.PrizeAt(1) + "," + Cards.PrizeAt(2) + "," + Cards.PrizeAt(3) + " (bomb at " + Cards.BombAt + ")");
                int c = safeCard(); sum += Cards.PrizeAt(c);
                cClick(cw + "card" + c); yield return Wait(1.5f);
                if (s == 3) yield return Shot("cards_c_stage4");
            }
            yield return Shot("cards_d_stage6");
            Debug.Log("[CardTest] stage 1 cards were " + deal1 + " | five safe cards: on stage " + Cards.Stage + ", pot " + Cards.Pot + " (picked " + sum + ")");
            int pot6 = Cards.Pot;
            cClick(cw + "card" + Cards.BombAt); yield return Wait(1.9f); yield return Shot("cards_f_bomb");
            Debug.Log("[CardTest] bomb on stage 6: emeralds +" + (Save.D.gems - kg0) + " (expected " + pot6 + "), run over=" + !Cards.Active + ", tickets left " + Cards.Tickets);
            // no ticket: buy one, or watch three videos (one ticket a day)
            g.hud.OpenCards(); yield return Wait(0.6f); yield return Shot("cards_e2_no_ticket");
            int zTk0 = Cards.Tickets; bool zA1 = Cards.WatchedAd(), zA2 = Cards.WatchedAd(), zA3 = Cards.WatchedAd(), zA4 = Cards.WatchedAd();
            Debug.Log("[CardTest] videos: ticket after the 1st/2nd/3rd/4th = " + zA1 + "/" + zA2 + "/" + zA3 + "/" + zA4 + ", tickets " + zTk0 + " -> " + Cards.Tickets + ", today's ticket taken=" + Cards.AdTicketTaken);
            int zTk1 = Cards.Tickets; Store.Buy(Store.Find("ticket5"), ok => { }); yield return Wait(0.3f);
            Debug.Log("[CardTest] 5-ticket pack bought: tickets " + zTk1 + " -> " + Cards.Tickets + " | packs in the store: " + Store.Find("ticket1").price + " / " + Store.Find("ticket5").price + " / " + Store.Find("ticket25").price + " / " + Store.Find("ticket100").price);
            // chests: how often a ticket comes out of each kind
            { int[] zGot = new int[3]; int zKc = Save.D.coins, zKg = Save.D.gems, zTk2 = Cards.Tickets; var zKeepBo = new System.Collections.Generic.List<int>(Save.D.boostOwned);
              for (int zCk = 0; zCk < 3; zCk++) for (int zN2 = 0; zN2 < 4000; zN2++) { Chests.Give((ChestKind)zCk, 1); var zLt = Chests.Open((ChestKind)zCk); if (zLt != null && zLt.tickets > 0) zGot[zCk]++; }
              Save.D.coins = zKc; Save.D.gems = zKg; Save.D.cardTickets = zTk2; Save.D.boostOwned = zKeepBo;
              Debug.Log("[CardTest] tickets from 4000 chests each: wood " + (zGot[0] / 40f).ToString("0.0") + "% (1), silver " + (zGot[1] / 40f).ToString("0.0") + "% (30), gold " + (zGot[2] / 40f).ToString("0.0") + "% (50)"); }
            yield return Shot("cards_e_after");
            // a run to the end: safe cards all the way
            Cards.Start(); g.hud.OpenCards(); yield return Wait(0.6f);
            int kc4 = Save.D.coins, kg4 = Save.D.gems, kch4 = Chests.Owned(ChestKind.Gold), cGot = 0;
            for (int s = 1; s <= Balance.CardStages; s++)
            {
                int c = safeCard(); cGot += Cards.PrizeAt(c);
                cClick(cw + "card" + c); yield return Wait(1.3f);
                if (s == 12) yield return Shot("cards_g_stage13");
            }
            yield return Wait(0.6f); yield return Shot("cards_h_grand");
            Debug.Log("[CardTest] all twenty cleared: emeralds +" + (Save.D.gems - kg4) + " (expected " + (cGot + Balance.CardGrandGems) + "), coins +" + (Save.D.coins - kc4) + ", gold chests +" + (Chests.Owned(ChestKind.Gold) - kch4) + " | run over=" + !Cards.Active + ", tickets left " + Cards.Tickets);
            g.hud.Close();
            // the odds: a card turned at random on the first stage, many times; and whole runs played at random
            int zBombs = 0, zN = 40000; int[] zSeen = new int[11];
            int kc5 = Save.D.coins, kg5 = Save.D.gems; int zDay = Save.D.cardTickets;
            for (int i = 0; i < zN; i++)
            {
                Save.D.cardTickets = 1; Cards.Start();
                int pz = Cards.PrizeAt(UnityEngine.Random.Range(0, 4)); zSeen[pz]++;
                if (pz == 0) zBombs++;
                Save.D.cardStage = 0;
            }
            long zTotal = 0; int zRuns = 20000;
            for (int i = 0; i < zRuns; i++)
            {
                Save.D.cardTickets = 1; Cards.Start(); int zBefore = Save.D.gems;
                while (Cards.Active) Cards.Pick(UnityEngine.Random.Range(0, 4));
                zTotal += Save.D.gems - zBefore;
            }
            Save.D.cardTickets = zDay; Save.D.coins = kc5; Save.D.gems = kg5;
            Debug.Log("[CardTest] " + zN + " cards turned on stage 1: bomb " + (100f * zBombs / zN).ToString("0.0") + "%, 1 emerald: " + (100f * zSeen[1] / zN).ToString("0.0") + "% (written 25% / 75%)"
                + " | " + zRuns + " runs played at random: " + (zTotal / (float)zRuns).ToString("0.0") + " emeralds a ticket on average");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "30")
        {
            // the first part of the game, led by the hand: until the barn is open and a worker hired nothing else can be done
            yield return Wait(3.2f); g.hud.Close();
            System.Func<string, float> shown = n => { var tr = g.hud.transform.Find("safe/main/" + n); if (tr == null) return -1f; var cg = tr.GetComponent<CanvasGroup>(); return cg != null ? cg.alpha : 1f; };
            System.Func<string, RectTransform> tutIn = k => { var w = g.hud.transform.Find("safe/popups/popup_" + k); if (w == null) return null; foreach (var c in w.GetComponentsInChildren<RectTransform>()) if (c.name == "tut_target") return c; return null; };
            Debug.Log("[TutTest] start: lesson " + Tutorial.Step + ", led=" + Tutorial.Guided + " | side buttons shown: store " + shown("store") + ", map " + shown("map") + ", wheel " + shown("wheel") + ", settings " + shown("settings")
                + " | may be bought: market " + Tutorial.PadAllowed("market") + ", north " + Tutorial.PadAllowed("north") + ", east " + Tutorial.PadAllowed("east") + " | a window open by itself=" + g.hud.PopupOpen);
            yield return Shot("tut_a_start");
            // the worker lesson, no coins yet: only the way to the barn is open, the chip counts the coins for it
            Save.D.tutStep = Tutorial.Worker; Save.D.coins = 0; yield return Wait(1.3f);
            Debug.Log("[TutTest] barn lesson: may be bought: north " + Tutorial.PadAllowed("north") + ", barn " + Tutorial.PadAllowed("bridge1") + ", east " + Tutorial.PadAllowed("east") + ", market " + Tutorial.PadAllowed("market") + " | the barn and the land before it cost " + Tutorial.BarnNeed());
            yield return Shot("tut_b_saving");
            Pad zEast = g.world.PadFor("east");
            if (zEast != null) { g.AddCoins(500); int zP0 = Save.PadPaid("east"); Teleport(zEast.Pos.x, zEast.Pos.z); yield return Wait(2.5f); Debug.Log("[TutTest] stood on 'east' with coins: paid " + (Save.PadPaid("east") - zP0)); yield return Shot("tut_c_shut"); Save.D.coins = 0; }
            // the land before the barn, then the barn, with just a little more than they cost: the first worker's coins are made up
            foreach (string zId in new[] { "north", "bridge1" })
            {
                var zPad = g.world.PadFor(zId);
                if (zPad == null) { Debug.Log("[TutTest] MISSING pad " + zId); continue; }
                Save.D.coins = zPad.Remaining + (zId == "bridge1" ? 30 : 0);
                Teleport(zPad.Pos.x, zPad.Pos.z - 1.2f); yield return Goto(zPad.Pos.x, zPad.Pos.z);
                float zT = 0; while (!Save.D.unlocked.Contains(zId) && zT < 10f) { zT += Time.deltaTime; yield return null; }
                yield return Wait(1.2f);
            }
            Debug.Log("[TutTest] barn bought=" + (g.world.barn != null) + ": coins now " + Save.D.coins + " (first worker costs " + Tutorial.FirstWorkerCost() + ") | other areas still shut=" + !Tutorial.PadAllowed("east"));
            if (g.world.barn != null)
            {
                // workers are hired in the upgrades window (its button shows in this lesson once the barn stands)
                yield return Wait(1.0f);
                Debug.Log("[TutTest] barn up: points at " + (g.hud.FocusName ?? "nothing") + ", upgrades button shown " + shown("shop"));
                yield return Shot("tut_d_hire_button");
                var zSb = g.hud.transform.Find("safe/main/shop"); if (zSb != null) zSb.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return Wait(1.0f);
                Debug.Log("[TutTest] upgrades window on the workers tab: points at " + (g.hud.FocusName ?? "nothing"));
                yield return Shot("tut_d_hire");
                var zHb = tutIn("shop"); int zW0 = Save.D.workers.Count;
                if (zHb != null) zHb.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return Wait(1.2f);
                Debug.Log("[TutTest] worker hired=" + (Save.D.workers.Count > zW0) + ": lesson now " + Tutorial.Step + " (upgrade = " + Tutorial.Upgrade + "), led=" + Tutorial.Guided + ", areas open=" + Tutorial.PadAllowed("east") + ", side buttons shown: store " + shown("store") + ", shop " + shown("shop"));
                g.hud.Close(); Teleport(3f, 7.6f); yield return Wait(0.5f);
            }
            // the upgrade lesson: the upgrades button, then the upgrade
            g.AddCoins(500); yield return Wait(1.0f);
            Debug.Log("[TutTest] upgrade lesson: points at " + (g.hud.FocusName ?? "nothing"));
            yield return Shot("tut_e_shop_button");
            var zShop = g.hud.transform.Find("safe/main/shop"); if (zShop != null) zShop.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1.0f);
            Debug.Log("[TutTest] upgrades window: points at " + (g.hud.FocusName ?? "nothing"));
            yield return Shot("tut_f_upgrade");
            var zUb = tutIn("shop"); if (zUb != null) zUb.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1.0f);
            Debug.Log("[TutTest] upgrade bought: lesson now " + Tutorial.Step + " (factory = " + Tutorial.Factory + ")");
            g.hud.Close(); yield return Wait(0.4f);
            // the new-area lesson: the map, then its "go"
            Save.D.tutStep = Tutorial.NewArea; Save.D.tutBase = Save.D.unlocked.Count; g.AddCoins(100000);
            yield return Wait(1.0f);
            Debug.Log("[TutTest] new-area lesson: points at " + (g.hud.FocusName ?? "nothing"));
            var zMap = g.hud.transform.Find("safe/main/map"); if (zMap != null) zMap.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1.0f);
            Debug.Log("[TutTest] map open: points at " + (g.hud.FocusName ?? "nothing"));
            yield return Shot("tut_g_map");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "28")
        {
            // the store: every real-money purchase as a card with its price button under it, in a window that scrolls
            yield return Wait(3.2f); g.hud.Close();
            bool sBtn = g.hud.transform.Find("safe/main/store") != null;
            g.hud.OpenPacks(); yield return Wait(0.8f); yield return Shot("store_a_top");
            var sContent = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            int sCards = 0, sButtons = 0; string sIds = "";
            foreach (Transform c in sContent) if (c.name.StartsWith("card_")) { sCards++; sIds += c.name.Substring(5) + " "; if (c.Find("buy") != null) sButtons++; }
            int sListed = 0; foreach (var sp in Store.Packs) if (sp.id != "starter_offer" && !sp.deal) sListed++;
            Debug.Log("[StoreTest] a store button on the screen=" + sBtn + " | cards " + sCards + " for " + sListed + " things on sale (" + sIds.Trim() + "), with a price button under " + sButtons + " | list is " + sContent.sizeDelta.y.ToString("0") + " high in a view of " + ((RectTransform)sContent.parent).sizeDelta.y.ToString("0"));
            float sMax = sContent.sizeDelta.y - ((RectTransform)sContent.parent).sizeDelta.y;
            sContent.anchoredPosition = new Vector2(0, sMax * 0.36f); yield return Wait(0.3f); yield return Shot("store_b_gems");
            sContent.anchoredPosition = new Vector2(0, sMax * 0.72f); yield return Wait(0.3f); yield return Shot("store_c_coins");
            sContent.anchoredPosition = new Vector2(0, sMax); yield return Wait(0.3f); yield return Shot("store_d_special");
            // a bundle is bought with its own button: emeralds, coins and boosts come at once, and the list stays where it was
            int sG0 = Save.D.gems, sC0 = Save.D.coins, sB0 = Save.D.boostOwned[0] + Save.D.boostOwned[1] + Save.D.boostOwned[2];
            sContent.anchoredPosition = new Vector2(0, 300f);
            sContent.Find("card_bundle2/buy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(0.5f);
            var sContent2 = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            Debug.Log("[StoreTest] harvest pack bought: emeralds +" + (Save.D.gems - sG0) + ", coins +" + (Save.D.coins - sC0) + ", boosts +" + (Save.D.boostOwned[0] + Save.D.boostOwned[1] + Save.D.boostOwned[2] - sB0) + " | the store stayed open=" + (g.hud.PopupOpen && sContent2 != null) + ", still scrolled to " + (sContent2 != null ? sContent2.anchoredPosition.y.ToString("0") : "-") + ", it can be bought again=" + (sContent2 != null && sContent2.Find("card_bundle2/buy") != null));
            // one-time things show "owned" afterwards; the piggy bank cannot be opened before it holds enough
            sContent2.Find("card_noads/buy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.3f);
            sContent2 = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            sContent2.Find("card_unicorn/buy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.3f);
            sContent2 = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            int sPig0 = Save.D.piggy, sG1 = Save.D.gems;
            sContent2.Find("card_piggy/buy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.3f);
            bool sPigRefused = Save.D.gems == sG1;
            Save.D.piggy = Store.PiggyMin + 30; g.hud.OpenPacks(); yield return Wait(0.4f);
            sContent2 = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            sG1 = Save.D.gems;
            sContent2.Find("card_piggy/buy").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return Wait(0.3f);
            sContent2 = (RectTransform)g.hud.transform.Find("safe/popups/popup_packs/win/view/content");
            Debug.Log("[StoreTest] no ads bought: owned=" + Save.D.noAds + ", its card has no button now=" + (sContent2.Find("card_noads/buy") == null) + " | unicorn bought: owned=" + Save.D.pets.Contains(7) + ", no button now=" + (sContent2.Find("card_unicorn/buy") == null)
                + " | piggy bank with " + sPig0 + " emeralds refused=" + sPigRefused + ", with " + (Store.PiggyMin + 30) + " it paid +" + (Save.D.gems - sG1) + " and holds " + Save.D.piggy);
            sContent2.anchoredPosition = new Vector2(0, sContent2.sizeDelta.y - ((RectTransform)sContent2.parent).sizeDelta.y); yield return Wait(0.3f); yield return Shot("store_e_owned");
            g.hud.Close(); yield return Wait(0.6f); yield return Shot("store_f_button");
            {
                var cPlus = g.hud.transform.Find("safe/main/pill/plus");
                bool cHas = false; foreach (Transform c in g.hud.transform.Find("safe/main")) if (c.name == "pill" && c.Find("plus") != null && c.Find("i") != null && c.Find("i").GetComponent<UnityEngine.UI.Image>().sprite == Icons.Get("coin")) { cHas = true; cPlus = c.Find("plus"); }
                if (cPlus != null) cPlus.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return Wait(0.9f); yield return Shot("store_g_coins_plus");
                var cContent = g.hud.transform.Find("safe/popups/popup_packs/win/view/content") as RectTransform;
                var cCard = cContent != null ? cContent.Find("card_coins1") as RectTransform : null;
                Debug.Log("[StoreTest] a plus on the coin counter=" + cHas + ": it opens the store=" + (cContent != null) + ", scrolled so that the coin packs are at the top=" + (cCard != null && Mathf.Abs(-cCard.anchoredPosition.y - cContent.anchoredPosition.y) < 140f) + " (list at " + (cContent != null ? cContent.anchoredPosition.y.ToString("0") : "-") + ", first coin card at " + (cCard != null ? (-cCard.anchoredPosition.y).ToString("0") : "-") + ")");
                g.hud.Close(); yield return Wait(0.4f);
            }
            {
                // a ring's window opens only for a farmer who stops in it: passing through opens nothing
                var kn = g.world.kennel;
                Teleport(kn.ringPos.x + 2.6f, kn.ringPos.z); yield return Wait(0.5f);
                bool rOpened = false; float rMin = 99f;
                // in from the east, across its middle, and straight back out without stopping
                for (int rf = 0; rf < 130; rf++)
                {
                    float rx = g.player.transform.position.x - kn.ringPos.x;
                    if (rf < 65 && rx > -0.25f) InputCtl.Override = new Vector2(-1f, 0f); else InputCtl.Override = new Vector2(1f, 0f);
                    yield return null;
                    rMin = Mathf.Min(rMin, Vector3.Distance(g.player.transform.position, new Vector3(kn.ringPos.x, g.player.transform.position.y, kn.ringPos.z))); if (g.hud.PopupOpen) rOpened = true;
                }
                InputCtl.Override = Vector2.zero; yield return Wait(0.6f);
                bool rAfter = g.hud.PopupOpen;
                Teleport(kn.ringPos.x + 1.6f, kn.ringPos.z); yield return Wait(0.3f);
                yield return Goto(kn.ringPos.x, kn.ringPos.z); float rT = 0; while (!g.hud.PopupOpen && rT < 2f) { rT += Time.deltaTime; yield return null; }
                Debug.Log("[RingTest] walked straight through the kennel's ring (came within " + rMin.ToString("0.00") + " of its middle): a window opened on the way=" + rOpened + ", after walking on=" + rAfter + " | walked in and stopped: window opened=" + g.hud.PopupOpen + " after standing " + rT.ToString("0.00") + "s");
                yield return Shot("ring_stopped"); g.hud.Close();
            }
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "27")
        {
            // a chest is opened with a show: it drops in, rattles, bursts open, the loot flies out
            yield return Wait(3.2f); g.hud.Close();
            Chests.Give(ChestKind.Wood, 2); Chests.Give(ChestKind.Silver, 1); Chests.Give(ChestKind.Gold, 2);
            int chC0 = Save.D.coins, chG0 = Save.D.gems, chN0 = Chests.Owned(ChestKind.Gold);
            g.hud.OpenChest(ChestKind.Gold);
            int chC1 = Save.D.coins, chG1 = Save.D.gems;
            var chWin = g.hud.transform.Find("safe/popups/popup_chestopen/win");
            var chOk = chWin.Find("ok"); var chPic = chWin.Find("i").GetComponent<UnityEngine.UI.Image>(); string chPic0 = chPic.sprite.name;
            bool chOkHidden = chOk.localScale.x < 0.01f, chRowsHidden = chWin.Find("loot").localScale.x < 0.01f;
            yield return Wait(0.25f); yield return Shot("chest_a_drop"); yield return Wait(0.75f); yield return Shot("chest_b_rattle");
            yield return Wait(0.6f); yield return Shot("chest_c_burst"); yield return Wait(0.35f); yield return Shot("chest_d_fly");
            bool chSwapped = chPic.sprite != null && chPic.sprite == Icons.Get("chestopen2");
            yield return Wait(2.6f); yield return Shot("chest_e_gold");
            int chRows = 0; bool chAllShown = true; foreach (Transform c in chWin) if (c.name == "loot") { chRows++; if (c.localScale.x < 0.99f) chAllShown = false; }
            Debug.Log("[ChestShow] gold chest: owned " + chN0 + " -> " + Chests.Owned(ChestKind.Gold) + ", loot given at once (coins +" + (chC1 - chC0) + ", emeralds +" + (chG1 - chG0) + "), at the start the lines hidden=" + chRowsHidden + " and OK hidden=" + chOkHidden
                + " | after the show: picture is the open chest=" + chSwapped + " (was " + chPic0 + "), " + chRows + " lines all shown=" + chAllShown + ", OK shown=" + (chOk.localScale.x > 0.99f) + ", left-over flying pictures=" + (chWin.Find("fly") != null) + ", stars left=" + (chWin.Find("star") != null));
            g.hud.OpenChest(ChestKind.Silver); yield return Wait(4.2f); yield return Shot("chest_f_silver");
            g.hud.OpenChest(ChestKind.Wood); yield return Wait(4.2f); yield return Shot("chest_g_wood");
            // closing in the middle of the show leaves nothing behind
            g.hud.OpenChest(ChestKind.Wood); yield return Wait(1.6f); g.hud.Close(); yield return Wait(1.2f);
            Debug.Log("[ChestShow] closed in the middle of the show: window open=" + g.hud.PopupOpen + ", wood chests left " + Chests.Owned(ChestKind.Wood));
            g.hud.OpenChests(); yield return Wait(0.6f); yield return Shot("chest_h_list");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "26")
        {
            // a costume is drawn with a little show: the light hops, stops, the costume is revealed
            yield return Wait(3.2f); g.hud.Close(); Save.D.gems = 500;
            g.hud.OpenCostumes(); yield return Wait(0.8f);
            int cN0 = Save.D.costumes.Count, cG0 = Save.D.gems;
            var cBtn = g.hud.transform.Find("safe/popups/popup_costumes/win/unlock");
            cBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            int cN1 = Save.D.costumes.Count; int cNew = g.hud.LastDraw;
            var cTile = g.hud.transform.Find("safe/popups/popup_costumes/win/c" + cNew);
            string cNameAtOnce = cTile.Find("n").GetComponent<UnityEngine.UI.Text>().text;
            cBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();        // a second press during the show
            yield return Wait(0.5f); yield return Shot("costume_hop1"); yield return Wait(0.9f); yield return Shot("costume_hop2");
            float cT = 0; while (cTile != null && cTile.Find("n").GetComponent<UnityEngine.UI.Text>().text == "?" && cT < 6f) { cT += Time.deltaTime; yield return null; }
            yield return Wait(0.25f); yield return Shot("costume_reveal");
            Debug.Log("[CostumeTest] one press: costumes " + cN0 + " -> " + cN1 + " at once (paid " + (cG0 - Save.D.gems) + " emeralds, a second press during the show bought nothing more=" + (Save.D.costumes.Count == cN1) + "), its name hidden at first=" + (cNameAtOnce == "?") + ", shown after " + (1.4f + cT).ToString("0.0") + " s");
            yield return Wait(1.6f); yield return Shot("costume_after");
            var cTile2 = g.hud.transform.Find("safe/popups/popup_costumes/win/c" + cNew);
            g.hud.Close();
            {
                // the rarities: a thousand draws by the same rule, counted; and every costume put on and photographed
                int[] cGot = new int[4]; var cRnd = new System.Random(3); int cPity = 0, cLongest = 0, cSince = 0;
                for (int cd = 0; cd < 1000; cd++)
                {
                    int cRoll = cRnd.Next(0, 100), cR = cRoll < Balance.CostumeOdds[2] ? 3 : cRoll < Balance.CostumeOdds[2] + Balance.CostumeOdds[1] ? 2 : 1;
                    cSince++; if (cSince >= Balance.CostumePity) { cR = 3; cPity++; }
                    if (cR == 3) { cLongest = Mathf.Max(cLongest, cSince); cSince = 0; }
                    cGot[cR]++;
                }
                int[] cHave = new int[4]; foreach (var cl in Character.Costumes) cHave[cl.rarity]++;
                Debug.Log("[CostumeTest] rarities: " + cHave[1] + " rare, " + cHave[2] + " epic, " + cHave[3] + " legendary (+" + cHave[0] + " plain); odds " + Balance.CostumeOdds[0] + "/" + Balance.CostumeOdds[1] + "/" + Balance.CostumeOdds[2] + "; 1000 draws gave " + cGot[1] + " rare, " + cGot[2] + " epic, " + cGot[3] + " legendary (" + cPity + " of them by the " + Balance.CostumePity + "-draw promise, longest wait " + cLongest + "); the last draw was a " + (g.hud.LastDraw >= 0 ? Character.Costumes[g.hud.LastDraw].en + " (rarity " + Character.Costumes[g.hud.LastDraw].rarity + ", again=" + g.hud.LastDrawDup + ")" : "-"));
                g.hud.Close();
                foreach (int cShow in new[] { 6, 15, 5, 10, 7, 9 })
                {
                    g.player.ch.Dress(Character.Costumes[cShow]); yield return Wait(0.4f); yield return Shot("costume_worn_" + Character.Costumes[cShow].en.ToLowerInvariant());
                }
                g.player.ch.Dress(Character.Costumes[Save.D.costume]);
                for (int cAll = 1; cAll < Character.Costumes.Length; cAll++) if (!Save.D.costumes.Contains(cAll)) Save.D.costumes.Add(cAll);
                g.hud.OpenCostumes(); yield return Wait(0.6f); yield return Shot("costume_all_owned"); g.hud.Close();
            }
            g.hud.OpenSettings(); yield return Wait(0.7f); yield return Shot("win_settings"); g.hud.Close();
            g.hud.OpenShop(); yield return Wait(0.7f); yield return Shot("win_upgrades"); g.hud.Close(); g.hud.OpenPacks(); yield return Wait(0.7f); yield return Shot("win_store"); g.hud.Close();
            g.hud.OpenMap(); yield return Wait(0.7f); yield return Shot("win_map"); g.hud.Close();
            g.hud.OpenCostumes(); yield return Wait(0.5f);
            Debug.Log("[CostumeTest] afterwards the window is back to normal: open=" + g.hud.PopupOpen + ", the new costume is listed with its name=" + (g.hud.transform.Find("safe/popups/popup_costumes/win/c" + cNew) != null && g.hud.transform.Find("safe/popups/popup_costumes/win/c" + cNew + "/n").GetComponent<UnityEngine.UI.Text>().text != "?"));
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "25")
        {
            // the pets window: pages on the left, picture cards, eight pets
            yield return Wait(3.2f); g.hud.Close(); Save.D.gems = 5000;
            Save.D.coins = 2000; bool pPoor = Pet.Buy(0); Save.D.coins = 20000; int pC0 = Save.D.coins, pG0 = Save.D.gems;
            g.hud.ShowPets(true); yield return Wait(0.8f); yield return Shot("pets_all");
            string pL = ""; foreach (int pK in Balance.PetOrder) pL += Loc.T("pet" + pK) + " " + Balance.PetCost[pK] + " (carries " + Balance.PetCarry[pK] + (Balance.PetWalkBonus[pK] > 0 ? ", walk +" + Mathf.RoundToInt(Balance.PetWalkBonus[pK] * 100) + "%" : "") + (Balance.PetPriceBonus[pK] > 0 ? ", prices +" + Mathf.RoundToInt(Balance.PetPriceBonus[pK] * 100) + "%" : "") + (Balance.PetFindsGems(pK) ? ", emeralds" : "") + ")  ";
            Debug.Log("[PetTest2] pets: " + pL);
            int pOwned = 0; bool pGems7 = Pet.Buy(7); foreach (int pK in Balance.PetOrder) { bool pB = Pet.Buy(pK); if (Balance.PetPack(pK) != null) Store.Buy(Store.Find(Balance.PetPack(pK)), pOk => pB = pOk); yield return Wait(0.35f); if (pB && g.world.pet != null && g.world.pet.kind == pK) pOwned++; }
            Debug.Log("[PetTest2] the dog with 2,000 coins=" + pPoor + "; all eight then cost " + (pC0 - Save.D.coins) + " coins (dog and cat) and " + (pG0 - Save.D.gems) + " emeralds (five others); the unicorn for emeralds=" + pGems7 + ", through its paid pack=" + Pet.Owned(7) + " (price shown " + Store.PriceText(Store.Find("unicorn")) + ")");
            Debug.Log("[PetTest2] bought one after the other and each came out with the farmer: " + pOwned + " of " + Balance.PetOrder.Length + "; walking x" + Pet.WalkMul.ToString("0.00") + " and prices x" + Pet.PriceMul.ToString("0.00") + " with the last (" + Loc.T("pet" + Save.D.pet) + ")");
            g.hud.ShowPets(false); g.hud.ShowPets(true); yield return Wait(0.8f); yield return Shot("pets_owned");
            Save.D.pets.Remove(7); Save.D.packs.Remove("unicorn"); Save.D.pet = 0; g.hud.PetPick(7); yield return Wait(0.8f); yield return Shot("pets_unicorn");
            g.hud.Close(); Pet.Choose(3); yield return Wait(2.2f);
            Debug.Log("[PetTest2] the parrot is out and flies: " + (g.world.pet != null && g.world.pet.kind == 3) + ", its body " + (g.world.pet != null ? g.world.pet.transform.GetChild(0).localPosition.y.ToString("0.00") : "-") + " above the ground; the dog walks at " + "0");
            yield return Shot("pet_out");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "24")
        {
            // the keys, the bridge to the lighthouse in stages, and the ending
            yield return Wait(3.2f); g.hud.Close();
            var kW = g.world; var kPath = new System.Collections.Generic.List<Vector3>();
            Debug.Log("[KeyTest] at the start: keys " + kW.Keys + "/" + kW.KeysTotal + ", lighthouse in sight=" + (kW.lighthouse != null) + ", the farm's extent reaches north to z " + kW.ownedBounds.max.z.ToString("0") + ", bridge stages " + kW.LightStages + "/" + Balance.LightCost.Length);
            string[] kOrder = { "market", "north", "east", "south", "bridge1", "lav", "bee", "fowl", "ice", "coco", "bridge2", "cow", "snow", "wheat", "grape", "melon", "wmelon", "cotton", "chili", "mine" };
            string kLog = "", kSigns = "";
            Debug.Log("[KeyTest] islands that can be bought next are shown as hazy shapes: " + kW.PreviewCount + " so far (land without a bridge of its own is not shown)");
            foreach (string kId in kOrder)
            {
                if (kId == "coco") { yield return Wait(4.2f); Teleport(8.3f, 41.0f); yield return Wait(1.0f); yield return Shot("preview_coco"); }
                if (kId == "lav") { yield return Wait(4.2f); Teleport(4.3f, 18.4f); yield return Wait(1.0f); yield return Shot("preview_lav"); }
                if (kId == "melon") { yield return Wait(4.2f); Teleport(43.6f, 4.2f); yield return Wait(1.0f); yield return Shot("preview_melon"); }
                if (kId == "bridge1")
                {
                    var kPadB = kW.PadFor("bridge1");
                    Debug.Log("[KeyTest] before the barn island is bought: shown dark with its bridge=" + (kW.PreviewCount > 0) + " (" + kW.PreviewCount + " pieces on offer), its pad on the locked bridge at height " + (kPadB != null ? kPadB.Pos.y.ToString("0.00") : "-") + ", walking onto that bridge=" + kW.island.CanStand(9f, 12.5f));
                    yield return Wait(4.2f); Teleport(9.0f, 10.9f); yield return Wait(1.0f); yield return Shot("preview_bridge"); yield return TopShot("preview_top", 10f, 17f, 16f, 14f, 50);
                }
                int kBefore = kW.Keys; bool kPadBefore = kW.PadFor("lb1") != null;
                kW.Unlock(kId, g.player.transform.position); yield return Wait(0.25f);
                yield return Wait(1.3f); string kSc = kW.SignClashes(); if (kSc != "none") kSigns += "[after " + kId + ": " + kSc + "] ";
                kLog += kId + (kW.Keys > kBefore ? "+key" : "") + (kPadBefore ? "(pad!)" : "") + " ";
                if (kId == "coco")
                {
                    Debug.Log("[KeyTest] tropical island bought with " + kW.Keys + "/" + kW.KeysTotal + " keys: its islet can be stood on=" + kW.island.CanStand(2f, 62.5f) + " (ground height there " + kW.GroundY(new Vector3(2f, 0, 62.5f)).ToString("0.00") + "), padlocked bridge start stands=" + (kW.lightGate != null) + ", on foot to it=" + kW.island.FindPath(new Vector3(2f, 0, 43f), new Vector3(2f, 0, 62.5f), kPath)
                        + ", key counter over the padlock at height " + (kW.lightGate != null ? kW.lightGate.LabelAt.y.ToString("0.0") : "-") + ", bridge pad on offer=" + (kW.PadFor("lb1") != null) + ", girl on the gallery y=" + kW.lighthouse.girl.transform.position.y.ToString("0.0") + ", ship there=" + kW.lighthouse.ship.gameObject.activeSelf
                        + ", the farm's extent reaches north to z " + kW.ownedBounds.max.z.ToString("0"));
                    string kTrees = ""; foreach (var kT in kW.lockedTrees) if (kT.transform.position.x < 5.5f && kT.transform.position.z > 33f) kTrees += kT.item + " ";
                    Debug.Log("[KeyTest] the tropical island's trees, standing locked until bought: " + kTrees + "| prices: mango " + g.PriceOf(Item.Mango) + ", avocado " + g.PriceOf(Item.Avocado) + ", blackberry " + g.PriceOf(Item.Blackberry) + ", blueberry " + g.PriceOf(Item.Blueberry) + ", cocoa " + g.PriceOf(Item.Cocoa) + " | market stalls " + kW.markets.Count + " | pads in each other's way: " + kW.PadClashes() + " | the lagoon is water=" + !kW.island.CanStand(-4.5f, 40.5f) + ", the road round it can be walked=" + kW.island.FindPath(new Vector3(-1.4f, 0, 41f), new Vector3(-11.8f, 0, 40f), kPath));
                    Teleport(-9.5f, 37.6f); yield return Wait(1.0f); yield return Shot("tropic_west");
                    yield return Wait(4.2f); Teleport(2.0f, 42.4f); yield return Wait(1.0f); yield return Shot("light_locked"); yield return TopShot("coco_top", -4f, 39.5f, 21f, 14f, 55); Teleport(-6.5f, 37.6f); yield return Wait(1.0f); yield return Shot("tropic_lagoon"); Teleport(-10.5f, 42.9f); yield return Wait(1.0f); yield return Shot("tropic_far"); Teleport(1.0f, 39.6f); yield return Wait(1.0f); yield return Shot("tropic_east");
                }
            }
            {
                // the islands that changed: sugar beet (was watermelon), watermelon and cotton (new), pineapple (larger)
                foreach (string kF in new[] { "melon_f", "melon_fac", "wmelon_f", "wmelon_fac", "cotton_f", "cotton_fac", "chili_f", "chili_fac", "grape_f", "grape_fac" }) { var kFp = kW.PadFor(kF); if (kFp != null) kW.CompletePad(kFp); else kW.Unlock(kF, g.player.transform.position); yield return Wait(0.3f); }
                yield return Wait(1.0f);
                string kFl = ""; foreach (var kFd in kW.fields) if (kFd.crop == Item.SugarBeet || kFd.crop == Item.Watermelon || kFd.crop == Item.Cotton || kFd.crop == Item.Pineapple) kFl += kFd.crop + " at (" + kFd.center.x.ToString("0.0") + ", " + kFd.center.z.ToString("0.0") + ") ";
                string kFc = ""; foreach (var kFa in kW.factories) kFc += Factory.Inputs[kFa.index] + ">" + Factory.Outputs[kFa.index] + " ";
                Debug.Log("[CropTest] fields: " + kFl + "| factories: " + kFc + "| prices: molasses " + g.PriceOf(Item.Molasses) + ", sugar " + g.PriceOf(Item.Sugar) + ", cloth " + g.PriceOf(Item.Cloth) + ", melon juice " + g.PriceOf(Item.MelonJuice)
                    + " | workers on offer for sugar beet=" + kW.WorkerUnlocked(Balance.CropIndex(Item.SugarBeet)) + ", cotton=" + kW.WorkerUnlocked(Balance.CropIndex(Item.Cotton)) + ", watermelon=" + kW.WorkerUnlocked(Balance.CropIndex(Item.Watermelon))
                    + " | pads in each other's way: " + kW.PadClashes() + " | signs over each other: " + kW.SignClashes());
                var kOld = new SaveData { version = 17, coins = 100 }; kOld.unlocked.Add("melon"); kOld.unlocked.Add("melon_f"); kOld.unlocked.Add("melon_fac"); kOld.workers.Add(5);
                while (kOld.workerLvl.Count < 9) kOld.workerLvl.Add(0); kOld.workerLvl[5] = 3; while (kOld.cropXp.Count < 9) kOld.cropXp.Add(0); kOld.cropXp[5] = 44;
                while (kOld.factoryLvl.Count < 5) kOld.factoryLvl.Add(0); kOld.factoryLvl[1] = 2; while (kOld.factoryIn.Count < 5) kOld.factoryIn.Add(0); kOld.factoryIn[1] = 17;
                bool kMig; var kNew = Save.Parse(JsonUtility.ToJson(kOld), out kMig);
                Debug.Log("[CropTest] a version 17 save with the watermelon island, its worker (level 3) and its factory (level 2, 17 in stock): version " + kNew.version + ", worker for watermelon=" + kNew.workers.Contains(5) + " for sugar beet=" + kNew.workers.Contains(9) + " at level " + kNew.workerLvl[9]
                    + ", sugar beet's crop points " + kNew.cropXp[9] + ", sugar factory level " + kNew.factoryLvl[5] + " with " + kNew.factoryIn[5] + " in stock, melon juice factory level " + kNew.factoryLvl[1]);
                {
                    var kFa0 = kW.factories[0]; int kL0 = Save.D.factoryLvl[kFa0.index]; string kCap = "";
                    for (int kL = 0; kL <= Factory.MaxLvl; kL++) { Save.D.factoryLvl[kFa0.index] = kL; kFa0.Stock = 999; kCap += "level " + (kL + 1) + ": holds " + kFa0.StockCap + " (filled to " + kFa0.Stock + ")  "; }
                    Save.D.factoryLvl[kFa0.index] = 1; kFa0.Rebuild(false); kFa0.Stock = 55; yield return Wait(0.3f);
                    Teleport(kFa0.ringPos.x, kFa0.ringPos.z); yield return Wait(1.0f); yield return Shot("factory_cap");
                    Debug.Log("[CropTest] a factory's stock by level: " + kCap + "| the bakery's flour by level: " + Balance.BakeryFlourCap(0) + " / " + Balance.BakeryFlourCap(1) + " / " + Balance.BakeryFlourCap(2));
                    g.hud.Close(); kFa0.Stock = 0; Save.D.factoryLvl[kFa0.index] = kL0; kFa0.Rebuild(false);
                }
                string kBu = ""; foreach (var kT in kW.lockedTrees) if (kT.bush) kBu += kT.item + " at (" + kT.transform.position.x.ToString("0.0") + ", " + kT.transform.position.z.ToString("0.0") + ") ";
                Debug.Log("[CropTest] berry bushes standing: " + kBu + "| a raspberry sells for " + g.PriceOf(Item.Raspberry) + ", a currant for " + g.PriceOf(Item.Currant) + " | pads in each other's way: " + kW.PadClashes());
                foreach (var kWf in kW.fields) if (kWf.crop == Item.Watermelon) { kWf.ForceRipe(); }
                yield return Wait(0.5f); Teleport(49.9f, 18.0f); yield return Wait(1.0f); yield return Shot("melons_ripe");
                Teleport(52f, 9.6f); yield return Wait(1.2f); yield return Shot("beet_island"); Teleport(52f, 17.3f); yield return Wait(1.0f); yield return Shot("wmelon_island");
                Teleport(52f, 31.3f); yield return Wait(1.0f); yield return Shot("cotton_island"); Teleport(40.5f, -7.5f); yield return Wait(1.0f); yield return Shot("pine_island"); Teleport(40.2f, 4.2f); yield return Wait(1.0f); yield return Shot("grape_island");
                yield return TopShot("east_top", 49f, 14f, 32f, 58f, 22);
                Teleport(-9.5f, 37.6f); yield return Wait(1.0f); yield return Shot("bushes"); g.hud.OpenMap(); yield return Wait(0.6f); yield return Shot("map_big"); g.hud.Close();
            }
            Debug.Log("[KeyTest] bought in order: " + kLog);
            Debug.Log("[KeyTest] signs lying over each other at any point on the way: " + (kSigns == "" ? "none" : kSigns));
            var kPad = kW.PadFor("lb1");
            Debug.Log("[KeyTest] every piece of land bought: dark pieces left " + kW.PreviewCount + ", padlocked bridge start gone=" + (kW.lightGate == null));
            Debug.Log("[KeyTest] all islands owned: keys " + kW.Keys + "/" + kW.KeysTotal + ", bridge pad on offer=" + (kPad != null) + (kPad != null ? " at (" + kPad.Pos.x.ToString("0.0") + ", " + kPad.Pos.z.ToString("0.0") + ") for " + kPad.cost : "") + ", pads in each other's way: " + kW.PadClashes());
            yield return Wait(2.5f); Teleport(2.0f, 42.4f); yield return Wait(1.2f); yield return Shot("light_keys");
            g.hud.OpenMap(); yield return Wait(0.6f); yield return Shot("light_map"); g.hud.Close();
            Save.D.coins = 5000000; int kGems0 = Save.D.gems; long kPaid = 0;
            for (int kS = 0; kS < Balance.LightCost.Length; kS++)
            {
                kPad = kW.PadFor(World.LightStage(kS));
                if (kPad == null) { Debug.Log("[KeyTest] stage " + (kS + 1) + ": NO PAD"); break; }
                bool kReach = kW.island.FindPath(new Vector3(2f, 0, 42.4f), kPad.Pos, kPath);
                kPaid += kPad.cost;
                string kAt = "(" + kPad.Pos.x.ToString("0.0") + ", " + kPad.Pos.z.ToString("0.0") + ", height " + kPad.Pos.y.ToString("0.00") + ")";
                kW.CompletePad(kPad); yield return Wait(kS == Balance.LightCost.Length - 1 ? 0.3f : 1.1f);
                Debug.Log("[KeyTest] stage " + (kS + 1) + ": pad at " + kAt + " for " + Balance.LightCost[kS] + ", reachable on foot=" + kReach + "; paid: stages built " + kW.LightStages + ", planks can be walked=" + kW.island.CanStand(2f, 47f + kS * 4f)
                    + ", the sea beyond=" + !kW.island.CanStand(2f, 51f + kS * 4f) + ", lighthouse reached=" + kW.LightOpen);
                if (kS == 1) { Teleport(2f, 51.5f); yield return Wait(0.8f); yield return Shot("light_stage2"); yield return TopShot("light_top", 2f, 54f, 24f, 32f, 30); }
            }
            Debug.Log("[KeyTest] the whole bridge cost " + kPaid + "; on foot from the tropical island to the lighthouse door=" + kW.island.FindPath(new Vector3(2f, 0, 42.4f), kW.lighthouse.DoorPos + new Vector3(0, 0, -0.6f), kPath));
            float kWait = 0; while (!Ending.Running && kWait < 4f) { kWait += Time.deltaTime; yield return null; }
            Debug.Log("[EndTest] the ending started by itself after the last stage=" + Ending.Running + " (" + kWait.ToString("0.0") + " s), state " + g.state + ", joystick locked=" + InputCtl.Locked);
            float[] kShots = { 1.4f, 3.7f, 5.5f, 7.3f, 8.7f, 10.6f, 12.3f, 14.2f, 15.6f, 17.3f, 19.9f, 21.9f };
            foreach (float kT in kShots) { while (Ending.Running && Ending.Clock < kT && !g.hud.CineCardUp) yield return null; yield return Shot("end_" + kT.ToString("00.0").Replace(".", "_")); }
            kWait = 0; while (!g.hud.CineCardUp && kWait < 8f) { kWait += Time.deltaTime; yield return null; }
            yield return Wait(0.8f); yield return Shot("end_card");
            Debug.Log("[EndTest] end card up=" + g.hud.CineCardUp + " at " + Ending.Clock.ToString("0.0") + " s, farmer aboard at height " + g.player.transform.position.y.ToString("0.0") + ", ship sailed to z " + kW.lighthouse.ship.position.z.ToString("0.0") + ", saved as seen yet=" + Save.D.ended);
            g.hud.CineContinue(); yield return Wait(0.8f);
            Teleport(2f, 60.4f); yield return Wait(0.8f); yield return Shot("light_landing"); yield return TopShot("landing_top", 2f, 62.5f, 16f, 11f, 50);
            Debug.Log("[EndTest] from the end of the bridge on foot to the door=" + kW.island.FindPath(new Vector3(2f, 0, 60.4f), kW.lighthouse.DoorPos + new Vector3(0, 0, -0.6f), kPath) + "; driving straight on off the bridge ends at z " + kW.Move(new Vector3(2f, 0, 60.4f), new Vector3(2f, 0, 62.4f), 0.8f).z.ToString("0.0") + " (a vehicle's width)");
            Debug.Log("[EndTest] back in the game: state " + g.state + ", running=" + Ending.Running + ", joystick locked=" + InputCtl.Locked + ", saved as seen=" + Save.D.ended + ", emeralds +" + (Save.D.gems - kGems0) + ", farmer at (" + g.player.transform.position.x.ToString("0.0") + ", " + g.player.transform.position.z.ToString("0.0") + ") can stand=" + kW.island.CanStand(g.player.transform.position.x, g.player.transform.position.z)
                + ", girl on the ground=" + (kW.lighthouse.girl.transform.position.y < 0.5f) + ", ship at the pier=" + (kW.lighthouse.ship.gameObject.activeSelf && Mathf.Abs(kW.lighthouse.ship.position.z - kW.lighthouse.Berth.z) < 0.2f) + ", camera free=" + !g.rig.cine + ", HUD card gone=" + !g.hud.CineCardUp);
            yield return Wait(1.0f); yield return Shot("end_after");
            kGems0 = Save.D.gems; Ending.Play(); yield return Wait(2.0f); Ending.Skip(); yield return Wait(0.6f);
            bool kCard = g.hud.CineCardUp; yield return Shot("end_skip_card"); g.hud.CineContinue(); yield return Wait(0.5f);
            Debug.Log("[EndTest] played again and skipped after 2 s: card up=" + kCard + ", then state " + g.state + ", emeralds +" + (Save.D.gems - kGems0) + " (the reward is given once), joystick locked=" + InputCtl.Locked);
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "23")
        {
            // the carried items list with many kinds of items: a few rows and a "+N" pill; opened, it scrolls and stays above the buttons on the right
            yield return Wait(3.2f); g.hud.Close(); Teleport(1.5f, 3.4f); yield return Wait(0.5f);
            var vInv = g.hud.transform.Find("safe/main/inv"); var vCap = (RectTransform)vInv.Find("cap"); var vBtn = (RectTransform)g.hud.transform.Find("safe/main/costume");
            var vView = (RectTransform)vInv.Find("view"); var vMore = (RectTransform)vInv.Find("more"); var vScroll = vView.GetComponent<UnityEngine.UI.ScrollRect>();
            var vA = new Vector3[4]; var vB = new Vector3[4]; var vV = new Vector3[4]; var vC = new Vector3[4];
            System.Func<string> vSee = () =>
            {
                vCap.GetWorldCorners(vA); vBtn.GetWorldCorners(vB); vView.GetWorldCorners(vV);
                float vUnit = (vB[1].y - vB[0].y) / 150f; int vRows = 0, vIn = 0; string vLast = "-";
                for (int vI = 0; vI < Balance.ItemCount; vI++)
                {
                    var vR = (RectTransform)vView.Find("content/row" + vI); if (!vR.gameObject.activeSelf) continue;
                    vRows++; vR.GetWorldCorners(vC); bool vVis = vC[0].y >= vV[0].y - vUnit && vC[1].y <= vV[1].y + vUnit; if (vVis) vIn++; vLast = vVis ? "in view" : "out of view";
                }
                return vRows + " kinds, " + vIn + " rows in view (the last kind is " + vLast + "), pill " + (vMore.gameObject.activeSelf ? "\"" + vMore.GetComponentInChildren<UnityEngine.UI.Text>().text + "\"" : "hidden")
                    + ", scrolls=" + vScroll.vertical + ", takes the finger=" + vView.GetComponent<UnityEngine.UI.Image>().raycastTarget + ", ends " + ((vA[0].y - vB[1].y) / vUnit).ToString("0") + " above the costume button (clear=" + (vA[0].y >= vB[1].y) + ")";
            };
            foreach (int vN in new[] { 3, 6, 7, 15, 30 })
            {
                g.player.inv.items.Clear();
                for (int vI = 0; vI < vN && vI < Balance.ItemCount; vI++) for (int vJ = 0; vJ < 1 + vI % 4; vJ++) g.player.inv.Add((Item)vI);
                g.hud.RefreshInventory(); yield return Wait(0.6f);
                Debug.Log("[ListTest] " + vN + " kinds carried, closed: " + vSee());
                yield return Shot("list_" + vN);
                if (!vMore.gameObject.activeSelf) continue;
                g.hud.ToggleInventory(); yield return Wait(0.4f);
                Debug.Log("[ListTest] " + vN + " kinds carried, opened: " + vSee());
                yield return Shot("list_" + vN + "_open");
                if (vScroll.vertical) { vScroll.verticalNormalizedPosition = 0f; yield return Wait(0.3f); Debug.Log("[ListTest] " + vN + " kinds carried, scrolled to the end: " + vSee()); yield return Shot("list_" + vN + "_end"); }
                g.hud.ToggleInventory(); yield return Wait(0.3f);
            }
            g.hud.ToggleInventory(); yield return Wait(0.3f); g.player.inv.items.Clear(); for (int vJ = 0; vJ < 4; vJ++) g.player.inv.Add((Item)vJ); g.hud.RefreshInventory(); yield return Wait(0.4f);
            Debug.Log("[ListTest] opened with 30 kinds, then all but 4 sold: " + vSee());
            g.player.inv.items.Clear(); g.hud.RefreshInventory();
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "22")
        {
            // pets and the kennel, the new player offer, the season pass, rebirth, day and night
            yield return Wait(3.2f); g.hud.Close();
            var uK = g.world.kennel; var uPath = new System.Collections.Generic.List<Vector3>();
            Debug.Log("[PetTest] home island: the strip to the west is land=" + g.world.island.Land(-1, 3) + ", kennel at (" + uK.transform.position.x.ToString("0.0") + ", " + uK.transform.position.z.ToString("0.0") + "), on foot to its ring=" + g.world.island.FindPath(new Vector3(3.2f, 0, 2.6f), uK.ringPos, uPath)
                + ", ring free=" + g.world.island.CanStand(uK.ringPos.x, uK.ringPos.z, 0.3f) + ", pet out at the start=" + (g.world.pet != null));
            Teleport(1.5f, 3.4f); yield return Wait(1.0f); yield return Shot("home_kennel");
            yield return Goto(uK.ringPos.x, uK.ringPos.z, 5f); yield return Wait(1.0f);
            Debug.Log("[PetTest] standing in the kennel's ring: panel open=" + g.hud.PopupOpen);
            yield return Shot("kennel_panel");
            // (the dog is bought with coins)
            int uC1 = Save.D.coins; Save.D.coins = 10; bool uPoor = Pet.Buy(0); Save.D.coins = Balance.PetCost[0] * 3; int uG0 = Save.D.coins; bool uDog = Pet.Buy(0);
            Debug.Log("[PetTest] buying the dog with 10 coins=" + uPoor + ", with three times its price=" + uDog + " (paid " + (uG0 - Save.D.coins) + "), buying it twice=" + Pet.Buy(0) + ", out with the farmer=" + (g.world.pet != null && g.world.pet.kind == 0));
            Save.D.coins = uC1; Save.D.gems = Mathf.Max(Save.D.gems, 400);
            g.hud.Close(); Teleport(uK.ringPos.x, uK.ringPos.z); yield return Wait(1.0f); yield return Shot("kennel_panel_dog"); g.hud.Close();
            // it follows, and fetches what is waiting nearby
            Teleport(6f, 2f); yield return Wait(2.5f);
            Debug.Log("[PetTest] the farmer went 7 m away: the dog is " + (g.world.pet.transform.position - g.player.transform.position).magnitude.ToString("0.0") + " m from him");
            g.AddCoins(50000); g.world.Unlock("market", Vector3.zero); g.world.Unlock("north", Vector3.zero); g.world.Unlock("east", Vector3.zero); g.world.Unlock("bridge2", Vector3.zero); g.world.Unlock("hens", Vector3.zero); yield return Wait(4f); g.hud.Close();
            Pen uHen = null; foreach (var uP in g.world.pens) if (uP.kind == 0) uHen = uP;
            while (g.player.inv.Count > 0) g.player.inv.Pop();
            Teleport(uHen.nest.center.x + 3.4f, uHen.nest.center.z - 2.2f); yield return Wait(1.2f);
            for (int uQ = 0; uQ < 6; uQ++) uHen.nest.Push();
            yield return Wait(1.6f); yield return Shot("pet_fetching");
            yield return Wait(9f);
            Debug.Log("[PetTest] six eggs put in the nest 4 m away: eggs in the bag " + g.player.inv.CountOf(Item.Egg) + ", the dog fetched " + g.world.pet.fetched + " (carries " + Balance.PetCarry[0] + " at a time), left in the nest " + uHen.nest.Count);
            yield return Shot("pet_dog");
            // the cat: quicker, and it runs for emeralds lying about
            bool uCat = Pet.Buy(1); yield return Wait(1.0f);
            for (int uQ = 0; uQ < 40 && g.world.gems.Count == 0; uQ++) g.world.SpawnPickup(false);
            int uGems0 = Save.D.gems; int uLying = g.world.gems.Count;
            if (uLying > 0) { Vector3 uGp = g.world.gems[0].transform.position; Vector3 uSpot; if (StandNear(uGp, 3.5f, 5.5f, out uSpot)) Teleport(uSpot.x, uSpot.z); }
            yield return Wait(8f);
            Debug.Log("[PetTest] cat bought=" + uCat + " (the dog went home=" + (g.world.pet != null && g.world.pet.kind == 1) + "), an emerald lay 4-5 m away: lying before " + uLying + ", now " + g.world.gems.Count + ", emeralds +" + (Save.D.gems - uGems0));
            yield return Shot("pet_cat");
            // what a pet gives everywhere: the dog a quicker step, the cat a better price
            Pet.Choose(-1); float uWalk0 = g.MoveSpeed; int uPrice0 = g.PriceOf(Item.Bread);
            Pet.Choose(0); float uWalkDog = g.MoveSpeed; int uPriceDog = g.PriceOf(Item.Bread);
            Pet.Choose(1); float uWalkCat = g.MoveSpeed; int uPriceCat = g.PriceOf(Item.Bread);
            Debug.Log("[PetTest] walking speed: no pet " + uWalk0.ToString("0.00") + ", with the dog " + uWalkDog.ToString("0.00") + " (+" + Mathf.RoundToInt((uWalkDog / uWalk0 - 1f) * 100f) + "%), with the cat " + uWalkCat.ToString("0.00")
                + "; bread sells for: no pet " + uPrice0 + ", with the dog " + uPriceDog + ", with the cat " + uPriceCat + " (+" + Mathf.RoundToInt((uPriceCat / (float)uPrice0 - 1f) * 100f) + "%)");
            Teleport(g.world.kennel.ringPos.x, g.world.kennel.ringPos.z - 2.5f); yield return Wait(0.6f); yield return Goto(g.world.kennel.ringPos.x, g.world.kennel.ringPos.z, 4f); yield return Wait(0.8f); yield return Shot("kennel_bonus"); g.hud.Close();
            Pet.Choose(-1); yield return Wait(0.3f); bool uNone = g.world.pet == null; Pet.Choose(0); yield return Wait(0.3f);
            Debug.Log("[PetTest] sent home: no pet out=" + uNone + "; the dog taken along again=" + (g.world.pet != null && g.world.pet.kind == 0) + ", owned " + Save.D.pets.Count);

            // the new player offer
            g.hud.Close(); Teleport(3.2f, 2.6f);
            Save.D.level = 1; Save.D.tutStep = 0; Save.D.offerSeen = false; yield return Wait(1.5f);
            bool uEarly = g.hud.PopupOpen;
            Save.D.level = Balance.OfferFromLevel; Save.D.tutStep = Tutorial.Upgrade; yield return Wait(2.2f);
            Debug.Log("[OfferTest] a new farm: offer running=" + Hud.OfferActive + ", " + (Hud.OfferSeconds / 3600f).ToString("0.0") + " h left; window at level 1=" + uEarly + ", at level " + Balance.OfferFromLevel + " after the second lesson=" + g.hud.PopupOpen + ", prices " + Store.PriceText(Store.Find("starter")) + " -> " + Store.PriceText(Store.Find("starter_offer")));
            yield return Shot("offer"); g.hud.Close(); yield return Wait(1.5f);
            bool uAgain = g.hud.PopupOpen; yield return Shot("offer_chip");
            int uOg = Save.D.gems, uOc = Save.D.coins; bool uBought = false; Store.Buy(Store.Find("starter_offer"), ok => uBought = ok); yield return Wait(1.2f);
            Debug.Log("[OfferTest] the window comes by itself only once (again=" + uAgain + "); bought=" + uBought + ": emeralds +" + (Save.D.gems - uOg) + ", coins +" + (Save.D.coins - uOc) + ", starter pack counted as owned=" + Save.D.packs.Contains("starter") + ", offer still running=" + Hud.OfferActive);
            Save.D.packs.Remove("starter"); Save.D.packs.Remove("starter_offer"); Save.D.firstSeen = Offline.Now - (long)(Balance.OfferHours * 3600f) - 60;
            Debug.Log("[OfferTest] not bought and 48 hours over: offer running=" + Hud.OfferActive + "; hidden packs in the store's list: " + (System.Array.Exists(Balance.Packs, uPk => uPk.hidden) ? "left out" : "none"));
            Save.D.firstSeen = Offline.Now; Save.D.packs.Add("starter");

            // the season pass
            g.hud.Close();
            Save.D.seasonId = -1; Season.Refresh(); int uT0 = Season.Tier;
            Progress.Add(Balance.SeasonXpPerTier * 2 + 40); yield return Wait(0.5f);
            int uReady = Season.Ready, uSg = Save.D.gems, uSc = Save.D.coins; int uGot = Season.ClaimAll();
            Debug.Log("[SeasonTest] season " + Season.Number + ", " + Season.DaysLeft + " days left: tier " + uT0 + " -> " + Season.Tier + " after " + (Balance.SeasonXpPerTier * 2 + 40) + " XP, ready " + uReady + ", collected " + uGot + " (coins +" + (Save.D.coins - uSc) + ", emeralds +" + (Save.D.gems - uSg) + "), collecting again " + Season.ClaimAll() + ", pass=" + Season.HasPass);
            g.hud.OpenSeason(); yield return Wait(0.8f); yield return Shot("season_free"); g.hud.Close();
            Services.C.testMode = true; bool uPass = false; Store.Buy(Store.Find("farmpass"), ok => uPass = ok); yield return Wait(1.0f);
            uSg = Save.D.gems; uSc = Save.D.coins; int uReady2 = Season.Ready; int uGot2 = Season.ClaimAll();
            Debug.Log("[SeasonTest] pass bought=" + uPass + " (" + Store.PriceText(Store.Find("farmpass")) + "): ready " + uReady2 + ", collected " + uGot2 + " (coins +" + (Save.D.coins - uSc) + ", emeralds +" + (Save.D.gems - uSg) + ")");
            Progress.Add(Balance.SeasonXpPerTier * 3); yield return Wait(6f);
            g.hud.OpenSeason(); yield return Wait(0.8f); yield return Shot("season_pass");
            {
                // every tier is in the list, and the ones already collected can be scrolled back to
                var seaList = (RectTransform)g.hud.transform.Find("safe/popups/popup_season/win/view/list");
                int seaRows = 0; foreach (Transform c in seaList) if (c.name == "tier") seaRows++;
                float seaAt = seaList.anchoredPosition.y;
                seaList.anchoredPosition = Vector2.zero; yield return Wait(0.3f); yield return Shot("season_scrolled_back");
                seaList.anchoredPosition = new Vector2(0, seaList.sizeDelta.y - ((RectTransform)seaList.parent).sizeDelta.y); yield return Wait(0.3f); yield return Shot("season_scrolled_end");
                Debug.Log("[SeasonTest] tiers in the list " + seaRows + " of " + Balance.SeasonTiers + " (six shown at a time), opened at tier " + (Mathf.RoundToInt(seaAt / 140f) + 1) + " with " + Save.D.seasonFree + " free rewards collected, tier 1 can be scrolled back to=" + (seaAt > 1f) + ", emblem in the window=" + (g.hud.transform.Find("safe/popups/popup_season/win/emblem") != null) + ", on the screen button=" + (g.hud.transform.Find("safe/main/season/face/emblem") != null || g.hud.transform.Find("safe/main/season").GetComponentInChildren<UnityEngine.UI.Text>() != null));
            }
            g.hud.Close();
            Item uWeek; bool uHasWeek = Season.WeekItem(out uWeek);
            Debug.Log("[SeasonTest] thing of the week: " + (uHasWeek ? uWeek + " sells for " + g.PriceOf(uWeek) + " (plain " + Mathf.CeilToInt(Game.BasePrice(uWeek)) + ")" : "none yet") + "; other things at their plain price=" + (g.PriceOf(Item.Egg) == Mathf.CeilToInt(Game.BasePrice(Item.Egg)) || (uHasWeek && uWeek == Item.Egg)));
            Save.D.seasonXp = Balance.SeasonXpPerTier * 99; int uTop = Season.Tier; Season.ClaimAll();
            Save.D.seasonId -= 1; Season.Refresh();
            Debug.Log("[SeasonTest] tiers stop at " + uTop + " of " + Balance.SeasonTiers + "; a new season starts from tier " + Season.Tier + ", collected " + Save.D.seasonFree + ", pass (subscription goes on)=" + Season.HasPass);
            Season.SubEnded();
            Debug.Log("[SeasonTest] the store says the subscription ended: pass=" + Season.HasPass + "; quest targets at 3 fields, level 10: harvest " + Balance.QuestTarget(Stat.Harvested, 3, 10) + ", sell " + Balance.QuestTarget(Stat.Sold, 3, 10) + ", orders " + Balance.QuestTarget(Stat.Orders, 3, 10));

            // rebirth
            Save.D.level = Balance.PrestigeLevel - 1; bool uNotYet = Prestige.CanDo; Save.D.level = Balance.PrestigeLevel;
            int uCorn0 = g.PriceOf(Item.Corn) * 100;
            var uAfter = Prestige.After(Save.D);
            Debug.Log("[RebirthTest] at level " + (Balance.PrestigeLevel - 1) + " allowed=" + uNotYet + ", at level " + Balance.PrestigeLevel + "=" + Prestige.CanDo + ". The farm after it: rebirths " + uAfter.prestige + ", level " + uAfter.level + ", coins " + uAfter.coins + " (had " + Save.D.coins + "), areas " + uAfter.unlocked.Count + " (had " + Save.D.unlocked.Count
                + "), emeralds " + uAfter.gems + " (had " + Save.D.gems + "), pets " + uAfter.pets.Count + ", packs " + uAfter.packs.Count + ", season tier kept=" + (uAfter.seasonXp == Save.D.seasonXp) + ", lessons skipped=" + (uAfter.tutStep >= Tutorial.Steps));
            g.hud.OpenSettings(); yield return Wait(0.8f); yield return Shot("settings_rebirth");
            g.hud.AskPrestige(); yield return Wait(0.8f); yield return Shot("rebirth_confirm"); g.hud.Close();
            float uBase = Game.BasePrice(Item.Bread); Save.D.prestige = 2; float uWith = Game.BasePrice(Item.Bread);
            Save.D.prestige = Balance.PrestigeMax;
            Debug.Log("[RebirthTest] bread sells for " + uBase.ToString("0.0") + ", after two rebirths " + uWith.ToString("0.0") + " (+" + Mathf.RoundToInt((uWith / uBase - 1f) * 100f) + "%); at " + Balance.PrestigeMax + " rebirths allowed again=" + Prestige.CanDo);
            Save.D.prestige = 0; Save.D.level = 5;

            // languages
            g.hud.Close();
            for (int uL = 0; uL < Loc.Count; uL++)
            {
                g.hud.SetLanguage(uL); yield return Wait(0.4f);
                {
                    // the world's signs follow the language too: every pad's sign is written in it
                    string lSign = ""; foreach (var lp in g.world.pads) if (!string.IsNullOrEmpty(lp.title)) { lSign = lp.title; break; }
                    Debug.Log("[LangTest] " + Loc.Names[Loc.Lang] + ": a signpost in the world reads \"" + lSign + "\" (" + g.world.pads.Count + " pads, " + g.world.PreviewCount + " island plates made again)");
                    if (uL == 3) { g.hud.Close(); yield return Wait(0.5f); yield return Shot("lang3_world"); }
                }
                Debug.Log("[LangTest] " + Loc.Names[uL] + ": " + Loc.Translated(uL) + " of " + Loc.KeyCount + " texts; \"" + Loc.T("hire") + "\", \"" + Loc.T("ship_send") + "\", \"" + string.Format(Loc.T("needs_level"), 10) + "\", \"" + Loc.T("pet_info0") + "\", language button \"" + Loc.T("lang_name") + "\", 1234567 -> " + 1234567.ToString("N0", Loc.Culture));
                if (uL < 2) continue;
                g.hud.OpenSettings(); yield return Wait(0.6f); yield return Shot("lang" + uL + "_settings");
                g.hud.OpenShop(); yield return Wait(0.6f); yield return Shot("lang" + uL + "_upgrades");
                g.hud.OpenGoals(1); yield return Wait(0.6f); yield return Shot("lang" + uL + "_quests");
                g.hud.OpenSeason(); yield return Wait(0.6f); yield return Shot("lang" + uL + "_season");
                g.hud.Close();
            }
            g.hud.SetLanguage(1); g.hud.OpenLanguages(); yield return Wait(0.6f);
            Debug.Log("[LangTest] the language menu is open: " + g.hud.PopupKind + " (" + Loc.Count + " languages listed)");
            yield return Shot("language_menu"); g.hud.Close();
            g.hud.SetLanguage(Loc.Count); Debug.Log("[LangTest] one step past the last language is the first again: " + Loc.Names[Loc.Lang]);
            yield return Wait(0.4f);

            // day and night
            Teleport(4.5f, 1.2f); yield return Wait(0.5f);
            foreach (float uH in new[] { 0.3f, 0.665f, 0.8f, 0.95f })
            {
                DayNight.Hour = uH; yield return Wait(0.4f);
                Debug.Log("[DayTest] hour " + uH.ToString("0.00") + ": night in the light " + DayNight.Night.ToString("0.00") + ", sun strength " + g.sun.intensity.ToString("0.00") + ", sun colour (" + g.sun.color.r.ToString("0.00") + ", " + g.sun.color.g.ToString("0.00") + ", " + g.sun.color.b.ToString("0.00") + ")");
                yield return Shot("light_" + (uH < 0.5f ? "day" : uH < 0.7f ? "dusk" : uH < 0.9f ? "night" : "dawn"));
            }
            DayNight.Frozen = false; DayNight.Hour = 0.6f; float uH0 = DayNight.Hour; yield return Wait(2f);
            Debug.Log("[DayTest] running: 2 s moved the hour by " + (DayNight.Hour - uH0).ToString("0.0000") + " (a whole day is " + Balance.DayLength + " s)");
            DayNight.Frozen = true; DayNight.Hour = 0f;
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "21")
        {
            // every piece of land bought but nothing that stands on it: all the pads on land are on offer at once, to look for things lying inside each other
            yield return Wait(3.2f); g.hud.Close();
            Save.D.level = 12; g.AddCoins(500);
            g.world.UnlockLands(); yield return Wait(2f); g.hud.Close();
            Debug.Log("[OverlapTest] pads on offer: " + g.world.pads.Count + "; too close to each other or to something solid: " + g.world.PadClashes());
            yield return TopShot("pads_home", 4f, 2.5f, 44f, 30f);
            yield return TopShot("pads_northwest", 1f, 31f, 44f, 34f);
            yield return TopShot("pads_east", 38f, 2f, 44f, 28f);
            yield return TopShot("pads_wheat", 33f, 25f, 30f, 26f);
            // the fish farm's panel opens at the pier's ring, where the rod is cast too
            Farm vFish = null, vFowl = null; foreach (var vF in g.world.farms) { if (vF.kind == 1) vFish = vF; else vFowl = vF; }
            Teleport(vFish.ringPos.x, vFish.ringPos.z - 2.4f); yield return Wait(0.8f);
            yield return Goto(vFish.ringPos.x, vFish.ringPos.z, 5f); yield return Wait(1.0f);
            Vector3 vPp = g.player.transform.position;
            Debug.Log("[FishFarmTest] the fish farm's ring is the pier's ring=" + ((vFish.ringPos - g.world.fishing.standPos).magnitude < 0.05f) + ": player at (" + vPp.x.ToString("0.0") + ", " + vPp.z.ToString("0.0") + "), panel open=" + g.hud.PopupOpen + ", the button shows " + g.player.action);
            yield return Shot("fish_farm_ring");
            g.ActionDown(); g.ActionUp(); yield return Wait(0.8f);
            Debug.Log("[FishFarmTest] pressed the rod button: panel open=" + g.hud.PopupOpen + ", fishing state " + g.world.fishing.state);
            yield return Shot("fish_farm_casting");
            // farm hands: hired with nothing to carry yet they walk about; with a few things waiting they set out
            vFish.Hire(); vFowl.Hire(); g.hud.Close();
            var vHands = FindObjectsByType<Carrier>(FindObjectsSortMode.None);
            var vAt = new Vector3[vHands.Length]; var vMoved = new float[vHands.Length];
            for (int vI = 0; vI < vHands.Length; vI++) vAt[vI] = vHands[vI].transform.position;
            for (int vQ = 0; vQ < 24; vQ++) { yield return Wait(0.5f); for (int vI = 0; vI < vHands.Length; vI++) { vMoved[vI] += (vHands[vI].transform.position - vAt[vI]).magnitude; vAt[vI] = vHands[vI].transform.position; } }
            string vWalk = ""; for (int vI = 0; vI < vHands.Length; vI++) vWalk += vMoved[vI].ToString("0.0") + " m ";
            Debug.Log("[HandTest] " + vHands.Length + " farm hands with nothing to carry, in 12 s they walked: " + vWalk);
            int vStore = Barn.Count; foreach (var vSrc in vFish.sources) { vSrc.Push(); vSrc.Push(); vSrc.Push(); } foreach (var vSrc in vFowl.sources) { vSrc.Push(); vSrc.Push(); vSrc.Push(); }
            Teleport(13f, 36f); yield return Wait(6f); yield return Shot("farm_hands_working");
            yield return Wait(40f);
            int vLeft = 0; foreach (var vSrc in vFish.sources) vLeft += vSrc.Count; foreach (var vSrc in vFowl.sources) vLeft += vSrc.Count;
            Debug.Log("[HandTest] three things put in each nest and crate: barn storage +" + (Barn.Count - vStore) + " after 46 s, still lying there " + vLeft + " (barn there=" + (g.world.barn != null) + ", full=" + Barn.Full + ")");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "20")
        {
            // the whole map from above, everything bought, for judging where things stand
            yield return Wait(3.2f); g.hud.Close();
            g.world.UnlockAll(); yield return Wait(2f); g.hud.Close();
            foreach (var vF in g.world.fields) vF.ForceRipe();
            yield return Wait(1f);
            yield return TopShot("home", 4f, 2.5f, 44f, 30f);
            yield return TopShot("northwest", 1f, 31f, 44f, 34f);
            yield return TopShot("animals", 34f, 2f, 52f, 28f);
            yield return TopShot("animal_island", 25f, 1.5f, 20f, 24f, 56);
            foreach (var vP in g.world.producers) vP.Fill();
            Teleport(25f, 1.6f); yield return Wait(1.5f); yield return Shot("animal_square");
            Teleport(21f, 6.2f); yield return Wait(1.0f); yield return Shot("animal_hens");
            Teleport(28.6f, 5.6f); yield return Wait(1.0f); yield return Shot("animal_market");
            Teleport(23.2f, 0.6f); yield return Wait(1.0f); yield return Shot("animal_dairy");
            { Factory vD = null; foreach (var vFc in g.world.factories) if (vFc.index == Balance.Dairy) vD = vFc; var vPath = new System.Collections.Generic.List<Vector3>();
              Debug.Log("[DairyTest] ring at (" + vD.ringPos.x.ToString("0.0") + ", " + vD.ringPos.z.ToString("0.0") + ") east of the building at x " + vD.transform.position.x.ToString("0.0") + ", free to stand on=" + g.world.island.CanStand(vD.ringPos.x, vD.ringPos.z, 0.3f) + ", shelf at (" + vD.shelf.center.x.ToString("0.0") + ", " + vD.shelf.center.z.ToString("0.0") + "), on foot from the square=" + g.world.island.FindPath(new Vector3(25f, 0, 2.5f), vD.ringPos, vPath));
              Teleport(vD.ringPos.x, vD.ringPos.z); yield return Wait(1.0f); Debug.Log("[DairyTest] standing in the ring: panel open=" + g.hud.PopupOpen); yield return Shot("animal_dairy_panel"); g.hud.Close();
              for (int vQ = 0; vQ < 6; vQ++) g.player.inv.Add(Item.Milk); yield return Wait(2.5f); vD.Stock = 12; Save.D.factoryLvl[vD.index] = 2; vD.Rebuild(false); Teleport(23.4f, 0.4f); yield return Wait(9f);
              Debug.Log("[DairyTest] milk handed in at the ring, running: cheese on the shelf=" + vD.shelf.Count + ", stock " + vD.Stock); yield return Shot("animal_dairy_max"); }
            Teleport(21.5f, -1.2f); yield return Wait(1.0f); yield return Shot("animal_cows");
            Teleport(28.5f, -1.2f); yield return Wait(1.0f); yield return Shot("animal_sheep");
            Teleport(24f, 9.6f); yield return Wait(1.0f); yield return Shot("animal_north");
            yield return TopShot("wheat", 33f, 25f, 30f, 26f);
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "19")
        {
            // the harbour with its cargo ship, the mine island with its two mines, and the home island without the orange tree
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(200000);
            foreach (string wId in new[] { "market", "north", "east", "east_f", "south", "south_f", "bridge1" }) g.world.Unlock(wId, Vector3.zero);
            yield return Wait(6f); g.hud.Close();
            bool wOrange = false; foreach (var wT in g.world.trees) if (wT.item == Item.Orange) wOrange = true;
            Debug.Log("[HarborTest] orange tree on the map=" + wOrange + ", in the collection=" + (System.Array.IndexOf(Balance.CollectionItems, Item.Orange) >= 0) + ", harbour costs " + Balance.HarborCost
                + ", mine island pad on offer=" + (g.world.PadFor("mine") != null) + " for " + Balance.MineLandCost + ", harbour open before buying=" + Shipping.Unlocked);
            // fruit trees stand on their land from the start and are bought at the pad beside them
            {
                FruitTree wTree = null; foreach (var wT in g.world.lockedTrees) if (wT.item == Item.Peach) wTree = wT;
                Pad wTp = g.world.PadFor(World.TreeId(Item.Peach));
                Debug.Log("[TreeTest] peach tree on the north land: standing there=" + (wTree != null) + (wTree != null ? " at (" + wTree.transform.position.x.ToString("0.0") + ", " + wTree.transform.position.z.ToString("0.0") + "), locked=" + wTree.locked : "")
                    + ", counted among the trees=" + g.world.trees.Exists(t => t.item == Item.Peach) + ", pad beside it=" + (wTp != null) + (wTp != null ? " for " + wTp.cost : "") + ", customers can ask for peaches=" + Orders.Available().Contains(Item.Peach) + ", the land west of the home island is gone=" + !g.world.island.Land(-3, 5));
                Teleport(wTree.transform.position.x - 0.8f, wTree.transform.position.z - 0.5f); yield return Wait(1.0f);
                Debug.Log("[TreeTest] next to the locked tree the button shows " + g.player.action);
                yield return Shot("tree_locked");
                g.world.CompletePad(wTp); yield return Wait(0.45f); yield return Shot("tree_unlocking"); yield return Wait(2.2f); g.hud.Close();
                Debug.Log("[TreeTest] bought: locked=" + wTree.locked + ", ripe=" + wTree.ripe + ", counted among the trees=" + g.world.trees.Contains(wTree) + ", pad gone=" + (g.world.PadFor(World.TreeId(Item.Peach)) == null) + ", button now " + g.player.action + ", customers can ask for peaches=" + Orders.Available().Contains(Item.Peach));
                yield return Shot("tree_bought");
                var wV11 = new SaveData { version = 11 }; wV11.unlocked.Add("grove"); wV11.unlocked.Add("lav"); wV11.unlocked.Add("north");
                bool wM12; var wC12 = Save.Parse(JsonUtility.ToJson(wV11), out wM12);
                Debug.Log("[SaveTest] v11 save with the grove and the lavender island: migrated=" + wM12 + " version=" + wC12.version + ", keeps the peach tree=" + wC12.unlocked.Contains(World.TreeId(Item.Peach)) + ", the plum tree=" + wC12.unlocked.Contains(World.TreeId(Item.Plum)) + ", a tree whose land it does not own=" + wC12.unlocked.Contains(World.TreeId(Item.Pear)));
            }
            // the harbour is offered from level 10 on
            Teleport(11.2f, -3.4f); yield return Wait(1.0f); yield return Shot("harbor_locked");
            bool wEarly = g.world.PadFor("harbor") != null; int wLvl0 = Save.D.level;
            Save.D.level = Balance.HarborLevel; GameEvents.Level(Balance.HarborLevel); yield return Wait(1.5f); g.hud.Close();
            Debug.Log("[HarborTest] at level " + wLvl0 + " the harbour pad is on offer=" + wEarly + "; at level " + Balance.HarborLevel + "=" + (g.world.PadFor("harbor") != null));
            // selling from the barn's panel, and the workers' pace
            int wSc = Save.D.coins, wSold = Save.D.sold; for (int wQ = 0; wQ < 30; wQ++) { Save.D.store.Add((int)Item.Corn); Save.D.store.Add((int)Item.Potato); }
            int wValue = Barn.StoreValue, wPaid = g.world.barn.SellAll();
            Debug.Log("[BarnTest] 30 corn and 30 potatoes in storage are worth " + wValue + ": sold for " + wPaid + ", coins +" + (Save.D.coins - wSc) + ", counted as sold +" + (Save.D.sold - wSold) + ", left in storage " + Barn.Count + ", selling an empty storage pays " + g.world.barn.SellAll()
                + " | worker speed " + Barn.WorkerSpeed(0).ToString("0.00") + " (was 2.40), time per cell " + Barn.WorkerActTime(0).ToString("0.00") + " s (was 0.30)");
            for (int wQ = 0; wQ < 12; wQ++) Save.D.store.Add((int)Item.Strawberry);
            Teleport(g.world.barn.hirePos.x, g.world.barn.hirePos.z); yield return Wait(1.0f); yield return Shot("barn_sell"); g.hud.Close(); g.world.barn.SellAll();
            Debug.Log("[HarborTest] before it is bought: the dark pier stands there=" + (g.world.harborPreview != null) + ", it can be walked on=" + g.world.island.WalkAt(12f, -7.5f));
            Teleport(11.5f, -2.6f); yield return Wait(1.0f); yield return Shot("harbor_pad");
            g.world.Unlock("harbor", new Vector3(12f, 0, -4.4f)); yield return Wait(3f); g.hud.Close();
            Debug.Log("[HarborTest] bought: the dark pier is gone=" + (g.world.harborPreview == null) + ", the real one can be walked on=" + g.world.island.WalkAt(12f, -7.5f));
            var wH = g.world.harbor; var wPath = new System.Collections.Generic.List<Vector3>();
            string wCargo = ""; int wTotal = 0; foreach (var wC in Shipping.Crates) { wCargo += (Item)wC.item + " x" + wC.count + " (" + wC.coins + ") "; wTotal += wC.coins; }
            Debug.Log("[HarborTest] bought: ship at the pier=" + Shipping.Docked + ", crates " + Shipping.Crates.Count + ": " + wCargo + "| leaves in " + Shipping.SecondsLeft + " s, on foot to the ring=" + g.world.island.FindPath(new Vector3(3.2f, 0, 2.6f), wH.ringPos, wPath)
                + ", ring free=" + g.world.island.CanStand(wH.ringPos.x, wH.ringPos.z, 0.3f));
            Teleport(12f, -5.2f); yield return Wait(1.2f); yield return Shot("harbor");
            yield return Goto(wH.ringPos.x, wH.ringPos.z, 5f); yield return Wait(1.0f);
            Debug.Log("[HarborTest] walked onto the pier: panel open=" + g.hud.PopupOpen + ", player at z " + g.player.transform.position.z.ToString("0.0") + " height " + g.player.transform.position.y.ToString("0.00"));
            yield return Shot("harbor_panel");
            int wCoins = Save.D.coins, wGems = Save.D.gems, wChests = Save.D.chests[0], wOrders = Stats.Get(Stat.Orders);
            Debug.Log("[HarborTest] loading a crate without the goods=" + Shipping.Load(0) + ", sending an empty ship=" + Shipping.Send());
            var wFirst = Shipping.Crates[0]; for (int wQ = 0; wQ < wFirst.count; wQ++) Save.D.store.Add(wFirst.item);
            bool wLoad0 = Shipping.Load(0); yield return Wait(0.6f);
            Debug.Log("[HarborTest] with the goods in the barn: loaded=" + wLoad0 + ", coins +" + (Save.D.coins - wCoins) + " (nothing is paid while loading), filled " + Shipping.Filled + "/" + Shipping.Crates.Count + ", loading it twice=" + Shipping.Load(0) + ", sending it one crate full=" + Shipping.Send() + ", still at the pier=" + Shipping.Docked);
            g.hud.Close(); Teleport(wH.ringPos.x, wH.ringPos.z); yield return Wait(1.0f); yield return Shot("harbor_one_loaded");
            for (int wI = 1; wI < Shipping.Crates.Count; wI++) { var wC = Shipping.Crates[wI]; for (int wQ = 0; wQ < wC.count; wQ++) g.player.inv.Add((Item)wC.item); Shipping.Load(wI); }
            g.hud.Close(); Teleport(wH.ringPos.x, wH.ringPos.z); yield return Wait(1.0f);
            Debug.Log("[HarborTest] all five loaded: still at the pier=" + Shipping.Docked + " (" + wH.phase + "), coins +" + (Save.D.coins - wCoins) + ", ready to send=" + Shipping.AllLoaded + ", reward shown " + (Shipping.CratesValue + Shipping.Bonus));
            yield return Shot("harbor_full");
            int wReward = Shipping.CratesValue + Shipping.Bonus; bool wSent = Shipping.Send();
            Debug.Log("[HarborTest] sent=" + wSent + ": coins +" + (Save.D.coins - wCoins) + " (crates " + wTotal + " + bonus " + Shipping.LastBonus + " = " + wReward + "), emeralds +" + (Save.D.gems - wGems) + ", wooden chests +" + (Save.D.chests[0] - wChests)
                + ", counted as orders +" + (Stats.Get(Stat.Orders) - wOrders) + ", next ship in " + Shipping.SecondsLeft + " s (" + (Shipping.SecondsLeft / 3600f).ToString("0.0") + " h), sending again=" + Shipping.Send() + ", loading after it sailed=" + Shipping.Load(0));
            g.hud.Close(); Teleport(wH.ringPos.x + 0.3f, wH.ringPos.z + 1.4f); yield return Wait(1.2f);
            Debug.Log("[HarborTest] a second after sending the ship is " + wH.phase); yield return Shot("harbor_leaving_1");
            yield return Wait(2.5f); yield return Shot("harbor_leaving_2");
            yield return Wait(Balance.ShipSailSeconds); Debug.Log("[HarborTest] " + Balance.ShipSailSeconds + " s later the ship is " + wH.phase); yield return Shot("harbor_away");
            Notify.Plan(); Debug.Log("[HarborTest] reminder for the next ship in " + Notify.ShipIn + " s");
            Save.D.shipAt = Offline.Now - Shipping.Period + 1; yield return Wait(3f);
            Debug.Log("[HarborTest] three hours later: a ship is in=" + Shipping.Docked + " and it is " + wH.phase + ", crates " + Shipping.Crates.Count + ", filled " + Shipping.Filled + ", leaves in " + Shipping.SecondsLeft + " s");
            yield return Shot("harbor_arriving_1"); yield return Wait(2.5f); yield return Shot("harbor_arriving_2");
            yield return Wait(Balance.ShipSailSeconds); Debug.Log("[HarborTest] " + Balance.ShipSailSeconds + " s later it is " + wH.phase); yield return Shot("harbor_new_ship");
            // a ship that is not sent in time leaves on its own and pays for what is aboard, without the bonus
            var wPc = Shipping.Crates[0]; for (int wQ = 0; wQ < wPc.count; wQ++) Save.D.store.Add(wPc.item); Shipping.Load(0);
            int wPart0 = Save.D.coins; Save.D.shipAt = Offline.Now - Shipping.Period - 5; yield return Wait(2.5f);
            Debug.Log("[HarborTest] not sent in time with one crate aboard: coins +" + (Save.D.coins - wPart0) + " (that crate was worth " + wPc.coins + "), a new ship is in=" + Shipping.Docked + ", filled " + Shipping.Filled + ", the old one is " + wH.phase + "; calling a ship that is still here does nothing=" + (Save.D.shipAt == CallShip()));
            yield return Wait(Balance.ShipSailSeconds * 2f + 2f); Debug.Log("[HarborTest] after the change-over the ship is " + wH.phase);
            g.hud.Close();
            // without a connection the game waits, unless the offline pack is owned
            {
                Teleport(3.2f, 2.6f); yield return Wait(0.5f);
                Net.Forced = false; yield return Wait(1.6f);
                Vector3 wP0 = g.player.transform.position; InputCtl.Override = new Vector2(1, 0); yield return Wait(1.0f); InputCtl.Override = Vector2.zero;
                Debug.Log("[NetTest] connection gone: notice up=" + g.hud.NoNetShowing + ", the farmer moved " + (g.player.transform.position - wP0).magnitude.ToString("0.00") + " m while steering, pack shown for " + Store.PriceText(System.Array.Find(Balance.Packs, wPk => wPk.noAds)) + " (" + Loc.T("pack_noads") + ")");
                yield return Shot("no_net");
                Save.D.noAds = true; yield return Wait(1.6f); bool wPackOk = !g.hud.NoNetShowing;
                Save.D.noAds = false; yield return Wait(1.6f); bool wBack = g.hud.NoNetShowing;
                Net.Forced = true; yield return Wait(1.6f);
                InputCtl.Override = new Vector2(1, 0); wP0 = g.player.transform.position; yield return Wait(0.6f); InputCtl.Override = Vector2.zero;
                Debug.Log("[NetTest] with the offline pack the notice goes=" + wPackOk + ", without it it is back=" + wBack + ", connection back: notice up=" + g.hud.NoNetShowing + ", the farmer moved " + (g.player.transform.position - wP0).magnitude.ToString("0.00") + " m");
                Net.Forced = null;
            }
            // the hen house is bought on its own
            {
                g.world.Unlock("bridge2", Vector3.zero); yield return Wait(3f); g.hud.Close();
                int wHens0 = 0; foreach (var wPn in g.world.pens) if (wPn.kind == 0) wHens0++;
                Pad wHp = g.world.PadFor("hens");
                Teleport(20.7f, 5.8f); yield return Wait(1.0f); yield return Shot("hens_pad");
                Debug.Log("[HenTest] animal island bought: hen houses " + wHens0 + ", markets on it " + (g.world.NearestMarket(new Vector3(29f, 0, 8f)) != null) + ", hen house pad on offer=" + (wHp != null) + (wHp != null ? " for " + wHp.cost : ""));
                g.world.CompletePad(wHp); yield return Wait(3f); g.hud.Close();
                int wHens1 = 0; Pen wHen = null; foreach (var wPn in g.world.pens) if (wPn.kind == 0) { wHens1++; wHen = wPn; }
                Teleport(wHen.ringPos.x, wHen.ringPos.z); yield return Wait(1.0f);
                Debug.Log("[HenTest] bought: hen houses " + wHens1 + ", standing in its ring: panel open=" + g.hud.PopupOpen);
                yield return Shot("hens_bought"); g.hud.Close();
                var wV14 = new SaveData { version = 14 }; wV14.unlocked.Add("bridge2");
                bool wM15; var wC15 = Save.Parse(JsonUtility.ToJson(wV14), out wM15);
                Debug.Log("[SaveTest] v14 save with the animal island: migrated=" + wM15 + " version=" + wC15.version + ", keeps its hen house=" + wC15.unlocked.Contains("hens"));
            }
            // mines: emeralds and coins made in real time, collected with a tap, three very expensive levels
            g.world.Unlock("mine", Vector3.zero); yield return Wait(3f); g.hud.Close();
            Teleport(-6.5f, 2.2f); yield return Wait(1.2f); yield return Shot("mine_island_empty");
            Debug.Log("[MineTest] island " + Balance.MineLandCost + ", emerald mine pad " + g.world.PadFor("mine_0").cost + ", gold mine pad " + g.world.PadFor("mine_1").cost + ", upgrades " + Balance.MineCost[0][1] + "/" + Balance.MineCost[0][2] + " and " + Balance.MineCost[1][1] + "/" + Balance.MineCost[1][2]);
            g.world.Unlock("mine_0", Vector3.zero); g.world.Unlock("mine_1", Vector3.zero); yield return Wait(3f); g.hud.Close();
            foreach (var wP in new System.Collections.Generic.List<Pad>(g.world.pads)) if (wP.id.StartsWith("mine_")) { g.world.pads.Remove(wP); Destroy(wP.gameObject); }
            Teleport(-8.6f, 2.0f); yield return Wait(1.5f); yield return Shot("mine_island");
            foreach (var wM in g.world.mines)
            {
                string wN = wM.Gems ? "emerald" : "gold";
                Debug.Log("[MineTest] " + wN + " new: level " + (wM.Lvl + 1) + ", " + wM.PerHour + " an hour, holds " + wM.Cap + ", waiting " + wM.Stock + ", full in " + wM.SecondsToFull + " s, a tap with nothing waiting gives " + wM.Collect());
                Save.D.mineFrom[wM.kind] = Offline.Now - 3600 - 1800;        // an hour and a half later
                int wAfter = wM.Stock;
                Save.D.mineFrom[wM.kind] = Offline.Now - 10 * 3600;          // ten hours later: full, and no more
                Debug.Log("[MineTest] " + wN + ": after 1.5 hours " + wAfter + ", after 10 hours " + wM.Stock + " (holds " + wM.Cap + "), full in " + wM.SecondsToFull + " s");
            }
            yield return Wait(1.2f); yield return Shot("mine_ready");
            // a tap on the symbol
            var wCam = g.rig.cam; var wE = g.world.mines[0]; var wG = g.world.mines[1];
            Vector3 wSp = wCam.WorldToScreenPoint(wE.BubblePos);
            int wGems0 = Save.D.gems, wCoins0 = Save.D.coins, wWait = wE.Stock, wWaitG = wG.Stock;
            bool wMiss = wE.Tapped(wCam, (Vector2)wSp + new Vector2(Screen.height * 0.3f, 0)), wHit = wE.Tapped(wCam, wSp), wOther = wG.Tapped(wCam, wSp);
            if (wHit) wE.Collect();
            yield return Wait(0.35f); yield return Shot("mine_collecting");
            yield return Wait(1.6f);
            Debug.Log("[MineTest] tap beside the symbol hits=" + wMiss + ", on it=" + wHit + " (the other mine=" + wOther + "): " + wWait + " waiting -> emeralds +" + (Save.D.gems - wGems0) + ", left " + wE.Stock + ", next in " + (3600 / wE.PerHour) + " s at most (full in " + wE.SecondsToFull + " s)");
            wG.Collect(); yield return Wait(2f);
            Debug.Log("[MineTest] gold: " + wWaitG + " waiting -> coins +" + (Save.D.coins - wCoins0) + ", left " + wG.Stock);
            // the part of an hour already worked is kept when collecting before the mine is full
            Save.D.mineFrom[0] = Offline.Now - 5400; wE.Collect(); yield return Wait(1.5f);
            Debug.Log("[MineTest] collected 1 after an hour and a half: the next one is " + (wE.SecondsToFull - (wE.Cap - 1) * 3600 / wE.PerHour) + " s away (half an hour kept)");
            // the panel and the levels
            Save.D.mineFrom[0] = Offline.Now - 3700;
            Teleport(wE.ringPos.x, wE.ringPos.z); yield return Wait(1.0f);
            Debug.Log("[MineTest] standing in the ring: panel open=" + g.hud.PopupOpen + ", upgrading without the coins=" + (Save.D.coins >= wE.UpgradeCost ? "(has them)" : wE.Upgrade().ToString()));
            yield return Shot("mine_panel");
            g.hud.Close();
            foreach (var wM in g.world.mines)
            {
                string wLine = "";
                Save.D.mineFrom[wM.kind] = Offline.Now - 3600; int wKeep = wM.Stock;
                for (int wQ = 0; wQ < 3; wQ++)
                {
                    int wCost = wM.UpgradeCost; g.AddCoins(wCost); int wHad = Save.D.coins; bool wUp = wM.Upgrade();
                    wLine += (wUp ? "paid " + (wHad - Save.D.coins) : "refused") + " -> level " + (wM.Lvl + 1) + ": " + wM.PerHour + " an hour, holds " + wM.Cap + ", " + wM.GetComponent<MeshFilter>().sharedMesh.name + "; ";
                    if (!wUp) Save.D.coins -= wCost;
                    if (wM.kind == 0 && wUp) { yield return Wait(1.2f); Teleport(-8.6f, 2.0f); yield return Wait(0.6f); yield return Shot("mine_level" + (wM.Lvl + 1)); }
                }
                Debug.Log("[MineTest] " + (wM.Gems ? "emerald" : "gold") + " upgrades: " + wLine + "| what was waiting is kept: " + wKeep + " -> " + wM.Stock);
            }
            Save.D.mineFrom[0] = Offline.Now - 10 * 3600; Save.D.mineFrom[1] = Offline.Now - 10 * 3600;
            Teleport(g.world.mines[1].ringPos.x, g.world.mines[1].ringPos.z); yield return Wait(1.0f); yield return Shot("mine_panel_max"); g.hud.Close();
            Teleport(-8.6f, 2.0f); yield return Wait(1.2f); yield return Shot("mine_island_max");
            Notify.Plan(); Save.D.mineHeld[0] = 0; Save.D.mineFrom[0] = Offline.Now; Notify.Plan();
            Debug.Log("[MineTest] at the top: emerald " + wE.PerHour + " an hour holds " + wE.Cap + ", gold " + wG.PerHour + " an hour holds " + wG.Cap + "; reminder when the mines are full in " + Notify.MinesIn + " s; customers ask for ore=" + (Orders.Available().Contains(Item.Stone) || Orders.Available().Contains(Item.GoldOre))
                + ", collection staff " + Collection.StaffTotal + ", items " + Collection.ItemsTotal);
            g.hud.OpenMap(); yield return Wait(0.7f); yield return Shot("map_mines"); g.hud.Close();
            Teleport(9.5f, 8.6f); yield return Wait(1.0f); yield return Shot("north_no_orange");
            var wV7 = new SaveData { version = 7 }; wV7.orders.Add(new OrderSave { item = (int)Item.Orange, count = 6, coins = 270 }); wV7.orders.Add(new OrderSave { item = (int)Item.Peach, count = 5, coins = 340 });
            bool wMig; var wC8 = Save.Parse(JsonUtility.ToJson(wV7), out wMig);
            Debug.Log("[SaveTest] v7 save: migrated=" + wMig + " version=" + wC8.version + ", orange order gone=" + (wC8.orders[0].count == 0) + ", peach order kept=" + (wC8.orders[1].count == 5));
            var wV8 = new SaveData { version = 8, coins = 500 }; wV8.unlocked.Add("mine"); wV8.unlocked.Add("mine_0"); wV8.unlocked.Add("mine_1");
            var wC9 = Save.Parse(JsonUtility.ToJson(wV8), out wMig);
            Debug.Log("[SaveTest] v8 save with the old cheap mines: migrated=" + wMig + " version=" + wC9.version + ", coins 500 -> " + wC9.coins + ", mines still owned=" + (wC9.unlocked.Contains("mine_0") || wC9.unlocked.Contains("mine_1")) + ", island kept=" + wC9.unlocked.Contains("mine"));
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "18")
        {
            // the reworked map: no hives on the lavender island, pineapple where chili grew, an animal island with sheep
            // and without fields, one wheat island with the mill and the bakery in the same yard, three hours away at most
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(90000); g.world.UnlockAll(); yield return Wait(1.5f); g.hud.Close();
            string yFields = ""; foreach (var yF in g.world.fields) yFields += yF.crop + " (" + yF.center.x.ToString("0.0") + ", " + yF.center.z.ToString("0.0") + ") " + yF.cells.Length + " cells; ";
            string yTrees = ""; foreach (var yT in g.world.trees) yTrees += yT.item + " ";
            Debug.Log("[MapTest7] fields: " + yFields);
            Debug.Log("[MapTest7] fruit trees: " + yTrees + "| pads left after buying everything=" + g.world.pads.Count);
            Pen ySheep = null; foreach (var yP in g.world.pens) if (yP.sheep) ySheep = yP;
            Factory yMill = null, yPine = g.world.FactoryFor(Item.Pineapple); foreach (var yFc in g.world.factories) if (yFc.index == Balance.Mill) yMill = yFc;
            var yPath = new System.Collections.Generic.List<Vector3>();
            Vector3 yHome = new Vector3(3.2f, 0, 2.6f);
            Debug.Log("[MapTest7] on foot from home: sheep ring=" + g.world.island.FindPath(yHome, ySheep.ringPos, yPath) + ", wool stand=" + g.world.island.FindPath(yHome, ySheep.nest.center + new Vector3(0, 0, -0.8f), yPath)
                + ", mill ring=" + g.world.island.FindPath(yHome, yMill.ringPos, yPath) + ", bakery ring=" + g.world.island.FindPath(yHome, g.world.bakery.ringPos, yPath)
                + ", bakery from the mill without a bridge=" + (g.world.island.Land(31, 30) && g.world.island.Land(32, 30) && g.world.island.Land(30, 26) && g.world.island.Land(30, 27))
                + ", pineapple factory ring=" + g.world.island.FindPath(yHome, yPine.ringPos, yPath) + ", grape island=" + g.world.island.FindPath(yHome, new Vector3(39f, 0, 4f), yPath)
                + ", old orchard and mill land gone=" + (!g.world.island.Land(44, 22) && !g.world.island.Land(49, 22)) + ", old bakery bridge is land=" + g.world.island.Land(29, 28));
            bool yRings = true;
            foreach (var yM in g.world.markets) if (!g.world.island.CanStand(yM.sellPos.x, yM.sellPos.z, 0.3f)) yRings = false;
            foreach (var yFc in g.world.factories) if (!g.world.island.CanStand(yFc.ringPos.x, yFc.ringPos.z, 0.3f)) yRings = false;
            if (!g.world.island.CanStand(g.world.bakery.ringPos.x, g.world.bakery.ringPos.z, 0.3f) || !g.world.island.CanStand(ySheep.ringPos.x, ySheep.ringPos.z, 0.3f)) yRings = false;
            Debug.Log("[MapTest7] every ring free to stand on=" + yRings + ", pineapple: price " + g.PriceOf(Item.Pineapple) + ", juice " + g.PriceOf(Item.PineJuice) + ", its worker is hired at the factory=" + (Factory.IndexFor(Item.Pineapple) == 2)
                + " for " + Barn.Costs[Balance.CropIndex(Item.Pineapple)] + ", " + Loc.T("fac2") + " / " + Loc.T("pad_pine"));
            var yCan = Orders.Available(); string yGone = "";
            foreach (Item yIt in new[] { Item.Cotton, Item.Chili, Item.Coconut, Item.Fig, Item.Banana, Item.Honey }) if (yCan.Contains(yIt)) yGone += yIt + " ";
            Debug.Log("[MapTest7] customers can ask for " + yCan.Count + " things, wool among them=" + yCan.Contains(Item.Wool) + ", removed things still asked for: " + (yGone == "" ? "none" : yGone)
                + "| collection " + Collection.ItemsTotal + " items, " + Collection.StaffTotal + " staff");
            // sheep
            Debug.Log("[SheepTest] " + ySheep.Count + "/" + ySheep.Max + " sheep, wool every " + ySheep.nest.interval.ToString("0.0") + " s, next sheep " + ySheep.BuyCost + ", wool " + g.PriceOf(Item.Wool) + " coins");
            Teleport(ySheep.ringPos.x + 1.6f, ySheep.ringPos.z - 1.0f); yield return Wait(1.5f); yield return Shot("sheep_meadow");
            Teleport(ySheep.ringPos.x, ySheep.ringPos.z); yield return Wait(1.0f);
            Debug.Log("[SheepTest] standing in the ring: panel open=" + g.hud.PopupOpen);
            yield return Shot("sheep_panel");
            while (ySheep.Count < ySheep.Max) ySheep.Buy();
            ySheep.HireWorker(); g.hud.Close();
            Teleport(ySheep.ringPos.x + 1.6f, ySheep.ringPos.z - 1.0f); ySheep.nest.Fill(); yield return Wait(4f); yield return Shot("sheep_full");
            float yOff = Offline.RatePerMinute();
            Debug.Log("[SheepTest] " + ySheep.Count + " sheep with the shepherd: wool every " + ySheep.nest.interval.ToString("0.0") + " s, stand holds " + ySheep.nest.cap + ", staff earn " + yOff.ToString("0") + " a minute while away");
            // the other changed places
            Teleport(27.6f, 3.4f); yield return Wait(1.2f); yield return Shot("farmyard");
            Teleport(21.8f, 4.2f); yield return Wait(1.0f); yield return Shot("hen_yard");
            Teleport(-2.6f, 19.0f); yield return Wait(1.2f); yield return Shot("lavender_island");
            Teleport(32f, 28.6f); yield return Wait(1.2f); yield return Shot("mill_bakery_yard");
            Teleport(yMill.ringPos.x, yMill.ringPos.z); yield return Wait(1.0f); yield return Shot("mill_panel"); g.hud.Close();
            Teleport(g.world.bakery.ringPos.x, g.world.bakery.ringPos.z); yield return Wait(1.0f); yield return Shot("bakery_panel"); g.hud.Close();
            Teleport(30f, 24.8f); yield return Wait(1.0f); yield return Shot("wheat_island");
            foreach (var yF in g.world.fields) yF.ForceRipe();
            Teleport(38.4f, -5.2f); yield return Wait(1.5f); yield return Shot("pineapple_island");
            Teleport(yPine.ringPos.x, yPine.ringPos.z); yield return Wait(1.0f); yield return Shot("pineapple_factory_panel"); g.hud.Close();
            // the three crops that were redrawn, ripe and in the bag
            Teleport(6.5f, 2.9f); yield return Wait(1.0f); yield return Shot("corn_ripe");
            Teleport(11.5f, 0.6f); yield return Wait(1.0f); yield return Shot("potato_ripe");
            Teleport(4.4f, -5.6f); yield return Wait(1.0f); yield return Shot("strawberry_ripe");
            for (int yQ = 0; yQ < 4; yQ++) { g.player.inv.Add(Item.Corn); g.player.inv.Add(Item.Potato); g.player.inv.Add(Item.Strawberry); g.player.inv.Add(Item.Wool); g.player.inv.Add(Item.PineJuice); }
            yield return Wait(0.8f); yield return Shot("new_items");
            g.hud.OpenMap(); yield return Wait(0.7f); yield return Shot("map_all"); g.hud.Close();
            g.hud.OpenShop(); yield return Wait(0.7f); yield return Shot("upgrade_tree"); g.hud.Close();
            // offline: three hours at most
            Save.D.offlineLvl = 0; float yH0 = Offline.MaxSeconds / 3600f; Save.D.offlineLvl = Upgrades.Max(Up.Offline); float yH1 = Offline.MaxSeconds / 3600f;
            Offline.PendingCoins = 0; Offline.PendingSeconds = 0; Offline.Simulate(3 * 3600); int yC3 = Offline.PendingCoins; Offline.PendingCoins = 0; Offline.PendingSeconds = 0; Offline.Simulate(12 * 3600); int yC12 = Offline.PendingCoins;
            Debug.Log("[OfflineTest7] hours: " + yH0 + " at first, " + yH1 + " with the node at its top (level " + Upgrades.Max(Up.Offline) + ", costs " + Balance.UpgradeCost(Up.Offline, 0) + " then " + Balance.UpgradeCost(Up.Offline, 1)
                + "); 3 hours away pays " + yC3 + ", 12 hours away pays " + yC12);
            yield return Wait(1.0f); yield return Shot("offline_3h"); g.hud.Close();
            // vibration, the rating window, reminders, and the settings window that switches them
            int yHap = Haptics.Count; GameEvents.Purchase("upgrade", "test"); int yHap1 = Haptics.Count - yHap; yield return Wait(0.2f);
            Save.D.haptics = false; yHap = Haptics.Count; GameEvents.Purchase("upgrade", "test"); int yHap2 = Haptics.Count - yHap; Save.D.haptics = true;
            Debug.Log("[FeelTest] a purchase taps " + yHap1 + " time(s); with vibration switched off " + yHap2);
            Rating.Force = true; Save.D.rateAsked = 0; Save.D.rated = false; int yAsk = Rating.Asked;
            GameEvents.Level(Balance.RateLevels[0] - 1); int yAskA = Rating.Asked - yAsk; GameEvents.Level(Balance.RateLevels[0]); int yAskB = Rating.Asked - yAsk; GameEvents.Level(Balance.RateLevels[0]); int yAskC = Rating.Asked - yAsk;
            Debug.Log("[FeelTest] rating asked: one level early " + yAskA + ", at level " + Balance.RateLevels[0] + " " + yAskB + ", same level again " + yAskC + ", window waits for the banner=" + (Rating.Pending && !g.hud.PopupOpen) + ", store page " + Rating.StoreUrl);
            yield return Wait(7f); bool yRateOpen = g.hud.PopupOpen; yield return Shot("rate_window"); g.hud.Close();
            Save.D.rated = true; yAsk = Rating.Asked; GameEvents.Level(Balance.RateLevels[1]); Debug.Log("[FeelTest] rating window opened=" + yRateOpen + "; after the store page was opened, asked again " + (Rating.Asked - yAsk)); Rating.Force = false;
            yield return Wait(6f); g.hud.Close();
            Save.D.beeHives = 2; Save.D.beeCombs[0] = 1; Save.D.beeNext[0] = Offline.Now + 100; Save.D.beeCombs[1] = 3; Save.D.beeNext[1] = 0; Notify.Plan();
            Debug.Log("[FeelTest] reminders: earnings in " + Notify.EarningsIn + " s (" + (Offline.MaxSeconds / 3600f) + " h), hives full in " + Notify.HivesIn + " s (one hive needs 2 more combs), permission asked after a hire=" + Save.D.notifyAsked);
            g.hud.OpenSettings(); yield return Wait(0.7f); yield return Shot("settings"); g.hud.Close();
            // a save from the version before
            var yV6 = new SaveData { version = 6, coins = 1000, beekeeper = true, offlineLvl = 5 };
            foreach (string yId in new[] { "bridge2", "snow", "snow_f", "ceast", "ceast_f", "grape", "chili", "chili_f", "chili_fac", "lav", "wheat", "wheat_f", "wheat_f_fac", "bakery" }) yV6.unlocked.Add(yId);
            yV6.workers.AddRange(new[] { 0, 2, 4, 7 }); yV6.workerLvl = new System.Collections.Generic.List<int> { 1, 0, 2, 0, 1, 0, 0, 3, 0 }; yV6.cropXp = new System.Collections.Generic.List<int> { 0, 0, 50, 0, 10, 0, 0, 300, 0 };
            yV6.orders.Add(new OrderSave { item = (int)Item.Cotton, count = 20, coins = 600 }); yV6.orders.Add(new OrderSave { item = (int)Item.Egg, count = 5, coins = 70 });
            bool yMig; var yC7 = Save.Parse(JsonUtility.ToJson(yV6), out yMig);
            string yW = ""; foreach (int yI in yC7.workers) yW += Balance.Crops[yI] + " lv" + yC7.workerLvl[yI] + " ";
            Debug.Log("[SaveTest] v6 save: migrated=" + yMig + " version=" + yC7.version + ", coins 1000 -> " + yC7.coins + ", workers: " + yW + ", pineapple crop xp=" + yC7.cropXp[4] + ", beekeeper=" + yC7.beekeeper + ", offline level " + yC7.offlineLvl
                + ", removed ids left=" + (yC7.unlocked.Contains("snow_f") || yC7.unlocked.Contains("ceast") || yC7.unlocked.Contains("ceast_f")) + ", kept " + yC7.unlocked.Count + " areas, cotton order gone=" + (yC7.orders[0].count == 0) + ", egg order kept=" + (yC7.orders[1].count == 5));
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "17")
        {
            // the home island's fields as in the photo, small decorations instead of trees, icons, and the bee garden
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(40000);
            Debug.Log("[IconTest] icons empty at start=" + Icons.LooksBlank() + ", redrawn " + Game.iconRedraws + " times, graphics " + SystemInfo.graphicsDeviceType);
            // the second way of drawing (by difference, no alpha channel needed) must give the same pictures as the first
            string[] zKeys = { "coin", "gem", "piggy", "gift", "item0", "item9", "worker0", "chest2", "beetree", "wardrobe", "basket", "veh3" };
            var zFirst = new System.Collections.Generic.Dictionary<string, Color32[]>();
            foreach (string zk in zKeys) { zFirst[zk] = Icons.Get(zk).texture.GetPixels32(); File.WriteAllBytes(Path.Combine(dir, "way1_" + zk + ".png"), Icons.Get(zk).texture.EncodeToPNG()); }
            var zCoinTex = Icons.Get("coin").texture;
            zCoinTex.SetPixels32(new Color32[zFirst["coin"].Length]); zCoinTex.Apply();
            bool zBlank = Icons.LooksBlank();
            float zT0 = Time.realtimeSinceStartup; Icons.Redraw(true); float zMs = (Time.realtimeSinceStartup - zT0) * 1000f;
            string zCmp = "";
            foreach (string zk in zKeys)
            {
                var a1 = zFirst[zk]; var a2 = Icons.Get(zk).texture.GetPixels32();
                long cov1 = 0, cov2 = 0, dCol = 0, n = 0;
                for (int i = 0; i < a1.Length; i++) { cov1 += a1[i].a; cov2 += a2[i].a; if (a1[i].a > 200 && a2[i].a > 200) { dCol += Mathf.Abs(a1[i].r - a2[i].r) + Mathf.Abs(a1[i].g - a2[i].g) + Mathf.Abs(a1[i].b - a2[i].b); n += 3; } }
                zCmp += zk + " cover " + (cov1 * 100 / (255L * a1.Length)) + "%/" + (cov2 * 100 / (255L * a1.Length)) + "% colour off " + (n > 0 ? dCol / n : -1) + "; ";
                File.WriteAllBytes(Path.Combine(dir, "way2_" + zk + ".png"), Icons.Get(zk).texture.EncodeToPNG());
            }
            Debug.Log("[IconTest] after wiping the coin icon: empty=" + zBlank + "; drawn again the second way in " + zMs.ToString("0") + " ms: empty=" + Icons.LooksBlank() + " (same sprite still in use=" + (Icons.Get("coin").texture == zCoinTex) + ")");
            Debug.Log("[IconTest] first way / second way: " + zCmp);
            Icons.Redraw(false);
            g.world.Unlock("east", Vector3.zero); g.world.Unlock("east_f", Vector3.zero); g.world.Unlock("south", Vector3.zero); g.world.Unlock("south_f", Vector3.zero);
            yield return Wait(5f); g.hud.Close();
            string zFields = ""; foreach (var zF in g.world.fields) zFields += zF.crop + " at (" + zF.center.x.ToString("0.0") + ", " + zF.center.z.ToString("0.0") + ") " + zF.cells.Length + " cells, sells for " + g.PriceOf(zF.crop) + "; ";
            bool zFarPad = g.world.PadFor("far") != null || g.world.PadFor("far_f") != null;
            Debug.Log("[FieldLayout] " + zFields + "| removed field or its land still on offer=" + zFarPad + " | crop names: " + Loc.Crop(Item.Corn) + ", " + Loc.Crop(Item.Potato) + ", " + Loc.Crop(Item.Strawberry));
            var zPath = new System.Collections.Generic.List<Vector3>();
            Debug.Log("[FieldLayout] old field corner: stand=" + g.world.island.CanStand(11.5f, -3.5f, 0.3f) + ", walk from the path=" + g.world.island.FindPath(new Vector3(4.5f, 0, -0.6f), new Vector3(12.5f, 0, -4.5f), zPath));
            float[] zSpots = { 1.25f, 4.7f, 4.25f, 10.2f, 6.4f, 10.1f, 13.3f, 4.8f, 8.2f, -3.2f, -5.1f, 5.9f, -1.0f, 6.0f };
            int zBlocked = 0; for (int zQ = 0; zQ < zSpots.Length; zQ += 2) if (!g.world.island.CanStand(zSpots[zQ], zSpots[zQ + 1], 0.3f)) zBlocked++;
            int zDeco = 0, zTrees = 0;
            foreach (var zMf in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (zMf.sharedMesh == null) continue; string zMn = zMf.sharedMesh.name;
                if (zMn.StartsWith("tulips") || zMn.StartsWith("mushrooms") || zMn.StartsWith("pebbles") || zMn.StartsWith("flowers") || zMn.StartsWith("shells")) zDeco++;
                if (zMf.gameObject.name == "prop" && (zMn.StartsWith("tree") || zMn.StartsWith("palm") || zMn.StartsWith("maple") || zMn.StartsWith("cactus"))) zTrees++;
            }
            Debug.Log("[DecoTest] home island: old tree spots still blocked=" + zBlocked + " of " + zSpots.Length / 2 + ", decoration trees left=" + zTrees + ", small decorations placed=" + zDeco);
            Teleport(5.5f, 0.2f); yield return Wait(1.5f); yield return Shot("home_island");
            Teleport(4.5f, -3.0f); yield return Wait(1.2f); yield return Shot("home_south");
            var zV5 = new SaveData { version = 5, coins = 100 }; zV5.unlocked.Add("far"); zV5.unlocked.Add("far_f"); zV5.unlocked.Add("bee"); zV5.unlocked.Add("bee_t0"); zV5.unlocked.Add("bee_t1");
            bool zMig6; var zC6 = Save.Parse(JsonUtility.ToJson(zV5), out zMig6);
            Debug.Log("[SaveTest] v5 save with the removed land, its field and two hive trees: migrated=" + zMig6 + " coins 100 -> " + zC6.coins + " (refund 900), hives=" + zC6.beeHives + ", old ids left=" + (zC6.unlocked.Contains("far") || zC6.unlocked.Contains("far_f") || zC6.unlocked.Contains("bee_t0")) + ", bee garden kept=" + zC6.unlocked.Contains("bee"));
            Debug.Log("[GemTest] emeralds now: level-up " + Balance.LevelGems(4) + " (every fifth " + Balance.LevelGems(5) + "), quest " + Balance.QuestGems + " + bonus " + Balance.QuestBonusGems + ", achievement steps " + string.Join("/", System.Array.ConvertAll(Balance.AchievementGems, x => x.ToString()))
                + ", wheel slices " + string.Join("/", System.Array.ConvertAll(Balance.WheelSlices, x => x[0] + ":" + x[1])) + ", ad button " + Balance.MaxFreeGems + " x " + Balance.FreeGemAmount + " a day, tutorial " + Balance.TutorialGems
                + ", chests " + Chests.GemsMin(ChestKind.Wood) + "-" + Chests.GemsMax(ChestKind.Wood) + " / " + Chests.GemsMin(ChestKind.Silver) + "-" + Chests.GemsMax(ChestKind.Silver) + " / " + Chests.GemsMin(ChestKind.Gold) + "-" + Chests.GemsMax(ChestKind.Gold));

            // bee garden: the tree is upgraded, each upgrade is one more hive
            g.world.Unlock("bridge1", Vector3.zero); yield return Wait(4f); g.hud.Close();
            g.world.Unlock("lav", Vector3.zero); yield return Wait(4f); g.hud.Close();
            Pad zPad = g.world.PadFor("bee");
            g.world.Unlock("bee", Vector3.zero); yield return Wait(4.5f); g.hud.Close();
            BeeTree zTree = g.world.beeTree;
            var zBPath = new System.Collections.Generic.List<Vector3>();
            bool zBWalk = g.world.island.FindPath(new Vector3(-0.4f, 0, 20.2f), zTree.ringPos, zBPath);
            Debug.Log("[BeeTest] garden bought for " + (zPad != null ? zPad.cost : -1) + " (" + (zPad != null ? zPad.title : "?") + "): big tree stands=" + (zTree != null) + ", tree level " + (BeeTree.Hives + 1) + " with " + BeeTree.Hives + " hives, mesh " + zTree.GetComponent<MeshFilter>().sharedMesh.name
                + ", on foot from the lavender island to the ring=" + zBWalk + ", ring free to stand on=" + g.world.island.CanStand(zTree.ringPos.x, zTree.ringPos.z, 0.3f) + ", honeycomb can be ordered=" + Orders.Available().Contains(Item.Honeycomb));
            Teleport(zTree.ringPos.x + 0.4f, zTree.ringPos.z - 2.6f); yield return Wait(1.5f); yield return Shot("bee_garden_lvl0");
            Teleport(zTree.ringPos.x, zTree.ringPos.z); yield return Wait(1.2f);
            Debug.Log("[BeeTest] standing in the ring: panel open=" + g.hud.PopupOpen + ", upgrade costs " + BeeTree.HiveCost);
            yield return Shot("bee_panel");
            g.hud.Close(); Teleport(zTree.ringPos.x + 0.4f, zTree.ringPos.z - 2.6f); yield return Wait(0.5f);
            int zHc0 = Save.D.coins; string zLv = "";
            for (int zQ = 0; zQ < 4; zQ++)
            {
                if (BeeTree.Hives < BeeTree.MaxHives && g.Spend(Cur.Coin, BeeTree.HiveCost)) zTree.AddHive();
                zLv += BeeTree.Hives + " hives -> " + zTree.GetComponent<MeshFilter>().sharedMesh.name + "; ";
                if (zQ < 3) { yield return Wait(1.2f); yield return Shot("bee_garden_lvl" + (zQ + 1)); }
            }
            Debug.Log("[BeeTest] upgrading four times: " + zLv + "limit " + BeeTree.MaxHives + ", paid " + (zHc0 - Save.D.coins) + ", next costs " + BeeTree.HiveCost + ", honeycomb can be ordered=" + Orders.Available().Contains(Item.Honeycomb));
            Teleport(zTree.ringPos.x, zTree.ringPos.z); yield return Wait(1.0f); yield return Shot("bee_panel_full");
            g.hud.Close(); Teleport(zTree.ringPos.x + 0.4f, zTree.ringPos.z - 2.6f); yield return Wait(1.0f);
            Debug.Log("[BeeTest] new hives: combs " + BeeTree.Combs(0) + "/" + BeeTree.Combs(1) + "/" + BeeTree.Combs(2) + ", next in " + BeeTree.SecondsLeft(0) + "s (one every " + BeeTree.Interval + "s each)");
            int zProd0 = Stats.Get(Stat.Produced);
            Save.D.beeNext[0] = Offline.Now - 1; yield return Wait(1.2f);
            Debug.Log("[BeeTest] five minutes later for hive 1: combs " + BeeTree.Combs(0) + "/" + BeeTree.Combs(1) + "/" + BeeTree.Combs(2) + ", counted as produced +" + (Stats.Get(Stat.Produced) - zProd0) + ", in the collection=" + Collection.Seen(Item.Honeycomb));
            for (int zQ = 0; zQ < 3; zQ++) { Save.D.beeCombs[zQ] = 0; Save.D.beeNext[zQ] = Offline.Now - 7200; }
            zTree.CatchUp(true);
            Debug.Log("[BeeTest] after two hours away: combs " + BeeTree.Combs(0) + "/" + BeeTree.Combs(1) + "/" + BeeTree.Combs(2) + " (each hive keeps " + BeeTree.Cap + "), still building=" + (BeeTree.SecondsLeft(0) > 0));
            yield return Wait(1.2f); yield return Shot("bee_garden_full");
            int zBag0 = g.player.inv.CountOf(Item.Honeycomb);
            Teleport(zTree.rackPos.x, zTree.rackPos.z - 1.0f); yield return Wait(3f);
            Debug.Log("[BeeTest] standing at the rack: bag +" + (g.player.inv.CountOf(Item.Honeycomb) - zBag0) + " honeycomb, left " + BeeTree.TotalCombs + ", next in " + BeeTree.SecondsLeft(0) + "s, one sells for " + g.PriceOf(Item.Honeycomb));
            // the beekeeper: hired at the ring, he carries the combs from the rack to the barn
            Teleport(zTree.ringPos.x + 3f, zTree.ringPos.z - 2.6f); yield return Wait(0.5f);
            for (int zQ = 0; zQ < 3; zQ++) { Save.D.beeCombs[zQ] = 0; Save.D.beeNext[zQ] = Offline.Now - 7200; }
            zTree.CatchUp(true); yield return Wait(1.0f);
            int zBarn0 = Barn.Count, zCombs0 = BeeTree.TotalCombs;
            g.AddCoins(Balance.BeeWorkerCost); int zKc = Save.D.coins;
            Teleport(zTree.ringPos.x, zTree.ringPos.z); yield return Wait(1.0f); yield return Shot("bee_panel_keeper");
            var zHire = g.hud.transform.Find("safe/popups/popup_beetree/win");
            Transform zBtn = null; if (zHire != null) foreach (var zB in zHire.GetComponentsInChildren<UnityEngine.UI.Button>()) if (zB.transform.parent.name == "row") zBtn = zB.transform;
            if (zBtn != null) zBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(1.0f);
            Debug.Log("[BeeTest] beekeeper hired=" + BeeTree.KeeperHired + " for " + (zKc - Save.D.coins) + " coins (costs " + Balance.BeeWorkerCost + ")");
            yield return Shot("bee_panel_hired");
            g.hud.Close(); Teleport(zTree.ringPos.x + 0.4f, zTree.ringPos.z - 3.2f); yield return Wait(4f); yield return Shot("bee_keeper_at_rack");
            yield return Wait(26f);
            Debug.Log("[BeeTest] half a minute later: rack " + zCombs0 + " -> " + BeeTree.TotalCombs + " combs, barn " + zBarn0 + " -> " + Barn.Count);
            yield return Shot("bee_keeper_later");
            g.hud.OpenMap(); yield return Wait(0.6f); yield return Shot("bee_map");
            g.hud.Close();
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "16")
        {
            // release preparation: interstitials at natural breaks, the store and analytics behind their interfaces
            yield return Wait(3.2f); g.hud.Close(); Teleport(3.2f, 2.6f); yield return Wait(0.5f);
            Ads.Enabled = true; Ads.FirstAfter = 0; Save.D.noAds = false; Services.C.testMode = true;       // (the stand-in ads answer only in test mode)
            System.Func<string> adState = () => g.hud.AdShowing ? "AD" : "none";
            // 1. during the first lessons: nothing, however long it has been
            Save.D.tutStep = Tutorial.Upgrade; Ads.SinceAd = 999; g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.3f);
            string a1 = adState(); g.hud.FinishTestAd();
            // 2. tutorial lessons done, not enough play time since the last ad: nothing
            Save.D.tutStep = Tutorial.Steps; Ads.SinceAd = 20; g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.3f);
            string a2 = adState(); g.hud.FinishTestAd();
            // 3. enough play time: closing a full window shows one
            Ads.SinceAd = 999; g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.4f);
            string a3 = adState(); yield return Shot("break_ad"); g.hud.FinishTestAd(); float since = Ads.SinceAd;
            // 4. just walking around: the timed one comes when three minutes of play are up (a notice first), not before
            Ads.SinceAd = Balance.AdTimedFallback - 4f; yield return Wait(2f); string a4early = adState();
            yield return Wait(2.5f); string a4 = adState() + " (3 min, before that " + a4early + ")"; g.hud.FinishTestAd();
            // 5. right after buying something: nothing
            Ads.SinceAd = 999; g.AddCoins(500); Upgrades.Buy(Up.Bag); g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.3f);
            string a5 = adState(); g.hud.FinishTestAd();
            Debug.Log("[AdTest] window closed: in the early lessons=" + a1 + ", too soon after the last ad=" + a2 + ", when one is due=" + a3 + " (timer back to " + since.ToString("0.0") + "s), only walking=" + a4 + ", right after a purchase=" + a5);
            // 6. a sale that finishes is a break too
            yield return Wait(Balance.AdQuietAfterPurchase + 1f); g.hud.FinishTestAd();
            Ads.SinceAd = 999; for (int q = 0; q < 6; q++) g.player.inv.Add(Item.Carrot);
            Market am = g.world.NearestMarket(g.player.transform.position); Teleport(am.sellPos.x, am.sellPos.z); yield return Wait(2.5f);
            string a6 = adState(); g.hud.FinishTestAd();
            // 7. remove ads owned / no ad available from the network
            Save.D.noAds = true; Ads.SinceAd = 999; Teleport(3.2f, 2.6f); g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.3f);
            string a7 = adState(); g.hud.FinishTestAd(); Save.D.noAds = false;
            var realAds = Services.Ads; Services.Ads = new NoAds();
            Ads.SinceAd = 999; g.hud.OpenWheel(); yield return Wait(0.3f); g.hud.Close(); yield return Wait(0.3f);
            string a8 = adState(); bool rewarded = false; Ads.ShowRewarded("test", () => rewarded = true); yield return Wait(0.5f);
            Debug.Log("[AdTest] after selling everything=" + a6 + ", with remove-ads owned=" + a7 + ", when the network has no ad: interstitial=" + a8 + " rewarded given=" + rewarded + " (the player is told)");
            yield return Shot("ad_none"); Services.Ads = realAds; Ads.Enabled = false;
            // store
            var realStore = Services.Store; var fake = new FakeStore(); Services.Store = fake;
            Pack gp = Store.Packs[2], na = Store.Packs[1];
            int sg0 = Save.D.gems; bool r1 = false, r2 = false;
            fake.succeed = false; Store.Buy(gp, ok => r1 = ok); int sgFail = Save.D.gems - sg0;
            fake.succeed = true; Store.Buy(gp, ok => r2 = ok);
            Debug.Log("[StoreTest] through a store backend: failed purchase -> " + r1 + " emeralds +" + sgFail + "; confirmed purchase -> " + r2 + " emeralds +" + (Save.D.gems - sg0) + " (pack holds " + gp.gems + "); price shown \"" + Store.PriceText(gp) + "\" (from the store, placeholder is " + gp.price + ")");
            int restored = -9; Save.D.noAds = false; Save.D.packs.Clear(); int rg0 = Save.D.gems;
            Store.Restore(n => restored = n);
            Debug.Log("[StoreTest] restore: " + restored + " product came back, no-ads=" + Save.D.noAds + ", emeralds changed by " + (Save.D.gems - rg0) + " (used-up packs are not restored); again -> " + RestoreAgain());
            Services.Store = realStore; Save.D.noAds = false;
            bool tm = Services.C.testMode; Services.C.testMode = false; bool bought = true; Store.Buy(gp, ok => bought = ok);
            g.hud.OpenSettings(); yield return Wait(0.5f); yield return Shot("settings_store_build");
            Debug.Log("[StoreTest] with test mode off and no SDK: store connected=" + Store.Connected + ", purchase=" + bought + ", rewarded ad ready=" + Ads.RewardedReady("x") + ", test button in settings=" + Game.TestTools);
            Services.C.testMode = tm; g.hud.OpenSettings(); yield return Wait(0.5f); yield return Shot("settings_release");
            g.hud.Close();
            // analytics
            int an0 = DebugAnalytics.Count; DebugAnalytics.Names.Clear();
            GameEvents.Level(9); GameEvents.Unlock("grape_fac", false); GameEvents.Unlock("ice", true); Upgrades.Buy(Up.Bag); GameEvents.Purchase("hire", "x");
            GameEvents.Order(Item.Carrot, 5, 30); GameEvents.Goal("quest", "x"); GameEvents.AdWatched("wheel"); GameEvents.Ad("window"); GameEvents.Pack("gems1"); GameEvents.Tutorial(3); GameEvents.Tutorial(Tutorial.Steps);
            for (int q = 0; q < 50; q++) GameEvents.Harvested(Item.Carrot, 1, true);
            int perEvent = DebugAnalytics.Count - an0; Analytics.Tick(61f); Analytics.SessionEnd();
            Debug.Log("[AnalyticsTest] 12 things happened -> " + perEvent + " events sent; 50 harvests -> " + (DebugAnalytics.Count - an0 - perEvent - 1) + " summary event a minute; names: " + string.Join(", ", DebugAnalytics.Names.ToArray()));
            Debug.Log("[ConfigTest] services.json: testMode=" + Services.C.testMode + ", ad ids filled=" + (Services.RewardedId.Length > 0) + ", privacy link filled=" + (Services.C.privacyUrl.Length > 0) + " | ad timing from Balance: gap " + Balance.AdGap + "s, quiet after a purchase " + Balance.AdQuietAfterPurchase + "s, timed fallback " + (Balance.AdTimedFallback > 0 ? Balance.AdTimedFallback + "s" : "off"));
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "15")
        {
            // screen shapes: the HUD and the tallest windows at whatever size FARM_SIZE asks for
            yield return Wait(3.2f); g.hud.Close(); Teleport(3.2f, 2.6f); yield return Wait(6f);
            yield return Shot("shape_hud");
            g.hud.OpenGoals(3); yield return Wait(0.6f); yield return Shot("shape_collection");
            g.hud.OpenShop(); yield return Wait(0.6f); yield return Shot("shape_upgrades");
            g.hud.OpenMap(); yield return Wait(0.6f); yield return Shot("shape_map");
            Debug.Log("[ShapeTest] " + W + "x" + H + " (" + (W / (float)H).ToString("0.00") + "): HUD scale " + g.hud.GetComponent<UnityEngine.UI.CanvasScaler>().scaleFactor.ToString("0.000")
                + ", canvas " + Mathf.RoundToInt(W / g.hud.GetComponent<UnityEngine.UI.CanvasScaler>().scaleFactor) + " x " + Mathf.RoundToInt(H / g.hud.GetComponent<UnityEngine.UI.CanvasScaler>().scaleFactor) + " units (the tallest window is 1560)");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "14")
        {
            // performance probe: the whole farm running with every worker hired while the player sells non-stop
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(90000); g.world.UnlockAll(); yield return Wait(1f); g.hud.Close();
            for (int pw = 0; pw < Balance.Crops.Length; pw++) if (Balance.CropGrown(pw) && !Save.D.workers.Contains(pw)) { Save.D.workers.Add(pw); g.world.SpawnWorker(pw, false); }
            Save.D.milker = true; if (Save.D.machineLvl == 0) Save.D.machineLvl = 1; g.world.cowPen.Sync(false);
            g.world.bakery.Hire();
            foreach (var pen in g.world.pens) if (pen.kind == 0 || pen.sheep) pen.HireWorker();
            foreach (var farm in g.world.farms) farm.Hire();
            Save.D.storeLvl = 8; Save.D.capLvl = 8;
            Market pm = g.world.NearestMarket(g.player.transform.position);
            Teleport(pm.sellPos.x, pm.sellPos.z);
            yield return Wait(2f);
            Application.targetFrameRate = 1000;         // measure what a frame costs, not the 60 fps cap
            System.GC.Collect();
            int pf = 0, pgc0 = System.GC.CollectionCount(0); long palloc = 0, plast = System.GC.GetTotalMemory(false);
            float pt0 = Time.realtimeSinceStartup, pprev = pt0, pmax = 0, padd = 0; int psold0 = Save.D.sold;
            var pitems = new[] { Item.Carrot, Item.Strawberry, Item.Milk, Item.Egg, Item.Peach, Item.Bread, Item.Wool, Item.Grape };
            float pgame0 = Time.time;
            // what the renderer draws each frame (counted by Unity itself), averaged over the run
            string[] pstatN = { "Batches Count", "SetPass Calls Count", "Triangles Count", "Shadow Casters Count" };
            var pstat = new Unity.Profiling.ProfilerRecorder[pstatN.Length]; var pstatSum = new double[pstatN.Length];
            for (int q = 0; q < pstatN.Length; q++) pstat[q] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, pstatN[q]);
            while (Time.time - pgame0 < 30f)
            {
                for (int q = 0; q < pstatN.Length; q++) if (pstat[q].Valid) pstatSum[q] += pstat[q].LastValue;
                padd -= Time.deltaTime;
                if (padd <= 0) { padd = 0.4f; for (int q = 0; q < 8 && g.player.inv.HasSpace; q++) g.player.inv.Add(pitems[(pf + q) % pitems.Length]); }
                yield return null;
                pf++;
                float now = Time.realtimeSinceStartup; pmax = Mathf.Max(pmax, now - pprev); pprev = now;
                long mem = System.GC.GetTotalMemory(false); if (mem > plast) palloc += mem - plast; plast = mem;
            }
            float pdur = Time.realtimeSinceStartup - pt0;
            string pr = "";
            for (int q = 0; q < pstatN.Length; q++) { pr += pstatN[q] + " " + (pstat[q].Valid ? (pstatSum[q] / pf).ToString("0") : "n/a") + "; "; pstat[q].Dispose(); }
            Debug.Log("[PerfTest] render a frame: " + pr);
            Debug.Log("[PerfTest] " + pf + " frames, " + (pdur / pf * 1000f).ToString("0.00") + " ms a frame on average, worst " + (pmax * 1000f).ToString("0.0") + " ms; sold " + (Save.D.sold - psold0) + " items; managed memory allocated "
                + (palloc / 1024f / pf).ToString("0.00") + " KB a frame, garbage collections " + (System.GC.CollectionCount(0) - pgc0) + "; scene objects " + FindObjectsByType<Transform>(FindObjectsSortMode.None).Length + "; item models built new " + Pool.Created + ", reused from the pool " + Pool.Reused);
            for (int q = 0; q < 12 && g.player.inv.HasSpace; q++) g.player.inv.Add(Item.Carrot);
            yield return Wait(0.45f); yield return Shot("perf_scene");
            Application.targetFrameRate = 60;
            // settings: two sound switches, language, reset behind a confirmation
            Teleport(3.2f, 2.6f); yield return Wait(0.5f);
            g.hud.OpenSettings(); yield return Wait(0.6f); yield return Shot("settings");
            bool m0 = Save.D.music, s0 = Save.D.sound;
            Save.D.music = !Save.D.music; Sfx.SetMusic(Save.D.music); Save.D.sound = !Save.D.sound; Sfx.SetEnabled(Save.D.sound);
            Debug.Log("[SettingsTest] music " + m0 + " -> " + Sfx.MusicOn + ", effects " + s0 + " -> " + Sfx.Enabled + " (each switched on its own)");
            Save.D.music = true; Sfx.SetMusic(true); Save.D.sound = true; Sfx.SetEnabled(true);
            int unl0 = Save.D.unlocked.Count;
            g.hud.AskReset(); yield return Wait(0.6f); yield return Shot("settings_confirm");
            g.hud.OpenSettings(); yield return Wait(0.3f);
            Debug.Log("[SettingsTest] reset asked and cancelled: areas still owned " + Save.D.unlocked.Count + " of " + unl0 + ", back in settings=" + g.hud.PopupOpen);
            g.hud.Close();
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "13")
        {
            // boosts, chests, collection and the new login calendar
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(60000); g.world.UnlockAll(); yield return Wait(1.5f); g.hud.Close();
            Save.D.workers.Add(0); g.world.SpawnWorker(0, false);
            // boosts
            int bp0 = g.PriceOf(Item.Carrot); float bs0 = Barn.WorkerSpeed(0), bh0 = 0; float bn0 = 0; foreach (var pn in g.world.pens) { if (pn.kind == 0) bn0 = pn.nest.interval; if (pn.sheep) bh0 = pn.nest.interval; }
            Debug.Log("[BoostTest] using a boost that is not owned=" + Boosts.Use(Boost.Coins));
            Boosts.Give(Boost.Coins, 2); Boosts.Give(Boost.Production, 1); Boosts.Give(Boost.Workers, 1);
            g.hud.OpenBoost(); yield return Wait(0.6f); yield return Shot("boosts_owned");
            bool bu0 = Boosts.Use(Boost.Coins), bu1 = Boosts.Use(Boost.Production), bu2 = Boosts.Use(Boost.Workers); yield return Wait(0.3f);
            float bn1 = 0, bh1 = 0; foreach (var pn in g.world.pens) { if (pn.kind == 0) bn1 = pn.nest.interval; if (pn.sheep) bh1 = pn.nest.interval; }
            Debug.Log("[BoostTest] used " + bu0 + "/" + bu1 + "/" + bu2 + ": carrot price " + bp0 + " -> " + g.PriceOf(Item.Carrot) + ", worker speed " + bs0.ToString("0.00") + " -> " + Barn.WorkerSpeed(0).ToString("0.00")
                + ", wool " + bh0.ToString("0.0") + "s -> " + bh1.ToString("0.0") + "s, hen nest " + bn0.ToString("0.0") + "s -> " + bn1.ToString("0.0") + "s, left " + Boosts.Left(Boost.Coins) + "/" + Boosts.Left(Boost.Production) + "/" + Boosts.Left(Boost.Workers) + "s, coins boosts still owned " + Boosts.Owned(Boost.Coins));
            float off0 = Offline.RatePerMinute();
            g.hud.OpenBoost(); yield return Wait(0.6f); yield return Shot("boosts_active");
            Boosts.Use(Boost.Coins); Debug.Log("[BoostTest] a second coin boost adds time: " + Boosts.Left(Boost.Coins).ToString("0") + "s");
            Save.D.boostLeft[0] = 0.5f; Save.D.boostLeft[1] = 0.5f; Save.D.boostLeft[2] = 0.5f; g.hud.Close(); yield return Wait(1.5f);
            float bn2 = 0; foreach (var pn in g.world.pens) if (pn.kind == 0) bn2 = pn.nest.interval;
            Debug.Log("[BoostTest] after they ran out: carrot price " + g.PriceOf(Item.Carrot) + ", worker speed " + Barn.WorkerSpeed(0).ToString("0.00") + ", hen nest " + bn2.ToString("0.0") + "s | offline estimate with boosts on " + off0.ToString("0") + " and off " + Offline.RatePerMinute().ToString("0") + " (must match)");
            // chests
            Debug.Log("[ChestTest] opening with none owned=" + (Chests.Open(ChestKind.Gold) == null) + " | free chest ready=" + Chests.FreeReady);
            Chests.ClaimFree(); Debug.Log("[ChestTest] free chest claimed: wood owned " + Chests.Owned(ChestKind.Wood) + ", ready again=" + Chests.FreeReady + ", next in " + (Chests.SecondsToFree / 3600f).ToString("0.0") + " h");
            Chests.Give(ChestKind.Silver, 1); Chests.Give(ChestKind.Gold, 1);
            g.hud.OpenChests(); yield return Wait(0.6f); yield return Shot("chests");
            g.hud.OpenChest(ChestKind.Gold); yield return Wait(4.0f); yield return Shot("chest_open");
            g.hud.Close();
            for (int ck = 0; ck < 3; ck++)
            {
                ChestKind kind = (ChestKind)ck; Chests.Give(kind, 200);
                int cMin = int.MaxValue, cMax = 0, gMin = int.MaxValue, gMax = 0, bTot = 0, bMaxOne = 0, cSum = 0;
                for (int q = 0; q < 200; q++) { var lt = Chests.Open(kind); cMin = Mathf.Min(cMin, lt.coins); cMax = Mathf.Max(cMax, lt.coins); gMin = Mathf.Min(gMin, lt.gems); gMax = Mathf.Max(gMax, lt.gems); bTot += lt.boosts.Count; bMaxOne = Mathf.Max(bMaxOne, lt.boosts.Count); cSum += lt.coins; }
                Debug.Log("[ChestTest] 200 x " + kind + ": coins " + cMin + ".." + cMax + " (shown " + Chests.CoinsMin(kind) + ".." + Chests.CoinsMax(kind) + ", average " + cSum / 200 + "), emeralds " + gMin + ".." + gMax + " (shown " + Chests.GemsMin(kind) + ".." + Chests.GemsMax(kind) + "), boosts in total " + bTot + ", most in one " + bMaxOne + " (shown at most " + Chests.BoostMax(kind) + ")");
            }
            // collection
            Debug.Log("[CollectTest] at this point: " + Collection.ItemsSeen + "/" + Collection.ItemsTotal + " items, " + Collection.StaffSeen + "/" + Collection.StaffTotal + " staff, " + Collection.VehiclesSeen + "/" + Collection.VehiclesTotal + " vehicles, " + Collection.CostumesSeen + "/" + Collection.CostumesTotal + " costumes = %" + Collection.Percent);
            int cs0 = Collection.ItemsSeen; GameEvents.Fished(Item.GoldFish); GameEvents.Fished(Item.GoldFish); GameEvents.Produced(Item.Cheese);
            Debug.Log("[CollectTest] a gold fish (twice) and a cheese: items " + cs0 + " -> " + Collection.ItemsSeen);
            g.hud.Close(); yield return Wait(2f); g.hud.OpenGoals(3); yield return Wait(0.6f); yield return Shot("collection");
            // login calendar: seven days, then a missed week
            string cal = "";
            for (int day = 0; day < 7; day++)
            {
                Save.D.dailyDay = Daily.Today - 1;
                int dc = Save.D.coins, dg = Save.D.gems, db = Boosts.Owned(Boost.Coins) + Boosts.Owned(Boost.Production) + Boosts.Owned(Boost.Workers), dch = Chests.Total;
                if (day == 3) { g.hud.OpenDaily(); yield return Wait(0.6f); yield return Shot("calendar"); }
                g.hud.ClaimDaily(1);
                cal += "day " + (day + 1) + ": coins +" + (Save.D.coins - dc) + " emeralds +" + (Save.D.gems - dg) + " boosts +" + (Boosts.Owned(Boost.Coins) + Boosts.Owned(Boost.Production) + Boosts.Owned(Boost.Workers) - db) + " chests +" + (Chests.Total - dch) + "; ";
            }
            Debug.Log("[CalendarTest] " + cal);
            Debug.Log("[CalendarTest] claimed twice the same day=" + Daily.Available + " (false = refused)");
            Save.D.dailyStreak = 3; Save.D.dailyDay = Daily.Today - 9;
            Debug.Log("[CalendarTest] after missing 8 days the next reward is day " + (Daily.Index + 1) + " (not back to day 1)");
            g.hud.Close(); yield return Wait(0.5f); yield return Shot("hud_phase5");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "12")
        {
            // world map and the six-lesson tutorial
            yield return Wait(3.2f); g.hud.Close(); yield return Wait(0.5f);
            Debug.Log("[TutTest] after the first harvest and sale: lesson " + (Tutorial.Step + 1) + "/6 (" + Tutorial.Text(Tutorial.Step) + ") harvested=" + Stats.Get(Stat.Harvested) + " sold=" + Stats.Get(Stat.Sold));
            yield return Shot("tutorial_chip");
            int mA = 0, mB = 0, mC = 0; MapArea mLocked = null, mAvail = null;
            foreach (var ma in g.world.MapAreas()) { if (ma.state == AreaState.Owned) mA++; else if (ma.state == AreaState.Available) { mB++; if (mAvail == null || ma.cost < mAvail.cost) mAvail = ma; } else { mC++; if (mLocked == null && ma.land) mLocked = ma; } }
            Debug.Log("[MapTest] areas: open " + mA + ", on offer " + mB + ", locked " + mC + " | next goal: " + mAvail.title + " for " + mAvail.cost + " | a locked one: " + mLocked.title + " needs " + mLocked.requiresTitle);
            g.hud.OpenMap(); yield return Wait(0.7f); yield return Shot("map_start");
            g.hud.MapSelect(mLocked.id); yield return Wait(0.5f); yield return Shot("map_locked");
            g.hud.Close(); Teleport(3.2f, 2.6f); g.world.guide.LeadTo(mAvail.id); yield return Wait(1.0f);
            Debug.Log("[MapTest] 'Go' on " + mAvail.title + ": the arrow says \"" + g.world.guide.hint + "\"");
            yield return Shot("map_go");
            // lesson 3: an upgrade
            g.world.guide.LeadTo("none"); g.AddCoins(200); yield return Wait(1.0f);
            Debug.Log("[TutTest] upgrade lesson, can afford one: the arrow says \"" + g.world.guide.hint + "\"");
            int tBefore = Tutorial.Step; Upgrades.Buy(Up.Bag); yield return Wait(0.3f);
            Debug.Log("[TutTest] bought an upgrade: lesson " + (tBefore + 1) + " -> " + (Tutorial.Step + 1) + " (" + Tutorial.Text(Tutorial.Step) + ")");
            // lesson 4: a worker
            g.AddCoins(3000); g.world.Unlock("bridge1", Vector3.zero); yield return Wait(4.5f); g.hud.Close(); yield return Wait(1.0f);
            Debug.Log("[TutTest] worker lesson with the barn open: the arrow says \"" + g.world.guide.hint + "\"");
            yield return Shot("tutorial_worker");
            tBefore = Tutorial.Step; Save.D.workers.Add(0); g.world.SpawnWorker(0, false); GameEvents.Purchase("hire", "test"); yield return Wait(0.3f);
            Debug.Log("[TutTest] hired a worker: lesson " + (tBefore + 1) + " -> " + (Tutorial.Step + 1) + " (" + Tutorial.Text(Tutorial.Step) + ")");
            // lesson 5: a factory, lesson 6: one more area
            int tg0 = Save.D.gems;
            g.world.UnlockAll(); int allCount = Save.D.unlocked.Count; Save.D.unlocked.Remove("chili_fac"); Save.D.unlocked.Remove("chili_f");
            GameEvents.Unlock("grape_fac", false); yield return Wait(0.3f);
            Debug.Log("[TutTest] a factory is open: lesson " + (Tutorial.Step + 1) + "/6 (" + (Tutorial.Done ? "done" : Tutorial.Text(Tutorial.Step)) + ") base=" + Save.D.tutBase + " owned=" + Save.D.unlocked.Count);
            Save.D.unlocked.Add("chili_f"); GameEvents.Unlock("chili_f", false); yield return Wait(0.5f);
            Debug.Log("[TutTest] one more area: tutorial done=" + Tutorial.Done + " emeralds +" + (Save.D.gems - tg0));
            yield return Wait(0.6f); yield return Shot("tutorial_done");
            yield return Wait(4f); g.hud.OpenMap(); yield return Wait(0.7f); yield return Shot("map_late");
            g.hud.Close(); yield return Wait(0.4f); yield return Shot("hud_after_tutorial");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "11")
        {
            // production chains (chMill, bakery, chDairy) and worker talents
            yield return Wait(3.2f); g.hud.Close();
            g.AddCoins(90000); g.world.UnlockAll(); yield return Wait(1.5f); g.hud.Close();
            Factory chMill = null, chDairy = null;
            foreach (var chFc in g.world.factories) { if (chFc.index == Balance.Mill) chMill = chFc; if (chFc.index == Balance.Dairy) chDairy = chFc; }
            Debug.Log("[ChainTest] chMill built=" + (chMill != null) + " chDairy built=" + (chDairy != null) + " bakery built=" + (g.world.bakery != null) + " factories=" + g.world.factories.Count);
            // both workshops stand on new land: it has to be reachable on foot from the island it was bought on
            var chPath = new System.Collections.Generic.List<Vector3>();
            bool chWalkMill = g.world.island.FindPath(new Vector3(26f, 0, 25.6f), chMill.ringPos, chPath); int chStepsMill = chPath.Count;
            bool chWalkDairy = g.world.island.FindPath(new Vector3(21.5f, 0, -1.2f), chDairy.ringPos, chPath);
            bool chWalkBakery = g.world.island.FindPath(chMill.ringPos, g.world.bakery.ringPos, chPath);
            Debug.Log("[ChainTest] on foot: silo -> mill ring=" + chWalkMill + " (" + chStepsMill + " steps) cow pen -> dairy ring=" + chWalkDairy + " mill -> bakery=" + chWalkBakery
                + " | rings free to stand on: mill " + g.world.island.CanStand(chMill.ringPos.x, chMill.ringPos.z, 0.3f) + " dairy " + g.world.island.CanStand(chDairy.ringPos.x, chDairy.ringPos.z, 0.3f));
            while (g.player.inv.Count > 0) g.player.inv.Pop();
            // wheat -> flour
            for (int chQ = 0; chQ < 9; chQ++) g.player.inv.Add(Item.Wheat);
            Teleport(chMill.ringPos.x, chMill.ringPos.z); yield return Wait(1.2f); yield return Shot("mill_panel");
            Debug.Log("[ChainTest] chMill took wheat: bag " + g.player.inv.CountOf(Item.Wheat) + " stock " + chMill.Stock + " needs " + chMill.Need + " per flour, one takes " + chMill.MakeTime.ToString("0.0") + "s");
            g.hud.Close(); Teleport(chMill.ringPos.x + 3.4f, chMill.ringPos.z - 0.4f); yield return Wait(chMill.MakeTime * 3f + 1.5f);
            Debug.Log("[ChainTest] chMill made flour: on shelf " + chMill.shelf.Count + " (" + chMill.shelf.item + ") stock left " + chMill.Stock);
            yield return Shot("mill");
            // flour -> dough -> bread
            var chBakery = g.world.bakery;
            Save.D.bakeryLvl = 0; Save.D.bakeryFlour = Save.D.bakeryDough = 0;
            for (int chQ = 0; chQ < 3; chQ++) g.player.inv.Add(Item.Flour);
            for (int chQ = 0; chQ < 2; chQ++) g.player.inv.Add(Item.Egg);
            int chShelf0 = chBakery.shelf.Count;
            Teleport(chBakery.ringPos.x, chBakery.ringPos.z); yield return Wait(0.6f);
            Debug.Log("[ChainTest] bakery took flour: bag flour " + g.player.inv.CountOf(Item.Flour) + " bakery flour+dough " + (Save.D.bakeryFlour + Save.D.bakeryDough) + " eggs kept in bag before oven lv2: " + g.player.inv.CountOf(Item.Egg));
            yield return Wait(0.8f); yield return Shot("bakery_panel");
            g.hud.Close(); Teleport(chBakery.ringPos.x + 2.4f, chBakery.ringPos.z - 0.2f);
            yield return Wait(Balance.KneadTime * 3f + Bakery.BakeTime * 3f + 2f);
            Debug.Log("[ChainTest] bakery baked: bread on shelf +" + (chBakery.shelf.Count - chShelf0) + " and picked up " + g.player.inv.CountOf(Item.Bread) + ", flour left " + Save.D.bakeryFlour + " dough left " + Save.D.bakeryDough);
            // the oven bakes bread only, whatever else is carried
            Save.D.bakeryLvl = 1;
            for (int chQ = 0; chQ < 2; chQ++) g.player.inv.Add(Item.Flour);
            for (int chQ = 0; chQ < 2; chQ++) g.player.inv.Add(Item.Egg);
            g.player.inv.Add(Item.Milk);
            Teleport(chBakery.ringPos.x, chBakery.ringPos.z); yield return Wait(1.0f); yield return Shot("bakery_panel_lvl2");
            Debug.Log("[ChainTest] oven lv2 took the flour (flour+dough " + (Save.D.bakeryFlour + Save.D.bakeryDough) + ") and left the eggs " + g.player.inv.CountOf(Item.Egg) + " and the milk " + g.player.inv.CountOf(Item.Milk) + " in the bag");
            g.hud.Close(); Teleport(chBakery.ringPos.x + 2.4f, chBakery.ringPos.z - 0.2f);
            int chCakes0 = Stats.Get(Stat.Produced);
            yield return Wait(Balance.KneadTime * 2f + Bakery.BakeTime * 2f + 2f);
            int chCakeN = 0; { Item chTi; Vector3 chTf; while (chBakery.shelf.Take(out chTi, out chTf)) if (chTi != Item.Bread) chCakeN++; }
            Debug.Log("[ChainTest] oven lv2 baked " + (Stats.Get(Stat.Produced) - chCakes0) + " things, anything but bread among them: " + (chCakeN + g.player.inv.CountOf(Item.Cake)) + "; customers can ask for cake=" + Orders.Available().Contains(Item.Cake));
            yield return Shot("bakery");
            // milk -> cheese
            while (g.player.inv.Count > 0) g.player.inv.Pop();
            for (int chQ = 0; chQ < 4; chQ++) g.player.inv.Add(Item.Milk);
            Teleport(chDairy.ringPos.x, chDairy.ringPos.z); yield return Wait(1.2f); yield return Shot("dairy_panel");
            g.hud.Close(); Teleport(chDairy.ringPos.x + 3.4f, chDairy.ringPos.z - 0.4f); yield return Wait(chDairy.MakeTime * 2f + 1.5f);
            Debug.Log("[ChainTest] chDairy: cheese on shelf " + chDairy.shelf.Count + " (" + chDairy.shelf.item + ") stock left " + chDairy.Stock + " | prices: flour " + g.PriceOf(Item.Flour) + " bread " + g.PriceOf(Item.Bread) + " cake " + g.PriceOf(Item.Cake) + " milk " + g.PriceOf(Item.Milk) + " cheese " + g.PriceOf(Item.Cheese));
            yield return Shot("dairy");
            // talents
            string chTraits = "";
            for (int chW = 0; chW < Balance.Crops.Length; chW++)
                chTraits += Balance.Crops[chW] + "=" + Barn.TraitName(chW) + " (" + Barn.TraitText(chW) + ") speed " + Barn.WorkerSpeed(chW).ToString("0.00") + " act " + Barn.WorkerActTime(chW).ToString("0.000") + " cap " + Barn.WorkerCap(chW) + "; ";
            Debug.Log("[TraitTest] " + chTraits);
            Factory chGrape = g.world.FactoryFor(Item.Grape); int chGrapeCi = chGrape.CropIndex;
            Save.D.workers.Remove(chGrapeCi); float chMt0 = chGrape.MakeTime; Save.D.workers.Add(chGrapeCi); float chMt1 = chGrape.MakeTime;
            Debug.Log("[TraitTest] grape factory make time without its worker " + chMt0.ToString("0.00") + "s, with the Machinist " + chMt1.ToString("0.00") + "s");
            Save.D.workers.Clear(); Save.D.workers.Add(0); float chR0 = Offline.RatePerMinute(); Save.D.workers.Clear(); Save.D.workers.Add(3); float chR3 = Offline.RatePerMinute();
            Debug.Log("[TraitTest] offline rate: carrot worker alone " + chR0.ToString("0") + ", lavender worker (Night Owl) alone " + chR3.ToString("0"));
            Vector3 chHire = g.world.barn.hirePos; Teleport(chHire.x, chHire.z); yield return Wait(1.0f); yield return Shot("barn_traits");
            g.hud.Close(); Teleport(chGrape.ringPos.x, chGrape.ringPos.z); yield return Wait(1.0f); yield return Shot("factory_trait");
            g.hud.Close(); Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "10")
        {
            // customer orders, daily quests, achievements
            yield return Wait(3.2f); g.hud.Close();
            Orders.Tick(); Quests.Refresh();
            string ordS = ""; foreach (var o in Orders.List) ordS += (Item)o.item + " x" + o.count + " for " + o.coins + (o.gems > 0 ? "+" + o.gems + "g" : "") + " (kind " + o.kind + ", market value " + Mathf.RoundToInt(o.count * Game.BasePrice((Item)o.item)) + ")  ";
            string ordAvail = ""; foreach (var it in Orders.Available()) ordAvail += it + " ";
            Debug.Log("[OrderTest] farm makes: " + ordAvail + "| orders: " + ordS);
            g.hud.OpenGoals(0); yield return Wait(0.6f); yield return Shot("orders");
            var ord0 = Orders.List[0]; Item ordItem = (Item)ord0.item;
            Debug.Log("[OrderTest] before: have " + Orders.Have(ordItem) + "/" + ord0.count + " can deliver=" + Orders.CanDeliver(0) + " deliver=" + Orders.Deliver(0));
            // half from the backpack, the rest from the barn storage
            int ordInBag = Mathf.Min(ord0.count / 2, g.player.inv.Free), ordNeed = ord0.count, ordWant = ord0.coins;
            for (int q = 0; q < ordInBag; q++) g.player.inv.Add(ordItem);
            for (int q = 0; q < ordNeed - ordInBag + 3; q++) Save.D.store.Add((int)ordItem);
            int ordC0 = Save.D.coins, ordBag0 = g.player.inv.CountOf(ordItem), ordSt0 = Save.D.store.Count;
            g.hud.OpenGoals(0); yield return Wait(0.5f); yield return Shot("orders_ready");
            bool ordOk = Orders.Deliver(0);
            Debug.Log("[OrderTest] delivered=" + ordOk + " coins +" + (Save.D.coins - ordC0) + " (order said " + ordWant + ") bag " + ordBag0 + " -> " + g.player.inv.CountOf(ordItem) + " storage " + ordSt0 + " -> " + Save.D.store.Count + " (3 spare kept) slot empty=" + Orders.Empty(Orders.List[0]) + " wait=" + Orders.SecondsLeft(0) + "s");
            g.hud.OpenGoals(0); yield return Wait(0.8f); yield return Shot("orders_wait");
            Debug.Log("[OrderTest] deliver an empty slot=" + Orders.Deliver(0) + " refill before the wait is over=" + Orders.Tick());
            Orders.RefillNow(0); Debug.Log("[OrderTest] refilled now (ad): empty=" + Orders.Empty(Orders.List[0]) + " new order " + (Item)Orders.List[0].item + " x" + Orders.List[0].count);
            Orders.Discard(1); Debug.Log("[OrderTest] turned down: empty=" + Orders.Empty(Orders.List[1]) + " wait=" + Orders.SecondsLeft(1) + "s");
            // quests
            string qStr = ""; foreach (var q in Quests.List) qStr += Quests.Text(q) + " [" + Quests.Progress(q) + "/" + q.target + "]  ";
            Debug.Log("[QuestTest] today: " + qStr + "| reward " + Quests.RewardCoins + " coins + " + Balance.QuestGems + " emeralds");
            g.hud.OpenGoals(1); yield return Wait(0.5f); yield return Shot("quests");
            Debug.Log("[QuestTest] claim before it is done=" + Quests.Claim(0) + " bonus before all are done=" + Quests.ClaimBonus());
            int qCoins0 = Save.D.coins, qGems0 = Save.D.gems;
            foreach (var q in Quests.List) { Save.D.stats[q.stat] += q.target; if ((Stat)q.stat == Stat.Sold) Save.D.sold += q.target; GameEvents.StatUp((Stat)q.stat); }
            yield return Wait(0.6f); g.hud.OpenGoals(1); yield return Wait(0.5f); yield return Shot("quests_done");
            bool qA = Quests.Claim(0), qA2 = Quests.Claim(0), qB = Quests.Claim(1), qC = Quests.Claim(2), qBon = Quests.ClaimBonus(), qBon2 = Quests.ClaimBonus();
            Debug.Log("[QuestTest] claimed " + qA + "/" + qB + "/" + qC + " twice=" + qA2 + " bonus=" + qBon + " bonus twice=" + qBon2 + " coins +" + (Save.D.coins - qCoins0) + " gems +" + (Save.D.gems - qGems0));
            g.hud.OpenGoals(1); yield return Wait(0.5f); yield return Shot("quests_claimed");
            Save.D.questDay = Daily.Today - 1; Quests.Refresh();
            qStr = ""; foreach (var q in Quests.List) qStr += Quests.Text(q) + " [" + Quests.Progress(q) + "/" + q.target + " claimed=" + q.claimed + "]  ";
            Debug.Log("[QuestTest] next day: " + qStr + " bonus taken=" + Save.D.questBonus);
            // achievements
            g.hud.OpenGoals(2); yield return Wait(0.5f); yield return Shot("achievements");
            int achG0 = Save.D.gems;
            Debug.Log("[AchTest] harvester: value " + Achievements.Value(0) + " target " + Achievements.Target(0) + " can claim=" + Achievements.CanClaim(0) + " claim=" + Achievements.Claim(0));
            Save.D.stats[(int)Stat.Harvested] = 12000; GameEvents.StatUp(Stat.Harvested);
            bool achA = Achievements.Claim(0), achB = Achievements.Claim(0), achC = Achievements.Claim(0), achD = Achievements.Claim(0);
            Debug.Log("[AchTest] with 12,000 harvested: claims " + achA + "/" + achB + "/" + achC + "/" + achD + " tier=" + Achievements.Tier(0) + " next target " + Achievements.Target(0) + " gems +" + (Save.D.gems - achG0));
            Save.D.stats[(int)Stat.Harvested] = 60000; GameEvents.StatUp(Stat.Harvested);
            Debug.Log("[AchTest] with 60,000: claim " + Achievements.Claim(0) + " finished=" + Achievements.Finished(0) + " again=" + Achievements.Claim(0));
            yield return Wait(1.5f); g.hud.OpenGoals(2); yield return Wait(0.5f); yield return Shot("achievements_claimed");
            g.hud.Close(); yield return Wait(0.6f); yield return Shot("hud_goals");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "9")
        {
            // player level, upgrade tree and the feedback banners
            Debug.Log("[LevelTest] after the first field, sale and purchases: level=" + Progress.Level + " xp=" + Progress.Xp + "/" + Progress.Need);
            yield return Wait(3.2f); g.hud.Close();
            g.hud.OpenShop(); yield return Wait(0.6f); yield return Shot("tree_start");
            int lg0 = Save.D.gems, lc0 = Save.D.coins, ll0 = Progress.Level;
            Progress.Add(Progress.Need - Progress.Xp);
            Debug.Log("[LevelTest] one level: " + ll0 + " -> " + Progress.Level + " gems +" + (Save.D.gems - lg0) + " coins +" + (Save.D.coins - lc0) + " xp left=" + Progress.Xp);
            yield return Wait(0.7f); yield return Shot("level_up");
            yield return Wait(3.2f);
            // enough XP for several levels at once, then everything is affordable
            int big = 0; for (int l = Progress.Level; l < 8; l++) big += Balance.XpForLevel(l);
            Progress.Add(big - Progress.Xp);
            Debug.Log("[LevelTest] jumped to level " + Progress.Level + " xp=" + Progress.Xp + "/" + Progress.Need);
            g.hud.Close(); yield return Wait(8f);
            Save.D.unlocked.Add("bridge1"); g.world.Unlock("lav", Vector3.zero); g.world.UnlockAll(); yield return Wait(4f); g.hud.Close();
            g.AddCoins(400000);
            g.hud.OpenShop(); yield return Wait(0.6f); yield return Shot("tree_open");
            foreach (Up u in Enum.GetValues(typeof(Up)))
            {
                string was = Upgrades.Effect(u, Upgrades.Level(u)); int cost = Upgrades.Cost(u), had = Save.D.coins;
                bool ok = Upgrades.Buy(u);
                Debug.Log("[UpgradeTest] " + u + ": bought=" + ok + " cost " + cost + " paid " + (had - Save.D.coins) + "  " + was + " -> " + Upgrades.Effect(u, Upgrades.Level(u)) + (Upgrades.Locked(u) != null ? "  LOCKED: " + Upgrades.Locked(u) : ""));
            }
            yield return Wait(0.8f); yield return Shot("upgraded_banner");
            Debug.Log("[UpgradeTest] effects in the game: bag=" + g.player.inv.Cap + " worker speed=" + Barn.WorkerSpeed(0).ToString("0.00") + " act=" + Barn.WorkerActTime(0).ToString("0.000") + " worker cap=" + Barn.WorkerCap(0)
                + " offline hours=" + (Offline.MaxSeconds / 3600f) + " storage cap=" + Barn.Cap + " walk=" + g.MoveSpeed.ToString("0.00"));
            // to the top of every node
            foreach (Up u in Enum.GetValues(typeof(Up))) { int guard = 0; while (Upgrades.Buy(u) && guard++ < 20) { } }
            string lv = ""; foreach (Up u in Enum.GetValues(typeof(Up))) lv += u + "=" + Upgrades.Level(u) + "/" + Upgrades.Max(u) + " ";
            Debug.Log("[UpgradeTest] maxed: " + lv + " buying a maxed node again=" + Upgrades.Buy(Up.Bag));
            Debug.Log("[UpgradeTest] effects when maxed: bag=" + g.player.inv.Cap + " worker speed=" + Barn.WorkerSpeed(0).ToString("0.00") + " worker cap=" + Barn.WorkerCap(0)
                + " offline hours=" + (Offline.MaxSeconds / 3600f) + " storage cap=" + Barn.Cap);
            yield return Wait(14f); g.hud.OpenShop(); yield return Wait(0.6f); yield return Shot("tree_maxed");
            int poor = Save.D.coins; g.Spend(Cur.Coin, poor);
            Save.D.capLvl = 0; Debug.Log("[UpgradeTest] with 0 coins: bought=" + Upgrades.Buy(Up.Bag) + " level stays " + Upgrades.Level(Up.Bag));
            Save.D.level = Balance.MaxPlayerLevel - 1; Save.D.xp = 0; Progress.Add(100000000);
            Debug.Log("[LevelTest] at the top: level=" + Progress.Level + " maxed=" + Progress.Maxed + " xp=" + Progress.Xp + " fraction=" + Progress.Fraction);
            Progress.Add(500); Debug.Log("[LevelTest] more XP at max level: level=" + Progress.Level + " xp=" + Progress.Xp);
            g.hud.Close(); yield return Wait(4f); yield return Shot("hud_level");
            Quit(); yield break;
        }
        if (Environment.GetEnvironmentVariable("FARM_QUICK") == "8")
        {
            // wheel, daily reward, packs, piggy, 2x income and the test ad
            Save.D.unlocked.Add("market"); Save.D.piggy = 320;
            yield return Wait(0.4f); yield return Shot("hud_buttons");
            g.hud.OpenWheel(); yield return Wait(0.6f); yield return Shot("wheel");
            int mc0 = Save.D.coins, mg0 = Save.D.gems;
            g.hud.SpinWheel(false); yield return Wait(1.6f); yield return Shot("wheel_spinning");
            yield return Wait(3.4f); yield return Shot("wheel_prize");
            Debug.Log("[MonetTest] free spin: coins +" + (Save.D.coins - mc0) + " gems +" + (Save.D.gems - mg0) + " free left=" + Daily.FreeSpin);
            g.hud.SpinWheel(true); yield return Wait(1.0f); yield return Shot("test_ad");
            yield return Wait(2.6f); yield return Shot("test_ad_done");
            g.hud.FinishTestAd(); yield return Wait(5.4f);
            Debug.Log("[MonetTest] ad spin: coins +" + (Save.D.coins - mc0) + " gems +" + (Save.D.gems - mg0) + " ad spins left=" + Daily.AdSpinsLeft);
            g.hud.OpenDaily(); yield return Wait(0.8f); yield return Shot("daily");
            mc0 = Save.D.coins;
            g.hud.ClaimDaily(1); yield return Wait(0.8f); yield return Shot("daily_claimed");
            Debug.Log("[MonetTest] daily: coins +" + (Save.D.coins - mc0) + " available=" + Daily.Available + " next day=" + (Daily.Index + 1));
            g.hud.OpenPacks(); yield return Wait(0.6f); yield return Shot("packs");
            mg0 = Save.D.gems;
            Store.Buy(Store.Packs[0], ok => Debug.Log("[MonetTest] starter bought=" + ok + " gems +" + (Save.D.gems - mg0) + " king costume=" + Save.D.costumes.Contains(5)));
            g.hud.OpenPacks(); yield return Wait(0.6f); yield return Shot("packs_owned");
            g.hud.OpenPiggy(); yield return Wait(0.6f); yield return Shot("piggy");
            mc0 = Save.D.coins; mg0 = Save.D.gems; int pig0 = Save.D.piggy; bool pigOk = false;
            Store.Buy(Store.Find("piggy"), ok => pigOk = ok);
            Debug.Log("[MonetTest] piggy holding " + pig0 + " emeralds opened with the paid pack=" + pigOk + ": emeralds +" + (Save.D.gems - mg0) + ", coins +" + (Save.D.coins - mc0) + ", left in piggy=" + Save.D.piggy + " (paying out did not refill it)");
            Save.D.piggy = 90; mg0 = Save.D.gems; pigOk = true;
            g.hud.OpenPiggy(); yield return Wait(0.6f); yield return Shot("piggy_low");
            Store.Buy(Store.Find("piggy"), ok => pigOk = ok);
            Debug.Log("[MonetTest] piggy below its minimum (" + Store.PiggyMin + "): bought=" + pigOk + ", emeralds +" + (Save.D.gems - mg0) + ", still holds " + Save.D.piggy);
            Save.D.piggy = 0; g.AddGems(4); int pigA = Save.D.piggy; g.AddGems(50, false); int pigB = Save.D.piggy; g.SpendGems(10); int pigC = Save.D.piggy;
            Save.D.piggy = Store.PiggyMax - 2; g.AddGems(5); int pigD = Save.D.piggy;
            Debug.Log("[MonetTest] piggy filling: 4 emeralds earned -> " + pigA + " saved (x" + Store.PiggyPerGem + "), 50 bought -> " + pigB + ", 10 spent -> " + pigC + ", near full + 5 earned -> " + pigD + " of " + Store.PiggyMax
                + ", listed in the store=" + !Store.Find("piggy").hidden);
            g.hud.OpenPiggy(); yield return Wait(0.6f); yield return Shot("piggy_full"); g.hud.Close(); Save.D.piggy = 0;
            g.hud.OpenBoost(); yield return Wait(0.6f); yield return Shot("income");
            int mp0 = g.PriceOf(Item.Carrot); Boosts.AddTime(Boost.Coins, 180); g.hud.Close();
            yield return Wait(0.5f); yield return Shot("income_on");
            Debug.Log("[MonetTest] carrot price " + mp0 + " -> " + g.PriceOf(Item.Carrot));
            // saves from older versions are converted and repaired, never thrown away
            var old = new SaveData { version = 1, piggy = 120, cows = 99, vehicle = 7, coins = 4321 };
            old.unlocked.Add("market"); old.unlocked.Add("ghost_island"); old.costumes.Add(999); old.workers.Add(42);
            bool mig; var conv = Save.Parse(JsonUtility.ToJson(old), out mig);
            Debug.Log("[SaveTest] v1 save: migrated=" + mig + " version=" + conv.version + " piggy 120 old emeralds -> " + conv.piggy + " in the piggy (its " + (conv.coins - 4321) + " coins handed over), cows 99 -> " + conv.cows + ", vehicle 7 -> " + conv.vehicle
                + ", coins kept=" + conv.coins + ", costumes=" + conv.costumes.Count + ", workers=" + conv.workers.Count + ", unlocked kept=" + conv.unlocked.Count);
            var part = Save.Parse("{\"version\":2,\"coins\":77,\"someFutureField\":5}", out mig);
            Debug.Log("[SaveTest] save with missing and unknown fields: migrated=" + mig + " coins=" + part.coins + " gems=" + part.gems + " cows=" + part.cows + " lists ok=" + (part.unlocked != null && part.store != null && part.costumes.Count == 1));
            Debug.Log("[SaveTest] unreadable text: " + (Save.Parse("not json at all", out mig) == null ? "rejected (kept aside, new game)" : "ACCEPTED?"));
            var v2 = new SaveData { version = 2, sold = 900, coins = 55 }; for (int q = 0; q < 12; q++) v2.unlocked.Add("x" + q);
            var conv3 = Save.Parse(JsonUtility.ToJson(v2), out mig);
            Debug.Log("[SaveTest] v2 save (900 sold, 12 bought, no level yet): migrated=" + mig + " version=" + conv3.version + " level=" + conv3.level + " xp=" + conv3.xp + " coins kept=" + conv3.coins);
            var v3 = new SaveData { version = 3, bakeryWheat = 10 }; v3.unlocked.Add("wheat_f"); v3.unlocked.Add("bakery");
            var conv4 = Save.Parse(JsonUtility.ToJson(v3), out mig);
            Debug.Log("[SaveTest] v3 save (bakery owned, 10 wheat inside, no mill yet): migrated=" + mig + " version=" + conv4.version + " flour=" + conv4.bakeryFlour + " wheat left=" + conv4.bakeryWheat + " mill granted=" + conv4.unlocked.Contains("wheat_f_fac"));
            var v4a = new SaveData { version = 4, sold = 100 };
            var v4b = new SaveData { version = 4, sold = 100, capLvl = 1 }; v4b.workers.Add(0); v4b.unlocked.Add("grape_fac");
            var c5a = Save.Parse(JsonUtility.ToJson(v4a), out mig); var c5b = Save.Parse(JsonUtility.ToJson(v4b), out mig);
            Debug.Log("[SaveTest] v4 saves and the new tutorial: only sold things -> lesson " + (c5a.tutStep + 1) + "; has upgrade, worker and factory -> " + (c5b.tutStep >= Tutorial.Steps ? "tutorial already done" : "lesson " + (c5b.tutStep + 1)) + "; brand-new save -> lesson " + (new SaveData().tutStep + 1));
            int un0 = Save.D.unlocked.Count; Save.D.unlocked.Add("ghost_island"); Save.D.pads.Add(new PadSave { id = "ghost_pad", paid = 5 });
            Debug.Log("[SaveTest] ids no longer on the map: pruned=" + g.world.PruneSave() + " unlocked " + un0 + " -> " + Save.D.unlocked.Count);
            // the interstitial that comes by itself after a while of play
            Save.D.boostLeft[(int)Boost.Coins] = 0; Ads.Enabled = true; Ads.FirstAfter = 0; Save.D.tutStep = Tutorial.Steps; Ads.TimedFallback = 150f; Ads.SinceAd = Ads.TimedFallback - 3.6f;
            yield return Wait(1.4f); yield return Shot("ad_warning");
            Debug.Log("[MonetTest] before auto ad: showing=" + g.hud.AdShowing);
            yield return Wait(3f); yield return Shot("auto_ad");
            Debug.Log("[MonetTest] auto ad: showing=" + g.hud.AdShowing);
            yield return Wait(2.6f); g.hud.FinishTestAd(); yield return Wait(0.5f);
            Debug.Log("[MonetTest] after auto ad: showing=" + g.hud.AdShowing + " sinceAd=" + Ads.SinceAd.ToString("0.0"));
            Save.D.noAds = true; Ads.SinceAd = Ads.TimedFallback - 1f; yield return Wait(2.5f);
            Debug.Log("[MonetTest] with remove-ads owned: showing=" + g.hud.AdShowing);
            Ads.Enabled = false; Ads.TimedFallback = Balance.AdTimedFallback;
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
        FruitTree orange = null, peach = null;      // (the second tree used to be the orange tree; it is the plum tree now)
        foreach (var t in g.world.trees) { if (t.item == Item.Peach) peach = t; else if (t.item == Item.Plum) orange = t; }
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
        for (int i = 0; i < Barn.Crops.Length; i++) if (Balance.CropGrown(i)) { Save.D.workers.Add(i); g.world.SpawnWorker(i, i == 0); }
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        Teleport(9f, 14.8f);
        yield return Wait(30f);
        Debug.Log("[WorkerTest] after 30 s: storage=" + Barn.Count + "/" + Barn.Cap + " carrot field phase=" + g.world.fields[0].phase + " empty=" + g.world.fields[0].empty + " dry=" + g.world.fields[0].dry);
        yield return Near(g.world.barn.storePos, 1.3f, 1.8f);
        foreach (var bk in Barn.Kinds) g.world.barn.Take(bk);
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

        // sheep: the meadow, its panel, a second sheep, then the shepherd carrying a full stand to the barn
        Pen sheepPen = null; foreach (var pn in g.world.pens) if (pn.sheep) sheepPen = pn;
        while (g.player.inv.Count > 0) g.player.inv.Pop();      // the storage shots above fill the bag
        Teleport(sheepPen.ringPos.x + 1.6f, sheepPen.ringPos.z - 0.9f);
        yield return Wait(1.0f);
        yield return Shot("sheep_meadow");
        Teleport(sheepPen.ringPos.x, sheepPen.ringPos.z);
        yield return Wait(0.8f);
        yield return Shot("sheep_panel");
        float woolEvery = sheepPen.nest.interval; int sheepCost = sheepPen.BuyCost;
        while (sheepPen.Count < sheepPen.Max) sheepPen.Buy();
        Debug.Log("[SheepTest] one sheep: wool every " + woolEvery.ToString("0.0") + " s, the next sheep costs " + sheepCost + "; with " + sheepPen.Count + " sheep: every " + sheepPen.nest.interval.ToString("0.0")
            + " s, the stand holds " + sheepPen.nest.cap + ", wool sells for " + g.PriceOf(Item.Wool) + ", shepherd costs " + sheepPen.WorkerCost);
        g.hud.Close();
        Teleport(sheepPen.nest.center.x, sheepPen.nest.center.z - 2.6f);
        sheepPen.nest.Push(); sheepPen.nest.Push(); sheepPen.nest.Push();
        yield return Goto(sheepPen.nest.center.x, sheepPen.nest.center.z - 0.9f, 3f);
        yield return Wait(1.2f);
        Debug.Log("[SheepTest] by hand: wool in bag=" + g.player.inv.CountOf(Item.Wool));
        yield return Shot("sheep_wool");
        while (g.player.inv.Count > 0) g.player.inv.Pop();
        Teleport(sheepPen.ringPos.x + 2.4f, sheepPen.ringPos.z - 1.0f);
        sheepPen.HireWorker();
        int before = Barn.Count;
        sheepPen.nest.Fill();
        yield return Wait(5f);
        yield return Shot("shepherd_carrying");
        yield return Wait(26f);
        Debug.Log("[SheepTest] shepherd hired=" + sheepPen.Hired + ", full stand: wool left=" + sheepPen.nest.Count + " storage +" + (Barn.Count - before));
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
            fac.Stock = 12; Save.D.factoryLvl[fac.index] = Mathf.Min(fac.index, Factory.MaxLvl); fac.Rebuild(false);
            g.hud.Close();
            Teleport(fac.ringPos.x + 3.6f, fac.ringPos.z - 0.6f);
            yield return Wait(9f);
            Debug.Log("[FactoryTest] " + fac.index + ": bottles on shelf=" + fac.shelf.Count + " stock=" + fac.Stock);
            yield return Shot("factory" + fac.index);
        }

        // one fruit tree per island
        foreach (var t in g.world.trees)
        {
            if (t.item == Item.Plum || t.item == Item.Peach) continue;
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
        foreach (var pen in g.world.pens) if (pen.kind == 0 || pen.sheep) pen.HireWorker();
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

        // animal island overview: the hen yard and the farmyard, then the yard with the mill and the bakery
        Teleport(21.6f, 4.2f);
        foreach (var p in g.world.producers) if (p.interval > 0) p.Fill();
        yield return Wait(1.0f);
        yield return Shot("animal_island");
        Teleport(27.6f, 3.6f); yield return Wait(1.0f); yield return Shot("farmyard");
        Teleport(32f, 28.4f); yield return Wait(1.0f); yield return Shot("mill_bakery_yard");
        Teleport(38.2f, -5.6f); yield return Wait(1.0f); yield return Shot("pineapple_island");
        Teleport(-2.6f, 19.4f); yield return Wait(1.0f); yield return Shot("lavender_island");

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

    static string RestoreAgain() { int n = -9; Store.Restore(k => n = k); return n + " more"; }

    /// <summary>An ad network with nothing to show.</summary>
    class NoAds : IAdBackend
    {
        public bool RewardedReady(string placement) { return false; }
        public void ShowRewarded(string placement, System.Action<bool> done) { done(false); }
        public bool InterstitialReady(string placement) { return false; }
        public void ShowInterstitial(string placement, System.Action closed) { }
    }

    /// <summary>A store that answers as told: for testing failed and confirmed purchases and restore.</summary>
    class FakeStore : IStoreBackend
    {
        public bool succeed;
        public bool Ready => true;
        public string PriceOf(string productId) { return "$0.99"; }
        public void Purchase(string productId, System.Action<bool> done) { done(succeed); }
        public void Restore(System.Action<string[]> owned) { owned(new[] { "noads", "gems1" }); }
    }

    static int[] ev;

    /// <summary>Asks for the next ship; returns when the ship in the harbour came in (unchanged if nothing happened).</summary>
    static long CallShip() { Shipping.CallNow(); return Save.D.shipAt; }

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
