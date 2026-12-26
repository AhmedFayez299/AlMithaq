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
    public static bool AutomaticMethod
    {
        get => Preferences.Get("prayer.method.auto", !Preferences.ContainsKey("prayer.method.id") && !Preferences.ContainsKey("prayer.method"));
        set => Preferences.Set("prayer.method.auto", value);
    }
    public static bool UseOfficialEgypt { get => Preferences.Get("prayer.egypt.official", true); set => Preferences.Set("prayer.egypt.official", value); }
    public static string OfficialCityId
    {
        get => Preferences.Get("prayer.egypt.city", "");
        set
        {
            Preferences.Set("prayer.egypt.city", value);
            OfficialCityHasCoordinates = true;
            Preferences.Set("prayer.egypt.latitude", Preferences.Get("location.latitude", double.NaN));
            Preferences.Set("prayer.egypt.longitude", Preferences.Get("location.longitude", double.NaN));
        }
    }
    public static bool OfficialCityHasCoordinates
    {
        get => Preferences.Get("prayer.egypt.city.coordinates", true);
        set => Preferences.Set("prayer.egypt.city.coordinates", value);
    }
    public static string PrayerLocationDescription(Location location, string actualLocation) =>
        !OfficialCityHasCoordinates && OfficialCity(location) is { } city ? city.Name : actualLocation;
    public static bool CanUseOfficialEgypt(Location location)
    {
        if (!EgyptPrayerCities.IsEgyptLocation(location.Latitude, location.Longitude)) return false;
        var country = Preferences.Get("location.country", "");
        if (country.Length > 0) return country.Equals("EG", StringComparison.OrdinalIgnoreCase);
        return LocationTimeZones.TryZone(location) is { } zone && EgyptPrayerCities.IsEgyptZone(zone);
    }
    public static EgyptPrayerCity? OfficialCity(Location location)
    {
        if ((!AutomaticMethod && Method != CalculationMethod.EGYPTIAN) || !UseOfficialEgypt || !CanUseOfficialEgypt(location)) return null;
        var chosen = EgyptPrayerCities.Find(OfficialCityId);
        var anchored = location.Latitude == Preferences.Get("prayer.egypt.latitude", double.NaN)
            && location.Longitude == Preferences.Get("prayer.egypt.longitude", double.NaN);
        return chosen is not null && (anchored || EgyptPrayerCities.DistanceKm(chosen,location.Latitude,location.Longitude) <= 25)
            ? chosen : EgyptPrayerCities.Nearby(location.Latitude, location.Longitude);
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
    public static PrayerZone Zone(Location location) => LocationTimeZones.TryZone(location) ?? throw new LocationTimeZoneUnavailableException();
    public static DateTime Now(Location location) => Zone(location).FromUtc(DateTime.UtcNow);

    public static int MethodIndexFor(Location location)
    {
        if (PrayerSettings.AutomaticMethod)
        {
            var id = Preferences.Get("location.country", "").ToUpperInvariant() switch
            {
                "EG" => "egyptian", "SA" => "umm-al-qura", "AE" => "dubai", "KW" => "kuwait", "QA" => "qatar",
                "PK" => "karachi", "US" or "CA" => "isna", "SG" => "singapore", _ => "mwl"
            };
            return PrayerCalculationMethods.ResolveIndex(id, 2);
        }
        return PrayerSettings.Method == CalculationMethod.EGYPTIAN && !PrayerSettings.CanUseOfficialEgypt(location)
            ? PrayerCalculationMethods.ResolveIndex("mwl", 2) : PrayerSettings.MethodIndex;
    }
    public static string SourceDescription(Location location, DateTime? date = null)
    {
        if (LocationTimeZones.TryZone(location) is null) return "المنطقة الزمنية غير محددة — أعد تحديد الموقع";
        var day = date ?? Now(location);
        if (PrayerSettings.OfficialCity(location) is { } city)
            return EgyptOfficialTimetable.GetDay(city, day) is not null ? $"جدول الهيئة الرسمي — {city.Name}" + (PrayerSettings.OfficialCityHasCoordinates ? "" : " · حدد موقعك لإتاحة الحساب عند غياب جدول يوم")
                : PrayerSettings.OfficialCityHasCoordinates
                    ? $"حساب بالإحداثيات مؤقتًا — جدول {city.Name} غير متاح لهذا اليوم"
                    : $"جدول {city.Name} غير محفوظ لهذا اليوم — اتصل بالإنترنت أو حدد موقعك لحساب المواقيت";
        return $"حساب بالإحداثيات — {PrayerSettings.Methods[MethodIndexFor(location)].Name}";
    }
    public static string SettingsKey => $"{PrayerSettings.AutomaticMethod}:{PrayerSettings.MethodIndex}:{Preferences.Get("location.zone.v1", "")}:{PrayerSettings.Variant}:{PrayerSettings.Madhab}:{PrayerSettings.Adjustment}:{PrayerSettings.RamadanIsha}:{PrayerSettings.HighLatitude}:{PrayerSettings.UseOfficialEgypt}:{PrayerSettings.OfficialCityId}:{Preferences.Get("location.country", "")}:{TimeZoneInfo.Local.Id}:{EgyptOfficialTimetable.Revision}:{PrayerZoneRules.VersionId}";
    public static async Task PrepareAsync(Location location, DateTime date, int days = 2, CancellationToken token = default, bool force = false)
    {
        if (PrayerSettings.OfficialCity(location) is not { } city) return;
        var today = DateOnly.FromDateTime(Now(location));
        var requested = OfficialPrayerRefresh.Targets(today).Concat(Enumerable.Range(0, Math.Clamp(days, 1, 62))
            .Select(d => DateOnly.FromDateTime(date).AddDays(d))).Distinct();
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(24));
        try { await EgyptOfficialTimetable.RefreshAsync(city, requested, budget.Token, force); }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { /* Keep every completed day; resume on next lifecycle/job. */ }
    }
    public IReadOnlyList<AlMithaq.Core.Logic.PrayerMoment> GetDay(Location location, DateTime date)
    {
        if (PrayerSettings.OfficialCity(location) is { } city)
        {
            if (EgyptOfficialTimetable.GetDay(city, date) is { } official) return official.ToLocalTimes(Zone(location));
            if (!PrayerSettings.OfficialCityHasCoordinates)
                throw new OfficialTimetableUnavailableException($"جدول {city.Name} ليوم {date:dd/MM/yyyy} غير محفوظ. اتصل بالإنترنت أو حدد موقعك لحساب المواقيت؛ لم تُستخدم إحداثيات مدينة أخرى.");
        }
        var method = PrayerSettings.Methods[MethodIndexFor(location)];
        return AlMithaq.Core.Logic.PrayerCalculator.Calculate(location.Latitude, location.Longitude, date, Zone(location),
            method.Method, PrayerSettings.Madhab, PrayerSettings.Adjustment, PrayerSettings.RamadanIsha && HijriDateText.IsRamadanEvening(date),
            method.Variant, PrayerSettings.HighLatitude);
    }
    public Task<PrayerInfo> GetNextPrayer(Location location)
    {
        var now = Now(location);
        var prayer = GetDay(location, now.Date).FirstOrDefault(p => p.IsPrayer && p.Time > now)
            ?? GetDay(location, now.Date.AddDays(1)).First(p => p.IsPrayer);
        return Task.FromResult(new PrayerInfo { Name = prayer.Name, Time = prayer.Time });
    }
}
