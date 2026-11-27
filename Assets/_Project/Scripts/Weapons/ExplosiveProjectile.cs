using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Weapons
{
    /// <summary>
    /// Reusable explosive / tactical projectile supporting RPG rockets, Frag grenades,
    /// Smoke canisters, and Flashbangs with pooled explosion VFX and AI noise alert.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ExplosiveProjectile : MonoBehaviour
    {
        [SerializeField] private ThrowableType throwableType = ThrowableType.Frag;
        [SerializeField] private bool detonateOnImpact = true;
        [SerializeField] private float fuseTime = 3.2f;
        [SerializeField] private float blastRadius = 8.5f;
        [SerializeField] private float maxDamage = 140f;
        [SerializeField] private float noiseRadius = 90f;
        [SerializeField] private LayerMask damageMask = ~0;
        [SerializeField] private GameObject explosionVfxPrefab;
        [SerializeField] private AudioClip explosionClip;

        private Rigidbody _rb;
        private GameObject _instigator;
        private float _fuseTimer;
        private bool _armed;
        private readonly Collider[] _overlapBuffer = new Collider[24];

        private void Awake() => _rb = GetComponent<Rigidbody>();

        public void Launch(Vector3 velocity, GameObject instigator, float overrideDamage = -1f)
        {
            _instigator = instigator;
            if (overrideDamage > 0f) maxDamage = overrideDamage;
            _fuseTimer = fuseTime;
            _armed = true;

            _rb.velocity = velocity;
            _rb.angularVelocity = Vector3.zero;
        }

        private void Update()
        {
            if (!_armed) return;
            _fuseTimer -= Time.deltaTime;
            if (_fuseTimer <= 0f) Detonate();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_armed || !detonateOnImpact) return;
            if (_instigator != null && collision.gameObject == _instigator) return;
            Detonate();
        }

        private void Detonate()
        {
            _armed = false;
            Vector3 pos = transform.position;

            if (explosionVfxPrefab != null)
            {
                if (LightweightObjectPool.Instance != null)
                    LightweightObjectPool.Instance.Spawn(explosionVfxPrefab, pos, Quaternion.identity);
                else
                    Instantiate(explosionVfxPrefab, pos, Quaternion.identity);
            }

            if (explosionClip != null)
                AudioSource.PlayClipAtPoint(explosionClip, pos, 1f);

            if (throwableType == ThrowableType.Frag)
            {
                int hits = Physics.OverlapSphereNonAlloc(pos, blastRadius, _overlapBuffer, damageMask);
                for (int i = 0; i < hits; i++)
                {
                    var dmg = _overlapBuffer[i].GetComponentInParent<IDamageable>();
                    if (dmg == null) continue;

                    float dist = Vector3.Distance(pos, _overlapBuffer[i].transform.position);
                    float falloff = 1f - Mathf.Clamp01(dist / blastRadius);
                    dmg.ApplyDamage(maxDamage * falloff, pos, Vector3.up, _instigator, false, DamageType.Explosive);
                }
            }

            CombatNoiseBus.Emit(pos, noiseRadius, NoiseType.Explosion, _instigator);

            if (LightweightObjectPool.Instance != null)
                LightweightObjectPool.Instance.Despawn(gameObject);
            else
                Destroy(gameObject);
        }
    }
}
