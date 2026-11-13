using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Graphics quality, picked in Settings: low (for old phones), medium and high. A new player starts on low
/// (<see cref="Save.Load"/>); an older save that never picked one gets it chosen for the device: medium on weak ones, high on the others.
///  - low: no shadows, no post-processing (colour grading, bloom), no HDR, no edge smoothing, a lower resolution, 30 fps;
///  - medium: hard shadows that reach less far from a 2048 map, light edge smoothing, a little lower resolution, 60 fps;
///  - high: soft shadows from a 4096 map, ambient occlusion, full edge smoothing and resolution, 60 fps.
/// The light and the camera change everywhere; the render pipeline's resolution, edge smoothing, shadows and ambient
/// occlusion on the built game only (in the editor that would write into the project's pipeline and renderer assets).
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

    /// <summary>Called once the save is loaded, again once the light and the camera exist, and on every change.</summary>
    public static void Apply()
    {
        int lv = Level;
#if !UNITY_WEBGL || UNITY_EDITOR
        Application.targetFrameRate = lv == 0 ? 30 : 60;
#endif
        var g = Game.I;
        if (g != null && g.sun != null) g.sun.shadows = lv == 0 ? LightShadows.None : lv == 1 ? LightShadows.Hard : LightShadows.Soft;
        if (g != null && g.rig != null && g.rig.cam != null)
        {
            g.rig.cam.GetUniversalAdditionalCameraData().renderPostProcessing = lv > 0;
            g.rig.cam.allowHDR = lv > 0;        // (HDR only feeds the post-processing)
        }
#if !UNITY_EDITOR
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;
        if (fullShadow < 0f) fullShadow = urp.shadowDistance;
        int longSide = Mathf.Max(Screen.width, Screen.height);
        urp.renderScale = Mathf.Clamp((lv == 0 ? 1100f : lv == 1 ? 1500f : 2200f) / longSide, 0.5f, 1f);
        urp.msaaSampleCount = lv == 0 ? 1 : lv == 1 ? 2 : 4;
        urp.shadowDistance = lv == 0 ? 0f : lv == 1 ? Mathf.Min(34f, fullShadow) : fullShadow;      // (0: no shadows at all)
        urp.mainLightShadowmapResolution = lv == 2 ? 4096 : 2048;
        // ambient occlusion draws the whole scene once more (depth and normals) and blurs the screen: high only
        foreach (var data in urp.rendererDataList)
            if (data != null)
                foreach (var f in data.rendererFeatures)
                    if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(lv == 2);
#endif
    }
}
