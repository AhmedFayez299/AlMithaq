using AlMithaq.Features.PrayerTimes.Services;
namespace AlMithaq.Shared.Controls;
public static class LocationZonePrompt
{
    private static string CityName(string id) => id switch
    {
        "Africa/Cairo" => "القاهرة", "Asia/Riyadh" => "الرياض", "Asia/Dubai" => "دبي",
        "America/New_York" => "نيويورك — التوقيت الشرقي", "America/Chicago" => "شيكاغو — التوقيت الأوسط",
        "America/Denver" => "دنفر — توقيت الجبال", "America/Los_Angeles" => "لوس أنجلوس — توقيت المحيط الهادئ",
        "America/Phoenix" => "فينيكس — أريزونا", "America/Anchorage" => "أنكوراج — ألاسكا", "Pacific/Honolulu" => "هونولولو — هاواي",
        "America/Toronto" => "تورونتو", "America/Vancouver" => "فانكوفر", "America/Winnipeg" => "وينيبيغ",
        "Europe/London" => "لندن", "Europe/Moscow" => "موسكو", "Europe/Paris" => "باريس",
        "Australia/Sydney" => "سيدني", "Australia/Perth" => "بيرث", "Australia/Adelaide" => "أديلايد",
        "Australia/Brisbane" => "بريزبن", "Australia/Melbourne" => "ملبورن", "Australia/Darwin" => "داروين",
        "Pacific/Auckland" => "أوكلاند", "Pacific/Chatham" => "جزر تشاتام",
        _ => id.Split('/').Last().Replace('_',' ')
    };
    public static async Task<string?> ChooseAsync(ContentPage page, string country, string[] options)
    {
        var main=new[] { "America/New_York", "America/Chicago", "America/Denver", "America/Los_Angeles" };
        var ordered=options.OrderBy(id => Array.IndexOf(main,id) is var i && i>=0 ? i : main.Length).ThenBy(CityName).ToArray();
        var selected=await PopupSheet.ShowAsync(page,"اختر مدينة بتوقيت منطقتك",ordered.Select(CityName).ToArray(),selection:true);
        return selected is { } index ? ordered[index] : null;
    }
    public static async Task SelectSavedAsync(ContentPage page)
    {
        if (new LocationService().Saved() is not { } saved) return;
        var country = Preferences.Get("location.country", "");
        var options = LocationTimeZones.Options(country);
        if (options.Length == 0)
        { await PopupSheet.AlertAsync(page,"المنطقة الزمنية","أعد تحديد موقعك مع اتصال الإنترنت للتعرف على البلد والمنطقة الزمنية.","حسنًا"); return; }
        var selected = await ChooseAsync(page,country,options);
        if (selected is null) return;
        LocationTimeZones.Save(saved.Location,country,selected); AdhanCoordinator.Refresh();
    }
}
