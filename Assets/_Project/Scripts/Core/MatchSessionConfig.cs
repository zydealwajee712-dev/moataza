using System;

namespace YemenTactical.Core
{
    public enum SelectedGameMode { Campaign, SurvivalWaves, TeamDeathmatch, TrainingGround }
    public enum SelectedCityScene { OldSanaa, ShibamHadhramaut, AdenCraterPort, TaizAlQahirah, TrainingGround }
    public enum SelectedWeather { BrightDaylight, Sunset, Sandstorm, NightCombat }

    /// <summary>
    /// Persistent match configuration passed from 01_MainMenu to gameplay scenes.
    /// </summary>
    public static class MatchSessionConfig
    {
        public static SelectedGameMode Mode { get; set; } = SelectedGameMode.SurvivalWaves;
        public static SelectedCityScene City { get; set; } = SelectedCityScene.OldSanaa;
        public static SelectedWeather Weather { get; set; } = SelectedWeather.BrightDaylight;
        public static bool OnlineMultiplayer { get; set; } = false;
        public static string SelectedPrimaryWeaponId { get; set; } = "ar_akm_tactical";
        public static string SelectedSecondaryWeaponId { get; set; } = "pistol_9mm";
        public static string SelectedMeleeWeaponId { get; set; } = "melee_yemeni_jambiya";
        public static string SelectedWarriorCamoId { get; set; } = "camo_sanaa_terracotta";

        public static string GetCitySceneName(SelectedCityScene city) => city switch
        {
            SelectedCityScene.OldSanaa => "Map_Sanaa_MVP",
            SelectedCityScene.ShibamHadhramaut => "Map_Shibam_MVP",
            SelectedCityScene.AdenCraterPort => "Map_Aden_MVP",
            SelectedCityScene.TaizAlQahirah => "Map_Taiz_MVP",
            SelectedCityScene.TrainingGround => "Map_TrainingGround",
            _ => "Map_Sanaa_MVP"
        };
    }
}
