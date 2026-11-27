# دليل البناء السحابي لتطبيق Android 64-bit عبر GitHub Actions

يمكنك بناء وتصدير ملف **`.apk`** (للتثبيت المباشر على هاتفك) أو **`.aab`** (للنشر على Google Play) بعمارية **64-bit ARM64-v8a** وتوافق كامل مع **Android 8.0 (API 26)+** عبر GitHub Actions مجاناً بالكامل دون الحاجة لتثبيت Unity على جهازك!

---

## الخطوة 1: استخراج رخصة Unity المجانية (مرة واحدة فقط — 3 دقائق)
1. افتح تبويب **Actions** في مستودعك:
   `https://github.com/zydealwajee712-dev/moataza/actions`
2. اختر من القائمة اليسرى: **`Unity Free License Activation (.alf Generator)`** واضغط **Run workflow**.
3. بعد دقيقة واحدة، حمّل الملف الناتج من **Artifacts** (`Unity_v2022.3.42f1.alf`).
4. افتح موقع Unity الرسمي لتفعيل الرخصة الشخصية المجانية:
   https://license.unity3d.com/manual
   وسجّل بحساب Unity مجاني، ثم ارفع ملف `.alf` واختر **Unity Personal Edition** لتحميل ملف الترخيص **`Unity_v2022.3.42f1.ulf`**.
5. افتح ملف `.ulf` بأي محرر نصوص (Notepad) وانسخ محتواه بالكامل.
6. في مستودعك على GitHub اذهب إلى:
   **`Settings → Secrets and variables → Actions → New repository secret`**
   وأضف سرّاً باسم:
   - **`UNITY_LICENSE`** ← الصق بداخله محتوى ملف `.ulf` كاملاً.

*(اختياري للنشر الموقّع على Google Play: أضف أيضاً `ANDROID_KEYSTORE_BASE64` و `ANDROID_KEYSTORE_PASS` و `ANDROID_KEYALIAS_NAME` و `ANDROID_KEYALIAS_PASS`).*

---

## الخطوة 2: بناء وتحميل اللعبة (APK / AAB 64-bit)
1. من تبويب **Actions** اختر:
   **`Build Android 64-bit APK/AAB (ARM64-v8a | Android 8.0+ API 26+)`**
2. اضغط **Run workflow** واختر:
   - **`apk`** للتثبيت المباشر على أي هاتف Android 8.0+ (64-bit).
   - **`aab`** للنشر الرسمي على Google Play.
3. سيقوم الـ Workflow تلقائياً بـ:
   - تشغيل `AndroidBuildAutomation.BuildFromCi()` التي تولّد جميع أصول URP (Low/Medium/High/Ultra)، والأسلحة الثمانية (بما فيها RPG والجنبية اليمنية)، ومجسمات الأعداء والمركبة 4x4، ومشاهد المدن الأربع (**صنعاء القديمة، شبام، عدن، تعز**) + **ساحة التدريب** + **القائمة الرئيسية**، وعمل **Bake للـ NavMesh** وربط كامل أزرار اللمس.
   - التصدير بـ **IL2CPP + ARM64-v8a + API 26+ + Vulkan/OpenGL ES 3 + ASTC**.
4. بعد اكتمال البناء، حمّل اللعبة من قسم **Artifacts** (`YemenTactical-Android-ARM64-API26-apk`) وثبّتها على هاتفك!
