# Yemen Tactical Operations (Moataza) — 3D Mobile Tactical Action War Game

لعبة أكشن وحرب تكتيكية ثلاثية الأبعاد واقعية عالية الوضوح لأجهزة **Android 64-bit (ARM64-v8a)** بنظام **Android 8.0 (API 26)+** مبنية بمحرك **Unity URP**.

---

## المميزات الرئيسية والإبداعات التكتيكية | Key & Creative Features

- **4 مدن يمنية واقعية (Realistic 3D Yemeni Cities):**
  1. **صنعاء القديمة (Old Sana'a):** البيوت البرجية الطينية والحجرية، الزخارف الجصية البيضاء، القمريات الملونة، الأزقة الضيقة، وساحة باب اليمن.
  2. **شبام حضرموت (Shibam Hadhramaut):** ناطحات السحاب الطينية الكثيفة والممرات الصحراوية المفتوحة.
  3. **عدن (Aden — Crater & Port):** الميناء الساحلي، الجبال البركانية، وأحياء كريتر الحضرية.
  4. **تعز (Taiz — Al-Qahirah):** المرتفعات الجبلية، الطرق المتعرجة، والإطلالات التاريخية.
- **سواتر ونوافذ قمرية قابلة للتدمير (`DestructibleCoverObject`):** تحطّم زجاج القمرية والسواتر الطينية تحت النيران مع إلغاء نقاط السواتر تلقائياً للذكاء الاصطناعي.
- **طائرة الاستطلاع التكتيكية (`TacticalReconDrone` + `ReconTagSystem`):** كشف ووسم الأعداء فوق سطوح المدن وفي العواصف الرملية.
- **رؤية ليلية حقيقية لـ URP Mobile (`NightVisionMobile.shader` + `NightVisionRenderFeature`):** فوسفور أخضر وأبيض عالي الأداء للقتال الليلي.
- **منظور مزدوج وتحكم محمول متقدم:** تبديل سلس بين **FPS / TPS**، واجهة لمسية قابلة لإعادة التحجيم والترتيب (`CustomizableHudElement`)، إطلاق تلقائي أو يدوي، انحناء، انبطاح، استراق نظر يمين/يسار، تصويب بالجيروسكوب، ويد تحكم Bluetooth، مع اهتزازات أصلية لأندرويد 8.0+ (`MobileHapticsAndCombatFeedback`).
- **ترسانة متنوعة ونظام Gunsmith:** بنادق هجومية، قناصات، SMG، شوزن، LMG، مسدسات، قاذف **RPG**، قنابل، حقيبة إسعاف، وسلاح **الجنبية اليمنية** التراثي للقتال القريب.
- **أطوار اللعب الكاملة:** طور القصة والمهام (`CampaignMissionManager`)، طور البقاء والموجات (`SurvivalWaveManager`)، اشتباك الفرق TDM (`TeamDeathmatchManager`)، ساحة التدريب التفاعلية (`TrainingGroundRange`)، ونظام الدعم التكتيكي (`TacticalSupportSystem`).
- **أداء عالٍ لأندرويد 64-bit:** إعدادات رسوميات `Low / Medium / High / Ultra`، تبديل `30 / 60 FPS`، ضغط نسيج `ASTC`، ومجمع كائنات `LightweightObjectPool`.
- **تعريب كامل RTL + إنجليزية LTR:** عبر `LocalizationManager` و `HudAndRtlController`.

---

## التشغيل السريع في Unity | Quick Start in Unity Editor

1. ثبّت **Unity Hub** ونسخة **Unity 2022.3 LTS** (مثل `2022.3.42f1` أو **Unity 6**) مع إضافة **Android Build Support (Android SDK, NDK, OpenJDK)**.
2. افتح هذا المجلد (`moataza`) عبر Unity Hub وانتظر تحميل حزم `Packages/manifest.json`.
3. من الشريط العلوي في Unity، اضغط بالترتيب على قائمة **`Yemen Tactical`**:
   - **`1. Apply Android 64-bit (ARM64, API 26+, IL2CPP) Settings`** — يضبط تلقائياً جميع إعدادات أندرويد 64-بت.
   - **`2. Generate Starter Arsenal, Gunsmith, Enemy Prefab & NVG Material`** — ينشئ جميع الأسلحة (بما فيها الجنبية وRPG)، الإضافات، مهام المدن الأربع، Prefab العدو، ومادة الرؤية الليلية.
   - **`3. Build All 4 Yemeni City Blockouts + Training Ground`** — يبني مشاهد المدن اليمنية الأربع + ساحة التدريب جاهزة للاختبار.
   - **`4. Build Main Menu & Gunsmith Armory Scene + Sync Build Settings`** — يبني مشهد القائمة الرئيسية ومنصة الـ Gunsmith ثلاثية الأبعاد ويضيف جميع المشاهد تلقائياً إلى Build Settings.
4. افتح نافذة `AI → Navigation` وقم بـ **Bake** للـ NavMesh، ثم صدّر مباشرة عبر **`Yemen Tactical → Build → Build Android 64-bit APK (ARM64)`** أو **`AAB (Google Play)`**.

---

## التوثيق | Documentation
- [وثيقة تصميم اللعبة الكاملة — GDD](Docs/GDD.md)
- [قائمة إعدادات بناء Android 64-bit وخارطة الطريق](Docs/ANDROID_64BIT_BUILD_CHECKLIST.md)
