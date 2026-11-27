using UnityEngine;

namespace YemenTactical.Weapons
{
    public enum WeaponClass { AssaultRifle, SniperRifle, SMG, Shotgun, LMG, Pistol, RPG, Melee }
    public enum FireMode { FullAuto, SemiAuto, Burst }
    public enum AttachmentSlot { Optic, Muzzle, Magazine, Underbarrel, Camo }
    public enum ThrowableType { Frag, Smoke, Flashbang }

    [CreateAssetMenu(menuName = "YemenTactical/Weapon Attachment", fileName = "Attachment_New")]
    public class WeaponAttachmentSO : ScriptableObject
    {
        public string attachmentId;
        public string localizationKey;
        public AttachmentSlot slot;
        public int unlockCost = 150;
        public GameObject attachmentPrefab;
        public Material camoOverrideMaterial;

        [Header("Stat Modifiers")]
        public float recoilMultiplier = 1f;
        public float spreadMultiplier = 1f;
        public float adsFovOverride = -1f;       // > 0 overrides ADS FOV (e.g., 4x Scope = 22)
        public int extraMagazineCapacity = 0;
        public float noiseRadiusMultiplier = 1f; // e.g., Suppressor = 0.25f
        public bool isSuppressed = false;
        public AudioClip suppressedFireClip;
    }

    [CreateAssetMenu(menuName = "YemenTactical/Weapon Data", fileName = "Weapon_New")]
    public class WeaponDataSO : ScriptableObject
    {
        public string weaponId;
        public string localizationKey;
        public WeaponClass weaponClass;
        public FireMode fireMode = FireMode.FullAuto;
        public int unlockCost = 0;
        public GameObject weaponModelPrefab;

        [Header("Ballistics & Damage")]
        public float damage = 32f;
        public float headshotMultiplier = 2.1f;
        public float fireRateRpm = 650f;
        public int burstCount = 3;
        public float maxRange = 160f;
        public int pelletsPerShot = 1;           // > 1 for Shotguns
        public float baseSpreadDegrees = 1.2f;
        public float adsSpreadMultiplier = 0.25f;
        public float adsFov = 48f;
        public float noiseRadius = 48f;

        [Header("Projectile (Used for RPG / Heavy)")]
        public bool usesPhysicalProjectile = false;
        public GameObject projectilePrefab;
        public float projectileSpeed = 48f;

        [Header("Magazine & Reload")]
        public int magazineCapacity = 30;
        public int maxReserveAmmo = 150;
        public float reloadDuration = 2.1f;

        [Header("Recoil Pattern (X = Horizontal, Y = Vertical Kick)")]
        public Vector2[] recoilPattern =
        {
            new Vector2(0.15f, 1.05f),
            new Vector2(-0.18f, 1.15f),
            new Vector2(0.22f, 1.00f),
            new Vector2(-0.12f, 1.20f)
        };
        public float recoilRandomJitter = 0.18f;

        [Header("Pooled VFX & Audio")]
        public GameObject muzzleFlashPrefab;
        public GameObject bulletTracerPrefab;
        public GameObject impactConcretePrefab;
        public GameObject impactBloodPrefab;
        public GameObject shellCasingPrefab;
        public AudioClip fireClip;
        public AudioClip reloadClip;
        public AudioClip emptyClip;
    }
}
