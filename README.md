# Yemen Tactical Operations (Moataza) — 3D Mobile Tactical Action War Game

لعبة أكشن وحرب تكتيكية ثلاثية الأبعاد واقعية عالية الوضوح لأجهزة **Android 64-bit (ARM64-v8a)** بنظام **Android 8.0 (API 26)+** مبنية بمحرك **Unity URP**.

---

## المميزات الرئيسية | Key Features

- **4 مدن يمنية واقعية (Realistic 3D Yemeni Cities):**
  1. **صنعاء القديمة (Old Sana'a):** البيوت البرجية الطينية والحجرية، الزخارف الجصية البيضاء، القمريات الملونة، الأزقة الضيقة، وساحة باب اليمن.
  2. **شبام حضرموت (Shibam Hadhramaut):** ناطحات السحاب الطينية الكثيفة والممرات الصحراوية المفتوحة.
  3. **عدن (Aden — Crater & Port):** الميناء الساحلي، الجبال البركانية، وأحياء كريتر الحضرية.
  4. **تعز (Taiz — Al-Qahirah):** المرتفعات الجبلية، الطرق المتعرجة، والإطلالات التاريخية.
- **منظور مزدوج وتحكم محمول متقدم:** تبديل سلس بين **FPS / TPS**، واجهة لمسية قابلة لإعادة التحجيم والترتيب (`CustomizableHudElement`)، إطلاق تلقائي أو يدوي، انحناء (Crouch)، انبطاح (Prone)، استراق نظر يمين/يسار (Peek/Lean)، تصويب بالجيروسكوب (Gyroscope)، ودعم يد التحكم Bluetooth.
- **ترسانة متنوعة ونظام Gunsmith:** بنادق هجومية، قناصات، رشاشات خفيفة، شوزن، LMG، مسدسات، قاذف **RPG**، قنابل، حقيبة إسعاف، وسلاح **الجنبية اليمنية** التراثي للقتال القريب.
- **ذكاء اصطناعي تكتيكي:** آلة حالات (FSM) + NavMesh + نظام سواتر (`CoverRegistry`) + التطويق الجانبي والتفاعل مع صوت الرصاص والانفجارات.
- **مركبات قابلة للقيادة:** سيارات دفع رباعي تكتيكية (`4x4`) ومدرعات خفيفة عبر `TacticalVehicleController`.
- **أداء عالٍ لأندرويد 64-bit:** إعدادات رسوميات `Low / Medium / High / Ultra`، تبديل `30 / 60 FPS`، ضغط نسيج `ASTC`، ومجمع كائنات `LightweightObjectPool`.
- **تعريب كامل RTL + إنجليزية LTR:** عبر `LocalizationManager` و `HudAndRtlController`.

---

## التشغيل السريع في Unity | Quick Start in Unity Editor

1. ثبّت **Unity Hub** ونسخة **Unity 2022.3 LTS** (مثل `2022.3.42f1` أو **Unity 6**) مع إضافة **Android Build Support (Android SDK, NDK, OpenJDK)**.
2. افتح هذا المجلد (`moataza`) عبر Unity Hub وانتظر تحميل حزم `Packages/manifest.json`.
3. من الشريط العلوي في Unity، اضغط بالترتيب على قائمة **`Yemen Tactical`**:
   - **`1. Apply Android 64-bit (ARM64, API 26+, IL2CPP) Settings`** — يضبط تلقائياً جميع إعدادات أندرويد 64-بت.
   - **`2. Generate Starter Arsenal, Gunsmith & Campaign Assets`** — ينشئ ملفات ScriptableObjects للأسلحة (بما فيها الجنبية وRPG)، الإضافات، ومهام المدن الأربع.
   - **`3. Build Playable Old Sana'a MVP Blockout Scene`** — يبني مشهد صنعاء القديمة المبدئي مع اللاعب ونقاط السواتر والطقس.
4. افتح نافذة `AI → Navigation` وقم بـ **Bake** للـ NavMesh، ثم اضغط **Play** للتجربة الفورية أو صدّر ملف `.apk`/`.aab`.

---

## التوثيق | Documentation
- [وثيقة تصميم اللعبة الكاملة — GDD](Docs/GDD.md)
- [قائمة إعدادات بناء Android 64-bit وخارطة الطريق](Docs/ANDROID_64BIT_BUILD_CHECKLIST.md)
