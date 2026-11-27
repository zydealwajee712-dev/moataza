using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.Modes
{
    /// <summary>
    /// Reads MatchSessionConfig.Mode when a Yemeni city map loads and enables the chosen mode
    /// (Campaign, Survival Waves, Team Deathmatch) cleanly while disabling inactive mode managers.
    /// </summary>
    public class GameModeBootstrapper : MonoBehaviour
    {
        [SerializeField] private SurvivalWaveManager survivalWaveManager;
        [SerializeField] private CampaignMissionManager campaignMissionManager;
        [SerializeField] private TeamDeathmatchManager teamDeathmatchManager;

        private void Awake()
        {
            var mode = MatchSessionConfig.Mode;

            if (survivalWaveManager != null)
                survivalWaveManager.enabled = mode == SelectedGameMode.SurvivalWaves;

            if (campaignMissionManager != null)
                campaignMissionManager.enabled = mode == SelectedGameMode.Campaign;

            if (teamDeathmatchManager != null)
                teamDeathmatchManager.enabled = mode == SelectedGameMode.TeamDeathmatch;
        }
    }
}
