using System.Text.Json;

namespace AlMithaq.Core.Logic;

// Pure policy: calendar coverage is local to the saved location, never the phone's zone.
public static class OfficialPrayerRefresh
{
    public static bool AffectsSchedules(IEnumerable<DateOnly> dates, DateOnly today) =>
        dates.Any(date => date >= today.AddDays(-1) && date <= today.AddDays(7));
    public static IReadOnlyList<DateOnly> Targets(DateOnly today)
    {
        var end = new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        if (end.Day - today.Day < 4) end = end.AddDays(1).AddMonths(1).AddDays(-1);
        return Enumerable.Range(0, end.DayNumber - today.DayNumber + 1).Select(today.AddDays).ToArray();
    }
}

public sealed record OfficialPrayerCoverage(string CityId, int Year, int Month, OfficialPrayerDay[] Days,
    Dictionary<int, DateTimeOffset> RetryAfter, DateTimeOffset MonthlyRetryAfter)
{
    public bool IsValid => Year is >= 2000 and <= 2100 && Month is >= 1 and <= 12 && Days is not null
        && RetryAfter is not null && Days.All(d => d is not null && d.CityId == CityId && d.Date.Year == Year && d.Date.Month == Month && d.IsValid)
        && Days.Select(d => d.Date).Distinct().Count() == Days.Length
        && RetryAfter.Keys.All(d => d >= 1 && d <= DateTime.DaysInMonth(Year, Month));
}

// Separate full-month and partial-day files keep old installations compatible and protect valid tables.
public sealed class OfficialPrayerStore(string directory, OfficialTimetableClient client, Func<DateTimeOffset>? clock = null)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, OfficialPrayerMonth> _months = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, OfficialPrayerCoverage> _coverage = new();
    public event Action? Changed;
    public event Action<string, IReadOnlyList<DateOnly>>? Saved;
    private static string Key(EgyptPrayerCity city, DateOnly date) => $"{city.Id}-{date:yyyyMM}";
    private string PathFor(string key, bool partial) => Path.Combine(directory, key + (partial ? ".days.json" : ".json"));
    private static T? Read<T>(string path) where T : class
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) : null; }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }
    private OfficialPrayerMonth? Month(EgyptPrayerCity city, DateOnly date)
    {
        var key = Key(city, date);
        if (_months.TryGetValue(key, out var saved)) return saved;
        saved = Read<OfficialPrayerMonth>(PathFor(key, false));
        if (saved?.IsValid != true || saved.CityId != city.Id || saved.Year != date.Year || saved.Month != date.Month) return null;
        _months[key] = saved; return saved;
    }
    private OfficialPrayerCoverage Coverage(EgyptPrayerCity city, DateOnly date)
    {
        var key = Key(city, date);
        if (_coverage.TryGetValue(key, out var saved)) return saved;
        saved = Read<OfficialPrayerCoverage>(PathFor(key, true));
        if (saved?.IsValid != true || saved.CityId != city.Id || saved.Year != date.Year || saved.Month != date.Month)
            saved = new(city.Id, date.Year, date.Month, [], [], DateTimeOffset.MinValue);
        return _coverage.GetOrAdd(key, saved);
    }
    public OfficialPrayerDay? GetDay(EgyptPrayerCity city, DateOnly date) =>
        Month(city, date)?.Days.FirstOrDefault(d => d.Date == date)
        ?? Coverage(city, date).Days.FirstOrDefault(d => d.Date == date);
    private static bool Recoverable(Exception ex) => ex is HttpRequestException or TaskCanceledException or IOException or InvalidDataException
        or InvalidOperationException or System.Text.DecoderFallbackException or System.Text.RegularExpressions.RegexMatchTimeoutException;
    private async Task SaveAsync<T>(string path, T data)
    {
        Directory.CreateDirectory(directory);
        var temporary = path + ".tmp";
        // A successful response is committed even if the job's cancellation arrives just after it.
        await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(data));
        File.Move(temporary, path, true);
    }
    public async Task RefreshAsync(EgyptPrayerCity city, IEnumerable<DateOnly> requested, CancellationToken token = default, bool force = false)
    {
        // Serialize requests rather than silently dropping a newly selected city or a manual refresh.
        // Coverage is rechecked under the gate, so waiting duplicate requests do not redownload saved days.
        await _gate.WaitAsync(token);
        try
        {
            foreach (var dates in requested.Distinct().Order().GroupBy(d => (d.Year, d.Month)))
            {
                token.ThrowIfCancellationRequested();
                var first = dates.First(); var key = Key(city, first);
                var existingMonth = Month(city, first);
                if (existingMonth is not null && !force) continue;
                var state = Coverage(city, first);
                if (!force && dates.All(d => GetDay(city, d) is not null)) continue;
                if (force || state.MonthlyRetryAfter <= _clock())
                {
                    try
                    {
                        var month = await client.FetchMonthAsync(city, first.Year, first.Month, token);
                        await SaveAsync(PathFor(key, false), month); _months[key] = month; Saved?.Invoke(city.Id,month.Days.Select(d=>d.Date).ToArray()); Changed?.Invoke(); continue;
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                    catch (Exception ex) when (Recoverable(ex))
                    {
                        state = state with { MonthlyRetryAfter = _clock().AddHours(6) };
                        await SaveAsync(PathFor(key, true), state); _coverage[key] = state;
                    }
                }
                if (existingMonth is not null) continue; // Failed refresh never removes a validated full month.
                foreach (var date in dates)
                {
                    token.ThrowIfCancellationRequested();
                    if (!force && GetDay(city, date) is not null) continue;
                    if (!force && state.RetryAfter.TryGetValue(date.Day, out var retry) && retry > _clock()) continue;
                    var retries = new Dictionary<int, DateTimeOffset>(state.RetryAfter);
                    try
                    {
                        var day = await client.FetchDayAsync(city, date, token);
                        retries.Remove(date.Day);
                        state = state with { Days = state.Days.Where(d => d.Date != date).Append(day).OrderBy(d => d.Date).ToArray(), RetryAfter = retries };
                        await SaveAsync(PathFor(key, true), state); _coverage[key] = state; Saved?.Invoke(city.Id,[date]); Changed?.Invoke();
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                    catch (Exception ex) when (Recoverable(ex))
                    {
                        retries[date.Day] = _clock().AddHours(6);
                        state = state with { RetryAfter = retries };
                        await SaveAsync(PathFor(key, true), state); _coverage[key] = state;
                        // A transport outage should not generate another 30 identical failing requests.
                        if (ex is HttpRequestException or TaskCanceledException)
                        {
                            foreach (var missing in dates.Where(d => GetDay(city,d) is null)) retries[missing.Day] = _clock().AddHours(1);
                            state = state with { RetryAfter = retries };
                            await SaveAsync(PathFor(key,true),state); _coverage[key]=state;
                            return;
                        }
                    }
                }
            }
        }
        finally { _gate.Release(); }
    }
}
