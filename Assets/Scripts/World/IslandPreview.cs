using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// An island that can be bought next, shown before it is: its shape in hazy blues with a hut, trees and rocks on it,
/// a ring of foam round its shore, its bridge, and over the bridge's far end a plate with a padlock and the island's name. It is only to be looked at; the purchase pad (on the bridge) still does the buying, and when the
/// island is bought this goes and the real land rises. (Pieces of land without a bridge of their own are not shown.)
/// </summary>
public class IslandPreview : MonoBehaviour
{
    Transform plate; float phase, plateY;
    public Vector3 plateAt; public float plateW;        // where the name plate hangs and how wide it is (world units)
    static Material foamMat;

    static Color32 Hx(uint rgb) { return Mats.Hex(rgb); }

    /// <summary>The island as one mesh, round the middle of its plot: sand, a hazy top, a clearing, a hut, trees and rocks.</summary>
    static Mesh Isle(string id, int w, int h, uint top, Vector2 keepClear)
    {
        return Models.Get("pvisle_" + id, b =>
        {
            int seed = 7; foreach (char c in id) seed = seed * 31 + c;
            var rnd = new System.Random(seed);
            Color tc = Mats.Hex(top);
            float lum = tc.r * 0.3f + tc.g * 0.59f + tc.b * 0.11f;
            Color grass = Color.Lerp(Color.Lerp(Mats.Hex(0x2F5F98), Mats.Hex(0x6FA6DA), lum), tc, 0.14f);
            b.C(Hx(0xA9C0DC)); b.RRectSlab(new Vector3(0, -0.8f, 0), w - 0.1f, h - 0.1f, 1.1f, 0.62f);
            b.C((Color32)grass); b.RRectSlab(new Vector3(0, -0.4f, 0), w - 0.9f, h - 0.9f, 0.9f, 0.36f);
            b.C((Color32)Color.Lerp(grass, Color.white, 0.13f)); b.RRect(new Vector3((float)rnd.NextDouble() * 1.2f - 0.6f, -0.034f, (float)rnd.NextDouble() * 1.0f - 0.5f), w * 0.46f, h * 0.4f, 0.8f);

            System.Func<float, float, bool> free = (x, z) => Mathf.Abs(x) < w * 0.5f - 1.2f && Mathf.Abs(z) < h * 0.5f - 1.2f && (new Vector2(x, z) - keepClear).magnitude > 1.9f;
            // a hut: something is there
            float hx = 0, hz = 0;
            for (int t = 0; t < 30; t++) { hx = ((float)rnd.NextDouble() - 0.5f) * (w - 4f); hz = (float)rnd.NextDouble() * (h * 0.5f - 1.8f); if (free(hx, hz)) break; }
            b.C(Hx(0x6487BA)); b.RBox(new Vector3(hx, 0.42f, hz), new Vector3(1.35f, 0.92f, 1.1f), 0.06f, 1);
            b.C(Hx(0x3E5F9A)); b.Push(new Vector3(hx, 0.86f, hz)); b.Prism(new[] { new Vector2(-0.9f, 0), new Vector2(0.9f, 0), new Vector2(0, 0.72f) }, 1.3f); b.Pop();
            b.C(Hx(0x2B4778)); b.RBox(new Vector3(hx, 0.3f, hz - 0.56f), new Vector3(0.3f, 0.56f, 0.04f), 0.02f, 1);
            b.C(Hx(0xBFD3EC)); b.RBox(new Vector3(hx + 0.42f, 0.5f, hz - 0.56f), new Vector3(0.24f, 0.24f, 0.04f), 0.02f, 1);
            // trees and rocks
            int n = Mathf.Clamp(w * h / 9, 5, 11);
            for (int i = 0; i < n; i++)
            {
                float x = 0, z = 0; bool ok = false;
                for (int t = 0; t < 20 && !ok; t++) { x = ((float)rnd.NextDouble() - 0.5f) * (w - 2.2f); z = ((float)rnd.NextDouble() - 0.5f) * (h - 2.2f); ok = free(x, z) && (Mathf.Abs(x - hx) > 1.3f || Mathf.Abs(z - hz) > 1.2f); }
                if (!ok) continue;
                int kind = rnd.Next(5); float s = 0.85f + (float)rnd.NextDouble() * 0.35f;
                if (kind == 4) { b.C(Hx(i % 2 == 0 ? 0x90A6C6u : 0x7F97BAu)); b.Blob(new Vector3(x, 0.1f, z), new Vector3(0.36f, 0.25f, 0.3f) * s, 0.14f, 1.5f, seed + i, 1, true, -0.06f); continue; }
                b.C(Hx(0x4C6390)); b.Cyl(new Vector3(x, -0.04f, z), 0.12f * s, 0.085f * s, 0.62f * s, 7, false);
                int f = b.Count;
                if (kind < 2)
                {
                    b.C(Hx(i % 2 == 0 ? 0x2F6F92u : 0x3A7FA0u)); b.Blob(new Vector3(x, 1.16f * s, z), new Vector3(0.64f, 0.62f, 0.64f) * s, 0.08f, 1.6f, seed * 0.37f + i, 2);
                    b.Shade(f, 0.6f * s, 1.7f * s, 0.74f);
                }
                else
                {
                    b.C(Hx(i % 2 == 0 ? 0x2A6486u : 0x347494u));
                    b.Cyl(new Vector3(x, 0.42f * s, z), 0.56f * s, 0f, 0.85f * s, 8, false); b.Cyl(new Vector3(x, 0.9f * s, z), 0.44f * s, 0f, 0.8f * s, 8, false); b.Cyl(new Vector3(x, 1.36f * s, z), 0.3f * s, 0f, 0.62f * s, 8, false);
                    b.Shade(f, 0.4f * s, 1.9f * s, 0.78f);
                }
            }
        });
    }

    static Mesh Foam(int w, int h)
    {
        return Models.Get("pvfoam" + w + "_" + h, b => { b.C(0xFFFFFF); b.RRectRing(Vector3.zero, w + 0.55f, h + 0.55f, 1.4f, 0.3f); });
    }

    /// <param name="title">The island's name, shown with a padlock on the plate over it.</param>
    public static IslandPreview Create(Transform parent, string id, string title, RectInt plot, uint top, RectInt bridge, bool alongZ)
    {
        var go = new GameObject("Preview_" + id);
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<IslandPreview>();
        Vector3 mid = new Vector3(plot.center.x, 0, plot.center.y);
        // where the bridge meets the island, and the plate a little way in from there (in sight from the bridge's near end)
        Vector3 bmid = new Vector3(bridge.center.x, 0, bridge.center.y);
        Vector3 entry = new Vector3(Mathf.Clamp(bmid.x, plot.xMin, plot.xMax), 0, Mathf.Clamp(bmid.z, plot.yMin, plot.yMax));
        Vector3 into = mid - entry; float far = into.magnitude; into = far > 0.01f ? into / far : Vector3.forward;
        Vector3 at = bmid;                          // over the middle of the bridge, above the pad: in sight whichever way the bridge runs       // (little is seen to the sides on an upright screen: there the plate hangs by the shore, above the pad's sign)

        var isle = Models.Make("isle", Isle(id, plot.width, plot.height, top, new Vector2(at.x - mid.x, at.z - mid.z)), Mats.Toon, go.transform, false);
        isle.transform.position = mid;
        if (foamMat == null) { foamMat = new Material(Mats.Flat); foamMat.SetColor("_Tint", new Color(1, 1, 1, 0.5f)); }
        var foam = Models.Make("foam", Foam(plot.width, plot.height), foamMat, go.transform, false);
        foam.transform.position = new Vector3(mid.x, Island.WaterY + 0.03f, mid.z);

        // the plate: a padlock and the island's name
        var cv = new GameObject("plate").AddComponent<Canvas>();
        cv.transform.SetParent(go.transform, false);
        cv.renderMode = RenderMode.WorldSpace; cv.sortingOrder = 4;
        var rt = (RectTransform)cv.transform;
        float tw = Mathf.Max(260f, 150f + title.Length * 31f);
        rt.sizeDelta = new Vector2(tw, 130);
        rt.localScale = Vector3.one * 0.0064f;
        p.plateY = 2.9f;
        p.plateAt = new Vector3(at.x, p.plateY, at.z); p.plateW = tw * 0.0064f;
        rt.position = new Vector3(at.x, p.plateY, at.z);
        UIKit.Panel("rim", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tw, 124), new Color(1f, 1f, 1f, 0.9f), 44);
        var face = UIKit.Panel("face", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tw - 14, 110), new Color(0.18f, 0.31f, 0.58f, 0.96f), 38).transform;
        UIKit.Icon("lock", face, Icons.Get("lock"), new Vector2(-tw * 0.5f + 70f, 2), 96);
        UIKit.Label("t", face, title, 54, Color.white, TextAnchor.MiddleCenter, new Vector2(44f, 2), new Vector2(tw - 120, 90));
        p.plate = rt; p.phase = at.x * 0.7f;

        // the bridge to it, as it will be
        float len = alongZ ? bridge.height : bridge.width, wid = alongZ ? bridge.width : bridge.height;
        Vector3 pos = alongZ ? new Vector3(bridge.x + wid * 0.5f, 0, bridge.y) : new Vector3(bridge.x, 0, bridge.y + wid * 0.5f);
        var bg = Models.Make("bridge", Models.Bridge(len, wid), Mats.Toon, go.transform);      // (the padlock is on the plate: the pad needs the planks)
        bg.transform.position = pos;
        bg.transform.rotation = Quaternion.Euler(0, alongZ ? 0f : 90f, 0);
        return p;
    }

    void Update()
    {
        if (plate == null || Game.I == null || Game.I.rig == null) return;
        if (transform.localScale.x < 0.01f) return;         // (still popping in: a world position cannot be set under a parent of no size)
        plate.rotation = Game.I.rig.cam.transform.rotation;
        Vector3 q = plate.localPosition; q.y = plateY + Mathf.Sin(Time.time * 1.5f + phase) * 0.1f; plate.localPosition = q;
    }

    /// <summary>The island was bought: the stand-in goes (the real land comes up in its place).</summary>
    public void Open(bool fx)
    {
        if (fx && plate != null) Fx.Sparkle(plate.position, Mats.Hex(0xFFFFFF), 14, 0.9f);
        Destroy(gameObject);
    }
}
