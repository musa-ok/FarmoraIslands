using System;
using System.Collections.Generic;
using UnityEngine;

public partial class World
{
    // ================================================================== building / unlocking
    public void Build()
    {
        land = new GameObject("Land").transform; land.SetParent(transform, false);
        content = new GameObject("Content").transform; content.SetParent(transform, false);
        Define();
        PruneSave();
        Own("start", false);
        Own("light", false);            // the lighthouse stands far out to the north from the first day
        foreach (var d in defs) if (d.id != "start" && Save.D.unlocked.Contains(d.id)) Own(d.id, false);
        Rebuild();
        RefreshPads(false);
        guide = GuideArrow.Create(transform);
        GameEvents.UpgradeBought += OnUpgrade;
        GameEvents.LevelUp += level => RefreshPads(true);        // something may be offered from this level on
        GameEvents.BoostChanged += b => { if (b == Boost.Production) OnUpgrade(Up.Production, 0); };
    }

    void OnUpgrade(Up node, int level)
    {
        if (node == Up.Storage && barn != null) barn.Refresh();                     // the barn and its bin change shape
        if (node == Up.Production)                                                  // nests and the fish crate fill faster
        {
            foreach (var p in pens) p.Sync(false);
            foreach (var f in farms) f.Sync(false);
        }
    }

    /// <summary>Forgets saved purchases of things that are no longer on the map (after an update that changed it).</summary>
    public int PruneSave()
    {
        int n = Save.D.unlocked.RemoveAll(id => Find(id) == null);
        n += Save.D.pads.RemoveAll(p => p == null || Find(p.id) == null);
        if (n > 0) Save.Dirty();
        return n;
    }

    Def Find(string id) { foreach (var d in defs) if (d.id == id) return d; return null; }
    public bool Owned(string id) { var d = Find(id); return d != null && d.owned; }

    void Own(string id, bool anim)
    {
        Def d = Find(id);
        if (d == null || d.owned) return;
        d.owned = true;
        animate = anim; popDelay = anim ? 0.55f : 0f;
        foreach (var r in d.plots)
        {
            island.AddLand(r);
            foreach (var c in d.lake) island.RemoveLand(c.x, c.y);
            if (d.hasPier) island.AddWalk(d.pier);
            var go = Models.Make("Plot_" + id, null, Mats.Ground, land);
            chunks.Add(new Chunk { rect = r, biome = d.biome, mf = go.GetComponent<MeshFilter>(), far = id == "light" });
            if (anim)
            {
                Transform tr = go.transform;
                tr.localPosition = new Vector3(0, -1.4f, 0);
                Tw.Run(0.7f, k => tr.localPosition = new Vector3(0, -1.4f * (1 - k), 0), null, 0, Tw.OutBack, tr);
            }
        }
        if (d.plots.Length == 0 && d.hasPier) island.AddWalk(d.pier);          // a pier built from land that is already owned
        if (d.hasBridge)
        {
            island.AddWalk(d.bridge);
            bridges.Add(new BridgeInfo { rect = new Rect(d.bridge.x, d.bridge.y, d.bridge.width, d.bridge.height), alongZ = d.bridgeAlongZ });
            float len = d.bridgeAlongZ ? d.bridge.height : d.bridge.width, wid = d.bridgeAlongZ ? d.bridge.width : d.bridge.height;
            var bg = Models.Make("Bridge", Models.Bridge(len, wid), Mats.Toon, content);
            bg.transform.position = d.bridgeAlongZ ? new Vector3(d.bridge.x + wid * 0.5f, 0, d.bridge.y) : new Vector3(d.bridge.x, 0, d.bridge.y + wid * 0.5f);
            bg.transform.rotation = Quaternion.Euler(0, d.bridgeAlongZ ? 0 : 90, 0);
            if (anim) { Transform tr = bg.transform; tr.localScale = new Vector3(1, 1, 0.001f); Tw.Run(0.5f, k => tr.localScale = new Vector3(1, 1, Mathf.Max(0.001f, k)), null, 0, Tw.OutCubic, tr); }
        }
        foreach (var p in d.paths)
            for (int i = 0; i + 3 < p.Length; i += 2) island.paths.Add(new Vector4(p[i], p[i + 1], p[i + 2], p[i + 3]));
        if (d.content != null) d.content();
        animate = false;
    }

    void Rebuild()
    {
        foreach (var c in chunks)
        {
            var old = c.mf.sharedMesh;
            c.mf.sharedMesh = island.BuildChunk(c.rect, c.biome);
            if (old != null) Destroy(old);
        }
        island.RebuildMap();
        bool first = true;
        foreach (var c in chunks)
        {
            if (c.far && !LightOpen) continue;          // the farm's own extent (the map view, where things turn up) leaves the lighthouse out until it is reached
            var b = new Bounds(new Vector3(c.rect.center.x, 0, c.rect.center.y), new Vector3(c.rect.width, 1, c.rect.height));
            if (first) { ownedBounds = b; first = false; } else ownedBounds.Encapsulate(b);
        }
    }

    /// <summary>The language was changed: every signpost and island name plate in the world is made again in it
    /// (they are written once, when they are put up). What was already paid towards a pad is kept: it is in the save.</summary>
    public void Relabel()
    {
        foreach (var p in pads) if (p != null) Destroy(p.gameObject);
        pads.Clear();
        foreach (var kv in previews) if (kv.Value != null) Destroy(kv.Value.gameObject);
        previews.Clear();
        RefreshPads(false);
        if (harborPreview != null) harborPreview.Relabel();
    }

    void RefreshPads(bool anim)
    {
        foreach (var pd in padDefs)
        {
            if (Owned(pd.id)) continue;
            if (pd.requires != null && !Owned(pd.requires)) continue;
            if (Progress.Level < pd.level) continue;
            if (pd.keys && Keys < KeysTotal) continue;
            bool exists = false;
            foreach (var p in pads) if (p.id == pd.id) exists = true;
            if (exists) continue;
            string title = pd.noSign || IsIsland(Find(pd.id)) ? null : pd.isField ? string.Format(Loc.T("field_of"), Loc.Crop(pd.crop)) : Loc.T(pd.title);
            var pad = Pad.Create(transform, pd.id, PadPos(pd), pd.cost, pd.cur, pd.reward, pd.onLand, title, pd.isField ? Icons.Of(pd.crop) : Icons.Get(pd.icon));
            pads.Add(pad);
            if (anim) Tw.Pop(pad.transform, 1f, 0.5f, 1.1f);
        }
        SyncPreviews(anim);
        SyncLightGate(anim);
    }

    /// <summary>Where a pad lies. An island's pad, out on the water where its bridge will be, is lifted onto the planks
    /// of the locked bridge that is shown there before the purchase.</summary>
    Vector3 PadPos(PadDef pd)
    {
        Vector3 p = pd.pos;
        Def d = Find(pd.id);
        if (pd.onLand || d == null || d.plots.Length == 0) return p;
        if (d.hasBridge && d.bridge.Contains(new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z))))
        {
            float t = d.bridgeAlongZ ? (p.z - d.bridge.yMin) / d.bridge.height : (p.x - d.bridge.xMin) / d.bridge.width;
            p.y = Models.BridgeY(t) + 0.07f;
        }
        return p;
    }

    /// <summary>Shows every island whose pad is on offer as a hazy shape with its name and a padlock (and takes away
    /// those that were bought). Only islands proper: land reached over a bridge of its own.</summary>
    void SyncPreviews(bool fx)
    {
        foreach (var pd in padDefs)
        {
            Def d = Find(pd.id);
            if (d == null || !IsIsland(d)) continue;
            bool want = !d.owned && (pd.requires == null || Owned(pd.requires)) && Progress.Level >= pd.level;
            IslandPreview pv;
            bool has = previews.TryGetValue(pd.id, out pv) && pv != null;
            if (want && !has)
            {
                pv = IslandPreview.Create(content, d.id, Loc.T(pd.title), d.plots[0], d.biome.top, d.bridge, d.bridgeAlongZ);
                previews[pd.id] = pv;
                if (fx) Tw.Pop(pv.transform, 1f, 0.5f, 0.9f);
            }
            else if (!want && previews.ContainsKey(pd.id)) { if (pv != null) pv.Open(fx); previews.Remove(pd.id); }
        }
    }

    /// <summary>The first stretch of the lighthouse bridge stands there dark and padlocked until every key has been found.</summary>
    void SyncLightGate(bool fx)
    {
        bool want = Owned("coco") && Keys < KeysTotal && !Owned(LightStage(0));
        if (want && lightGate == null)
        {
            int len = Balance.LightStageLen;
            lightGate = LockedSite.Create(content, Models.Dock(len), LightBridgeFrom, new Vector3(0, 1.9f, -len * 0.5f), 0, 180f);
        }
        else if (!want && lightGate != null) { lightGate.Open(fx); lightGate = null; }
        if (lightGate != null) lightGate.SetLabel(Keys + "/" + KeysTotal, Icons.Get("key"));      // the key counter, over the padlock
    }

    public void CompletePad(Pad pad)
    {
        pads.Remove(pad);
        Vector3 pos = pad.Pos;
        Tw.Shrink(pad.transform, 0.2f, () => Destroy(pad.gameObject));
        Unlock(pad.id, pos);
    }

    public void Unlock(string id, Vector3 fxPos)
    {
        if (Owned(id)) return;
        if (!Save.D.unlocked.Contains(id)) Save.D.unlocked.Add(id);
        Save.Dirty();
        Def d = Find(id);
        bool key = KeyIsland(d);
        Own(id, true);
        Rebuild();
        RefreshPads(true);
        Sfx.Unlock();
        Vector3 c = d.plots.Length > 0 ? new Vector3(d.plots[0].center.x, 0.5f, d.plots[0].center.y) : fxPos;
        Fx.Confetti(fxPos + Vector3.up * 0.5f, 30);
        Fx.Confetti(c, 40);
        Game.I.rig.Shake(0.25f);
        // show new land that is out of view before handing control back
        if (d.plots.Length > 0 && (c - Game.I.player.transform.position).sqrMagnitude > 64f) Game.I.rig.Peek(c, 1.7f);
        GameEvents.Unlock(id, d.plots.Length > 0);
        if (key)
        {
            // the island's key flies to the farmer
            Fx.Fly(Models.Key, Mats.Shiny, c + Vector3.up * 1.2f, () => Game.I.player.Chest, 0.9f, 2.4f, 2.2f, () => { Sfx.Gem(); Fx.Sparkle(Game.I.player.Chest, Mats.Hex(0xFFD23F), 10, 0.5f); }, 0.5f);
            GameEvents.Keys(Keys, KeysTotal);
        }
        int stage = LightStages;
        if (id.StartsWith("lb") && stage > 0 && id == LightStage(stage - 1))
        {
            GameEvents.Toast(string.Format(Loc.T("light_step"), stage, Balance.LightCost.Length));
            if (LightOpen) Tw.After(1.3f, () => Ending.Play(), this);
            return;
        }
        GameEvents.Toast(Loc.T(d.plots.Length > 0 ? "new_land" : id.EndsWith("_fac") ? "new_factory" : id.StartsWith("tree_") ? "new_tree" : d.content != null && FieldDef(id) ? "new_field" : "new_building"));
    }

    /// <summary>Test bot: buys every piece of land (and the bridges) but nothing that is bought on land, so that all
    /// the pads on land are on offer at once.</summary>
    public void UnlockLands()
    {
        foreach (var d in defs)
        {
            if (d.owned || d.plots.Length == 0) continue;
            if (!Save.D.unlocked.Contains(d.id)) Save.D.unlocked.Add(d.id);
            Own(d.id, false);
        }
        Rebuild();
        for (int i = pads.Count - 1; i >= 0; i--) if (Owned(pads[i].id)) { Destroy(pads[i].gameObject); pads.RemoveAt(i); }
        RefreshPads(false);
    }

    /// <summary>Test bot: the pads on offer that lie too close to another pad, or on top of something solid.</summary>
    /// <summary>Test bot: the signs (over pads, over islands that can be bought) that would lie over each other on screen.
    /// Signs face the camera, which looks north and down at 52 degrees, so "up" on screen is height and north together.</summary>
    public string SignClashes()
    {
        var at = new List<Vector3>(); var size = new List<Vector2>(); var name = new List<string>();
        foreach (var p in pads) if (p.signW > 0) { at.Add(p.signAt); size.Add(new Vector2(p.signW, 0.82f)); name.Add("pad " + p.id); }
        foreach (var kv in previews) if (kv.Value != null) { at.Add(kv.Value.plateAt); size.Add(new Vector2(kv.Value.plateW, 0.8f)); name.Add("plate " + kv.Key); }
        if (lightGate != null) { at.Add(lightGate.LabelAt); size.Add(new Vector2(1.7f, 0.7f)); name.Add("key counter"); }
        string r = "";
        for (int i = 0; i < at.Count; i++)
            for (int k = i + 1; k < at.Count; k++)
            {
                float du = Mathf.Abs(at[i].x - at[k].x), dv = Mathf.Abs((at[i].y - at[k].y) * 0.616f + (at[i].z - at[k].z) * 0.788f);
                if (du < (size[i].x + size[k].x) * 0.5f && dv < (size[i].y + size[k].y) * 0.5f) r += name[i] + "~" + name[k] + " ";
            }
        return r == "" ? "none" : r;
    }

    public string PadClashes()
    {
        string r = "";
        for (int i = 0; i < pads.Count; i++)
        {
            Vector3 a = pads[i].Pos;
            for (int k = i + 1; k < pads.Count; k++) if ((pads[k].Pos - a).magnitude < 2.0f) r += pads[i].id + "~" + pads[k].id + " ";
            foreach (var o in obstacles) { float dx = a.x - o.x, dz = a.z - o.y; if (Mathf.Sqrt(dx * dx + dz * dz) < o.z + 0.75f) { r += pads[i].id + "~solid(" + o.x.ToString("0.0") + "," + o.y.ToString("0.0") + ") "; break; } }
            foreach (var b in boxes) if (a.x > b.xMin - 0.7f && a.x < b.xMax + 0.7f && a.z > b.yMin - 0.7f && a.z < b.yMax + 0.7f) { r += pads[i].id + "~box "; break; }
            foreach (var f in fields) if (f.Contains(a, 0.8f)) { r += pads[i].id + "~field "; break; }
        }
        return r == "" ? "none" : r;
    }

    bool FieldDef(string id) { foreach (var p in padDefs) if (p.id == id) return p.isField; return false; }

    /// <summary>Unlocks everything at once (screenshot bot / debugging).</summary>
    public void UnlockAll()
    {
        foreach (var d in defs)
        {
            if (d.owned) continue;
            if (!Save.D.unlocked.Contains(d.id)) Save.D.unlocked.Add(d.id);
            Own(d.id, false);
        }
        Rebuild();
        for (int i = pads.Count - 1; i >= 0; i--) if (Owned(pads[i].id)) { Destroy(pads[i].gameObject); pads.RemoveAt(i); }
        RefreshPads(false);
    }

    // ================================================================== movement queries
    public float GroundY(Vector3 p)
    {
        for (int i = 0; i < bridges.Count; i++)
        {
            Rect r = bridges[i].rect;
            if (p.x < r.xMin || p.x > r.xMax || p.z < r.yMin || p.z > r.yMax) continue;
            float t = bridges[i].alongZ ? (p.z - r.yMin) / r.height : (p.x - r.xMin) / r.width;
            return Models.BridgeY(t) + 0.02f;
        }
        if (!island.Land(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)) && island.WalkAt(p.x, p.z)) return Mathf.Max(0.1f, LightHeight(p.x, p.z));   // pier planks (or the lighthouse islet's mound)
        return 0f;
    }

    /// <summary>Moves a body from one point towards another, sliding along coasts and round obstacles.</summary>
    public Vector3 Move(Vector3 from, Vector3 to, float radius)
    {
        Vector3 p = to;
        // a few passes so that being pushed out of one thing never leaves you inside the next
        for (int pass = 0; pass < 3; pass++)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                Vector3 o = obstacles[i];
                float dx = p.x - o.x, dz = p.z - o.y, rr = o.z + radius;
                float d2 = dx * dx + dz * dz;
                if (d2 < rr * rr && d2 > 1e-6f)
                {
                    float dd = Mathf.Sqrt(d2);
                    p.x = o.x + dx / dd * rr; p.z = o.y + dz / dd * rr;
                }
            }
            for (int i = 0; i < boxes.Count; i++)
            {
                Rect b = boxes[i];
                float x0 = b.xMin - radius, x1 = b.xMax + radius, z0 = b.yMin - radius, z1 = b.yMax + radius;
                if (p.x <= x0 || p.x >= x1 || p.z <= z0 || p.z >= z1) continue;
                // inside: leave through the nearest side
                float l = p.x - x0, r = x1 - p.x, d = p.z - z0, u = z1 - p.z;
                float m = Mathf.Min(Mathf.Min(l, r), Mathf.Min(d, u));
                if (m == l) p.x = x0; else if (m == r) p.x = x1; else if (m == d) p.z = z0; else p.z = z1;
            }
        }
        if (!island.CanStand(p.x, p.z))
        {
            if (island.CanStand(p.x, from.z)) p.z = from.z;
            else if (island.CanStand(from.x, p.z)) p.x = from.x;
            else { p.x = from.x; p.z = from.z; }
        }
        p.y = GroundY(p);
        return p;
    }

    void Update()
    {
        // sprinkle the odd gem and lucky horseshoe around the farm
        float dt = Time.deltaTime;
        gemT -= dt; luckT -= dt;
        if (gemT <= 0)
        {
            gemT = UnityEngine.Random.Range(Balance.GemPickupEvery[0], Balance.GemPickupEvery[1]);
            int n = 0; foreach (var g in gems) if (!g.lucky) n++;
            if (n < 1) SpawnPickup(false);
        }
        if (luckT <= 0)
        {
            luckT = UnityEngine.Random.Range(110f, 170f);
            bool any = false; foreach (var g in gems) if (g.lucky) any = true;
            if (!any && markets.Count > 0) SpawnPickup(true);
        }
    }

    public void SpawnPickup(bool lucky)
    {
        for (int tries = 0; tries < 30; tries++)
        {
            float x = UnityEngine.Random.Range(ownedBounds.min.x, ownedBounds.max.x), z = UnityEngine.Random.Range(ownedBounds.min.z, ownedBounds.max.z);
            if (!LightOpen && LightRect.Contains(new Vector2Int(Mathf.FloorToInt(x), Mathf.FloorToInt(z)))) continue;       // nothing leads there yet
            if (!island.Land(Mathf.FloorToInt(x), Mathf.FloorToInt(z)) || !island.CanStand(x, z, 0.5f)) continue;
            Vector3 p = new Vector3(x, 0, z);
            if ((p - Game.I.player.transform.position).sqrMagnitude < 9f) continue;
            if ((Move(p, p, 0.4f) - p).sqrMagnitude > 0.0001f) continue;
            gems.Add(GemPickup.Create(content, p, lucky));
            return;
        }
    }
}
