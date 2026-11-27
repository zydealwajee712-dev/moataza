using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using YemenTactical.Audio;
using YemenTactical.Core;
using YemenTactical.Input;
using YemenTactical.Player;

namespace YemenTactical.Weapons
{
    public class ModularWeaponController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private WeaponDataSO weaponData;
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private TacticalPlayerController playerController;
        [SerializeField] private CameraPerspectiveController cameraController;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform shellEjectPoint;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Gunsmith Sockets")]
        [SerializeField] private Transform opticSocket;
        [SerializeField] private Transform muzzleSocket;
        [SerializeField] private Transform underbarrelSocket;
        [SerializeField] private Renderer[] camoTargetRenderers;

        private float _effectiveRecoilMult = 1f;
        private float _effectiveSpreadMult = 1f;
        private float _effectiveNoiseRadius = 45f;
        private int _effectiveMagCapacity = 30;
        private bool _isSuppressed;
        private AudioClip _activeFireClip;

        private int _currentAmmo;
        private int _reserveAmmo;
        private float _nextFireTime;
        private int _shotIndex;
        private bool _isReloading;
        private bool _isBurstFiring;

        private readonly Dictionary<AttachmentSlot, GameObject> _spawnedAttachments = new Dictionary<AttachmentSlot, GameObject>(5);

        public WeaponDataSO ActiveWeaponData => weaponData;
        public int CurrentAmmo => _currentAmmo;
        public int ReserveAmmo => _reserveAmmo;
        public bool IsReloading => _isReloading;

        public event Action<int, int> OnAmmoChanged;
        public event Action<bool> OnReloadStateChanged;
        public event Action<bool> OnHitConfirmed; // bool isHeadshot

        private void Start()
        {
            if (aimCamera == null) aimCamera = Camera.main;
            if (weaponData != null) InitializeWeapon(weaponData, null);
        }

        public void InitializeWeapon(WeaponDataSO data, IReadOnlyList<WeaponAttachmentSO> attachments)
        {
            if (data == null) return;
            StopAllCoroutines();
            _isReloading = false;
            _isBurstFiring = false;
            weaponData = data;
            ClearAttachmentVisuals();

            _effectiveRecoilMult = 1f;
            _effectiveSpreadMult = 1f;
            _effectiveNoiseRadius = data.noiseRadius;
            _effectiveMagCapacity = data.magazineCapacity;
            _isSuppressed = false;
            _activeFireClip = data.fireClip != null
                ? data.fireClip
                : (data.weaponClass == WeaponClass.Melee
                    ? ProceduralCombatAudioSynth.JambiyaSlash
                    : (data.weaponClass == WeaponClass.SniperRifle
                        ? ProceduralCombatAudioSynth.SniperShot
                        : ProceduralCombatAudioSynth.RifleShot));
            float adsFov = data.adsFov;

            if (attachments != null)
            {
                for (int i = 0; i < attachments.Count; i++)
                {
                    var att = attachments[i];
                    if (att == null) continue;

                    _effectiveRecoilMult *= att.recoilMultiplier;
                    _effectiveSpreadMult *= att.spreadMultiplier;
                    _effectiveNoiseRadius *= att.noiseRadiusMultiplier;
                    _effectiveMagCapacity += att.extraMagazineCapacity;
                    if (att.isSuppressed)
                    {
                        _isSuppressed = true;
                        _activeFireClip = att.suppressedFireClip != null ? att.suppressedFireClip : ProceduralCombatAudioSynth.SuppressedShot;
                    }
                    if (att.adsFovOverride > 0f) adsFov = att.adsFovOverride;

                    MountAttachmentVisual(att);
                }
            }

            cameraController?.SetWeaponAdsFov(adsFov);

            _currentAmmo = _effectiveMagCapacity;
            _reserveAmmo = data.maxReserveAmmo;

            if (LightweightObjectPool.Instance != null)
            {
                LightweightObjectPool.Instance.Prewarm(data.muzzleFlashPrefab, 6);
                LightweightObjectPool.Instance.Prewarm(data.impactConcretePrefab, 12);
                LightweightObjectPool.Instance.Prewarm(data.shellCasingPrefab, 12);
            }

            OnAmmoChanged?.Invoke(_currentAmmo, _reserveAmmo);
        }

        public void RefillReserveAmmo(int amount)
        {
            if (weaponData == null) return;
            _reserveAmmo = Mathf.Min(weaponData.maxReserveAmmo, _reserveAmmo + amount);
            OnAmmoChanged?.Invoke(_currentAmmo, _reserveAmmo);
        }

        private void Update()
        {
            if (weaponData == null || inputHub == null || _isReloading || _isBurstFiring) return;

            var input = inputHub.Current;

            if (input.ReloadPressed && weaponData.weaponClass != WeaponClass.Melee
                && _currentAmmo < _effectiveMagCapacity && _reserveAmmo > 0)
            {
                StartCoroutine(ReloadRoutine());
                return;
            }

            bool wantsFire = weaponData.fireMode == FireMode.FullAuto
                ? input.FireHeld
                : input.FirePressedThisFrame;

            if (!wantsFire && inputHub.AutoFireEnabled && weaponData.weaponClass != WeaponClass.Melee && weaponData.weaponClass != WeaponClass.RPG)
                wantsFire = CheckAutoFireTarget();

            if (wantsFire && Time.time >= _nextFireTime)
            {
                if (weaponData.weaponClass == WeaponClass.Melee)
                {
                    ExecuteMeleeStrike();
                }
                else if (_currentAmmo > 0)
                {
                    if (weaponData.fireMode == FireMode.Burst)
                        StartCoroutine(BurstFireRoutine(input.AimHeld));
                    else
                        ExecuteSingleShot(input.AimHeld);
                }
                else
                {
                    if (audioSource != null && weaponData.emptyClip != null)
                        audioSource.PlayOneShot(weaponData.emptyClip);
                    _nextFireTime = Time.time + 0.35f;
                    if (_reserveAmmo > 0) StartCoroutine(ReloadRoutine());
                }
            }
            else if (!input.FireHeld)
            {
                _shotIndex = 0;
            }
        }

        private bool CheckAutoFireTarget()
        {
            if (aimCamera == null) return false;
            Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            return Physics.Raycast(ray, out RaycastHit hit, weaponData.maxRange, hitMask)
                   && hit.collider.CompareTag("Enemy");
        }

        private IEnumerator BurstFireRoutine(bool isAiming)
        {
            _isBurstFiring = true;
            float delay = 60f / Mathf.Max(60f, weaponData.fireRateRpm);
            for (int i = 0; i < weaponData.burstCount && _currentAmmo > 0; i++)
            {
                ExecuteSingleShot(isAiming);
                yield return new WaitForSeconds(delay);
            }
            _nextFireTime = Time.time + delay * 1.4f;
            _isBurstFiring = false;
        }

        private void ExecuteSingleShot(bool isAiming)
        {
            _nextFireTime = Time.time + (60f / Mathf.Max(30f, weaponData.fireRateRpm));
            _currentAmmo--;
            OnAmmoChanged?.Invoke(_currentAmmo, _reserveAmmo);

            if (weaponData.usesPhysicalProjectile && weaponData.projectilePrefab != null)
            {
                FirePhysicalProjectile();
            }
            else
            {
                float spread = weaponData.baseSpreadDegrees * _effectiveSpreadMult * (isAiming ? weaponData.adsSpreadMultiplier : 1f);
                for (int p = 0; p < Mathf.Max(1, weaponData.pelletsPerShot); p++)
                    FireBallisticRay(spread);
            }

            ApplyRecoilPattern();
            SpawnPooledEffects();

            if (audioSource != null && _activeFireClip != null)
                audioSource.PlayOneShot(_activeFireClip);

            NoiseType noiseType = _isSuppressed ? NoiseType.SuppressedGunfire : NoiseType.Gunfire;
            GameObject owner = playerController != null ? playerController.gameObject : gameObject;
            CombatNoiseBus.Emit(transform.position, _effectiveNoiseRadius, noiseType, owner);
        }

        private void FirePhysicalProjectile()
        {
            Transform spawnTf = muzzlePoint != null ? muzzlePoint : aimCamera.transform;
            Vector3 launchDir = aimCamera != null ? aimCamera.transform.forward : spawnTf.forward;

            GameObject projObj = LightweightObjectPool.Instance != null
                ? LightweightObjectPool.Instance.Spawn(weaponData.projectilePrefab, spawnTf.position, Quaternion.LookRotation(launchDir))
                : Instantiate(weaponData.projectilePrefab, spawnTf.position, Quaternion.LookRotation(launchDir));

            var explosive = projObj.GetComponent<ExplosiveProjectile>();
            if (explosive != null)
            {
                GameObject owner = playerController != null ? playerController.gameObject : gameObject;
                explosive.Launch(launchDir * weaponData.projectileSpeed, owner, weaponData.damage);
            }
        }

        private void FireBallisticRay(float spreadDegrees)
        {
            if (aimCamera == null) return;

            Vector3 dir = aimCamera.transform.forward;
            dir = Quaternion.Euler(
                UnityEngine.Random.Range(-spreadDegrees, spreadDegrees),
                UnityEngine.Random.Range(-spreadDegrees, spreadDegrees), 0f) * dir;

            if (Physics.Raycast(aimCamera.transform.position, dir, out RaycastHit hit, weaponData.maxRange, hitMask))
            {
                bool isHeadshot = hit.collider.CompareTag("HeadHitbox");
                float finalDamage = isHeadshot ? weaponData.damage * weaponData.headshotMultiplier : weaponData.damage;

                var damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    GameObject owner = playerController != null ? playerController.gameObject : gameObject;
                    damageable.ApplyDamage(finalDamage, hit.point, hit.normal, owner, isHeadshot, DamageType.Bullet);
                    OnHitConfirmed?.Invoke(isHeadshot);
                    SpawnTimedVfx(weaponData.impactBloodPrefab, hit.point, Quaternion.LookRotation(hit.normal), 0.7f);
                }
                else
                {
                    SpawnTimedVfx(weaponData.impactConcretePrefab, hit.point, Quaternion.LookRotation(hit.normal), 1.4f);
                }
            }
        }

        private void ExecuteMeleeStrike()
        {
            _nextFireTime = Time.time + (60f / Mathf.Max(30f, weaponData.fireRateRpm));
            if (aimCamera != null)
            {
                Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.SphereCast(ray, 0.38f, out RaycastHit hit, 2.3f, hitMask))
                {
                    var damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null)
                    {
                        GameObject owner = playerController != null ? playerController.gameObject : gameObject;
                        damageable.ApplyDamage(weaponData.damage, hit.point, hit.normal, owner, false, DamageType.Melee);
                        OnHitConfirmed?.Invoke(false);
                    }
                }
            }
            if (audioSource != null && _activeFireClip != null)
                audioSource.PlayOneShot(_activeFireClip);
        }

        private void ApplyRecoilPattern()
        {
            if (playerController == null || weaponData.recoilPattern == null || weaponData.recoilPattern.Length == 0) return;

            Vector2 baseKick = weaponData.recoilPattern[_shotIndex % weaponData.recoilPattern.Length];
            Vector2 jitter = new Vector2(
                UnityEngine.Random.Range(-weaponData.recoilRandomJitter, weaponData.recoilRandomJitter),
                UnityEngine.Random.Range(0f, weaponData.recoilRandomJitter));

            playerController.ApplyRecoilKick((baseKick + jitter) * _effectiveRecoilMult);
            _shotIndex++;
        }

        private void SpawnPooledEffects()
        {
            if (muzzlePoint != null)
                SpawnTimedVfx(weaponData.muzzleFlashPrefab, muzzlePoint.position, muzzlePoint.rotation, 0.08f);
            if (shellEjectPoint != null)
                SpawnTimedVfx(weaponData.shellCasingPrefab, shellEjectPoint.position, shellEjectPoint.rotation, 1.1f);
        }

        private void SpawnTimedVfx(GameObject prefab, Vector3 pos, Quaternion rot, float lifetime)
        {
            if (prefab == null || LightweightObjectPool.Instance == null) return;
            GameObject instance = LightweightObjectPool.Instance.Spawn(prefab, pos, rot);
            StartCoroutine(DespawnAfterDelay(instance, lifetime));
        }

        private static IEnumerator DespawnAfterDelay(GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            LightweightObjectPool.Instance?.Despawn(obj);
        }

        private IEnumerator ReloadRoutine()
        {
            _isReloading = true;
            OnReloadStateChanged?.Invoke(true);
            if (audioSource != null)
                audioSource.PlayOneShot(weaponData.reloadClip != null ? weaponData.reloadClip : ProceduralCombatAudioSynth.ReloadClick);

            yield return new WaitForSeconds(weaponData.reloadDuration);

            int needed = _effectiveMagCapacity - _currentAmmo;
            int transfer = Mathf.Min(needed, _reserveAmmo);
            _currentAmmo += transfer;
            _reserveAmmo -= transfer;

            _isReloading = false;
            OnReloadStateChanged?.Invoke(false);
            OnAmmoChanged?.Invoke(_currentAmmo, _reserveAmmo);
        }

        private void MountAttachmentVisual(WeaponAttachmentSO att)
        {
            if (att.slot == AttachmentSlot.Camo && att.camoOverrideMaterial != null && camoTargetRenderers != null)
            {
                for (int i = 0; i < camoTargetRenderers.Length; i++)
                    if (camoTargetRenderers[i] != null) camoTargetRenderers[i].sharedMaterial = att.camoOverrideMaterial;
                return;
            }

            Transform socket = att.slot switch
            {
                AttachmentSlot.Optic => opticSocket,
                AttachmentSlot.Muzzle => muzzleSocket,
                AttachmentSlot.Underbarrel => underbarrelSocket,
                _ => null
            };

            if (socket != null && att.attachmentPrefab != null)
                _spawnedAttachments[att.slot] = Instantiate(att.attachmentPrefab, socket);
        }

        private void ClearAttachmentVisuals()
        {
            foreach (var kv in _spawnedAttachments)
                if (kv.Value != null) Destroy(kv.Value);
            _spawnedAttachments.Clear();
        }
    }
}
