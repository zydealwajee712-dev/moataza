using System;
using System.Collections.Generic;
using UnityEngine;

namespace YemenTactical.Core
{
    public enum GameLanguage { Arabic, English }

    /// <summary>
    /// Lightweight bilingual Arabic (RTL) and English (LTR) localization service.
    /// Pair with Unity Localization / RTLTMPro for full Arabic glyph shaping in TextMeshPro.
    /// </summary>
    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }
        public GameLanguage CurrentLanguage { get; private set; } = GameLanguage.Arabic;
        public bool IsRightToLeft => CurrentLanguage == GameLanguage.Arabic;

        public event Action<GameLanguage> OnLanguageChanged;

        private const string PrefLangKey = "GAME_LANG";

        private readonly Dictionary<string, (string ar, string en)> _strings = new Dictionary<string, (string, string)>
        {
            ["app_title"] = ("أسود اليمن: عمليات تكتيكية", "Yemen Tactical Operations"),
            ["mode_campaign"] = ("طور القصة والمهام", "Campaign Mode"),
            ["mode_survival"] = ("طور البقاء والموجات", "Survival Wave Mode"),
            ["mode_skirmish"] = ("اشتباك الفرق (TDM)", "Team Deathmatch"),
            ["mode_training"] = ("ساحة التدريب", "Training Ground"),
            ["map_sanaa"] = ("صنعاء القديمة", "Old Sana'a"),
            ["map_shibam"] = ("شبام حضرموت", "Shibam Hadhramaut"),
            ["map_aden"] = ("عدن - كريتر والميناء", "Aden - Crater & Port"),
            ["map_taiz"] = ("تعز - قلعة القاهرة", "Taiz - Al-Qahirah"),
            ["weather_day"] = ("نهار مشرق", "Bright Daylight"),
            ["weather_sunset"] = ("غروب الشمس", "Sunset"),
            ["weather_sandstorm"] = ("عاصفة رملية", "Sandstorm"),
            ["weather_night"] = ("قتال ليلي (رؤية ليلية)", "Night Combat (NVG)"),
            ["hud_reload"] = ("تلقيم", "Reload"),
            ["hud_switch_cam"] = ("تبديل المنظور", "FPS / TPS"),
            ["hud_nvg"] = ("رؤية ليلية", "NVG"),
            ["hud_medkit"] = ("إسعاف", "Medkit"),
            ["hud_enter_vehicle"] = ("ركوب المركبة", "Enter Vehicle"),
            ["hud_exit_vehicle"] = ("نزول من المركبة", "Exit Vehicle"),
            ["weapon_jambiya"] = ("الجنبية اليمنية", "Yemeni Jambiya"),
            ["weapon_akm"] = ("بندقية هجومية تكتيكية", "Tactical Assault Rifle"),
            ["weapon_sniper"] = ("قناصة بعيدة المدى", "Long-Range Sniper"),
            ["weapon_rpg"] = ("قاذف RPG", "RPG Launcher"),
            ["settings_graphics"] = ("جودة الرسوميات", "Graphics Quality"),
            ["settings_fps"] = ("معدل الإطارات", "Frame Rate"),
            ["settings_hud_edit"] = ("تخصيص أزرار التحكم", "Customize Touch HUD"),
            ["mission_daily_kills"] = ("اقضِ على 15 هدفاً", "Eliminate 15 Hostiles"),
            ["mission_daily_headshots"] = ("حقق 5 إصابات في الرأس", "Score 5 Headshots"),
            ["mission_daily_sanaa"] = ("اصمد 3 موجات في صنعاء القديمة", "Survive 3 Waves in Old Sana'a")
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            int saved = PlayerPrefs.GetInt(PrefLangKey, (int)GameLanguage.Arabic);
            CurrentLanguage = (GameLanguage)saved;
        }

        public void SetLanguage(GameLanguage lang)
        {
            CurrentLanguage = lang;
            PlayerPrefs.SetInt(PrefLangKey, (int)lang);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(lang);
        }

        public string Get(string key)
        {
            if (_strings.TryGetValue(key, out var entry))
                return CurrentLanguage == GameLanguage.Arabic ? entry.ar : entry.en;
            return key;
        }
    }
}
