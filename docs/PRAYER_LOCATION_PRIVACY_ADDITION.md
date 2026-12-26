# Privacy-policy addition before the next store release

## العربية

عندما تختار تحديد الموقع، يستخدم الميثاق الإحداثيات لحساب مواقيت الصلاة واتجاه القبلة. لتحديد المنطقة الزمنية لموقع جديد، قد تُرسل الإحداثيات عبر اتصال HTTPS إلى خدمة TimeAPI.io. يُحفظ معرّف المنطقة الزمنية مع الموقع على جهازك، ثم تُستخدم قواعد IANA الحديثة المحفوظة مع التطبيق للتوقيت المحلي والتوقيت الصيفي، دون طلب يومي لتحديد المنطقة. قد يجلب التطبيق تحديثًا صغيرًا لقواعد التوقيت من NodaTime.org؛ هذا الطلب لا يتضمن إحداثياتك. لا تتطلب هذه العملية تتبع موقعك في الخلفية. يُستخدم اسم المدينة المختارة لجلب جداول الهيئة المصرية؛ ولا يرسل طلب جدول الهيئة إحداثيات GPS.

## English

When you choose to determine your location, AlMithaq uses the coordinates to calculate prayer times and the Qibla direction. To identify the time zone of a new location, the coordinates may be sent over HTTPS to TimeAPI.io. The time-zone identifier and location are saved on your device. The app then uses modern IANA time-zone and daylight-saving rules saved with the app, without a daily time-zone lookup. It may retrieve a small time-zone rules update from NodaTime.org; that request does not include your coordinates. This does not require background location tracking. Requests for Egyptian Survey Authority prayer tables use the selected city name and do not include GPS coordinates.

## Before publishing

Add this paragraph to the published location/privacy section and review the stores' data-safety/privacy answers against the actual third-party service terms. Do not claim that coordinates always remain on-device. This file does not update the public policy automatically. Existing microphone/local-recording disclosures remain necessary and unchanged.

Service FAQ: https://timeapi.io/home/faqs (currently free, no guaranteed SLA assumed).
IANA metadata: https://github.com/eggert/tz/blob/main/zone.tab and backward. Only the small country/zone/alias metadata is packaged; no geographic boundary geometry.
