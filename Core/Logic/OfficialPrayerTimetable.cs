using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace AlMithaq.Core.Logic;

public sealed class OfficialTimetableUnavailableException(string message) : InvalidOperationException(message);

public sealed record OfficialPrayerDay(string CityId, DateOnly Date, int[] Minutes)
{
    public bool IsValid => Minutes is { Length: 6 } && Minutes.All(m => m is >= 0 and < 1440)
        && Minutes.Zip(Minutes.Skip(1)).All(p => p.First < p.Second);

    public IReadOnlyList<PrayerMoment> ToLocalTimes(PrayerZone localZone)
    {
        if (!IsValid) throw new InvalidDataException("Invalid official prayer day.");
        var egyptZone = PrayerZoneRules.Find("Africa/Cairo")!;
        var names = new[] { "الفجر", "الشروق", "الظهر", "العصر", "المغرب", "العشاء" };
        return Minutes.Select((minute, i) => new PrayerMoment(names[i], localZone.FromUtc(egyptZone.ToUtc(Date.ToDateTime(TimeOnly.MinValue).AddMinutes(minute))), i != 1)).ToArray();
    }
}

public sealed record OfficialPrayerMonth(string CityId, int Year, int Month, DateTimeOffset RetrievedAt,
    OfficialPrayerDay[] Days)
{
    public bool IsValid => Year is >= 2000 and <= 2100 && Month is >= 1 and <= 12
        && Days is not null && Days.Length == DateTime.DaysInMonth(Year, Month)
        && Days.All(d => d is not null && d.CityId == CityId && d.Date.Year == Year && d.Date.Month == Month && d.IsValid)
        && Days.Select(d => d.Date.Day).Order().SequenceEqual(Enumerable.Range(1, Days.Length));
}

public static class OfficialPrayerTableParser
{
    public const string SourceUrl = "https://www.esa.gov.eg/monthlymwaket.aspx";
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);
    private static MatchCollection Matches(string text, string pattern) => Regex.Matches(text, pattern,
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeout);
    private static string Text(string html) => WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", "", RegexOptions.None, MatchTimeout)).Trim();
    public static string NormalizeCity(string city) => Regex.Replace(ArabicSearch.Normalize(city), @"\s+", "");

    public static Dictionary<string, string> FormFields(string html)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match tag in Matches(html, "<input\\b[^>]*>"))
        {
            var attributes = Matches(tag.Value, "([\\w$]+)\\s*=\\s*\"([^\"]*)\"")
                .Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => WebUtility.HtmlDecode(m.Groups[2].Value), StringComparer.OrdinalIgnoreCase);
            if (attributes.TryGetValue("name", out var name) && name.StartsWith("__", StringComparison.Ordinal)
                && attributes.TryGetValue("value", out var value)) result[name] = value;
        }
        if (!result.ContainsKey("__VIEWSTATE") || !result.ContainsKey("__EVENTVALIDATION"))
            throw new InvalidDataException("ESA form changed or was not returned.");
        return result;
    }

    public static string CityFormValue(string html, EgyptPrayerCity city)
    {
        foreach (Match option in Matches(html, "<option\\b[^>]*value=\"([^\"]+)\"[^>]*>"))
        {
            var value = WebUtility.HtmlDecode(option.Groups[1].Value);
            if (NormalizeCity(value) == NormalizeCity(city.SourceName)) return value;
        }
        throw new InvalidDataException("Selected city is not available from ESA.");
    }

    public static OfficialPrayerMonth Parse(string html, EgyptPrayerCity city, int year, int month)
    {
        if (html.Length > 4_000_000) throw new InvalidDataException("ESA response is too large.");
        var days = new List<OfficialPrayerDay>();
        foreach (Match row in Matches(html, "<tr\\b[^>]*>(.*?)</tr>"))
        {
            var cells = Matches(row.Groups[1].Value, "<td\\b[^>]*>(.*?)</td>")
                .Cast<Match>().Select(m => Text(m.Groups[1].Value)).ToArray();
            if (cells.Length != 9 || NormalizeCity(cells[0]) != NormalizeCity(city.SourceName)) continue;
            if (!DateOnly.TryParseExact(cells[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date.Year != year || date.Month != month) throw new InvalidDataException("ESA returned a different year or month.");
            var minutes = cells.Skip(3).Select(ParseMinute).ToArray();
            var day = new OfficialPrayerDay(city.Id, date, minutes);
            if (!day.IsValid) throw new InvalidDataException("Invalid prayer sequence from ESA.");
            days.Add(day);
        }
        var result = new OfficialPrayerMonth(city.Id, year, month, DateTimeOffset.UtcNow, days.OrderBy(d => d.Date).ToArray());
        if (!result.IsValid) throw new InvalidDataException("ESA did not return the complete requested month.");
        return result;
    }

    public const string DailySourceUrl = "https://www.esa.gov.eg/praytimes.aspx";
    public static OfficialPrayerDay ParseDaily(string html, EgyptPrayerCity city, DateOnly requested)
    {
        if (html.Length > 4_000_000) throw new InvalidDataException("ESA response is too large.");
        var days = new List<OfficialPrayerDay>();
        foreach (Match row in Matches(html, "<tr\\b[^>]*>(.*?)</tr>"))
        {
            var cells = Matches(row.Groups[1].Value, "<td\\b[^>]*>(.*?)</td>")
                .Cast<Match>().Select(m => Text(m.Groups[1].Value)).ToArray();
            if (cells.Length != 9 || NormalizeCity(cells[0]) != NormalizeCity(city.SourceName)) continue;
            if (!DateOnly.TryParseExact(cells[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                || date != requested) throw new InvalidDataException("ESA returned a different calendar date.");
            var day = new OfficialPrayerDay(city.Id, date, cells.Skip(3).Select(ParseMinute).ToArray());
            if (!day.IsValid) throw new InvalidDataException("Invalid ESA daily sequence.");
            days.Add(day);
        }
        if (days.Count != 1) throw new InvalidDataException("ESA did not return exactly one selected city/day.");
        return days[0];
    }

    private static int ParseMinute(string text)
    {
        var match = Regex.Match(text, @"^(\d{1,2}):(\d{1,2})\s*([صم])$", RegexOptions.CultureInvariant, MatchTimeout);
        if (!match.Success) throw new InvalidDataException("Unknown ESA time format.");
        var hour = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var minute = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        if (hour is < 1 or > 12 || minute is < 0 or > 59) throw new InvalidDataException("Invalid ESA clock value.");
        return (hour % 12 + (match.Groups[3].Value == "م" ? 12 : 0)) * 60 + minute;
    }
}
