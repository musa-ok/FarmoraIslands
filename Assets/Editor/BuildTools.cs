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
    const string IosBundleId = "com.nexvory.farmora";        // the App Store app lives in another team (a partner developer's), where the old id is not free
    const string IconPath = "Assets/Icon/AppIcon.png";
    const int BuildNumber = 48;
    // Apple developer team used for signing the Xcode project; it lives outside the project, in ~/Keys/FarmoraIslands/ios_team.txt
    static string IosTeamId
    {
        get
        {
            string file = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), "Keys/FarmoraIslands/ios_team.txt");
            if (File.Exists(file)) return File.ReadAllText(file).Trim();
            Debug.LogWarning("[Farmland] no " + file + ": the Xcode project has no signing team");
            return "";
        }
    }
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

        PlayerSettings.companyName = "NexVory";       // the studio: shown on its card as the game opens (the bundle id keeps the older name)
        // the name under the icon and on the opening screen (the project, its folders and the bundle id keep the working name)
        PlayerSettings.productName = "Farmora Islands";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, IosBundleId);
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
        ConfigureAds();

        SetIcons();
        EnsurePictures();

        AssetDatabase.SaveAssets();
        Debug.Log("[Farmland] project set up");
    }

#if UNITY_IOS
    /// <summary>After the Xcode project is written: the five languages the game speaks are listed in its Info.plist (the
    /// App Store shows them, and iOS offers the game in its per-app language setting), and it is declared that the game
    /// uses no encryption of its own (only the system's HTTPS), so that TestFlight does not ask at every upload.</summary>
    [UnityEditor.Callbacks.PostProcessBuild(999)]
    public static void IosPlist(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;
        string file = Path.Combine(path, "Info.plist");
        var plist = new UnityEditor.iOS.Xcode.PlistDocument();
        plist.ReadFromFile(file);
        var langs = plist.root.CreateArray("CFBundleLocalizations");
        foreach (string l in new[] { "tr", "en", "de", "es", "pt" }) langs.AddString(l);
        plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        plist.WriteToFile(file);
        // the tracking question (Assets/Plugins/iOS/FarmTracking.mm) needs its system framework
        string projPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
        var proj = new UnityEditor.iOS.Xcode.PBXProject();
        proj.ReadFromFile(projPath);
        proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", false);
        proj.WriteToFile(projPath);
        // the level leaderboard (Leaderboard.cs) needs the Game Center capability on the app
        var caps = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(projPath, "Unity-iPhone/Unity-iPhone.entitlements", null, proj.GetUnityMainTargetGuid());
        caps.AddGameCenter();
        caps.WriteToFile();
        Debug.Log("[Farmland] iOS Info.plist: languages tr, en, de, es, pt; no encryption of its own declared; AppTrackingTransparency linked; Game Center on");
    }
#endif

    /// <summary>Ready-made pictures the game shows as they are (the studio's logo): kept exact, without mip levels.</summary>
    static void EnsurePictures()
    {
        if (!Directory.Exists("Assets/Resources/Studio")) return;
        foreach (var p in Directory.GetFiles("Assets/Resources/Studio"))
        {
            if (p.EndsWith(".wav"))
            {
                // the voice: whole in memory from the moment it is loaded, so that it plays the instant it is asked to
                var au = AssetImporter.GetAtPath(p.Replace('\\', '/')) as AudioImporter;
                if (au == null) continue;
                var st = au.defaultSampleSettings;
                if (st.loadType == AudioClipLoadType.DecompressOnLoad && st.compressionFormat == AudioCompressionFormat.PCM && st.preloadAudioData && !au.loadInBackground && au.forceToMono) continue;
                st.loadType = AudioClipLoadType.DecompressOnLoad; st.compressionFormat = AudioCompressionFormat.PCM; st.preloadAudioData = true;
                au.defaultSampleSettings = st; au.loadInBackground = false; au.forceToMono = true;
                au.SaveAndReimport();
                continue;
            }
            if (!p.EndsWith(".png") && !p.EndsWith(".jpg")) continue;
            var imp = AssetImporter.GetAtPath(p.Replace('\\', '/')) as TextureImporter;
            if (imp == null) continue;
            if (imp.textureCompression == TextureImporterCompression.Uncompressed && !imp.mipmapEnabled && imp.alphaIsTransparency && imp.npotScale == TextureImporterNPOTScale.None && imp.wrapMode == TextureWrapMode.Clamp) continue;
            imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.npotScale = TextureImporterNPOTScale.None; imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
    }

    /// <summary>The app icon (ready-made pictures in Assets/Icon): the picture alone, to every edge, with no frame. One square
    /// picture serves iOS and the desktop build. Android cuts its own shape (circle, squircle...) out of the middle of two
    /// layers, and shows Unity's logo when they are not given: the background layer holds the picture exactly as large as
    /// what a launcher shows (beyond that, its edge colours blurred outwards); the foreground layer is empty.</summary>
    static void SetIcons()
    {
        const string bgPath = "Assets/Icon/AndroidBg.png", fgPath = "Assets/Icon/AndroidFg.png";
        foreach (var p in new[] { IconPath, bgPath, fgPath })
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            if (imp.textureCompression == TextureImporterCompression.Uncompressed && !imp.mipmapEnabled && imp.alphaIsTransparency && imp.npotScale == TextureImporterNPOTScale.None) continue;
            imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.npotScale = TextureImporterNPOTScale.None;
            imp.SaveAndReimport();
        }
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        Texture2D bg = AssetDatabase.LoadAssetAtPath<Texture2D>(bgPath), fg = AssetDatabase.LoadAssetAtPath<Texture2D>(fgPath);
        string done = "";
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            string k = kind.ToString();
            Texture2D[] layers = k.Contains("Adaptive") ? (bg != null && fg != null ? new[] { bg, fg } : null) : icon != null ? new[] { icon } : null;
            if (layers == null) continue;
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var ic in icons) ic.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            done += (done.Length > 0 ? ", " : "") + k + " x" + icons.Length;
        }
        Debug.Log("[Farmland] icons: " + (icon != null ? "main picture set" : "NO MAIN PICTURE") + "; android: " + (done.Length > 0 ? done : "none"));
    }

    // The post-processing profile has to exist as an asset: URP strips the bloom / colour shaders
    // from player builds unless some profile in the project uses them.
    /// <summary>How much the picture is brightened before tone mapping (which presses the brightest tones down a little).
    /// The profile is made anew whenever this number is changed.</summary>
    const float Exposure = 0.62f;

    static void CreatePostFx()
    {
        // (made anew when an older one is found: the one before had no tone mapping)
        var old = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
        ColorAdjustments was;
        if (old != null && old.Has<Tonemapping>() && old.TryGet(out was) && Mathf.Approximately(was.postExposure.value, Exposure)) { EnsureAmbientOcclusion(); return; }
        if (old != null) AssetDatabase.DeleteAsset(PostFxPath);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, PostFxPath);
        var tone = Add<Tonemapping>(prof);
        tone.mode.value = TonemappingMode.Neutral;
        var bloom = Add<Bloom>(prof);
        bloom.threshold.value = 1.0f; bloom.intensity.value = 0.5f; bloom.scatter.value = 0.7f;
        var ca = Add<ColorAdjustments>(prof);
        ca.postExposure.value = Exposure; ca.contrast.value = 12f; ca.saturation.value = 24f; ca.colorFilter.value = Color.white; ca.hueShift.value = 0f;
        var wb = Add<WhiteBalance>(prof);
        wb.temperature.value = 7f; wb.tint.value = 0f;
        var vig = Add<Vignette>(prof);
        vig.intensity.value = 0.18f; vig.smoothness.value = 0.5f; vig.color.value = new Color(0.02f, 0.1f, 0.3f); vig.center.value = new Vector2(0.5f, 0.5f); vig.rounded.value = false;
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();
        EnsureAmbientOcclusion();
    }

    /// <summary>Adds screen-space ambient occlusion to the renderer (once): soft darkening where things meet the ground
    /// and each other. It is drawn over the finished picture, so the game's own shaders need not know of it.</summary>
    static void EnsureAmbientOcclusion()
    {
        const string path = "Assets/Settings/Mobile_Renderer.asset";
        var data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
        if (data == null) { Debug.LogWarning("[Farmland] no renderer at " + path + ": ambient occlusion not added"); return; }
        foreach (var f in data.rendererFeatures) if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") return;
        var type = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
        if (type == null) { Debug.LogWarning("[Farmland] this render pipeline has no ambient occlusion feature"); return; }
        var feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(type);
        feat.name = "AmbientOcclusion";
        AssetDatabase.AddObjectToAsset(feat, data);
        data.rendererFeatures.Add(feat);
        string guid; long id;
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out guid, out id);
        var so = new SerializedObject(data);
        var map = so.FindProperty("m_RendererFeatureMap");
        if (map != null) { map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id; }
        so.ApplyModifiedPropertiesWithoutUndo();
        var fs = new SerializedObject(feat);
        var st = fs.FindProperty("m_Settings");
        if (st != null)
        {
            System.Action<string, float> num = (n, v) => { var q = st.FindPropertyRelative(n); if (q != null) { if (q.propertyType == SerializedPropertyType.Float) q.floatValue = v; else if (q.propertyType == SerializedPropertyType.Boolean) q.boolValue = v > 0.5f; else q.intValue = (int)v; } };
            num("Intensity", 1.1f); num("Radius", 0.45f); num("DirectLightingStrength", 0.35f); num("Falloff", 60f);
            num("Downsample", 1f); num("AfterOpaque", 1f); num("Source", 0f); num("Samples", 2f);       // from depth, at half size, low sample count: cheap enough for a phone
        }
        fs.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(feat); EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log("[Farmland] ambient occlusion added to the renderer");
    }

    /// <summary>Fills the ad plugin's settings (the app ids that go into the Android manifest and the iOS Info.plist, and the
    /// sentence iOS shows when it asks for the tracking permission) from services.json. An app id that is still empty is
    /// replaced by Google's sample one: without any id the app would close as it starts.</summary>
    static void ConfigureAds()
    {
        var type = System.Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
        if (type == null) { Debug.LogWarning("[Farmland] the ad plugin is not installed: ads stay the built-in test card"); return; }
        var load = type.GetMethod("LoadInstance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        var inst = load != null ? load.Invoke(null, null) as ScriptableObject : null;
        if (inst == null) { Debug.LogWarning("[Farmland] the ad plugin's settings could not be opened"); return; }
        var cfg = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/services.json");
        var c = cfg != null ? JsonUtility.FromJson<ServiceConfig>(cfg.text) : new ServiceConfig();
        var so = new SerializedObject(inst);
        System.Action<string, string> set = (n, v) => { var q = so.FindProperty(n); if (q != null) q.stringValue = v; else Debug.LogWarning("[Farmland] the ad plugin has no setting " + n); };
        set("adMobAndroidAppId", string.IsNullOrEmpty(c.ads.androidAppId) ? "ca-app-pub-3940256099942544~3347511713" : c.ads.androidAppId);
        set("adMobIOSAppId", string.IsNullOrEmpty(c.ads.iosAppId) ? "ca-app-pub-3940256099942544~1458002511" : c.ads.iosAppId);
        set("userTrackingUsageDescription", "This lets us show you ads that are more relevant to you.");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(inst);
        AssetDatabase.SaveAssets();
        Debug.Log("[Farmland] ad settings: android " + so.FindProperty("adMobAndroidAppId").stringValue + ", ios " + so.FindProperty("adMobIOSAppId").stringValue + (c.ads.testUnits ? " (sample ad units)" : " (own ad units)"));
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
        if (target == BuildTarget.Android) ConfigureSigning();
        if (target == BuildTarget.Android || target == BuildTarget.iOS) ConfigureGameAnalytics();
        // an Xcode project is always made afresh: built over an old one, the post-build steps (the AdMob app id in
        // Info.plist, ours below) did not run in build 43, and AdMob stops an app without its id at launch
        if (target == BuildTarget.iOS && Directory.Exists(path)) Directory.Delete(path, true);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, target = target, locationPathName = path, options = options });
        Debug.Log("[Farmland] build " + target + ": " + report.summary.result + " -> " + path + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        if (target == BuildTarget.iOS && report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            string plist = File.ReadAllText(Path.Combine(path, "Info.plist"));
            bool ok = plist.Contains("GADApplicationIdentifier") && plist.Contains("CFBundleLocalizations");
            Debug.Log("[Farmland] iOS Info.plist check: AdMob app id and languages " + (ok ? "present" : "MISSING"));
            if (!ok && Application.isBatchMode) { Debug.LogError("[Farmland] the post-build steps did not run: this build would crash at launch"); EditorApplication.Exit(1); }
        }
    }

    /// <summary>The Android upload key lives outside the project (never in git): ~/Keys/FarmoraIslands/signing.txt names the
    /// keystore, the alias and the password (lines key=value). Unity does not keep the password in the project, so it is set
    /// for every build. Without the file the build is signed with the debug key (fine for a test APK, refused by Play).</summary>
    static void ConfigureSigning()
    {
        string file = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), "Keys/FarmoraIslands/signing.txt");
        if (!File.Exists(file)) { PlayerSettings.Android.useCustomKeystore = false; Debug.LogWarning("[Farmland] no " + file + ": signed with the debug key (Google Play will refuse it)"); return; }
        var kv = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(file)) { int i = line.IndexOf('='); if (i > 0) kv[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = kv["keystore"];
        PlayerSettings.Android.keystorePass = kv["password"];
        PlayerSettings.Android.keyaliasName = kv["alias"];
        PlayerSettings.Android.keyaliasPass = kv["password"];
        Debug.Log("[Farmland] signed with the upload key " + kv["keystore"] + " (" + kv["alias"] + ")");
    }

    /// <summary>The GameAnalytics keys live outside the project too: ~/Keys/FarmoraIslands/gameanalytics.txt (lines
    /// ios_key=, ios_secret=, android_key=, android_secret=, from the two games in the GameAnalytics dashboard). They are
    /// written into the SDK's settings asset (Assets/Resources/GameAnalytics/Settings.asset, kept out of git) for every
    /// phone build. Without the file the asset is left without platforms and the game sends no analytics.</summary>
    static void ConfigureGameAnalytics()
    {
        const string path = "Assets/Resources/GameAnalytics/Settings.asset";
        string file = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Personal), "Keys/FarmoraIslands/gameanalytics.txt");
        var settings = AssetDatabase.LoadAssetAtPath<GameAnalyticsSDK.Setup.Settings>(path);
        if (settings == null)
        {
            Directory.CreateDirectory("Assets/Resources/GameAnalytics");
            settings = ScriptableObject.CreateInstance<GameAnalyticsSDK.Setup.Settings>();
            AssetDatabase.CreateAsset(settings, path);
        }
        while (settings.Platforms.Count > 0) settings.RemovePlatformAtIndex(0);
        if (!File.Exists(file)) { Debug.LogWarning("[Farmland] no " + file + ": this build sends no analytics"); EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); return; }
        var kv = new System.Collections.Generic.Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(file)) { int i = line.IndexOf('='); if (i > 0) kv[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim(); }
        settings.AddPlatform(RuntimePlatform.IPhonePlayer);
        settings.UpdateGameKey(0, kv["ios_key"]); settings.UpdateSecretKey(0, kv["ios_secret"]);
        settings.AddPlatform(RuntimePlatform.Android);
        settings.UpdateGameKey(1, kv["android_key"]); settings.UpdateSecretKey(1, kv["android_secret"]);
        settings.InfoLogBuild = false;
        EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets();
        Debug.Log("[Farmland] GameAnalytics keys set (iOS " + (settings.GetGameKey(0).Length > 0) + ", Android " + (settings.GetGameKey(1).Length > 0) + ")");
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
    /// <summary>The same game for the iOS Simulator (Builds/iOSSim), to run it on the Mac and read its crash log.</summary>
    public static void BuildIosSimulator()
    {
        var sdk = PlayerSettings.iOS.sdkVersion; var arch = PlayerSettings.iOS.simulatorSdkArchitecture;
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
        PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;       // (Apple silicon Macs)
        try { Build(BuildTarget.iOS, "Builds/iOSSim"); }
        finally { PlayerSettings.iOS.sdkVersion = sdk; PlayerSettings.iOS.simulatorSdkArchitecture = arch; AssetDatabase.SaveAssets(); }
    }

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
        CreatePostFx();         // the test bot sees the same picture as a build
        EnsurePictures();
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.isPlaying = true;
    }
}
