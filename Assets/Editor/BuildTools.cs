using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Project setup and one-click builds. Also usable from the command line with -executeMethod.</summary>
public static class BuildTools
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string BundleId = "com.nexusys.farmland";
    const string IconPath = "Assets/Icon/AppIcon.png";
    const int BuildNumber = 12;
    const string IosTeamId = "67X96JGY7Z";      // Apple developer team used for signing the Xcode project
    const string PostFxPath = "Assets/Resources/PostFx.asset";

    [MenuItem("Farmland/Setup Project")]
    public static void Setup()
    {
        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "Nexusys";
        PlayerSettings.productName = "Farmland";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, BundleId);

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.iOS.appleDeveloperTeamID = IosTeamId;
        // every upload to TestFlight / Play needs a higher build number than the last one
        PlayerSettings.iOS.buildNumber = BuildNumber.ToString();
        PlayerSettings.Android.bundleVersionCode = BuildNumber;
        // desktop test build opens as a phone-shaped window
        PlayerSettings.defaultScreenWidth = 540;
        PlayerSettings.defaultScreenHeight = 1100;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;

        // reminders: the permission window comes when the game asks for it (Notify.Ask), not at the first launch
        Unity.Notifications.NotificationSettings.iOSSettings.RequestAuthorizationOnAppLaunch = false;

        CreatePostFx();

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        Debug.Log("[Farmland] project set up");
    }

    // The post-processing profile has to exist as an asset: URP strips the bloom / colour shaders
    // from player builds unless some profile in the project uses them.
    static void CreatePostFx()
    {
        if (File.Exists(PostFxPath)) return;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, PostFxPath);
        var bloom = Add<Bloom>(prof);
        bloom.threshold.value = 0.92f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f;
        var ca = Add<ColorAdjustments>(prof);
        ca.postExposure.value = 0.06f; ca.contrast.value = 9f; ca.saturation.value = 12f; ca.colorFilter.value = Color.white; ca.hueShift.value = 0f;
        var vig = Add<Vignette>(prof);
        vig.intensity.value = 0.2f; vig.smoothness.value = 0.55f; vig.color.value = new Color(0.02f, 0.12f, 0.35f); vig.center.value = new Vector2(0.5f, 0.5f); vig.rounded.value = false;
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
    }

    static T Add<T>(VolumeProfile prof) where T : VolumeComponent
    {
        var c = prof.Add<T>(true);
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        AssetDatabase.AddObjectToAsset(c, prof);
        return c;
    }

    static void Build(BuildTarget target, string path, BuildOptions options = BuildOptions.None)
    {
        // a reminder, not a block: TestFlight builds are made in test mode on purpose
        var cfg = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/services.json");
        if (cfg != null && cfg.text.Replace(" ", "").Contains("\"testMode\":true"))
            Debug.LogWarning("[Farmland] TEST MODE IS ON (Assets/Resources/services.json): purchases are free and ads are the test card. Switch it off before a store release.");
        Setup();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, target = target, locationPathName = path, options = options });
        Debug.Log("[Farmland] build " + target + ": " + report.summary.result + " -> " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    [MenuItem("Farmland/Build Android APK (test)")]
    public static void BuildAndroidApk()
    {
        EditorUserBuildSettings.buildAppBundle = false;
        Build(BuildTarget.Android, "Builds/Android/Farmland.apk");
    }

    [MenuItem("Farmland/Build Android AAB (Play Store)")]
    public static void BuildAndroidAab()
    {
        EditorUserBuildSettings.buildAppBundle = true;
        Build(BuildTarget.Android, "Builds/Android/Farmland.aab");
    }

    [MenuItem("Farmland/Build iOS Xcode Project (App Store)")]
    public static void BuildIos() { Build(BuildTarget.iOS, "Builds/iOS"); }

    [MenuItem("Farmland/Build macOS (desktop test)")]
    public static void BuildMac() { Build(BuildTarget.StandaloneOSX, "Builds/Mac/Farmland.app"); }

    [MenuItem("Farmland/Build WebGL (browser test)")]
    public static void BuildWebGL()
    {
        // uncompressed so any plain static file server can host it
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.defaultWebScreenWidth = 480;
        PlayerSettings.defaultWebScreenHeight = 960;
        Build(BuildTarget.WebGL, "Builds/WebGL");
    }

    /// <summary>Command line: enters play mode so the AutoShot bot can run (needs FARM_AUTOSHOT set).</summary>
    public static void PlayForShots()
    {
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
