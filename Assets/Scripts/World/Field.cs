using UnityEngine;

/// <summary>
/// A tilled plot. Each cell goes Empty -> Dry (seeded, waiting for water) -> Growing -> Ripe.
/// Nothing happens on its own: the player (or a worker) has to plant, water and cut.
/// </summary>
public class Field : MonoBehaviour
{
    public const int Empty = 0, Dry = 1, Growing = 2, Ripe = 3;

    public class Cell
    {
        public Vector3 pos;
        public int state;
        public float t, cool, pop, baseScale;
        public int stage = -1;
        public Transform plant, soil;
        public MeshFilter mf, soilMf;
        public Object reservedBy;
    }

    public Item crop;
    public Vector3 center;
    public float w, h, cell = 0.8f;
    public Cell[] cells;
    public int ripe, empty, growing, dry;
    float growTime, size = 1f;

    public static Field Create(Transform parent, Item crop, Rect area)
    {
        var go = new GameObject("Field_" + crop);
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<Field>();
        f.crop = crop;
        f.w = area.width; f.h = area.height;
        f.center = new Vector3(area.center.x, 0, area.center.y);
        go.transform.position = f.center;
        f.growTime = Balance.GrowTime[Mathf.Max(0, Balance.CropIndex(crop))];
        f.size = crop == Item.Carrot ? 1.45f : crop == Item.Corn ? 1.25f : crop == Item.Strawberry ? 1.25f : crop == Item.Pineapple ? 1.2f : crop == Item.Watermelon ? 1.5f : crop == Item.SugarBeet ? 1.35f : 1.3f;

        float cell = (crop == Item.Pineapple || crop == Item.Watermelon || crop == Item.SugarBeet || crop == Item.Cotton) ? 0.9f : 0.8f;
        f.cell = cell;
        int nx = Mathf.Max(1, Mathf.FloorToInt(area.width / cell + 0.01f)), nz = Mathf.Max(1, Mathf.FloorToInt(area.height / cell + 0.01f));
        Models.Make("base", Models.FieldBase(nx * cell, nz * cell, nx, nz, cell), Mats.Toon, go.transform, false);

        f.cells = new Cell[nx * nz];
        float x0 = -(nx - 1) * cell * 0.5f, z0 = -(nz - 1) * cell * 0.5f;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                var c = new Cell { pos = f.center + new Vector3(x0 + i * cell, 0, z0 + j * cell), baseScale = Random.Range(0.9f, 1.1f) };
                var soil = Models.Make("soil", Models.Soil(false), Mats.Toon, go.transform, false);
                soil.transform.position = c.pos;
                soil.transform.localScale = new Vector3(cell / 0.8f, 1, cell / 0.8f);
                soil.SetActive(false);
                c.soil = soil.transform;
                c.soilMf = soil.GetComponent<MeshFilter>();
                var plant = Models.Make("plant", Models.Sprout, Mats.Plant, go.transform);
                plant.transform.position = c.pos + new Vector3(Random.Range(-0.05f, 0.05f), 0.08f, Random.Range(-0.05f, 0.05f));
                plant.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                plant.SetActive(false);
                c.plant = plant.transform;
                c.mf = plant.GetComponent<MeshFilter>();
                f.cells[j * nx + i] = c;
            }
        f.empty = f.cells.Length;
        return f;
    }

    public bool Contains(Vector3 p, float margin)
    {
        return Mathf.Abs(p.x - center.x) < w * 0.5f + margin && Mathf.Abs(p.z - center.z) < h * 0.5f + margin;
    }

    /// <summary>
    /// A field is worked as a whole, one step at a time: every cell is planted, then every cell is watered,
    /// then it grows, and only when everything is ripe can it be cut. After the last cut it starts over.
    /// </summary>
    public enum Phase { Plant, Water, Grow, Harvest }
    public Phase phase = Phase.Plant;

    /// <summary>The cell state that can be worked in the current phase (-1 while it grows).</summary>
    public int WorkState => phase == Phase.Plant ? Empty : phase == Phase.Water ? Dry : phase == Phase.Harvest ? Ripe : -1;

    void Recount()
    {
        int r = 0, e = 0, g = 0, d = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            int st = cells[i].state;
            if (st == Empty) e++; else if (st == Dry) d++; else if (st == Growing) g++; else r++;
        }
        ripe = r; empty = e; growing = g; dry = d;
        Phase before = phase;
        if (phase == Phase.Plant && e == 0) phase = Phase.Water;
        if (phase == Phase.Water && d == 0 && e == 0) phase = Phase.Grow;
        if (phase == Phase.Grow && r == cells.Length) phase = Phase.Harvest;
        if (phase == Phase.Harvest && r == 0) phase = Phase.Plant;
        if (phase != before && Game.I != null && Game.I.player != null && (Game.I.player.transform.position - center).sqrMagnitude < 64f)
        {
            string key = phase == Phase.Water ? "ph_planted" : phase == Phase.Grow ? "ph_watered" : phase == Phase.Harvest ? "ph_ripe" : "ph_cut";
            Fx.Float(center + Vector3.up * 1.4f, Loc.T(key), phase == Phase.Harvest ? Mats.Hex(0xFFE04A) : Color.white, 1.3f);
            Sfx.Pop(1.4f);
        }
        if (phase == Phase.Harvest && before != Phase.Harvest) Fx.Sparkle(center + Vector3.up * 0.8f, new Color(1f, 0.95f, 0.5f, 0.9f), 14, Mathf.Min(w, h) * 0.5f);
    }

    public bool Plant(Cell c)
    {
        if (phase != Phase.Plant) return false;
        if (!PlantRaw(c)) return false;
        Recount();
        return true;
    }

    bool PlantRaw(Cell c)
    {
        if (c.state != Empty || c.cool > 0) return false;
        c.state = Dry; c.t = 0; c.stage = -1; c.pop = 1f;
        c.soilMf.sharedMesh = Models.Soil(false);
        c.soil.gameObject.SetActive(true);
        Vector3 soilScale = c.soil.localScale;
        Tw.Run(0.25f, k => c.soil.localScale = new Vector3(soilScale.x * k, 1, soilScale.z * k), null, 0, Tw.OutBack, c.soil);
        c.plant.gameObject.SetActive(true);
        return true;
    }

    public bool Water(Cell c)
    {
        if (phase != Phase.Water) return false;
        if (!WaterRaw(c)) return false;
        Recount();
        return true;
    }

    bool WaterRaw(Cell c)
    {
        if (c.state != Dry) return false;
        c.state = Growing; c.t = 0; c.pop = 1f;
        c.soilMf.sharedMesh = Models.Soil(true);
        return true;
    }

    public bool Harvest(Cell c)
    {
        if (phase != Phase.Harvest || c.state != Ripe) return false;
        c.state = Empty; c.cool = 0.4f; c.t = 0; c.stage = -1;
        c.plant.gameObject.SetActive(false);
        c.soil.gameObject.SetActive(false);
        Recount();
        return true;
    }

    /// <summary>Instantly ripens everything (used by the screenshot bot).</summary>
    public void ForceRipe()
    {
        foreach (var c in cells)
        {
            if (c.state == Empty) { c.cool = 0; PlantRaw(c); }
            if (c.state == Dry) WaterRaw(c);
            c.state = Ripe; c.t = 1f;
        }
        phase = Phase.Harvest;
        Recount();
    }

    public Cell Nearest(Vector3 p, int state, Object worker)
    {
        Cell best = null; float bd = float.MaxValue;
        for (int i = 0; i < cells.Length; i++)
        {
            Cell c = cells[i];
            if (state != WorkState) break;
            if (c.state != state || (state == Empty && c.cool > 0)) continue;
            if (c.reservedBy != null && c.reservedBy != worker) continue;
            float d = (c.pos - p).sqrMagnitude;
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool rain = Game.I != null && Game.I.raining;
        bool changed = false;
        int r = 0, e = 0, g = 0, d = 0;
        for (int i = 0; i < cells.Length; i++)
        {
            Cell c = cells[i];
            if (c.cool > 0) c.cool -= dt;
            if (c.pop > 0) c.pop = Mathf.Max(0, c.pop - dt * 3.5f);
            if (c.state == Empty) { e++; continue; }
            if (c.state == Dry) { d++; if (rain && phase == Phase.Water && Random.value < dt * 1.5f) { WaterRaw(c); changed = true; Fx.Water(c.pos, 2); } }
            else if (c.state == Growing)
            {
                g++;
                c.t += dt / growTime * (rain ? 2f : 1f);
                if (c.t >= 1f) { c.state = Ripe; c.t = 1f; changed = true; }
            }
            else r++;

            int stage = c.state == Ripe ? 2 : (c.state == Dry || c.t < 0.3f ? 0 : 1);
            if (stage != c.stage)
            {
                c.stage = stage;
                c.mf.sharedMesh = stage == 0 ? Models.Sprout : Models.Crop(crop, stage == 2);
                c.pop = 1f;
                if (stage == 2) Fx.Sparkle(c.pos + Vector3.up * 0.6f, new Color(1f, 0.95f, 0.5f, 0.9f), 2, 0.25f);
            }
            float s = c.state == Dry ? 0.75f : stage == 0 ? Mathf.Lerp(0.75f, 1.5f, c.t / 0.3f) : (stage == 1 ? Mathf.Lerp(0.38f, 1f, (c.t - 0.3f) / 0.7f) : 1f);
            float pp = Mathf.Sin(c.pop * Mathf.PI) * 0.3f;
            s *= c.baseScale * (stage == 0 ? 1f : size);
            c.plant.localScale = new Vector3(s * (1 + pp), s * (1 - pp * 0.5f), s * (1 + pp));
        }
        if (changed) Recount();
    }
}
