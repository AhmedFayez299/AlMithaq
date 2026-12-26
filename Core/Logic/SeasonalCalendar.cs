using System.Globalization;
namespace AlMithaq.Core.Logic;

public enum AppSeason { None, Ramadan, Fitr, Adha, Mawlid }
public static class SeasonalCalendar
{
    // Same calendar used by the existing Eid reminders. No year-specific dates or downloads.
    public static AppSeason ForDate(DateTime localDate)
    {
        Calendar calendar = new UmAlQuraCalendar();
        if (localDate < calendar.MinSupportedDateTime || localDate > calendar.MaxSupportedDateTime)
            calendar = new HijriCalendar();
        if (localDate < calendar.MinSupportedDateTime || localDate > calendar.MaxSupportedDateTime) return AppSeason.None;
        return ForHijri(calendar.GetMonth(localDate), calendar.GetDayOfMonth(localDate));
    }
    public static AppSeason ForHijri(int month, int day) => (month, day) switch
    {
        (9, >= 1 and <= 30) => AppSeason.Ramadan,
        (10, >= 1 and <= 3) => AppSeason.Fitr,
        (12, >= 10 and <= 13) => AppSeason.Adha,
        (3, 12) => AppSeason.Mawlid,
        _ => AppSeason.None
    };
    public static string? Key(AppSeason season) => season == AppSeason.None ? null : season.ToString().ToLowerInvariant();
    public static string Title(AppSeason season) => season switch
    {
        AppSeason.Ramadan => "رمضان كريم", AppSeason.Fitr => "عيد فطر مبارك",
        AppSeason.Adha => "عيد أضحى مبارك", AppSeason.Mawlid => "اللهم صلِّ وسلِّم على نبينا محمد", _ => ""
    };
}
