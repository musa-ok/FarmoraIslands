using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Graphics quality, picked in Settings: low (for old phones: lower resolution, no shadows, no edge smoothing, 30 frames
/// a second), medium and high. Until the player picks one it is chosen for the device: medium on weak ones, high on
/// the others. On phones it changes the render pipeline's resolution, edge smoothing and shadow distance; in the editor
/// and on the web only the frame rate (the pipeline asset is not touched there, so the project file stays as it is).
/// </summary>
public static class Gfx
{
    static bool Weak => SystemInfo.systemMemorySize < 3500 || SystemInfo.processorCount <= 4;
    /// <summary>0 low, 1 medium, 2 high.</summary>
    public static int Level => Save.D.gfx >= 0 && Save.D.gfx <= 2 ? Save.D.gfx : Weak ? 1 : 2;
#if !UNITY_EDITOR
    static float fullShadow = -1f;
#endif

    public static void Set(int level)
    {
        Save.D.gfx = Mathf.Clamp(level, 0, 2); Save.Dirty();
        Apply();
    }

    public static void Apply()
    {
        int lv = Level;
#if !UNITY_WEBGL || UNITY_EDITOR
        Application.targetFrameRate = lv == 0 ? 30 : 60;
#endif
#if !UNITY_EDITOR
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null || !Application.isMobilePlatform) return;
        if (fullShadow < 0f) fullShadow = urp.shadowDistance;
        int longSide = Mathf.Max(Screen.width, Screen.height);
        urp.renderScale = Mathf.Clamp((lv == 0 ? 1100f : lv == 1 ? 1500f : 2200f) / longSide, 0.5f, 1f);
        urp.msaaSampleCount = lv == 0 ? 1 : lv == 1 ? 2 : 4;
        urp.shadowDistance = lv == 0 ? 0f : lv == 1 ? Mathf.Min(34f, fullShadow) : fullShadow;      // (0: no shadows at all)
#endif
    }
}
