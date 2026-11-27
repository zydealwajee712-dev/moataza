#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.UI;

namespace YemenTactical.Editor
{
    /// <summary>
    /// Builds 01_MainMenu.unity with 3D Gunsmith turntable, registers all Yemen Tactical scenes
    /// into EditorBuildSettings, and exports 64-bit ARM64 Android APK/AAB packages.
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
        public static void BuildMainMenuSceneAndSyncBuildList()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Persistent Core Bootstrap
            var bootstrap = new GameObject("_AppBootstrap");
            bootstrap.AddComponent<LightweightObjectPool>();
            bootstrap.AddComponent<SaveSystem>();
            bootstrap.AddComponent<LocalizationManager>();
            bootstrap.AddComponent<AndroidGraphicsManager>();
            bootstrap.AddComponent<AdditiveSceneLoader>();

            // 3D Gunsmith Turntable Stage
            var armoryStage = new GameObject("Gunsmith_3D_Stage");
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "WeaponPedestal";
            pedestal.transform.SetParent(armoryStage.transform);
            pedestal.transform.position = new Vector3(0f, -0.5f, 3.2f);
            pedestal.transform.localScale = new Vector3(1.8f, 0.15f, 1.8f);

            var turntable = new GameObject("WeaponTurntableRoot");
            turntable.transform.SetParent(armoryStage.transform);
            turntable.transform.position = new Vector3(0f, 0.2f, 3.2f);

            // Canvas + MainMenuController + GunsmithAndStoreUI
            var canvasObj = new GameObject("MainMenuCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            canvasObj.AddComponent<MainMenuController>();
            canvasObj.AddComponent<GunsmithAndStoreUI>();

            var eventSys = new GameObject("EventSystem");
            eventSys.AddComponent<EventSystem>();
            eventSys.AddComponent<StandaloneInputModule>();

            if (!Directory.Exists("Assets/_Project/Scenes"))
                Directory.CreateDirectory("Assets/_Project/Scenes");

            string menuScenePath = "Assets/_Project/Scenes/01_MainMenu.unity";
            EditorSceneManager.SaveScene(scene, menuScenePath);

            SyncScenesToBuildSettings();
            Debug.Log($"[Yemen Tactical] Built {menuScenePath} and synced all existing scenes to Build Settings.");
        }

        [MenuItem("Yemen Tactical/Build/Build Android 64-bit APK (ARM64)")]
        public static void BuildAndroidApk() => RunAndroidBuild(buildAppBundle: false);

        [MenuItem("Yemen Tactical/Build/Build Android 64-bit AAB (Google Play)")]
        public static void BuildAndroidAab() => RunAndroidBuild(buildAppBundle: true);

        // CLI entrypoints for headless Unity / CI runners
        public static void BuildApkCli() => RunAndroidBuild(buildAppBundle: false);
        public static void BuildAabCli() => RunAndroidBuild(buildAppBundle: true);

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

        private static void RunAndroidBuild(bool buildAppBundle)
        {
            YemenTacticalBootstrapMenu.ApplyAndroid64BitSettings();
            SyncScenesToBuildSettings();

            var enabledScenes = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) enabledScenes.Add(s.path);

            if (enabledScenes.Count == 0)
            {
                Debug.LogError("[Yemen Tactical] No scenes found! Run steps 3 & 4 under 'Yemen Tactical' menu first.");
                return;
            }

            EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            string outDir = "Builds/Android";
            Directory.CreateDirectory(outDir);

            string ext = buildAppBundle ? "aab" : "apk";
            string outPath = Path.Combine(outDir, $"YemenTactical_ARM64.{ext}");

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
                Debug.Log($"[Yemen Tactical] Android 64-bit build SUCCEEDED: {outPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[Yemen Tactical] Android build FAILED with result: {report.summary.result}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
#endif
