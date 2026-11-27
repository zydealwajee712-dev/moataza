using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.AI
{
    public enum DestructibleMaterialKind { QamariyaStainedGlass, WoodenSouqCrate, MudbrickParapet, SandbagBarrier }

    /// <summary>
    /// Destructible architectural props (Old Sana'a Qamariya glass, Souq crates, mudbrick cover).
    /// Shattering emits tactical noise and disables linked CoverPoints so AI bots dynamically relocate.
    /// </summary>
    public class DestructibleCoverObject : MonoBehaviour, IDamageable
    {
        [SerializeField] private DestructibleMaterialKind materialKind = DestructibleMaterialKind.MudbrickParapet;
        [SerializeField] private float maxHealth = 90f;
        [SerializeField] private float explosiveDamageMultiplier = 2.5f;
        [SerializeField] private float breakNoiseRadius = 26f;
        [SerializeField] private GameObject intactVisual;
        [SerializeField] private GameObject destroyedVisual;
        [SerializeField] private GameObject shatterVfxPrefab;
        [SerializeField] private AudioClip shatterClip;
        [SerializeField] private CoverPoint[] linkedCoverPoints;
        [SerializeField] private Collider[] solidColliders;

        private float _health;
        private bool _destroyed;

        public float CurrentHealth => _health;
        public float MaxHealth => maxHealth;
        public bool IsAlive => !_destroyed;

        private void Awake()
        {
            _health = maxHealth;
            if (linkedCoverPoints == null || linkedCoverPoints.Length == 0)
                linkedCoverPoints = GetComponentsInChildren<CoverPoint>();
            if (solidColliders == null || solidColliders.Length == 0)
                solidColliders = GetComponentsInChildren<Collider>();
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet)
        {
            if (_destroyed) return;

            float mult = damageType == DamageType.Explosive ? explosiveDamageMultiplier : 1f;
            if (materialKind == DestructibleMaterialKind.QamariyaStainedGlass)
                mult *= 3f; // Glass shatters almost immediately

            _health -= amount * mult;
            if (_health <= 0f)
                Shatter(instigator);
        }

        private void Shatter(GameObject instigator)
        {
            _destroyed = true;
            _health = 0f;

            if (intactVisual != null) intactVisual.SetActive(false);
            if (destroyedVisual != null) destroyedVisual.SetActive(true);

            if (solidColliders != null)
            {
                for (int i = 0; i < solidColliders.Length; i++)
                    if (solidColliders[i] != null) solidColliders[i].enabled = false;
            }

            // Invalidate attached cover points so AI abandons broken cover
            if (linkedCoverPoints != null)
            {
                for (int i = 0; i < linkedCoverPoints.Length; i++)
                {
                    if (linkedCoverPoints[i] != null)
                        linkedCoverPoints[i].gameObject.SetActive(false);
                }
            }

            if (shatterVfxPrefab != null)
            {
                if (LightweightObjectPool.Instance != null)
                    LightweightObjectPool.Instance.Spawn(shatterVfxPrefab, transform.position, transform.rotation);
                else
                    Instantiate(shatterVfxPrefab, transform.position, transform.rotation);
            }

            if (shatterClip != null)
                AudioSource.PlayClipAtPoint(shatterClip, transform.position, 0.9f);

            CombatNoiseBus.Emit(transform.position, breakNoiseRadius, NoiseType.Explosion, instigator);
        }
    }
}
