using Batoulapps.Adhan;
using AlMithaq.Core.Logic;

namespace AlMithaq.Features.PrayerTimes.Services;

public static class PrayerSettings
{
    public static IReadOnlyList<PrayerMethodDefinition> Methods => PrayerCalculationMethods.All;
    public static int MethodIndex
    {
        get => PrayerCalculationMethods.ResolveIndex(Preferences.Get("prayer.method.id", ""), Preferences.Get("prayer.method", 0));
        set
        {
            var index = Math.Clamp(value, 0, Methods.Count - 1);
            Preferences.Set("prayer.method", index);
            Preferences.Set("prayer.method.id", Methods[index].Id);
        }
    }
    public static CalculationMethod Method => Methods[MethodIndex].Method;
    public static PrayerMethodVariant Variant => Methods[MethodIndex].Variant;
    public static bool UseOfficialEgypt { get => Preferences.Get("prayer.egypt.official", true); set => Preferences.Set("prayer.egypt.official", value); }
    public static string OfficialCityId { get => Preferences.Get("prayer.egypt.city", ""); set => Preferences.Set("prayer.egypt.city", value); }
    public static bool CanUseOfficialEgypt(Location location)
    {
        if (!EgyptPrayerCities.IsEgyptLocation(location.Latitude, location.Longitude)) return false;
        var country = Preferences.Get("location.country", "");
        if (country.Length > 0) return country.Equals("EG", StringComparison.OrdinalIgnoreCase);
        return EgyptPrayerCities.Find(OfficialCityId) is not null || EgyptPrayerCities.IsEgyptZone(PrayerService.Zone(location));
    }
    public static EgyptPrayerCity? OfficialCity(Location location)
    {
        if (Method != CalculationMethod.EGYPTIAN || !UseOfficialEgypt || !CanUseOfficialEgypt(location)) return null;
        return EgyptPrayerCities.Find(OfficialCityId) ?? EgyptPrayerCities.Nearest(location.Latitude, location.Longitude);
    }
    public static readonly (string Name, HighLatitudeRule Rule)[] HighLatitudeRules =
    [ ("منتصف الليل", HighLatitudeRule.MIDDLE_OF_THE_NIGHT), ("سُبع الليل", HighLatitudeRule.SEVENTH_OF_THE_NIGHT),
      ("نسبة زاوية الشفق", HighLatitudeRule.TWILIGHT_ANGLE) ];
    public static int HighLatitudeIndex
    {
        get => Math.Clamp(Preferences.Get("prayer.high-latitude", 0), 0, HighLatitudeRules.Length - 1);
        set => Preferences.Set("prayer.high-latitude", Math.Clamp(value, 0, HighLatitudeRules.Length - 1));
    }
    public static HighLatitudeRule HighLatitude => HighLatitudeRules[HighLatitudeIndex].Rule;
    public static Madhab Madhab => Preferences.Get("prayer.hanafi", false) ? Madhab.HANAFI : Madhab.SHAFI;
    public static int Adjustment => Math.Clamp(Preferences.Get("prayer.adjustment", 0), -30, 30);
    public static bool RamadanIsha => Preferences.Get("prayer.ramadan", false);
}

public sealed class PrayerService : IPrayerService
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(double, double), TimeZoneInfo> Zones = new();

    public static TimeZoneInfo Zone(Location location) => Zones.GetOrAdd((location.Latitude, location.Longitude), point =>
        TimeZoneInfo.FindSystemTimeZoneById(GeoTimeZone.TimeZoneLookup.GetTimeZone(point.Item1, point.Item2).Result));
    public static DateTime Now(Location location) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone(location));

    public static int MethodIndexFor(Location location) =>
        PrayerSettings.Method == CalculationMethod.EGYPTIAN && !PrayerSettings.CanUseOfficialEgypt(location)
            ? PrayerCalculationMethods.ResolveIndex("mwl", 2) : PrayerSettings.MethodIndex;
    public static string SourceDescription(Location location) => PrayerSettings.OfficialCity(location) is { } city
        ? $"جدول الهيئة الرسمي — {city.Name}" : $"حساب GPS — {PrayerSettings.Methods[MethodIndexFor(location)].Name}";
    public static string SettingsKey => $"{PrayerSettings.MethodIndex}:{PrayerSettings.Variant}:{PrayerSettings.Madhab}:{PrayerSettings.Adjustment}:{PrayerSettings.RamadanIsha}:{PrayerSettings.HighLatitude}:{PrayerSettings.UseOfficialEgypt}:{PrayerSettings.OfficialCityId}:{Preferences.Get("location.country", "")}:{TimeZoneInfo.Local.Id}:{EgyptOfficialTimetable.Revision}";
    public static async Task PrepareAsync(Location location, DateTime date, int days = 2, CancellationToken token = default, bool force = false)
    {
        if (PrayerSettings.OfficialCity(location) is not { } city) return;
        var dates = Enumerable.Range(0, days).Select(d => date.Date.AddDays(d));
        if (date.Year == DateTime.Today.Year && date.Month == DateTime.Today.Month)
            dates = dates.Append(DateTime.Today.AddMonths(1));
        foreach (var month in dates.DistinctBy(d => (d.Year, d.Month)))
        {
            try { await EgyptOfficialTimetable.EnsureMonthAsync(city, month, token, force); }
            catch (OfficialTimetableUnavailableException) { /* GetDay exposes missing dates; known days remain usable for alarms. */ }
        }
    }
    public IReadOnlyList<AlMithaq.Core.Logic.PrayerMoment> GetDay(Location location, DateTime date)
    {
        if (PrayerSettings.OfficialCity(location) is { } city)
            return (EgyptOfficialTimetable.GetDay(city, date) ?? throw EgyptOfficialTimetable.Missing(city, date)).ToLocalTimes(Zone(location));
        var method = PrayerSettings.Methods[MethodIndexFor(location)];
        return AlMithaq.Core.Logic.PrayerCalculator.Calculate(location.Latitude, location.Longitude, date, Zone(location),
            method.Method, PrayerSettings.Madhab, PrayerSettings.Adjustment, PrayerSettings.RamadanIsha && HijriDateText.IsRamadanEvening(date),
            method.Variant, PrayerSettings.HighLatitude);
    }
    public async Task<PrayerInfo> GetNextPrayer(Location location)
    {
        var now = Now(location);
        await PrepareAsync(location, now);
        now = Now(location);
        var prayer = GetDay(location, now.Date).FirstOrDefault(p => p.IsPrayer && p.Time > now)
            ?? GetDay(location, now.Date.AddDays(1)).First(p => p.IsPrayer);
        return new PrayerInfo { Name = prayer.Name, Time = prayer.Time };
    }
}
