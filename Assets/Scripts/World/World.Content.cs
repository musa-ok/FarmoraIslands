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

    void Tufts(int x, int z, int w, int h, int n)
    {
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
        tractor = Tractor.Create(content, new Vector3(25.2f, 0, 21.8f), new Rect(23, 13, 24, 14), wheat, silo);
        Place(tractor.transform);
    }

    /// <summary>Three beehives you harvest by hand, a honey stall for the beekeeper's jars and a ring for hiring him.</summary>
    void AddHives(float x, float z)
    {
        var stall = Models.Make("HoneyStand", Models.HoneyStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.75f, 0, z + 0.1f);
        stall.transform.position = sp;
        Place(stall.transform);
        AddObstacle(sp.x - 0.4f, sp.z, 0.5f);
        AddObstacle(sp.x + 0.4f, sp.z, 0.5f);
        // eight jars on the counter, four on the shelf behind
        var slots = new Vector3[12];
        for (int i = 0; i < 8; i++) slots[i] = sp + new Vector3((i % 4 - 1.5f) * 0.34f, 0.64f, (i / 4) * 0.26f - 0.28f);
        for (int i = 8; i < 12; i++) slots[i] = sp + new Vector3((i - 9.5f) * 0.34f, 1.02f, 0.34f);
        var prod = Producer.Create(content, Item.Honey, 0f, sp, slots, 12);
        producers.Add(prod);
        apiary = Apiary.Create(content, prod, new Vector3(x + 2.4f, 0, z - 1.6f));
        for (int i = -1; i <= 1; i++)
        {
            Vector3 hp = new Vector3(x + i * 1.05f, 0, z + (i == 0 ? 0.15f : 0f));
            var hive = Hive.Create(content, hp, i + 1);
            hive.transform.rotation = Quaternion.Euler(0, i * 8, 0);
            Place(hive.transform);
            AddObstacle(hp.x, hp.z, 0.38f);
            apiary.hives.Add(hive);
        }
        apiary.Sync(false);
        Bees.Create(content, new Vector3(x, 0, z), 7);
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

    void AddTree(float x, float z, int seed, Item fruit)
    {
        var t = FruitTree.Create(content, new Vector3(x, 0, z), seed, fruit);
        trees.Add(t);
        Place(t.transform);
        AddObstacle(x, z, 0.4f);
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

    void AddCoop(float x, float z)
    {
        var coop = Models.Make("Coop", Models.Coop, Mats.Toon, content);
        coop.transform.position = new Vector3(x, 0, z + 1.0f);
        Place(coop.transform);
        AddObstacle(x, z + 1.0f, 0.85f);
        var nest = Models.Make("Nest", Models.Nest, Mats.Toon, content);
        Vector3 np = new Vector3(x - 1.9f, 0, z + 0.55f);
        nest.transform.position = np;
        nest.transform.localScale = new Vector3(1.5f, 1, 1.3f);
        var slots = new Vector3[16];
        for (int i = 0; i < 16; i++) slots[i] = np + new Vector3((i % 4 - 1.5f) * 0.29f, 0.13f + (i / 8) * 0.14f, ((i / 4) % 2 - 0.5f) * 0.32f);
        var prod = Producer.Create(content, Item.Egg, 16f, np, slots, 6);
        producers.Add(prod);
        pens.Add(Pen.Create(content, 0, new Rect(x - 4.4f, z - 0.9f, 3.4f, 1.2f), prod, new Vector3(x - 0.6f, 0, z + 1.7f)));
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
        var farm = Farm.Create(content, 1, new Vector3(9.4f, 0, 38.5f), new Vector3(16.9f, 0, 38.0f));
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

    /// <summary>
    /// A roomy paddock: fences on three sides, open towards the path. Each cow is a single round
    /// obstacle with a wide gap to the next one, so you can walk right up to them and never get wedged.
    /// </summary>
    void AddCowPen(float x, float z)
    {
        const float w = 7.6f, d = 3.8f;
        var pen = Models.Make("Paddock", Models.Paddock(w, d), Mats.Toon, content);
        pen.transform.position = new Vector3(x, 0, z);
        pen.transform.rotation = Quaternion.Euler(0, 180, 0);          // open side to the north
        Place(pen.transform);
        AddBox(new Rect(x - w * 0.5f, z - d * 0.5f - 0.1f, w, 0.2f));
        AddBox(new Rect(x - w * 0.5f - 0.1f, z - d * 0.5f, 0.2f, d));
        AddBox(new Rect(x + w * 0.5f - 0.1f, z - d * 0.5f, 0.2f, d));
        var trough = Models.Make("Trough", Models.Trough, Mats.Toon, content);
        trough.transform.position = new Vector3(x - 1.2f, 0, z - 1.5f);
        Place(trough.transform);
        var stand = Models.Make("MilkStand", Models.MilkStand, Mats.Toon, content);
        Vector3 sp = new Vector3(x + 2.0f, 0, z + 3.1f);
        stand.transform.position = sp;
        stand.transform.localScale = new Vector3(1.5f, 1, 1.2f);
        var slots = new Vector3[10];
        for (int i = 0; i < 10; i++) slots[i] = sp + new Vector3((i % 5 - 2f) * 0.27f, 0.12f, (i / 5 - 0.5f) * 0.3f);
        var prod = Producer.Create(content, Item.Milk, 0f, sp, slots, 10);
        producers.Add(prod);
        Vector3 mp = new Vector3(x + 3.7f, 0, z + 3.0f);
        cowPen = CowPen.Create(content, new Vector3(x, 0, z - 0.4f), prod, new Vector3(x - 2.7f, 0, z + 3.1f), mp);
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
