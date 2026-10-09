using System.Collections;
using UnityEngine;

/// <summary>
/// The ending. It plays when the last stage of the lighthouse bridge is paid: the farmer runs over the bridge, the
/// islands' keys open the lighthouse door, the girl comes out, the big ship takes them both aboard and sails north
/// into the evening. Then a card says thank you, and the game goes on at the lighthouse.
/// Everything is a function of the time since the start (T), so the shots, the people and the ship stay in step,
/// and skipping is just jumping to the end.
/// </summary>
public class Ending : MonoBehaviour
{
    public static bool Running { get; private set; }
    /// <summary>The test bot switches this off so that the ending only plays when it asks for it.</summary>
    public static bool Auto = true;
    /// <summary>Seconds into the ending (for the test bot).</summary>
    public static float Clock { get; private set; }

    const float TRun = 4.2f, TDoor = 6.1f, TKeys = 6.4f, TOpen = 8.2f, TGirl = 9.0f, TJoy = 9.8f, TShip = 11.3f, TWalk = 12.7f, THop = 15.1f, TSail = 16.1f, TFade = 22.2f, TCard = 23.7f;
    static readonly Vector3 DeckA = new Vector3(0.9f, 1.02f, 0.3f), DeckB = new Vector3(1.75f, 1.02f, -0.3f);     // where the two stand on the ship (in its own space)

    Game g; World w; Lighthouse lh; Player pl; Character girl;
    bool skip, first, wasFrozen; float hourWas;

    /// <summary>Once a second: the bridge is finished but the ending was never seen to its end (the game was closed during it).</summary>
    public static void Check()
    {
        var g = Game.I;
        if (!Auto || Running || g == null || g.state != Game.State.Playing || g.hud.PopupOpen || g.rig.Peeking) return;
        if (g.world.LightOpen && !Save.D.ended) Play();
    }

    public static void Play()
    {
        var g = Game.I;
        if (Running || g == null || g.world.lighthouse == null) return;
        var e = g.gameObject.GetComponent<Ending>();
        if (e == null) e = g.gameObject.AddComponent<Ending>();
        e.StartCoroutine(e.Run());
    }

    /// <summary>Jumps to the end card.</summary>
    public static void Skip() { var e = Game.I != null ? Game.I.gameObject.GetComponent<Ending>() : null; if (e != null && Running) e.skip = true; }

    static float S(float a, float b, float t) { return Tw.InOut(Mathf.Clamp01((t - a) / Mathf.Max(1e-4f, b - a))); }
    static float L(float a, float b, float t) { return Mathf.Clamp01((t - a) / Mathf.Max(1e-4f, b - a)); }

    /// <summary>Where someone is along a walk through points, k = 0..1 of its whole length; also which way they face.</summary>
    static Vector3 Along(Vector3[] pts, float k, out Vector3 dir)
    {
        float total = 0; for (int i = 1; i < pts.Length; i++) total += (pts[i] - pts[i - 1]).magnitude;
        float d = Mathf.Clamp01(k) * total;
        for (int i = 1; i < pts.Length; i++)
        {
            float seg = (pts[i] - pts[i - 1]).magnitude;
            dir = (pts[i] - pts[i - 1]).normalized;
            if (d <= seg || i == pts.Length - 1) return Vector3.Lerp(pts[i - 1], pts[i], seg > 0 ? Mathf.Clamp01(d / seg) : 1f);
            d -= seg;
        }
        dir = Vector3.forward; return pts[pts.Length - 1];
    }

    void Put(Transform t, Vector3 p, Vector3 dir, bool ground = true)
    {
        if (ground) p.y = w.GroundY(p);
        t.position = p;
        dir.y = 0;
        if (dir.sqrMagnitude > 1e-4f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir), 1 - Mathf.Exp(-14f * Time.deltaTime));
    }

    IEnumerator Run()
    {
        Running = true; skip = false; Clock = 0;
        g = Game.I; w = g.world; lh = w.lighthouse; pl = g.player; girl = lh.girl;
        first = !Save.D.ended;
        g.hud.Close();
        if (pl.toolOn) pl.StopTool();
        g.state = Game.State.Cine; InputCtl.Locked = true;
        lh.scripted = true;
        wasFrozen = DayNight.Frozen; hourWas = DayNight.Hour; DayNight.Frozen = true;
        g.hud.CineOpen(Skip);

        // the places of the scene
        Vector3 tower = lh.transform.position, doorAt = lh.DoorPos, berth = lh.Berth;
        Vector3 runFrom = World.LightBridgeFrom + new Vector3(0, 0, 0.6f), runTo = World.LightBridgeTo + new Vector3(0, 0, 0.4f);
        Vector3 standP = doorAt + new Vector3(-0.55f, 0, -0.85f), standG = doorAt + new Vector3(0.45f, 0, -0.75f);
        Vector3 pierIn = lh.PierIn, pierEnd = lh.PierEnd;
        Vector3[] walkP = { standP, pierIn + new Vector3(0, 0, -0.3f), pierEnd + new Vector3(0, 0, -0.3f) };
        Vector3[] walkG = { standG, pierIn + new Vector3(0.5f, 0, 0.35f), pierEnd + new Vector3(0, 0, 0.4f) };
        Vector3 hopP = walkP[2], hopG = walkG[2];

        // the door is shut, the girl waits inside, the ship is out of sight to the south
        lh.door.localRotation = Quaternion.identity;
        girl.transform.position = doorAt + new Vector3(0, 0, 0.25f); girl.transform.rotation = Quaternion.Euler(0, 180, 0);
        girl.transform.localScale = Vector3.zero; girl.pose = Character.Pose.Normal; girl.move01 = 0;
        lh.ship.gameObject.SetActive(true); lh.ship.rotation = Quaternion.Euler(0, -90, 0);
        pl.transform.position = runFrom; pl.transform.rotation = Quaternion.identity;
        pl.cinePose = Character.Pose.Normal; pl.cineMove = 0;

        int keys = Mathf.Max(1, w.KeysTotal), keysSent = 0;
        bool opened = false, girlOut = false, joy = false, horn = false, aboard = false;
        string cap = null;
        float heartT = 0, fireT = 0, wakeT = 0, T = 0;

        while (T < TCard && !skip)
        {
            float dt = Time.deltaTime; T += dt; Clock = T;
            // ---------------------------------------------------------------- the light turns to evening
            DayNight.Hour = Mathf.Lerp(hourWas > 0.66f ? hourWas - 1f : hourWas, 0.655f, S(0f, 13f, T));
            if (DayNight.Hour < 0) DayNight.Hour += 1f;

            // ---------------------------------------------------------------- the ship
            float sail = Mathf.Max(0, T - TSail);
            float shipZ = T < TSail ? Mathf.Lerp(berth.z - 34f, berth.z, 1f - Mathf.Pow(1f - L(TShip - 3.2f, THop - 1.2f, T), 2.2f)) : berth.z + 0.55f * sail * sail + 0.6f * sail;
            lh.ship.position = new Vector3(berth.x, berth.y + Mathf.Sin(Time.time * 1.3f) * 0.04f, shipZ);
            bool moving = T > TShip - 3.2f && T < THop - 1.4f || T > TSail + 0.3f;
            wakeT -= dt;
            if (moving && wakeT <= 0) { wakeT = 0.16f; Fx.Water(lh.ship.position + new Vector3(Random.Range(-0.9f, 0.9f), 0.1f, -3.6f), 2); }
            if (!horn && T > TShip) { horn = true; Sfx.LevelUp(); }

            // ---------------------------------------------------------------- the farmer
            Vector3 dir;
            if (T < TRun) { Put(pl.transform, Vector3.Lerp(runFrom, runTo, L(0.2f, TRun, T)), Vector3.forward); pl.cineMove = T > 0.2f ? 1f : 0f; }
            else if (T < TDoor) { float k = L(TRun, TRun + 0.6f, T); Put(pl.transform, Vector3.Lerp(runTo, standP, k), k < 1f ? standP - runTo : doorAt - standP + Vector3.forward * 2f); pl.cineMove = k < 1f ? 0.9f : 0f; }
            else if (T < TWalk) { Put(pl.transform, standP, T < TGirl + 0.5f ? (doorAt - standP) + Vector3.forward * 2f : standG - standP); pl.cineMove = 0; }
            else if (T < THop) { float k = L(TWalk, THop - 0.15f, T); Put(pl.transform, Along(walkP, k, out dir), dir); pl.cineMove = k < 1f ? 0.85f : 0f; }
            else
            {
                float k = L(THop, THop + 0.55f, T);
                Vector3 deck = lh.ship.TransformPoint(DeckA);
                Vector3 p = Vector3.Lerp(hopP + Vector3.up * 0.1f, deck, k); p.y += Mathf.Sin(k * Mathf.PI) * 0.9f;
                Put(pl.transform, p, k < 1f ? deck - hopP : Vector3.back, false);
                pl.cineMove = 0; pl.cinePose = k >= 1f ? Character.Pose.Wave : Character.Pose.Normal;
            }

            // ---------------------------------------------------------------- the keys and the door
            while (keysSent < keys && T > TKeys + keysSent * (1.5f / keys))
            {
                bool last = ++keysSent == keys;
                Fx.Fly(Models.Key, Mats.Shiny, pl.Chest, () => lh.LockPos, 0.5f, 0.9f, 1.3f, () => { Sfx.Gem(); Fx.Sparkle(lh.LockPos, Mats.Hex(0xFFD23F), last ? 14 : 3, 0.25f); });
            }
            if (!opened && T > TOpen) { opened = true; Sfx.Unlock(); g.rig.Shake(0.12f); Fx.Confetti(lh.LockPos, 24); }
            if (opened) lh.door.localRotation = Quaternion.Euler(0, 105f * Tw.OutBack(L(TOpen, TOpen + 0.6f, T)), 0);

            // ---------------------------------------------------------------- the girl
            if (!girlOut && T > TGirl) { girlOut = true; Tw.Pop(girl.transform, 0.92f, 0.35f); Sfx.Pop(1.2f); }
            if (girlOut)
            {
                if (T < TJoy) { Put(girl.transform, Vector3.Lerp(doorAt + new Vector3(0, 0, 0.25f), standG, L(TGirl, TJoy, T)), Vector3.back); girl.move01 = 0.8f; }
                else if (T < TWalk) { Put(girl.transform, standG, standP - standG); girl.move01 = 0; }
                else if (T < THop) { float k = L(TWalk + 0.25f, THop, T); Put(girl.transform, Along(walkG, k, out dir), dir); girl.move01 = k > 0 && k < 1f ? 0.85f : 0f; }
                else
                {
                    float k = L(THop + 0.3f, THop + 0.85f, T);
                    Vector3 deck = lh.ship.TransformPoint(DeckB);
                    Vector3 p = Vector3.Lerp(hopG + Vector3.up * 0.1f, deck, k); p.y += Mathf.Sin(k * Mathf.PI) * 0.9f;
                    Put(girl.transform, p, k < 1f ? deck - hopG : Vector3.back, false);
                    girl.move01 = 0; girl.pose = k >= 1f ? Character.Pose.Wave : Character.Pose.Normal;
                    if (k >= 1f && !aboard) { aboard = true; Sfx.Splash(); Fx.Confetti(deck + Vector3.up, 30); }
                }
            }
            // they are happy to see each other: a jump each, and hearts
            if (T > TJoy && T < TWalk)
            {
                if (!joy) { joy = true; pl.ch.Punch(); girl.Punch(); Sfx.Quest(); Fx.Confetti((standP + standG) * 0.5f + Vector3.up * 1.2f, 40); }
                float j = Mathf.Abs(Mathf.Sin((T - TJoy) * 5.2f)) * 0.3f * (1f - L(TJoy + 1.6f, TJoy + 2.2f, T));
                pl.transform.position = new Vector3(standP.x, w.GroundY(standP) + j, standP.z); girl.transform.position = new Vector3(standG.x, w.GroundY(standG) + j * 0.9f, standG.z);
                heartT -= dt;
                if (heartT <= 0)
                {
                    heartT = 0.22f;
                    Vector3 from = (standP + standG) * 0.5f + new Vector3(Random.Range(-0.5f, 0.5f), 1.3f, Random.Range(-0.2f, 0.2f));
                    Vector3 to = from + new Vector3(Random.Range(-0.5f, 0.5f), 1.9f, 0);
                    Fx.Fly(Models.Heart, Mats.Toon, from, () => to, 1.1f, 0.2f, 0.85f);
                }
            }
            // fireworks over the lighthouse as they sail
            if (T > TSail)
            {
                fireT -= dt;
                if (fireT <= 0) { fireT = 0.55f; Fx.Confetti(lh.LampPos + new Vector3(Random.Range(-3f, 3f), Random.Range(0.5f, 2.5f), Random.Range(-1f, 1f)), 36); if (Random.value < 0.5f) Sfx.Pop(0.8f); }
            }

            // ---------------------------------------------------------------- the camera's shots
            Vector3 pp = pl.transform.position;
            if (T < TRun)            // behind the farmer as he runs up the long bridge; the camera turns to the lighthouse ahead
            {
                float k = S(0, TRun, T);
                g.rig.Cine(new Vector3(pp.x + 2.4f, 5.4f - 1.2f * k, pp.z - 8.5f + 1.5f * k), Vector3.Lerp(new Vector3(pp.x, 1.6f, pp.z + 7f), new Vector3(tower.x, 3.4f, tower.z), 0.2f + 0.55f * k), 52f);
            }
            else if (T < TShip)      // at the door, moving in (the farmer runs into the picture from the bridge)
            {
                float k = S(TRun, TJoy + 0.6f, T);
                g.rig.Cine(Vector3.Lerp(doorAt + new Vector3(2.6f, 4.1f, -8.6f), doorAt + new Vector3(0.9f, 2.5f, -5.1f), k), Vector3.Lerp(new Vector3(doorAt.x + 0.6f, 2.4f, tower.z), new Vector3(doorAt.x, 1.15f, doorAt.z - 0.5f), k), 50f);
            }
            else if (T < TSail)      // the pier from the south: the ship comes in, the two walk out to it
            {
                float k = S(TShip, TSail, T);
                g.rig.Cine(Vector3.Lerp(pierIn + new Vector3(1.4f, 8.6f, -12.8f), pierIn + new Vector3(0.2f, 6.4f, -10.4f), k), Vector3.Lerp(pierIn + new Vector3(0.2f, 1.2f, 0), pierIn + new Vector3(-1.9f, 1.2f, 0.4f), k), 56f);
            }
            else                     // they sail away to the north; the lighthouse shines beside them
            {
                float k = S(TSail, TCard, T), mid = (tower.x + berth.x) * 0.5f;
                g.rig.Cine(Vector3.Lerp(new Vector3(mid, 7.5f, tower.z - 18.7f), new Vector3(mid - 0.4f, 11.5f, tower.z - 23.7f), k), Vector3.Lerp(new Vector3(mid, 2.2f, tower.z - 0.2f), new Vector3(mid - 0.2f, 4.6f, tower.z + 9.8f), k), 60f);
            }

            // ---------------------------------------------------------------- the words
            string want = T < TRun ? "end_1" : T < TOpen + 0.7f ? "end_2" : T < TShip ? "end_3" : T < TSail ? "end_4" : "end_5";
            if (want != cap) { cap = want; g.hud.CineCaption(Loc.T(want)); }
            g.hud.CineVeil(0.62f * S(TFade, TCard, T));
            yield return null;
        }

        // ---------------------------------------------------------------- the card (a skip lands here too)
        g.hud.CineVeil(0.62f);
        g.hud.CineCaption("");
        bool go = false;
        g.hud.CineCard(first ? Balance.EndingGems : 0, () => go = true);
        float sailed = Mathf.Max(0, T - TSail);
        while (!go)
        {
            // the picture behind the card keeps moving a little: the ship sails on, the fireworks go on
            float dt = Time.deltaTime; Clock += dt;
            if (!skip)
            {
                sailed += dt;
                lh.ship.position = new Vector3(berth.x, berth.y, berth.z + 0.55f * sailed * sailed + 0.6f * sailed);
                pl.transform.position = lh.ship.TransformPoint(DeckA); girl.transform.position = lh.ship.TransformPoint(DeckB);
                fireT -= dt;
                if (fireT <= 0) { fireT = 0.7f; Fx.Confetti(lh.LampPos + new Vector3(Random.Range(-3f, 3f), Random.Range(0.5f, 2.5f), 0), 30); }
            }
            yield return null;
        }
        Finish();
    }

    /// <summary>Back to the game: the farmer stands in front of the lighthouse, the girl beside the door, the ship at the pier.</summary>
    void Finish()
    {
        if (first) { Save.D.ended = true; g.AddGems(Balance.EndingGems); }
        Save.D.ended = true; Save.Dirty();
        lh.scripted = false;
        lh.Sync();
        Vector3 home = lh.DoorPos + new Vector3(-0.55f, 0, -1.4f);
        pl.transform.position = w.Move(home, home, 0.3f); pl.transform.rotation = Quaternion.Euler(0, 180, 0);
        pl.cinePose = Character.Pose.Normal; pl.cineMove = 0;
        DayNight.Frozen = wasFrozen; if (wasFrozen) DayNight.Hour = hourWas;
        g.hud.CineClose();
        g.rig.EndCine();
        g.state = Game.State.Playing; InputCtl.Locked = false;
        Running = false;
        Fx.Confetti(pl.Chest + Vector3.up, 40);
        Sfx.Unlock();
    }
}
