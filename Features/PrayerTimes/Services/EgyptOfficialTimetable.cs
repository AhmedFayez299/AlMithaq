using AlMithaq.Core.Logic;

namespace AlMithaq.Features.PrayerTimes.Services;

public static class EgyptOfficialTimetable
{
    private static readonly OfficialPrayerStore Store = new(Path.Combine(FileSystem.AppDataDirectory, "official-egypt"),
        new OfficialTimetableClient(new HttpClient { Timeout = TimeSpan.FromSeconds(12) }));
    private static long _revision;
    static EgyptOfficialTimetable()
    {
        Store.Saved += (city,dates) => Saved?.Invoke(city,dates);
        Store.Changed += () => { Interlocked.Increment(ref _revision); Changed?.Invoke(); };
    }
    public static long Revision => Interlocked.Read(ref _revision);
    public static event Action? Changed;
    public static event Action<string,IReadOnlyList<DateOnly>>? Saved;
    public static OfficialPrayerDay? GetDay(EgyptPrayerCity city, DateTime date) => Store.GetDay(city, DateOnly.FromDateTime(date));
    public static Task RefreshAsync(EgyptPrayerCity city, IEnumerable<DateOnly> dates, CancellationToken token = default, bool force = false)
        => Store.RefreshAsync(city, dates, token, force);
    public static Task EnsureMonthAsync(EgyptPrayerCity city, DateTime date, CancellationToken token = default, bool force = false)
        => RefreshAsync(city, Enumerable.Range(1, DateTime.DaysInMonth(date.Year, date.Month)).Select(d => new DateOnly(date.Year, date.Month, d)), token, force);
    public static OfficialTimetableUnavailableException Missing(EgyptPrayerCity city, DateTime date) =>
        new($"جدول الهيئة لمدينة {city.Name} ليوم {date:dd/MM/yyyy} غير متاح؛ " +
            (PrayerSettings.OfficialCityHasCoordinates ? "يُستخدم الحساب بالإحداثيات مؤقتًا." : "اتصل بالإنترنت أو حدد موقعك للتحقق من الإحداثيات."));
}
