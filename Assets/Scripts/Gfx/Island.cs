using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The land grid: which cells are island, which are walkable, the terrain meshes built from it,
/// the signed-distance map the ground/water shaders read, and grid path finding for NPCs.
/// </summary>
public class Island
{
    public const int X0 = -20, Z0 = -16, W = 84, H = 88, PPC = 4;       // (H was 60: the sea to the north, out to the lighthouse, is part of the map now)
    const float R = 0.45f;                      // corner radius of the coastline
    static readonly float[] Off = { 0f, 0.12f, 0.27f };
    static readonly float[] YTop = { 0f, -0.1f, -0.38f };
    static readonly float[] YBot = { -0.1f, -0.38f, -0.95f };
    /// <summary>Ground colours of one plot: walkable top, grass edge, soil band, beach band.</summary>
    public struct Biome
    {
        public uint top, side, soil, sand;
        public Biome(uint top, uint side, uint soil, uint sand = 0xF7E7B8) { this.top = top; this.side = side; this.soil = soil; this.sand = sand; }
    }
    public static readonly Biome Meadow = new Biome(0x7ED957, 0x62BF45, 0xB9783F);
    public static readonly Biome Beach = new Biome(0xF6E2A8, 0xE8CE8A, 0xDDBB78);
    public static readonly Biome Blossom = new Biome(0xA9E88F, 0x8AD070, 0xC98A6A);
    public static readonly Biome Autumn = new Biome(0xF0B347, 0xD9952E, 0xA8683A);
    public static readonly Biome Jungle = new Biome(0x4FB86A, 0x3E9C56, 0x8A5A34);
    public static readonly Biome Tropic = new Biome(0xA6E86A, 0x8DD653, 0xD9B56E);       // lush, sunlit green over sandy banks
    public static readonly Biome Rock = new Biome(0xC2BDB0, 0xA8A396, 0x7E786C, 0xD6D1C4);
    public static readonly Biome Clay = new Biome(0xE8A070, 0xD08655, 0xB56A40);
    public static readonly Biome Heath = new Biome(0xC6B6F6, 0xA797E0, 0x8A7ACB);
    public static readonly Biome Moss = new Biome(0x6FD9B5, 0x54BF9B, 0x3E9C8A);
    public static readonly Biome Snow = new Biome(0xF4F8FF, 0xDCE6F5, 0xB9C9E0, 0xE6EEFA);
    public static readonly Biome Clover = new Biome(0x5FCB6A, 0x49B055, 0x9A6A3F);
    public static readonly Biome Mint = new Biome(0xB6F0CF, 0x95D9B2, 0x6FB89A);
    public static readonly Biome Savanna = new Biome(0xDCCB6A, 0xC2B052, 0x9A7B3F);
    public static readonly Biome Honey = new Biome(0xF4D873, 0xDDB94F, 0xB5803A);
    public static readonly Biome Volcanic = new Biome(0x8A8F9C, 0x6F7482, 0xE8552B, 0x4A4F5C);
    public const float WaterY = -0.6f;

    public readonly bool[,] land = new bool[W, H];
    public readonly bool[,] walk = new bool[W, H];
    public readonly bool[,] blocked = new bool[W, H];
    public readonly List<Vector4> paths = new List<Vector4>();   // segment ax, az, bx, bz
    public const float PathHalf = 0.44f;

    public Texture2D map;
    Color32[] px;

    public bool Land(int x, int z)
    {
        x -= X0; z -= Z0;
        return x >= 0 && z >= 0 && x < W && z < H && land[x, z];
    }

    public bool Walk(int x, int z)
    {
        x -= X0; z -= Z0;
        return x >= 0 && z >= 0 && x < W && z < H && walk[x, z];
    }

    public bool WalkAt(float x, float z) { return Walk(Mathf.FloorToInt(x), Mathf.FloorToInt(z)); }

    /// <summary>True when a disc of radius m around the point is entirely on walkable ground.</summary>
    public bool CanStand(float x, float z, float m = 0.28f)
    {
        float d = m * 0.7071f;
        return WalkAt(x + m, z) && WalkAt(x - m, z) && WalkAt(x, z + m) && WalkAt(x, z - m) && WalkAt(x + d, z + d) && WalkAt(x - d, z + d) && WalkAt(x + d, z - d) && WalkAt(x - d, z - d);
    }

    public void AddLand(RectInt r)
    {
        for (int x = r.xMin; x < r.xMax; x++)
            for (int z = r.yMin; z < r.yMax; z++) { land[x - X0, z - Z0] = true; walk[x - X0, z - Z0] = true; }
    }

    /// <summary>Carves a water cell out of the land (lakes).</summary>
    public void RemoveLand(int x, int z) { land[x - X0, z - Z0] = false; walk[x - X0, z - Z0] = false; }

    public void AddWalk(RectInt r)
    {
        for (int x = r.xMin; x < r.xMax; x++)
            for (int z = r.yMin; z < r.yMax; z++) walk[x - X0, z - Z0] = true;
    }

    public void Block(Vector3 ctr, float radius)
    {
        int x0 = Mathf.FloorToInt(ctr.x - radius), x1 = Mathf.FloorToInt(ctr.x + radius), z0 = Mathf.FloorToInt(ctr.z - radius), z1 = Mathf.FloorToInt(ctr.z + radius);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                float dx = Mathf.Clamp(ctr.x, x, x + 1) - ctr.x, dz = Mathf.Clamp(ctr.z, z, z + 1) - ctr.z;
                bool centreIn = Mathf.Abs(x + 0.5f - ctr.x) < radius && Mathf.Abs(z + 0.5f - ctr.z) < radius;
                if (centreIn && dx * dx + dz * dz < radius * radius && x - X0 >= 0 && z - Z0 >= 0 && x - X0 < W && z - Z0 < H) blocked[x - X0, z - Z0] = true;
            }
    }

    // ================================================================== terrain mesh
    static readonly Vector2Int[] Dir = { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0) };   // S, E, N, W

    /// <summary>Builds the terrain for one plot. Neighbouring plots share the grid, so no inner walls appear.</summary>
    public Mesh BuildChunk(RectInt r, Biome biome)
    {
        var b = new MeshB();
        Color32 grass = MeshB.H(biome.top);
        uint[] Cols = { biome.side, biome.soil, biome.sand };
        for (int x = r.xMin; x < r.xMax; x++)
            for (int z = r.yMin; z < r.yMax; z++)
            {
                if (!Land(x, z)) continue;
                bool[] open = { !Land(x, z - 1), !Land(x + 1, z), !Land(x, z + 1), !Land(x - 1, z) };
                // corner i sits between side (i+3)%4 and side i, starting at the south-west corner
                Vector3[] corner = { new Vector3(x, 0, z), new Vector3(x + 1, 0, z), new Vector3(x + 1, 0, z + 1), new Vector3(x, 0, z + 1) };
                bool[] round = new bool[4];
                for (int i = 0; i < 4; i++) round[i] = open[i] && open[(i + 3) % 4];

                // ---- top face
                b.C(grass); b.tag = new Vector2(1, 0);
                Vector3 ctr = new Vector3(x + 0.5f, 0, z + 0.5f);
                int c0 = AddV(b, ctr, Vector3.up), first = b.Count, cnt = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (!round[i]) { AddV(b, corner[i], Vector3.up); cnt++; continue; }
                    Vector3 ac = ArcCentre(corner[i], ctr);
                    float a0 = ArcStart(i);
                    for (int k = 0; k <= 5; k++)
                    {
                        float a = (a0 + k * 18f) * Mathf.Deg2Rad;
                        AddV(b, ac + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R, Vector3.up); cnt++;
                    }
                }
                for (int i = 0; i < cnt; i++) { b.t.Add(c0); b.t.Add(first + (i + 1) % cnt); b.t.Add(first + i); }
                b.tag = Vector2.zero;

                // ---- skirt
                for (int s = 0; s < 4; s++)
                {
                    if (!open[s]) continue;
                    Vector3 p0 = corner[s], p1 = corner[(s + 1) % 4];
                    Vector3 along = (p1 - p0).normalized;
                    Vector3 nrm = new Vector3(Dir[s].x, 0, Dir[s].y);
                    for (int k = 0; k < 3; k++)
                    {
                        float e = Off[k], ep = k > 0 ? Off[k - 1] : 0f;
                        float t0o = End(x, z, s, false, round[s], e), t1o = End(x, z, s, true, round[(s + 1) % 4], e);
                        float t0i = End(x, z, s, false, round[s], ep), t1i = End(x, z, s, true, round[(s + 1) % 4], ep);
                        Vector3 a = p0 + along * t0o + nrm * e, c = p1 - along * t1o + nrm * e;
                        b.C(Cols[k]);
                        if (k > 0)
                        {
                            Vector3 ai = p0 + along * t0i + nrm * ep, ci = p1 - along * t1i + nrm * ep;
                            QuadUp(b, ai, ci, c, a, YTop[k]);
                        }
                        Wall(b, a, c, nrm, YTop[k], YBot[k]);
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    if (!round[i]) continue;
                    Vector3 ac = ArcCentre(corner[i], ctr);
                    float a0 = ArcStart(i);
                    for (int k = 0; k < 3; k++)
                    {
                        float e = Off[k], ep = k > 0 ? Off[k - 1] : 0f;
                        b.C(Cols[k]);
                        for (int q = 0; q < 5; q++)
                        {
                            float aa = (a0 + q * 18f) * Mathf.Deg2Rad, ab = (a0 + (q + 1) * 18f) * Mathf.Deg2Rad;
                            Vector3 da = new Vector3(Mathf.Cos(aa), 0, Mathf.Sin(aa)), db = new Vector3(Mathf.Cos(ab), 0, Mathf.Sin(ab));
                            if (k > 0) QuadUp(b, ac + da * (R + ep), ac + db * (R + ep), ac + db * (R + e), ac + da * (R + e), YTop[k]);
                            int v0 = AddV(b, ac + da * (R + e) + Vector3.up * YTop[k], da), v1 = AddV(b, ac + db * (R + e) + Vector3.up * YTop[k], db);
                            int v2 = AddV(b, ac + db * (R + e) + Vector3.up * YBot[k], db), v3 = AddV(b, ac + da * (R + e) + Vector3.up * YBot[k], da);
                            Fix(b, v0, v1, v2); Fix(b, v0, v2, v3);
                        }
                    }
                }
            }
        return b.ToMesh("chunk");
    }

    static Vector3 ArcCentre(Vector3 corner, Vector3 cellCentre)
    {
        return corner + new Vector3(Mathf.Sign(cellCentre.x - corner.x), 0, Mathf.Sign(cellCentre.z - corner.z)) * R;
    }

    // Corner order SW, SE, NE, NW walked counter-clockwise (seen from above), so arcs sweep +90 degrees.
    static float ArcStart(int corner) { return 180f + corner * 90f; }

    // How far a side must be trimmed at one end: R at rounded corners, the layer offset at inner corners.
    float End(int x, int z, int s, bool atEnd, bool rounded, float e)
    {
        if (rounded) return R;
        Vector2Int along = atEnd ? Dir[(s + 1) % 4] : Dir[(s + 3) % 4];
        // side s runs from corner s to corner s+1, i.e. along Dir[(s+1)%4]
        Vector2Int n = Dir[s];
        if (Land(x + along.x + n.x, z + along.y + n.y)) return e;   // inner (concave) corner
        return 0f;
    }

    static int AddV(MeshB b, Vector3 p, Vector3 n)
    {
        b.v.Add(p); b.n.Add(n); b.c.Add(b.col); b.uv.Add(b.tag);
        return b.v.Count - 1;
    }

    static void Fix(MeshB b, int a, int c, int d)
    {
        Vector3 cr = Vector3.Cross(b.v[c] - b.v[a], b.v[d] - b.v[a]);
        if (Vector3.Dot(cr, b.n[a] + b.n[c] + b.n[d]) < 0) { b.t.Add(a); b.t.Add(d); b.t.Add(c); }
        else { b.t.Add(a); b.t.Add(c); b.t.Add(d); }
    }

    static void QuadUp(MeshB b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float y)
    {
        Vector3 up = Vector3.up * y;
        int a = AddV(b, p0 + up, Vector3.up), c = AddV(b, p1 + up, Vector3.up), d = AddV(b, p2 + up, Vector3.up), e = AddV(b, p3 + up, Vector3.up);
        Fix(b, a, c, d); Fix(b, a, d, e);
    }

    static void Wall(MeshB b, Vector3 p0, Vector3 p1, Vector3 nrm, float yTop, float yBot)
    {
        int a = AddV(b, p0 + Vector3.up * yTop, nrm), c = AddV(b, p1 + Vector3.up * yTop, nrm), d = AddV(b, p1 + Vector3.up * yBot, nrm), e = AddV(b, p0 + Vector3.up * yBot, nrm);
        Fix(b, a, c, d); Fix(b, a, d, e);
    }

    // ================================================================== shader map
    /// <summary>R = signed distance to the coast (0.5 = shoreline, 1/4 cell per 1/8), G = signed distance to paths.</summary>
    public void RebuildMap()
    {
        int tw = W * PPC, th = H * PPC;
        if (map == null)
        {
            map = new Texture2D(tw, th, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "FarmMap" };
            px = new Color32[tw * th];
            Shader.SetGlobalTexture("_FarmMap", map);
            Shader.SetGlobalVector("_FarmMapRect", new Vector4(X0, Z0, 1f / W, 1f / H));
        }
        for (int ty = 0; ty < th; ty++)
            for (int tx = 0; tx < tw; tx++)
            {
                float wx = X0 + (tx + 0.5f) / PPC, wz = Z0 + (ty + 0.5f) / PPC;
                int cx = Mathf.FloorToInt(wx), cz = Mathf.FloorToInt(wz);
                float sd;
                bool inLand = Land(cx, cz) && CellSd(cx, cz, wx, wz) <= 0f;
                if (inLand)
                {
                    float best = 2f;
                    for (int dz = -2; dz <= 2; dz++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            if (Land(cx + dx, cz + dz)) continue;
                            float ex = Mathf.Max(Mathf.Max(cx + dx - wx, wx - (cx + dx + 1)), 0f), ez = Mathf.Max(Mathf.Max(cz + dz - wz, wz - (cz + dz + 1)), 0f);
                            best = Mathf.Min(best, Mathf.Sqrt(ex * ex + ez * ez));
                        }
                    best = Mathf.Min(best, -CellSd(cx, cz, wx, wz, true));
                    sd = best;
                }
                else
                {
                    float best = 2f;
                    for (int dz = -3; dz <= 3; dz++)
                        for (int dx = -3; dx <= 3; dx++)
                            if (Land(cx + dx, cz + dz)) best = Mathf.Min(best, CellSd(cx + dx, cz + dz, wx, wz));
                    sd = -Mathf.Max(best, 0f);
                }
                float pd = 9f;
                for (int i = 0; i < paths.Count; i++)
                {
                    Vector4 s = paths[i];
                    float abx = s.z - s.x, abz = s.w - s.y, apx = wx - s.x, apz = wz - s.y;
                    float t = Mathf.Clamp01((apx * abx + apz * abz) / Mathf.Max(1e-5f, abx * abx + abz * abz));
                    float ddx = apx - abx * t, ddz = apz - abz * t;
                    pd = Mathf.Min(pd, Mathf.Sqrt(ddx * ddx + ddz * ddz));
                }
                // never let a path run closer than a hand's width to the coast
                float pv = Mathf.Min(PathHalf - pd, sd - 0.3f);
                px[ty * tw + tx] = new Color32(
                    (byte)(Mathf.Clamp01(0.5f + sd * 0.25f) * 255f),
                    (byte)(Mathf.Clamp01(0.5f + pv) * 255f), 0, 255);
            }
        map.SetPixels32(px);
        map.Apply(false, false);
    }

    /// <summary>Signed distance from a point to one land cell, with its coastline corners rounded.</summary>
    float CellSd(int cx, int cz, float wx, float wz, bool arcOnly = false)
    {
        float lx = wx - (cx + 0.5f), lz = wz - (cz + 0.5f);
        int sx = lx >= 0 ? 1 : -1, sz = lz >= 0 ? 1 : -1;
        bool rounded = !Land(cx + sx, cz) && !Land(cx, cz + sz);
        float ax = Mathf.Abs(lx), az = Mathf.Abs(lz);
        if (rounded)
        {
            float qx = ax - (0.5f - R), qz = az - (0.5f - R);
            if (arcOnly) return (qx > 0 && qz > 0) ? Mathf.Sqrt(qx * qx + qz * qz) - R : -2f;
            float ox = Mathf.Max(qx, 0), oz = Mathf.Max(qz, 0);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(qx, qz), 0f) - R;
        }
        if (arcOnly) return -2f;
        float dx = ax - 0.5f, dz = az - 0.5f;
        float mx = Mathf.Max(dx, 0), mz = Mathf.Max(dz, 0);
        return Mathf.Sqrt(mx * mx + mz * mz) + Mathf.Min(Mathf.Max(dx, dz), 0f);
    }

    // ================================================================== path finding
    bool Free(int gx, int gz) { return gx >= 0 && gz >= 0 && gx < W && gz < H && walk[gx, gz] && !blocked[gx, gz]; }

    public bool LineClear(Vector3 a, Vector3 b)
    {
        float len = Vector3.Distance(a, b);
        int steps = Mathf.CeilToInt(len / 0.3f);
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, steps == 0 ? 0 : i / (float)steps);
            if (!CanStand(p.x, p.z, 0.2f)) return false;
            if (!Free(Mathf.FloorToInt(p.x) - X0, Mathf.FloorToInt(p.z) - Z0)) return false;
        }
        return true;
    }

    readonly int[] came = new int[W * H];
    readonly float[] cost = new float[W * H];
    readonly List<int> open = new List<int>();

    /// <summary>A* over the cell grid followed by line-of-sight smoothing. Returns false when unreachable.</summary>
    public bool FindPath(Vector3 from, Vector3 to, List<Vector3> result)
    {
        result.Clear();
        if (LineClear(from, to)) { result.Add(to); return true; }
        int sx = Mathf.FloorToInt(from.x) - X0, sz = Mathf.FloorToInt(from.z) - Z0, ex = Mathf.FloorToInt(to.x) - X0, ez = Mathf.FloorToInt(to.z) - Z0;
        if (sx < 0 || sz < 0 || sx >= W || sz >= H || ex < 0 || ez < 0 || ex >= W || ez >= H) return false;
        for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; came[i] = -1; }
        int start = sz * W + sx, goal = ez * W + ex;
        cost[start] = 0; open.Clear(); open.Add(start);
        bool found = false;
        while (open.Count > 0)
        {
            int bi = 0; float bf = float.MaxValue;
            for (int i = 0; i < open.Count; i++)
            {
                int n = open[i];
                float f = cost[n] + Mathf.Abs(n % W - ex) + Mathf.Abs(n / W - ez);
                if (f < bf) { bf = f; bi = i; }
            }
            int cur = open[bi];
            open[bi] = open[open.Count - 1]; open.RemoveAt(open.Count - 1);
            if (cur == goal) { found = true; break; }
            int cx = cur % W, cz = cur / W;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx, nz = cz + dz;
                    bool isGoal = nx == ex && nz == ez;
                    if (!isGoal && !Free(nx, nz)) continue;
                    if (isGoal && (nx < 0 || nz < 0 || nx >= W || nz >= H || !walk[nx, nz])) continue;
                    if (dx != 0 && dz != 0 && (!Free(cx + dx, cz) || !Free(cx, cz + dz))) continue;
                    float nc = cost[cur] + (dx != 0 && dz != 0 ? 1.4142f : 1f);
                    int ni = nz * W + nx;
                    if (nc < cost[ni])
                    {
                        if (cost[ni] == float.MaxValue) open.Add(ni);
                        cost[ni] = nc; came[ni] = cur;
                    }
                }
        }
        if (!found) return false;
        var raw = new List<Vector3> { to };
        for (int n = came[goal]; n != -1 && n != start; n = came[n]) raw.Add(new Vector3(n % W + X0 + 0.5f, 0, n / W + Z0 + 0.5f));
        raw.Reverse();
        Vector3 at = from;
        int idx = 0;
        while (idx < raw.Count)
        {
            int far = idx;
            for (int j = raw.Count - 1; j > idx; j--) if (LineClear(at, raw[j])) { far = j; break; }
            result.Add(raw[far]);
            at = raw[far];
            idx = far + 1;
        }
        return true;
    }
}
