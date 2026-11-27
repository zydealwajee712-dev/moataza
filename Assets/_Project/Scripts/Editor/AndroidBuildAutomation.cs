#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.UI;

namespace YemenTactical.Editor
{
    /// <summary>
    /// Builds an interactive 01_MainMenu.unity with wired city/weather/graphics/deploy buttons,
    /// syncs all scenes into EditorBuildSettings, and provides Local + GitHub Actions CI
    /// entrypoints to build 64-bit ARM64 Android 8.0+ (API 26+) APK & AAB binaries.
    /// </summary>
    public static class AndroidBuildAutomation
    {
        private static readonly string[] ExpectedScenes =
        {
            "Assets/_Project/Scenes/01_MainMenu.unity",
            "Assets/_Project/Scenes/Maps/Sanaa/Map_Sanaa_MVP.unity",
            "Assets/_Project/Scenes/Maps/Shibam/Map_Shibam_MVP.unity",
            "Assets/_Project/Scenes/Maps/Aden/Map_Aden_MVP.unity",
            "Assets/_Project/Scenes/Maps/Taiz/Map_Taiz_MVP.unity",
            "Assets/_Project/Scenes/Maps/TrainingGround/Map_TrainingGround.unity"
        };

        [MenuItem("Yemen Tactical/4. Build Main Menu & Gunsmith Armory Scene + Sync Build Settings")]
        public static void BuildMainMenuSceneMenu()
        {
            var urpAssets = ProceduralYemenArtBuilder.EnsureUrpPipelineAssets();
            BuildMainMenuSceneAndSyncBuildList(urpAssets);
        }

        public static void BuildMainMenuSceneAndSyncBuildList(UniversalRenderPipelineAsset[] urpAssets)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Core Bootstrap
            var bootstrap = new GameObject("_AppBootstrap");
            bootstrap.AddComponent<LightweightObjectPool>();
            bootstrap.AddComponent<SaveSystem>();
            bootstrap.AddComponent<LocalizationManager>();
            bootstrap.AddComponent<AdditiveSceneLoader>();

            var gfx = bootstrap.AddComponent<AndroidGraphicsManager>();
            if (urpAssets != null && urpAssets.Length == 4)
            {
                var gfxSo = new SerializedObject(gfx);
                var arr = gfxSo.FindProperty("presetAssets");
                arr.arraySize = 4;
                for (int i = 0; i < 4; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = urpAssets[i];
                gfxSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 3D Gunsmith Armory Backdrop
            var mats = ProceduralYemenArtBuilder.EnsureMaterials();
            var armoryStage = new GameObject("Gunsmith_3D_Stage");
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "WeaponPedestal";
            pedestal.transform.SetParent(armoryStage.transform);
            pedestal.transform.position = new Vector3(0f, -0.8f, 3.6f);
            pedestal.transform.localScale = new Vector3(2.2f, 0.2f, 2.2f);
            pedestal.GetComponent<Renderer>().sharedMaterial = mats.TaizStone;

            var turntable = new GameObject("WeaponTurntableRoot");
            turntable.transform.SetParent(armoryStage.transform);
            turntable.transform.position = new Vector3(0f, 0.1f, 3.6f);
            ProceduralYemenArtBuilder.CreateViewmodelRig(turntable.transform, mats);

            // Interactive Main Menu Canvas
            var canvasObj = new GameObject("MainMenuCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            var bg = MobileHudBuilder.CreateRect("BackdropPanel", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.11f, 0.72f);

            var menuCtrl = canvasObj.AddComponent<MainMenuController>();
            var gunsmithUi = canvasObj.AddComponent<GunsmithAndStoreUI>();
            MobileHudBuilder.SetRef(gunsmithUi, "weaponTurntableRoot", turntable.transform);

            MobileHudBuilder.CreateTmpLabel("GameTitle", "YEMEN TACTICAL OPERATIONS", bg, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(960, 70), 46);
            var summaryTxt = MobileHudBuilder.CreateTmpLabel("SelectedSummary", "Old Sana'a  •  Bright Daylight", bg, new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(760, 44), 26);
            MobileHudBuilder.SetRef(menuCtrl, "selectedSummaryText", summaryTxt);

            // Game Mode Selector Row
            string[] modeNames = { "CAMPAIGN", "SURVIVAL WAVES", "TEAM DEATHMATCH", "TRAINING RANGE" };
            for (int m = 0; m < modeNames.Length; m++)
            {
                var btn = MobileHudBuilder.CreateClickButton($"Btn_Mode_{m}", modeNames[m], bg, new Vector2(0.5f, 0.5f), new Vector2(-465 + m * 310, 245), new Vector2(285, 76), new Color(0.16f, 0.42f, 0.34f, 0.92f));
                UnityEventTools.AddIntPersistentListener(btn.onClick, menuCtrl.SelectMode, m);
            }

            // City Selector Row (4 Yemeni Cities + Training)
            string[] cityNames = { "OLD SANA'A", "SHIBAM", "ADEN PORT", "TAIZ CASTLE", "TRAINING" };
            for (int i = 0; i < cityNames.Length; i++)
            {
                var btn = MobileHudBuilder.CreateClickButton($"Btn_City_{i}", cityNames[i], bg, new Vector2(0.5f, 0.5f), new Vector2(-560 + i * 280, 125), new Vector2(250, 88), new Color(0.55f, 0.31f, 0.21f, 0.92f));
                UnityEventTools.AddIntPersistentListener(btn.onClick, menuCtrl.SelectCity, i);
            }

            // Weather Selector Row
            string[] weatherNames = { "DAYLIGHT", "SUNSET", "SANDSTORM", "NIGHT (NVG)" };
            for (int i = 0; i < weatherNames.Length; i++)
            {
                var btn = MobileHudBuilder.CreateClickButton($"Btn_Weather_{i}", weatherNames[i], bg, new Vector2(0.5f, 0.5f), new Vector2(-420 + i * 280, 5), new Vector2(250, 76), new Color(0.18f, 0.32f, 0.42f, 0.9f));
                UnityEventTools.AddIntPersistentListener(btn.onClick, menuCtrl.SelectWeather, i);
            }

            // Graphics Quality, FPS & Language Selector Row
            string[] gfxNames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            for (int i = 0; i < gfxNames.Length; i++)
            {
                var btn = MobileHudBuilder.CreateClickButton($"Btn_Gfx_{i}", gfxNames[i], bg, new Vector2(0.5f, 0.5f), new Vector2(-570 + i * 180, -105), new Vector2(165, 66), new Color(0.22f, 0.24f, 0.28f, 0.9f));
                UnityEventTools.AddIntPersistentListener(btn.onClick, menuCtrl.SetGraphicsQuality, i);
            }

            var fps30Btn = MobileHudBuilder.CreateClickButton("Btn_30FPS", "30 FPS", bg, new Vector2(0.5f, 0.5f), new Vector2(160, -105), new Vector2(130, 66), new Color(0.22f, 0.36f, 0.28f, 0.9f));
            UnityEventTools.AddBoolPersistentListener(fps30Btn.onClick, menuCtrl.SetFrameRate60, false);

            var fps60Btn = MobileHudBuilder.CreateClickButton("Btn_60FPS", "60 FPS", bg, new Vector2(0.5f, 0.5f), new Vector2(305, -105), new Vector2(130, 66), new Color(0.18f, 0.55f, 0.32f, 0.9f));
            UnityEventTools.AddBoolPersistentListener(fps60Btn.onClick, menuCtrl.SetFrameRate60, true);

            var langArBtn = MobileHudBuilder.CreateClickButton("Btn_LangAr", "العربية", bg, new Vector2(0.5f, 0.5f), new Vector2(455, -105), new Vector2(135, 66), new Color(0.45f, 0.34f, 0.16f, 0.9f));
            UnityEventTools.AddBoolPersistentListener(langArBtn.onClick, menuCtrl.SetLanguageArabic, true);

            var langEnBtn = MobileHudBuilder.CreateClickButton("Btn_LangEn", "ENGLISH", bg, new Vector2(0.5f, 0.5f), new Vector2(605, -105), new Vector2(135, 66), new Color(0.28f, 0.32f, 0.42f, 0.9f));
            UnityEventTools.AddBoolPersistentListener(langEnBtn.onClick, menuCtrl.SetLanguageArabic, false);

            // Big DEPLOY Button
            var deployBtn = MobileHudBuilder.CreateClickButton("Btn_Deploy", "DEPLOY TO COMBAT", bg, new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(460, 110), new Color(0.82f, 0.24f, 0.16f, 0.98f));
            UnityEventTools.AddPersistentListener(deployBtn.onClick, menuCtrl.DeployToMatch);

            var eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            eventSys.AddComponent<InputSystemUIInputModule>();

            if (!Directory.Exists("Assets/_Project/Scenes"))
                Directory.CreateDirectory("Assets/_Project/Scenes");

            string menuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
            EditorSceneManager.SaveScene(scene, menuScenePath);
            SyncScenesToBuildSettings();
        }

        [MenuItem("Yemen Tactical/Build/Build Android 64-bit APK (ARM64)")]
        public static void BuildAndroidApk() => RunAndroidBuild(buildAppBundle: false, runFullBootstrap: true);

        [MenuItem("Yemen Tactical/Build/Build Android 64-bit AAB (Google Play)")]
        public static void BuildAndroidAab() => RunAndroidBuild(buildAppBundle: true, runFullBootstrap: true);

        /// <summary>
        /// Main entrypoint invoked by GitHub Actions (game-ci/unity-builder@v4).
        /// Automatically prepares all playable scenes/assets/NavMesh and exports 64-bit ARM64 APK or AAB.
        /// </summary>
        public static void BuildFromCi()
        {
            string formatEnv = Environment.GetEnvironmentVariable("BUILD_FORMAT") ?? "apk";
            bool isAab = string.Equals(formatEnv, "aab", StringComparison.OrdinalIgnoreCase)
                         || HasCliFlag("-androidAppBundle");

            string customPath = GetCliArgValue("-customBuildPath");
            RunAndroidBuild(buildAppBundle: isAab, runFullBootstrap: true, overrideOutputPath: customPath);
        }

        private static void SyncScenesToBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in ExpectedScenes)
            {
                if (File.Exists(path))
                    list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void RunAndroidBuild(bool buildAppBundle, bool runFullBootstrap, string overrideOutputPath = null)
        {
            if (runFullBootstrap)
                YemenTacticalBootstrapMenu.PrepareCompletePlayableProject();
            else
                YemenTacticalBootstrapMenu.ApplyAndroid64BitSettings();

            SyncScenesToBuildSettings();

            var enabledScenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) enabledScenes.Add(s.path);

            if (enabledScenes.Count == 0)
            {
                Debug.LogError("[Yemen Tactical] No scenes found to build!");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            // Enforce Android 64-bit ARM64-v8a + API 26+ (Android 8.0) + IL2CPP right before build
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Optional CI Release Keystore signing via environment variables
            string ksPath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            string ksPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            string keyPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASS");
            if (!string.IsNullOrEmpty(ksPath) && File.Exists(ksPath) && !string.IsNullOrEmpty(ksPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ksPath;
                PlayerSettings.Android.keystorePass = ksPass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }

            string ext = buildAppBundle ? "aab" : "apk";
            string outPath = !string.IsNullOrEmpty(overrideOutputPath)
                ? overrideOutputPath
                : Path.Combine("build/Android", $"YemenTactical_ARM64_API26.{ext}");

            if (Directory.Exists(outPath))
                outPath = Path.Combine(outPath, $"YemenTactical_ARM64_API26.{ext}");
            else if (!outPath.EndsWith($".{ext}", StringComparison.OrdinalIgnoreCase))
                outPath = $"{outPath}.{ext}";

            string dir = Path.GetDirectoryName(outPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = outPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Yemen Tactical] Android 64-bit ARM64 build SUCCEEDED: {outPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[Yemen Tactical] Android 64-bit build FAILED: {report.summary.result}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static bool HasCliFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string GetCliArgValue(string argName)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], argName, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }
}
#endif
