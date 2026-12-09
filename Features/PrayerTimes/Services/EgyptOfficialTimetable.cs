using AlMithaq.Core.Logic;
using System.Collections.Concurrent;

namespace AlMithaq.Features.PrayerTimes.Services;

public static class EgyptOfficialTimetable
{
    private static readonly ConcurrentDictionary<string, OfficialPrayerMonth> Months = new();
    private static readonly ConcurrentDictionary<string, DateTimeOffset> Failures = new();
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly OfficialTimetableClient Client = new(new HttpClient { Timeout = TimeSpan.FromSeconds(15) });
    private static long _revision;
    public static long Revision => Interlocked.Read(ref _revision);
    private static string Key(EgyptPrayerCity city, DateTime date) => $"{city.Id}-{date:yyyyMM}";
    private static string CachePath(string key) => Path.Combine(FileSystem.AppDataDirectory, "official-egypt", key + ".json");

    private static OfficialPrayerMonth? Load(EgyptPrayerCity city, DateTime date)
    {
        var key = Key(city, date);
        if (Months.TryGetValue(key, out var memory)) return memory;
        try
        {
            var path = CachePath(key); if (!File.Exists(path)) return null;
            var cached = JsonSerializer.Deserialize<OfficialPrayerMonth>(File.ReadAllText(path));
            if (cached?.IsValid != true || cached.CityId != city.Id || cached.Year != date.Year || cached.Month != date.Month) return null;
            Months[key] = cached; return cached;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    public static OfficialPrayerDay? GetDay(EgyptPrayerCity city, DateTime date) =>
        Load(city, date)?.Days.FirstOrDefault(d => d.Date == DateOnly.FromDateTime(date));

    public static async Task EnsureMonthAsync(EgyptPrayerCity city, DateTime date, CancellationToken token = default, bool force = false)
    {
        var key = Key(city, date);
        var cached = Load(city, date);
        if (!force && cached is not null && DateTimeOffset.UtcNow - cached.RetrievedAt < TimeSpan.FromDays(7)) return;
        if (!force && Failures.TryGetValue(key, out var failed) && DateTimeOffset.UtcNow - failed < TimeSpan.FromMinutes(3))
        {
            if (cached is not null) return;
            throw Missing(city, date);
        }
        await Gate.WaitAsync(token);
        try
        {
            cached = Load(city, date);
            if (!force && cached is not null && DateTimeOffset.UtcNow - cached.RetrievedAt < TimeSpan.FromDays(7)) return;
            if (!force && Failures.TryGetValue(key, out failed) && DateTimeOffset.UtcNow - failed < TimeSpan.FromMinutes(3))
            { if (cached is not null) return; throw Missing(city, date); }
            var month = await Client.FetchMonthAsync(city, date.Year, date.Month, token);
            var path = CachePath(key); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temporary = path + ".tmp";
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(month), token);
            File.Move(temporary, path, overwrite: true);
            Months[key] = month; Failures.TryRemove(key, out _); Interlocked.Increment(ref _revision);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidDataException or InvalidOperationException or System.Text.DecoderFallbackException)
        {
            Failures[key] = DateTimeOffset.UtcNow;
            System.Diagnostics.Debug.WriteLine(ex);
            if (cached is null) throw Missing(city, date);
            // A validated month remains usable offline; never substitute a calculated time under its label.
        }
        finally { Gate.Release(); }
    }

    public static OfficialTimetableUnavailableException Missing(EgyptPrayerCity city, DateTime date) =>
        new($"جدول الهيئة لمدينة {city.Name} لشهر {date:MM/yyyy} غير متاح على الجهاز. اتصل بالإنترنت واضغط تحديث الجدول، أو اختر حساب GPS من الإعدادات.");
}
