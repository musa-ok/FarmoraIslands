using System.Collections.Generic;
using UnityEngine;

/// <summary>A few bees circling a spot (the hives of the bee garden's tree).</summary>
public class Bees : MonoBehaviour
{
    Transform[] bees; Vector3 center; float[] ph;
    public static Bees Create(Transform parent, Vector3 center, int n)
    {
        var go = new GameObject("Bees");
        go.transform.SetParent(parent, false);
        var b = go.AddComponent<Bees>();
        b.center = center; b.bees = new Transform[n]; b.ph = new float[n];
        for (int i = 0; i < n; i++) { b.bees[i] = Models.Make("bee", Models.Bee, Mats.Toon, go.transform, false).transform; b.ph[i] = Random.value * 20f; }
        return b;
    }
    void Update()
    {
        float t = Time.time;
        for (int i = 0; i < bees.Length; i++)
        {
            float a = t * (1.1f + i * 0.17f) + ph[i];
            Vector3 p = center + new Vector3(Mathf.Cos(a) * (1.2f + 0.5f * Mathf.Sin(a * 0.37f + i)), 0.9f + 0.3f * Mathf.Sin(a * 1.7f + i), Mathf.Sin(a * 0.83f) * 0.7f);
            Vector3 d = p - bees[i].position;
            if (d.sqrMagnitude > 1e-6f) bees[i].rotation = Quaternion.LookRotation(d);
            bees[i].position = p;
        }
    }
}
