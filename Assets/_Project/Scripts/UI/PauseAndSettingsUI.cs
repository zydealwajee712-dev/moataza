using UnityEngine;
using YemenTactical.Core;
using YemenTactical.Graphics;
using YemenTactical.Input;

namespace YemenTactical.UI
{
    /// <summary>
    /// In-match Pause & Live Android Settings Panel: graphics quality (Low/Med/High/Ultra),
    /// 30/60 FPS toggle, Auto-Fire, Gyroscope toggle, HUD layout editor, Weather test, and Language switch.
    /// </summary>
    public class PauseAndSettingsUI : MonoBehaviour
    {
        [SerializeField] private GameObject pausePanelRoot;
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private HudAndRtlController hudController;
        [SerializeField] private WeatherTimeOfDayController weatherController;

        public void TogglePauseMenu()
        {
            if (pausePanelRoot == null) return;
            bool opening = !pausePanelRoot.activeSelf;
            pausePanelRoot.SetActive(opening);
            Time.timeScale = opening ? 0f : 1f;
        }

        public void ResumeGame()
        {
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            Time.timeScale = 1f;
        }

        public void SetGraphicsPreset(int index) => AndroidGraphicsManager.Instance?.ApplyGraphicsPreset((GraphicsPreset)index);
        public void SetFps60(bool enabled) => AndroidGraphicsManager.Instance?.ApplyFrameRateCap(enabled ? FrameRateCap.Fps60 : FrameRateCap.Fps30);
        public void ToggleAutoFire() { if (inputHub != null) inputHub.AutoFireEnabled = !inputHub.AutoFireEnabled; }
        public void ToggleGyro() { if (inputHub != null) inputHub.EnableGyro = !inputHub.EnableGyro; }
        public void ToggleArabicLanguage()
        {
            if (LocalizationManager.Instance == null) return;
            var next = LocalizationManager.Instance.IsRightToLeft ? GameLanguage.English : GameLanguage.Arabic;
            LocalizationManager.Instance.SetLanguage(next);
        }

        public void OpenHudLayoutEditor()
        {
            ResumeGame();
            hudController?.SetHudEditMode(true);
        }

        public void CycleWeatherPreset()
        {
            if (weatherController == null) return;
            int next = ((int)weatherController.CurrentPreset + 1) % 4;
            weatherController.ApplyPreset((EnvironmentWeatherPreset)next);
        }

        public void ExitToMainMenu()
        {
            Time.timeScale = 1f;
            AdditiveSceneLoader.Instance?.LoadSceneByName("01_MainMenu");
        }
    }
}
