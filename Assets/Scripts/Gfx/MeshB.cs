using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiny procedural mesh builder. Every model in the game is assembled from these primitives.
/// Vertex colour rgb = albedo (sRGB), alpha = wind/bend weight, uv = free tag channel.
/// </summary>
public class MeshB
{
    public readonly List<Vector3> v = new List<Vector3>();
    public readonly List<Vector3> n = new List<Vector3>();
    public readonly List<Color32> c = new List<Color32>();
    public readonly List<Vector2> uv = new List<Vector2>();
    public readonly List<int> t = new List<int>();

    public Matrix4x4 m = Matrix4x4.identity;
    Matrix4x4 nm = Matrix4x4.identity;
    readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
    public Color32 col = new Color32(255, 255, 255, 0);
    public Vector2 tag;

    public int Count => v.Count;

    public static Color32 H(uint rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0);
    }

    public MeshB C(uint rgb) { col = H(rgb); return this; }
    public MeshB C(Color32 k) { k.a = 0; col = k; return this; }

    public void Push(Matrix4x4 local) { stack.Push(m); m = m * local; nm = m.inverse.transpose; }
    public void Push(Vector3 pos) { Push(Matrix4x4.Translate(pos)); }
    public void Push(Vector3 pos, Vector3 euler) { Push(Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one)); }
    public void Push(Vector3 pos, Vector3 euler, Vector3 scale) { Push(Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale)); }
    public void Pop() { m = stack.Pop(); nm = m.inverse.transpose; }

    int V(Vector3 p, Vector3 nr)
    {
        v.Add(m.MultiplyPoint3x4(p));
        Vector3 w = nm.MultiplyVector(nr);
        float l = w.magnitude;
        n.Add(l > 1e-6f ? w / l : Vector3.up);
        c.Add(col);
        uv.Add(tag);
        return v.Count - 1;
    }

    // Winding is fixed automatically from the vertex normals, so primitives never need to care.
    void Tri(int a, int b, int d)
    {
        Vector3 cr = Vector3.Cross(v[b] - v[a], v[d] - v[a]);
        if (Vector3.Dot(cr, n[a] + n[b] + n[d]) < 0f) { t.Add(a); t.Add(d); t.Add(b); }
        else { t.Add(a); t.Add(b); t.Add(d); }
    }

    void Quad(int a, int b, int d, int e) { Tri(a, b, d); Tri(a, d, e); }

    // ------------------------------------------------------------------ boxes
    void Face(Vector3 ctr, Vector3 u, Vector3 w, Vector3 nr)
    {
        Quad(V(ctr - u - w, nr), V(ctr + u - w, nr), V(ctr + u + w, nr), V(ctr - u + w, nr));
    }

    public void Box(Vector3 ctr, Vector3 size)
    {
        Vector3 h = size * 0.5f;
        Face(ctr + new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), Vector3.right);
        Face(ctr - new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), Vector3.left);
        Face(ctr + new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), Vector3.up);
        Face(ctr - new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), Vector3.down);
        Face(ctr + new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), Vector3.forward);
        Face(ctr - new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), Vector3.back);
    }

    static readonly List<float> ca = new List<float>(), cb = new List<float>();

    static void Coords(List<float> l, float hh, float r, int k)
    {
        l.Clear();
        float inner = hh - r;
        for (int i = k; i >= 1; i--) l.Add(-inner - r * Mathf.Tan(Mathf.PI * 0.25f * i / k));
        l.Add(-inner);
        if (inner > 1e-5f) l.Add(inner);
        for (int i = 1; i <= k; i++) l.Add(inner + r * Mathf.Tan(Mathf.PI * 0.25f * i / k));
    }

    /// <summary>Box with smoothly rounded edges and corners.</summary>
    public void RBox(Vector3 ctr, Vector3 size, float r, int k = 2)
    {
        Vector3 h = size * 0.5f;
        r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
        if (r < 1e-4f) { Box(ctr, size); return; }
        Vector3 lim = h - new Vector3(r, r, r);
        for (int a = 0; a < 3; a++)
        {
            int b = (a + 1) % 3, d = (a + 2) % 3;
            Coords(ca, h[b], r, k);
            Coords(cb, h[d], r, k);
            for (int s = -1; s <= 1; s += 2)
            {
                int start = v.Count;
                for (int j = 0; j < cb.Count; j++)
                    for (int i = 0; i < ca.Count; i++)
                    {
                        Vector3 p = Vector3.zero;
                        p[a] = s * h[a]; p[b] = ca[i]; p[d] = cb[j];
                        Vector3 inner = new Vector3(Mathf.Clamp(p.x, -lim.x, lim.x), Mathf.Clamp(p.y, -lim.y, lim.y), Mathf.Clamp(p.z, -lim.z, lim.z));
                        Vector3 nr = (p - inner).normalized;
                        V(ctr + inner + nr * r, nr);
                    }
                int w = ca.Count;
                for (int j = 0; j < cb.Count - 1; j++)
                    for (int i = 0; i < w - 1; i++)
                    {
                        int q = start + j * w + i;
                        Quad(q, q + 1, q + w + 1, q + w);
                    }
            }
        }
    }

    // ------------------------------------------------------------------ round things
    /// <summary>Cylinder / cone frustum standing on baseCtr along +Y.</summary>
    public void Cyl(Vector3 baseCtr, float r0, float r1, float hgt, int seg = 12, bool capTop = true, bool capBottom = false, bool smooth = true)
    {
        float slope = (r0 - r1) / Mathf.Max(hgt, 1e-5f);
        if (smooth)
        {
            int start = v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 nr = new Vector3(d.x, slope, d.z);
                V(baseCtr + d * r0, nr);
                V(baseCtr + d * r1 + Vector3.up * hgt, nr);
            }
            for (int i = 0; i < seg; i++)
            {
                int q = start + i * 2;
                if (r1 > 1e-5f) Quad(q, q + 1, q + 3, q + 2); else Tri(q, q + 1, q + 2);
            }
        }
        else
        {
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg, am = (a0 + a1) * 0.5f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 nr = new Vector3(Mathf.Cos(am), slope, Mathf.Sin(am));
                int a = V(baseCtr + d0 * r0, nr), b = V(baseCtr + d0 * r1 + Vector3.up * hgt, nr);
                int d = V(baseCtr + d1 * r1 + Vector3.up * hgt, nr), e = V(baseCtr + d1 * r0, nr);
                if (r1 > 1e-5f) Quad(a, b, d, e); else Tri(a, b, e);
            }
        }
        if (capTop && r1 > 1e-5f) Disc(baseCtr + Vector3.up * hgt, r1, seg, Vector3.up);
        if (capBottom && r0 > 1e-5f) Disc(baseCtr, r0, seg, Vector3.down);
    }

    public void Disc(Vector3 ctr, float r, int seg = 16, Vector3? normal = null)
    {
        Vector3 nr = normal ?? Vector3.up;
        int c0 = V(ctr, nr);
        int start = v.Count;
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            V(ctr + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, nr);
        }
        for (int i = 0; i < seg; i++) Tri(c0, start + i, start + i + 1);
    }

    /// <summary>Flat ring on the XZ plane (r0 inner, r1 outer).</summary>
    public void Ring(Vector3 ctr, float r0, float r1, int seg = 32)
    {
        int start = v.Count;
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            V(ctr + d * r0, Vector3.up);
            V(ctr + d * r1, Vector3.up);
        }
        for (int i = 0; i < seg; i++) { int q = start + i * 2; Quad(q, q + 1, q + 3, q + 2); }
    }

    static void RRectPoints(List<Vector3> pts, float w, float h, float r, int seg)
    {
        pts.Clear();
        r = Mathf.Min(r, Mathf.Min(w, h) * 0.5f);
        for (int corner = 0; corner < 4; corner++)
        {
            float sx = (corner == 0 || corner == 3) ? 1 : -1, sz = corner < 2 ? 1 : -1;
            Vector3 cc = new Vector3(sx * (w * 0.5f - r), 0, sz * (h * 0.5f - r));
            for (int i = 0; i <= seg; i++)
            {
                float a = (corner * 90f + i * 90f / seg) * Mathf.Deg2Rad;
                pts.Add(cc + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r);
            }
        }
    }

    static readonly List<Vector3> rr0 = new List<Vector3>(), rr1 = new List<Vector3>();

    /// <summary>Flat rounded-rectangle outline on the XZ plane.</summary>
    public void RRectRing(Vector3 ctr, float w, float h, float r, float thick, int seg = 6)
    {
        RRectPoints(rr0, w - thick * 2, h - thick * 2, Mathf.Max(0.01f, r - thick), seg);
        RRectPoints(rr1, w, h, r, seg);
        int start = v.Count, cnt = rr0.Count;
        for (int i = 0; i < cnt; i++) { V(ctr + rr0[i], Vector3.up); V(ctr + rr1[i], Vector3.up); }
        for (int i = 0; i < cnt; i++)
        {
            int q = start + i * 2, q2 = start + ((i + 1) % cnt) * 2;
            Quad(q, q + 1, q2 + 1, q2);
        }
    }

    /// <summary>Filled flat rounded rectangle on the XZ plane.</summary>
    public void RRect(Vector3 ctr, float w, float h, float r, int seg = 6)
    {
        RRectPoints(rr1, w, h, r, seg);
        int c0 = V(ctr, Vector3.up), start = v.Count, cnt = rr1.Count;
        for (int i = 0; i < cnt; i++) V(ctr + rr1[i], Vector3.up);
        for (int i = 0; i < cnt; i++) Tri(c0, start + i, start + (i + 1) % cnt);
    }

    /// <summary>Rounded-rectangle slab: flat top at ctr.y + height, vertical sides down to ctr.y.</summary>
    public void RRectSlab(Vector3 ctr, float w, float h, float r, float height, int seg = 6)
    {
        RRect(ctr + Vector3.up * height, w, h, r, seg);
        RRectPoints(rr1, w, h, r, seg);
        int cnt = rr1.Count;
        Vector3 r2 = new Vector3(Mathf.Min(r, Mathf.Min(w, h) * 0.5f), 0, 0);
        for (int i = 0; i < cnt; i++)
        {
            Vector3 a = rr1[i], b = rr1[(i + 1) % cnt];
            Vector3 e = b - a;
            if (e.sqrMagnitude < 1e-8f) continue;
            Vector3 nr = new Vector3(e.z, 0, -e.x);
            if (Vector3.Dot(nr, (a + b) * 0.5f) < 0) nr = -nr;
            Quad(V(ctr + a, nr), V(ctr + b, nr), V(ctr + b + Vector3.up * height, nr), V(ctr + a + Vector3.up * height, nr));
        }
    }

    public void Sphere(Vector3 ctr, Vector3 radii, int lon = 12, int lat = 8)
    {
        int start = v.Count;
        Vector3 inv = new Vector3(1f / radii.x, 1f / radii.y, 1f / radii.z);
        for (int j = 0; j <= lat; j++)
        {
            float ph = -Mathf.PI * 0.5f + j * Mathf.PI / lat;
            float cy = Mathf.Sin(ph), cr = Mathf.Cos(ph);
            for (int i = 0; i <= lon; i++)
            {
                float a = i * Mathf.PI * 2f / lon;
                Vector3 d = new Vector3(Mathf.Cos(a) * cr, cy, Mathf.Sin(a) * cr);
                V(ctr + Vector3.Scale(d, radii), Vector3.Scale(d, inv));
            }
        }
        int w = lon + 1;
        for (int j = 0; j < lat; j++)
            for (int i = 0; i < lon; i++)
            {
                int q = start + j * w + i;
                if (j == 0) Tri(q, q + w + 1, q + w);
                else if (j == lat - 1) Tri(q, q + 1, q + w);
                else Quad(q, q + 1, q + w + 1, q + w);
            }
    }

    public void Sphere(Vector3 ctr, float r, int lon = 12, int lat = 8) { Sphere(ctr, new Vector3(r, r, r), lon, lat); }

    /// <summary>Tapered capsule between two points.</summary>
    public void Capsule(Vector3 a, Vector3 b, float ra, float rb, int seg = 10, int rings = 3)
    {
        Vector3 axis = b - a;
        float len = axis.magnitude;
        Push(Matrix4x4.TRS(a, len > 1e-5f ? Quaternion.FromToRotation(Vector3.up, axis / len) : Quaternion.identity, Vector3.one));
        int start = v.Count, rows = 0;
        for (int j = 0; j <= rings; j++, rows++)
        {
            float ph = -Mathf.PI * 0.5f + j * Mathf.PI * 0.5f / rings;
            Row(ra * Mathf.Cos(ph), ra * Mathf.Sin(ph), Mathf.Sin(ph), Mathf.Cos(ph), seg);
        }
        for (int j = 0; j <= rings; j++, rows++)
        {
            float ph = j * Mathf.PI * 0.5f / rings;
            Row(rb * Mathf.Cos(ph), len + rb * Mathf.Sin(ph), Mathf.Sin(ph), Mathf.Cos(ph), seg);
        }
        int w = seg + 1;
        for (int j = 0; j < rows - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int q = start + j * w + i;
                if (j == 0) Tri(q, q + w + 1, q + w);
                else if (j == rows - 2) Tri(q, q + 1, q + w);
                else Quad(q, q + 1, q + w + 1, q + w);
            }
        Pop();
    }

    void Row(float r, float y, float ny, float nxz, int seg)
    {
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            V(d * r + Vector3.up * y, d * nxz + Vector3.up * ny);
        }
    }

    /// <summary>Torus lying on the XZ plane.</summary>
    public void Torus(Vector3 ctr, float R, float r, int seg = 18, int tube = 8)
    {
        int start = v.Count;
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            for (int j = 0; j <= tube; j++)
            {
                float b = j * Mathf.PI * 2f / tube;
                Vector3 nr = d * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                V(ctr + d * R + nr * r, nr);
            }
        }
        int w = tube + 1;
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < tube; j++)
            {
                int q = start + i * w + j;
                Quad(q, q + 1, q + w + 1, q + w);
            }
    }

    // ------------------------------------------------------------------ organic blobs
    static readonly Dictionary<int, KeyValuePair<Vector3[], int[]>> icoCache = new Dictionary<int, KeyValuePair<Vector3[], int[]>>();

    static KeyValuePair<Vector3[], int[]> Ico(int sub)
    {
        KeyValuePair<Vector3[], int[]> res;
        if (icoCache.TryGetValue(sub, out res)) return res;
        float tt = (1f + Mathf.Sqrt(5f)) * 0.5f;
        var vs = new List<Vector3>
        {
            new Vector3(-1, tt, 0), new Vector3(1, tt, 0), new Vector3(-1, -tt, 0), new Vector3(1, -tt, 0),
            new Vector3(0, -1, tt), new Vector3(0, 1, tt), new Vector3(0, -1, -tt), new Vector3(0, 1, -tt),
            new Vector3(tt, 0, -1), new Vector3(tt, 0, 1), new Vector3(-tt, 0, -1), new Vector3(-tt, 0, 1)
        };
        for (int i = 0; i < vs.Count; i++) vs[i] = vs[i].normalized;
        var ts = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        for (int s = 0; s < sub; s++)
        {
            var cache = new Dictionary<long, int>();
            var nt = new List<int>(ts.Count * 4);
            System.Func<int, int, int> mid = (a, b) =>
            {
                long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                int idx;
                if (cache.TryGetValue(key, out idx)) return idx;
                vs.Add(((vs[a] + vs[b]) * 0.5f).normalized);
                cache[key] = vs.Count - 1;
                return vs.Count - 1;
            };
            for (int i = 0; i < ts.Count; i += 3)
            {
                int a = ts[i], b = ts[i + 1], d = ts[i + 2];
                int ab = mid(a, b), bd = mid(b, d), da = mid(d, a);
                nt.AddRange(new[] { a, ab, da, b, bd, ab, d, da, bd, ab, bd, da });
            }
            ts = nt;
        }
        res = new KeyValuePair<Vector3[], int[]>(vs.ToArray(), ts.ToArray());
        icoCache[sub] = res;
        return res;
    }

    public static float N3(Vector3 p, float s)
    {
        return (Mathf.PerlinNoise(p.x + 31.7f + s, p.y + 17.3f + s * 1.7f) + Mathf.PerlinNoise(p.y + 53.1f + s * 2.3f, p.z + 11.9f + s) + Mathf.PerlinNoise(p.z + 71.3f + s * 3.1f, p.x + 43.7f + s * 0.7f)) / 3f;
    }

    /// <summary>Lumpy icosphere: tree canopies, bushes, rocks, clouds.</summary>
    public void Blob(Vector3 ctr, Vector3 radii, float amp, float freq, float seed, int sub = 2, bool flat = false, float floorY = -999f)
    {
        var ico = Ico(sub);
        Vector3[] dv = ico.Key; int[] dt = ico.Value;
        var pts = new Vector3[dv.Length];
        for (int i = 0; i < dv.Length; i++)
        {
            float k = 1f + amp * (N3(dv[i] * freq, seed) * 2f - 1f) * 2f;
            Vector3 p = Vector3.Scale(dv[i], radii) * k;
            if (p.y < floorY) p.y = floorY;
            pts[i] = ctr + p;
        }
        if (flat)
        {
            for (int i = 0; i < dt.Length; i += 3)
            {
                Vector3 a = pts[dt[i]], b = pts[dt[i + 1]], d = pts[dt[i + 2]];
                Vector3 nr = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(nr, (a + b + d) / 3f - ctr) < 0) nr = -nr;
                Tri(V(a, nr), V(b, nr), V(d, nr));
            }
            return;
        }
        var ns = new Vector3[dv.Length];
        for (int i = 0; i < dt.Length; i += 3)
        {
            Vector3 a = pts[dt[i]], b = pts[dt[i + 1]], d = pts[dt[i + 2]];
            Vector3 nr = Vector3.Cross(b - a, d - a);
            if (Vector3.Dot(nr, (a + b + d) / 3f - ctr) < 0) nr = -nr;
            ns[dt[i]] += nr; ns[dt[i + 1]] += nr; ns[dt[i + 2]] += nr;
        }
        int start = v.Count;
        for (int i = 0; i < pts.Length; i++) V(pts[i], ns[i].normalized);
        for (int i = 0; i < dt.Length; i += 3) Tri(start + dt[i], start + dt[i + 1], start + dt[i + 2]);
    }

    /// <summary>Extrudes a convex polygon (XY plane) along Z, centred on z = 0.</summary>
    public void Prism(Vector2[] poly, float depth)
    {
        float hz = depth * 0.5f;
        Vector2 ctr = Vector2.zero;
        for (int i = 0; i < poly.Length; i++) ctr += poly[i];
        ctr /= poly.Length;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 nr = new Vector3(0, 0, s);
            int c0 = V(new Vector3(ctr.x, ctr.y, s * hz), nr), start = v.Count;
            for (int i = 0; i < poly.Length; i++) V(new Vector3(poly[i].x, poly[i].y, s * hz), nr);
            for (int i = 0; i < poly.Length; i++) Tri(c0, start + i, start + (i + 1) % poly.Length);
        }
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            Vector2 e = b - a;
            Vector3 nr = new Vector3(e.y, -e.x, 0);
            if (Vector2.Dot(new Vector2(nr.x, nr.y), (a + b) * 0.5f - ctr) < 0) nr = -nr;
            Quad(V(new Vector3(a.x, a.y, -hz), nr), V(new Vector3(b.x, b.y, -hz), nr), V(new Vector3(b.x, b.y, hz), nr), V(new Vector3(a.x, a.y, hz), nr));
        }
    }

    // ------------------------------------------------------------------ post processing
    /// <summary>Sets the sway weight (vertex alpha) by height for vertices added since 'from'.</summary>
    public void Sway(int from, float y0, float y1, float strength = 1f)
    {
        for (int i = from; i < v.Count; i++)
        {
            float k = Mathf.Clamp01((v[i].y - y0) / Mathf.Max(1e-4f, y1 - y0));
            Color32 k32 = c[i];
            k32.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(k * k * strength) * 255f);
            c[i] = k32;
        }
    }

    /// <summary>Darkens colours towards y0: a cheap baked ground-contact occlusion.</summary>
    public void Shade(int from, float y0, float y1, float dark = 0.72f)
    {
        for (int i = from; i < v.Count; i++)
        {
            float k = Mathf.Lerp(dark, 1f, Mathf.Clamp01((v[i].y - y0) / Mathf.Max(1e-4f, y1 - y0)));
            Color32 q = c[i];
            q.r = (byte)(q.r * k); q.g = (byte)(q.g * k); q.b = (byte)(q.b * k);
            c[i] = q;
        }
    }

    /// <summary>Blends colours towards 'to' by height (fruit blush, gradients).</summary>
    public void Grad(int from, float y0, float y1, Color32 to)
    {
        for (int i = from; i < v.Count; i++)
        {
            float k = Mathf.Clamp01((v[i].y - y0) / Mathf.Max(1e-4f, y1 - y0));
            Color32 q = c[i];
            q.r = (byte)Mathf.Lerp(q.r, to.r, k); q.g = (byte)Mathf.Lerp(q.g, to.g, k); q.b = (byte)Mathf.Lerp(q.b, to.b, k);
            c[i] = q;
        }
    }

    public Mesh ToMesh(string name = "m")
    {
        var mesh = new Mesh { name = name };
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetColors(c);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
