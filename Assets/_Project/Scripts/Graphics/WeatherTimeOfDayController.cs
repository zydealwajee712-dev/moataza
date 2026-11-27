using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Graphics
{
    public enum EnvironmentWeatherPreset { BrightDaylight, Sunset, Sandstorm, NightCombat }

    /// <summary>
    /// Applies mobile-friendly dynamic lighting, URP fog, sandstorm particles, and night combat ambiance
    /// across Yemeni city environments.
    /// </summary>
    public class WeatherTimeOfDayController : MonoBehaviour
    {
        [Header("Scene Lighting & VFX")]
        [SerializeField] private Light sunLight;
        [SerializeField] private ParticleSystem blowingSandParticles;
        [SerializeField] private AudioSource ambientWindSource;
        [SerializeField] private EnvironmentWeatherPreset initialPreset = EnvironmentWeatherPreset.BrightDaylight;
        [SerializeField] private bool useMatchSessionWeather = true;

        public EnvironmentWeatherPreset CurrentPreset { get; private set; }

        private void Start()
        {
            if (sunLight == null) sunLight = FindFirstObjectByType<Light>();
            EnvironmentWeatherPreset chosen = useMatchSessionWeather
                ? (EnvironmentWeatherPreset)MatchSessionConfig.Weather
                : initialPreset;
            ApplyPreset(chosen);
        }

        public void ApplyPreset(EnvironmentWeatherPreset preset)
        {
            CurrentPreset = preset;
            RenderSettings.fog = true;

            switch (preset)
            {
                case EnvironmentWeatherPreset.BrightDaylight:
                    ConfigureLight(new Vector3(48f, -35f, 0f), new Color(1.0f, 0.96f, 0.88f), 1.35f);
                    RenderSettings.ambientLight = new Color(0.62f, 0.58f, 0.52f);
                    RenderSettings.fogColor = new Color(0.84f, 0.78f, 0.68f);
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogStartDistance = 75f;
                    RenderSettings.fogEndDistance = 240f;
                    SetSandstormIntensity(false, 0.15f);
                    AndroidGraphicsManager.Instance?.SetNightVision(false);
                    break;

                case EnvironmentWeatherPreset.Sunset:
                    ConfigureLight(new Vector3(14f, -65f, 0f), new Color(1.0f, 0.58f, 0.30f), 1.15f);
                    RenderSettings.ambientLight = new Color(0.45f, 0.32f, 0.28f);
                    RenderSettings.fogColor = new Color(0.76f, 0.48f, 0.34f);
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogStartDistance = 55f;
                    RenderSettings.fogEndDistance = 190f;
                    SetSandstormIntensity(false, 0.25f);
                    AndroidGraphicsManager.Instance?.SetNightVision(false);
                    break;

                case EnvironmentWeatherPreset.Sandstorm:
                    ConfigureLight(new Vector3(35f, -45f, 0f), new Color(0.92f, 0.76f, 0.50f), 0.75f);
                    RenderSettings.ambientLight = new Color(0.55f, 0.44f, 0.30f);
                    RenderSettings.fogColor = new Color(0.76f, 0.62f, 0.42f);
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogDensity = 0.045f;
                    SetSandstormIntensity(true, 0.95f);
                    AndroidGraphicsManager.Instance?.SetNightVision(false);
                    break;

                case EnvironmentWeatherPreset.NightCombat:
                    ConfigureLight(new Vector3(52f, 140f, 0f), new Color(0.42f, 0.54f, 0.78f), 0.28f);
                    RenderSettings.ambientLight = new Color(0.08f, 0.11f, 0.17f);
                    RenderSettings.fogColor = new Color(0.04f, 0.06f, 0.10f);
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    RenderSettings.fogDensity = 0.025f;
                    SetSandstormIntensity(false, 0.2f);
                    break;
            }
        }

        private void ConfigureLight(Vector3 euler, Color color, float intensity)
        {
            if (sunLight == null) return;
            sunLight.transform.rotation = Quaternion.Euler(euler);
            sunLight.color = color;
            sunLight.intensity = intensity;
        }

        private void SetSandstormIntensity(bool active, float windVolume)
        {
            if (blowingSandParticles != null)
            {
                if (active && !blowingSandParticles.isPlaying) blowingSandParticles.Play();
                else if (!active && blowingSandParticles.isPlaying) blowingSandParticles.Stop();
            }

            if (ambientWindSource != null)
                ambientWindSource.volume = windVolume;
        }
    }
}
