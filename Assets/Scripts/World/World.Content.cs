using System;
using System.Collections.Generic;
using UnityEngine;

public partial class World
{
    // ================================================================== content helpers
    void Place(Transform t, float scale = 1f)
    {
        if (!animate) { t.localScale = Vector3.one * scale; return; }
        Tw.Pop(t, scale, 0.45f, popDelay);
        popDelay += 0.06f;
    }

    void Prop(Mesh mesh, Material mat, float x, float z, float rot = 0, float scale = 1f, float obstacle = 0f, float y = 0f)
    {
        var go = Models.Make("prop", mesh, mat, content);
        go.transform.position = new Vector3(x, y, z);
        go.transform.rotation = Quaternion.Euler(0, rot, 0);
        Place(go.transform, scale);
        if (obstacle > 0) AddObstacle(x, z, obstacle);
    }

    /// <summary>
    /// A small bunch of decorations where a decoration tree used to stand. Nothing here blocks the way:
    /// the farmer walks straight through. kind: 0 meadow, 1 beach and clay, 2 snow, 3 dry land.
    /// </summary>
    void Posy(float x, float z, int kind, int seed)
    {
        Mesh[] set =
            kind == 1 ? new[] { Models.Shells(seed), Models.Pebbles(seed), Models.Flowers(seed + 3) } :
            kind == 2 ? new[] { Models.IceShards(seed), Models.IceShards(seed + 1), Models.Pebbles(seed) } :
            kind == 3 ? new[] { Models.Pebbles(seed), Models.Tulips(5), Models.Pebbles(seed + 2) } :
                        new[] { Models.Tulips(seed), Models.Mushrooms(seed), Models.Flowers(seed + 1), Models.Tulips(seed + 3) };
        for (int i = 0; i < set.Length; i++)
        {
            float a = seed * 0.7f + i * (6.283f / set.Length);
            Prop(set[i], DecoMat(set[i]), x + Mathf.Cos(a) * 0.42f, z + Mathf.Sin(a) * 0.42f, seed * 37 + i * 80, 1.25f);
        }
    }

    /// <summary>Flowers sway in the wind (plant material); stones, shells, mushrooms and ice do not.</summary>
    static Material DecoMat(Mesh m) { return m.name.StartsWith("tulips") || m.name.StartsWith("flowers") || m.name.StartsWith("sunflowers") ? Mats.Plant : Mats.Toon; }

    void Tufts(int x, int z, int w, int h, int n)
    {
        Sprinkle(x, z, w, h, n);
        var rnd = new System.Random(x * 73 + z * 19 + 5);
        for (int i = 0; i < n; i++)
        {
            float px = x + 0.5f + (float)rnd.NextDouble() * (w - 1f), pz = z + 0.5f + (float)rnd.NextDouble() * (h - 1f);
            bool inField = false;
            foreach (var f in fields) if (f.Contains(new Vector3(px, 0, pz), 0.35f)) inField = true;
            if (inField) continue;
            var go = Models.Make("tuft", Models.Tuft(i % 4), Mats.Plant, content, false);
            go.transform.position = new Vector3(px, 0, pz);
            go.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            go.transform.localScale = Vector3.one * (0.8f + (float)rnd.NextDouble() * 0.6f);
            tufts.Add(go);
        }
    }

    public void AddObstacle(float x, float z, float r)
    {
        obstacles.Add(new Vector3(x, z, r));
        island.Block(new Vector3(x, 0, z), r + 0.15f);
    }

    void AddBox(Rect r)
    {
        boxes.Add(r);
        for (int x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax); x++)
            for (int z = Mathf.FloorToInt(r.yMin); z <= Mathf.FloorToInt(r.yMax); z++)
                if (r.Contains(new Vector2(x + 0.5f, z + 0.5f))) island.Block(new Vector3(x + 0.5f, 0, z + 0.5f), 0.6f);
    }

    void AddWheat()
    {
        wheat = WheatField.Create(content, new Rect(27.2f, 15.0f, 12.8f, 9.6f));
        Place(wheat.transform);
        var silo = Silo.Create(content, new Vector3(24.7f, 0, 24.3f));
        Place(silo.transform);
        AddObstacle(24.7f, 24.3f, 0.95f);
        tractor = Tractor.Create(content, new Vector3(25.2f, 0, 21.8f), new Rect(23, 13, 18, 14), wheat, silo);
        Place(tractor.transform);
    }

    void AddBakery(float x, float z)
    {
        var shelfGo = Models.Make("BreadShelf", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.3f, 0, z - 1.9f);
        shelfGo.transform.position = sp;
        shelfGo.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.36f, 0.12f + (i / 8) * 0.17f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var shelf = Producer.Create(content, Item.Bread, 0f, sp, slots, 12);
        producers.Add(shelf);
        bakery = Bakery.Create(content, new Vector3(x, 0, z), new Vector3(x - 0.1f, 0, z - 2.2f), shelf);
        Place(bakery.transform);
        AddBox(new Rect(x - 1.45f, z - 1.15f, 2.9f, 2.3f));
    }

    /// <summary>Scatters little flowers, mushrooms and stones over a piece of land (they count as tufts: a field laid there later clears them).</summary>
    void Sprinkle(int x, int z, int w, int h, int n)
    {
        var rnd = new System.Random(x * 31 + z * 57 + 11);
        for (int i = 0; i < n; i++)
        {
            float px = x + 0.5f + (float)rnd.NextDouble() * (w - 1f), pz = z + 0.5f + (float)rnd.NextDouble() * (h - 1f);
            int pick = rnd.Next(10), seed = rnd.Next(6);
            bool inField = false;
            foreach (var f in fields) if (f.Contains(new Vector3(px, 0, pz), 0.4f)) inField = true;
            if (inField || !island.CanStand(px, pz, 0.25f)) continue;
            Mesh mesh = pick < 4 ? Models.Tulips(seed) : pick < 7 ? Models.Flowers(seed + 1) : pick < 9 ? Models.Pebbles(seed) : Models.Mushrooms(seed);
            var go = Models.Make("deco", mesh, DecoMat(mesh), content, false);
            go.transform.position = new Vector3(px, 0, pz);
            go.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            go.transform.localScale = Vector3.one * (1.1f + (float)rnd.NextDouble() * 0.4f);
            tufts.Add(go);
        }
    }

    void AddField(Item crop, float x, float z, float w, float h)
    {
        var area = new Rect(x, z, w, h);
        // grass tufts that were growing where the field goes
        for (int i = tufts.Count - 1; i >= 0; i--)
        {
            Vector3 p = tufts[i].transform.position;
            if (p.x > area.xMin - 0.4f && p.x < area.xMax + 0.4f && p.z > area.yMin - 0.4f && p.z < area.yMax + 0.4f) { Destroy(tufts[i]); tufts.RemoveAt(i); }
        }
        var f = Field.Create(content, crop, area);
        fields.Add(f);
        Place(f.transform);
    }

    void AddMarket(float x, float z)
    {
        var stall = Models.Make("Stall", Models.Stall, Mats.Toon, content);
        stall.transform.position = new Vector3(x, 0, z);
        Place(stall.transform);
        var m = Market.Create(content, new Vector3(x, 0, z));
        markets.Add(m);
        Place(m.seller.transform);
        AddObstacle(x - 0.62f, z + 0.1f, 0.72f);
        AddObstacle(x + 0.62f, z + 0.1f, 0.72f);
        AddObstacle(x - 1.2f, z - 0.8f, 0.3f);
    }

    /// <summary>Plants a fruit tree. It is there to be seen at once, but it can only be shaken once it has been bought
    /// (its own purchase, "tree_" + the fruit's number: see T() in the map).</summary>
    void AddTree(float x, float z, int seed, Item fruit)
    {
        var t = FruitTree.Create(content, new Vector3(x, 0, z), seed, fruit);
        Place(t.transform);
        AddObstacle(x, z, 0.4f);
        if (Owned(TreeId(fruit))) { trees.Add(t); return; }
        t.SetLocked(true);
        lockedTrees.Add(t);
    }

    public static string TreeId(Item fruit) { return "tree_" + (int)fruit; }

    /// <summary>The tree was bought: from now on it bears fruit that can be shaken down.</summary>
    void OpenTree(Item fruit)
    {
        for (int i = lockedTrees.Count - 1; i >= 0; i--)
        {
            var t = lockedTrees[i];
            if (t.item != fruit) continue;
            lockedTrees.RemoveAt(i);
            t.SetLocked(false, animate);
            trees.Add(t);
        }
    }

    void AddBarn(float x, float z)
    {
        Vector3 sp = new Vector3(x + 2.7f, 0, z - 3.15f);
        var bin = Models.Make("Storage", Models.Storage(Save.D.storeLvl), Mats.Toon, content);
        bin.transform.position = sp;
        Place(bin.transform);
        AddObstacle(sp.x - 0.45f, sp.z, 0.62f);
        AddObstacle(sp.x + 0.45f, sp.z, 0.62f);
        barn = Barn.Create(content, new Vector3(x, 0, z), sp);
        barn.bin = bin.GetComponent<MeshFilter>();
        barn.Refresh();
        Place(barn.transform);
        AddObstacle(x - 0.85f, z + 0.1f, 1.25f);
        AddObstacle(x + 0.85f, z + 0.1f, 1.25f);
        AddObstacle(x, z - 0.2f, 1.3f);
        // workers of factory islands live at their factory and are spawned with it
        foreach (int i in Save.D.workers) if (i < Barn.Crops.Length && Factory.IndexFor(Barn.Crops[i]) < 0) SpawnWorker(i, false);
    }

    Producer Nest(Item item, float interval, Vector3 np, float scale = 1f)
    {
        var nest = Models.Make("Nest", Models.Nest, Mats.Toon, content);
        nest.transform.position = np;
        nest.transform.localScale = new Vector3(scale, 1, scale);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = np + new Vector3((i % 3 - 1) * 0.27f * scale, 0.13f + (i / 6) * 0.14f, ((i / 3) % 2 - 0.5f) * 0.26f * scale);
        var prod = Producer.Create(content, item, interval, np, slots, 6);
        producers.Add(prod);
        return prod;
    }

    // ================================================================== the animal island
    /// <summary>Solid sides for a fenced rectangle around (x, z) with a way in, gate wide, in the middle of its north or south side.</summary>
    void FenceBoxes(float x, float z, float w, float d, float gate, bool gateNorth)
    {
        float hx = w * 0.5f, hz = d * 0.5f, t = 0.1f, g = gate * 0.5f;
        AddBox(new Rect(x - hx - t, z - hz, 2 * t, d));
        AddBox(new Rect(x + hx - t, z - hz, 2 * t, d));
        AddBox(new Rect(x - hx, (gateNorth ? z - hz : z + hz) - t, w, 2 * t));
        float zg = (gateNorth ? z + hz : z - hz) - t;
        AddBox(new Rect(x - hx, zg, hx - g, 2 * t));
        AddBox(new Rect(x + g, zg, hx - g, 2 * t));
    }

    /// <summary>The big market of the animal island; (x, z) is the middle of its counter, which faces south.</summary>
    void AddGrandMarket(float x, float z)
    {
        var stall = Models.Make("GrandStall", Models.GrandStall, Mats.Toon, content);
        stall.transform.position = new Vector3(x, 0, z);
        Place(stall.transform);
        var m = Market.Create(content, new Vector3(x, 0, z));
        markets.Add(m);
        m.seller.transform.position = new Vector3(x - 1.45f, 0, z - 0.95f);
        Place(m.seller.transform);
        for (int i = -1; i <= 1; i++) AddObstacle(x + i * 1.2f, z + 0.15f, 0.74f);
        AddObstacle(x - 2.25f, z - 0.5f, 0.36f); AddObstacle(x + 2.25f, z - 0.5f, 0.36f);
    }

    /// <summary>The hen house in its own fenced yard; (x, z) is the middle of the yard, its gate faces south. The nest
    /// and the ring stand outside, in front of the fence.</summary>
    void AddHenHouse(float x, float z)
    {
        const float w = 4.4f, d = 3.0f, gate = 1.3f;
        var fence = Models.Make("HenFence", Models.RanchFence(w, d, 0.55f, gate), Mats.Toon, content);
        fence.transform.position = new Vector3(x, 0, z);
        fence.transform.rotation = Quaternion.Euler(0, 180, 0);            // the gateway to the south
        Place(fence.transform);
        FenceBoxes(x, z, w, d, gate, false);
        var coop = Models.Make("Coop", Models.Coop, Mats.Toon, content);
        coop.transform.position = new Vector3(x - 1.15f, 0, z + 0.7f);
        Place(coop.transform);
        AddObstacle(x - 1.15f, z + 0.7f, 0.8f);
        var nest = Models.Make("Nest", Models.Nest, Mats.Toon, content);
        Vector3 np = new Vector3(x + 1.35f, 0, z - d * 0.5f - 0.7f);
        nest.transform.position = np;
        nest.transform.localScale = new Vector3(1.5f, 1, 1.3f);
        var slots = new Vector3[16];
        for (int i = 0; i < 16; i++) slots[i] = np + new Vector3((i % 4 - 1.5f) * 0.29f, 0.13f + (i / 8) * 0.14f, ((i / 4) % 2 - 0.5f) * 0.32f);
        var prod = Producer.Create(content, Item.Egg, 16f, np, slots, 6);
        producers.Add(prod);
        pens.Add(Pen.Create(content, 0, new Rect(x + 0.1f, z - 1.15f, 1.8f, 2.2f), prod, new Vector3(x - 1.3f, 0, z - d * 0.5f - 0.85f)));
        Prop(Models.HayBale, Mats.Toon, x + 1.75f, z + 1.05f, 60, 0.7f);
    }

    /// <summary>The sheep paddock: a big fenced pasture with its gateway to the north; the wool stand and the ring
    /// (buying sheep, hiring the shepherd) stand in front of it. (x, z) is the middle of the pasture.</summary>
    void AddSheepPen(float x, float z)
    {
        const float w = 6.0f, d = 4.4f, gate = 2.2f;
        var fence = Models.Make("SheepFence", Models.RanchFence(w, d, 0.8f, gate), Mats.Toon, content);
        fence.transform.position = new Vector3(x, 0, z);
        Place(fence.transform);
        FenceBoxes(x, z, w, d, gate, true);
        Prop(Models.Trough, Mats.Toon, x - 2.2f, z - 1.6f, 0, 1.1f);
        Prop(Models.HayBale, Mats.Toon, x + 2.2f, z - 1.55f, 30, 0.85f, 0.4f);
        var stand = Models.Make("WoolStand", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.2f, 0, z + d * 0.5f + 0.75f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[12];
        for (int i = 0; i < 12; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.16f + (i / 8) * 0.24f, ((i / 4) % 2 - 0.5f) * 0.32f);
        var prod = Producer.Create(content, Item.Wool, Balance.PenSecondsEach[Balance.Sheep], sp, slots, 6);
        producers.Add(prod);
        pens.Add(Pen.Create(content, Balance.Sheep, new Rect(x - 2.4f, z - 0.9f, 4.8f, 2.4f), prod, new Vector3(x - 2.2f, 0, z + d * 0.5f + 0.85f)));
    }

    /// <summary>
    /// The cow paddock: a big fenced pasture with a wide gateway to the north, so the cows can be walked up to.
    /// Each cow is a single round obstacle. The milk stand and the ring stand in front, the milking machine inside
    /// by the gate. (x, z) is the middle of the pasture.
    /// </summary>
    void AddCowPen(float x, float z)
    {
        const float w = 6.0f, d = 4.4f, gate = 2.8f;
        var fence = Models.Make("Paddock", Models.RanchFence(w, d, 0.8f, gate), Mats.Toon, content);
        fence.transform.position = new Vector3(x, 0, z);
        Place(fence.transform);
        FenceBoxes(x, z, w, d, gate, true);
        Prop(Models.Trough, Mats.Toon, x - 2.2f, z - 1.75f, 0, 1.1f);
        Prop(Models.HayBale, Mats.Toon, x - 2.35f, z + 1.5f, 80, 0.8f, 0.38f);
        var stand = Models.Make("MilkStand", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.2f, 0, z + d * 0.5f + 0.75f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.5f, 1, 1.2f);
        var slots = new Vector3[10];
        for (int i = 0; i < 10; i++) slots[i] = sp + new Vector3((i % 5 - 2f) * 0.27f, 0.12f, (i / 5 - 0.5f) * 0.3f);
        var prod = Producer.Create(content, Item.Milk, 0f, sp, slots, 10);
        producers.Add(prod);
        cowPen = CowPen.Create(content, new Vector3(x, 0, z - 0.55f), prod, new Vector3(x - 2.2f, 0, z + d * 0.5f + 0.85f), new Vector3(x + 2.4f, 0, z + 1.45f), 2.0f);
    }

    /// <summary>The square in the middle of the animal island, where the roads from the three bridges meet, with its
    /// fountain; plus hay and a flower bed in the corner the buildings leave free.</summary>
    void AddPlaza(float x, float z)
    {
        Prop(Models.Fountain, Mats.Toon, x, z, 0, 1f, 1.2f);
        // the south-east corner: a flower bed, hay and barrels
        Prop(Models.GardenFence(2.6f, 1.6f), Mats.Toon, x + 4.6f, z - 4.0f);
        for (int i = 0; i < 6; i++) Prop(Models.Sunflowers(i), Mats.Plant, x + 3.7f + (i % 3) * 0.9f, z - 4.4f + (i / 3) * 0.8f, i * 61, 1.15f);
        Prop(Models.HayBale, Mats.Toon, x + 6.3f, z - 2.4f, 0, 1f, 0.45f); Prop(Models.HayBale, Mats.Toon, x + 5.35f, z - 2.3f, 14, 1f, 0.45f);
        Prop(Models.HayBale, Mats.Toon, x + 5.8f, z - 2.35f, 96, 0.95f, 0f, 0.62f);
        Prop(Models.Barrel, Mats.Toon, x + 6.4f, z - 5.3f, 30); Prop(Models.Barrel, Mats.Toon, x + 5.8f, z - 5.5f, 110, 0.85f);
        // flowers and shells along the edges
        Posy(x - 6.4f, z + 0.0f, 1, 81); Posy(x + 1.9f, z + 5.4f, 0, 83); Posy(x + 6.5f, z + 0.4f, 1, 85); Posy(x - 2.0f, z - 4.6f, 1, 87); Posy(x + 2.6f, z - 2.9f, 0, 89);
        Prop(Models.Bush(5), Mats.Plant, x - 6.4f, z - 0.4f, 30, 0.7f); Prop(Models.Bush(18), Mats.Plant, x + 6.5f, z - 0.2f, 150, 0.7f);
    }

    /// <summary>The kennel at (x, z), its door to the south; the pet that was chosen comes out of it.</summary>
    void AddKennel(float x, float z)
    {
        kennel = Kennel.Create(content, new Vector3(x, 0, z));
        Place(kennel.transform);
        AddBox(new Rect(x - 0.65f, z - 0.6f, 1.3f, 1.2f));
        SyncPet(false);
    }

    /// <summary>Brings out the pet the save says is along (and sends the other one home).</summary>
    public void SyncPet(bool fx)
    {
        int want = Save.D.pet;
        if (pet != null && pet.kind != want) { Destroy(pet.gameObject); pet = null; }
        if (want < 0 || pet != null || kennel == null) return;
        Vector3 at = fx || Game.I == null || Game.I.player == null ? kennel.ringPos + new Vector3(0.9f, 0, 0.3f) : Game.I.player.transform.position + new Vector3(0.8f, 0, -0.5f);
        pet = Pet.Create(content, want, at);
        if (fx) { Tw.Pop(pet.transform, 1f, 0.45f); Fx.Confetti(at + Vector3.up * 0.6f, 30); Sfx.Hire(); }
    }

    /// <summary>The pier as it stands before the harbour is bought: dark, locked, and not to be walked on.</summary>
    void AddHarborPreview(float x, float z, float len)
    {
        if (Owned("harbor") || harborPreview != null) return;
        harborPreview = LockedSite.Create(content, Models.Dock(len), new Vector3(x, 0, z), new Vector3(0, 1.9f, -len * 0.5f), Balance.HarborLevel);
        Place(harborPreview.transform);
    }

    /// <summary>The harbour: the pier leaves the shore at (x, z) and runs len to the south; the ship lies across its end.</summary>
    void AddHarbor(float x, float z, float len)
    {
        if (harborPreview != null) { harborPreview.Open(animate); harborPreview = null; }
        harbor = Harbor.Create(content, new Vector3(x, 0, z), len);
        Place(harbor.transform);
        Prop(Models.CargoCrate, Mats.Toon, x - 1.5f, z + 0.6f, 12, 1.2f, 0.3f); Prop(Models.CargoCrate, Mats.Toon, x - 2.0f, z + 0.9f, 50, 1.0f);
        Prop(Models.Barrel, Mats.Toon, x + 1.5f, z + 0.6f, 30, 0.9f, 0.3f);
    }

    /// <summary>
    /// The lighthouse on its islet, far out to the north, looking as it did when it was scenery: a sand bank with a
    /// grassy mound and three trees. The islet is no plot: its round shape is marked as ground to walk on, and
    /// LightHeight gives the height of the mound. The door faces south; the pier for the big ship is on the west shore.
    /// </summary>
    void AddLighthouse()
    {
        var isle = Models.Make("LightIsle", Models.LightIsle, Mats.Toon, content);
        isle.transform.position = LightIsleAt;
        for (int x = LightRect.xMin; x < LightRect.xMax; x++)
            for (int z = LightRect.yMin; z < LightRect.yMax; z++)
                if (LightHeight(x + 0.5f, z + 0.5f) > 0.06f) island.AddWalk(new RectInt(x, z, 1, 1));
        float tx = 0.4f, tz = 64f;
        lighthouse = Lighthouse.Create(content, new Vector3(tx, LightHeight(tx, tz) - 0.12f, tz), new Vector3(-6.3f, Island.WaterY + 0.08f, 64f));
        AddObstacle(tx, tz, 1.15f);
        for (int i = 0; i < 3; i++) AddObstacle(LightIsleAt.x + 1.5f + i * 1.3f, LightIsleAt.z - 0.4f + (i % 2) * 0.9f, 0.22f);      // the three trees
        var dock = Models.Make("LightDock", Models.Dock(2f), Mats.Toon, content);
        dock.transform.position = new Vector3(-3f, 0, 64f);
        dock.transform.rotation = Quaternion.Euler(0, 90, 0);               // out to the west
    }

    /// <summary>One stage of the bridge to the lighthouse: a long stretch of planks on posts, running north.</summary>
    void AddLightBridge(int stage)
    {
        int len = Balance.LightStageLen;
        var go = Models.Make("LightBridge", Models.Dock(len), Mats.Toon, content);
        go.transform.position = new Vector3(LightBridgeFrom.x, 0, LightBridgeFrom.z + stage * len);
        go.transform.rotation = Quaternion.Euler(0, 180, 0);
        if (animate) { Transform tr = go.transform; tr.localScale = new Vector3(1, 1, 0.001f); Tw.Run(0.9f, k => tr.localScale = new Vector3(1, 1, Mathf.Max(0.001f, k)), null, 0, Tw.OutCubic, tr); }
    }

    /// <summary>A mine, with an ore cart on its rails; (x, z) is the entrance, which faces south.</summary>
    void AddMine(int kind, float x, float z)
    {
        var cartGo = Models.Make("MineCart", Models.MineCart(kind), Mats.Toon, content);
        Vector3 cp = new Vector3(x, 0, z - 2.55f);
        cartGo.transform.position = cp;
        Place(cartGo.transform);
        var mine = Mine.Create(content, kind, new Vector3(x, 0, z));
        mines.Add(mine);
        Place(mine.transform);
        AddBox(new Rect(x - 1.5f, z - 0.6f, 3.0f, 1.5f));
        AddObstacle(cp.x, cp.z, 0.5f);
        Prop(Models.Crystals(kind, 1), Mats.Toon, x - 1.5f, z - 1.4f, 30, 1f, 0.3f); Prop(Models.Crystals(kind, 2), Mats.Toon, x + 1.45f, z - 1.3f, 200, 0.9f, 0.3f);
        Prop(Models.Crystals(kind, 3), Mats.Toon, x - 1.1f, z - 2.4f, 110, 0.7f);
    }

    /// <summary>Ducks and geese share the lagoon; one ring opens the farm panel (buy birds, hire a farm hand).</summary>
    void AddFowlFarm()
    {
        var farm = Farm.Create(content, 0, new Vector3(13.4f, 0, 26.9f), new Vector3(14.6f, 0, 25.9f));
        var duckHouse = Models.Make("DuckHouse", Models.DuckHouse, Mats.Toon, content);
        duckHouse.transform.position = new Vector3(8.0f, 0, 33.0f);
        Place(duckHouse.transform);
        AddObstacle(8.0f, 33.0f, 0.7f);
        var gooseHouse = Models.Make("GooseHouse", Models.DuckHouse, Mats.Toon, content);
        gooseHouse.transform.position = new Vector3(17.0f, 0, 33.0f);
        Place(gooseHouse.transform, 1.3f);
        AddObstacle(17.0f, 33.0f, 0.9f);
        var duckNest = Nest(Item.DuckEgg, 22f, new Vector3(9.4f, 0, 26.6f));
        var gooseNest = Nest(Item.GooseEgg, 30f, new Vector3(15.9f, 0, 27.1f), 1.25f);
        var ducks = Pen.Create(content, 1, new Rect(9.9f, 28.8f, 2.4f, 2.4f), duckNest, farm.ringPos, false);
        var geese = Pen.Create(content, 2, new Rect(12.7f, 28.8f, 2.4f, 2.4f), gooseNest, farm.ringPos, false);
        pens.Add(ducks); pens.Add(geese);
        farm.pens.Add(ducks); farm.pens.Add(geese);
        farm.sources.Add(duckNest); farm.sources.Add(gooseNest);
        farms.Add(farm);
        farm.Sync(false);
    }

    /// <summary>Salmon are raised in the ice pool and land in the crate; the pier is for fishing by rod.</summary>
    void AddFishFarm()
    {
        AddFishing(12f, 39.85f);
        fishing.goldBonus = 0.14f;
        var stand = Models.Make("FishCrate", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(15.3f, 0, 38.5f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.4f, 1, 1.2f);
        var slots = new Vector3[16];
        for (int i = 0; i < 16; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.14f + (i / 8) * 0.16f, ((i / 4) % 2 - 0.5f) * 0.3f);
        var crate = Producer.Create(content, Item.Salmon, 30f, sp, slots, 8);
        producers.Add(crate);
        var farm = Farm.Create(content, 1, fishing.standPos, new Vector3(16.9f, 0, 38.0f), false);       // the pier's ring is the fish farm's ring too
        farm.crate = crate;
        farm.pool = new Rect(10.3f, 41.2f, 4.4f, 2.2f);
        farm.sources.Add(crate);
        farms.Add(farm);
        farm.Sync(false);
        // net floats marking the pens in the pool
        for (int i = 0; i < 6; i++)
        {
            var fl = Models.Make("float", Models.Bobber, Mats.Toon, content, false);
            fl.transform.position = new Vector3(10.2f + (i % 3) * 2.2f, Island.WaterY + 0.03f, 41.4f + (i / 3) * 1.9f);
        }
    }

    void AddFishing(float x, float z)
    {
        var pier = Models.Make("Pier", Models.Pier, Mats.Toon, content);
        pier.transform.position = new Vector3(x, 0.0f, z);
        Place(pier.transform);
        fishing = FishingSpot.Create(content, new Vector3(x, 0, z + 0.55f), new Vector3(x, 0, z + 2.5f));
        fishings.Add(fishing);
        var ring = Models.Make("ring", Models.Circle, Mats.Flat, content, false);
        ring.transform.position = new Vector3(x, 0.1f, z + 0.55f);
        ring.transform.localScale = new Vector3(0.75f, 1, 0.75f);
    }

    public bool WorkerUnlocked(int i)
    {
        foreach (var f in fields) if (f.crop == Barn.Crops[i]) return true;
        return false;
    }

    public bool HasWorker(Item crop)
    {
        foreach (var w in workers) if (w.crop == crop) return true;
        return false;
    }

    public void SpawnWorker(int i, bool fx)
    {
        bool needsFactory = Factory.IndexFor(Barn.Crops[i]) >= 0;
        Factory fac = needsFactory ? FactoryFor(Barn.Crops[i]) : null;
        if (needsFactory ? fac == null : barn == null) return;
        Vector3 at = fac != null ? fac.home : barn.door + new Vector3((i % 5 - 2f) * 0.5f, 0, 0);
        var w = Worker.Create(content, i, at);
        w.factory = fac;
        workers.Add(w);
        if (fx) { Tw.Pop(w.transform, 0.92f, 0.45f); Fx.Confetti(at + Vector3.up, 30); Sfx.Hire(); }
    }

    public Market NearestMarket(Vector3 p)
    {
        Market best = null; float bd = float.MaxValue;
        foreach (var m in markets) { float d = (m.sellPos - p).sqrMagnitude; if (d < bd) { bd = d; best = m; } }
        return best;
    }
}
