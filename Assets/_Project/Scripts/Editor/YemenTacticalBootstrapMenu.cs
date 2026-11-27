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
    /// generate starter Weapons/Attachments/Missions, and build a playable Old Sana'a MVP greybox scene.
    /// </summary>
    public static class YemenTacticalBootstrapMenu
    {
        [MenuItem("Yemen Tactical/1. Apply Android 64-bit (ARM64, API 26+, IL2CPP) Settings")]
        public static void ApplyAndroid64BitSettings()
        {
            PlayerSettings.companyName = "YemenTacticalStudio";
            PlayerSettings.productName = "Yemen Tactical Operations";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.yementactical.moataza");

            // 64-bit ARM64-v8a ONLY + IL2CPP
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // Android 8.0
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Linear PBR + Vulkan with OpenGL ES 3 fallback
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            // Mobile Landscape + Safe Area + Frame Pacing
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.stripEngineCode = true;

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            Debug.Log("[Yemen Tactical] Applied Android 64-bit ARM64 / IL2CPP / API 26+ / Vulkan+GLES3 / ASTC settings successfully.");
        }

        [MenuItem("Yemen Tactical/2. Generate Starter Arsenal, Gunsmith & Campaign Assets")]
        public static void GenerateStarterDataAssets()
        {
            EnsureDir("Assets/_Project/Data/Weapons");
            EnsureDir("Assets/_Project/Data/Attachments");
            EnsureDir("Assets/_Project/Data/Missions");

            CreateWeapon("Weapon_AKM_Tactical", "ar_akm_tactical", "weapon_akm", WeaponClass.AssaultRifle, FireMode.FullAuto, 33f, 650f, 30, 150, 1.15f, 46f, false);
            CreateWeapon("Weapon_Sniper_Desert", "sniper_desert", "weapon_sniper", WeaponClass.SniperRifle, FireMode.SemiAuto, 95f, 52f, 5, 35, 0.25f, 18f, false);
            CreateWeapon("Weapon_SMG_CQB", "smg_cqb", "weapon_smg", WeaponClass.SMG, FireMode.FullAuto, 24f, 840f, 32, 160, 1.55f, 52f, false);
            CreateWeapon("Weapon_Shotgun_Tactical", "shotgun_tac", "weapon_shotgun", WeaponClass.Shotgun, FireMode.SemiAuto, 18f, 95f, 8, 40, 5.2f, 54f, false, pellets: 8);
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

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Yemen Tactical] Generated starter Weapons (incl. Yemeni Jambiya & RPG), Attachments, and 4 Yemeni City Missions.");
        }

        [MenuItem("Yemen Tactical/3. Build Playable Old Sana'a MVP Blockout Scene")]
        public static void BuildOldSanaaMvpScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Core persistent systems
            var systems = new GameObject("_CoreSystems");
            systems.AddComponent<LightweightObjectPool>();
            systems.AddComponent<SaveSystem>();
            systems.AddComponent<LocalizationManager>();
            systems.AddComponent<AndroidGraphicsManager>();
            var weather = systems.AddComponent<WeatherTimeOfDayController>();

            // Ground Plaza (Bab al-Yaman inspired courtyard)
            var envRoot = new GameObject("Environment_OldSanaa_MVP");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "BabAlYaman_PlazaGround";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.isStatic = true;

            // Stylized multi-story Old Sana'a tower houses forming tactical alleys
            Vector3[] towerPositions =
            {
                new Vector3(-18, 8, 16), new Vector3(-8, 10, 18), new Vector3(10, 9, 18),
                new Vector3(20, 7, 14), new Vector3(-20, 9, -8), new Vector3(20, 10, -10),
                new Vector3(-12, 8, -22), new Vector3(12, 9, -22)
            };

            for (int i = 0; i < towerPositions.Length; i++)
            {
                var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tower.name = $"Sanaa_TowerHouse_{i + 1:00}";
                tower.transform.SetParent(envRoot.transform);
                tower.transform.position = towerPositions[i];
                tower.transform.localScale = new Vector3(8f, towerPositions[i].y * 2f, 8f);
                tower.isStatic = true;
            }

            // Low tactical cover stalls & stone barriers with CoverPoints
            Vector3[] coverSpots =
            {
                new Vector3(-6, 0.6f, 4), new Vector3(6, 0.6f, 5),
                new Vector3(0, 0.6f, 10), new Vector3(-9, 0.6f, -5), new Vector3(9, 0.6f, -4)
            };

            for (int i = 0; i < coverSpots.Length; i++)
            {
                var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
                barrier.name = $"Souq_CoverBarrier_{i + 1:00}";
                barrier.transform.SetParent(envRoot.transform);
                barrier.transform.position = coverSpots[i];
                barrier.transform.localScale = new Vector3(3.2f, 1.2f, 0.8f);
                barrier.isStatic = true;

                var cpObj = new GameObject($"CoverPoint_{i + 1:00}");
                cpObj.transform.SetParent(barrier.transform);
                cpObj.transform.localPosition = new Vector3(0f, -0.5f, -1.1f);
                cpObj.AddComponent<CoverPoint>();
            }

            // Player Rig
            var player = new GameObject("TacticalPlayer");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.1f, -12f);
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

            EnsureDir("Assets/_Project/Scenes/Maps/Sanaa");
            string scenePath = "Assets/_Project/Scenes/Maps/Sanaa/Map_Sanaa_MVP.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[Yemen Tactical] Saved Old Sana'a MVP Blockout Scene to {scenePath}. Bake NavMesh & assign references on TacticalPlayer to playtest!");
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
