using AlMithaq.Core.Logic;

namespace AlMithaq.Features.PrayerTimes.Services;

public sealed class LocationTimeZoneUnavailableException() : InvalidOperationException(
    "تعذر تحديد المنطقة الزمنية لهذا الموقع. اتصل بالإنترنت وأعد تحديد الموقع، أو اختر المنطقة من إعدادات مواقيت الصلاة.");

public static class LocationTimeZones
{
    private const string Key = "location.zone.v1";
    private static readonly Lazy<CountryZones> Metadata = new(() =>
    {
        using var stream = typeof(LocationTimeZones).Assembly.GetManifestResourceStream("AlMithaq.CountryZones")
            ?? throw new InvalidDataException("Missing country time zones.");
        return JsonSerializer.Deserialize<CountryZones>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidDataException("Invalid country time zones.");
    });
    private static readonly object MetadataGate=new();
    private static string _metadataVersion="";
    private static CountryZones? _currentMetadata;
    public static CountryZones Catalog
    {
        get
        {
            var source=PrayerZoneRules.Source;
            lock(MetadataGate)
            {
                if(_currentMetadata is not null && _metadataVersion==source.VersionId) return _currentMetadata;
                _currentMetadata=source.ZoneLocations is { Count: > 0 } locations
                    ? new CountryZones(locations.GroupBy(p=>p.CountryCode).ToDictionary(g=>g.Key,g=>g.Select(p=>p.ZoneId).Distinct().ToArray()),
                        source.CanonicalIdMap.Where(p=>p.Key!=p.Value).ToDictionary(p=>p.Key,p=>p.Value))
                    : Metadata.Value;
                _metadataVersion=source.VersionId; return _currentMetadata;
            }
        }
    }

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    public static string[] Options(string country) => Catalog.ForCountry(country);
    public static PrayerZone? TryZone(Location location)
    {
        try
        {
            var saved = JsonSerializer.Deserialize<LocationZone>(Preferences.Get(Key, "null"));
            if (saved?.Matches(location.Latitude, location.Longitude) == true)
                return Catalog.Zone(saved.ZoneId);
        }
        catch (JsonException) { }
        // Migration is safe offline only when the stored country has a single zone and this is the exact saved point.
        if (location.Latitude != Preferences.Get("location.latitude", double.NaN)
            || location.Longitude != Preferences.Get("location.longitude", double.NaN)) return null;
        var country = Preferences.Get("location.country", "");
        var id = Catalog.SingleZone(country);
        if (id is null) return null;
        Save(location, country, id);
        return Catalog.Zone(id);
    }
    public static void Save(Location location, string country, string id)
    {
        if (Catalog.Zone(id) is null || !Catalog.Allows(country, id)) throw new LocationTimeZoneUnavailableException();
        Preferences.Set(Key, JsonSerializer.Serialize(new LocationZone(location.Latitude, location.Longitude, country, id)));
    }
    public static string CountryForResolvedLocation(Location location, string detectedCountry, string zone)
    {
        if (detectedCountry.Length > 0) return detectedCountry;
        if (location.Latitude == Preferences.Get("location.latitude", double.NaN)
            && location.Longitude == Preferences.Get("location.longitude", double.NaN)
            && TryZone(location) is { } cached && Catalog.Canonical(cached.Id) == Catalog.Canonical(zone))
        {
            var savedCountry = Preferences.Get("location.country", "");
            if (savedCountry.Length > 0 && Catalog.Allows(savedCountry, zone)) return savedCountry;
        }
        return Catalog.CountryForZone(zone);
    }
    public static Task<string?> ResolveAsync(Location location, string country, string? nativeId, CancellationToken token)
        => ResolveAsync(location, country, nativeId, token, Http);

    internal static async Task<string?> ResolveAsync(Location location, string country, string? nativeId, CancellationToken token, HttpClient client)
    {
        token.ThrowIfCancellationRequested();
        if (nativeId is not null && Catalog.Zone(nativeId) is not null && Catalog.Allows(country, nativeId)) return nativeId;
        if (TryZone(location) is { } cached && Catalog.Allows(country, cached.Id)) return cached.Id;
        if (Catalog.SingleZone(country) is { } single) return Catalog.Zone(single)?.Id;
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(8));
        for (var attempt = 0; attempt < 2; attempt++)
        {
            try { return await new LocationZoneClient(client, Catalog).ResolveAsync(location.Latitude, location.Longitude, country, budget.Token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (OperationCanceledException) { return null; }
            catch (Exception ex) when (ex is InvalidDataException or JsonException or KeyNotFoundException)
            { System.Diagnostics.Debug.WriteLine(ex); return null; }
            catch (Exception ex) when (LocationFailure.IsConnectionError(ex))
            {
                System.Diagnostics.Debug.WriteLine(ex);
                if (attempt != 0 || budget.IsCancellationRequested) return null;
                // One short retry inside this user/lifecycle request; no persistent retry loop.
                try { await Task.Delay(200, budget.Token); }
                catch (OperationCanceledException) when (!token.IsCancellationRequested) { return null; }
            }
        }
        return null;
    }
}
