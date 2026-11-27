using System;
using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Audio
{
    /// <summary>
    /// 3D Spatial Audio Manager for surface-based footsteps (Stone, Sand, Gravel, Wood, Metal)
    /// and adaptive Yemeni Oud/Percussion + Orchestral combat soundtrack crossfading.
    /// </summary>
    public class SpatialCombatAudioManager : MonoBehaviour
    {
        [Serializable]
        public struct SurfaceFootstepSet
        {
            public string surfaceTag;
            public AudioClip[] clips;
        }

        [Header("Footsteps by Surface Tag")]
        [SerializeField] private SurfaceFootstepSet[] surfaceFootsteps;
        [SerializeField] private AudioClip fallbackFootstepClip;

        [Header("Adaptive Soundtrack (Yemeni Oud & Percussion + Orchestral)")]
        [SerializeField] private AudioSource calmOudLayer;
        [SerializeField] private AudioSource intenseCombatLayer;
        [SerializeField] private float musicBlendSpeed = 1.5f;

        private float _targetCombatIntensity;

        private void OnEnable()
        {
            CombatNoiseBus.OnNoiseEmitted += HandleCombatNoise;
        }

        private void OnDisable()
        {
            CombatNoiseBus.OnNoiseEmitted -= HandleCombatNoise;
        }

        private void HandleCombatNoise(Vector3 pos, float radius, NoiseType noiseType, GameObject instigator)
        {
            if (noiseType == NoiseType.Footstep)
                PlayFootstep("Stone", pos, radius);
            else if (noiseType == NoiseType.Gunfire || noiseType == NoiseType.Explosion)
                SetCombatIntensity(1f);
        }

        private void Start()
        {
            if (fallbackFootstepClip == null)
                fallbackFootstepClip = ProceduralCombatAudioSynth.FootstepStone;

            if (calmOudLayer != null && calmOudLayer.clip == null)
            {
                calmOudLayer.clip = ProceduralCombatAudioSynth.OudAmbientLoop;
                calmOudLayer.loop = true;
                calmOudLayer.volume = 0.35f;
                calmOudLayer.Play();
            }
        }

        public void SetCombatIntensity(float normalizedIntensity)
        {
            _targetCombatIntensity = Mathf.Clamp01(normalizedIntensity);
        }

        private void Update()
        {
            if (calmOudLayer != null)
                calmOudLayer.volume = Mathf.MoveTowards(calmOudLayer.volume, 1f - _targetCombatIntensity * 0.65f, Time.deltaTime * musicBlendSpeed);

            if (intenseCombatLayer != null)
                intenseCombatLayer.volume = Mathf.MoveTowards(intenseCombatLayer.volume, _targetCombatIntensity, Time.deltaTime * musicBlendSpeed);
        }

        public void PlayFootstep(string surfaceTag, Vector3 worldPosition, float loudness)
        {
            AudioClip clip = PickClipForSurface(surfaceTag);
            if (clip == null) return;

            float volume = Mathf.Clamp(loudness / 14f, 0.25f, 1f);
            AudioSource.PlayClipAtPoint(clip, worldPosition, volume);
        }

        private AudioClip PickClipForSurface(string surfaceTag)
        {
            if (surfaceFootsteps != null)
            {
                for (int i = 0; i < surfaceFootsteps.Length; i++)
                {
                    if (string.Equals(surfaceFootsteps[i].surfaceTag, surfaceTag, StringComparison.OrdinalIgnoreCase) &&
                        surfaceFootsteps[i].clips != null && surfaceFootsteps[i].clips.Length > 0)
                    {
                        var clips = surfaceFootsteps[i].clips;
                        return clips[UnityEngine.Random.Range(0, clips.Length)];
                    }
                }
            }
            return fallbackFootstepClip;
        }
    }
}
