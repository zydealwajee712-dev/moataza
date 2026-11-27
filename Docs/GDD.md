# Game Design Document (GDD) — Yemen Tactical Operations

## 1. Visual Identity & Yemeni Environments
| City Map | Architectural Identity | Gameplay Focus | Vehicles |
| :--- | :--- | :--- | :--- |
| **Old Sana'a** *(صنعاء القديمة)* | Multi-story mudbrick & stone tower houses, white gypsum (*Qadad*) trim, *Qamariya* stained-glass windows, Bab al-Yaman plaza, narrow souq alleys. | Vertical CQB, rooftop overwatch, alley echo acoustics. | Infantry only |
| **Shibam Hadhramaut** *(شبام حضرموت)* | Dense 5–8 story sun-baked mudbrick skyscrapers bordered by open desert wadi corridors. | Close inner-city ambush vs. long-range desert flanking. | 4x4 Tactical Pickup |
| **Aden** *(عدن - كريتر والميناء)* | Coastal shipping port, containers, volcanic basalt cliffs, dense Crater urban bowl. | Multi-lane conquest, port CQB, cliff sniping. | 4x4 Pickup & LAV |
| **Taiz** *(تعز - قلعة القاهرة)* | Steep terraced mountain roads, historic overlooks commanding the city. | Uphill tactical push, convoy ambush, sniper ridges. | 4x4 Pickup & LAV |

### Dynamic Time-of-Day & Weather Presets (`WeatherTimeOfDayController`)
1. **Bright Daylight:** Crisp directional sun + baked shadowmask + warm atmospheric depth.
2. **Sunset:** Low-angle golden directional light, warm orange fog.
3. **Sandstorm:** Dense `ExponentialSquared` desert fog, blowing sand particles, louder ambient wind, reduced AI sight range (`SetWeatherVisionMultiplier`).
4. **Night Combat + NVG:** Cool moonlight baked lightmap + toggleable Night Vision URP Renderer Feature (`AndroidGraphicsManager.SetNightVision`).

---

## 2. Warrior Character, Arsenal & Gunsmith
- **Warrior Identity:** Modern tactical vest/helmet/comms blended with Yemeni heritage accents (woven patterns, terrain-matched camos: Sana'a Terracotta, Hadhramaut Sand, Aden Basalt, Taiz Highland).
- **4-Slot Tactical Loadout (`WeaponLoadoutManager`):**
  - **Slot 0 (Primary):** Assault Rifles, Sniper Rifles, SMGs, Shotguns, LMGs.
  - **Slot 1 (Secondary):** Tactical Pistols.
  - **Slot 2 (Heavy):** RPG-7 physical rocket launcher (`ExplosiveProjectile`).
  - **Slot 3 (Melee):** Combat Knife & signature **Traditional Yemeni Jambiya**.
  - **Tactical Gear:** Frag, Smoke, Flashbang grenades, and Medkits (`PlayerHealth.TryUseMedkit`).
- **Gunsmith (`WeaponAttachmentSO`):** Optic/Scope, Muzzle/Suppressor, Extended Magazine, Underbarrel Grip, and Camo Skins modifying recoil, spread, ADS FOV, magazine size, and acoustic noise radius.

---

## 3. Game Modes & Progression
1. **Campaign / Story Mode (`CampaignMissionManager`):** Secure Zone, Defend VIP/Supply, Stealth Sniping, Full-Scale Assault across all 4 Yemeni cities.
2. **Survival / Wave Mode (`SurvivalWaveManager`):** Escalating waves + in-match salvage credits to buy ammo/upgrades between rounds.
3. **Team Deathmatch / Skirmish:** Squad battles supporting offline smart AI bots + Netcode for GameObjects online multiplayer.
4. **Training Ground:** Open shooting range to test weapons, attachments, HUD layout, and gyro sensitivity.
5. **Progression (`SaveSystem`):** 50 Military Ranks, XP, Tactical Currency, Daily Missions, Achievements, Offline JSON Save + Cloud Save ready.

---

## 4. Creative Tactical Differentiators
- **Destructible Yemeni Architecture (`DestructibleCoverObject`):** *Qamariya* stained-glass windows shatter audibly (alerting nearby squads) while mudbrick parapets and souq crates break under RPG/LMG fire, dynamically disabling linked `CoverPoint`s so AI bots abandon compromised cover.
- **Micro-Recon Drone ("Desert Falcon" — `TacticalReconDrone` + `ReconTagSystem`):** Deployable scouting quadcopter to survey Old Sana'a rooftops, Shibam alleys, and sandstorm-obscured dunes while auto-tagging hostiles.
- **Single-Pass Mobile NVG Shader (`NightVisionMobile.shader` + `NightVisionRenderFeature`):** Phosphor Green & White Phosphor night combat amplification optimized for Android 8.0+ ARM64 GPUs.
- **Streak-Based Tactical Support (`TacticalSupportSystem`):** UAV Recon Sweep (3 kills), Smoke Curtain Barrage (5 kills), and Tactical Supply/Armor Drop (7 kills).
- **Native Android 8.0+ Haptics (`MobileHapticsAndCombatFeedback`):** Uses `android.os.VibrationEffect.createOneShot` for crisp weapon-class feedback.

---

## 5. Architecture & Assembly Map
- `Game.Core`: Interfaces (`IDamageable`, `IInteractable`), `CombatNoiseBus`, `LightweightObjectPool`, `SaveSystem`, `LocalizationManager`.
- `Game.Input`: `PlayerInputHub` (Touch + Gyro + Bluetooth Gamepad + Auto-Fire), `CustomizableHudElement`, `VirtualJoystick`, `TouchLookPad`.
- `Game.Player`: `TacticalPlayerController` (Stand/Crouch/Prone/Peek/Footsteps), `CameraPerspectiveController` (FPS/TPS + wall collision), `PlayerHealth`.
- `Game.Weapons`: `WeaponDataSO`, `WeaponAttachmentSO`, `ModularWeaponController`, `ExplosiveProjectile`, `WeaponLoadoutManager`.
- `Game.AI`: `CoverSystem` (`CoverPoint`, `CoverRegistry`), `TacticalEnemyAI` (FSM + NavMesh + Hearing + Squad Alerts).
- `Game.Vehicles`: `TacticalVehicleController` (4x4 WheelCollider + Enter/Exit).
- `Game.Graphics`: `AndroidGraphicsManager` (Low/Med/High/Ultra + 30/60 FPS + NVG), `WeatherTimeOfDayController`.
- `Game.Audio`: `SpatialCombatAudioManager` (Surface footsteps + Adaptive Oud/Orchestral soundtrack).
- `Game.Modes`: `SurvivalWaveManager`, `CampaignMissionManager`.
- `Game.UI`: `HudAndRtlController` (Safe Area + HUD Editor + Arabic RTL mirroring).
