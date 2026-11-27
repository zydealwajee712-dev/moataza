using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YemenTactical.Core;
using YemenTactical.Weapons;

namespace YemenTactical.UI
{
    /// <summary>
    /// Interactive 3D Gunsmith & Tactical Loadout Store:
    /// supports touch-drag 3D weapon turntable inspection, live attachment stat comparison,
    /// unlocking weapons with tactical currency, and terrain-matched Yemeni warrior camo selection.
    /// </summary>
    public class GunsmithAndStoreUI : MonoBehaviour, IDragHandler
    {
        [Header("3D Turntable Preview")]
        [SerializeField] private Transform weaponTurntableRoot;
        [SerializeField] private float rotationSpeed = 0.35f;

        [Header("Catalog")]
        [SerializeField] private List<WeaponDataSO> weaponCatalog = new List<WeaponDataSO>();
        [SerializeField] private List<WeaponAttachmentSO> attachmentCatalog = new List<WeaponAttachmentSO>();

        [Header("Stat Bars (0..1)")]
        [SerializeField] private TMP_Text weaponTitleText;
        [SerializeField] private TMP_Text unlockButtonLabel;
        [SerializeField] private Slider damageBar;
        [SerializeField] private Slider fireRateBar;
        [SerializeField] private Slider accuracyBar;
        [SerializeField] private Slider magazineBar;
        [SerializeField] private Slider stealthBar;

        private int _selectedWeaponIndex;
        private GameObject _previewModelInstance;
        private readonly Dictionary<AttachmentSlot, WeaponAttachmentSO> _previewAttachments = new Dictionary<AttachmentSlot, WeaponAttachmentSO>();

        private void Start()
        {
            if (weaponCatalog.Count > 0)
                SelectWeaponByIndex(0);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (weaponTurntableRoot == null) return;
            weaponTurntableRoot.Rotate(Vector3.up, -eventData.delta.x * rotationSpeed, Space.World);
        }

        public void SelectNextWeapon()
        {
            if (weaponCatalog.Count == 0) return;
            SelectWeaponByIndex((_selectedWeaponIndex + 1) % weaponCatalog.Count);
        }

        public void SelectPreviousWeapon()
        {
            if (weaponCatalog.Count == 0) return;
            SelectWeaponByIndex((_selectedWeaponIndex - 1 + weaponCatalog.Count) % weaponCatalog.Count);
        }

        public void SelectWeaponByIndex(int index)
        {
            if (index < 0 || index >= weaponCatalog.Count) return;
            _selectedWeaponIndex = index;
            _previewAttachments.Clear();

            var weapon = weaponCatalog[index];
            SpawnPreviewModel(weapon);
            RefreshWeaponStatsUI(weapon);
        }

        public void TogglePreviewAttachment(int attachmentIndex)
        {
            if (attachmentIndex < 0 || attachmentIndex >= attachmentCatalog.Count || weaponCatalog.Count == 0) return;
            var att = attachmentCatalog[attachmentIndex];

            if (_previewAttachments.TryGetValue(att.slot, out var existing) && existing == att)
                _previewAttachments.Remove(att.slot);
            else
                _previewAttachments[att.slot] = att;

            RefreshWeaponStatsUI(weaponCatalog[_selectedWeaponIndex]);
        }

        public void PurchaseOrEquipSelectedWeapon()
        {
            if (weaponCatalog.Count == 0 || SaveSystem.Instance == null) return;
            var weapon = weaponCatalog[_selectedWeaponIndex];
            var profile = SaveSystem.Instance.Profile;

            if (!profile.unlockedWeaponIds.Contains(weapon.weaponId))
            {
                if (!SaveSystem.Instance.TryUnlockWeapon(weapon.weaponId, weapon.unlockCost))
                    return;
            }

            if (weapon.weaponClass == WeaponClass.Pistol)
            {
                profile.equippedSecondaryId = weapon.weaponId;
                MatchSessionConfig.SelectedSecondaryWeaponId = weapon.weaponId;
            }
            else if (weapon.weaponClass == WeaponClass.Melee)
            {
                profile.equippedMeleeId = weapon.weaponId;
                MatchSessionConfig.SelectedMeleeWeaponId = weapon.weaponId;
            }
            else
            {
                profile.equippedPrimaryId = weapon.weaponId;
                MatchSessionConfig.SelectedPrimaryWeaponId = weapon.weaponId;
            }

            SaveSystem.Instance.SaveLocal();
            RefreshWeaponStatsUI(weapon);
        }

        public void SelectWarriorTerrainCamo(string camoId)
        {
            MatchSessionConfig.SelectedWarriorCamoId = camoId;
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Profile.selectedCamoId = camoId;
                SaveSystem.Instance.SaveLocal();
            }
        }

        private void SpawnPreviewModel(WeaponDataSO weapon)
        {
            if (_previewModelInstance != null) Destroy(_previewModelInstance);
            if (weaponTurntableRoot != null && weapon.weaponModelPrefab != null)
            {
                _previewModelInstance = Instantiate(weapon.weaponModelPrefab, weaponTurntableRoot);
                _previewModelInstance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
        }

        private void RefreshWeaponStatsUI(WeaponDataSO weapon)
        {
            if (weapon == null) return;

            float spreadMult = 1f;
            float noiseMult = 1f;
            int extraMag = 0;

            foreach (var kv in _previewAttachments)
            {
                spreadMult *= kv.Value.spreadMultiplier;
                noiseMult *= kv.Value.noiseRadiusMultiplier;
                extraMag += kv.Value.extraMagazineCapacity;
            }

            if (weaponTitleText != null)
                weaponTitleText.text = LocalizationManager.Instance != null
                    ? LocalizationManager.Instance.Get(weapon.localizationKey)
                    : weapon.weaponId;

            if (damageBar != null) damageBar.value = Mathf.Clamp01(weapon.damage / 120f);
            if (fireRateBar != null) fireRateBar.value = Mathf.Clamp01(weapon.fireRateRpm / 950f);
            if (accuracyBar != null) accuracyBar.value = Mathf.Clamp01(1f - (weapon.baseSpreadDegrees * spreadMult) / 6f);
            if (magazineBar != null) magazineBar.value = Mathf.Clamp01((weapon.magazineCapacity + extraMag) / 100f);
            if (stealthBar != null) stealthBar.value = Mathf.Clamp01(1f - (weapon.noiseRadius * noiseMult) / 70f);

            if (unlockButtonLabel != null && SaveSystem.Instance != null)
            {
                bool unlocked = SaveSystem.Instance.Profile.unlockedWeaponIds.Contains(weapon.weaponId);
                unlockButtonLabel.text = unlocked ? "EQUIP" : $"UNLOCK ({weapon.unlockCost})";
            }
        }
    }
}
