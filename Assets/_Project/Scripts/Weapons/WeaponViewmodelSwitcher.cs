using UnityEngine;

namespace YemenTactical.Weapons
{
    /// <summary>
    /// Swaps distinct 3D viewmodels (Assault Rifle, Pistol, RPG-7, Traditional Yemeni Jambiya)
    /// when switching slots and plays procedural recoil kickback & Jambiya slash animation.
    /// </summary>
    public class WeaponViewmodelSwitcher : MonoBehaviour
    {
        [SerializeField] private WeaponLoadoutManager loadoutManager;
        [SerializeField] private ModularWeaponController weaponController;
        [SerializeField] private GameObject rifleModel;
        [SerializeField] private GameObject pistolModel;
        [SerializeField] private GameObject rpgModel;
        [SerializeField] private GameObject jambiyaModel;

        [Header("Procedural Viewmodel Motion")]
        [SerializeField] private float kickbackDistance = 0.08f;
        [SerializeField] private float kickbackReturnSpeed = 12f;
        [SerializeField] private float slashSwingAngle = 65f;

        private Vector3 _restLocalPos;
        private Quaternion _restLocalRot;
        private Vector3 _currentOffset;
        private float _slashTimer;
        private WeaponClass _activeClass = WeaponClass.AssaultRifle;

        private void Awake()
        {
            _restLocalPos = transform.localPosition;
            _restLocalRot = transform.localRotation;
        }

        private void OnEnable()
        {
            if (loadoutManager != null) loadoutManager.OnWeaponSwitched += HandleWeaponSwitched;
            if (weaponController != null) weaponController.OnAmmoChanged += HandleShotFired;
            if (weaponController != null) weaponController.OnHitConfirmed += HandleMeleeOrHit;
        }

        private void OnDisable()
        {
            if (loadoutManager != null) loadoutManager.OnWeaponSwitched -= HandleWeaponSwitched;
            if (weaponController != null) weaponController.OnAmmoChanged -= HandleShotFired;
            if (weaponController != null) weaponController.OnHitConfirmed -= HandleMeleeOrHit;
        }

        private void HandleWeaponSwitched(int slotIndex, WeaponDataSO data)
        {
            if (data == null) return;
            _activeClass = data.weaponClass;

            bool isPistol = data.weaponClass == WeaponClass.Pistol;
            bool isRpg = data.weaponClass == WeaponClass.RPG;
            bool isMelee = data.weaponClass == WeaponClass.Melee;
            bool isRifle = !isPistol && !isRpg && !isMelee;

            if (rifleModel != null) rifleModel.SetActive(isRifle);
            if (pistolModel != null) pistolModel.SetActive(isPistol);
            if (rpgModel != null) rpgModel.SetActive(isRpg);
            if (jambiyaModel != null) jambiyaModel.SetActive(isMelee);
        }

        private void HandleShotFired(int curAmmo, int reserveAmmo)
        {
            if (_activeClass == WeaponClass.Melee) return;
            _currentOffset += new Vector3(0f, 0.015f, -kickbackDistance);
        }

        private void HandleMeleeOrHit(bool isHeadshot)
        {
            if (_activeClass == WeaponClass.Melee)
                _slashTimer = 0.22f;
        }

        private void Update()
        {
            _currentOffset = Vector3.Lerp(_currentOffset, Vector3.zero, Time.deltaTime * kickbackReturnSpeed);
            transform.localPosition = _restLocalPos + _currentOffset;

            if (_slashTimer > 0f)
            {
                _slashTimer -= Time.deltaTime;
                float swing = Mathf.Sin((_slashTimer / 0.22f) * Mathf.PI) * slashSwingAngle;
                transform.localRotation = _restLocalRot * Quaternion.Euler(swing * 0.5f, -swing, swing * 0.35f);
            }
            else
            {
                transform.localRotation = Quaternion.Slerp(transform.localRotation, _restLocalRot, Time.deltaTime * 14f);
            }
        }
    }
}
