using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YemenTactical.Core;
using YemenTactical.Graphics;

namespace YemenTactical.UI
{
    /// <summary>
    /// Controls the Main Menu flow: selecting Mode (Campaign, Survival, TDM, Training),
    /// Yemeni City Map (Old Sana'a, Shibam, Aden, Taiz), Weather/Time-of-Day,
    /// Arabic/English localization, Graphics/FPS presets, and launching into combat.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Navigation Panels")]
        [SerializeField] private GameObject playPanel;
        [SerializeField] private GameObject gunsmithPanel;
        [SerializeField] private GameObject missionsPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject loadingOverlay;
        [SerializeField] private Slider loadingBar;

        [Header("Profile Header")]
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text currencyText;
        [SerializeField] private TMP_Text selectedSummaryText;

        private void OnEnable()
        {
            if (AdditiveSceneLoader.Instance != null)
                AdditiveSceneLoader.Instance.OnLoadProgress += UpdateLoadingBar;
            if (SaveSystem.Instance != null)
                SaveSystem.Instance.OnProfileUpdated += RefreshProfileHeader;
        }

        private void OnDisable()
        {
            if (AdditiveSceneLoader.Instance != null)
                AdditiveSceneLoader.Instance.OnLoadProgress -= UpdateLoadingBar;
            if (SaveSystem.Instance != null)
                SaveSystem.Instance.OnProfileUpdated -= RefreshProfileHeader;
        }

        private void Start()
        {
            ShowPlayPanel();
            if (SaveSystem.Instance != null) RefreshProfileHeader(SaveSystem.Instance.Profile);
            RefreshSelectionSummary();
        }

        public void ShowPlayPanel() => SetActivePanel(playPanel);
        public void ShowGunsmithPanel() => SetActivePanel(gunsmithPanel);
        public void ShowMissionsPanel() => SetActivePanel(missionsPanel);
        public void ShowSettingsPanel() => SetActivePanel(settingsPanel);

        public void SelectMode(int modeIndex)
        {
            MatchSessionConfig.Mode = (SelectedGameMode)modeIndex;
            if (MatchSessionConfig.Mode == SelectedGameMode.TrainingGround)
                MatchSessionConfig.City = SelectedCityScene.TrainingGround;
            RefreshSelectionSummary();
        }

        public void SelectCity(int cityIndex)
        {
            MatchSessionConfig.City = (SelectedCityScene)cityIndex;
            RefreshSelectionSummary();
        }

        public void SelectWeather(int weatherIndex)
        {
            MatchSessionConfig.Weather = (SelectedWeather)weatherIndex;
            RefreshSelectionSummary();
        }

        public void SetOnlineMode(bool online)
        {
            MatchSessionConfig.OnlineMultiplayer = online;
            RefreshSelectionSummary();
        }

        public void SetLanguageArabic(bool isArabic)
        {
            LocalizationManager.Instance?.SetLanguage(isArabic ? GameLanguage.Arabic : GameLanguage.English);
            RefreshSelectionSummary();
        }

        public void SetGraphicsQuality(int presetIndex)
        {
            AndroidGraphicsManager.Instance?.ApplyGraphicsPreset((GraphicsPreset)presetIndex);
        }

        public void SetFrameRate60(bool enable60)
        {
            AndroidGraphicsManager.Instance?.ApplyFrameRateCap(enable60 ? FrameRateCap.Fps60 : FrameRateCap.Fps30);
        }

        public void DeployToMatch()
        {
            if (loadingOverlay != null) loadingOverlay.SetActive(true);
            AdditiveSceneLoader.Instance?.LoadConfiguredMatch();
        }

        private void SetActivePanel(GameObject target)
        {
            if (playPanel != null) playPanel.SetActive(target == playPanel);
            if (gunsmithPanel != null) gunsmithPanel.SetActive(target == gunsmithPanel);
            if (missionsPanel != null) missionsPanel.SetActive(target == missionsPanel);
            if (settingsPanel != null) settingsPanel.SetActive(target == settingsPanel);
        }

        private void RefreshProfileHeader(PlayerProfileData profile)
        {
            if (profile == null) return;
            if (rankText != null) rankText.text = $"RANK {profile.militaryRank}";
            if (currencyText != null) currencyText.text = $"{profile.tacticalCurrency:N0}";
        }

        private void RefreshSelectionSummary()
        {
            if (selectedSummaryText == null) return;
            var loc = LocalizationManager.Instance;
            string cityKey = MatchSessionConfig.City switch
            {
                SelectedCityScene.OldSanaa => "map_sanaa",
                SelectedCityScene.ShibamHadhramaut => "map_shibam",
                SelectedCityScene.AdenCraterPort => "map_aden",
                SelectedCityScene.TaizAlQahirah => "map_taiz",
                _ => "mode_training"
            };
            string weatherKey = MatchSessionConfig.Weather switch
            {
                SelectedWeather.Sunset => "weather_sunset",
                SelectedWeather.Sandstorm => "weather_sandstorm",
                SelectedWeather.NightCombat => "weather_night",
                _ => "weather_day"
            };

            string cityName = loc != null ? loc.Get(cityKey) : cityKey;
            string weatherName = loc != null ? loc.Get(weatherKey) : weatherKey;
            selectedSummaryText.text = $"{cityName}  •  {weatherName}";
        }

        private void UpdateLoadingBar(float progress)
        {
            if (loadingBar != null) loadingBar.value = progress;
        }
    }
}
