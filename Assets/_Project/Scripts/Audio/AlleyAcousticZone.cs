using UnityEngine;

namespace YemenTactical.Audio
{
    public enum AcousticEnvironmentKind { NarrowSanaaAlley, CourtyardPlaza, OpenDesertWadi, MountainRidge, InteriorStoneRoom }

    /// <summary>
    /// Configures realistic 3D spatial acoustics and gunshot echo tails when the player
    /// transitions between narrow Old Sana'a alleys, stone interiors, and open Hadhramaut desert.
    /// </summary>
    [RequireComponent(typeof(AudioReverbZone))]
    public class AlleyAcousticZone : MonoBehaviour
    {
        [SerializeField] private AcousticEnvironmentKind acousticKind = AcousticEnvironmentKind.NarrowSanaaAlley;
        [SerializeField] private float minDistance = 8f;
        [SerializeField] private float maxDistance = 24f;

        private AudioReverbZone _reverbZone;

        private void Awake()
        {
            _reverbZone = GetComponent<AudioReverbZone>();
            ApplyAcousticPreset();
        }

        private void OnValidate()
        {
            _reverbZone = GetComponent<AudioReverbZone>();
            if (_reverbZone != null) ApplyAcousticPreset();
        }

        public void ApplyAcousticPreset()
        {
            _reverbZone.minDistance = minDistance;
            _reverbZone.maxDistance = maxDistance;
            _reverbZone.reverbPreset = acousticKind switch
            {
                AcousticEnvironmentKind.NarrowSanaaAlley => AudioReverbPreset.Alley,
                AcousticEnvironmentKind.CourtyardPlaza => AudioReverbPreset.City,
                AcousticEnvironmentKind.OpenDesertWadi => AudioReverbPreset.Plain,
                AcousticEnvironmentKind.MountainRidge => AudioReverbPreset.Mountains,
                AcousticEnvironmentKind.InteriorStoneRoom => AudioReverbPreset.StoneRoom,
                _ => AudioReverbPreset.Alley
            };
        }
    }
}
