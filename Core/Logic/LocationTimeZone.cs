using System.Globalization;
using System.Text.Json;

namespace AlMithaq.Core.Logic;

public sealed record LocationZone(double Latitude, double Longitude, string Country, string ZoneId)
{
    public bool Matches(double latitude, double longitude) => Latitude == latitude && Longitude == longitude;
}
public sealed record CountryZones(Dictionary<string, string[]> Countries, Dictionary<string, string> Aliases)
{
    public string Canonical(string id)
    {
        for (var depth = 0; depth < 10 && Aliases.TryGetValue(id, out var target); depth++) id = target;
        return id;
    }
    public PrayerZone? Zone(string id)
    {
        if (TryZone(id) is { } direct) return direct;
        var canonical=Canonical(id);
        if (TryZone(canonical) is { } current) return current;
        foreach (var alias in Aliases.Keys.Where(key=>Canonical(key)==canonical))
            if (TryZone(alias) is { } legacy) return legacy;
        return null;
    }
    public string[] ForCountry(string country) => Countries.GetValueOrDefault(country.ToUpperInvariant(), [])
        .Select(id=>Zone(id)?.Id).OfType<string>().Distinct().Order().ToArray();
    public string? SingleZone(string country)
    {
        var zones = ForCountry(country).Select(Canonical).Distinct().ToArray();
        return zones.Length == 1 ? zones[0] : null;
    }
    public string CountryForZone(string id)
    {
        var matches = Countries.Where(pair => pair.Value.Any(z => Canonical(z) == Canonical(id))).Select(pair => pair.Key).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : "";
    }
    public bool Allows(string country, string id) => country.Length == 0 || !Countries.ContainsKey(country.ToUpperInvariant()) || ForCountry(country).Any(z => Canonical(z) == Canonical(id));
    public static PrayerZone? TryZone(string id) => PrayerZoneRules.Find(id);

}

public sealed class LocationZoneClient(HttpClient http, CountryZones catalog)
{
    public async Task<string> ResolveAsync(double latitude, double longitude, string country, CancellationToken token)
    {
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180)
            throw new ArgumentOutOfRangeException(nameof(latitude));
        var url = string.Create(CultureInfo.InvariantCulture, $"https://timeapi.io/api/TimeZone/coordinate?latitude={latitude:R}&longitude={longitude:R}");
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(token);
        using var buffer = new MemoryStream(); var chunk = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(chunk, token)) != 0)
        {
            if (buffer.Length + read > 65536) throw new InvalidDataException("Time zone response too large.");
            buffer.Write(chunk, 0, read);
        }
        using var json = JsonDocument.Parse(buffer.ToArray());
        var id = json.RootElement.GetProperty("timeZone").GetString() ?? "";
        if (id.Length > 128 || catalog.Zone(id) is null || !catalog.Allows(country, id))
            throw new InvalidDataException("Time zone does not match the selected country or is unsupported by this device.");
        // Only the IANA ID is used; the server's current offset and clock are deliberately ignored.
        return catalog.Zone(id)!.Id;
    }
}
