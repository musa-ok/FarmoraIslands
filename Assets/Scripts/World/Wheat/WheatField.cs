using System.Collections.Generic;
using UnityEngine;

/// <summary>Big wheat field. It grows back on its own and can only be harvested by the tractor.</summary>
public class WheatField : MonoBehaviour
{
    public const float GrowTime = Balance.WheatGrowTime, Cell = Balance.WheatCell;
    public const int MaxLvl = Balance.WheatFieldMaxLevel;
    public static int Rows => Balance.WheatRows(Save.D.wheatLvl);       // the field spans the island; each purchase adds land and two rows to the south
    public static int ExpandCost => Balance.WheatExpandCost[Mathf.Clamp(Save.D.wheatLvl, 0, Balance.WheatExpandCost.Length - 1)];
    public Rect area;
    Vector3[] pos; float[] t; Transform[] plants; MeshFilter[] mf; bool[] gold;
    public int ripe;
    int nx, nz, rows;
    bool On(int i) { return i / nx >= nz - rows; }
    Transform ground; Material soil;

    public static WheatField Create(Transform parent, Rect area)
    {
        var go = new GameObject("WheatField");
        go.transform.SetParent(parent, false);
        var f = go.AddComponent<WheatField>();
        f.area = area;
        Vector3 center = new Vector3(area.center.x, 0, area.center.y);
        go.transform.position = center;
        int nx = Mathf.FloorToInt(area.width / Cell + 0.01f), nz = Mathf.FloorToInt(area.height / Cell + 0.01f);
        f.nx = nx; f.nz = nz;
        // darker soil than the other fields so the golden wheat stands out
        f.soil = new Material(Mats.ToonSh);
        f.soil.SetColor("_Tint", Mats.Hex(0xB07A52));
        int n = nx * nz;
        f.pos = new Vector3[n]; f.t = new float[n]; f.plants = new Transform[n]; f.mf = new MeshFilter[n]; f.gold = new bool[n];
        float x0 = -(nx - 1) * Cell * 0.5f, z0 = -(nz - 1) * Cell * 0.5f;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int k = j * nx + i;
                f.pos[k] = center + new Vector3(x0 + i * Cell, 0, z0 + j * Cell);
                var p = Models.Make("wheat", Models.WheatPlant(false), Mats.Plant, go.transform, false);
                p.transform.position = f.pos[k] + new Vector3(Random.Range(-0.08f, 0.08f), 0.03f, Random.Range(-0.08f, 0.08f));
                p.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
                f.plants[k] = p.transform; f.mf[k] = p.GetComponent<MeshFilter>();
                f.t[k] = Random.Range(0.3f, 0.9f);
            }
        f.SetLevel(false);
        return f;
    }

    /// <summary>Shows as many rows as have been bought (counted from the north edge) and rebuilds the tilled ground under them.</summary>
    public void SetLevel(bool fx)
    {
        rows = Mathf.Min(nz, Rows);
        if (ground != null) Destroy(ground.gameObject);
        ground = Models.Make("base", Models.FieldBase(nx * Cell, rows * Cell, nx, rows, Cell), soil, transform, false).transform;
        ground.position = new Vector3(area.center.x, 0, area.yMax - rows * Cell * 0.5f);
        for (int i = 0; i < plants.Length; i++)
        {
            bool on = On(i);
            if (plants[i].gameObject.activeSelf != on) { plants[i].gameObject.SetActive(on); if (on) t[i] = 0.05f; }
        }
        if (fx) { Fx.Confetti(ground.position + Vector3.up, 30); Sfx.Unlock(); }
    }

    public void ForceRipe() { for (int i = 0; i < t.Length; i++) t[i] = 1f; }

    /// <summary>Cuts up to max ripe plants within r of p; returns how many.</summary>
    public int Harvest(Vector3 p, float r, int max)
    {
        int n = 0;
        for (int i = 0; i < pos.Length && n < max; i++)
        {
            if (t[i] < 1f || !On(i)) continue;
            float dx = pos[i].x - p.x, dz = pos[i].z - p.z;
            if (dx * dx + dz * dz > r * r) continue;
            t[i] = 0; gold[i] = false;
            mf[i].sharedMesh = Models.WheatPlant(false);
            Fx.Bits(pos[i] + Vector3.up * 0.4f, Mats.Hex(0xF7CE46), 3, 2.2f, 0.09f);
            n++;
        }
        return n;
    }

    void Update()
    {
        float dt = Time.deltaTime * (Game.I != null && Game.I.raining ? 2f : 1f);
        int r = 0;
        for (int i = 0; i < t.Length; i++)
        {
            if (!On(i)) continue;
            if (t[i] < 1f)
            {
                t[i] = Mathf.Min(1f, t[i] + dt / GrowTime);
                if (t[i] >= 1f && !gold[i]) { gold[i] = true; mf[i].sharedMesh = Models.WheatPlant(true); }
            }
            else { r++; if (!gold[i]) { gold[i] = true; mf[i].sharedMesh = Models.WheatPlant(true); } }
            float s = Mathf.Lerp(0.3f, 1.6f, t[i]);
            plants[i].localScale = new Vector3(s, s, s);
        }
        ripe = r;
    }
}
