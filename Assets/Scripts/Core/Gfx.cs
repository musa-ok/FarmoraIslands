using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Graphics quality, picked in Settings: low (for old phones), medium and high. Until the player picks one it is chosen
/// automatically: every phone starts on high, and Watch lowers it a step (high to medium, and on to low only if medium
/// is still far too slow) when the frame rate stays low during play. The automatic level is kept in the save.
///  - low: no shadows, no post-processing (colour grading, bloom), no HDR, no edge smoothing, a lower resolution, 30 fps;
///  - medium: hard shadows that reach less far from a 2048 map, light edge smoothing, a little lower resolution, 60 fps;
///  - high: soft shadows from a 4096 map, ambient occlusion, full edge smoothing and resolution, 60 fps.
/// The light and the camera change everywhere; the render pipeline's resolution, edge smoothing, shadows and ambient
/// occlusion on the built game only (in the editor that would write into the project's pipeline and renderer assets).
/// </summary>
public static class Gfx
{
    /// <summary>0 low, 1 medium, 2 high.</summary>
    public static int Level => Save.D.gfx >= 0 && Save.D.gfx <= 2 ? Save.D.gfx : Mathf.Clamp(Save.D.gfxAuto, 0, 2);
    /// <summary>The level is the automatic one (the player has not picked one).</summary>
    public static bool Auto => !(Save.D.gfx >= 0 && Save.D.gfx <= 2);

    // ---- the automatic level: frames are counted in stretches of play; two slow stretches in a row lower it a step
    const float WarmUp = 20f, Stretch = 8f;            // seconds of play before counting (loading, first hitches); one stretch
    const float SlowHigh = 45f, SlowMedium = 26f;      // below this many frames a second high (or medium) is too much for the phone
    static float warm, span; static int frames, slowRuns;
    /// <summary>The test bot leaves the level alone unless a test is about this.</summary>
    public static bool Testing;

    /// <summary>Called every frame by the game.</summary>
    public static void Watch()
    {
        if (Save.Disabled && !Testing) return;
        var g = Game.I;
        int lv = Level;
        float dt = Time.unscaledDeltaTime;
        if (!Auto || lv == 0 || g == null || g.state != Game.State.Playing || g.hud == null || g.hud.AdShowing || dt > 0.5f)
        { span = 0f; frames = 0; if (dt > 0.5f) warm = 0f; return; }        // (away, an ad, or a pause: start the count again)
        if (warm < WarmUp) { warm += dt; return; }
        span += dt; frames++;
        if (span < Stretch) return;
        float fps = frames / span; span = 0f; frames = 0;
        if (fps >= (lv == 2 ? SlowHigh : SlowMedium)) { slowRuns = 0; return; }
        if (++slowRuns < 2) return;
        slowRuns = 0; warm = WarmUp * 0.5f;             // (the new level gets a moment to settle before it is judged)
        Save.D.gfxAuto = lv - 1; Save.Dirty();
        Apply();
        Debug.Log("[Gfx] " + fps.ToString("0") + " fps on " + lv + ": lowered to " + (lv - 1));
        Analytics.Log("gfx_lowered", "from", lv, "fps", Mathf.RoundToInt(fps));
    }

    public static void Set(int level)
    {
        Save.D.gfx = Mathf.Clamp(level, 0, 2); Save.D.gfxPicked = true; Save.Dirty();
        Apply();
    }

#if !UNITY_EDITOR
    static float fullShadow = -1f;
#endif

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
