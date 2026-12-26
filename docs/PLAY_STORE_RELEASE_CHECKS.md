# تحذيرات Google Play الواجب مراجعتها قبل الإصدار القادم

سُجّلت بطلب المستخدم يوم 2026-12-10 من لقطة Play Console للإصدار **18 (1.1.14)**. هذه ملاحظات لفحص الإصدار القادم، وليست إصلاحات منفذة أو تأكيدًا بزوال التحذيرات. تُراجع حالة Play Console والسياسات السارية وقت تجهيز الإصدار.

## 1. DEX code optimization is below our threshold

- يظهر كـ **1 issue needs attention**.
- الفئة المحددة في الصورة: **Obfuscation (0%)**.
- النص يذكر أن انخفاض أي فئة عن **25%** قد يؤثر في الظهور وإمكانات النشر.
- الموعد الظاهر: **Feb 2027** (فبراير 2027؛ لا يوجد يوم محدد في الصورة).
- قبل الإصدار القادم: فحص إعدادات R8 وقواعد الحفظ الفعلية ونتيجة DEX في نسخة Release/AAB، وتحديد سبب نسبة 0% قبل تعديل القواعد. لا يكفي افتراض أن اختيار R8 في المشروع يعني تحقيق النسبة المطلوبة.
- الحفاظ على عمل MAUI وJNI والتسجيل والتلاوات والإشعارات والروابط عند أي تغيير في التحسين أو الإبهام، والتحقق من ملف المتجر الناتج نفسه.

## 2. Edge-to-edge may not display for all users

- يظهر كإجراء موصى به ضمن **2 actions recommended**.
- الصورة تشير إلى عرض edge-to-edge على Android 15 للتطبيقات المستهدفة SDK 35، وضرورة التعامل الصحيح مع insets.
- قبل الإصدار القادم: مراجعة الشريط العلوي والسفلي، مناطق القطع، لوحة المفاتيح، صفحات المصحف العادية والكاملة، النوافذ المنبثقة وشاشات النماذج.
- اختبار عدم تغطية النصوص والأزرار مع التنقل بالإيماءات والتنقل بثلاثة أزرار، وبالمظهرين الفاتح والداكن، وعلى Android 15/16 مع عدم كسر API 30.
- تقييم تكامل MAUI/AndroidX الحالي قبل إضافة استدعاء جديد أو تغيير SDK؛ لا تُطبق حلول Kotlin/Java من الرسالة حرفيًا دون فحص التطبيق.

## 3. Your app uses deprecated APIs or parameters for edge-to-edge

الاستدعاءات المحددة في الصورة:

- `android.view.Window.setStatusBarColor`
- `android.view.Window.setNavigationBarColor`

مواضع البداية التي يعرضها Play Console:

- `com.google.android.material.bottomsheet.BottomSheetDialog.onCreate`
- `com.google.android.material.internal.EdgeToEdgeUtils.applyEdgeToEdge`

قبل الإصدار القادم: تحديد المكتبة/المسار الذي يضم هذه الاستدعاءات في الحزمة النهائية. الأسماء المعروضة تشير إلى Material Components؛ لا يُفترض أنها كلها من كود التطبيق مباشرة. تقييم الإصلاح المتوافق أو تحديث الاعتمادية عند الحاجة، ثم إعادة فحص واجهات bottom sheets وألوان الأشرطة وinsets.

## شرط إتمام فحص الإصدار القادم

تسجيل نتيجة معالجة كل بند أو سبب بقائه، والتحقق من AAB النهائي ونتائج Play Console بعد رفعه. لا يُعلن أن التحذيرات أُصلحت اعتمادًا على نجاح البناء أو المحاكي وحدهما. لا تغييرات تشغيلية مطلوبة ضمن طلب تسجيل هذه الملاحظات فقط.

## نتيجة مراجعة الحزمة 19 (1.1.15) — 2026-12-13

- تم فحص AAB المبني من أحدث المصدر. حجم DEX غير المضغوط: **11,675,240 بايت**. ما زالت قواعد SDK 36.1.69 المستخدمة تتضمن `-dontobfuscate` في `proguard_xamarin.cfg`. لا توجد معالجة لهذا الإعداد بواسطة خاصية `AndroidR8ObfuscationMode` في ملفات targets لهذا SDK؛ وجود الخاصية في المشروع وحده لم يزل القاعدة. ملف mapping يحتوي على 11,966 فئة و24 إعادة تسمية، وهذا لا يثبت نسبة التغطية المطلوبة لدى Play. **تحذير الإبهام غير محلول في هذا الإصدار**. لم يتم تحديث SDK أو حزم المشروع أو تغيير قواعد JNI كجزء من تجهيز الحزمة.
- تم التحقق بـ `javap` من استدعائي `setStatusBarColor` و`setNavigationBarColor` داخل `com.google.android.material.internal.EdgeToEdgeUtils` في الاعتمادية الحالية `Xamarin.Google.Android.Material 1.12.0.5`. **لا ندّعي زوال تحذير الاستدعاءات القديمة**؛ يلزم مسار تحديث متوافق للمكتبة أو SDK ثم اختبار وإعادة فحص Play.
- تم تشغيل الحزمة نفسها على API 30 وAPI 36، وجارٍ حفظ نتائج الواجهات وinsets والمظهرين والتنقل في `E:/Projects/_BuildArtifacts/AlMithaq/store-v19/qa`. نجاح الفحص البصري لا يعني اختفاء تحذير Play آليًا؛ القرار النهائي بعد رفع AAB.
- تم التحقق من دعم محاذاة 16KB لجميع المكتبات الأصلية (546 ملفًا)، والبنيتين arm64-v8a وx86_64، وصفحات المصحف الـ604، والأحاديث والأصول المرجعية كاملة. لا صلاحية موقع بالخلفية ولا خدمة ميكروفون أمامية جديدة.
- مرجع Microsoft لخاصية الإبهام: https://learn.microsoft.com/en-us/dotnet/android/building-apps/build-properties#androidr8obfuscationmode ؛ مرجع Play لمتطلبات الذاكرة وDEX: https://support.google.com/googleplay/android-developer/answer/18852573 .

## Release 20 (1.1.16) verification — 2026-12-13

- Supported isolated .NET Android 36.1.135 toolchain, R8 obfuscation executed: 193636 renamed members, 685 renamed classes; no SDK dontobfuscate. These are local evidence, not Google's coverage percentage. Play analysis after upload remains required.
- Material updated to 1.14.0.6 with aligned AndroidX dependencies. Deprecated bar-color paths are guarded below API 35; modern appearance/insets handling used on API 35+. Legacy compatibility calls may remain in DEX, so disappearance of Play recommendations is not guaranteed locally.
- XML/manifest AAPT keep rules preserved on incremental Release builds; all 80 required classes retained. Regression rebuild passed without relinking resources. Older unsupported toolchains fail explicitly.
- 12971 logic checks passed; all 604 Quran pages and reference data preserved, timezone binaries unchanged, all 554 native files 16KB aligned. Final unsigned SHA256: f4d567052d9c89ffd7ea0b8476a426318a8318719e2f13aa375faea7aa89a52a.
- Final exact-payload API30 install/open and 24 wake/lifecycle checks passed, including true idle with 15-second timeout. Microphone permission prompt and native recording/playback smoke passed; physical voice audibility not tested. Temporary test plan removed and original microphone permission restored.
- API36 light/dark reader, home, search/keyboard and modal screenshots inspected. Full lifecycle/three-button validation incomplete because emulator process repeatedly exited. One boot-time focus-dispatch ANR observed; subsequent cold launch succeeded. Do not describe API36 as fully passed. User explicitly requested closing this emulator investigation and preparing the release.
- Future bundles must repeat these checks and inspect Play Console findings; no permanent guarantee against future warnings or device-specific issues.

## Physical phone follow-up — 2026-12-14

- User connected Samsung SM-A165F via USB. Device properties report Android 17/API37 (not API36); original navigation mode is three buttons, 1080x2340.
- Installed store app18 uses a different Google Play signing certificate. Preserved it and all its data; built a separate Release preview20 (`com.companyname.almithaq.homedesign`, label `الميثاق — فحص 20`) from current unchanged source. Core source hashes match store20. Preview identity/install time and original-app preservation recorded in store-v20/qa/physical-phone/preview-installed.json. Original store20 signed deliverable unchanged.
- Inspected real-device light/dark home and Mushaf, immersive reading, reading settings, search with keyboard/clear icons, downloads and playback sheets. No status/navigation-bar overlap observed in these screenshots. Two home/reader/resume round trips passed. Gesture mode not tested; no full-device or all-feature guarantee.
- Actual idle test after changing reader to Abu Bakr al-Shatri PASSED: 40 seconds untouched, original screen timeout30000ms, USB stay-awake0; screen still awake. No timeout/stay-awake setting changes made.
- Under the user's current Samsung theme, store18 icon is solid white, while preview20 shows a clear open Quran inside a mihrab in white on themed blue background. No theme changes needed.
- Play Console screenshot supplied by user shows DEX/deprecated-call warnings no longer listed for20, but generic edge-to-edge recommendation remains. This physical verification does not guarantee removal of that recommendation.
- QA scripts initially tapped an offscreen card behind the bottom navigation; fixed the test visibility limit and repeated transitions successfully. Do not report those script errors as app defects or user interference.
- Physical microphone audibility, notifications and all application sections were not exercised in this UI-focused check. One Samsung SPEG EXIT_SELF record observed; no crash/ANR exit observed in queried preview exit-info.

## Pending Android screen-lock streaming fix — 2026-12-15

- User reports version20(1.1.16), Saud al-Shuraim/Al-Muminun23 streamed online stops4–5 minutes after manual screen lock.
- Found Android MediaElement foreground service explicitly disabled and native ExoPlayer wake mode unset. Enabled the official playback FGS; configure native network wake mode on handler/source initialization (locks managed/released by ExoPlayer). Added Android-only notification metadata with chapter/reader. iOS playback code unchanged.
- Toolkit opt-in auto-added system-only MEDIA_CONTENT_CONTROL; excluded it with an Android manifest merge rule. Final permission set matches accepted release20. Existing FGS_MEDIA_PLAYBACK and WAKE_LOCK retained.
- Latest test build passed, native16K554files and Quran604pages/reference assets verified unchanged, R8 active and80requiredXML/manifestclasses retained. Test unsignedSHA9b5a15dc0264d8626ec0d5a770e605da8f2eaa7e4628d5fb0896b3cde9073893; QA under store-v20/qa-lock-audio.
- Runtime/long-lock test NOT YET RUN: user said emulator would be available shortly, but has not confirmed readiness. No installation or emulator UI interaction after that instruction. Do not claim fixed on-device or upload this local same-version20 test AAB. Original signed store20 deliverable remains unchanged; a future store release needs a new version code after runtime acceptance.

## Android screen-lock streaming verification — 2026-12-15

- User confirmed emulator availability; installed latest current-source exact-payload test build on Pixel5/API30. AAB SHA256 ade976e7c38d3d7545797bba5c83faea8171284e90ac18645805a5f62a7c0963; installed version20/1.1.16, lastUpdateTime2026-12-15 19:25:40. Original signed store20 deliverable unchanged.
- Added bounded local native-error diagnostics (last error only, no upload), and surfaced native playback error code. Complete canonical Shuraim23 MP3 decode passed; this does not prove all streaming networks stable.
- Two actual screen-lock online Saud al-Shuraim/Al-Muminun23 tests PASSED:720seconds normal,720seconds with Android battery saver enabled. Native positions advanced719887ms/719367ms; native playback state3 and foreground service maintained at every60second sample; screenAsleep throughout. AudioTrack active evidence collected. This is native-state evidence, not a claim of human listening verification.
- Native ExoPlayer CPU/Wi-Fi locks observed during playback and confirmed released on pause and stop. Battery saver restored to original off state. QA: store-v20/qa-lock-audio/locked-stream, locked-stream-power-saver, lock-release-results.json.
- User phone OPPO Reno8 Pro with ordinary Power saving mode enabled. Exact ColorOS/device failure has NOT been reproduced or retested on physical phone; emulator success does not establish sole cause or all-device guarantee. Do not attribute solely to phone settings.
- User instruction: keep this fix for the NEXT store release; do NOT prepare/upload/publish a new release now. Current same-version20 local build is test-only. No signing, version bump, delivery-package cleanup, or upload performed. Future store package must use a new version code and repeat release checks.

## Local prayer/location/size verification — 2026-12-20 (not a store release)

- Current-source test AAB20/1.1.16 SHA256 `2f6fe385bb214727b4cd09cf48fe6bbd851703267afd97c1f690544d17329216`, 117282295bytes. Original signed store20 archive retained unchanged. A future upload needs a new version code and fresh store checks; no upload performed.
- GeoTimeZone boundary payload removed deliberately. Replaced by coordinate lookup only when needed and modern NodaTime/IANA2026f rules (132773byte bundled rule data). Old verifiers asserting unchanged GeoTimeZone binaries are obsolete for this redesign.
- 278 official/location/rule checks,2494 prior prayer checks,192 core checks passed;3 live source calls passed. API30 real .NET comparison confirmed old OS Cairo summer+2 vs new shared rules+3.
- Exact package installed 2026-12-20 16:28:52; cold launch,3 keyboard/city cycles,officialDabaa refresh,Qiyam clocks,network off/on,Quranreturn and visible five tabs passed. GPS and network restored. No AndroidRuntime crash in queried final log.
- 604 Quran pages and hadith preserved;554 native ELF files16KB aligned;no background-location permission. Same arm64/ar/API30 delivery estimate115221683→89267705bytes;do not generalize one device estimate to all phones.
- Android UI/scheduling and source checks are local evidence, not disappearance of Play recommendations. iOS native build/runtime not tested on Windows. Before future store release update the public privacy text using docs/PRAYER_LOCATION_PRIVACY_ADDITION.md; repeat release checks and validate Play results.

## Release21 (1.1.17) preparation — 2026-12-26

- Removed the seasonal preview settings, preview compile property, and date override. The final linked Release assembly contains neither the test UI title nor the seasonal.preview key; real annual seasonal logic remains.
- AAB validated by bundletool: 120807795 bytes unsigned. Both arm64-v8a and x86_64 preserved. Device-specific download estimate for ARM64/ar/API36/density420: 92602745 bytes (88.31 MiB); not a universal Play download size.
- 604 Quran pages, 61 compressed groups and reference assets match source. Hadith data and compact modern time-zone rules remain embedded; GeoTimeZone boundary payload absent. All 554 native ELF files passed 16KB alignment checks. No background location or microphone foreground-service permission.
- R8 mapping proves execution: 685 renamed classes,193632 renamed members; dontobfuscate absent;81 required XML/manifest classes retained. This is not Google's coverage percentage or proof that Play warnings disappear.
- Installed exact AAB payload (debug signing for QA only) on API30. Version21/1.1.17, lastUpdateTime2026-12-26 17:27:10; Home/settings/return opened. Countdown visible and preview settings absent in inspected screenshots. No Android15/16 runtime retest during this packaging; generic edge-to-edge recommendation previously remained on Play20 and may remain. Existing insets/Material implementations were not changed for21.
- User confirmed privacy location addition was not yet published; supplied bilingual text in outputs/Privacy-Location-Addition.txt. Publishing this addition remains pending user confirmation. Do not claim coordinates always stay on-device.
- Original upload-key signing and final signed-payload verification remain the final release step. No upload/publication performed.
### Release21 signed result

- Original upload certificate BC31673844D6753AD472EC1A7296C3DCEB9FA088806B70297150CE0ED51AD905 verified. Signed deliverable outputs/AlMithaq-1.1.17-v21.aab:121043946bytes, SHA2564e3a87297113c7a2650cd8d5f0270546cbbd265453c4a01bfb86c27ab494311a.
- Signed AAB validated; every non-META-INF entry is byte-identical to the tested unsigned bundle. Signing did not change the app payload. No upload/publication performed. Native symbol/Play recommendations require Play Console evaluation; no promise of warning-free future bundles.