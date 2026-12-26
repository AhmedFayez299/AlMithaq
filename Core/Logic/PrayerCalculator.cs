using Batoulapps.Adhan;
using Batoulapps.Adhan.Internal;

namespace AlMithaq.Core.Logic;

public sealed record PrayerMoment(string Name, DateTime Time, bool IsPrayer = true);

public sealed class SolarPrayerTimesUnavailableException() : InvalidOperationException(
    "تغيب بعض العلامات الشمسية في هذا الموقع والتاريخ. راجع مواقيت الجهة المحلية المعتمدة.");

public static class PrayerCalculator
{
    public static IReadOnlyList<PrayerMoment> Calculate(double latitude, double longitude, DateTime date,
        PrayerZone zone, CalculationMethod method, Madhab madhab, int adjustmentMinutes = 0, bool ramadanIsha = false,
        PrayerMethodVariant variant = PrayerMethodVariant.Standard, HighLatitudeRule? highLatitudeRule = null)
    {
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180)
            throw new ArgumentOutOfRangeException(nameof(latitude));
        var parameters = PrayerCalculationMethods.CreateParameters(method, madhab, ramadanIsha, variant, highLatitudeRule);
        var times = new PrayerTimes(new Coordinates(latitude, longitude), new DateComponents(date.Year, date.Month, date.Day), parameters);
        DateTime Local(DateTime utc) => zone.FromUtc(utc).AddMinutes(adjustmentMinutes);
        if (times.Fajr == default || times.Sunrise == default || times.Dhuhr == default || times.Asr == default || times.Maghrib == default || times.Isha == default)
        {
            // Diagnose only a calculation already known to have failed. A high latitude or
            // a generic engine error alone does not prove the absence of solar events.
            var solar = new SolarTime(DateTime.SpecifyKind(date.Date, DateTimeKind.Utc), new Coordinates(latitude, longitude));
            if (!double.IsFinite(solar.Sunrise) || !double.IsFinite(solar.Sunset))
                throw new SolarPrayerTimesUnavailableException();
            throw new InvalidOperationException("تعذّر حساب المواقيت. راجع إعدادات الموقع وطريقة الحساب.");
        }
        return [new("الفجر", Local(times.Fajr)), new("الشروق", Local(times.Sunrise), false), new("الظهر", Local(times.Dhuhr)),
            new("العصر", Local(times.Asr)), new("المغرب", Local(times.Maghrib)), new("العشاء", Local(times.Isha))];
    }

    public static PrayerMoment Next(double latitude, double longitude, DateTime now, PrayerZone zone,
        CalculationMethod method, Madhab madhab, int adjustmentMinutes = 0, bool ramadanIsha = false,
        PrayerMethodVariant variant = PrayerMethodVariant.Standard, HighLatitudeRule? highLatitudeRule = null)
    {
        // Calculate tomorrow independently; adding 24 hours to today's fajr is not correct.
        return Calculate(latitude, longitude, now.Date, zone, method, madhab, adjustmentMinutes, ramadanIsha, variant, highLatitudeRule)
            .Where(p => p.IsPrayer && p.Time > now).FirstOrDefault()
            ?? Calculate(latitude, longitude, now.Date.AddDays(1), zone, method, madhab, adjustmentMinutes, ramadanIsha, variant, highLatitudeRule).First();
    }
}
