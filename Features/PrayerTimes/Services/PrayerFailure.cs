using AlMithaq.Core.Logic;

namespace AlMithaq.Features.PrayerTimes.Services;

// User-facing text only; no calculation fallback, network requests or new polling.
public sealed record PrayerFailure(string Title, string Hint, string Details)
{
    public static PrayerFailure From(Exception error) => error switch
    {
        SolarPrayerTimesUnavailableException => new("ظروف شمسية خاصة",
            "تغيب بعض العلامات الشمسية.\nراجع مواقيت الجهة المحلية المعتمدة.", error.Message),
        LocationTimeZoneUnavailableException => new("المنطقة الزمنية غير محددة",
            "أعد تحديد الموقع بالإنترنت\nأو اختر المنطقة من الإعدادات.", error.Message),
        OfficialTimetableUnavailableException => new("جدول المدينة غير متاح",
            "اتصل بالإنترنت لتحديث الجدول\nأو حدد موقعك من الإعدادات.", error.Message),
        _ => new("تعذّر حساب المواقيت",
            "راجع الموقع وطريقة الحساب\nمن إعدادات مواقيت الصلاة.",
            "تعذّر حساب المواقيت. راجع إعدادات الموقع وطريقة الحساب.")
    };
}
