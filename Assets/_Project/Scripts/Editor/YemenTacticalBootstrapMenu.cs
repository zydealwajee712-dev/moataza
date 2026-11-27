#if UNITY_EDITOR
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YemenTactical.AI;
using YemenTactical.Audio;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.Input;
using YemenTactical.Modes;
using YemenTactical.Player;
using YemenTactical.Weapons;

namespace YemenTactical.Editor
{
    /// <summary>
    /// End-to-end automated project builder for Unity Editor & GitHub Actions CI:
    /// applies Android 64-bit ARM64/API 26+ settings, generates URP presets, materials, prefabs,
    /// weapons/attachments/missions, builds all 4 Yemeni cities + Training Ground with baked NavMesh
    /// and fully wired Mobile Touch HUD, and builds interactive 01_MainMenu.unity.
    /// </summary>
    public static class YemenTacticalBootstrapMenu
    {
        [MenuItem("Yemen Tactical/0. Prepare COMPLETE Playable Project (One-Click Full Setup)")]
        public static void PrepareCompletePlayableProject()
        {
            ProceduralYemenArtBuilder.EnsureRequiredTags();
            ApplyAndroid64BitSettings();
            var urpAssets = ProceduralYemenArtBuilder.EnsureUrpPipelineAssets();
            var mats = ProceduralYemenArtBuilder.EnsureMaterials();

            ProceduralYemenArtBuilder.EnsurePlayablePrefabs(
                mats,
                out GameObject enemyPrefab,
                out GameObject vehiclePrefab,
                out GameObject rpgProjectilePrefab,
                out GameObject fragGrenadePrefab,
                out GameObject muzzleVfx,
                out GameObject impactConcrete,
                out GameObject impactBlood,
                out GameObject explosionVfx);

            GenerateStarterDataAssetsInternal(rpgProjectilePrefab, muzzleVfx, impactConcrete, impactBlood);

            BuildAllYemeniCityScenesInternal(urpAssets, mats, enemyPrefab, vehiclePrefab, fragGrenadePrefab);
            AndroidBuildAutomation.BuildMainMenuSceneAndSyncBuildList(urpAssets);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Yemen Tactical] COMPLETE playable 64-bit Android project prepared (4 Yemeni Cities + Training Ground + Main Menu + Baked NavMesh + Wired Touch HUD)!");
        }

        [MenuItem("Yemen Tactical/1. Apply Android 64-bit (ARM64, API 26+, IL2CPP) Settings")]
        public static void ApplyAndroid64BitSettings()
        {
            PlayerSettings.companyName = "YemenTacticalStudio";
            PlayerSettings.productName = "Yemen Tactical Operations";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.yementactical.moataza");

            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.stripEngineCode = true;

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Ensure Active Input Handling = Both (2) so New Input System (Touch UI, Gyro, Gamepad) works on Android
            var playerSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (playerSettingsAsset != null && playerSettingsAsset.Length > 0)
            {
                var psSo = new SerializedObject(playerSettingsAsset[0]);
                var inputProp = psSo.FindProperty("activeInputHandler");
                if (inputProp != null)
                {
                    inputProp.intValue = 2; // Both (New Input System + Legacy fallback)
                    psSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Debug.Log("[Yemen Tactical] Applied Android 64-bit ARM64 / IL2CPP / API 26+ / Vulkan+GLES3 / ASTC / InputSystem settings.");
        }

        [MenuItem("Yemen Tactical/2. Generate Starter Arsenal, Gunsmith, Prefabs & NVG Material")]
        public static void GenerateStarterDataAssets()
        {
            ProceduralYemenArtBuilder.EnsureRequiredTags();
            var mats = ProceduralYemenArtBuilder.EnsureMaterials();
            ProceduralYemenArtBuilder.EnsurePlayablePrefabs(
                mats, out _, out _, out GameObject rpgProj, out _, out GameObject muzzle, out GameObject impC, out GameObject impB, out _);
            GenerateStarterDataAssetsInternal(rpgProj, muzzle, impC, impB);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Yemen Tactical/3. Build All 4 Yemeni City Playable Scenes + Training Ground")]
        public static void BuildAllYemeniCityScenes()
        {
            ProceduralYemenArtBuilder.EnsureRequiredTags();
            var urpAssets = ProceduralYemenArtBuilder.EnsureUrpPipelineAssets();
            var mats = ProceduralYemenArtBuilder.EnsureMaterials();
            ProceduralYemenArtBuilder.EnsurePlayablePrefabs(
                mats, out GameObject enemy, out GameObject vehicle, out GameObject rpg, out GameObject frag, out GameObject muzzle, out GameObject impC, out GameObject impB, out _);
            GenerateStarterDataAssetsInternal(rpg, muzzle, impC, impB);
            BuildAllYemeniCityScenesInternal(urpAssets, mats, enemy, vehicle, frag);
        }

        private static void GenerateStarterDataAssetsInternal(GameObject rpgProjectile, GameObject muzzleVfx, GameObject impactConcrete, GameObject impactBlood)
        {
            EnsureDir("Assets/_Project/Data/Weapons");
            EnsureDir("Assets/_Project/Data/Attachments");
            EnsureDir("Assets/_Project/Data/Missions");
            EnsureDir("Assets/_Project/Art/Shaders");

            CreateWeapon("Weapon_AKM_Tactical", "ar_akm_tactical", "weapon_akm", WeaponClass.AssaultRifle, FireMode.FullAuto, 33f, 650f, 30, 150, 1.15f, 46f, false, 1, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_Sniper_Desert", "sniper_desert", "weapon_sniper", WeaponClass.SniperRifle, FireMode.SemiAuto, 95f, 52f, 5, 35, 0.25f, 18f, false, 1, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_SMG_CQB", "smg_cqb", "weapon_smg", WeaponClass.SMG, FireMode.FullAuto, 24f, 840f, 32, 160, 1.55f, 52f, false, 1, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_Shotgun_Tactical", "shotgun_tac", "weapon_shotgun", WeaponClass.Shotgun, FireMode.SemiAuto, 18f, 95f, 8, 40, 5.2f, 54f, false, 8, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_LMG_Support", "lmg_support", "weapon_lmg", WeaponClass.LMG, FireMode.FullAuto, 36f, 600f, 100, 300, 1.85f, 48f, false, 1, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_Pistol_9mm", "pistol_9mm", "weapon_pistol", WeaponClass.Pistol, FireMode.SemiAuto, 26f, 360f, 15, 75, 1.3f, 54f, false, 1, null, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_RPG7", "rpg_7", "weapon_rpg", WeaponClass.RPG, FireMode.SemiAuto, 180f, 20f, 1, 4, 0.4f, 42f, true, 1, rpgProjectile, muzzleVfx, impactConcrete, impactBlood);
            CreateWeapon("Weapon_Yemeni_Jambiya", "melee_yemeni_jambiya", "weapon_jambiya", WeaponClass.Melee, FireMode.SemiAuto, 85f, 110f, 1, 0, 0f, 60f, false, 1, null, null, null, impactBlood);

            CreateAttachment("Att_Optic_RedDot", "optic_reddot", AttachmentSlot.Optic, 1f, 0.9f, 40f, 0, 1f, false);
            CreateAttachment("Att_Optic_4xACOG", "optic_4x", AttachmentSlot.Optic, 1.05f, 0.75f, 24f, 0, 1f, false);
            CreateAttachment("Att_Muzzle_Suppressor", "muzzle_suppressor", AttachmentSlot.Muzzle, 0.92f, 0.95f, -1f, 0, 0.25f, true);
            CreateAttachment("Att_Mag_Extended", "mag_extended", AttachmentSlot.Magazine, 1.02f, 1f, -1f, 15, 1f, false);
            CreateAttachment("Att_Grip_Vertical", "grip_vertical", AttachmentSlot.Underbarrel, 0.78f, 0.85f, -1f, 0, 1f, false);

            CreateMission("Mission_01_OldSanaa", "m01_sanaa", "map_sanaa", CityMapId.OldSanaa, MissionObjectiveType.SecureZone, 10, 40f);
            CreateMission("Mission_02_Shibam", "m02_shibam", "map_shibam", CityMapId.ShibamHadhramaut, MissionObjectiveType.DefendVipOrSupply, 14, 55f);
            CreateMission("Mission_03_Aden", "m03_aden", "map_aden", CityMapId.AdenCraterPort, MissionObjectiveType.FullScaleAssault, 18, 0f);
            CreateMission("Mission_04_Taiz", "m04_taiz", "map_taiz", CityMapId.TaizAlQahirah, MissionObjectiveType.StealthSniping, 12, 0f);

            Shader nvgShader = Shader.Find("YemenTactical/URP/NightVisionMobile");
            string matPath = "Assets/_Project/Art/Shaders/Mat_NightVisionMobile.mat";
            if (nvgShader != null && AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                AssetDatabase.CreateAsset(new Material(nvgShader), matPath);
        }

        private static void BuildAllYemeniCityScenesInternal(
            UniversalRenderPipelineAsset[] urpAssets,
            in ProceduralYemenArtBuilder.YemenMaterialPalette mats,
            GameObject enemyPrefab,
            GameObject vehiclePrefab,
            GameObject fragGrenadePrefab)
        {
            BuildYemeniCityScene("Sanaa", "Map_Sanaa_MVP", CityMapId.OldSanaa, EnvironmentWeatherPreset.BrightDaylight, urpAssets, mats, enemyPrefab, null, fragGrenadePrefab);
            BuildYemeniCityScene("Shibam", "Map_Shibam_MVP", CityMapId.ShibamHadhramaut, EnvironmentWeatherPreset.Sandstorm, urpAssets, mats, enemyPrefab, vehiclePrefab, fragGrenadePrefab);
            BuildYemeniCityScene("Aden", "Map_Aden_MVP", CityMapId.AdenCraterPort, EnvironmentWeatherPreset.Sunset, urpAssets, mats, enemyPrefab, vehiclePrefab, fragGrenadePrefab);
            BuildYemeniCityScene("Taiz", "Map_Taiz_MVP", CityMapId.TaizAlQahirah, EnvironmentWeatherPreset.NightCombat, urpAssets, mats, enemyPrefab, vehiclePrefab, fragGrenadePrefab);
            BuildTrainingGroundScene(urpAssets, mats, fragGrenadePrefab);
        }

        private static void BuildYemeniCityScene(
            string folder, string sceneName, CityMapId cityId, EnvironmentWeatherPreset defaultWeather,
            UniversalRenderPipelineAsset[] urpAssets,
            in ProceduralYemenArtBuilder.YemenMaterialPalette mats,
            GameObject enemyPrefab, GameObject vehiclePrefab, GameObject fragGrenadePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var envRoot = new GameObject($"Environment_{folder}");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = $"{folder}_Ground";
            ground.tag = cityId == CityMapId.ShibamHadhramaut ? "Sand" : "Stone";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.localScale = new Vector3(16f, 1f, 16f);
            ground.GetComponent<Renderer>().sharedMaterial = cityId == CityMapId.ShibamHadhramaut ? mats.DesertSand : mats.TaizStone;
            ground.isStatic = true;

            // City-specific authentic architectural layout
            if (cityId == CityMapId.OldSanaa)
            {
                ProceduralYemenArtBuilder.BuildBabAlYamanGate(envRoot.transform, new Vector3(0, 0, 20f), mats);
                Vector3[] towerPos =
                {
                    new Vector3(-16, 0, 14), new Vector3(16, 0, 14),
                    new Vector3(-20, 0, -2), new Vector3(20, 0, -2),
                    new Vector3(-15, 0, -18), new Vector3(15, 0, -18),
                    new Vector3(-8, 0, 26), new Vector3(8, 0, 26)
                };
                for (int i = 0; i < towerPos.Length; i++)
                    ProceduralYemenArtBuilder.BuildSanaaTowerHouse(envRoot.transform, $"Sanaa_Tower_{i + 1:00}", towerPos[i], 7.2f, 13f + (i % 3) * 3.5f, mats);
            }
            else if (cityId == CityMapId.ShibamHadhramaut)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = (i / 10f) * Mathf.PI * 2f;
                    float h = 18f + (i % 3) * 5f;
                    ProceduralYemenArtBuilder.CreateStyledBox($"Shibam_Skyscraper_{i + 1:00}", envRoot.transform,
                        new Vector3(Mathf.Cos(a) * 18f, h * 0.5f, Mathf.Sin(a) * 18f), new Vector3(6.5f, h, 6.5f), mats.ShibamMudbrick, "Stone").isStatic = true;
                }
            }
            else if (cityId == CityMapId.AdenCraterPort)
            {
                // Volcanic cliff rim + shipping containers + coastal water
                ProceduralYemenArtBuilder.CreateStyledBox("Aden_CoastalSea", envRoot.transform, new Vector3(0, -0.35f, 65f), new Vector3(140f, 0.2f, 55f), mats.AdenSea, "Untagged").isStatic = true;
                for (int i = 0; i < 6; i++)
                {
                    float x = -28f + i * 11f;
                    ProceduralYemenArtBuilder.CreateStyledBox($"Aden_VolcanicCliff_{i}", envRoot.transform, new Vector3(x, 8f, -32f), new Vector3(12f, 16f + (i % 2) * 5f, 10f), mats.AdenBasalt, "Stone").isStatic = true;
                }
                for (int c = 0; c < 6; c++)
                {
                    ProceduralYemenArtBuilder.CreateStyledBox($"Port_Container_{c}", envRoot.transform,
                        new Vector3(-16f + c * 6.4f, 1.4f, 12f + (c % 2) * 5f), new Vector3(2.6f, 2.8f, 6.2f), c % 2 == 0 ? mats.SanaaTerracotta : mats.SanaaQamariyaGlass, "Metal").isStatic = true;
                }
            }
            else
            {
                // Taiz mountainous ridge & Al-Qahirah fortress walls
                ProceduralYemenArtBuilder.CreateStyledBox("Taiz_AlQahirah_Keep", envRoot.transform, new Vector3(0, 7.5f, 24f), new Vector3(22f, 15f, 10f), mats.TaizStone, "Stone").isStatic = true;
                for (int i = 0; i < 6; i++)
                {
                    float a = (i / 6f) * Mathf.PI * 2f;
                    ProceduralYemenArtBuilder.CreateStyledBox($"Taiz_TerraceWall_{i}", envRoot.transform,
                        new Vector3(Mathf.Cos(a) * 19f, 4f, Mathf.Sin(a) * 19f), new Vector3(8f, 8f, 4f), mats.TaizStone, "Stone").isStatic = true;
                }
            }

            // Destructible Cover Barriers + CoverPoints around the plaza
            Transform[] spawnPoints = new Transform[4];
            for (int i = 0; i < 6; i++)
            {
                float a = (i / 6f) * Mathf.PI * 2f + 0.25f;
                Vector3 pos = new Vector3(Mathf.Cos(a) * 8.5f, 0.65f, Mathf.Sin(a) * 8.5f);
                var barrier = ProceduralYemenArtBuilder.CreateStyledBox($"Souq_DestructibleCover_{i + 1:00}", envRoot.transform, pos, new Vector3(3.0f, 1.3f, 0.75f), mats.CrateWood, "Wood");
                var destr = barrier.AddComponent<DestructibleCoverObject>();
                MobileHudBuilder.SetRef(destr, "intactVisual", barrier);

                var cpObj = new GameObject($"CoverPoint_{i + 1:00}");
                cpObj.transform.SetParent(barrier.transform);
                cpObj.transform.localPosition = new Vector3(0f, -0.5f, -1.15f);
                cpObj.AddComponent<CoverPoint>();
            }

            for (int s = 0; s < 4; s++)
            {
                float a = (s / 4f) * Mathf.PI * 2f + 0.6f;
                var sp = new GameObject($"EnemySpawn_{s + 1:00}");
                sp.transform.SetParent(envRoot.transform);
                sp.transform.position = new Vector3(Mathf.Cos(a) * 14f, 0.1f, Mathf.Sin(a) * 14f);
                spawnPoints[s] = sp.transform;
            }

            if (vehiclePrefab != null)
            {
                var veh = (GameObject)PrefabUtility.InstantiatePrefab(vehiclePrefab);
                veh.transform.position = new Vector3(8f, 0.6f, -10f);
            }

            // Bake NavMesh automatically so TacticalEnemyAI navigates immediately!
            var navSurface = ground.AddComponent<NavMeshSurface>();
            navSurface.BuildNavMesh();

            CreateFullyWiredPlayerAndSystems(defaultWeather, urpAssets, mats, enemyPrefab, spawnPoints, fragGrenadePrefab);

            EnsureDir($"Assets/_Project/Scenes/Maps/{folder}");
            EditorSceneManager.SaveScene(scene, $"Assets/_Project/Scenes/Maps/{folder}/{sceneName}.unity");
        }

        private static void BuildTrainingGroundScene(
            UniversalRenderPipelineAsset[] urpAssets,
            in ProceduralYemenArtBuilder.YemenMaterialPalette mats,
            GameObject fragGrenadePrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var rangeRoot = new GameObject("TrainingGround_Range");
            rangeRoot.AddComponent<TrainingGroundRange>();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Range_DesertFloor";
            ground.tag = "Sand";
            ground.transform.SetParent(rangeRoot.transform);
            ground.transform.localScale = new Vector3(12f, 1f, 25f);
            ground.GetComponent<Renderer>().sharedMaterial = mats.DesertSand;
            ground.isStatic = true;

            float[] distances = { 15f, 35f, 65f, 110f };
            for (int i = 0; i < distances.Length; i++)
            {
                var target = ProceduralYemenArtBuilder.CreateStyledBox($"ReactiveTarget_{distances[i]}m", rangeRoot.transform,
                    new Vector3((i - 1.5f) * 4.5f, 1.1f, distances[i]), new Vector3(0.9f, 1.8f, 0.25f), mats.SanaaTerracotta, "Enemy");
                var rt = target.AddComponent<ReactiveRangeTarget>();
                var so = new SerializedObject(rt);
                so.FindProperty("rangeMeters").floatValue = distances[i];
                so.FindProperty("moveSideToSide").boolValue = i >= 2;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            CreateFullyWiredPlayerAndSystems(EnvironmentWeatherPreset.BrightDaylight, urpAssets, mats, null, null, fragGrenadePrefab);

            EnsureDir("Assets/_Project/Scenes/Maps/TrainingGround");
            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/Maps/TrainingGround/Map_TrainingGround.unity");
        }

        private static void CreateFullyWiredPlayerAndSystems(
            EnvironmentWeatherPreset defaultWeather,
            UniversalRenderPipelineAsset[] urpAssets,
            in ProceduralYemenArtBuilder.YemenMaterialPalette mats,
            GameObject enemyPrefab,
            Transform[] enemySpawnPoints,
            GameObject fragGrenadePrefab)
        {
            // Core Systems
            var systems = new GameObject("_CoreSystems");
            systems.AddComponent<LightweightObjectPool>();
            systems.AddComponent<SaveSystem>();
            systems.AddComponent<LocalizationManager>();
            systems.AddComponent<AdditiveSceneLoader>();
            systems.AddComponent<MobileHapticsAndCombatFeedback>();

            var gfx = systems.AddComponent<AndroidGraphicsManager>();
            var gfxSo = new SerializedObject(gfx);
            var urpArr = gfxSo.FindProperty("presetAssets");
            urpArr.arraySize = 4;
            for (int i = 0; i < 4; i++) urpArr.GetArrayElementAtIndex(i).objectReferenceValue = urpAssets[i];
            ProceduralYemenArtBuilder.EnsureUrpPipelineAssets(out NightVisionRenderFeature nvgFeature);
            if (nvgFeature != null)
                gfxSo.FindProperty("nightVisionFeature").objectReferenceValue = nvgFeature;
            gfxSo.ApplyModifiedPropertiesWithoutUndo();

            var weather = systems.AddComponent<WeatherTimeOfDayController>();
            var weatherSo = new SerializedObject(weather);
            weatherSo.FindProperty("sunLight").objectReferenceValue = Object.FindFirstObjectByType<Light>();
            weatherSo.FindProperty("initialPreset").enumValueIndex = (int)defaultWeather;
            weatherSo.ApplyModifiedPropertiesWithoutUndo();

            var audioMgr = systems.AddComponent<SpatialCombatAudioManager>();
            var oudSource = systems.AddComponent<AudioSource>();
            oudSource.spatialBlend = 0f;
            MobileHudBuilder.SetRef(audioMgr, "calmOudLayer", oudSource);

            SurvivalWaveManager waveMgr = null;
            CampaignMissionManager campMgr = null;
            TeamDeathmatchManager tdmMgr = null;
            if (enemyPrefab != null && enemySpawnPoints != null && enemySpawnPoints.Length > 0)
            {
                waveMgr = systems.AddComponent<SurvivalWaveManager>();
                var wSo = new SerializedObject(waveMgr);
                wSo.FindProperty("enemyPrefab").objectReferenceValue = enemyPrefab;
                var spProp = wSo.FindProperty("spawnPoints");
                spProp.arraySize = enemySpawnPoints.Length;
                for (int i = 0; i < enemySpawnPoints.Length; i++)
                    spProp.GetArrayElementAtIndex(i).objectReferenceValue = enemySpawnPoints[i];
                wSo.ApplyModifiedPropertiesWithoutUndo();

                campMgr = systems.AddComponent<CampaignMissionManager>();
                tdmMgr = systems.AddComponent<TeamDeathmatchManager>();
                var tdmSo = new SerializedObject(tdmMgr);
                tdmSo.FindProperty("hostileBotPrefab").objectReferenceValue = enemyPrefab;
                var redProp = tdmSo.FindProperty("redSpawnPoints");
                redProp.arraySize = enemySpawnPoints.Length;
                for (int i = 0; i < enemySpawnPoints.Length; i++)
                    redProp.GetArrayElementAtIndex(i).objectReferenceValue = enemySpawnPoints[i];
                tdmSo.ApplyModifiedPropertiesWithoutUndo();

                var modeBoot = systems.AddComponent<GameModeBootstrapper>();
                MobileHudBuilder.SetRef(modeBoot, "survivalWaveManager", waveMgr);
                MobileHudBuilder.SetRef(modeBoot, "campaignMissionManager", campMgr);
                MobileHudBuilder.SetRef(modeBoot, "teamDeathmatchManager", tdmMgr);
            }

            var support = systems.AddComponent<TacticalSupportSystem>();

            // Tactical Player Rig (100% wired!)
            var player = new GameObject("TacticalPlayer");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.05f, -12f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.82f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.91f, 0f);

            // TPS Body Mesh (visible in TPS, ShadowsOnly in FPS)
            var tpsBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            tpsBody.name = "Warrior_TPS_Body";
            tpsBody.transform.SetParent(player.transform);
            tpsBody.transform.localPosition = new Vector3(0f, 0.91f, 0f);
            Object.DestroyImmediate(tpsBody.GetComponent<Collider>());
            tpsBody.GetComponent<Renderer>().sharedMaterial = mats.SanaaTerracotta;

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(player.transform);
            camPivot.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.transform.SetParent(camPivot.transform);
            mainCam.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            var fpsViewmodel = ProceduralYemenArtBuilder.CreateViewmodelRig(camPivot.transform, mats);
            var muzzlePoint = new GameObject("MuzzlePoint");
            muzzlePoint.transform.SetParent(fpsViewmodel.transform);
            muzzlePoint.transform.localPosition = new Vector3(0f, 0.02f, 0.62f);

            var weaponAudio = player.AddComponent<AudioSource>();
            weaponAudio.spatialBlend = 0f;

            var inputHub = player.AddComponent<PlayerInputHub>();
            var playerHealth = player.AddComponent<PlayerHealth>();
            var playerCtrl = player.AddComponent<TacticalPlayerController>();
            var camCtrl = player.AddComponent<CameraPerspectiveController>();
            var weaponCtrl = player.AddComponent<ModularWeaponController>();
            var loadoutMgr = player.AddComponent<WeaponLoadoutManager>();

            MobileHudBuilder.SetRef(support, "playerHealth", playerHealth);
            if (tdmMgr != null) MobileHudBuilder.SetRef(tdmMgr, "playerHealth", playerHealth);

            var vmSwitcher = fpsViewmodel.GetComponent<WeaponViewmodelSwitcher>();
            if (vmSwitcher != null)
            {
                MobileHudBuilder.SetRef(vmSwitcher, "loadoutManager", loadoutMgr);
                MobileHudBuilder.SetRef(vmSwitcher, "weaponController", weaponCtrl);
            }

            // Wire TacticalPlayerController
            MobileHudBuilder.SetRef(playerCtrl, "inputHub", inputHub);
            MobileHudBuilder.SetRef(playerCtrl, "playerHealth", playerHealth);
            MobileHudBuilder.SetRef(playerCtrl, "cameraPivot", camPivot.transform);

            // Wire CameraPerspectiveController
            var camSo = new SerializedObject(camCtrl);
            camSo.FindProperty("inputHub").objectReferenceValue = inputHub;
            camSo.FindProperty("cameraPivot").objectReferenceValue = camPivot.transform;
            camSo.FindProperty("mainCamera").objectReferenceValue = mainCam;
            camSo.FindProperty("fpsArmsRoot").objectReferenceValue = fpsViewmodel;
            var bodyRenderers = camSo.FindProperty("tpsBodyRenderers");
            bodyRenderers.arraySize = 1;
            bodyRenderers.GetArrayElementAtIndex(0).objectReferenceValue = tpsBody.GetComponent<Renderer>();
            camSo.ApplyModifiedPropertiesWithoutUndo();

            // Load 4 starter weapons (AKM, Pistol, RPG-7, Yemeni Jambiya)
            var akm = AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_AKM_Tactical.asset");
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_Pistol_9mm.asset");
            var rpg = AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_RPG7.asset");
            var jambiya = AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_Yemeni_Jambiya.asset");

            // Wire ModularWeaponController
            MobileHudBuilder.SetRef(weaponCtrl, "weaponData", akm);
            MobileHudBuilder.SetRef(weaponCtrl, "inputHub", inputHub);
            MobileHudBuilder.SetRef(weaponCtrl, "playerController", playerCtrl);
            MobileHudBuilder.SetRef(weaponCtrl, "cameraController", camCtrl);
            MobileHudBuilder.SetRef(weaponCtrl, "aimCamera", mainCam);
            MobileHudBuilder.SetRef(weaponCtrl, "muzzlePoint", muzzlePoint.transform);
            MobileHudBuilder.SetRef(weaponCtrl, "audioSource", weaponAudio);

            // Wire WeaponLoadoutManager (all 4 slots + frag grenade!)
            var loadSo = new SerializedObject(loadoutMgr);
            loadSo.FindProperty("inputHub").objectReferenceValue = inputHub;
            loadSo.FindProperty("weaponController").objectReferenceValue = weaponCtrl;
            loadSo.FindProperty("throwOrigin").objectReferenceValue = camPivot.transform;
            loadSo.FindProperty("fragGrenadePrefab").objectReferenceValue = fragGrenadePrefab;
            var slotsProp = loadSo.FindProperty("slots");
            slotsProp.arraySize = 4;
            WeaponDataSO[] starterSlots = { akm, pistol, rpg, jambiya };
            for (int i = 0; i < 4; i++)
                slotsProp.GetArrayElementAtIndex(i).FindPropertyRelative("weapon").objectReferenceValue = starterSlots[i];
            loadSo.ApplyModifiedPropertiesWithoutUndo();

            // Build complete wired Mobile Touch HUD Canvas (including Shop & Pause/Settings)!
            MobileHudBuilder.BuildPlayableCombatHud(inputHub, playerHealth, weaponCtrl, loadoutMgr, waveMgr, weather, player.transform);
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static void CreateWeapon(string assetName, string id, string locKey, WeaponClass wClass, FireMode mode,
            float dmg, float rpm, int mag, int reserve, float spread, float adsFov, bool projectile, int pellets,
            GameObject projectilePrefab, GameObject muzzleVfx, GameObject impactConcrete, GameObject impactBlood)
        {
            string path = $"Assets/_Project/Data/Weapons/{assetName}.asset";
            var so = AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path);
            bool isNew = so == null;
            if (isNew) so = ScriptableObject.CreateInstance<WeaponDataSO>();

            so.weaponId = id;
            so.localizationKey = locKey;
            so.weaponClass = wClass;
            so.fireMode = mode;
            so.damage = dmg;
            so.fireRateRpm = rpm;
            so.magazineCapacity = mag;
            so.maxReserveAmmo = reserve;
            so.baseSpreadDegrees = spread;
            so.adsFov = adsFov;
            so.usesPhysicalProjectile = projectile;
            so.pelletsPerShot = pellets;
            so.projectilePrefab = projectilePrefab;
            so.muzzleFlashPrefab = muzzleVfx;
            so.impactConcretePrefab = impactConcrete;
            so.impactBloodPrefab = impactBlood;

            if (isNew) AssetDatabase.CreateAsset(so, path);
            else EditorUtility.SetDirty(so);
        }

        private static void CreateAttachment(string assetName, string id, AttachmentSlot slot,
            float recoilMult, float spreadMult, float adsFovOverride, int extraMag, float noiseMult, bool suppressed)
        {
            string path = $"Assets/_Project/Data/Attachments/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<WeaponAttachmentSO>(path) != null) return;

            var so = ScriptableObject.CreateInstance<WeaponAttachmentSO>();
            so.attachmentId = id;
            so.localizationKey = id;
            so.slot = slot;
            so.recoilMultiplier = recoilMult;
            so.spreadMultiplier = spreadMult;
            so.adsFovOverride = adsFovOverride;
            so.extraMagazineCapacity = extraMag;
            so.noiseRadiusMultiplier = noiseMult;
            so.isSuppressed = suppressed;

            AssetDatabase.CreateAsset(so, path);
        }

        private static void CreateMission(string assetName, string id, string titleKey, CityMapId map,
            MissionObjectiveType objType, int kills, float holdSec)
        {
            string path = $"Assets/_Project/Data/Missions/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<CampaignMissionSO>(path) != null) return;

            var so = ScriptableObject.CreateInstance<CampaignMissionSO>();
            so.missionId = id;
            so.titleKey = titleKey;
            so.cityMap = map;
            so.objectiveType = objType;
            so.targetEliminations = kills;
            so.zoneHoldDurationSeconds = holdSec;

            AssetDatabase.CreateAsset(so, path);
        }
    }
}
#endif
