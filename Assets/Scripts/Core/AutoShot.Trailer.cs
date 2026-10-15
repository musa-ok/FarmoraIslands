#if UNITY_EDITOR || UNITY_STANDALONE
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The store video. With FARM_TRAILER naming a folder (and FARM_SIZE the video's size) the bot plays a fixed sequence
/// of scenes and writes every frame there as a picture (30 a second), with a list of the sounds that were played and
/// when, and the sounds themselves; the film and its sound track are put together from those afterwards. Everything
/// shown is the game itself: the studio's picture with its voice, the loading picture, farming, selling, a new island, the whole farm from the
/// air, a chest, the lighthouse. Only the captions and the last card are laid over it.
/// </summary>
public partial class AutoShot
{
    bool rec; int frameNo; string trailerDir; Texture2D grabTex; RectTransform overlay;
    readonly List<string> heard = new List<string>(), marks = new List<string>(), clipList = new List<string>();
    readonly Dictionary<AudioClip, int> clipIds = new Dictionary<AudioClip, int>();
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    /// <summary>Called at the very end of every frame (after the camera has moved): draws the frame and keeps it.</summary>
    public void Grab()
    {
        if (!rec || rt == null || g == null) return;
        Canvas.ForceUpdateCanvases();
        g.rig.cam.Render();
        var prev = RenderTexture.active; RenderTexture.active = rt;
        grabTex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(trailerDir, "f_" + frameNo.ToString("00000") + ".jpg"), grabTex.EncodeToJPG(96));
        frameNo++;
    }

    void DumpClip(AudioClip c, string name)
    {
        var d = new float[c.samples * c.channels];
        c.GetData(d, 0);
        var bytes = new byte[d.Length * 4];
        System.Buffer.BlockCopy(d, 0, bytes, 0, bytes.Length);
        File.WriteAllBytes(Path.Combine(trailerDir, name + ".f32"), bytes);
        clipList.Add(name + " " + c.frequency + " " + c.channels + " " + c.samples);
    }

    void Mark(string name) { marks.Add(name + " " + frameNo); Debug.Log("[Trailer] " + name + " at frame " + frameNo + " (" + (frameNo / 30f).ToString("0.0") + "s)"); }

    /// <summary>The game's own buttons, banners and messages, all at once: hidden for the shots from the air.</summary>
    void ShowHud(bool on)
    {
        var safe = g.hud.transform.Find("safe");
        if (safe == null) return;
        var cg = safe.GetComponent<CanvasGroup>(); if (cg == null) cg = safe.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = on ? 1f : 0f;
    }

    /// <summary>A slow pass over a place: the camera slides sideways high above it, looking down at it.</summary>
    IEnumerator Pass(int frames, Vector3 target, float side, float height, float back, float fov)
    {
        yield return Fly(frames, target + new Vector3(-side, height, -back), target + new Vector3(-side * 0.25f, 0.3f, 1.2f), target + new Vector3(side, height, -back), target + new Vector3(side * 0.25f, 0.3f, 1.2f), fov);
    }

    IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

    /// <summary>A white flash over a cut.</summary>
    void Flash()
    {
        var f = UIKit.Img(UIKit.Fill("flash", overlay), null, Color.white);
        Tw.Run(0.26f, k => { if (f != null) f.color = new Color(1, 1, 1, 0.9f * (1 - k) * (1 - k)); }, () => { if (f != null) Destroy(f.gameObject); }, 0, null, f);
    }

    /// <summary>A line of words over the picture for so many frames: it pops in and shrinks away.</summary>
    void Caption(string text, float y, int frames)
    {
        var box = UIKit.Rect("cap", overlay, Mid, Mid, new Vector2(0, y), new Vector2(980, 150));
        var probe = UIKit.Label("p", box, text, 76, Color.clear, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000, 150));
        float w = Mathf.Min(1010f, probe.preferredWidth + 110f);
        Destroy(probe.gameObject);
        UIKit.Panel("bg", box, Mid, Mid, new Vector2(0, -8), new Vector2(w, 142), new Color(0.03f, 0.12f, 0.3f, 0.55f), 71);
        UIKit.Panel("fg", box, Mid, Mid, Vector2.zero, new Vector2(w, 142), new Color(0.06f, 0.3f, 0.62f, 0.78f), 71);
        var t = UIKit.Label("t", box, text, 76, Color.white, TextAnchor.MiddleCenter, new Vector2(0, 3), new Vector2(1000, 150));
        if (t.preferredWidth > 900f) t.fontSize = Mathf.FloorToInt(76f * 900f / t.preferredWidth);
        var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.03f, 0.14f, 0.36f, 1f); ol.effectDistance = new Vector2(4, -4);
        box.localScale = Vector3.zero;
        Tw.Run(0.32f, k => { if (box != null) box.localScale = Vector3.one * k; }, null, 0.08f, Tw.OutBack, box);
        Tw.After(0.08f, () => Sfx.Pop(1.15f), box);
        Tw.Run(0.18f, k => { if (box != null) box.localScale = Vector3.one * (1 - k); }, () => { if (box != null) Destroy(box.gameObject); }, frames / 30f - 0.2f, null, box);
    }

    /// <summary>The camera glides from one place and aim to another over so many frames (the game's own camera is switched off meanwhile).</summary>
    IEnumerator Fly(int frames, Vector3 at0, Vector3 look0, Vector3 at1, Vector3 look1, float fov)
    {
        for (int i = 0; i < frames; i++)
        {
            float k = Tw.InOut(i / (float)Mathf.Max(1, frames - 1)) * 0.86f + (i / (float)Mathf.Max(1, frames - 1)) * 0.14f;
            g.rig.Cine(Vector3.Lerp(at0, at1, k), Vector3.Lerp(look0, look1, k), fov);
            yield return null;
        }
    }

    IEnumerator PlantRun(Field f)
    {
        yield return Goto(f.center.x - f.w * 0.5f + 0.4f, f.center.z - f.h * 0.5f + 0.5f);
        if (!g.player.toolOn) { g.ActionDown(); g.ActionUp(); }
        yield return Sweep(f);
    }

    IEnumerator Trailer(string outDir)
    {
        trailerDir = outDir;
        Directory.CreateDirectory(trailerDir);
        foreach (var old in Directory.GetFiles(trailerDir)) File.Delete(old);
        grabTex = new Texture2D(W, H, TextureFormat.RGB24, false);
        gameObject.AddComponent<TrailerGrabber>().bot = this;
        overlay = UIKit.Fill("trailer", g.hud.transform);
        g.rig.cam.farClipPlane = Mathf.Max(g.rig.cam.farClipPlane, 400f);
        bool tr = Loc.Lang == 0;
        Sfx.Heard = (c, v, p) =>
        {
            if (!rec) return;
            int id;
            if (!clipIds.TryGetValue(c, out id)) { id = clipIds.Count; clipIds[c] = id; DumpClip(c, "clip_" + id); }
            heard.Add(frameNo + " " + id + " " + v.ToString("0.000", CultureInfo.InvariantCulture) + " " + p.ToString("0.000", CultureInfo.InvariantCulture));
        };
        var w = g.world;

        // ---- 1. the studio's card, the title, the camera coming down to the farmer
        rec = true; Mark("start");
        while (g.hud.StudioShowing && g.hud.StudioStage != 2) yield return null;
        yield return Frames(14);
        g.hud.SkipStudio();                 // (the tap that the splash waits for)
        while (g.hud.StudioShowing) yield return null;
        Mark("title");
        yield return Frames(20);
        g.rig.SkipIntroHold();              // (the film has thirty seconds: the title's hold over the sea is cut a little short)
        while (g.state == Game.State.Intro) yield return null;

        // ---- 2. sowing the first field
        Mark("plant");
        Field f = w.fields[0];
        Caption(tr ? "Ek, sula, biç!" : "Plant, water, harvest!", 380, 64);
        var run = StartCoroutine(PlantRun(f));
        yield return Frames(66);
        StopCoroutine(run); InputCtl.Override = Vector2.zero;

        // ---- 3. the harvest
        rec = false;
        f.ForceRipe();
        Teleport(f.center.x - f.w * 0.5f + 0.5f, f.center.z);
        yield return Frames(4);
        if (!g.player.toolOn) { g.ActionDown(); g.ActionUp(); }
        yield return Frames(6);
        rec = true; Mark("harvest"); Flash();
        run = StartCoroutine(Sweep(f));
        yield return Frames(58);
        StopCoroutine(run); InputCtl.Override = Vector2.zero;

        // ---- 4. selling at the market
        rec = false;
        if (g.player.toolOn) { g.ActionDown(); g.ActionUp(); }
        if (!w.Owned("market")) w.Unlock("market", g.player.transform.position);
        yield return Frames(70);
        while (g.player.inv.HasSpace) g.player.inv.Add(f.crop);
        var m = w.markets[0];
        Vector3 from;
        if (!StandNear(m.sellPos, 2.4f, 3.2f, out from)) from = m.sellPos + new Vector3(0, 0, -2.6f);
        Teleport(from.x, from.z);
        yield return Frames(12);
        rec = true; Mark("sell"); Flash();
        Caption(tr ? "Sat, kazan, büyüt!" : "Sell, earn, grow!", 380, 66);
        run = StartCoroutine(Goto(m.sellPos.x, m.sellPos.z));
        yield return Frames(68);
        StopCoroutine(run); InputCtl.Override = Vector2.zero;

        // ---- 5. a new island is bought
        rec = false;
        foreach (string id in new[] { "north", "east", "south", "bridge1" }) { if (!w.Owned(id)) w.Unlock(id, g.player.transform.position); yield return Frames(20); }
        yield return Frames(130);
        g.hud.Close();
        Teleport(4.3f, 18.4f);
        yield return Frames(40);
        rec = true; Mark("island"); Flash();
        Caption(tr ? "Yeni adalar aç!" : "Unlock new islands!", 380, 78);
        yield return Frames(18);
        w.Unlock("lav", g.player.transform.position);
        yield return Frames(62);

        // ---- 6. the whole farm at work, from the air
        rec = false;
        g.hud.Close();
        w.UnlockAll();
        for (int i = 0; i < Balance.Crops.Length; i++) if (!Save.D.workers.Contains(i)) { Save.D.workers.Add(i); w.SpawnWorker(i, false); }
        Save.D.henWorker = Save.D.sheepWorker = Save.D.fowlWorker = Save.D.fishWorker = Save.D.bakeryWorker = true;
        foreach (var fd in w.fields) fd.ForceRipe();
        g.state = Game.State.Cine; ShowHud(false);
        Field busy = w.fields.Count > 1 ? w.fields[1] : f;
        Vector3 home = busy.center;
        Vector3 herd = w.cowPen != null ? w.cowPen.origin : (w.pens.Count > 0 ? w.pens[0].transform.position : home);
        g.rig.Cine(home + new Vector3(-9, 8, -12), home, 40f);
        yield return Frames(150);
        foreach (var fd in w.fields) fd.ForceRipe();
        yield return Frames(20);
        Bounds ob = w.ownedBounds; Vector3 c = new Vector3(ob.center.x, 0, ob.center.z - 6f);
        rec = true; Mark("farm"); Flash();
        Caption(tr ? "İşçiler, hayvanlar, fabrikalar" : "Workers, animals, factories", -560, 124);
        yield return Pass(38, home, 3.2f, 10.5f, 10.5f, 38f);
        Flash();
        yield return Pass(38, herd + new Vector3(-2.2f, 0, -1f), 2.6f, 9.5f, 9.5f, 38f);
        Flash();
        float rad = Mathf.Max(ob.size.x, ob.size.z) * 0.62f;
        yield return Fly(52, c + new Vector3(-rad * 0.55f, rad * 0.62f, -rad * 0.95f), c + new Vector3(-4, 0, 4), c + new Vector3(rad * 0.4f, rad * 0.56f, -rad * 0.9f), c + new Vector3(4, 0, 6), 42f);

        // ---- 7. a chest is opened
        rec = false;
        g.rig.EndCine(); g.state = Game.State.Playing; ShowHud(true);
        Teleport(f.center.x - f.w * 0.5f - 0.8f, f.center.z);
        Chests.Give(ChestKind.Gold, 1);
        yield return Frames(24);
        rec = true; Mark("chest"); Flash();
        g.hud.OpenChest(ChestKind.Gold);
        Caption(tr ? "Sandıklar, ödüller, sürprizler" : "Chests, rewards, surprises", -660, 86);
        yield return Frames(88);

        // ---- 8. the lighthouse
        rec = false;
        g.hud.Close();
        g.state = Game.State.Cine; ShowHud(false);
        Vector3 lh = w.lighthouse.transform.position;
        g.rig.Cine(lh + new Vector3(-9, 5, -22), lh + new Vector3(0, 3, 0), 40f);
        yield return Frames(30);
        rec = true; Mark("light"); Flash();
        Caption(tr ? "Fenerin sırrını çöz!" : "Solve the lighthouse mystery!", -560, 76);
        yield return Fly(78, lh + new Vector3(-8, 4.5f, -21), lh + new Vector3(0, 2.6f, -4), lh + new Vector3(-6.5f, 6.5f, -11), lh + new Vector3(0, 3.6f, 0), 40f);

        // ---- 9. the last card: the icon and the name over the farm
        Mark("end"); Flash(); Sfx.Unlock();
        var dim = UIKit.Img(UIKit.Fill("dim", overlay), null, new Color(0.02f, 0.08f, 0.22f, 0f));
        Tw.Run(0.4f, k => { if (dim != null) dim.color = new Color(0.02f, 0.08f, 0.22f, 0.5f * k); }, null, 0, null, dim);
#if UNITY_EDITOR
        var iconTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/AppIcon.png");
        if (iconTex != null)
        {
            var plate = UIKit.Panel("icon", overlay, Mid, Mid, new Vector2(0, 250), new Vector2(430, 430), Color.white, 98);
            plate.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = UIKit.Rect("pic", plate.transform, Mid, Mid, Vector2.zero, new Vector2(430, 430)).gameObject.AddComponent<RawImage>();
            raw.texture = iconTex;
            Tw.Pop(plate.transform, 1f, 0.5f, 0.05f);
        }
#endif
        string[] words = Application.productName.ToUpperInvariant().Split(' ');
        float ty = -90f;
        for (int i = 0; i < words.Length; i++)
        {
            var t = UIKit.Label("w" + i, overlay, words[i], i == 0 ? 150 : 108, i == 0 ? new Color(1f, 0.86f, 0.25f) : Color.white, TextAnchor.MiddleCenter, new Vector2(0, ty), new Vector2(1000, 200));
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.05f, 0.2f, 0.45f, 1f); ol.effectDistance = new Vector2(6, -6);
            Tw.Pop(t.transform, 1f, 0.45f, 0.2f + i * 0.14f);
            ty -= i == 0 ? 140f : 110f;
        }
        var tag = UIKit.Label("tag", overlay, Loc.T("tagline"), 62, Color.white, TextAnchor.MiddleCenter, new Vector2(0, ty - 10f), new Vector2(900, 90));
        var tol = tag.gameObject.AddComponent<Outline>(); tol.effectColor = new Color(0.05f, 0.2f, 0.45f, 0.9f); tol.effectDistance = new Vector2(4, -4);
        Tw.Pop(tag.transform, 1f, 0.4f, 0.55f);
        yield return Fly(62, c + new Vector3(rad * 0.4f, rad * 0.56f, -rad * 0.9f), c + new Vector3(4, 0, 6), c + new Vector3(rad * 0.62f, rad * 0.6f, -rad * 0.78f), c + new Vector3(5, 0, 7), 42f);
        rec = false; Mark("stop");

        var music = Sfx.MusicClip;
        if (music != null) DumpClip(music, "music");
        File.WriteAllLines(Path.Combine(trailerDir, "sounds.txt"), heard.ToArray());
        File.WriteAllLines(Path.Combine(trailerDir, "clips.txt"), clipList.ToArray());
        marks.Add("musicvol " + Sfx.MusicVolume.ToString("0.000", CultureInfo.InvariantCulture));
        marks.Add("lang " + Loc.Lang);
        File.WriteAllLines(Path.Combine(trailerDir, "marks.txt"), marks.ToArray());
        Debug.Log("[Trailer] done: " + frameNo + " frames (" + (frameNo / 30f).ToString("0.0") + "s), " + heard.Count + " sounds of " + clipIds.Count + " kinds");
    }
}

/// <summary>Runs after everything else in the frame, so that the picture kept is the finished one.</summary>
[DefaultExecutionOrder(32000)]
public class TrailerGrabber : MonoBehaviour
{
    public AutoShot bot;
    void LateUpdate() { if (bot != null) bot.Grab(); }
}
#endif
