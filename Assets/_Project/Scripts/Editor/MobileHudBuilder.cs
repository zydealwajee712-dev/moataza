#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using YemenTactical.Graphics;
using YemenTactical.Input;
using YemenTactical.Modes;
using YemenTactical.Player;
using YemenTactical.UI;
using YemenTactical.Weapons;

namespace YemenTactical.Editor
{
    /// <summary>
    /// Generates a complete, immediately playable Android Touch HUD Canvas wired via UnityEventTools
    /// to PlayerInputHub, PlayerHealth, ModularWeaponController, SurvivalWaveManager, and HudAndRtlController.
    /// </summary>
    public static class MobileHudBuilder
    {
        public static void BuildPlayableCombatHud(
            PlayerInputHub inputHub,
            PlayerHealth playerHealth,
            ModularWeaponController weaponCtrl,
            WeaponLoadoutManager loadoutMgr,
            SurvivalWaveManager waveMgr,
            WeatherTimeOfDayController weatherCtrl,
            Transform playerTransform)
        {
            var canvasObj = new GameObject("MobileCombatHUD_Canvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            // Safe Area Container for notched Android 8+ phones
            var safeArea = CreateRect("SafeAreaRoot", canvasObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Right half touch look drag surface (behind right-side buttons)
            var lookPadObj = CreateRect("TouchLookPad", safeArea, new Vector2(0.4f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            var lookImg = lookPadObj.gameObject.AddComponent<Image>();
            lookImg.color = new Color(0, 0, 0, 0);
            var lookPad = lookPadObj.gameObject.AddComponent<TouchLookPad>();
            SetRef(lookPad, "inputHub", inputHub);

            // Left Virtual Joystick
            var joyBg = CreateRect("VirtualJoystick_BG", safeArea, new Vector2(0, 0), new Vector2(0, 0), new Vector2(220, 220), new Vector2(230, 230));
            joyBg.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.42f);
            joyBg.gameObject.AddComponent<CanvasGroup>();
            var joyHud = joyBg.gameObject.AddComponent<CustomizableHudElement>();
            SetString(joyHud, "controlId", "MoveJoystick");

            var joyHandle = CreateRect("Handle", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
            joyHandle.gameObject.AddComponent<Image>().color = new Color(0.95f, 0.82f, 0.55f, 0.85f);

            var joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
            SetRef(joystick, "inputHub", inputHub);
            SetRef(joystick, "background", joyBg);
            SetRef(joystick, "handle", joyHandle);

            // Combat Hold Buttons (Fire, Peek Left, Peek Right)
            var fireBtn = CreateHoldButton("Btn_Fire", "FIRE", safeArea, new Vector2(1, 0), new Vector2(-200, 210), new Vector2(180, 180), new Color(0.84f, 0.22f, 0.18f, 0.88f));
            UnityEventTools.AddBoolPersistentListener(fireBtn.onPressed, inputHub.SetTouchFire, true);
            UnityEventTools.AddBoolPersistentListener(fireBtn.onReleased, inputHub.SetTouchFire, false);

            var peekL = CreateHoldButton("Btn_PeekLeft", "L", safeArea, new Vector2(0, 0.5f), new Vector2(115, 80), new Vector2(95, 95), new Color(0.18f, 0.22f, 0.26f, 0.72f));
            UnityEventTools.AddFloatPersistentListener(peekL.onPressed, inputHub.SetTouchPeek, -1f);
            UnityEventTools.AddFloatPersistentListener(peekL.onReleased, inputHub.SetTouchPeek, 0f);

            var peekR = CreateHoldButton("Btn_PeekRight", "R", safeArea, new Vector2(0, 0.5f), new Vector2(225, 80), new Vector2(95, 95), new Color(0.18f, 0.22f, 0.26f, 0.72f));
            UnityEventTools.AddFloatPersistentListener(peekR.onPressed, inputHub.SetTouchPeek, 1f);
            UnityEventTools.AddFloatPersistentListener(peekR.onReleased, inputHub.SetTouchPeek, 0f);

            // Combat Action Click Buttons
            var adsBtn = CreateClickButton("Btn_ADS", "ADS", safeArea, new Vector2(1, 0), new Vector2(-380, 320), new Vector2(120, 120), new Color(0.16f, 0.45f, 0.72f, 0.82f));
            UnityEventTools.AddPersistentListener(adsBtn.onClick, inputHub.ToggleTouchAim);

            var reloadBtn = CreateClickButton("Btn_Reload", "RELOAD", safeArea, new Vector2(1, 0), new Vector2(-385, 165), new Vector2(125, 95), new Color(0.22f, 0.24f, 0.28f, 0.8f));
            UnityEventTools.AddPersistentListener(reloadBtn.onClick, inputHub.TriggerReload);

            var crouchBtn = CreateClickButton("Btn_Crouch", "CROUCH", safeArea, new Vector2(1, 0), new Vector2(-530, 145), new Vector2(115, 85), new Color(0.22f, 0.24f, 0.28f, 0.78f));
            UnityEventTools.AddPersistentListener(crouchBtn.onClick, inputHub.TriggerCrouch);

            var proneBtn = CreateClickButton("Btn_Prone", "PRONE", safeArea, new Vector2(1, 0), new Vector2(-655, 145), new Vector2(110, 85), new Color(0.22f, 0.24f, 0.28f, 0.78f));
            UnityEventTools.AddPersistentListener(proneBtn.onClick, inputHub.TriggerProne);

            var jumpBtn = CreateClickButton("Btn_Jump", "JUMP", safeArea, new Vector2(1, 0), new Vector2(-175, 395), new Vector2(110, 90), new Color(0.22f, 0.24f, 0.28f, 0.78f));
            UnityEventTools.AddPersistentListener(jumpBtn.onClick, inputHub.TriggerJump);

            var camBtn = CreateClickButton("Btn_CamToggle", "FPS/TPS", safeArea, new Vector2(0, 1), new Vector2(150, -90), new Vector2(145, 72), new Color(0.72f, 0.52f, 0.18f, 0.85f));
            UnityEventTools.AddPersistentListener(camBtn.onClick, inputHub.TriggerCameraSwitch);

            var nvgBtn = CreateClickButton("Btn_NVG", "NVG", safeArea, new Vector2(0, 1), new Vector2(310, -90), new Vector2(110, 72), new Color(0.14f, 0.56f, 0.28f, 0.85f));
            UnityEventTools.AddPersistentListener(nvgBtn.onClick, inputHub.TriggerNightVision);

            var medBtn = CreateClickButton("Btn_Medkit", "MED", safeArea, new Vector2(0, 0), new Vector2(410, 110), new Vector2(105, 80), new Color(0.18f, 0.62f, 0.36f, 0.85f));
            UnityEventTools.AddPersistentListener(medBtn.onClick, inputHub.TriggerMedkit);

            var grenBtn = CreateClickButton("Btn_Grenade", "FRAG", safeArea, new Vector2(0, 0), new Vector2(530, 110), new Vector2(105, 80), new Color(0.68f, 0.36f, 0.14f, 0.85f));
            UnityEventTools.AddPersistentListener(grenBtn.onClick, inputHub.TriggerGrenade);

            var useBtn = CreateClickButton("Btn_Interact", "USE", safeArea, new Vector2(0, 0), new Vector2(650, 110), new Vector2(105, 80), new Color(0.24f, 0.48f, 0.68f, 0.85f));
            UnityEventTools.AddPersistentListener(useBtn.onClick, inputHub.TriggerInteract);

            // 4 Weapon Slot Switcher Bar (AR, Pistol, RPG, Yemeni Jambiya)
            string[] slotLabels = { "1: AR", "2: PISTOL", "3: RPG", "4: JAMBIYA" };
            for (int s = 0; s < 4; s++)
            {
                var slotBtn = CreateClickButton($"Btn_Slot_{s}", slotLabels[s], safeArea, new Vector2(0.5f, 0), new Vector2(-240 + s * 160, 75), new Vector2(148, 68), new Color(0.14f, 0.16f, 0.2f, 0.82f));
                UnityEventTools.AddIntPersistentListener(slotBtn.onClick, inputHub.SelectWeaponSlot, s);
            }

            // Center Crosshair & Hitmarker + Damage Arc
            var crosshair = CreateRect("Crosshair", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10));
            crosshair.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.85f);

            var hitmarkerObj = CreateRect("Hitmarker", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 36));
            var hitImg = hitmarkerObj.gameObject.AddComponent<Image>();
            hitImg.color = Color.white;
            hitImg.enabled = false;

            var dmgPivot = CreateRect("DamageArcPivot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 220));
            var dmgGroup = dmgPivot.gameObject.AddComponent<CanvasGroup>();
            dmgGroup.alpha = 0f;
            var dmgTip = CreateRect("DamageArcTip", dmgPivot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -10), new Vector2(46, 14));
            dmgTip.gameObject.AddComponent<Image>().color = new Color(0.95f, 0.15f, 0.15f, 0.9f);

            var feedback = canvasObj.AddComponent<HitmarkerAndDamageDirectionUI>();
            SetRef(feedback, "weaponController", weaponCtrl);
            SetRef(feedback, "playerHealth", playerHealth);
            SetRef(feedback, "playerTransform", playerTransform);
            SetRef(feedback, "hitmarkerImage", hitImg);
            SetRef(feedback, "damageArcPivot", dmgPivot);
            SetRef(feedback, "damageArcGroup", dmgGroup);

            // Top Compass & Minimap
            var compassText = CreateTmpLabel("CompassHeading", "000° N", safeArea, new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(240, 50), 28);
            var minimapBox = CreateRect("MinimapBox", safeArea, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-125, -125), new Vector2(180, 180));
            minimapBox.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.09f, 0.11f, 0.72f);
            var blipTemplate = CreateRect("EnemyBlipTemplate", minimapBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12));
            blipTemplate.gameObject.AddComponent<Image>().color = new Color(0.95f, 0.22f, 0.22f, 1f);
            blipTemplate.gameObject.SetActive(false);

            var minimapCtrl = canvasObj.AddComponent<TacticalMinimapAndCompass>();
            SetRef(minimapCtrl, "playerTransform", playerTransform);
            SetRef(minimapCtrl, "compassHeadingText", compassText);
            SetRef(minimapCtrl, "minimapContainer", minimapBox);
            SetRef(minimapCtrl, "enemyBlipPrefab", blipTemplate);

            // Vitals & Ammo Readout
            var healthSlider = CreateBarSlider("HealthBar", safeArea, new Vector2(0.5f, 0), new Vector2(-160, 140), new Vector2(260, 22), new Color(0.2f, 0.82f, 0.35f));
            var armorSlider = CreateBarSlider("ArmorBar", safeArea, new Vector2(0.5f, 0), new Vector2(160, 140), new Vector2(260, 22), new Color(0.25f, 0.65f, 0.95f));
            var ammoText = CreateTmpLabel("AmmoReadout", "30 / 150", safeArea, new Vector2(1, 0), new Vector2(-210, 65), new Vector2(240, 55), 34);
            var waveText = CreateTmpLabel("WaveCreditsReadout", "W1  |  $250", safeArea, new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(280, 44), 24);

            var hudCtrl = canvasObj.AddComponent<HudAndRtlController>();
            SetRef(hudCtrl, "inputHub", inputHub);
            SetRef(hudCtrl, "playerHealth", playerHealth);
            SetRef(hudCtrl, "weaponController", weaponCtrl);
            SetRef(hudCtrl, "waveManager", waveMgr);
            SetRef(hudCtrl, "safeAreaRoot", safeArea);
            SetRef(hudCtrl, "healthSlider", healthSlider);
            SetRef(hudCtrl, "armorSlider", armorSlider);
            SetRef(hudCtrl, "ammoText", ammoText);
            SetRef(hudCtrl, "waveCreditsText", waveText);

            var menuBtn = CreateClickButton("Btn_MainMenu", "PAUSE", safeArea, new Vector2(0, 1), new Vector2(445, -90), new Vector2(120, 72), new Color(0.32f, 0.24f, 0.24f, 0.88f));

            // HUD Layout Editor Overlay Bar (Save / Reset)
            var hudEditBar = CreateRect("HudEditorPanel", safeArea, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(540, 82));
            hudEditBar.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.1f, 0.12f, 0.9f);
            var saveHudBtn = CreateClickButton("Btn_SaveHud", "SAVE HUD", hudEditBar, new Vector2(0.5f, 0.5f), new Vector2(-120, 0), new Vector2(210, 62), new Color(0.18f, 0.58f, 0.32f, 0.95f));
            UnityEventTools.AddPersistentListener(saveHudBtn.onClick, hudCtrl.SaveAllHudLayouts);
            var resetHudBtn = CreateClickButton("Btn_ResetHud", "RESET HUD", hudEditBar, new Vector2(0.5f, 0.5f), new Vector2(120, 0), new Vector2(210, 62), new Color(0.68f, 0.24f, 0.2f, 0.95f));
            UnityEventTools.AddPersistentListener(resetHudBtn.onClick, hudCtrl.ResetAllHudLayouts);
            hudEditBar.gameObject.SetActive(false);
            SetRef(hudCtrl, "hudEditorPanel", hudEditBar.gameObject);

            // Pause & Live Settings Panel
            var pausePanel = CreateRect("PauseSettingsPanel", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 600));
            pausePanel.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.1f, 0.94f);
            var pauseUi = canvasObj.AddComponent<PauseAndSettingsUI>();
            SetRef(pauseUi, "pausePanelRoot", pausePanel.gameObject);
            SetRef(pauseUi, "inputHub", inputHub);
            SetRef(pauseUi, "hudController", hudCtrl);
            SetRef(pauseUi, "weatherController", weatherCtrl);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, pauseUi.TogglePauseMenu);

            CreateTmpLabel("PauseTitle", "TACTICAL SETTINGS & PAUSE", pausePanel, new Vector2(0.5f, 1f), new Vector2(0, -45), new Vector2(680, 52), 34);
            string[] gfxLabels = { "LOW", "MED", "HIGH", "ULTRA" };
            for (int g = 0; g < 4; g++)
            {
                var gb = CreateClickButton($"Btn_PauseGfx_{g}", gfxLabels[g], pausePanel, new Vector2(0.5f, 0.5f), new Vector2(-270 + g * 180, 150), new Vector2(160, 68), new Color(0.22f, 0.26f, 0.32f, 0.95f));
                UnityEventTools.AddIntPersistentListener(gb.onClick, pauseUi.SetGraphicsPreset, g);
            }
            var p30 = CreateClickButton("Btn_Pause30", "30 FPS", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(-240, 55), new Vector2(190, 68), new Color(0.2f, 0.36f, 0.3f, 0.95f));
            UnityEventTools.AddBoolPersistentListener(p30.onClick, pauseUi.SetFps60, false);
            var p60 = CreateClickButton("Btn_Pause60", "60 FPS", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(-20, 55), new Vector2(190, 68), new Color(0.18f, 0.54f, 0.34f, 0.95f));
            UnityEventTools.AddBoolPersistentListener(p60.onClick, pauseUi.SetFps60, true);
            var pWeather = CreateClickButton("Btn_PauseWeather", "CYCLE WEATHER", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(220, 55), new Vector2(240, 68), new Color(0.52f, 0.34f, 0.18f, 0.95f));
            UnityEventTools.AddPersistentListener(pWeather.onClick, pauseUi.CycleWeatherPreset);

            var pAuto = CreateClickButton("Btn_PauseAutoFire", "AUTO-FIRE", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(-270, -45), new Vector2(230, 68), new Color(0.26f, 0.32f, 0.42f, 0.95f));
            UnityEventTools.AddPersistentListener(pAuto.onClick, pauseUi.ToggleAutoFire);
            var pGyro = CreateClickButton("Btn_PauseGyro", "GYROSCOPE", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(0, -45), new Vector2(230, 68), new Color(0.26f, 0.32f, 0.42f, 0.95f));
            UnityEventTools.AddPersistentListener(pGyro.onClick, pauseUi.ToggleGyro);
            var pLang = CreateClickButton("Btn_PauseLang", "AR / EN", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(270, -45), new Vector2(230, 68), new Color(0.26f, 0.32f, 0.42f, 0.95f));
            UnityEventTools.AddPersistentListener(pLang.onClick, pauseUi.ToggleArabicLanguage);

            var pEditHud = CreateClickButton("Btn_PauseEditHud", "CUSTOMIZE HUD", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(-240, -165), new Vector2(260, 74), new Color(0.68f, 0.48f, 0.16f, 0.95f));
            UnityEventTools.AddPersistentListener(pEditHud.onClick, pauseUi.OpenHudLayoutEditor);
            var pResume = CreateClickButton("Btn_PauseResume", "RESUME", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(30, -165), new Vector2(220, 74), new Color(0.18f, 0.6f, 0.32f, 0.95f));
            UnityEventTools.AddPersistentListener(pResume.onClick, pauseUi.ResumeGame);
            var pExit = CreateClickButton("Btn_PauseExit", "MAIN MENU", pausePanel, new Vector2(0.5f, 0.5f), new Vector2(280, -165), new Vector2(220, 74), new Color(0.72f, 0.2f, 0.18f, 0.95f));
            UnityEventTools.AddPersistentListener(pExit.onClick, pauseUi.ExitToMainMenu);
            pausePanel.gameObject.SetActive(false);

            // In-Match Survival Supply Shop Panel
            if (waveMgr != null)
            {
                var shopBtn = CreateClickButton("Btn_SupplyShop", "SHOP", safeArea, new Vector2(0, 1), new Vector2(575, -90), new Vector2(115, 72), new Color(0.62f, 0.46f, 0.14f, 0.9f));
                var shopPanel = CreateRect("SurvivalShopPanel", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 520));
                shopPanel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.11f, 0.94f);
                var shopStatus = CreateTmpLabel("ShopStatus", "TACTICAL SUPPLY", shopPanel, new Vector2(0.5f, 1f), new Vector2(0, -45), new Vector2(640, 48), 30);

                var shopUi = canvasObj.AddComponent<SurvivalShopUI>();
                SetRef(shopUi, "shopPanelRoot", shopPanel.gameObject);
                SetRef(shopUi, "shopStatusText", shopStatus);
                SetRef(shopUi, "waveManager", waveMgr);
                SetRef(shopUi, "playerHealth", playerHealth);
                SetRef(shopUi, "weaponController", weaponCtrl);
                SetRef(shopUi, "loadoutManager", loadoutMgr);
                SetRef(shopUi, "desertSniperWeapon", AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_Sniper_Desert.asset"));
                SetRef(shopUi, "lmgSupportWeapon", AssetDatabase.LoadAssetAtPath<WeaponDataSO>("Assets/_Project/Data/Weapons/Weapon_LMG_Support.asset"));
                SetRef(shopUi, "suppressorAttachment", AssetDatabase.LoadAssetAtPath<WeaponAttachmentSO>("Assets/_Project/Data/Attachments/Att_Muzzle_Suppressor.asset"));
                SetRef(shopUi, "acog4xAttachment", AssetDatabase.LoadAssetAtPath<WeaponAttachmentSO>("Assets/_Project/Data/Attachments/Att_Optic_4xACOG.asset"));

                UnityEventTools.AddPersistentListener(shopBtn.onClick, shopUi.ToggleShop);

                var bAmmo = CreateClickButton("Btn_BuyAmmo", "AMMO +120 ($100)", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(-180, 105), new Vector2(320, 72), new Color(0.22f, 0.34f, 0.44f, 0.95f));
                UnityEventTools.AddPersistentListener(bAmmo.onClick, shopUi.BuyAmmoRefill);
                var bMed = CreateClickButton("Btn_BuyMed", "MEDKIT+ARMOR ($150)", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(180, 105), new Vector2(320, 72), new Color(0.18f, 0.52f, 0.34f, 0.95f));
                UnityEventTools.AddPersistentListener(bMed.onClick, shopUi.BuyMedkitAndArmor);
                var bSniper = CreateClickButton("Btn_BuySniper", "DESERT SNIPER ($350)", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(-180, 5), new Vector2(320, 72), new Color(0.55f, 0.34f, 0.18f, 0.95f));
                UnityEventTools.AddPersistentListener(bSniper.onClick, shopUi.BuyDesertSniper);
                var bLmg = CreateClickButton("Btn_BuyLmg", "LMG SUPPORT ($450)", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(180, 5), new Vector2(320, 72), new Color(0.55f, 0.34f, 0.18f, 0.95f));
                UnityEventTools.AddPersistentListener(bLmg.onClick, shopUi.BuyLmgSupport);
                var bAtt = CreateClickButton("Btn_BuyGunsmith", "SUPPRESSOR+4X ($300)", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(0, -95), new Vector2(400, 72), new Color(0.42f, 0.28f, 0.52f, 0.95f));
                UnityEventTools.AddPersistentListener(bAtt.onClick, shopUi.BuySuppressorAndScope);
                var bClose = CreateClickButton("Btn_CloseShop", "CLOSE", shopPanel, new Vector2(0.5f, 0.5f), new Vector2(0, -195), new Vector2(220, 68), new Color(0.66f, 0.22f, 0.18f, 0.95f));
                UnityEventTools.AddPersistentListener(bClose.onClick, shopUi.ToggleShop);
                shopPanel.gameObject.SetActive(false);
            }
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return rt;
        }

        public static Button CreateClickButton(string name, string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.gameObject.AddComponent<Image>().color = bgColor;
            rt.gameObject.AddComponent<CanvasGroup>();
            var custom = rt.gameObject.AddComponent<CustomizableHudElement>();
            SetString(custom, "controlId", name);

            var btn = rt.gameObject.AddComponent<Button>();
            CreateTmpLabel("Label", label, rt, new Vector2(0.5f, 0.5f), Vector2.zero, size, 22);
            return btn;
        }

        public static PointerHoldButton CreateHoldButton(string name, string label, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.gameObject.AddComponent<Image>().color = bgColor;
            rt.gameObject.AddComponent<CanvasGroup>();
            var custom = rt.gameObject.AddComponent<CustomizableHudElement>();
            SetString(custom, "controlId", name);

            var hold = rt.gameObject.AddComponent<PointerHoldButton>();
            CreateTmpLabel("Label", label, rt, new Vector2(0.5f, 0.5f), Vector2.zero, size, 26);
            return hold;
        }

        public static TMP_Text CreateTmpLabel(string name, string text, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            return tmp;
        }

        private static Slider CreateBarSlider(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor)
        {
            var rt = CreateRect(name, parent, anchor, anchor, pos, size);
            rt.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.12f, 0.78f);
            var fill = CreateRect("Fill", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = fillColor;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            return slider;
        }

        public static void SetRef(Object target, string propName, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null) prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string propName, string value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(propName);
            if (prop != null) prop.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
