using System;
using System.Collections.Generic;
using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Input;

namespace YemenTactical.Weapons
{
    /// <summary>
    /// Manages the warrior's 4 weapon slots (Primary, Secondary, Heavy/RPG, Melee/Yemeni Jambiya),
    /// Gunsmith attachment loadouts, and grenade throws.
    /// </summary>
    public class WeaponLoadoutManager : MonoBehaviour
    {
        [Serializable]
        public class LoadoutSlot
        {
            public WeaponDataSO weapon;
            public List<WeaponAttachmentSO> attachments = new List<WeaponAttachmentSO>();
        }

        [Header("References")]
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private ModularWeaponController weaponController;
        [SerializeField] private Transform throwOrigin;
        [SerializeField] private GameObject fragGrenadePrefab;
        [SerializeField] private int startingGrenades = 3;
        [SerializeField] private float grenadeThrowForce = 18f;

        [Header("4 Tactical Slots: 0=Primary, 1=Secondary, 2=Heavy/RPG, 3=Jambiya/Melee")]
        [SerializeField] private LoadoutSlot[] slots = new LoadoutSlot[4];

        private int _activeSlotIndex;
        private int _grenadesRemaining;

        public int ActiveSlotIndex => _activeSlotIndex;
        public int GrenadesRemaining => _grenadesRemaining;

        public event Action<int, WeaponDataSO> OnWeaponSwitched;
        public event Action<int> OnGrenadesChanged;

        private void Start()
        {
            _grenadesRemaining = startingGrenades;
            EquipSlot(0);
            OnGrenadesChanged?.Invoke(_grenadesRemaining);
        }

        private void Update()
        {
            if (inputHub == null) return;
            var input = inputHub.Current;

            if (input.WeaponSlotRequested >= 0)
                EquipSlot(input.WeaponSlotRequested);

            if (input.ThrowGrenadePressed)
                TryThrowGrenade();
        }

        public void EquipSlot(int index)
        {
            if (slots == null || index < 0 || index >= slots.Length) return;
            if (slots[index] == null || slots[index].weapon == null) return;

            _activeSlotIndex = index;
            weaponController?.InitializeWeapon(slots[index].weapon, slots[index].attachments);
            OnWeaponSwitched?.Invoke(index, slots[index].weapon);
        }

        public void EquipAttachmentToSlot(int slotIndex, WeaponAttachmentSO attachment)
        {
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Length || attachment == null) return;
            var list = slots[slotIndex].attachments;
            list.RemoveAll(a => a != null && a.slot == attachment.slot);
            list.Add(attachment);

            if (slotIndex == _activeSlotIndex)
                EquipSlot(slotIndex);
        }

        public void TryThrowGrenade()
        {
            if (_grenadesRemaining <= 0 || fragGrenadePrefab == null || throwOrigin == null) return;
            _grenadesRemaining--;
            OnGrenadesChanged?.Invoke(_grenadesRemaining);

            GameObject obj = LightweightObjectPool.Instance != null
                ? LightweightObjectPool.Instance.Spawn(fragGrenadePrefab, throwOrigin.position, throwOrigin.rotation)
                : Instantiate(fragGrenadePrefab, throwOrigin.position, throwOrigin.rotation);

            var proj = obj.GetComponent<ExplosiveProjectile>();
            if (proj != null)
            {
                Vector3 velocity = (throwOrigin.forward + Vector3.up * 0.25f).normalized * grenadeThrowForce;
                proj.Launch(velocity, gameObject);
            }
        }

        public void SetSlotWeapon(int slotIndex, WeaponDataSO weapon)
        {
            if (slots == null || slotIndex < 0 || slotIndex >= slots.Length) return;
            if (slots[slotIndex] == null) slots[slotIndex] = new LoadoutSlot();
            slots[slotIndex].weapon = weapon;
        }
    }
}
