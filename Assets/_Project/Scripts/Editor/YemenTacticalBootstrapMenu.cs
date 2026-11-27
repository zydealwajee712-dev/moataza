#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using YemenTactical.AI;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.Input;
using YemenTactical.Modes;
using YemenTactical.Player;
using YemenTactical.Weapons;

namespace YemenTactical.Editor
{
    /// <summary>
    /// One-click Unity Editor setup tools to configure 64-bit Android (ARM64 / API 26+ / IL2CPP / URP),
    /// generate starter Weapons/Attachments/Missions/Enemy Prefab, and build playable blockout scenes
    /// for all 4 Yemeni cities (Old Sana'a, Shibam Hadhramaut, Aden, Taiz) + Training Ground.
    /// </summary>
    public static class YemenTacticalBootstrapMenu
    {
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
            Debug.Log("[Yemen Tactical] Applied Android 64-bit ARM64 / IL2CPP / API 26+ / Vulkan+GLES3 / ASTC settings.");
        }

        [MenuItem("Yemen Tactical/2. Generate Starter Arsenal, Gunsmith, Enemy Prefab & NVG Material")]
        public static void GenerateStarterDataAssets()
        {
            EnsureDir("Assets/_Project/Data/Weapons");
            EnsureDir("Assets/_Project/Data/Attachments");
            EnsureDir("Assets/_Project/Data/Missions");
            EnsureDir("Assets/_Project/Prefabs/AI");
            EnsureDir("Assets/_Project/Art/Shaders");

            CreateWeapon("Weapon_AKM_Tactical", "ar_akm_tactical", "weapon_akm", WeaponClass.AssaultRifle, FireMode.FullAuto, 33f, 650f, 30, 150, 1.15f, 46f, false);
            CreateWeapon("Weapon_Sniper_Desert", "sniper_desert", "weapon_sniper", WeaponClass.SniperRifle, FireMode.SemiAuto, 95f, 52f, 5, 35, 0.25f, 18f, false);
            CreateWeapon("Weapon_SMG_CQB", "smg_cqb", "weapon_smg", WeaponClass.SMG, FireMode.FullAuto, 24f, 840f, 32, 160, 1.55f, 52f, false);
            CreateWeapon("Weapon_Shotgun_Tactical", "shotgun_tac", "weapon_shotgun", WeaponClass.Shotgun, FireMode.SemiAuto, 18f, 95f, 8, 40, 5.2f, 54f, false, pellets: 8);
            CreateWeapon("Weapon_LMG_Support", "lmg_support", "weapon_lmg", WeaponClass.LMG, FireMode.FullAuto, 36f, 600f, 100, 300, 1.85f, 48f, false);
            CreateWeapon("Weapon_Pistol_9mm", "pistol_9mm", "weapon_pistol", WeaponClass.Pistol, FireMode.SemiAuto, 26f, 360f, 15, 75, 1.3f, 54f, false);
            CreateWeapon("Weapon_RPG7", "rpg_7", "weapon_rpg", WeaponClass.RPG, FireMode.SemiAuto, 180f, 20f, 1, 4, 0.4f, 42f, true);
            CreateWeapon("Weapon_Yemeni_Jambiya", "melee_yemeni_jambiya", "weapon_jambiya", WeaponClass.Melee, FireMode.SemiAuto, 85f, 110f, 1, 0, 0f, 60f, false);

            CreateAttachment("Att_Optic_RedDot", "optic_reddot", AttachmentSlot.Optic, 1f, 0.9f, 40f, 0, 1f, false);
            CreateAttachment("Att_Optic_4xACOG", "optic_4x", AttachmentSlot.Optic, 1.05f, 0.75f, 24f, 0, 1f, false);
            CreateAttachment("Att_Muzzle_Suppressor", "muzzle_suppressor", AttachmentSlot.Muzzle, 0.92f, 0.95f, -1f, 0, 0.25f, true);
            CreateAttachment("Att_Mag_Extended", "mag_extended", AttachmentSlot.Magazine, 1.02f, 1f, -1f, 15, 1f, false);
            CreateAttachment("Att_Grip_Vertical", "grip_vertical", AttachmentSlot.Underbarrel, 0.78f, 0.85f, -1f, 0, 1f, false);

            CreateMission("Mission_01_OldSanaa", "m01_sanaa", "map_sanaa", CityMapId.OldSanaa, MissionObjectiveType.SecureZone, 10, 40f);
            CreateMission("Mission_02_Shibam", "m02_shibam", "map_shibam", CityMapId.ShibamHadhramaut, MissionObjectiveType.DefendVipOrSupply, 14, 55f);
            CreateMission("Mission_03_Aden", "m03_aden", "map_aden", CityMapId.AdenCraterPort, MissionObjectiveType.FullScaleAssault, 18, 0f);
            CreateMission("Mission_04_Taiz", "m04_taiz", "map_taiz", CityMapId.TaizAlQahirah, MissionObjectiveType.StealthSniping, 12, 0f);

            // Create Night Vision Material if shader is compiled
            Shader nvgShader = Shader.Find("YemenTactical/URP/NightVisionMobile");
            string matPath = "Assets/_Project/Art/Shaders/Mat_NightVisionMobile.mat";
            if (nvgShader != null && AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
            {
                AssetDatabase.CreateAsset(new Material(nvgShader), matPath);
            }

            // Create Tactical Enemy AI Prefab
            string enemyPrefabPath = "Assets/_Project/Prefabs/AI/Enemy_TacticalRifleman.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(enemyPrefabPath) == null)
            {
                var enemyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                enemyGo.name = "Enemy_TacticalRifleman";
                enemyGo.tag = "Enemy";
                enemyGo.AddComponent<NavMeshAgent>();
                enemyGo.AddComponent<TacticalEnemyAI>();
                PrefabUtility.SaveAsPrefabAsset(enemyGo, enemyPrefabPath);
                Object.DestroyImmediate(enemyGo);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Yemen Tactical] Generated full starter Arsenal, Attachments, 4 Yemeni City Missions, NVG Material, and Enemy AI Prefab.");
        }

        [MenuItem("Yemen Tactical/3. Build All 4 Yemeni City Blockouts + Training Ground")]
        public static void BuildAllYemeniCityScenes()
        {
            BuildCityBlockout("Sanaa", "Map_Sanaa_MVP", EnvironmentWeatherPreset.BrightDaylight, 8, 16f, 18f);
            BuildCityBlockout("Shibam", "Map_Shibam_MVP", EnvironmentWeatherPreset.Sandstorm, 10, 24f, 14f);
            BuildCityBlockout("Aden", "Map_Aden_MVP", EnvironmentWeatherPreset.Sunset, 8, 12f, 24f);
            BuildCityBlockout("Taiz", "Map_Taiz_MVP", EnvironmentWeatherPreset.NightCombat, 7, 14f, 20f);
            BuildTrainingGroundScene();
            Debug.Log("[Yemen Tactical] Built all 4 Yemeni city blockout scenes (Sana'a, Shibam, Aden, Taiz) + Training Ground.");
        }

        private static void BuildCityBlockout(string folder, string sceneName, EnvironmentWeatherPreset weatherPreset,
            int structureCount, float maxTowerHeight, float plazaRadius)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateCoreSystemsAndPlayer(weatherPreset);

            var envRoot = new GameObject($"Environment_{folder}");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = $"{folder}_Ground";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.localScale = new Vector3(16f, 1f, 16f);
            ground.isStatic = true;

            for (int i = 0; i < structureCount; i++)
            {
                float angle = (i / (float)structureCount) * Mathf.PI * 2f;
                float h = Mathf.Lerp(maxTowerHeight * 0.6f, maxTowerHeight, (i % 3) * 0.5f);
                var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tower.name = $"{folder}_Architecture_{i + 1:00}";
                tower.transform.SetParent(envRoot.transform);
                tower.transform.position = new Vector3(Mathf.Cos(angle) * plazaRadius, h * 0.5f, Mathf.Sin(angle) * plazaRadius);
                tower.transform.localScale = new Vector3(7.5f, h, 7.5f);
                tower.isStatic = true;
            }

            // Destructible tactical cover barriers with CoverPoints
            for (int i = 0; i < 6; i++)
            {
                float angle = (i / 6f) * Mathf.PI * 2f + 0.3f;
                var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrier.name = $"DestructibleCover_{i + 1:00}";
                barrier.transform.SetParent(envRoot.transform);
                barrier.transform.position = new Vector3(Mathf.Cos(angle) * (plazaRadius * 0.45f), 0.65f, Mathf.Sin(angle) * (plazaRadius * 0.45f));
                barrier.transform.localScale = new Vector3(3.2f, 1.3f, 0.8f);
                barrier.AddComponent<DestructibleCoverObject>();

                var cpObj = new GameObject($"CoverPoint_{i + 1:00}");
                cpObj.transform.SetParent(barrier.transform);
                cpObj.transform.localPosition = new Vector3(0f, -0.5f, -1.1f);
                cpObj.AddComponent<CoverPoint>();
            }

            EnsureDir($"Assets/_Project/Scenes/Maps/{folder}");
            EditorSceneManager.SaveScene(scene, $"Assets/_Project/Scenes/Maps/{folder}/{sceneName}.unity");
        }

        private static void BuildTrainingGroundScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            CreateCoreSystemsAndPlayer(EnvironmentWeatherPreset.BrightDaylight);

            var rangeRoot = new GameObject("TrainingGround_Range");
            rangeRoot.AddComponent<TrainingGroundRange>();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Range_DesertFloor";
            ground.transform.SetParent(rangeRoot.transform);
            ground.transform.localScale = new Vector3(12f, 1f, 25f);
            ground.isStatic = true;

            float[] distances = { 15f, 35f, 65f, 110f };
            for (int i = 0; i < distances.Length; i++)
            {
                var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
                target.name = $"ReactiveTarget_{distances[i]}m";
                target.tag = "Enemy";
                target.transform.SetParent(rangeRoot.transform);
                target.transform.position = new Vector3((i - 1.5f) * 4.5f, 1.1f, distances[i]);
                target.transform.localScale = new Vector3(0.9f, 1.8f, 0.25f);
                target.AddComponent<ReactiveRangeTarget>();
            }

            EnsureDir("Assets/_Project/Scenes/Maps/TrainingGround");
            EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/Maps/TrainingGround/Map_TrainingGround.unity");
        }

        private static void CreateCoreSystemsAndPlayer(EnvironmentWeatherPreset weatherPreset)
        {
            var systems = new GameObject("_CoreSystems");
            systems.AddComponent<LightweightObjectPool>();
            systems.AddComponent<SaveSystem>();
            systems.AddComponent<LocalizationManager>();
            systems.AddComponent<AndroidGraphicsManager>();
            systems.AddComponent<WeatherTimeOfDayController>();
            systems.AddComponent<MobileHapticsAndCombatFeedback>();
            systems.AddComponent<SurvivalWaveManager>();
            systems.AddComponent<TacticalSupportSystem>();

            var player = new GameObject("TacticalPlayer");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.1f, -10f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.82f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.91f, 0f);

            player.AddComponent<PlayerInputHub>();
            player.AddComponent<PlayerHealth>();
            player.AddComponent<TacticalPlayerController>();
            player.AddComponent<CameraPerspectiveController>();
            player.AddComponent<ModularWeaponController>();
            player.AddComponent<WeaponLoadoutManager>();

            var camPivot = new GameObject("CameraPivot");
            camPivot.transform.SetParent(player.transform);
            camPivot.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            if (Camera.main != null)
            {
                Camera.main.transform.SetParent(camPivot.transform);
                Camera.main.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static void CreateWeapon(string assetName, string id, string locKey, WeaponClass wClass, FireMode mode,
            float dmg, float rpm, int mag, int reserve, float spread, float adsFov, bool projectile, int pellets = 1)
        {
            string path = $"Assets/_Project/Data/Weapons/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<WeaponDataSO>(path) != null) return;

            var so = ScriptableObject.CreateInstance<WeaponDataSO>();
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

            AssetDatabase.CreateAsset(so, path);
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
