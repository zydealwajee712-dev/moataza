using System;
using UnityEngine;
using UnityEngine.AI;
using YemenTactical.Audio;
using YemenTactical.Core;

namespace YemenTactical.AI
{
    public enum AIState { Patrol, Investigate, TakeCover, Engage, Flank, Dead }

    [RequireComponent(typeof(NavMeshAgent))]
    public class TacticalEnemyAI : MonoBehaviour, IDamageable
    {
        [Header("Squad & Vitals")]
        [SerializeField] private int squadId = 1;
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private Transform eyePoint;
        [SerializeField] private Transform[] patrolWaypoints;

        [Header("Perception (Staggered for Mobile CPU Efficiency)")]
        [SerializeField] private float sightRange = 40f;
        [SerializeField] private float fieldOfView = 115f;
        [SerializeField] private float perceptionInterval = 0.2f;
        [SerializeField] private LayerMask visionMask = ~0;

        [Header("Combat")]
        [SerializeField] private float attackRange = 30f;
        [SerializeField] private float burstFireRate = 0.17f;
        [SerializeField] private float bulletDamage = 11f;
        [SerializeField] private float aimInaccuracyDegrees = 3.0f;
        [SerializeField] private AudioSource fireAudioSource;
        [SerializeField] private AudioClip fireClip;

        private NavMeshAgent _agent;
        private Transform _target;
        private CoverPoint _claimedCover;
        private AIState _state = AIState.Patrol;

        private float _health;
        private float _nextPerceptionTime;
        private float _nextFireTime;
        private float _stateTimer;
        private int _patrolIndex;
        private Vector3 _lastKnownThreatPos;
        private float _visionWeatherMultiplier = 1f;

        public float CurrentHealth => _health;
        public float MaxHealth => maxHealth;
        public bool IsAlive => _state != AIState.Dead;
        public AIState CurrentState => _state;

        public static event Action<int, Vector3, Transform> OnSquadAlert;
        public static event Action<TacticalEnemyAI, bool> OnEnemyEliminated; // ai, wasHeadshot

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = maxHealth;
            _nextPerceptionTime = Time.time + UnityEngine.Random.Range(0f, perceptionInterval);
        }

        private void OnEnable()
        {
            CombatNoiseBus.OnNoiseEmitted += HandleHeardNoise;
            OnSquadAlert += HandleSquadAlert;
        }

        private void OnDisable()
        {
            CombatNoiseBus.OnNoiseEmitted -= HandleHeardNoise;
            OnSquadAlert -= HandleSquadAlert;
            _claimedCover?.Release(gameObject);
        }

        public void SetWeatherVisionMultiplier(float multiplier)
        {
            _visionWeatherMultiplier = Mathf.Clamp(multiplier, 0.25f, 1.2f);
        }

        public void ConfigureSquad(int id, Transform[] waypoints, float healthScale = 1f)
        {
            squadId = id;
            patrolWaypoints = waypoints;
            maxHealth *= Mathf.Max(0.5f, healthScale);
            _health = maxHealth;
        }

        private void Update()
        {
            if (_state == AIState.Dead) return;

            if (Time.time >= _nextPerceptionTime)
            {
                _nextPerceptionTime = Time.time + perceptionInterval;
                UpdateVisionPerception();
            }

            switch (_state)
            {
                case AIState.Patrol: UpdatePatrol(); break;
                case AIState.Investigate: UpdateInvestigate(); break;
                case AIState.TakeCover: UpdateTakeCover(); break;
                case AIState.Engage: UpdateEngage(); break;
                case AIState.Flank: UpdateFlank(); break;
            }
        }

        private void UpdateVisionPerception()
        {
            if (_target == null)
            {
                var playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) _target = playerObj.transform;
                else return;
            }

            if (HasLineOfSight(_target.position + Vector3.up * 1.2f))
            {
                _lastKnownThreatPos = _target.position;
                if (_state == AIState.Patrol || _state == AIState.Investigate)
                {
                    OnSquadAlert?.Invoke(squadId, _lastKnownThreatPos, _target);
                    TransitionToCoverOrEngage();
                }
            }
        }

        private bool HasLineOfSight(Vector3 targetPoint)
        {
            Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.55f;
            Vector3 toTarget = targetPoint - origin;
            float dist = toTarget.magnitude;
            if (dist > sightRange * _visionWeatherMultiplier) return false;
            if (Vector3.Angle(transform.forward, toTarget) > fieldOfView * 0.5f) return false;

            if (Physics.Raycast(origin, toTarget.normalized, out RaycastHit hit, dist, visionMask))
                return hit.collider.CompareTag("Player");

            return false;
        }

        private void HandleHeardNoise(Vector3 noisePos, float radius, NoiseType noiseType, GameObject instigator)
        {
            if (_state == AIState.Dead || instigator == gameObject) return;
            if (instigator != null && !instigator.CompareTag("Player")) return;
            if ((noisePos - transform.position).sqrMagnitude > radius * radius) return;

            _lastKnownThreatPos = noisePos;
            if (instigator != null) _target = instigator.transform;

            if (noiseType == NoiseType.Explosion)
            {
                TransitionToCoverOrEngage();
                return;
            }

            if (_state == AIState.Patrol)
            {
                _state = AIState.Investigate;
                _stateTimer = 7.5f;
                _agent.speed = 3.6f;
                _agent.SetDestination(_lastKnownThreatPos);
            }
        }

        private void HandleSquadAlert(int alertSquadId, Vector3 threatPos, Transform threat)
        {
            if (_state == AIState.Dead || alertSquadId != squadId) return;
            _lastKnownThreatPos = threatPos;
            _target = threat;

            if (_state == AIState.Patrol || _state == AIState.Investigate)
                TransitionToCoverOrEngage();
        }

        private void TransitionToCoverOrEngage()
        {
            _claimedCover?.Release(gameObject);
            _claimedCover = CoverRegistry.FindBestCover(gameObject, transform.position, _lastKnownThreatPos);

            if (_claimedCover != null && _agent.isOnNavMesh)
            {
                _state = AIState.TakeCover;
                _agent.speed = 4.9f;
                _agent.SetDestination(_claimedCover.transform.position);
            }
            else
            {
                _state = AIState.Engage;
                _stateTimer = 4f;
            }
        }

        private void UpdatePatrol()
        {
            if (patrolWaypoints == null || patrolWaypoints.Length == 0 || !_agent.isOnNavMesh) return;
            if (!_agent.pathPending && _agent.remainingDistance < 0.9f)
            {
                _agent.speed = 2.4f;
                _agent.SetDestination(patrolWaypoints[_patrolIndex].position);
                _patrolIndex = (_patrolIndex + 1) % patrolWaypoints.Length;
            }
        }

        private void UpdateInvestigate()
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f || (!_agent.pathPending && _agent.remainingDistance < 1.3f))
                _state = AIState.Patrol;
        }

        private void UpdateTakeCover()
        {
            if (!_agent.pathPending && _agent.remainingDistance <= 0.75f)
            {
                _state = AIState.Engage;
                _stateTimer = UnityEngine.Random.Range(3.5f, 6f);
            }
        }

        private void UpdateEngage()
        {
            if (_target == null) { _state = AIState.Patrol; return; }

            Vector3 flatDir = _lastKnownThreatPos - transform.position;
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDir), Time.deltaTime * 8f);

            bool canSee = HasLineOfSight(_target.position + Vector3.up * 1.2f);
            if (canSee)
            {
                _lastKnownThreatPos = _target.position;
                if (Time.time >= _nextFireTime && Vector3.Distance(transform.position, _target.position) <= attackRange)
                    FireAtTarget();
            }
            else
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f) StartFlankManeuver();
            }
        }

        private void StartFlankManeuver()
        {
            _claimedCover?.Release(gameObject);
            _claimedCover = null;

            Vector3 toThreat = (_lastKnownThreatPos - transform.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toThreat) * (UnityEngine.Random.value > 0.5f ? 1f : -1f);
            Vector3 flankCandidate = _lastKnownThreatPos + side * UnityEngine.Random.Range(8f, 15f);

            if (_agent.isOnNavMesh && NavMesh.SamplePosition(flankCandidate, out NavMeshHit navHit, 6f, NavMesh.AllAreas))
            {
                _state = AIState.Flank;
                _agent.speed = 5.1f;
                _agent.SetDestination(navHit.position);
                _stateTimer = 6.5f;
            }
            else if (_agent.isOnNavMesh)
            {
                _state = AIState.Investigate;
                _agent.SetDestination(_lastKnownThreatPos);
            }
        }

        private void UpdateFlank()
        {
            _stateTimer -= Time.deltaTime;
            if (_target != null && HasLineOfSight(_target.position + Vector3.up * 1.2f))
            {
                _state = AIState.Engage;
                if (_agent.isOnNavMesh) _agent.ResetPath();
                return;
            }

            if (_stateTimer <= 0f || (!_agent.pathPending && _agent.remainingDistance < 1.3f))
                TransitionToCoverOrEngage();
        }

        private void FireAtTarget()
        {
            _nextFireTime = Time.time + burstFireRate;
            Vector3 origin = eyePoint != null ? eyePoint.position : transform.position + Vector3.up * 1.5f;
            Vector3 dir = ((_target.position + Vector3.up * 1.15f) - origin).normalized;
            dir = Quaternion.Euler(
                UnityEngine.Random.Range(-aimInaccuracyDegrees, aimInaccuracyDegrees),
                UnityEngine.Random.Range(-aimInaccuracyDegrees, aimInaccuracyDegrees), 0f) * dir;

            if (fireAudioSource != null)
                fireAudioSource.PlayOneShot(fireClip != null ? fireClip : ProceduralCombatAudioSynth.RifleShot, 0.7f);

            if (Physics.Raycast(origin, dir, out RaycastHit hit, attackRange, visionMask))
            {
                hit.collider.GetComponentInParent<IDamageable>()
                    ?.ApplyDamage(bulletDamage, hit.point, hit.normal, gameObject, false, DamageType.Bullet);
            }
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject instigator, bool isHeadshot, DamageType damageType = DamageType.Bullet)
        {
            if (_state == AIState.Dead) return;
            _health -= amount;

            if (instigator != null)
            {
                _target = instigator.transform;
                _lastKnownThreatPos = instigator.transform.position;
                OnSquadAlert?.Invoke(squadId, _lastKnownThreatPos, _target);
            }

            if (_health <= 0f)
            {
                _state = AIState.Dead;
                _claimedCover?.Release(gameObject);
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                _agent.enabled = false;
                OnEnemyEliminated?.Invoke(this, isHeadshot);
                Destroy(gameObject, 5f);
            }
            else if (_state != AIState.TakeCover && _health < maxHealth * 0.45f)
            {
                TransitionToCoverOrEngage();
            }
        }
    }
}
