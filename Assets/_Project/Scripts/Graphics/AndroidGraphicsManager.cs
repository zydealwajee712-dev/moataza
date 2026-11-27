using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace YemenTactical.Graphics
{
    public enum GraphicsPreset { Low = 0, Medium = 1, High = 2, Ultra = 3 }
    public enum FrameRateCap { Fps30 = 30, Fps60 = 60 }

    /// <summary>
    /// Controls URP graphics presets (Low/Med/High/Ultra), 30/60 FPS target frame rate,
    /// device-tier auto-detection for Android 8.0+ (ARM64), and Night Vision URP feature.
    /// </summary>
    public class AndroidGraphicsManager : MonoBehaviour
    {
        public static AndroidGraphicsManager Instance { get; private set; }

        [Header("URP Pipeline Assets (Index 0=Low, 1=Medium, 2=High, 3=Ultra)")]
        [SerializeField] private UniversalRenderPipelineAsset[] presetAssets = new UniversalRenderPipelineAsset[4];

        [Header("Night Vision URP Renderer Feature")]
        [SerializeField] private ScriptableRendererFeature nightVisionFeature;

        private const string PrefPresetKey = "GFX_PRESET";
        private const string PrefFpsKey = "GFX_FPS";

        public GraphicsPreset CurrentPreset { get; private set; }
        public FrameRateCap CurrentFpsCap { get; private set; }
        public bool IsNightVisionActive { get; private set; }

        public event Action<GraphicsPreset> OnPresetChanged;
        public event Action<FrameRateCap> OnFrameRateChanged;
        public event Action<bool> OnNightVisionToggled;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            GraphicsPreset preset = PlayerPrefs.HasKey(PrefPresetKey)
                ? (GraphicsPreset)PlayerPrefs.GetInt(PrefPresetKey)
                : DetectRecommendedPreset();

            FrameRateCap fps = PlayerPrefs.HasKey(PrefFpsKey)
                ? (FrameRateCap)PlayerPrefs.GetInt(PrefFpsKey)
                : (preset >= GraphicsPreset.Medium ? FrameRateCap.Fps60 : FrameRateCap.Fps30);

            ApplyGraphicsPreset(preset);
            ApplyFrameRateCap(fps);
            SetNightVision(false);
        }

        public GraphicsPreset DetectRecommendedPreset()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;

            if (ramMb < 3500 || cores <= 4) return GraphicsPreset.Low;
            if (ramMb < 5500) return GraphicsPreset.Medium;
            if (ramMb < 7500) return GraphicsPreset.High;
            return GraphicsPreset.Ultra;
        }

        public void ApplyGraphicsPreset(GraphicsPreset preset)
        {
            CurrentPreset = preset;
            int index = (int)preset;

            if (presetAssets != null && index < presetAssets.Length && presetAssets[index] != null)
            {
                QualitySettings.SetQualityLevel(index, applyExpensiveChanges: true);
                GraphicsSettings.defaultRenderPipeline = presetAssets[index];
                QualitySettings.renderPipeline = presetAssets[index];
            }

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            switch (preset)
            {
                case GraphicsPreset.Low:
                    if (urp != null) { urp.renderScale = 0.72f; urp.shadowDistance = 28f; urp.msaaSampleCount = 1; }
                    QualitySettings.lodBias = 0.65f;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    break;

                case GraphicsPreset.Medium:
                    if (urp != null) { urp.renderScale = 0.85f; urp.shadowDistance = 45f; urp.msaaSampleCount = 2; }
                    QualitySettings.lodBias = 0.95f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;

                case GraphicsPreset.High:
                    if (urp != null) { urp.renderScale = 0.95f; urp.shadowDistance = 70f; urp.msaaSampleCount = 2; }
                    QualitySettings.lodBias = 1.25f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    break;

                case GraphicsPreset.Ultra:
                    if (urp != null) { urp.renderScale = 1.0f; urp.shadowDistance = 100f; urp.msaaSampleCount = 4; }
                    QualitySettings.lodBias = 1.6f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    break;
            }

            PlayerPrefs.SetInt(PrefPresetKey, index);
            PlayerPrefs.Save();
            OnPresetChanged?.Invoke(preset);
        }

        public void ApplyFrameRateCap(FrameRateCap cap)
        {
            CurrentFpsCap = cap;
            QualitySettings.vSyncCount = 0; // Required on Android so Application.targetFrameRate is respected
            Application.targetFrameRate = (int)cap;
            PlayerPrefs.SetInt(PrefFpsKey, (int)cap);
            PlayerPrefs.Save();
            OnFrameRateChanged?.Invoke(cap);
        }

        public void SetNightVision(bool active)
        {
            IsNightVisionActive = active;
            NightVisionRenderFeature.GlobalNightVisionEnabled = active;
            if (nightVisionFeature != null)
                nightVisionFeature.SetActive(active);
            OnNightVisionToggled?.Invoke(active);
        }

        public void ToggleNightVision() => SetNightVision(!IsNightVisionActive);
    }
}
