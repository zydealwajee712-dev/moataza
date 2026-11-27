using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace YemenTactical.Core
{
    [Serializable]
    public class DailyMissionProgress
    {
        public string missionId;
        public string titleKey;
        public int currentCount;
        public int targetCount;
        public int rewardCurrency;
        public bool claimed;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public string playerName = "Warrior";
        public int militaryRank = 1;
        public int experiencePoints = 0;
        public int tacticalCurrency = 500;
        public string selectedCamoId = "camo_sanaa_terracotta";
        public string equippedPrimaryId = "ar_akm_tactical";
        public string equippedSecondaryId = "pistol_9mm";
        public string equippedMeleeId = "melee_yemeni_jambiya";
        public List<string> unlockedWeaponIds = new List<string> { "ar_akm_tactical", "pistol_9mm", "melee_yemeni_jambiya" };
        public List<string> unlockedAttachmentIds = new List<string> { "optic_reddot", "muzzle_suppressor" };
        public List<string> unlockedAchievementIds = new List<string>();
        public List<string> completedCampaignMissionIds = new List<string>();
        public List<DailyMissionProgress> dailyMissions = new List<DailyMissionProgress>();
        public string lastSavedUtcIso;
    }

    /// <summary>
    /// Offline-first local JSON Save System with Cloud Save hook for Google Play Games Services.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        public PlayerProfileData Profile { get; private set; }

        public event Action<PlayerProfileData> OnProfileUpdated;
        public event Action<int> OnRankUp;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "yemen_tactical_profile.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadLocal();
        }

        public void LoadLocal()
        {
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(SaveFilePath);
                    Profile = JsonUtility.FromJson<PlayerProfileData>(json);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSystem] Failed reading save file, creating fresh profile: {ex.Message}");
                    Profile = CreateDefaultProfile();
                }
            }
            else
            {
                Profile = CreateDefaultProfile();
                SaveLocal();
            }
        }

        public void SaveLocal()
        {
            if (Profile == null) Profile = CreateDefaultProfile();
            Profile.lastSavedUtcIso = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(Profile, true);
            File.WriteAllText(SaveFilePath, json);
            OnProfileUpdated?.Invoke(Profile);
        }

        public void AddExperience(int xp, int currencyReward = 0)
        {
            Profile.experiencePoints += Mathf.Max(0, xp);
            Profile.tacticalCurrency += Mathf.Max(0, currencyReward);

            int xpForNextRank = GetRequiredXpForRank(Profile.militaryRank);
            while (Profile.experiencePoints >= xpForNextRank && Profile.militaryRank < 50)
            {
                Profile.experiencePoints -= xpForNextRank;
                Profile.militaryRank++;
                OnRankUp?.Invoke(Profile.militaryRank);
                xpForNextRank = GetRequiredXpForRank(Profile.militaryRank);
            }

            SaveLocal();
        }

        public bool TryUnlockWeapon(string weaponId, int cost)
        {
            if (Profile.unlockedWeaponIds.Contains(weaponId)) return true;
            if (Profile.tacticalCurrency < cost) return false;

            Profile.tacticalCurrency -= cost;
            Profile.unlockedWeaponIds.Add(weaponId);
            SaveLocal();
            return true;
        }

        public void RecordMissionProgress(string missionId, int delta = 1)
        {
            for (int i = 0; i < Profile.dailyMissions.Count; i++)
            {
                var m = Profile.dailyMissions[i];
                if (m.missionId != missionId || m.claimed) continue;
                m.currentCount = Mathf.Min(m.targetCount, m.currentCount + delta);
                SaveLocal();
                return;
            }
        }

        public static int GetRequiredXpForRank(int rank) => 500 + (rank - 1) * 350;

        private static PlayerProfileData CreateDefaultProfile()
        {
            var data = new PlayerProfileData();
            data.dailyMissions.Add(new DailyMissionProgress
            {
                missionId = "daily_eliminations",
                titleKey = "mission_daily_kills",
                targetCount = 15,
                rewardCurrency = 250
            });
            data.dailyMissions.Add(new DailyMissionProgress
            {
                missionId = "daily_headshots",
                titleKey = "mission_daily_headshots",
                targetCount = 5,
                rewardCurrency = 300
            });
            data.dailyMissions.Add(new DailyMissionProgress
            {
                missionId = "daily_sanaa_waves",
                titleKey = "mission_daily_sanaa",
                targetCount = 3,
                rewardCurrency = 400
            });
            return data;
        }
    }
}
