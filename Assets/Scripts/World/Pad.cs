using UnityEngine;
using UnityEngine.UI;

public enum Cur { Coin, Block }

/// <summary>A purchase zone floating on the water: stand next to it to pour coins (or land blocks) in.</summary>
public class Pad : MonoBehaviour
{
    public string id;
    public int cost, paid, reward;
    public Cur cur;
    public const float Reach = 2.0f;

    public string title = "";
    Text label;
    Transform sign;
    Transform frame, icon;
    Material fillMat;
    float acc, rate, flyT, stand, hover, lockT;
    bool shut;
    bool done;

    public int Remaining => cost - paid;
    public bool Affordable => (cur == Cur.Coin ? Save.D.coins : Save.D.blocks) >= Remaining;
    public Vector3 Pos => transform.position;
    public Vector3 signAt; public float signW;      // where the signpost's board is and how wide (world units; 0 = no sign)

    public static Pad Create(Transform parent, string id, Vector3 pos, int cost, Cur cur, int reward, bool onLand = false, string title = null, Sprite sign = null)
    {
        var go = new GameObject("Pad_" + id);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, onLand ? 0.05f + pos.y : pos.y != 0f ? pos.y : Island.WaterY + 0.04f, pos.z);     // (pos.y: the height of a pier's planks)
        var p = go.AddComponent<Pad>();
        p.id = id; p.cost = cost; p.cur = cur; p.reward = reward; p.title = title ?? "";
        p.paid = Mathf.Min(Save.PadPaid(id), cost - 1);

        p.fillMat = new Material(Mats.Flat);
        p.fillMat.SetColor("_Tint", new Color(1, 1, 1, 0.14f));
        Models.Make("fill", Models.PadFill, p.fillMat, go.transform, false);
        p.frame = Models.Make("frame", Models.PadFrame, Mats.Flat, go.transform, false).transform;
        p.frame.localPosition = new Vector3(0, 0.01f, 0);

        var cvGo = new GameObject("label");
        cvGo.transform.SetParent(go.transform, false);
        var cv = cvGo.AddComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)cvGo.transform;
        rt.sizeDelta = new Vector2(400, 160);
        rt.localScale = Vector3.one * 0.0052f;
        rt.localRotation = Quaternion.Euler(90, 0, 0);
        rt.localPosition = new Vector3(0, 0.03f, 0.32f);
        var tg = new GameObject("t");
        tg.transform.SetParent(cvGo.transform, false);
        p.label = tg.AddComponent<Text>();
        p.label.font = UIKit.Font; p.label.fontSize = 132; p.label.alignment = TextAnchor.MiddleCenter;
        p.label.color = Color.white; p.label.raycastTarget = false;
        p.label.horizontalOverflow = HorizontalWrapMode.Overflow; p.label.verticalOverflow = VerticalWrapMode.Overflow;
        ((RectTransform)tg.transform).sizeDelta = new Vector2(400, 160);

        var ic = cur == Cur.Coin ? Models.Make("icon", Models.Coin, Mats.Shiny, go.transform, false) : Models.Make("icon", Models.Block, Mats.Toon, go.transform, false);
        p.icon = ic.transform;
        p.icon.localPosition = new Vector3(0, 0.16f, -0.36f);
        p.icon.localRotation = cur == Cur.Coin ? Quaternion.Euler(-22, 0, 12) : Quaternion.Euler(0, 25, 0);
        p.icon.localScale = Vector3.one * (cur == Cur.Coin ? 1.75f : 1.25f);
        // signpost that says what this purchase is
        if (!string.IsNullOrEmpty(title))
        {
            float h = onLand ? 1.45f : 2.0f;
            var post = Models.Make("post", Models.SignPost, Mats.Toon, go.transform, false);
            post.transform.localPosition = new Vector3(0, 0, 0.75f);
            post.transform.localScale = new Vector3(1, h, 1);
            var sg = new GameObject("sign");
            sg.transform.SetParent(go.transform, false);
            var scv = sg.AddComponent<Canvas>();
            scv.renderMode = RenderMode.WorldSpace; scv.sortingOrder = 4;
            var srt = (RectTransform)sg.transform;
            srt.sizeDelta = new Vector2(900, 120);
            srt.localScale = Vector3.one * 0.0082f;
            srt.localPosition = new Vector3(0, h + 0.3f, 0.75f);
            float iw = sign != null ? 92f : 0f;
            bool longTitle = title.Length > 15;            // a long name is written smaller, so that its board does not reach into a neighbour's
            float w = 76f + iw + title.Length * (longTitle ? 22f : 27f);
            var bg = UIKit.Panel("bg", srt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, 100), new Color32(0xF6, 0xDD, 0xA8, 255), 26);
            var rim = UIKit.Panel("rim", bg.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w - 12, 88), UIKit.Cream, 22);
            if (sign != null) UIKit.Icon("i", rim.transform, sign, new Vector2(-w * 0.5f + 62f, 0), 80);
            UIKit.Label("t", rim.transform, title, longTitle ? 38 : 46, UIKit.Ink, TextAnchor.MiddleCenter, new Vector2(iw * 0.5f - 2f, 2), new Vector2(w, 90));
            p.sign = srt;
            p.signAt = srt.position; p.signW = w * 0.0082f;
        }
        p.Refresh();
        return p;
    }

    void Refresh()
    {
        label.text = cur == Cur.Coin ? Loc.Num(Remaining) : paid + "/" + cost;
    }

    void Update()
    {
        if (sign != null && Game.I.rig != null) sign.rotation = Game.I.rig.cam.transform.rotation;
        if (done) return;
        var g = Game.I;
        var pl = g.player;
        float dt = Time.deltaTime;
        Vector3 d = pl.transform.position - transform.position; d.y = 0;
        bool inside = g.state == Game.State.Playing && d.magnitude < Reach;

        hover = Mathf.MoveTowards(hover, inside ? 1 : 0, dt * 6f);
        float pulse = 1f + hover * (0.06f + 0.02f * Mathf.Sin(Time.time * 9f));
        frame.localScale = new Vector3(pulse, 1, pulse);
        fillMat.SetColor("_Tint", new Color(1, 1, 1, 0.14f + hover * 0.2f));
        float bob = Mathf.Sin(Time.time * 2.4f + transform.position.x) * 0.03f;
        icon.localPosition = new Vector3(0, 0.16f + bob + hover * 0.05f, -0.36f);
        if (cur == Cur.Coin) icon.localRotation = Quaternion.Euler(-22, Time.time * 40f, 12);

        // a tutorial lesson that leads the player keeps the other areas shut for now
        bool allowed = Tutorial.PadAllowed(id);
        if (shut != !allowed) { shut = !allowed; label.color = shut ? new Color(1, 1, 1, 0.35f) : Color.white; }
        if (inside && !allowed)
        {
            lockT -= dt;
            if (lockT <= 0f) { lockT = 3f; g.hud.Toast(Loc.T("tut_locked")); }
            stand = 0; acc = 0; rate = 0; return;
        }
        if (!inside) { stand = 0; acc = 0; rate = 0; lockT = 0; return; }
        stand += dt;
        if (stand < 0.2f || pl.Moving) return;

        int have = cur == Cur.Coin ? Save.D.coins : Save.D.blocks;
        if (have <= 0) return;
        rate = Mathf.Min(rate + dt * (cost * 0.9f + 10f), Mathf.Max(14f, cost * 1.6f));
        acc += rate * dt;
        int n = Mathf.Min(Mathf.Min((int)acc, Remaining), have);
        if (n <= 0) return;
        acc -= n;
        g.Spend(cur, n);
        paid += n;
        Save.SetPadPaid(id, paid);
        Refresh();

        flyT -= dt;
        if (flyT <= 0)
        {
            flyT = 0.06f;
            Mesh m = cur == Cur.Coin ? Models.Coin : Models.Block;
            Vector3 target = transform.position + new Vector3(Random.Range(-0.3f, 0.3f), 0.1f, Random.Range(-0.2f, 0.2f));
            Fx.Fly(m, cur == Cur.Coin ? Mats.Shiny : Mats.Toon, pl.Chest, () => target, 0.28f, 1.1f, 0.9f, () => { Sfx.Pay(); });
        }
        if (paid >= cost)
        {
            done = true;
            g.world.CompletePad(this);
        }
    }
}
