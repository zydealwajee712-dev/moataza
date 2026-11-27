using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.Input;
using YemenTactical.Modes;
using YemenTactical.Player;
using YemenTactical.Weapons;

namespace YemenTactical.UI
{
    /// <summary>
    /// Manages Mobile Combat HUD bindings, Safe Area notch padding, Customizable HUD Edit Mode,
    /// and Arabic RTL / English LTR layout adjustments.
    /// </summary>
    public class HudAndRtlController : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private ModularWeaponController weaponController;
        [SerializeField] private SurvivalWaveManager waveManager;

        [Header("HUD Elements")]
        [SerializeField] private RectTransform safeAreaRoot;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Slider armorSlider;
        [SerializeField] private TMP_Text ammoText;
        [SerializeField] private TMP_Text waveCreditsText;
        [SerializeField] private GameObject hudEditorPanel;
        [SerializeField] private HorizontalLayoutGroup[] rtlFlippableLayouts;

        private CustomizableHudElement[] _customizableElements;
        private CustomizableHudElement _selectedElement;
        private Rect _lastSafeArea;

        private void Awake()
        {
            _customizableElements = GetComponentsInChildren<CustomizableHudElement>(true);
            ApplySafeArea();
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHealth;
                playerHealth.OnArmorChanged += UpdateArmor;
            }
            if (weaponController != null)
                weaponController.OnAmmoChanged += UpdateAmmo;
            if (waveManager != null)
                waveManager.OnCreditsChanged += UpdateCredits;
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged += ApplyRtlLayout;

            CustomizableHudElement.OnSelectedInEditor += HandleElementSelected;
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= UpdateHealth;
                playerHealth.OnArmorChanged -= UpdateArmor;
            }
            if (weaponController != null)
                weaponController.OnAmmoChanged -= UpdateAmmo;
            if (waveManager != null)
                waveManager.OnCreditsChanged -= UpdateCredits;
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged -= ApplyRtlLayout;

            CustomizableHudElement.OnSelectedInEditor -= HandleElementSelected;
        }

        private void Start()
        {
            if (LocalizationManager.Instance != null)
                ApplyRtlLayout(LocalizationManager.Instance.CurrentLanguage);
        }

        private void Update()
        {
            if (Screen.safeArea != _lastSafeArea)
                ApplySafeArea();

            if (inputHub != null && inputHub.Current.NightVisionTogglePressed)
                AndroidGraphicsManager.Instance?.ToggleNightVision();
        }

        private void ApplySafeArea()
        {
            if (safeAreaRoot == null) return;
            Rect safe = Screen.safeArea;
            _lastSafeArea = safe;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
        }

        public void ApplyRtlLayout(GameLanguage lang)
        {
            bool isRtl = lang == GameLanguage.Arabic;
            if (rtlFlippableLayouts == null) return;
            for (int i = 0; i < rtlFlippableLayouts.Length; i++)
            {
                if (rtlFlippableLayouts[i] != null)
                    rtlFlippableLayouts[i].reverseArrangement = isRtl;
            }
        }

        public void SetHudEditMode(bool enabled)
        {
            if (hudEditorPanel != null) hudEditorPanel.SetActive(enabled);
            for (int i = 0; i < _customizableElements.Length; i++)
                _customizableElements[i].EditMode = enabled;
        }

        public void OnScaleSliderChanged(float scale) => _selectedElement?.SetScale(scale);
        public void OnOpacitySliderChanged(float alpha) => _selectedElement?.SetOpacity(alpha);

        public void SaveAllHudLayouts()
        {
            for (int i = 0; i < _customizableElements.Length; i++)
                _customizableElements[i].SaveLayout();
            SetHudEditMode(false);
        }

        public void ResetAllHudLayouts()
        {
            for (int i = 0; i < _customizableElements.Length; i++)
                _customizableElements[i].ResetToDefault();
        }

        public void SetGraphicsPresetFromUi(int presetIndex)
        {
            AndroidGraphicsManager.Instance?.ApplyGraphicsPreset((GraphicsPreset)presetIndex);
        }

        public void SetFpsCapFromUi(bool is60Fps)
        {
            AndroidGraphicsManager.Instance?.ApplyFrameRateCap(is60Fps ? FrameRateCap.Fps60 : FrameRateCap.Fps30);
        }

        public void ReturnToMainMenu()
        {
            AdditiveSceneLoader.Instance?.LoadSceneByName("01_MainMenu");
        }

        private void HandleElementSelected(CustomizableHudElement element) => _selectedElement = element;
        private void UpdateHealth(float cur, float max) { if (healthSlider != null) healthSlider.value = cur / Mathf.Max(1f, max); }
        private void UpdateArmor(float cur, float max) { if (armorSlider != null) armorSlider.value = cur / Mathf.Max(1f, max); }
        private void UpdateAmmo(int cur, int res) { if (ammoText != null) ammoText.text = $"{cur} / {res}"; }
        private void UpdateCredits(int credits)
        {
            if (waveCreditsText != null && waveManager != null)
                waveCreditsText.text = $"W{waveManager.CurrentWave}  |  ${credits}";
        }
    }
}
