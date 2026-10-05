using System.Collections.Generic;
using UnityEngine;

/// <summary>What a character wears: outfit colours, hat and accessory.</summary>
public struct Look
{
    public uint shirt, pants, hair;
    public int hat, acc;
    public string tr, en;
    public Look(string tr, string en, uint shirt, uint pants, uint hair, int hat, int acc) { this.tr = tr; this.en = en; this.shirt = shirt; this.pants = pants; this.hair = hair; this.hat = hat; this.acc = acc; }
}

/// <summary>Procedurally built and animated little farmer (player, workers, sellers).</summary>
public class Character : MonoBehaviour
{
    public enum Pose { Normal, Shake, Sit, Wave, Fish }

    /// <summary>Unlockable outfits. Index 0 is the starting one.</summary>
    public static readonly Look[] Costumes =
    {
        new Look("Çiftçi", "Farmer", 0xF2554D, 0x3B6FD9, 0x7A4A24, 0, 0),
        new Look("Kovboy", "Cowboy", 0xD9A866, 0x5A4632, 0x4B2C16, 1, 3),
        new Look("Denizci", "Sailor", 0xFFFFFF, 0x2B4FA8, 0xF2C94C, 2, 0),
        new Look("Şef", "Chef", 0xFFFFFF, 0x3A3F4B, 0x2B2B38, 4, 6),
        new Look("Korsan", "Pirate", 0x2B2B38, 0x8A2F2F, 0x2B2B38, 5, 8),
        new Look("Kral", "King", 0x8E44EE, 0xF2C94C, 0x7A4A24, 3, 5),
        new Look("Parti", "Party", 0xFF6FA3, 0x35C6F7, 0xF2C94C, 6, 4),
        new Look("Beyefendi", "Gentleman", 0x3A3F4B, 0x23262E, 0x4B2C16, 7, 4),
        new Look("Kışlık", "Winter", 0xFFFFFF, 0x4A5568, 0xE8721A, 8, 3),
        new Look("Bahar", "Spring", 0x7BD957, 0xF7B7D2, 0xF2C94C, 9, 7),
        new Look("DJ", "DJ", 0xFFB830, 0x1E1A24, 0x2B2B38, 10, 2),
        new Look("Viking", "Viking", 0x9A6235, 0x6B7A8F, 0xE8721A, 11, 6),
        new Look("Profesör", "Professor", 0xE8EEF5, 0x7A5236, 0xB9C6D6, -1, 1),
        new Look("Plajcı", "Beach", 0xFF8A2A, 0x19C3D6, 0x4B2C16, 2, 2),
        new Look("Bahçıvan", "Gardener", 0x4FB56A, 0x8A5A34, 0x7A4A24, 0, 1),
        new Look("Sosyete", "Fancy", 0xF7B7D2, 0xFFFFFF, 0xF2C94C, 9, 5),
    };

    /// <summary>Work clothes for the hired hands: their own set, separate from the player's costumes.
    /// The shirt colour is ignored; workers keep the colour of their crop.</summary>
    public static readonly Look[] WorkerOutfits =
    {
        new Look("Hasır Şapka", "Straw Hat", 0, 0x8A5A34, 0x4B2C16, 0, 0),
        new Look("Kasket", "Flat Cap", 0, 0x2B4FA8, 0x2B2B38, 2, 0),
        new Look("Bandana", "Bandana", 0, 0x5A4632, 0x2B2B38, 5, 3),
        new Look("Bere", "Beanie", 0, 0x6B7A8F, 0xE8721A, 8, 0),
        new Look("Gözlüklü", "Glasses", 0, 0x3A3F4B, 0x7A4A24, -1, 1),
        new Look("Usta", "Foreman", 0, 0x23262E, 0x4B2C16, 7, 6),
        new Look("Müzisyen", "Music Fan", 0, 0x1E6F6A, 0xF2C94C, 10, 2),
        new Look("Çiçekçi", "Florist", 0, 0x8E5AA8, 0xF2C94C, 9, 7),
    };

    const uint Skin = 0xFFD2A6;

    public Transform body, head, armL, armR, legL, legR, back, hatSlot, hand;
    public Pose pose;
    public float move01;          // 0 idle .. 1 full run, set by whoever drives the character
    public float workT;           // > 0 while swinging an arm (planting, cutting)
    public Vector3 seat;          // extra body offset while sitting on a vehicle

    float phase, idleT, punchT;
    Vector3 bodyBase;
    readonly List<GameObject> parts = new List<GameObject>();
    float shakeKick;
    static Material charMat;

    static Mesh Part(string key, System.Action<MeshB> f) { return Models.Get("char_" + key, f); }

    public static Character Create(string name, Look look, float scale = 1f)
    {
        var root = new GameObject(name);
        var ch = root.AddComponent<Character>();
        ch.Build();
        ch.Dress(look);
        root.transform.localScale = Vector3.one * scale;
        return ch;
    }

    Transform Bone(string n, Transform parent, Vector3 pos)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    void Build()
    {
        bodyBase = new Vector3(0, 0.46f, 0);
        body = Bone("body", transform, bodyBase);
        head = Bone("head", body, new Vector3(0, 0.56f, 0));
        armL = Bone("armL", body, new Vector3(-0.275f, 0.37f, 0));
        armR = Bone("armR", body, new Vector3(0.275f, 0.37f, 0));
        legL = Bone("legL", body, new Vector3(-0.11f, 0.02f, 0));
        legR = Bone("legR", body, new Vector3(0.11f, 0.02f, 0));
        back = Bone("back", body, new Vector3(0, 0.22f, -0.3f));
        hatSlot = Bone("hat", head, new Vector3(0, 0.3f, 0));
        hand = Bone("hand", armR, new Vector3(0, -0.34f, 0.02f));
        idleT = Random.value * 10f;
    }

    void Add(Transform bone, Mesh mesh, Material mat)
    {
        parts.Add(Models.Make("part", mesh, mat, bone));
    }

    /// <summary>(Re)builds the visible meshes for an outfit.</summary>
    public void Dress(Look l)
    {
        foreach (var p in parts) Destroy(p);
        parts.Clear();
        if (charMat == null) { charMat = Mats.Char(Color.white); charMat.SetColor("_OutlineColor", new Color(0.2f, 0.12f, 0.16f, 1)); }
        int layer = gameObject.layer;

        Add(body, Part("torso" + l.shirt + "_" + l.pants, b =>
        {
            b.C(l.pants); b.Capsule(new Vector3(0, 0.1f, 0), new Vector3(0, 0.2f, 0), 0.2f, 0.215f, 14, 4);
            b.C(l.shirt); b.Capsule(new Vector3(0, 0.22f, 0), new Vector3(0, 0.36f, 0), 0.214f, 0.225f, 14, 4);
            // dungaree bib and straps
            b.C(l.pants); b.RBox(new Vector3(0, 0.3f, 0.2f), new Vector3(0.2f, 0.17f, 0.05f), 0.02f, 1);
            for (int s = -1; s <= 1; s += 2) b.Capsule(new Vector3(s * 0.085f, 0.36f, 0.2f), new Vector3(s * 0.12f, 0.52f, 0.06f), 0.022f, 0.022f, 5, 1);
        }), charMat);
        Add(head, Part("head" + l.hair, b =>
        {
            b.C(Skin); b.Sphere(new Vector3(0, 0.15f, 0), 0.215f, 18, 12);
            b.C(l.hair); b.Sphere(new Vector3(0, 0.2f, -0.05f), new Vector3(0.224f, 0.19f, 0.215f), 16, 10);
            b.Sphere(new Vector3(0, 0.31f, 0.1f), new Vector3(0.13f, 0.07f, 0.09f), 10, 6);
        }), charMat);
        Add(head, Part("face", b =>
        {
            b.C(0x1E1A24);
            for (int s = -1; s <= 1; s += 2) b.Sphere(new Vector3(s * 0.085f, 0.17f, 0.186f), new Vector3(0.03f, 0.042f, 0.02f), 8, 6);
            b.C(0xFFFFFF);
            for (int s = -1; s <= 1; s += 2) b.Sphere(new Vector3(s * 0.085f + 0.01f, 0.185f, 0.203f), 0.011f, 5, 4);
            b.C(0xFF9E8F);
            for (int s = -1; s <= 1; s += 2) b.Sphere(new Vector3(s * 0.14f, 0.1f, 0.158f), new Vector3(0.035f, 0.022f, 0.012f), 6, 4);
        }), Mats.Toon);
        Mesh arm = Part("arm" + l.shirt, b =>
        {
            b.C(l.shirt); b.Capsule(Vector3.zero, new Vector3(0, -0.17f, 0), 0.082f, 0.078f, 10, 3);
            b.C(Skin); b.Capsule(new Vector3(0, -0.17f, 0), new Vector3(0, -0.33f, 0), 0.07f, 0.072f, 10, 3);
        });
        Mesh leg = Part("leg" + l.pants, b =>
        {
            b.C(l.pants); b.Capsule(Vector3.zero, new Vector3(0, -0.3f, 0), 0.092f, 0.086f, 10, 3);
            b.C(0x5A3A22); b.Sphere(new Vector3(0, -0.385f, 0.03f), new Vector3(0.095f, 0.07f, 0.13f), 10, 6);
        });
        Add(armL, arm, charMat); Add(armR, arm, charMat);
        Add(legL, leg, charMat); Add(legR, leg, charMat);
        if (l.hat >= 0)
        {
            var h = Models.Make("hatMesh", Models.Hat(l.hat), l.hat == 3 ? Mats.Shiny : Mats.Toon, hatSlot);
            h.transform.localRotation = Quaternion.Euler(-6, 0, 0);
            parts.Add(h);
        }
        if (l.acc > 0)
        {
            bool neck = l.acc >= 3 && l.acc <= 5;
            parts.Add(Models.Make("acc", Models.Acc(l.acc), l.acc == 5 ? Mats.Shiny : Mats.Toon, neck ? body : head));
        }
        if (layer != 0) SetLayer(layer);
    }

    public void SetLayer(int layer)
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    public void Punch() { punchT = 1f; }
    public void Kick() { shakeKick = 1f; }

    /// <summary>Applies the current pose immediately (used when rendering icons).</summary>
    public void Refresh() { LateUpdate(); }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        idleT += dt;
        float m = Mathf.Clamp01(move01);
        phase += dt * Mathf.Lerp(5f, 15f, m);
        workT = Mathf.Max(0, workT - dt);
        punchT = Mathf.Max(0, punchT - dt * 5f);
        shakeKick = Mathf.Max(0, shakeKick - dt * 4f);

        float swing = Mathf.Sin(phase) * 48f * m;
        float breath = Mathf.Sin(idleT * 2.2f);
        Vector3 bp = bodyBase;
        Quaternion br = Quaternion.identity;
        Quaternion aL, aR, lL, lR;

        switch (pose)
        {
            case Pose.Shake:
            {
                float w = Mathf.Sin(idleT * 26f) * (3f + 9f * shakeKick);
                br = Quaternion.Euler(14f + w, 0, 0);
                aL = Quaternion.Euler(-95f + w * 2f, 0, 14f);
                aR = Quaternion.Euler(-95f - w * 2f, 0, -14f);
                lL = Quaternion.Euler(-16f, 0, -4f);
                lR = Quaternion.Euler(20f, 0, 4f);
                break;
            }
            case Pose.Sit:
            {
                bp.y -= 0.06f;
                float pedal = Mathf.Sin(idleT * 12f) * 26f * Mathf.Max(m, 0.15f);
                br = Quaternion.Euler(16f, 0, 0);
                aL = Quaternion.Euler(-62f, 0, 10f);
                aR = Quaternion.Euler(-62f, 0, -10f);
                lL = Quaternion.Euler(-52f + pedal, 0, -9f);
                lR = Quaternion.Euler(-52f - pedal, 0, 9f);
                break;
            }
            case Pose.Fish:
            {
                br = Quaternion.Euler(-4f, 0, 0);
                aL = Quaternion.Euler(-20f, 0, -9f);
                aR = Quaternion.Euler(-68f + Mathf.Sin(idleT * 2.5f) * 3f + shakeKick * 40f, 0, -6f);
                lL = lR = Quaternion.identity;
                break;
            }
            case Pose.Wave:
            {
                br = Quaternion.Euler(0, 0, Mathf.Sin(idleT * 3f) * 2f);
                aL = Quaternion.Euler(0, 0, -9f - breath * 2f);
                aR = Quaternion.Euler(0, 0, 150f + Mathf.Sin(idleT * 9f) * 22f);
                lL = lR = Quaternion.identity;
                bp.y += breath * 0.006f;
                break;
            }
            default:
            {
                bp.y += Mathf.Abs(Mathf.Sin(phase)) * 0.06f * m + breath * 0.006f * (1 - m);
                br = Quaternion.Euler(11f * m, 0, Mathf.Sin(phase) * 4f * m);
                aL = Quaternion.Euler(-swing * 0.95f, 0, -9f - breath * 1.5f * (1 - m));
                aR = Quaternion.Euler(swing * 0.95f, 0, 9f + breath * 1.5f * (1 - m));
                lL = Quaternion.Euler(swing, 0, 0);
                lR = Quaternion.Euler(-swing, 0, 0);
                if (workT > 0)
                {
                    float sw = Mathf.Sin(idleT * 22f);
                    aR = Quaternion.Euler(-70f + sw * 38f, 0, -6f);
                    br *= Quaternion.Euler(8f + sw * 4f, 0, 0);
                }
                break;
            }
        }

        float p = Mathf.Sin(punchT * Mathf.PI) * 0.16f;
        body.localScale = new Vector3(1 + p, 1 - p * 0.7f + breath * 0.012f, 1 + p);
        body.localPosition = bp + seat;
        body.localRotation = br;
        armL.localRotation = aL; armR.localRotation = aR;
        legL.localRotation = lL; legR.localRotation = lR;
    }
}

/// <summary>The wobbly tower of produce carried on a character's back.</summary>
public class StackView : MonoBehaviour
{
    const int MaxShown = 14;
    const float Step = 0.2f;

    readonly List<Transform> shown = new List<Transform>();
    readonly List<Item> types = new List<Item>();
    readonly List<Vector3> lag = new List<Vector3>();
    Vector3 lastPos;
    Vector3 vel;

    public Vector3 TopWorld => transform.TransformPoint(new Vector3(0, Mathf.Min(shown.Count, MaxShown) * Step + 0.1f, 0));

    public static Material MatFor(Item i) { return Mats.Toon; }

    public void Sync(List<Item> items)
    {
        int want = Mathf.Min(items.Count, MaxShown);
        int offset = items.Count - want;
        // drop extra / mismatched from the top
        int same = 0;
        while (same < shown.Count && same < want && types[same] == items[offset + same]) same++;
        for (int i = shown.Count - 1; i >= same; i--)
        {
            Destroy(shown[i].gameObject);
            shown.RemoveAt(i); types.RemoveAt(i); lag.RemoveAt(i);
        }
        for (int i = same; i < want; i++)
        {
            Item it = items[offset + i];
            var go = Models.Make("stack", Models.ItemMesh(it), MatFor(it), transform);
            go.transform.localPosition = new Vector3(0, i * Step + 0.06f, 0);
            go.transform.localRotation = Quaternion.Euler(0, (i * 47) % 360, 0);
            Tw.Pop(go.transform, 1.1f, 0.25f);
            shown.Add(go.transform); types.Add(it); lag.Add(Vector3.zero);
        }
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 1e-4f);
        Vector3 wv = (transform.position - lastPos) / dt;
        lastPos = transform.position;
        vel = Vector3.Lerp(vel, transform.InverseTransformDirection(wv), 1 - Mathf.Exp(-10f * dt));
        for (int i = 0; i < shown.Count; i++)
        {
            float h = i + 1;
            Vector3 target = new Vector3(-vel.x, 0, -vel.z) * (0.0045f * h * h * 0.35f);
            target = Vector3.ClampMagnitude(target, 0.06f * h);
            lag[i] = Vector3.Lerp(lag[i], target, 1 - Mathf.Exp(-9f * dt));
            float sway = Mathf.Sin(Time.time * 2.4f + i * 0.5f) * 0.004f * h;
            shown[i].localPosition = new Vector3(lag[i].x + sway, i * Step + 0.06f, lag[i].z);
        }
    }
}
