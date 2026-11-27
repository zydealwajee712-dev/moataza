using System;
using UnityEngine;
using YemenTactical.AI;
using YemenTactical.Core;

namespace YemenTactical.Modes
{
    public enum CityMapId { OldSanaa, ShibamHadhramaut, AdenCraterPort, TaizAlQahirah, TrainingGround }
    public enum MissionObjectiveType { SecureZone, DefendVipOrSupply, StealthSniping, FullScaleAssault }

    [CreateAssetMenu(menuName = "YemenTactical/Campaign Mission", fileName = "Mission_New")]
    public class CampaignMissionSO : ScriptableObject
    {
        public string missionId;
        public string titleKey;
        public CityMapId cityMap;
        public MissionObjectiveType objectiveType;
        public int targetEliminations = 12;
        public float zoneHoldDurationSeconds = 45f;
        public int xpReward = 800;
        public int currencyReward = 500;
    }

    /// <summary>
    /// Drives Campaign / Story missions across Old Sana'a, Shibam, Aden, and Taiz.
    /// </summary>
    public class CampaignMissionManager : MonoBehaviour
    {
        [SerializeField] private CampaignMissionSO activeMission;
        [SerializeField] private Transform objectiveZoneCenter;
        [SerializeField] private float objectiveZoneRadius = 8f;

        private int _eliminations;
        private float _zoneHoldProgress;
        private bool _missionComplete;
        private Transform _playerTransform;

        public event Action<float> OnObjectiveProgressChanged; // 0..1
        public event Action<CampaignMissionSO> OnMissionCompleted;

        private void OnEnable() => TacticalEnemyAI.OnEnemyEliminated += HandleKill;
        private void OnDisable() => TacticalEnemyAI.OnEnemyEliminated -= HandleKill;

        private void Start()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _playerTransform = player.transform;
        }

        private void Update()
        {
            if (_missionComplete || activeMission == null || _playerTransform == null) return;

            if (activeMission.objectiveType == MissionObjectiveType.SecureZone ||
                activeMission.objectiveType == MissionObjectiveType.DefendVipOrSupply)
            {
                if (objectiveZoneCenter == null) return;
                float dist = Vector3.Distance(_playerTransform.position, objectiveZoneCenter.position);
                if (dist <= objectiveZoneRadius)
                {
                    _zoneHoldProgress += Time.deltaTime;
                    float pct = Mathf.Clamp01(_zoneHoldProgress / activeMission.zoneHoldDurationSeconds);
                    OnObjectiveProgressChanged?.Invoke(pct);
                    if (pct >= 1f) CompleteMission();
                }
            }
        }

        private void HandleKill(TacticalEnemyAI ai, bool wasHeadshot)
        {
            if (_missionComplete || activeMission == null) return;
            if (activeMission.objectiveType == MissionObjectiveType.FullScaleAssault ||
                activeMission.objectiveType == MissionObjectiveType.StealthSniping)
            {
                _eliminations++;
                float pct = Mathf.Clamp01((float)_eliminations / activeMission.targetEliminations);
                OnObjectiveProgressChanged?.Invoke(pct);
                if (_eliminations >= activeMission.targetEliminations) CompleteMission();
            }
        }

        private void CompleteMission()
        {
            _missionComplete = true;
            if (SaveSystem.Instance != null)
            {
                if (!SaveSystem.Instance.Profile.completedCampaignMissionIds.Contains(activeMission.missionId))
                    SaveSystem.Instance.Profile.completedCampaignMissionIds.Add(activeMission.missionId);
                SaveSystem.Instance.AddExperience(activeMission.xpReward, activeMission.currencyReward);
            }
            OnMissionCompleted?.Invoke(activeMission);
        }
    }
}
