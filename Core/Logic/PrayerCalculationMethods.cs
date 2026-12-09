using Batoulapps.Adhan;

namespace AlMithaq.Core.Logic;

public enum PrayerMethodVariant { Standard, Turkey, France, Russia }

public sealed record PrayerMethodDefinition(string Id, string Name, CalculationMethod Method,
    PrayerMethodVariant Variant = PrayerMethodVariant.Standard);

public static class PrayerCalculationMethods
{
    // Append only: versions already in use stored the first nine choices by index.
    public static IReadOnlyList<PrayerMethodDefinition> All { get; } = Array.AsReadOnly(new[]
    {
        new PrayerMethodDefinition("egyptian", "الهيئة المصرية العامة للمساحة", CalculationMethod.EGYPTIAN),
        new("umm-al-qura", "أم القرى — السعودية", CalculationMethod.UMM_AL_QURA),
        new("mwl", "رابطة العالم الإسلامي", CalculationMethod.MUSLIM_WORLD_LEAGUE),
        new("karachi", "جامعة العلوم الإسلامية — كراتشي", CalculationMethod.KARACHI),
        new("dubai", "دبي — الإمارات", CalculationMethod.DUBAI),
        new("kuwait", "الكويت", CalculationMethod.KUWAIT),
        new("qatar", "قطر", CalculationMethod.QATAR),
        new("isna", "أمريكا الشمالية — ISNA", CalculationMethod.NORTH_AMERICA),
        new("singapore", "سنغافورة", CalculationMethod.SINGAPORE),
        new("moonsighting", "لجنة رؤية الهلال — Moonsighting", CalculationMethod.MOON_SIGHTING_COMMITTEE),
        new("turkey", "تركيا — ديانت (حساب فلكي)", CalculationMethod.OTHER, PrayerMethodVariant.Turkey),
        new("france", "مسلمو فرنسا — زاوية ١٢°", CalculationMethod.OTHER, PrayerMethodVariant.France),
        new("russia", "روسيا — زاويتا ١٦° و١٥°", CalculationMethod.OTHER, PrayerMethodVariant.Russia)
    });

    public static int ResolveIndex(string? id, int legacyIndex)
    {
        for (var i = 0; i < All.Count; i++) if (All[i].Id == id) return i;
        return Math.Clamp(legacyIndex, 0, All.Count - 1);
    }

    public static CalculationParameters CreateParameters(CalculationMethod method, Madhab madhab,
        bool ramadanIsha = false, PrayerMethodVariant variant = PrayerMethodVariant.Standard,
        HighLatitudeRule? highLatitudeRule = null)
    {
        var parameters = method.GetParameters();
        if (variant != PrayerMethodVariant.Standard && method != CalculationMethod.OTHER)
            throw new ArgumentException("A regional variant requires the OTHER base method.", nameof(variant));
        switch (variant)
        {
            case PrayerMethodVariant.Turkey:
                parameters = new CalculationParameters(18.0, 17.0, CalculationMethod.OTHER)
                    .withMethodAdjustments(new PrayerAdjustments(0, -7, 5, 4, 7, 0));
                break;
            case PrayerMethodVariant.France:
                parameters = new CalculationParameters(12.0, 12.0, CalculationMethod.OTHER);
                break;
            case PrayerMethodVariant.Russia:
                parameters = new CalculationParameters(16.0, 15.0, CalculationMethod.OTHER);
                break;
            case PrayerMethodVariant.Standard:
                if (method == CalculationMethod.OTHER)
                    throw new ArgumentException("Select a supported prayer calculation method.", nameof(method));
                if (method == CalculationMethod.EGYPTIAN)
                {
                    // Adhan 0.9.0 ships 20/18 despite documenting 19.5/17.5.
                    // ESA's published city tables use solar transit without Adhan's extra Dhuhr minute.
                    // Keep this override scoped to this method; never shift other methods globally.
                    parameters.FajrAngle = 19.5;
                    parameters.IshaAngle = 17.5;
                    parameters.MethodAdjustments.Dhuhr = 0;
                }
                break;
            default: throw new ArgumentOutOfRangeException(nameof(variant));
        }
        parameters.Madhab = madhab;
        if (highLatitudeRule is { } rule) parameters.HighLatitudeRule = rule;
        if (method == CalculationMethod.UMM_AL_QURA && ramadanIsha) parameters.IshaInterval += 30;
        return parameters;
    }
}
