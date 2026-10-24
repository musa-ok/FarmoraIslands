using System.Collections.Generic;
using UnityEngine;

/// <summary>What a character wears: outfit colours, hat and accessory.</summary>
public struct Look
{
    public uint shirt, pants, hair;
    public int hat, acc;
    public string tr, en;
    /// <summary>How hard a costume is to draw: 0 not drawn (the starting one, the workers' outfits), 1 rare, 2 epic, 3 legendary.</summary>
    public int rarity;
    /// <summary>Parts of its own on top of the plain farmer (see Character.Special): 0 none, 1 clown, 2 skeleton, 3 king, 4 wizard, 5 ninja, 6 astronaut.</summary>
    public int special;
    /// <summary>Its own skin colour (the skeleton's bone white), or 0 for the usual one.</summary>
    public uint skin;
    public Look(string tr, string en, uint shirt, uint pants, uint hair, int hat, int acc, int rarity = 0, int special = 0, uint skin = 0)
    { this.tr = tr; this.en = en; this.shirt = shirt; this.pants = pants; this.hair = hair; this.hat = hat; this.acc = acc; this.rarity = rarity; this.special = special; this.skin = skin; }
}

/// <summary>Procedurally built and animated little farmer (player, workers, sellers).</summary>
public class Character : MonoBehaviour
{
    public enum Pose { Normal, Shake, Sit, Wave, Fish }

    /// <summary>Unlockable outfits. Index 0 is the starting one; the others are drawn by luck and come in three rarities
    /// (seven rare, five epic, three legendary). The order is the saved order: new ones are appended, none is moved.
    /// (5, the king, also comes with the starter pack.)</summary>
    public static readonly Look[] Costumes =
    {
        new Look("Çiftçi", "Farmer", 0xF2554D, 0x3B6FD9, 0x7A4A24, 0, 0),
        new Look("Kovboy", "Cowboy", 0xD9A866, 0x5A4632, 0x4B2C16, 1, 3, 1),
        new Look("Denizci", "Sailor", 0xFFFFFF, 0x2B4FA8, 0xF2C94C, 2, 0, 1),
        new Look("Şef", "Chef", 0xFFFFFF, 0x3A3F4B, 0x2B2B38, 4, 6, 1),
        new Look("Korsan", "Pirate", 0x2B2B38, 0x8A2F2F, 0x2B2B38, 5, 8, 2),
        new Look("Kral", "King", 0x8E44EE, 0xF2C94C, 0x7A4A24, 3, 0, 3, 3),
        new Look("Palyaço", "Clown", 0xFFD23F, 0x3FA9F5, 0xFF3B3B, -1, 0, 2, 1),
        new Look("Ninja", "Ninja", 0x2A2D38, 0x2A2D38, 0x2A2D38, -1, 0, 2, 5),
        new Look("Kışlık", "Winter", 0xFFFFFF, 0x4A5568, 0xE8721A, 8, 3, 1),
        new Look("Astronot", "Astronaut", 0xF2F4F8, 0xDDE3EC, 0x7A4A24, -1, 0, 2, 6),
        new Look("Büyücü", "Wizard", 0x5B3FD9, 0x5B3FD9, 0xEDEDF5, -1, 0, 3, 4),
        new Look("Viking", "Viking", 0x9A6235, 0x6B7A8F, 0xE8721A, 11, 6, 2),
        new Look("Profesör", "Professor", 0xE8EEF5, 0x7A5236, 0xB9C6D6, -1, 1, 1),
        new Look("Plajcı", "Beach", 0xFF8A2A, 0x19C3D6, 0x4B2C16, 2, 2, 1),
        new Look("Bahçıvan", "Gardener", 0x4FB56A, 0x8A5A34, 0x7A4A24, 0, 1, 1),
        new Look("İskelet", "Skeleton", 0x24212C, 0x24212C, 0xF1EEE0, -1, 0, 3, 2, 0xF1EEE0),
    };
    /// <summary>A look's name in the language being played: Turkish and English are written in the list, the other
    /// languages have theirs under "cos_" + the English name (and fall back to English).</summary>
    public static string NameOf(Look l)
    {
        if (Loc.Lang == 0) return l.tr;
        if (Loc.Lang == 1 || string.IsNullOrEmpty(l.en)) return l.en;
        string key = "cos_" + l.en.ToLowerInvariant().Replace(' ', '_'), own = Loc.T(key);
        return own == key ? l.en : own;
    }

    /// <summary>The colour that stands for a rarity (its frame, its label, its stars): rare blue, epic purple, legendary gold.</summary>
    public static Color RarityColor(int rarity) { return rarity == 3 ? new Color32(0xFF, 0xB3, 0x00, 255) : rarity == 2 ? new Color32(0xA4, 0x52, 0xFF, 255) : rarity == 1 ? new Color32(0x3B, 0x94, 0xFF, 255) : new Color32(0xC9, 0xB8, 0x9A, 255); }

    /// <summary>Work clothes for the hired hands: their own set, separate from the player's costumes. Each is a whole
    /// uniform of a trade (shirt, trousers, hat, accessory); a worker in no uniform wears the colour of their crop.
    /// The order is the saved order (build 42 gave every slot a trade of its own and added the last two).</summary>
    public static readonly Look[] WorkerOutfits =
    {
        new Look("Çiftçi", "Farmhand", 0xF2554D, 0x3B6FD9, 0x4B2C16, 0, 0),
        new Look("Arıcı", "Beekeeper", 0xFFFFFF, 0xEDE6D6, 0x7A4A24, 12, 0),
        new Look("Madenci", "Miner", 0xF28C28, 0x3A3F4B, 0x2B2B38, 13, 6),
        new Look("Çoban", "Rancher", 0xD9A866, 0x5A4632, 0x4B2C16, 1, 3),
        new Look("Fırıncı", "Baker", 0xFFFFFF, 0x3A3F4B, 0x2B2B38, 4, 6),
        new Look("Balıkçı", "Fisher", 0xFFD23F, 0xFFC21C, 0x7A4A24, 14, 0),
        new Look("Kaşif", "Explorer", 0xC9B27A, 0x8A6E45, 0xE8721A, 15, 1),
        new Look("Çiçekçi", "Florist", 0xFF8FB8, 0x8E5AA8, 0xF2C94C, 9, 7),
        new Look("Tamirci", "Mechanic", 0x2B4FA8, 0x2B4FA8, 0x2B2B38, 2, 6),
        new Look("Rock Yıldızı", "Rock Star", 0x2B2B38, 0x1E1A24, 0xF2C94C, 10, 2),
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
        uint skin = l.skin != 0 ? l.skin : Skin;

        Add(body, Part("torso" + l.shirt + "_" + l.pants, b =>
        {
            b.C(l.pants); b.Capsule(new Vector3(0, 0.1f, 0), new Vector3(0, 0.2f, 0), 0.2f, 0.215f, 14, 4);
            b.C(l.shirt); b.Capsule(new Vector3(0, 0.22f, 0), new Vector3(0, 0.36f, 0), 0.214f, 0.225f, 14, 4);
            // dungaree bib and straps
            b.C(l.pants); b.RBox(new Vector3(0, 0.3f, 0.2f), new Vector3(0.2f, 0.17f, 0.05f), 0.02f, 1);
            for (int s = -1; s <= 1; s += 2) b.Capsule(new Vector3(s * 0.085f, 0.36f, 0.2f), new Vector3(s * 0.12f, 0.52f, 0.06f), 0.022f, 0.022f, 5, 1);
        }), charMat);
        Add(head, Part("head" + l.hair + "_" + skin, b =>
        {
            b.C(skin); b.Sphere(new Vector3(0, 0.15f, 0), 0.215f, 18, 12);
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
        Mesh arm = Part("arm" + l.shirt + "_" + skin, b =>
        {
            b.C(l.shirt); b.Capsule(Vector3.zero, new Vector3(0, -0.17f, 0), 0.082f, 0.078f, 10, 3);
            b.C(skin); b.Capsule(new Vector3(0, -0.17f, 0), new Vector3(0, -0.33f, 0), 0.07f, 0.072f, 10, 3);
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
        if (l.special != 0) Special(l);
        if (layer != 0) SetLayer(layer);
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    /// <summary>The parts that make a special costume what it is, added over the plain farmer in its colours.
    /// (Head parts sit in the head's space: its ball is 0.215 round about (0, 0.15, 0) and the face looks along +Z.
    /// Body parts: the trunk runs from y 0.1 to 0.36, about 0.22 thick. An arm hangs from 0 down to -0.33, a leg to -0.39.)</summary>
    void Special(Look l)
    {
        switch (l.special)
        {
            case 1:     // ---- the clown: a curly red wig, a red nose, a painted smile, a little hat, a ruff, big buttons, huge shoes
                Add(head, Part("sp_clown_head", b =>
                {
                    b.C(0xFF3B3B);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Sphere(V(s * 0.215f, 0.17f, -0.02f), 0.115f, 10, 8); b.Sphere(V(s * 0.19f, 0.3f, -0.03f), 0.105f, 10, 8);
                        b.Sphere(V(s * 0.22f, 0.05f, -0.03f), 0.09f, 10, 8); b.Sphere(V(s * 0.1f, 0.37f, -0.03f), 0.095f, 10, 8);
                    }
                    b.Sphere(V(0, 0.3f, -0.17f), 0.11f, 10, 8); b.Sphere(V(0, 0.15f, -0.2f), 0.11f, 10, 8);
                    b.Sphere(V(0, 0.118f, 0.222f), 0.05f, 12, 8);                                                       // the nose
                    b.C(0xFFFFFF); b.Sphere(V(0, 0.045f, 0.178f), V(0.105f, 0.05f, 0.04f), 12, 6);                       // white round the mouth
                    b.C(0xE5263A); b.Sphere(V(0, 0.04f, 0.2f), V(0.07f, 0.02f, 0.022f), 10, 5);                          // the smile
                    for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.072f, 0.056f, 0.196f), 0.02f, 6, 5);
                    b.C(0x3FA9F5); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.085f, 0.235f, 0.176f), V(0.022f, 0.036f, 0.016f), 6, 5);      // blue marks over the eyes
                    b.Push(V(0.09f, 0.4f, 0.02f), V(-8, 0, -22));                                                         // the little hat, askew
                    b.C(0x3FA9F5); b.Cyl(V(0, 0, 0), 0.085f, 0.012f, 0.19f, 12, false, true);
                    b.C(0xFFD23F); b.Torus(V(0, 0.012f, 0), 0.084f, 0.02f, 12, 5); b.Sphere(V(0, 0.2f, 0), 0.035f, 8, 6);
                    b.Pop();
                }), Mats.Toon);
                Add(body, Part("sp_clown_body", b =>
                {
                    uint[] ruff = { 0xFFFFFF, 0xE5263A, 0xFFFFFF, 0x3FA9F5 };
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.PI / 6f;
                        b.C(ruff[k % 4]); b.Sphere(V(Mathf.Sin(a) * 0.2f, 0.5f, Mathf.Cos(a) * 0.2f), V(0.075f, 0.045f, 0.075f), 8, 6);
                    }
                    b.C(0xE5263A); b.Sphere(V(0, 0.4f, 0.235f), 0.04f, 8, 6);
                    b.C(0x3FA9F5); b.Sphere(V(0, 0.3f, 0.245f), 0.04f, 8, 6);
                    b.C(0x4FD06A); b.Sphere(V(0, 0.2f, 0.235f), 0.04f, 8, 6);
                }), charMat);
                Mesh shoe = Part("sp_clown_shoe", b =>
                {
                    b.C(0xE5263A); b.Sphere(V(0, -0.375f, 0.075f), V(0.125f, 0.09f, 0.2f), 12, 8);
                    b.C(0xFFD23F); b.Sphere(V(0, -0.335f, 0.2f), 0.05f, 8, 6);
                });
                Add(legL, shoe, charMat); Add(legR, shoe, charMat);
                break;

            case 2:     // ---- the skeleton: a skull with hollow, glowing eyes and a row of teeth; ribs, a spine and bones painted on the black
                Add(head, Part("sp_skel_head", b =>
                {
                    b.C(0xF1EEE0);
                    for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.14f, 0.1f, 0.158f), V(0.045f, 0.032f, 0.02f), 8, 5);          // (over the rosy cheeks)
                    b.Sphere(V(0, 0.01f, 0.13f), V(0.15f, 0.085f, 0.1f), 12, 8);                                               // the jaw
                    b.C(0x17141C);
                    for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.088f, 0.17f, 0.172f), V(0.066f, 0.074f, 0.045f), 12, 8);       // the sockets
                    b.Push(V(0, 0.09f, 0.207f), V(0, 0, 0)); b.Cyl(V(0, -0.02f, 0), 0.03f, 0.004f, 0.05f, 3, false, true, false); b.Pop();   // the nose hole
                    b.Box(V(0, 0.022f, 0.214f), V(0.19f, 0.012f, 0.02f));                                                       // between the teeth
                    b.C(0xFFFFFF);
                    for (int k = -3; k <= 3; k++) b.RBox(V(k * 0.027f, 0.022f, 0.206f), V(0.022f, 0.058f, 0.03f), 0.006f, 1);       // the teeth
                    b.C(0x7CFFB2);
                    for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.088f, 0.168f, 0.208f), 0.02f, 8, 6);                          // a light deep in each socket
                    b.C(0x17141C); b.Capsule(V(-0.02f, 0.33f, 0.12f), V(0.05f, 0.25f, 0.19f), 0.007f, 0.004f, 4, 1);                 // a crack in the skull
                }), Mats.Toon);
                Add(body, Part("sp_skel_body", b =>
                {
                    b.C(0xF1EEE0);
                    b.Capsule(V(0, 0.14f, 0.226f), V(0, 0.5f, 0.2f), 0.024f, 0.022f, 6, 2);                                     // the spine
                    for (int k = 0; k < 4; k++)
                    {
                        float y = 0.245f + k * 0.062f, wide = 0.165f - k * 0.012f;
                        for (int s = -1; s <= 1; s += 2) b.Capsule(V(s * 0.02f, y, 0.236f), V(s * wide, y + 0.028f, 0.155f), 0.021f, 0.017f, 6, 2);
                    }
                    b.RBox(V(0, 0.13f, 0.21f), V(0.25f, 0.07f, 0.05f), 0.025f, 2);                                              // the hips
                    for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.12f, 0.12f, 0.2f), V(0.07f, 0.06f, 0.04f), 8, 6);
                }), charMat);
                Mesh armBone = Part("sp_skel_arm", b =>
                {
                    b.C(0xF1EEE0); b.Capsule(V(0, -0.02f, 0.066f), V(0, -0.15f, 0.066f), 0.028f, 0.022f, 6, 2);
                    b.Sphere(V(0, -0.01f, 0.062f), 0.036f, 8, 6); b.Sphere(V(0, -0.165f, 0.062f), 0.034f, 8, 6);
                });
                Mesh legBone = Part("sp_skel_leg", b =>
                {
                    b.C(0xF1EEE0); b.Capsule(V(0, -0.03f, 0.08f), V(0, -0.27f, 0.078f), 0.03f, 0.024f, 6, 2);
                    b.Sphere(V(0, -0.02f, 0.076f), 0.04f, 8, 6); b.Sphere(V(0, -0.285f, 0.074f), 0.04f, 8, 6);
                });
                Add(armL, armBone, charMat); Add(armR, armBone, charMat);
                Add(legL, legBone, charMat); Add(legR, legBone, charMat);
                break;

            case 3:     // ---- the king: a long red cloak with an ermine hem and collar, a gold belt and chain (the crown is his hat)
                Add(body, Part("sp_king_body", b =>
                {
                    b.Push(V(0, 0.5f, -0.16f), V(9, 0, 0));
                    b.C(0xC81E3A); b.RBox(V(0, -0.32f, -0.04f), V(0.56f, 0.7f, 0.06f), 0.04f, 2);
                    b.C(0xFFFFFF); b.RBox(V(0, -0.68f, -0.04f), V(0.6f, 0.1f, 0.09f), 0.04f, 2);
                    b.C(0x1E1A24); for (int k = -2; k <= 2; k++) b.Sphere(V(k * 0.11f, -0.68f, -0.09f), 0.02f, 6, 4);
                    b.Pop();
                    b.C(0xFFFFFF); b.Torus(V(0, 0.5f, 0), 0.2f, 0.07f, 16, 6);                                                 // the ermine collar
                    b.C(0x1E1A24); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f + 0.3f; b.Sphere(V(Mathf.Sin(a) * 0.255f, 0.52f, Mathf.Cos(a) * 0.255f), 0.02f, 6, 4); }
                    b.C(0xFFD23F); b.Torus(V(0, 0.2f, 0), 0.226f, 0.028f, 16, 5);                                              // the belt
                    b.RBox(V(0, 0.2f, 0.235f), V(0.09f, 0.085f, 0.04f), 0.015f, 1);
                    b.Sphere(V(0, 0.36f, 0.236f), V(0.05f, 0.05f, 0.025f), 10, 6);                                             // a medallion
                    b.C(0xE5263A); b.Sphere(V(0, 0.36f, 0.255f), 0.022f, 8, 6);
                }), Mats.Shiny);
                break;

            case 4:     // ---- the wizard: a tall crooked starry hat, a long white beard, a robe to the ground with a gold hem
                Add(head, Part("sp_wiz_head", b =>
                {
                    b.C(0x4A2FB8); b.Cyl(V(0, 0.285f, 0), 0.33f, 0.31f, 0.03f, 18, true, true);                                // the brim
                    b.Push(V(0, 0.3f, 0), V(-9, 0, 7));
                    b.Cyl(V(0, 0, 0), 0.21f, 0.085f, 0.3f, 16, false, true);
                    b.Push(V(0, 0.29f, 0), V(-14, 0, 16)); b.Cyl(V(0, 0, 0), 0.086f, 0.012f, 0.26f, 12, false, true); b.Pop();  // the crooked tip
                    b.C(0xFFD23F); b.Torus(V(0, 0.03f, 0), 0.205f, 0.027f, 16, 5);
                    b.Sphere(V(0.1f, 0.14f, 0.13f), V(0.03f, 0.03f, 0.014f), 6, 4); b.Sphere(V(-0.09f, 0.2f, 0.09f), V(0.024f, 0.024f, 0.012f), 6, 4); b.Sphere(V(0.02f, 0.27f, 0.085f), V(0.02f, 0.02f, 0.01f), 6, 4);
                    b.Pop();
                    b.C(0xEDEDF5);
                    b.Sphere(V(0, 0.035f, 0.15f), V(0.16f, 0.1f, 0.09f), 12, 8);                                               // the beard
                    b.Sphere(V(0, -0.09f, 0.165f), V(0.11f, 0.13f, 0.07f), 12, 8); b.Sphere(V(0, -0.22f, 0.17f), V(0.06f, 0.09f, 0.045f), 10, 6);
                    for (int s = -1; s <= 1; s += 2) { b.Sphere(V(s * 0.06f, 0.085f, 0.2f), V(0.065f, 0.028f, 0.03f), 8, 5); b.Sphere(V(s * 0.085f, 0.228f, 0.186f), V(0.05f, 0.016f, 0.02f), 8, 4); }
                }), Mats.Toon);
                Add(body, Part("sp_wiz_body", b =>
                {
                    b.C(0x5B3FD9); b.Cyl(V(0, -0.3f, 0), 0.33f, 0.215f, 0.55f, 16, false, true);                               // the robe
                    b.C(0xFFD23F); b.Torus(V(0, -0.29f, 0), 0.325f, 0.026f, 16, 5);
                    b.Torus(V(0, 0.21f, 0), 0.226f, 0.022f, 14, 5);
                    b.Sphere(V(0, 0.34f, 0.232f), V(0.045f, 0.045f, 0.02f), 8, 5);
                }), charMat);
                break;

            case 5:     // ---- the ninja: a mask to the eyes, a red headband with tails flying, a red belt, a sword on the back
                Add(head, Part("sp_ninja_head", b =>
                {
                    b.C(0x2A2D38); b.Sphere(V(0, 0.03f, 0.02f), V(0.224f, 0.11f, 0.212f), 14, 8);                               // over the nose and mouth
                    b.Sphere(V(0, 0.27f, 0.02f), V(0.222f, 0.11f, 0.215f), 14, 8);                                             // over the brow
                    b.C(0xE5263A); b.Torus(V(0, 0.262f, 0), 0.213f, 0.032f, 18, 5);
                    b.Sphere(V(0, 0.262f, -0.23f), 0.045f, 8, 6);
                    b.Capsule(V(0, 0.262f, -0.23f), V(-0.13f, 0.12f, -0.36f), 0.028f, 0.02f, 6, 2);
                    b.Capsule(V(0, 0.262f, -0.23f), V(0.1f, 0.07f, -0.38f), 0.028f, 0.02f, 6, 2);
                }), Mats.Toon);
                Add(body, Part("sp_ninja_body", b =>
                {
                    b.C(0xE5263A); b.Torus(V(0, 0.2f, 0), 0.226f, 0.03f, 16, 5);
                    b.Capsule(V(0.12f, 0.2f, 0.2f), V(0.17f, 0.04f, 0.2f), 0.026f, 0.018f, 6, 2);
                    b.Push(V(0, 0.32f, -0.25f), V(0, 0, 38));
                    b.C(0x23202B); b.RBox(V(0, 0, 0), V(0.05f, 0.62f, 0.035f), 0.012f, 1);                                      // the scabbard
                    b.C(0xE5263A); b.RBox(V(0, 0.36f, 0), V(0.045f, 0.14f, 0.045f), 0.012f, 1);                                 // the grip
                    b.C(0xFFD23F); b.RBox(V(0, 0.285f, 0), V(0.1f, 0.022f, 0.06f), 0.008f, 1);
                    b.Pop();
                }), charMat);
                break;

            case 6:     // ---- the astronaut: a round helmet open at the face with a rim and an aerial, a chest panel, an air tank
                Add(head, Part("sp_astro_head", b =>
                {
                    b.C(0xF2F4F8); b.Sphere(V(0, 0.165f, -0.085f), V(0.275f, 0.275f, 0.245f), 18, 12);
                    b.Push(V(0, 0.155f, 0.115f), V(90, 0, 0));
                    b.C(0x8FA6C7); b.Torus(V(0, 0, 0), 0.215f, 0.032f, 20, 6);
                    b.Pop();
                    b.C(0xFFB830); for (int s = -1; s <= 1; s += 2) b.Sphere(V(s * 0.265f, 0.15f, -0.03f), V(0.03f, 0.07f, 0.07f), 8, 6);    // an ear piece each side
                    b.C(0x8FA6C7); b.Cyl(V(0.12f, 0.4f, -0.08f), 0.01f, 0.008f, 0.16f, 6, true);
                    b.C(0xE5263A); b.Sphere(V(0.12f, 0.57f, -0.08f), 0.03f, 8, 6);
                }), Mats.Shiny);
                Add(body, Part("sp_astro_body", b =>
                {
                    b.C(0x8FA6C7); b.Torus(V(0, 0.5f, 0), 0.19f, 0.04f, 16, 6);
                    b.C(0xC9D1DC); b.RBox(V(0, 0.33f, 0.22f), V(0.2f, 0.13f, 0.05f), 0.02f, 1);
                    b.C(0xE5263A); b.Sphere(V(-0.055f, 0.35f, 0.25f), 0.02f, 6, 5);
                    b.C(0x4FD06A); b.Sphere(V(0, 0.35f, 0.25f), 0.02f, 6, 5);
                    b.C(0x3FA9F5); b.Sphere(V(0.055f, 0.35f, 0.25f), 0.02f, 6, 5);
                    b.C(0x3FA9F5); b.RBox(V(0, 0.3f, 0.25f), V(0.14f, 0.03f, 0.012f), 0.006f, 1);
                    b.C(0xDDE3EC); b.RBox(V(0, 0.3f, -0.27f), V(0.32f, 0.4f, 0.16f), 0.05f, 2);                                 // the tank
                    b.C(0x8FA6C7); for (int s = -1; s <= 1; s += 2) b.Cyl(V(s * 0.08f, 0.5f, -0.27f), 0.045f, 0.04f, 0.05f, 10, true);
                    b.C(0xFFB830); b.Torus(V(0, 0.2f, 0), 0.224f, 0.022f, 14, 5);
                }), charMat);
                break;
        }
    }

    /// <summary>Turns a dressed character into the girl of the lighthouse: a skirt, long hair with two tails and a bow.
    /// (Call it after Dress; the look's shirt and pants should be the colour of her dress.)</summary>
    public void AddGirlBits(Look l)
    {
        Add(body, Part("skirt" + l.shirt, b =>
        {
            b.C(l.shirt); b.Cyl(new Vector3(0, 0.0f, 0), 0.34f, 0.2f, 0.27f, 16, false, true);
            b.C(0xFFFFFF); b.Torus(new Vector3(0, 0.02f, 0), 0.335f, 0.025f, 16, 5);
            b.Torus(new Vector3(0, 0.27f, 0), 0.21f, 0.022f, 14, 5);
        }), charMat);
        Add(head, Part("girlhair" + l.hair, b =>
        {
            b.C(l.hair);
            b.Sphere(new Vector3(0, 0.04f, -0.1f), new Vector3(0.21f, 0.27f, 0.15f), 14, 10);            // down the back
            for (int s = -1; s <= 1; s += 2)
            {
                b.Sphere(new Vector3(s * 0.225f, 0.16f, -0.02f), 0.075f, 10, 8);
                b.Capsule(new Vector3(s * 0.25f, 0.1f, -0.03f), new Vector3(s * 0.27f, -0.1f, -0.02f), 0.07f, 0.04f, 8, 3);       // a tail on each side
            }
            b.C(0xFF4F86);
            for (int s = -1; s <= 1; s += 2) b.Sphere(new Vector3(s * 0.07f, 0.385f, 0.03f), new Vector3(0.07f, 0.05f, 0.04f), 8, 6);    // the bow
            b.Sphere(new Vector3(0, 0.38f, 0.035f), 0.03f, 6, 5);
        }), charMat);
        if (gameObject.layer != 0) SetLayer(gameObject.layer);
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
