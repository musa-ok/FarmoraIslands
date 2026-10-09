using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One pool for all the small item models that come and go all the time: the stack on a character's back,
/// what lies on shelves and in nests, the heap in the barn storage, the bales on the tractor.
/// Taking one from the pool only swaps the mesh, so nothing is created or destroyed while the game runs.
/// </summary>
public static class Pool
{
    static readonly Stack<GameObject> free = new Stack<GameObject>();
    static Transform root;
    /// <summary>For the performance test: how many were built new and how many came back from the pool.</summary>
    public static int Created, Reused;

    public static void Reset(Transform parent)
    {
        free.Clear(); Created = Reused = 0;
        var go = new GameObject("Pool");
        go.transform.SetParent(parent, false);
        go.SetActive(false);
        root = go.transform;
    }

    public static GameObject Get(string name, Mesh mesh, Material mat, Transform parent, bool shadows = true)
    {
        GameObject go = null;
        while (free.Count > 0 && go == null) go = free.Pop();       // (skips anything that was destroyed with its old parent)
        if (go == null) { Created++; return Models.Make(name, mesh, mat, parent, shadows); }
        Reused++;
        go.name = name;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one;
        go.SetActive(true);
        return go;
    }

    public static void Release(GameObject go)
    {
        if (go == null) return;
        Tw.Stop(go.transform);          // a pop-in that is still running must not touch it once it is reused
        if (root == null) { Object.Destroy(go); return; }
        go.SetActive(false);
        go.transform.SetParent(root, false);
        free.Push(go);
    }
}
