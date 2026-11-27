#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YemenTactical.AI;
using YemenTactical.Audio;
using YemenTactical.Graphics;
using YemenTactical.Vehicles;
using YemenTactical.Weapons;

namespace YemenTactical.Editor
{
    /// <summary>
    /// Programmatically creates URP pipeline assets (Low/Med/High/Ultra), stylized-realistic Yemeni PBR materials,
    /// playable Enemy/Vehicle/VFX/Projectile prefabs, and authentic Yemeni architectural landmarks for all 4 cities.
    /// </summary>
    public static class ProceduralYemenArtBuilder
    {
        public struct YemenMaterialPalette
        {
            public Material SanaaTerracotta;
            public Material SanaaGypsumWhite;
            public Material SanaaQamariyaGlass;
            public Material ShibamMudbrick;
            public Material DesertSand;
            public Material AdenBasalt;
            public Material AdenSea;
            public Material TaizStone;
            public Material CrateWood;
            public Material EnemyUniform;
            public Material VehicleBody;
            public Material Gunmetal;
            public Material JambiyaGold;
        }

        public static void EnsureRequiredTags()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagsProp = tagManager.FindProperty("tags");
            string[] required = { "Enemy", "HeadHitbox", "Stone", "Sand", "Gravel", "Wood", "Metal" };

            foreach (string tag in required)
            {
                bool found = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
                }
                if (!found)
                {
                    tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                    tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
                }
            }
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        public static UniversalRenderPipelineAsset[] EnsureUrpPipelineAssets(out NightVisionRenderFeature primaryNvgFeature)
        {
            EnsureDir("Assets/_Project/Settings/URP");
            EnsureDir("Assets/_Project/Art/Shaders");

            // Ensure Night Vision Material exists so Renderer Features can reference it
            string nvgMatPath = "Assets/_Project/Art/Shaders/Mat_NightVisionMobile.mat";
            Material nvgMat = AssetDatabase.LoadAssetAtPath<Material>(nvgMatPath);
            if (nvgMat == null)
            {
                Shader nvgShader = Shader.Find("YemenTactical/URP/NightVisionMobile");
                if (nvgShader != null)
                {
                    nvgMat = new Material(nvgShader);
                    AssetDatabase.CreateAsset(nvgMat, nvgMatPath);
                }
            }

            string[] names = { "URP_Low", "URP_Medium", "URP_High", "URP_Ultra" };
            float[] renderScales = { 0.72f, 0.85f, 0.95f, 1.0f };
            float[] shadowDistances = { 28f, 45f, 70f, 100f };
            int[] msaa = { 1, 2, 2, 4 };

            primaryNvgFeature = null;
            var assets = new UniversalRenderPipelineAsset[4];
            for (int i = 0; i < 4; i++)
            {
                string path = $"Assets/_Project/Settings/URP/{names[i]}.asset";
                string rendererPath = $"Assets/_Project/Settings/URP/{names[i]}_Renderer.asset";
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);

                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(rendererData, rendererPath);
                }

                // Attach NightVisionRenderFeature to the URP Renderer if missing
                NightVisionRenderFeature nvg = null;
                foreach (var f in rendererData.rendererFeatures)
                {
                    if (f is NightVisionRenderFeature existingNvg) { nvg = existingNvg; break; }
                }
                if (nvg == null)
                {
                    nvg = ScriptableObject.CreateInstance<NightVisionRenderFeature>();
                    nvg.name = "NightVisionRenderFeature";
                    nvg.SetActive(true); // Gated cleanly at runtime by NightVisionRenderFeature.GlobalNightVisionEnabled
                    if (nvgMat != null)
                    {
                        var nvgSo = new SerializedObject(nvg);
                        nvgSo.FindProperty("nightVisionMaterial").objectReferenceValue = nvgMat;
                        nvgSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    AssetDatabase.AddObjectToAsset(nvg, rendererData);

                    var rSo = new SerializedObject(rendererData);
                    var featProp = rSo.FindProperty("m_RendererFeatures");
                    if (featProp != null)
                    {
                        featProp.InsertArrayElementAtIndex(featProp.arraySize);
                        featProp.GetArrayElementAtIndex(featProp.arraySize - 1).objectReferenceValue = nvg;
                        rSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    EditorUtility.SetDirty(rendererData);
                }

                if (i == 1) primaryNvgFeature = nvg;

                if (urp == null)
                {
                    urp = UniversalRenderPipelineAsset.Create(rendererData);
                    urp.useSRPBatcher = true;
                    urp.renderScale = renderScales[i];
                    urp.shadowDistance = shadowDistances[i];
                    urp.msaaSampleCount = msaa[i];
                    urp.supportsHDR = i >= 2;
                    AssetDatabase.CreateAsset(urp, path);
                }
                assets[i] = urp;
            }

            GraphicsSettings.defaultRenderPipeline = assets[1]; // Default Medium
            QualitySettings.renderPipeline = assets[1];
            return assets;
        }

        public static UniversalRenderPipelineAsset[] EnsureUrpPipelineAssets()
        {
            return EnsureUrpPipelineAssets(out _);
        }

        public static YemenMaterialPalette EnsureMaterials()
        {
            EnsureDir("Assets/_Project/Art/Environments/Shared/Materials");
            return new YemenMaterialPalette
            {
                SanaaTerracotta = GetOrCreateLitMaterial("Mat_Sanaa_Terracotta", new Color(0.55f, 0.31f, 0.21f), 0.18f),
                SanaaGypsumWhite = GetOrCreateLitMaterial("Mat_Sanaa_GypsumWhite", new Color(0.95f, 0.93f, 0.89f), 0.25f),
                SanaaQamariyaGlass = GetOrCreateLitMaterial("Mat_Sanaa_QamariyaGlass", new Color(0.14f, 0.72f, 0.62f), 0.82f, new Color(0.12f, 0.45f, 0.38f)),
                ShibamMudbrick = GetOrCreateLitMaterial("Mat_Shibam_Mudbrick", new Color(0.75f, 0.59f, 0.41f), 0.12f),
                DesertSand = GetOrCreateLitMaterial("Mat_Desert_Sand", new Color(0.82f, 0.70f, 0.50f), 0.08f),
                AdenBasalt = GetOrCreateLitMaterial("Mat_Aden_Basalt", new Color(0.24f, 0.23f, 0.25f), 0.22f),
                AdenSea = GetOrCreateLitMaterial("Mat_Aden_Sea", new Color(0.11f, 0.39f, 0.52f), 0.88f),
                TaizStone = GetOrCreateLitMaterial("Mat_Taiz_Stone", new Color(0.52f, 0.49f, 0.44f), 0.16f),
                CrateWood = GetOrCreateLitMaterial("Mat_Souq_Wood", new Color(0.46f, 0.30f, 0.16f), 0.2f),
                EnemyUniform = GetOrCreateLitMaterial("Mat_Enemy_Tactical", new Color(0.26f, 0.28f, 0.22f), 0.2f),
                VehicleBody = GetOrCreateLitMaterial("Mat_Vehicle_Pickup", new Color(0.58f, 0.52f, 0.39f), 0.35f),
                Gunmetal = GetOrCreateLitMaterial("Mat_Weapon_Gunmetal", new Color(0.16f, 0.17f, 0.19f), 0.55f),
                JambiyaGold = GetOrCreateLitMaterial("Mat_Jambiya_Gold", new Color(0.84f, 0.66f, 0.22f), 0.78f)
            };
        }

        public static void EnsurePlayablePrefabs(in YemenMaterialPalette mats,
            out GameObject enemyPrefab,
            out GameObject vehiclePrefab,
            out GameObject rpgProjectilePrefab,
            out GameObject fragGrenadePrefab,
            out GameObject muzzleVfxPrefab,
            out GameObject impactConcretePrefab,
            out GameObject impactBloodPrefab,
            out GameObject explosionVfxPrefab)
        {
            EnsureDir("Assets/_Project/Prefabs/AI");
            EnsureDir("Assets/_Project/Prefabs/Vehicles");
            EnsureDir("Assets/_Project/Prefabs/Weapons");
            EnsureDir("Assets/_Project/Art/VFX");

            muzzleVfxPrefab = EnsureParticleVfxPrefab("Assets/_Project/Art/VFX/VFX_MuzzleFlash.prefab", new Color(1f, 0.72f, 0.2f), 0.18f, 0.08f, 12);
            impactConcretePrefab = EnsureParticleVfxPrefab("Assets/_Project/Art/VFX/VFX_ImpactConcrete.prefab", new Color(0.82f, 0.76f, 0.66f), 0.22f, 0.35f, 16);
            impactBloodPrefab = EnsureParticleVfxPrefab("Assets/_Project/Art/VFX/VFX_ImpactBlood.prefab", new Color(0.68f, 0.08f, 0.08f), 0.16f, 0.28f, 14);
            explosionVfxPrefab = EnsureParticleVfxPrefab("Assets/_Project/Art/VFX/VFX_Explosion.prefab", new Color(1f, 0.42f, 0.1f), 1.6f, 0.9f, 45);

            enemyPrefab = EnsureEnemyPrefab(mats);
            vehiclePrefab = EnsureVehiclePrefab(mats);
            rpgProjectilePrefab = EnsureExplosivePrefab("Assets/_Project/Prefabs/Weapons/Projectile_RPG7.prefab", mats.Gunmetal, true, 5f, explosionVfxPrefab);
            fragGrenadePrefab = EnsureExplosivePrefab("Assets/_Project/Prefabs/Weapons/Grenade_Frag.prefab", mats.EnemyUniform, false, 3.0f, explosionVfxPrefab);
        }

        public static void BuildSanaaTowerHouse(Transform parent, string name, Vector3 basePos, float width, float height, in YemenMaterialPalette mats)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = basePos;
            root.isStatic = true;

            // Stone ground foundation
            var baseFloor = CreateStyledBox("StoneFoundation", root.transform, new Vector3(0, 1.8f, 0), new Vector3(width + 0.3f, 3.6f, width + 0.3f), mats.TaizStone, "Stone");
            baseFloor.isStatic = true;

            // Terracotta upper mudbrick tower
            float upperH = Mathf.Max(4f, height - 3.6f);
            var body = CreateStyledBox("TerracottaTower", root.transform, new Vector3(0, 3.6f + upperH * 0.5f, 0), new Vector3(width, upperH, width), mats.SanaaTerracotta, "Stone");
            body.isStatic = true;

            // White gypsum (Qadad) decorative belts & parapet crown
            int bands = Mathf.Max(2, Mathf.FloorToInt(upperH / 3.2f));
            for (int b = 0; b < bands; b++)
            {
                float y = 4.2f + b * 3.1f;
                var belt = CreateStyledBox($"GypsumTrim_{b}", root.transform, new Vector3(0, y, 0), new Vector3(width + 0.22f, 0.34f, width + 0.22f), mats.SanaaGypsumWhite, "Stone");
                belt.isStatic = true;
            }
            var crown = CreateStyledBox("GypsumParapetCrown", root.transform, new Vector3(0, height + 0.35f, 0), new Vector3(width + 0.35f, 0.7f, width + 0.35f), mats.SanaaGypsumWhite, "Stone");
            crown.isStatic = true;

            // Destructible Qamariya stained-glass windows on two facades
            for (int w = 0; w < 2; w++)
            {
                float zOffset = (w == 0 ? 1f : -1f) * (width * 0.5f + 0.08f);
                var qamariya = CreateStyledBox($"QamariyaWindow_{w}", root.transform, new Vector3(0f, 5.6f, zOffset), new Vector3(1.5f, 1.3f, 0.16f), mats.SanaaQamariyaGlass, "Stone");
                var destr = qamariya.AddComponent<DestructibleCoverObject>();
                var so = new SerializedObject(destr);
                so.FindProperty("materialKind").enumValueIndex = (int)DestructibleMaterialKind.QamariyaStainedGlass;
                so.FindProperty("maxHealth").floatValue = 25f;
                so.FindProperty("intactVisual").objectReferenceValue = qamariya;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        public static void BuildBabAlYamanGate(Transform parent, Vector3 pos, in YemenMaterialPalette mats)
        {
            var gate = new GameObject("Landmark_BabAlYaman_Gate");
            gate.transform.SetParent(parent);
            gate.transform.position = pos;
            gate.isStatic = true;

            CreateStyledBox("LeftBastion", gate.transform, new Vector3(-5.5f, 4.5f, 0), new Vector3(4.2f, 9f, 4.5f), mats.TaizStone, "Stone").isStatic = true;
            CreateStyledBox("RightBastion", gate.transform, new Vector3(5.5f, 4.5f, 0), new Vector3(4.2f, 9f, 4.5f), mats.TaizStone, "Stone").isStatic = true;
            CreateStyledBox("ArchLintel", gate.transform, new Vector3(0f, 7.2f, 0), new Vector3(8.0f, 3.2f, 3.8f), mats.SanaaTerracotta, "Stone").isStatic = true;
            CreateStyledBox("ArchGypsumCrest", gate.transform, new Vector3(0f, 9.1f, 0), new Vector3(15.6f, 0.7f, 4.7f), mats.SanaaGypsumWhite, "Stone").isStatic = true;

            var acousticObj = new GameObject("AlleyAcousticReverb");
            acousticObj.transform.SetParent(gate.transform);
            acousticObj.transform.localPosition = Vector3.zero;
            acousticObj.AddComponent<AlleyAcousticZone>();
        }

        public static GameObject CreateViewmodelRig(Transform cameraPivot, in YemenMaterialPalette mats)
        {
            var fpsArms = new GameObject("FPS_WeaponViewmodel");
            fpsArms.transform.SetParent(cameraPivot);
            fpsArms.transform.localPosition = new Vector3(0.24f, -0.22f, 0.48f);

            // 1. Assault Rifle / Primary silhouette
            var rifleRoot = new GameObject("Model_Rifle");
            rifleRoot.transform.SetParent(fpsArms.transform, false);
            StripCol(CreateStyledBox("RifleReceiver", rifleRoot.transform, Vector3.zero, new Vector3(0.08f, 0.11f, 0.56f), mats.Gunmetal, "Untagged"));
            StripCol(CreateStyledBox("RifleBarrel", rifleRoot.transform, new Vector3(0f, 0.02f, 0.40f), new Vector3(0.035f, 0.035f, 0.34f), mats.Gunmetal, "Untagged"));
            StripCol(CreateStyledBox("WoodHandguard", rifleRoot.transform, new Vector3(0f, -0.01f, 0.18f), new Vector3(0.065f, 0.075f, 0.22f), mats.CrateWood, "Untagged"));
            StripCol(CreateStyledBox("HeritageGoldInlay", rifleRoot.transform, new Vector3(0f, 0.06f, 0.04f), new Vector3(0.05f, 0.015f, 0.14f), mats.JambiyaGold, "Untagged"));

            // 2. Tactical 9mm Pistol silhouette
            var pistolRoot = new GameObject("Model_Pistol");
            pistolRoot.transform.SetParent(fpsArms.transform, false);
            StripCol(CreateStyledBox("PistolSlide", pistolRoot.transform, new Vector3(0f, 0.02f, 0.05f), new Vector3(0.045f, 0.055f, 0.24f), mats.Gunmetal, "Untagged"));
            StripCol(CreateStyledBox("PistolGrip", pistolRoot.transform, new Vector3(0f, -0.055f, -0.03f), new Vector3(0.04f, 0.11f, 0.06f), mats.CrateWood, "Untagged"));
            pistolRoot.SetActive(false);

            // 3. RPG-7 Heavy Launcher silhouette
            var rpgRoot = new GameObject("Model_RPG7");
            rpgRoot.transform.SetParent(fpsArms.transform, false);
            var tube = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tube.name = "RPG_Tube";
            tube.transform.SetParent(rpgRoot.transform, false);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tube.transform.localScale = new Vector3(0.11f, 0.55f, 0.11f);
            StripCol(tube);
            tube.GetComponent<Renderer>().sharedMaterial = mats.EnemyUniform;
            StripCol(CreateStyledBox("RPG_Warhead", rpgRoot.transform, new Vector3(0f, 0f, 0.62f), new Vector3(0.13f, 0.13f, 0.24f), mats.SanaaTerracotta, "Untagged"));
            rpgRoot.SetActive(false);

            // 4. Traditional Yemeni Jambiya (Gold ornate hilt + curved steel blade)
            var jambiyaRoot = new GameObject("Model_YemeniJambiya");
            jambiyaRoot.transform.SetParent(fpsArms.transform, false);
            StripCol(CreateStyledBox("JambiyaHiltGold", jambiyaRoot.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.045f, 0.12f, 0.045f), mats.JambiyaGold, "Untagged"));
            var bladeLower = StripCol(CreateStyledBox("JambiyaBladeBase", jambiyaRoot.transform, new Vector3(0f, 0.06f, 0.05f), new Vector3(0.025f, 0.16f, 0.06f), mats.SanaaGypsumWhite, "Untagged"));
            bladeLower.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);
            var bladeTip = StripCol(CreateStyledBox("JambiyaCurvedTip", jambiyaRoot.transform, new Vector3(0f, 0.15f, 0.14f), new Vector3(0.02f, 0.14f, 0.045f), mats.SanaaGypsumWhite, "Untagged"));
            bladeTip.transform.localRotation = Quaternion.Euler(58f, 0f, 0f);
            jambiyaRoot.SetActive(false);

            var switcher = fpsArms.AddComponent<WeaponViewmodelSwitcher>();
            var so = new SerializedObject(switcher);
            so.FindProperty("rifleModel").objectReferenceValue = rifleRoot;
            so.FindProperty("pistolModel").objectReferenceValue = pistolRoot;
            so.FindProperty("rpgModel").objectReferenceValue = rpgRoot;
            so.FindProperty("jambiyaModel").objectReferenceValue = jambiyaRoot;
            so.ApplyModifiedPropertiesWithoutUndo();

            return fpsArms;
        }

        private static GameObject StripCol(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static GameObject EnsureEnemyPrefab(in YemenMaterialPalette mats)
        {
            string path = "Assets/_Project/Prefabs/AI/Enemy_TacticalRifleman.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject("Enemy_TacticalRifleman");
            root.tag = "Enemy";

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "TorsoBody";
            body.tag = "Enemy";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.GetComponent<Renderer>().sharedMaterial = mats.EnemyUniform;

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "HeadHitbox";
            head.tag = "HeadHitbox";
            head.transform.SetParent(root.transform);
            head.transform.localPosition = new Vector3(0f, 1.78f, 0f);
            head.transform.localScale = Vector3.one * 0.34f;
            head.GetComponent<Renderer>().sharedMaterial = mats.CrateWood;

            var rifle = CreateStyledBox("EnemyRifle", root.transform, new Vector3(0.28f, 1.25f, 0.35f), new Vector3(0.08f, 0.1f, 0.65f), mats.Gunmetal, "Enemy");
            Object.DestroyImmediate(rifle.GetComponent<Collider>());

            var eyePoint = new GameObject("EyePoint");
            eyePoint.transform.SetParent(root.transform);
            eyePoint.transform.localPosition = new Vector3(0f, 1.72f, 0.2f);

            var agent = root.AddComponent<NavMeshAgent>();
            agent.height = 1.9f;
            agent.radius = 0.4f;
            agent.speed = 4.2f;

            var audio = root.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.maxDistance = 65f;

            var ai = root.AddComponent<TacticalEnemyAI>();
            var so = new SerializedObject(ai);
            so.FindProperty("eyePoint").objectReferenceValue = eyePoint.transform;
            so.FindProperty("fireAudioSource").objectReferenceValue = audio;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject EnsureVehiclePrefab(in YemenMaterialPalette mats)
        {
            string path = "Assets/_Project/Prefabs/Vehicles/Vehicle_Tactical4x4.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var root = new GameObject("Vehicle_Tactical4x4");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1650f;

            CreateStyledBox("Chassis", root.transform, new Vector3(0, 0.8f, 0), new Vector3(2.0f, 0.65f, 4.6f), mats.VehicleBody, "Metal");
            CreateStyledBox("Cab", root.transform, new Vector3(0, 1.55f, 0.2f), new Vector3(1.85f, 0.9f, 1.9f), mats.VehicleBody, "Metal");
            CreateStyledBox("TurretMount", root.transform, new Vector3(0, 1.55f, -1.35f), new Vector3(0.25f, 0.9f, 0.25f), mats.Gunmetal, "Metal");

            var seat = new GameObject("DriverSeat");
            seat.transform.SetParent(root.transform);
            seat.transform.localPosition = new Vector3(-0.45f, 1.25f, 0.25f);

            var exit = new GameObject("ExitAnchor");
            exit.transform.SetParent(root.transform);
            exit.transform.localPosition = new Vector3(-1.7f, 0.6f, 0.2f);

            Vector3[] wheelOffsets =
            {
                new Vector3(-0.95f, 0.45f, 1.5f), new Vector3(0.95f, 0.45f, 1.5f),
                new Vector3(-0.95f, 0.45f, -1.45f), new Vector3(0.95f, 0.45f, -1.45f)
            };
            WheelCollider[] cols = new WheelCollider[4];
            Transform[] meshes = new Transform[4];

            for (int i = 0; i < 4; i++)
            {
                var wcObj = new GameObject($"WheelCol_{i}");
                wcObj.transform.SetParent(root.transform);
                wcObj.transform.localPosition = wheelOffsets[i];
                var wc = wcObj.AddComponent<WheelCollider>();
                wc.radius = 0.42f;
                wc.suspensionDistance = 0.22f;
                cols[i] = wc;

                var wm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wm.name = $"WheelMesh_{i}";
                wm.transform.SetParent(root.transform);
                wm.transform.localPosition = wheelOffsets[i];
                wm.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                wm.transform.localScale = new Vector3(0.84f, 0.18f, 0.84f);
                Object.DestroyImmediate(wm.GetComponent<Collider>());
                wm.GetComponent<Renderer>().sharedMaterial = mats.Gunmetal;
                meshes[i] = wm.transform;
            }

            var ctrl = root.AddComponent<TacticalVehicleController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("frontLeftWheel").objectReferenceValue = cols[0];
            so.FindProperty("frontRightWheel").objectReferenceValue = cols[1];
            so.FindProperty("rearLeftWheel").objectReferenceValue = cols[2];
            so.FindProperty("rearRightWheel").objectReferenceValue = cols[3];
            so.FindProperty("frontLeftMesh").objectReferenceValue = meshes[0];
            so.FindProperty("frontRightMesh").objectReferenceValue = meshes[1];
            so.FindProperty("rearLeftMesh").objectReferenceValue = meshes[2];
            so.FindProperty("rearRightMesh").objectReferenceValue = meshes[3];
            so.FindProperty("driverSeatAnchor").objectReferenceValue = seat.transform;
            so.FindProperty("exitAnchor").objectReferenceValue = exit.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject EnsureExplosivePrefab(string path, Material mat, bool impactDetonate, float fuse, GameObject explosionVfx)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = GameObject.CreatePrimitive(impactDetonate ? PrimitiveType.Capsule : PrimitiveType.Sphere);
            go.transform.localScale = impactDetonate ? new Vector3(0.14f, 0.35f, 0.14f) : Vector3.one * 0.18f;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = !impactDetonate;

            var exp = go.AddComponent<ExplosiveProjectile>();
            var so = new SerializedObject(exp);
            so.FindProperty("detonateOnImpact").boolValue = impactDetonate;
            so.FindProperty("fuseTime").floatValue = fuse;
            so.FindProperty("explosionVfxPrefab").objectReferenceValue = explosionVfx;
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject EnsureParticleVfxPrefab(string path, Color color, float startSize, float lifetime, int burstCount)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = startSize * 5f;
            main.startSize = startSize;
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, burstCount) });

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static GameObject CreateStyledBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, string tagName)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            if (!string.IsNullOrEmpty(tagName) && tagName != "Untagged") obj.tag = tagName;
            if (mat != null) obj.GetComponent<Renderer>().sharedMaterial = mat;
            return obj;
        }

        private static Material GetOrCreateLitMaterial(string name, Color color, float smoothness, Color? emission = null)
        {
            string path = $"Assets/_Project/Art/Environments/Shared/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
#endif
