using UnityEngine;

/// <summary>
/// Short taps of the phone's vibration motor for the moments that matter: a purchase, a new level, a delivered
/// order, a caught fish. It only listens to GameEvents (and to button presses), and can be switched off in Settings.
/// On iOS it uses the Taptic Engine (Assets/Plugins/iOS/FarmHaptic.mm), on Android the vibrator service;
/// anywhere else it does nothing.
/// </summary>
public static class Haptics
{
    /// <summary>How many taps were asked for since start-up (the test bot reads it; no motor in the editor).</summary>
    public static int Count;
    static float last = -1f;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void FarmHaptic(int kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static bool looked;
#endif

    public static void Init()
    {
        last = -1f;
        GameEvents.Unlocked += (id, newLand) => Success();
        GameEvents.LevelUp += level => Success();
        GameEvents.OrderDone += (it, n, coins) => Success();
        GameEvents.PackBought += id => Success();
        GameEvents.UpgradeBought += (node, level) => Medium();
        GameEvents.Purchased += (kind, what) => Medium();
        GameEvents.FishCaught += it => Medium();
        GameEvents.TreeHarvested += (it, n) => Medium();
        GameEvents.Discovered += it => Light();
        GameEvents.GoalReady += (kind, text) => Light();
    }

    public static void Light() { Play(0, 12, 60); }
    public static void Medium() { Play(1, 22, 130); }
    public static void Success() { Play(2, 38, 200); }

    /// <param name="ms">Android: how long the motor runs.</param>
    /// <param name="strength">Android: 1 to 255.</param>
    static void Play(int kind, long ms, int strength)
    {
        if (!Save.D.haptics) return;
        if (Time.unscaledTime - last < 0.06f) return;       // a burst of events is one tap, not a buzz
        last = Time.unscaledTime;
        Count++;
#if UNITY_IOS && !UNITY_EDITOR
        FarmHaptic(kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (!looked)
            {
                looked = true;
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            if (vibrator == null) return;
            using (var effects = new AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", ms, strength))
                vibrator.Call("vibrate", effect);
        }
        catch (System.Exception e) { vibrator = null; Debug.LogWarning("Haptics: " + e.Message); }
#endif
    }

#if UNITY_ANDROID
    /// <summary>Never called. Mentioning Handheld.Vibrate is what makes Unity add the VIBRATE permission to the Android manifest.</summary>
    static void KeepVibratePermission() { Handheld.Vibrate(); }
#endif
}
