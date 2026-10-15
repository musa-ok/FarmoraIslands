using System;
using UnityEngine;

/// <summary>
/// iOS asks once whether ads may use the device's advertising id (App Tracking Transparency, the system window whose
/// sentence BuildTools.ConfigureAds puts in Info.plist). It is asked after Google's consent form and before the first
/// ad is loaded; whatever the answer, ads are shown (without the id they are less personal). Elsewhere it does nothing.
/// </summary>
public static class Tracking
{
#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int FarmTrackingStatus();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FarmTrackingRequest();
    public static bool Undecided => FarmTrackingStatus() == 0;
#else
    public static bool Undecided => false;
    static void FarmTrackingRequest() { }
#endif
    static bool asked;

    /// <summary>Asks (if it has not been answered yet), then runs then: at once if there is nothing to ask, otherwise once
    /// the player has answered (or after a minute, if the window never came).</summary>
    public static void Ask(Action then)
    {
        if (!Undecided) { then(); return; }
        if (!asked) { asked = true; FarmTrackingRequest(); }
        var go = new GameObject("TrackingWait");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<TrackingWait>().then = then;
    }
}

public class TrackingWait : MonoBehaviour
{
    public Action then;
    float waited;
    void Update()
    {
        waited += Time.unscaledDeltaTime;
        if (Tracking.Undecided && waited < 60f) return;
        if (then != null) then();
        Destroy(gameObject);
    }
}
