using UnityEngine;

namespace YemenTactical.Player
{
    public enum HapticPulseType { LightShot, HeavyShot, HeadshotConfirm, JambiyaSlash, ExplosionRumble }

    /// <summary>
    /// Uses native Android 8.0+ (API 26+) VibrationEffect.createOneShot via JNI for crisp,
    /// low-latency combat haptics without third-party plugins.
    /// </summary>
    public class MobileHapticsAndCombatFeedback : MonoBehaviour
    {
        public static MobileHapticsAndCombatFeedback Instance { get; private set; }
        public bool HapticsEnabled { get; set; } = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _vibrationEffectClass;
#endif

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[Haptics] Android vibrator init skipped: {ex.Message}");
            }
#endif
        }

        public void Trigger(HapticPulseType pulseType)
        {
            if (!HapticsEnabled) return;

            (long durationMs, int amplitude) = pulseType switch
            {
                HapticPulseType.LightShot => (18L, 85),
                HapticPulseType.HeavyShot => (38L, 175),
                HapticPulseType.HeadshotConfirm => (26L, 220),
                HapticPulseType.JambiyaSlash => (32L, 190),
                HapticPulseType.ExplosionRumble => (110L, 255),
                _ => (20L, 100)
            };

#if UNITY_ANDROID && !UNITY_EDITOR
            if (_vibrator != null && _vibrationEffectClass != null)
            {
                using var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, amplitude);
                _vibrator.Call("vibrate", effect);
            }
#endif
        }
    }
}
