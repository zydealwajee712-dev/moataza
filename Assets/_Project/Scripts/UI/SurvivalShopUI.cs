using TMPro;
using UnityEngine;
using YemenTactical.Modes;
using YemenTactical.Player;
using YemenTactical.Weapons;

namespace YemenTactical.UI
{
    /// <summary>
    /// In-match Tactical Supply Shop for Survival Wave Mode: spend salvage credits between rounds
    /// on ammo refills, medkits/armor, Sniper/LMG upgrades, and Gunsmith attachments.
    /// </summary>
    public class SurvivalShopUI : MonoBehaviour
    {
        [SerializeField] private GameObject shopPanelRoot;
        [SerializeField] private TMP_Text shopStatusText;
        [SerializeField] private SurvivalWaveManager waveManager;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private ModularWeaponController weaponController;
        [SerializeField] private WeaponLoadoutManager loadoutManager;
        [SerializeField] private WeaponDataSO desertSniperWeapon;
        [SerializeField] private WeaponDataSO lmgSupportWeapon;
        [SerializeField] private WeaponAttachmentSO suppressorAttachment;
        [SerializeField] private WeaponAttachmentSO acog4xAttachment;

        public void ToggleShop()
        {
            if (shopPanelRoot == null) return;
            bool next = !shopPanelRoot.activeSelf;
            shopPanelRoot.SetActive(next);
            UpdateStatus(next ? "TACTICAL SUPPLY READY" : string.Empty);
        }

        public void BuyAmmoRefill()
        {
            if (waveManager == null || !waveManager.TrySpendCredits(100)) { UpdateStatus("NEED $100"); return; }
            weaponController?.RefillReserveAmmo(120);
            UpdateStatus("AMMO REFILLED (+120)");
        }

        public void BuyMedkitAndArmor()
        {
            if (waveManager == null || !waveManager.TrySpendCredits(150)) { UpdateStatus("NEED $150"); return; }
            playerHealth?.AddMedkit(1);
            playerHealth?.RefillArmor(50f);
            UpdateStatus("MEDKIT + ARMOR EQUIPPED");
        }

        public void BuyDesertSniper()
        {
            if (desertSniperWeapon == null || waveManager == null || !waveManager.TrySpendCredits(350)) { UpdateStatus("NEED $350"); return; }
            loadoutManager?.SetSlotWeapon(0, desertSniperWeapon);
            loadoutManager?.EquipSlot(0);
            UpdateStatus("DESERT SNIPER EQUIPPED");
        }

        public void BuyLmgSupport()
        {
            if (lmgSupportWeapon == null || waveManager == null || !waveManager.TrySpendCredits(450)) { UpdateStatus("NEED $450"); return; }
            loadoutManager?.SetSlotWeapon(0, lmgSupportWeapon);
            loadoutManager?.EquipSlot(0);
            UpdateStatus("LMG SUPPORT EQUIPPED");
        }

        public void BuySuppressorAndScope()
        {
            if (waveManager == null || !waveManager.TrySpendCredits(300)) { UpdateStatus("NEED $300"); return; }
            if (suppressorAttachment != null) loadoutManager?.EquipAttachmentToSlot(0, suppressorAttachment);
            if (acog4xAttachment != null) loadoutManager?.EquipAttachmentToSlot(0, acog4xAttachment);
            UpdateStatus("SUPPRESSOR + 4X SCOPE MOUNTED");
        }

        private void UpdateStatus(string msg)
        {
            if (shopStatusText != null) shopStatusText.text = msg;
        }
    }
}
