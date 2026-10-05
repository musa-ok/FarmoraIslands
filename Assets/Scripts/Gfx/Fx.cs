using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Particles, flying pick-ups and floating numbers: the "juice".</summary>
public class Fx : MonoBehaviour
{
    public static Fx I;

    ParticleSystem dust, bits, drops, sparks, confetti, rain;
    readonly Stack<GameObject> flyPool = new Stack<GameObject>();
    readonly Stack<Text> textPool = new Stack<Text>();
    Transform cam;
    Material onTop;

    public static void Create(Transform parent)
    {
        var go = new GameObject("Fx");
        go.transform.SetParent(parent, false);
        I = go.AddComponent<Fx>();
        I.Build();
    }

    ParticleSystem Sys(string name, Material mat, float gravity, bool shrink, bool stretch = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false; main.maxParticles = 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity; main.startSpeed = 0; main.startLifetime = 1; main.startSize = 0.2f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, shrink ? new AnimationCurve(new Keyframe(0, 0.6f), new Keyframe(0.15f, 1f), new Keyframe(1, 0.1f)) : new AnimationCurve(new Keyframe(0, 0.4f), new Keyframe(1, 1.5f)));
        if (stretch)
        {
            var rot = ps.rotationOverLifetime; rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.Play();
        return ps;
    }

    void Build()
    {
        var chip = Mats.NewFlat(Mats.Chip, false, false);
        dust = Sys("dust", Mats.Particle, -0.02f, false);
        bits = Sys("bits", chip, 1.4f, true, true);
        drops = Sys("drops", Mats.Particle, 1.6f, true);
        sparks = Sys("sparks", Mats.ParticleAdd, 0f, true);
        confetti = Sys("confetti", chip, 0.7f, true, true);
        rain = Sys("rain", Mats.Particle, 0f, true);
        var rm = rain.main; rm.maxParticles = 900; rm.startRotation = 0f;
        var rr = rain.GetComponent<ParticleSystemRenderer>();
        rr.renderMode = ParticleSystemRenderMode.Stretch; rr.lengthScale = 5f; rr.velocityScale = 0.03f;
        var rs = rain.sizeOverLifetime; rs.enabled = false;
    }

    static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, Color col, float size, float life)
    {
        var p = new ParticleSystem.EmitParams { position = pos, velocity = vel, startColor = col, startSize = size, startLifetime = life };
        ps.Emit(p, 1);
    }

    public static void Dust(Vector3 pos, int n = 3, float size = 0.3f)
    {
        if (I == null) return;
        for (int i = 0; i < n; i++)
            Emit(I.dust, pos + UnityEngine.Random.insideUnitSphere * 0.1f, new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(0.2f, 0.7f), UnityEngine.Random.Range(-0.5f, 0.5f)), new Color(1, 1, 1, 0.55f), size * UnityEngine.Random.Range(0.7f, 1.2f), UnityEngine.Random.Range(0.35f, 0.6f));
    }

    public static void Bits(Vector3 pos, Color col, int n = 6, float speed = 2.2f, float size = 0.11f)
    {
        if (I == null) return;
        for (int i = 0; i < n; i++)
        {
            Vector3 v = UnityEngine.Random.onUnitSphere; v.y = Mathf.Abs(v.y) + 0.6f;
            Color c = Color.Lerp(col, Color.white, UnityEngine.Random.Range(0f, 0.25f));
            Emit(I.bits, pos, v * speed * UnityEngine.Random.Range(0.6f, 1.2f), c, size * UnityEngine.Random.Range(0.6f, 1.3f), UnityEngine.Random.Range(0.4f, 0.75f));
        }
    }

    public static void Water(Vector3 pos, int n = 5)
    {
        if (I == null) return;
        for (int i = 0; i < n; i++)
        {
            Vector3 v = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(1.6f, 2.8f), UnityEngine.Random.Range(-1f, 1f));
            Emit(I.drops, pos + new Vector3(0, 0.5f, 0), v, new Color(0.35f, 0.8f, 1f, 0.95f), UnityEngine.Random.Range(0.07f, 0.14f), UnityEngine.Random.Range(0.4f, 0.65f));
        }
    }

    public static void Rain(Vector3 focus)
    {
        if (I == null) return;
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = focus + new Vector3(UnityEngine.Random.Range(-10f, 10f), 9f, UnityEngine.Random.Range(-9f, 16f));
            Emit(I.rain, p, new Vector3(-1.5f, -17f, 0), new Color(0.88f, 0.97f, 1f, 0.85f), 0.14f, 0.62f);
        }
    }

    public static void Sparkle(Vector3 pos, Color col, int n = 6, float spread = 0.4f)
    {
        if (I == null) return;
        for (int i = 0; i < n; i++)
            Emit(I.sparks, pos + UnityEngine.Random.insideUnitSphere * spread, UnityEngine.Random.insideUnitSphere * 0.7f + Vector3.up * 0.5f, col, UnityEngine.Random.Range(0.18f, 0.4f), UnityEngine.Random.Range(0.35f, 0.7f));
    }

    static readonly Color[] party = { new Color(1f, 0.33f, 0.36f), new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.85f, 0.45f), new Color(0.25f, 0.7f, 1f), new Color(0.75f, 0.45f, 1f), Color.white };

    public static void Confetti(Vector3 pos, int n = 40)
    {
        if (I == null) return;
        for (int i = 0; i < n; i++)
        {
            Vector3 v = UnityEngine.Random.insideUnitSphere * 2.6f; v.y = UnityEngine.Random.Range(3.5f, 7f);
            Emit(I.confetti, pos + UnityEngine.Random.insideUnitSphere * 0.5f, v, party[UnityEngine.Random.Range(0, party.Length)], UnityEngine.Random.Range(0.1f, 0.2f), UnityEngine.Random.Range(1.1f, 1.9f));
        }
    }

    // ------------------------------------------------------------------ flying items
    /// <summary>Throws a mesh from a point to a (possibly moving) target along an arc.</summary>
    public static void Fly(Mesh mesh, Material mat, Vector3 from, Func<Vector3> to, float dur, float arc, float scale, Action done = null, float delay = 0f)
    {
        if (I == null) { if (done != null) done(); return; }
        GameObject go = I.flyPool.Count > 0 ? I.flyPool.Pop() : Models.Make("fly", mesh, mat, I.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.transform.position = from;
        go.transform.localScale = Vector3.zero;
        go.SetActive(true);
        float spin = UnityEngine.Random.Range(-360f, 360f);
        Tw.Run(dur, k =>
        {
            Vector3 p = Vector3.Lerp(from, to(), Tw.InOut(k));
            p.y += Mathf.Sin(k * Mathf.PI) * arc;
            go.transform.position = p;
            go.transform.localScale = Vector3.one * (scale * Mathf.Min(1f, k * 5f) * (k > 0.85f ? Mathf.Lerp(1f, 0.5f, (k - 0.85f) / 0.15f) : 1f));
            go.transform.rotation = Quaternion.Euler(k * spin, k * spin * 1.3f, 0);
        }, () =>
        {
            go.SetActive(false);
            I.flyPool.Push(go);
            if (done != null) done();
        }, delay, null, I);
    }

    // ------------------------------------------------------------------ floating text
    public static void Float(Vector3 pos, string msg, Color col, float size = 1f)
    {
        if (I == null) return;
        Text t;
        if (I.textPool.Count > 0) t = I.textPool.Pop();
        else
        {
            var go = new GameObject("float");
            go.transform.SetParent(I.transform, false);
            var cv = go.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;
            cv.sortingOrder = 20;
            ((RectTransform)go.transform).sizeDelta = new Vector2(600, 160);
            go.transform.localScale = Vector3.one * 0.006f;
            var tg = new GameObject("t");
            tg.transform.SetParent(go.transform, false);
            t = tg.AddComponent<Text>();
            if (I.onTop == null)
            {
                I.onTop = new Material(Shader.Find("UI/Default"));
                I.onTop.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
            }
            t.material = I.onTop;
            t.font = UIKit.Font; t.fontSize = 110; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            ((RectTransform)tg.transform).sizeDelta = new Vector2(600, 160);
            var ol = tg.AddComponent<Outline>();
            ol.effectColor = new Color(0.1f, 0.08f, 0.2f, 0.85f); ol.effectDistance = new Vector2(4, -4);
        }
        Transform root = t.transform.parent;
        root.gameObject.SetActive(true);
        t.text = msg; t.color = col;
        if (I.cam == null && Camera.main != null) I.cam = Camera.main.transform;
        Tw.Run(0.95f, k =>
        {
            root.position = pos + Vector3.up * (0.3f + Tw.OutCubic(k) * 1.1f);
            if (I.cam != null) root.rotation = I.cam.rotation;
            float s = 0.006f * size * (k < 0.15f ? Tw.OutBack(k / 0.15f) : 1f);
            root.localScale = Vector3.one * s;
            Color c = col; c.a = k > 0.7f ? 1 - (k - 0.7f) / 0.3f : 1f; t.color = c;
        }, () => { root.gameObject.SetActive(false); I.textPool.Push(t); }, 0, null, I);
    }
}
