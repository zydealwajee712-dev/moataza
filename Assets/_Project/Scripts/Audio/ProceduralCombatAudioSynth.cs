using UnityEngine;

namespace YemenTactical.Audio
{
    /// <summary>
    /// Synthesizes crisp, lightweight combat & ambient AudioClips at runtime so the game
    /// has immediate gunshots, suppressed shots, sniper cracks, RPG explosions, reloads,
    /// stone/sand footsteps, and a subtle Yemeni Oud-inspired modal drone even before
    /// external studio WAV stems are imported.
    /// </summary>
    public static class ProceduralCombatAudioSynth
    {
        private const int SampleRate = 22050;

        private static AudioClip _rifleShot;
        private static AudioClip _suppressedShot;
        private static AudioClip _sniperShot;
        private static AudioClip _explosion;
        private static AudioClip _reloadClick;
        private static AudioClip _jambiyaSlash;
        private static AudioClip _footstepStone;
        private static AudioClip _oudAmbientLoop;

        public static AudioClip RifleShot => _rifleShot ??= CreateGunshotClip("SFX_RifleShot", 0.22f, 160f, 0.85f);
        public static AudioClip SuppressedShot => _suppressedShot ??= CreateGunshotClip("SFX_Suppressed", 0.11f, 340f, 0.35f);
        public static AudioClip SniperShot => _sniperShot ??= CreateGunshotClip("SFX_Sniper", 0.38f, 95f, 1.0f);
        public static AudioClip Explosion => _explosion ??= CreateExplosionClip("SFX_Explosion", 1.15f);
        public static AudioClip ReloadClick => _reloadClick ??= CreateClickClip("SFX_Reload", 0.14f, 920f);
        public static AudioClip JambiyaSlash => _jambiyaSlash ??= CreateSlashClip("SFX_JambiyaSlash", 0.18f);
        public static AudioClip FootstepStone => _footstepStone ??= CreateClickClip("SFX_StepStone", 0.08f, 240f);
        public static AudioClip OudAmbientLoop => _oudAmbientLoop ??= CreateYemeniModalOudLoop("BGM_YemeniOudLoop", 8.0f);

        private static AudioClip CreateGunshotClip(string name, float duration, float bodyFreq, float gain)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * (14f / Mathf.Max(0.1f, duration)));
                float crack = ((float)rng.NextDouble() * 2f - 1f) * env;
                float punch = Mathf.Sin(2f * Mathf.PI * bodyFreq * t * Mathf.Exp(-t * 8f)) * env * 0.7f;
                data[i] = Mathf.Clamp((crack * 0.75f + punch) * gain, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateExplosionClip(string name, float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(712);
            float lp = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 3.1f);
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, white, 0.08f); // Low-pass rumble
                float sub = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 4.5f) * 0.65f;
                data[i] = Mathf.Clamp((lp * 1.4f + sub) * env, -1f, 1f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip CreateClickClip(string name, float duration, float freq)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 36f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.6f;
            }
            return BuildClip(name, data);
        }

        private static AudioClip CreateSlashClip(string name, float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            System.Random rng = new System.Random(909);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Sin((t / duration) * Mathf.PI);
                float metallic = Mathf.Sin(2f * Mathf.PI * (1400f + t * 2200f) * t) * 0.35f;
                float whoosh = ((float)rng.NextDouble() * 2f - 1f) * 0.4f;
                data[i] = (metallic + whoosh) * env * 0.7f;
            }
            return BuildClip(name, data);
        }

        /// <summary>
        /// Synthesizes a subtle Hijaz-scale plucked ambient loop inspired by Yemeni Oud & frame percussion.
        /// </summary>
        private static AudioClip CreateYemeniModalOudLoop(string name, float duration)
        {
            int samples = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[samples];
            // D Hijaz scale frequencies (D3, Eb3, F#3, G3, A3, Bb3, C4, D4)
            float[] notes = { 146.83f, 155.56f, 185.00f, 196.00f, 220.00f, 185.00f, 155.56f, 146.83f };
            float beatDur = duration / notes.Length;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIdx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / beatDur));
                float localT = t - noteIdx * beatDur;
                float freq = notes[noteIdx];

                float pluckEnv = Mathf.Exp(-localT * 3.8f);
                float oud = (Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.6f
                           + Mathf.Sin(4f * Mathf.PI * freq * localT) * 0.25f
                           + Mathf.Sin(6f * Mathf.PI * freq * localT) * 0.1f) * pluckEnv;

                float drone = Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.12f;
                data[i] = Mathf.Clamp((oud * 0.38f + drone), -0.6f, 0.6f);
            }

            return BuildClip(name, data);
        }

        private static AudioClip BuildClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
