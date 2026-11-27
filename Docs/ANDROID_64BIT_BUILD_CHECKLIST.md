# Android 64-bit (ARM64-v8a / API 26+) Build Checklist & Roadmap

## 1. Exact Unity Player & Build Settings Checklist

> Tip: In Unity Editor, run **`Yemen Tactical → 1. Apply Android 64-bit (ARM64, API 26+, IL2CPP) Settings`** to apply almost all settings below automatically.

### Build Settings (`File → Build Settings`)
- [ ] Platform: **Android**
- [ ] Texture Compression: **ASTC**
- [ ] Build App Bundle (`.aab`): **Checked** for Google Play | **Unchecked** for `.apk` QA sideloading
- [ ] Create `symbols.zip`: **Public** (for IL2CPP crash symbolication on Google Play Console)

### Player Settings → Android
- [ ] **Company / Product / Package Name:** `com.yementactical.moataza`
- [ ] **Scripting Backend:** `IL2CPP`
- [ ] **Target Architectures:** `ARM64` Checked, `ARMv7` **Unchecked**
- [ ] **Minimum API Level:** `Android 8.0 'Oreo' (API level 26)`
- [ ] **Target API Level:** `Automatic (highest installed)` — API 34/35+
- [ ] **Color Space:** `Linear`
- [ ] **Auto Graphics API:** Unchecked → Order: **1. Vulkan**, **2. OpenGL ES 3**
- [ ] **Orientation:** Auto Rotation (Landscape Left + Landscape Right only)
- [ ] **Optimized Frame Pacing:** Checked
- [ ] **Render Outside Safe Area:** Checked
- [ ] **Strip Engine Code:** Checked | Managed Stripping Level: `Low`
- [ ] **Keystore:** Custom release keystore configured (never commit `.keystore` to Git)

### URP & Mobile Optimization
- [ ] Enable **SRP Batcher** on all 4 URP Pipeline Assets (`Low`, `Medium`, `High`, `Ultra`)
- [ ] Environment textures: **ASTC 6x6** (`1024px`), Normal maps: **ASTC 4x4**
- [ ] Bake static city lighting with Progressive GPU Lightmapper (`Subtractive` / `Shadowmask`)
- [ ] Bake **Occlusion Culling** and **NavMesh** per city map
- [ ] Configure 3-tier **LOD Groups** on buildings, props, vehicles, and characters
- [ ] Package Shibam, Aden, and Taiz maps via **Unity Addressables + Google Play Asset Delivery (PAD)** to stay under the 200 MB base AAB limit

---

## 2. Step-by-Step Development Roadmap (MVP → Full Release)

| Phase | Milestone | Scope & Acceptance Criteria |
| :--- | :--- | :--- |
| **Phase 0** *(Weeks 1–2)* | Foundation & Android CI | Project initialized, ARM64 IL2CPP test APK installed & verified on Android 8.0+ phone, RTL UI & SaveSystem wired. |
| **Phase 1 — MVP** *(Weeks 3–8)* | **Old Sana'a Playable MVP** | 1 Old Sana'a district + Bab al-Yaman plaza, FPS/TPS player, customizable HUD + Gyro, AR + Pistol + **Yemeni Jambiya**, Tactical AI + Cover, Survival Wave Mode + Training Ground. Target: steady 30 FPS (Low) / 60 FPS (Mid). |
| **Phase 2** *(Weeks 9–14)* | Full Arsenal, Vehicles & Weather | Snipers, SMGs, Shotguns, LMGs, RPG-7, Frag/Smoke/Flashbangs, Gunsmith 3D Armory, 4x4 Pickup & LAV vehicles, Sunset / Sandstorm / Night+NVG presets. |
| **Phase 3** *(Weeks 15–22)* | Multi-City Expansion | Modular art kits & Addressables packs for **Shibam Hadhramaut**, **Aden (Crater & Port)**, and **Taiz (Al-Qahirah)**. |
| **Phase 4** *(Weeks 23–28)* | Campaign, Audio & Retention | 12 Campaign missions, alley reverb zones, surface footsteps, Oud/Orchestral adaptive soundtrack, Arabic/English localization polish, Ranks & Daily Missions. |
| **Phase 5** *(Weeks 29–34)* | Online TDM & Launch | Netcode for GameObjects Skirmish/TDM with offline AI backfill, 30-min thermal soak tests, Google Play Internal Testing → Production `.aab` release. |
