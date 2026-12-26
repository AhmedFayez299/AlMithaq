namespace AlMithaq.Features.PrayerTimes.Services;

public static class PrayerRefreshCoordinator
{
    static PrayerRefreshCoordinator() => EgyptOfficialTimetable.Saved += OnSaved;
    private static void OnSaved(string cityId,IReadOnlyList<DateOnly> dates)
    {
        try
        {
            var saved=new LocationService().Saved();
            if(saved is null || LocationTimeZones.TryZone(saved.Location) is null
                || PrayerSettings.OfficialCity(saved.Location)?.Id!=cityId) return;
            var today=DateOnly.FromDateTime(PrayerService.Now(saved.Location));
            if(AlMithaq.Core.Logic.OfficialPrayerRefresh.AffectsSchedules(dates,today)) AdhanCoordinator.RefreshCached();
        }
        catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static CancellationTokenSource _locationCancellation = new();
    private static int _pending;
    private static long _requestedDate;
    private static string? _refreshingCityId;
    public static string? RefreshingCityId => Volatile.Read(ref _refreshingCityId);
    public static event Action? StatusChanged;
    private static void SetRefreshingCity(string? cityId)
    {
        Volatile.Write(ref _refreshingCityId, cityId);
        StatusChanged?.Invoke();
    }
    public static void LocationChanged()
    {
        Interlocked.Exchange(ref _locationCancellation, new CancellationTokenSource()).Cancel();
        Request();
    }
    public static void RequestDate(DateTime date)
    {
        Interlocked.Exchange(ref _requestedDate,date.Date.Ticks); Request();
    }
    public static void Request()
    {
        Interlocked.Exchange(ref _pending, 1);
        _ = Task.Run(RunSafelyAsync);
    }
    private static async Task RunSafelyAsync()
    {
        try { await RunAsync(); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }
    public static async Task RunAsync(CancellationToken token = default)
    {
        if (!await Gate.WaitAsync(0, token)) return;
        try
        {
            Interlocked.Exchange(ref _pending, 0);
            PrayerRuleUpdates.Initialize();
            var generation = Volatile.Read(ref _locationCancellation);
            var saved = new LocationService().Saved();
            if (saved is null) return;
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, generation.Token);
            linked.Token.ThrowIfCancellationRequested();
            await new LocationService().RefreshNameAsync(linked.Token);
            // Restore local alarms even if the process previously ended after saving data but before its final scheduling step.
            await AdhanCoordinator.RefreshCachedAsync();
            if (LocationTimeZones.TryZone(saved.Location) is null) return;
            var version = EgyptOfficialTimetable.Revision;
            await PrayerRuleUpdates.EnsureUpdatedAsync(linked.Token);
            var requestedTicks = Interlocked.Exchange(ref _requestedDate,0);
            var date = requestedTicks == 0 ? PrayerService.Now(saved.Location) : new DateTime(requestedTicks);
            SetRefreshingCity(PrayerSettings.OfficialCity(saved.Location)?.Id);
            try { await PrayerService.PrepareAsync(saved.Location, date, 2, linked.Token); }
            finally
            {
                var current = new LocationService().Saved();
                if (current?.Location.Latitude == saved.Location.Latitude && current.Location.Longitude == saved.Location.Longitude
                    && (version != EgyptOfficialTimetable.Revision || Preferences.Get("prayer.rules.scheduled","")!=AlMithaq.Core.Logic.PrayerZoneRules.VersionId))
                {
                    await AdhanCoordinator.RefreshCachedAsync();
                    Preferences.Set("prayer.rules.scheduled",AlMithaq.Core.Logic.PrayerZoneRules.VersionId);
                }
            }
        }
        finally
        {
            SetRefreshingCity(null);
            Gate.Release();
            // Only a newly received event causes another run; no polling loop or continuous timer.
            if (Interlocked.Exchange(ref _pending,0) != 0 && !token.IsCancellationRequested) Request();
        }
    }
}
