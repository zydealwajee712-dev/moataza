using System;
using UnityEngine;

namespace YemenTactical.Core
{
    public enum DamageType { Bullet, Explosive, Melee, Fall }
    public enum NoiseType { Footstep, Gunfire, SuppressedGunfire, Explosion, Vehicle }

    public interface IDamageable
    {
        float CurrentHealth { get; }
        float MaxHealth { get; }
        bool IsAlive { get; }
        void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet);
    }

    public interface IInteractable
    {
        string InteractionPromptKey { get; }
        void Interact(GameObject interactor);
    }

    /// <summary>
    /// Decoupled acoustic event bus used by weapons, footsteps, grenades, and vehicles
    /// to notify Tactical Enemy AI without creating circular assembly dependencies.
    /// </summary>
    public static class CombatNoiseBus
    {
        public static event Action<Vector3, float, NoiseType, GameObject> OnNoiseEmitted;

        public static void Emit(Vector3 position, float radius, NoiseType noiseType, GameObject instigator)
        {
            OnNoiseEmitted?.Invoke(position, radius, noiseType, instigator);
        }
    }
}
