using AlMithaq.Core.Logic;

namespace AlMithaq.Features.PrayerTimes.Services;

public sealed record DeviceLocation(Location Location, string Description, bool Cached);
public sealed class LocationService
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private sealed record Place(string Description, string Country, string? NativeZone);
    public DeviceLocation? Saved()
    {
        if (!Preferences.ContainsKey("location.latitude")) return null;
        return new(new Location(Preferences.Get("location.latitude", 0d), Preferences.Get("location.longitude", 0d)),
            Preferences.Get("location.description", "موقع محفوظ"), true);
    }
    public async Task SaveManualAsync(double latitude, double longitude, Func<string, string[], Task<string?>>? chooseZone = null)
    {
        if (!double.IsFinite(latitude) || !double.IsFinite(longitude) || Math.Abs(latitude) > 90 || Math.Abs(longitude) > 180)
            throw new ArgumentOutOfRangeException(nameof(latitude));
        await Gate.WaitAsync();
        try { await CommitAsync(new Location(latitude, longitude), "موقع محدد يدويًا", null, chooseZone, default); }
        finally { Gate.Release(); }
    }
    public async Task SelectOfficialCityAsync(EgyptPrayerCity city, Func<string, string[], Task<string?>>? chooseZone = null)
    {
        await Gate.WaitAsync();
        try
        {
            Location? point = city.Latitude is { } lat && city.Longitude is { } lon ? new Location(lat, lon) : null;
            var cacheKey = "location.official-city." + city.Id;
            if (point is null && Preferences.ContainsKey(cacheKey + ".latitude") && Preferences.ContainsKey(cacheKey + ".longitude"))
            {
                var a = Preferences.Get(cacheKey + ".latitude", double.NaN);
                var b = Preferences.Get(cacheKey + ".longitude", double.NaN);
                if (double.IsFinite(a) && double.IsFinite(b) && EgyptPrayerCities.IsEgyptLocation(a,b)) point = new Location(a,b);
            }
            if (point is null)
            {
                try { point = await FindOfficialCityPointAsync(city); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
                if (point is null)
                {
                    // The official table is identified by the authority's city ID, not geocoding.
                    // Keep the real saved GPS point intact for Qibla; never use it as this city's calculation fallback.
                    var saved = Saved();
                    if (saved is null || !PrayerSettings.CanUseOfficialEgypt(saved.Location))
                        throw new InvalidOperationException("حدد موقعك داخل مصر أولًا، ثم اختر جدول المدينة.");
                    var today = DateOnly.FromDateTime(PrayerService.Now(saved.Location));
                    using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(24));
                    try { await EgyptOfficialTimetable.RefreshAsync(city, [today, today.AddDays(1)], budget.Token); }
                    catch (OperationCanceledException) when (budget.IsCancellationRequested) { }
                    if (EgyptOfficialTimetable.GetDay(city, today.ToDateTime(TimeOnly.MinValue)) is null)
                        throw new InvalidOperationException($"تعذر جلب جدول {city.Name} والتحقق من إحداثياتها الآن. أعد المحاولة بالإنترنت؛ لم يتغير موقعك السابق.");
                    PrayerSettings.OfficialCityId = city.Id;
                    PrayerSettings.OfficialCityHasCoordinates = false;
                    PrayerRefreshCoordinator.LocationChanged(); AdhanCoordinator.RefreshCached();
                    return;
                }
            }
            await CommitAsync(point, city.Name, city, chooseZone, default);
            // Only a verified point reaches this branch; reuse it offline on future selections.
            Preferences.Set(cacheKey + ".latitude", point.Latitude);
            Preferences.Set(cacheKey + ".longitude", point.Longitude);
        }
        finally { Gate.Release(); }
    }
    private static async Task<Location?> FindOfficialCityPointAsync(EgyptPrayerCity city)
    {
        var query = city.Name + "، مصر";
        var expected = OfficialPrayerTableParser.NormalizeCity(city.Name);
#if ANDROID
        using var locale = Java.Util.Locale.ForLanguageTag("ar");
        using var geocoder = new global::Android.Locations.Geocoder(global::Android.App.Application.Context, locale);
        IList<global::Android.Locations.Address>? places;
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            // The native service may deliver a late callback after our timeout.
            // Let Java peer lifetime/GC release the listener; early Dispose invalidates that callback.
            var listener = new ArabicGeocodeListener();
            geocoder.GetFromLocationName(query, 5, listener);
            places = await listener.Result.Task.WaitAsync(TimeSpan.FromSeconds(8));
        }
        else
        {
#pragma warning disable CA1422
            places = await geocoder.GetFromLocationNameAsync(query, 5).WaitAsync(TimeSpan.FromSeconds(8));
#pragma warning restore CA1422
        }
        foreach (var place in places ?? [])
        {
            var address = string.Join(" ", new[] { place.FeatureName, place.Locality, place.SubLocality,
                place.SubAdminArea, place.AdminArea }.Concat(Enumerable.Range(0, Math.Max(0, place.MaxAddressLineIndex + 1)).Select(place.GetAddressLine)));
            if (place.CountryCode?.Equals("EG", StringComparison.OrdinalIgnoreCase) == true
                && OfficialPrayerTableParser.NormalizeCity(address).Contains(expected, StringComparison.Ordinal)
                && EgyptPrayerCities.IsEgyptLocation(place.Latitude, place.Longitude))
                return new Location(place.Latitude, place.Longitude);
        }
#elif IOS
#pragma warning disable CA1422
        using var geocoder = new CoreLocation.CLGeocoder();
        var places = await geocoder.GeocodeAddressAsync(query).WaitAsync(TimeSpan.FromSeconds(8));
#pragma warning restore CA1422
        foreach (var place in places)
        {
            var address = string.Join(" ", new[] { place.Name, place.Locality, place.SubLocality, place.SubAdministrativeArea, place.AdministrativeArea });
            if (place.IsoCountryCode?.Equals("EG", StringComparison.OrdinalIgnoreCase) == true
                && OfficialPrayerTableParser.NormalizeCity(address).Contains(expected, StringComparison.Ordinal)
                && place.Location is { } location && EgyptPrayerCities.IsEgyptLocation(location.Coordinate.Latitude, location.Coordinate.Longitude))
                return new Location(location.Coordinate.Latitude, location.Coordinate.Longitude);
        }
#endif
        return null;
    }
    private async Task<DeviceLocation> CommitAsync(Location location, string fallback, EgyptPrayerCity? official,
        Func<string, string[], Task<string?>>? chooseZone, CancellationToken token)
    {
        // Resolve the candidate completely before changing the saved point, city or alarms.
        var place = official is not null ? new Place(official.Name, "EG", "Africa/Cairo")
            : await DescribeAsync(location, fallback, token);
        var zone = await LocationTimeZones.ResolveAsync(location, place.Country, place.NativeZone, token);
        if (zone is null && chooseZone is not null && LocationTimeZones.Options(place.Country) is { Length: > 1 } options)
            zone = await chooseZone(place.Country, options);
        token.ThrowIfCancellationRequested();
        if (zone is null) throw new LocationTimeZoneUnavailableException();
        var country = LocationTimeZones.CountryForResolvedLocation(location, place.Country, zone);
        if (official is null && place.Description == fallback && Saved() is { } previous
            && previous.Location.Latitude == location.Latitude && previous.Location.Longitude == location.Longitude)
            place = place with { Description = previous.Description };
        LocationTimeZones.Save(location, country, zone);
        Preferences.Set("location.latitude", location.Latitude); Preferences.Set("location.longitude", location.Longitude);
        Preferences.Set("location.country", country); Preferences.Set("location.description", place.Description);
        Preferences.Set("location.updated", DateTime.UtcNow.ToString("O"));
        PrayerSettings.OfficialCityId = official?.Id ?? "";
        PrayerRefreshCoordinator.LocationChanged(); AdhanCoordinator.RefreshCached();
        return new(location, place.Description, false);
    }
    public async Task RefreshNameAsync(CancellationToken token)
    {
        if (Saved() is not { } saved) return;
        if (LocationTimeZones.TryZone(saved.Location) is null)
        {
            var next = Preferences.Get("location.zone.retry", 0L);
            if (next > DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return;
            Preferences.Set("location.zone.retry", DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds());
            var place = await DescribeAsync(saved.Location, saved.Description, token);
            var zone = await LocationTimeZones.ResolveAsync(saved.Location, place.Country, place.NativeZone, token);
            var current = Saved();
            if (zone is not null && current?.Location.Latitude == saved.Location.Latitude && current.Location.Longitude == saved.Location.Longitude
                    && LocationTimeZones.TryZone(saved.Location) is null)
            {
                var country = place.Country.Length > 0 ? place.Country : LocationTimeZones.Catalog.CountryForZone(zone);
                LocationTimeZones.Save(saved.Location, country, zone);
                Preferences.Set("location.country", country); Preferences.Set("location.description", place.Description);
                AdhanCoordinator.RefreshCached();
            }
        }
    }
    private static async Task<Place> DescribeAsync(Location location, string fallback, CancellationToken token)
    {
        try
        {
#if ANDROID
            using var locale = Java.Util.Locale.ForLanguageTag("ar");
            using var geocoder = new global::Android.Locations.Geocoder(global::Android.App.Application.Context, locale);
            IList<global::Android.Locations.Address>? places;
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
            {
                // The native service may deliver a late callback after our timeout.
            // Let Java peer lifetime/GC release the listener; early Dispose invalidates that callback.
            var listener = new ArabicGeocodeListener();
                geocoder.GetFromLocation(location.Latitude, location.Longitude, 1, listener);
                places = await listener.Result.Task.WaitAsync(TimeSpan.FromSeconds(6), token);
            }
            else
            {
#pragma warning disable CA1422
                places = await geocoder.GetFromLocationAsync(location.Latitude, location.Longitude, 1).WaitAsync(TimeSpan.FromSeconds(6), token);
#pragma warning restore CA1422
            }
            var place = places?.FirstOrDefault();
            var country = place?.CountryCode; string? zone = null;
            var names = new[] { place?.Locality, place?.SubAdminArea, place?.AdminArea, place?.CountryName };
#elif IOS
#pragma warning disable CA1422
            using var geocoder = new CoreLocation.CLGeocoder();
            using var coordinate = new CoreLocation.CLLocation(location.Latitude, location.Longitude);
            using var locale = new Foundation.NSLocale("ar");
            var places = await geocoder.ReverseGeocodeLocationAsync(coordinate, locale).WaitAsync(TimeSpan.FromSeconds(6), token);
#pragma warning restore CA1422
            var place = places.FirstOrDefault();
            var country = place?.IsoCountryCode; var zone = place?.TimeZone?.Name;
            var names = new[] { place?.SubLocality, place?.Locality, place?.SubAdministrativeArea, place?.AdministrativeArea };
#else
            var places = await Geocoding.Default.GetPlacemarksAsync(location).WaitAsync(TimeSpan.FromSeconds(6), token);
            var place = places.FirstOrDefault(); var country = place?.CountryCode; string? zone = null;
            var names = new[] { place?.Locality, place?.SubAdminArea, place?.AdminArea, place?.CountryName };
#endif
            var details = names.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().Take(2).ToArray();
            return new(details.Length > 0 ? string.Join("، ", details) : fallback, country?.ToUpperInvariant() ?? "", zone);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); return new(fallback, "", null); }
    }
#if ANDROID
    [System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
    private sealed class ArabicGeocodeListener : Java.Lang.Object, global::Android.Locations.Geocoder.IGeocodeListener
    {
        public TaskCompletionSource<IList<global::Android.Locations.Address>> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void OnGeocode(IList<global::Android.Locations.Address> addresses) => Result.TrySetResult(addresses);
        public void OnError(string? message) => Result.TrySetResult([]);
    }
#endif
    public async Task<DeviceLocation> AcquireDirectionAsync(CancellationToken token)
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted) throw new PermissionException("اسمح بالموقع لتحديد اتجاه القبلة.");
        var point = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(20)), token)
            ?? throw new InvalidOperationException("تعذر تحديد الموقع. فعّل GPS وأعد المحاولة.");
        // Do not replace the saved prayer location with a point whose timezone has not been verified.
        return new(point,"موقعك الحالي",false);
    }
    public async Task<DeviceLocation> AcquireAsync(CancellationToken token, Func<string, string[], Task<string?>>? chooseZone = null)
    {
        await Gate.WaitAsync(token);
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted) status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted) throw new PermissionException("إذن الموقع غير متاح. يمكنك إدخال الإحداثيات يدويًا من الإعدادات.");
            var point = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(20)), token)
                ?? throw new InvalidOperationException("تعذر تحديد الموقع. فعّل GPS أو أدخل الموقع يدويًا.");
            return await CommitAsync(point, "الموقع المحدد", null, chooseZone, token);
        }
        finally { Gate.Release(); }
    }
}
